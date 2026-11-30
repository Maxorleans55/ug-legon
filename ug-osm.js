/* ==========================================================================
   UG-OSM.JS — "Real Legon" mode
   A living 3D University of Ghana campus built from open data:
     • Buildings, roads, green areas, trees: © OpenStreetMap contributors (ODbL)
       https://www.openstreetmap.org/copyright
     • Hills: AWS Terrain Tiles (Terrarium; SRTM and other public sources)
       https://registry.opendata.aws/terrain-tiles/
     • Cars: Kenney Car Kit (CC0) — assets/cars
     • Grass texture: three.js examples (MIT) — assets/textures/grass.jpg

   Data source order (map and terrain):
     1. Files downloaded by the GitHub deploy (ug-osm.json, terrain/)
     2. Live download in the visitor's browser
   ========================================================================== */

const UG_OSM = {
  areaQuery: `[out:json][timeout:120][bbox:5.6300,-0.2080,5.6700,-0.1700];
(way["amenity"="university"]["name"="University of Ghana"];relation["amenity"="university"]["name"="University of Ghana"];)->.uni;
.uni out geom;
.uni map_to_area->.campus;
(way["building"](area.campus);relation["building"](area.campus);way["highway"](area.campus);way["leisure"](area.campus);way["landuse"](area.campus);way["natural"](area.campus);way["amenity"="parking"](area.campus);node["natural"="tree"](area.campus);node["barrier"="gate"](area.campus););
out geom;`,
  bboxQuery: `[out:json][timeout:120][bbox:5.6370,-0.2010,5.6620,-0.1780];
(way["building"];relation["building"];way["highway"];way["leisure"];way["landuse"];way["natural"];way["amenity"="parking"];node["natural"="tree"];node["barrier"="gate"];);
out geom;`,
  endpoints: [
    "https://overpass-api.de/api/interpreter",
    "https://overpass.private.coffee/api/interpreter",
    "https://maps.mail.ru/osm/tools/overpass/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter"
  ],
  cacheKey: "ug-osm-cache-v1",
  terrainUrl: "https://s3.amazonaws.com/elevation-tiles-prod/terrarium",
  terrainZoom: 15,
  terrainBBox: { s: 5.6370, w: -0.2010, n: 5.6620, e: -0.1780 },

  // 1 scene unit = 5 m. Buildings and hills get mild vertical exaggeration so they read at campus scale.
  scale: 0.2,
  maxRadiusM: 2400,
  heightExag: 1.5,
  terrainExag: 1.6,
  levelM: 3.2,
  origin: { lat: 5.6505, lon: -0.1870 },

  carModels: ["taxi", "sedan", "van", "suv", "truck", "police"],
  carCount: 46,
  walkerCount: 160,
  maxTrees: 6500,

  landmarks: [
    { key: "balme",       label: "Balme Library",              tag: "Main library · 1948",  re: /balme/i },
    { key: "greathall",   label: "The Great Hall",             tag: "Legon Hill",           re: /great\s*hall/i },
    { key: "icelake",     label: "Legon Hall",                 tag: "The Premier Hall",     re: /^legon\s+hall/i },
    { key: "fairground",  label: "Commonwealth Hall",          tag: "Vandal City",          re: /commonwealth/i, color: "#9b1c24" },
    { key: "workshop",    label: "Akuafo Hall",                tag: "Hall of Excellence",   re: /akuafo/i },
    { key: "icecastle",   label: "Volta Hall",                 tag: "Hall of Residence",    re: /volta\s+hall/i },
    { key: "skislope",    label: "Mensah Sarbah Hall",         tag: "Hall of Residence",    re: /sarbah/i },
    { key: "windmill",    label: "Jean Nelson Aka Hall",       tag: "Hall of Residence",    re: /nelson\s*aka/i },
    { key: "gingerbread", label: "Elizabeth Frances Sey Hall", tag: "Hall of Residence",    re: /frances\s*sey|e\.?\s*f\.?\s*sey/i },
    { key: "archway",     label: "Main Gate",                  tag: "Okponglo entrance",    re: /main\s*gate|okponglo/i }
  ]
};

// Small deterministic random generator so the campus looks the same on every visit
const ugRand = (seed => () => {
  seed = (seed * 1664525 + 1013904223) >>> 0;
  return seed / 4294967296;
})(20261225);

// --------------------------------------------------------------------------
// Map data loading
// --------------------------------------------------------------------------
const OSMData = {
  countBuildings(data) {
    return (data && data.elements || []).filter(e => e.tags && e.tags.building).length;
  },

  async overpass(query) {
    let lastErr;
    for (const url of UG_OSM.endpoints) {
      try {
        const res = await fetch(url, { method: "POST", body: "data=" + encodeURIComponent(query),
          headers: { "Content-Type": "application/x-www-form-urlencoded" } });
        if (res.ok) return await res.json();
        lastErr = new Error(`Overpass ${res.status}`);
      } catch (e) { lastErr = e; }
    }
    throw lastErr || new Error("Overpass unavailable");
  },

  async load(onStatus = () => {}) {
    try {
      onStatus("Loading campus map data…");
      const res = await fetch("ug-osm.json", { cache: "no-cache" });
      if (res.ok) {
        const data = await res.json();
        if (this.countBuildings(data) > 0) return { data, source: "file" };
      }
    } catch (e) { /* fall through */ }
    try {
      const cached = localStorage.getItem(UG_OSM.cacheKey);
      if (cached) {
        const data = JSON.parse(cached);
        if (this.countBuildings(data) > 0) return { data, source: "cache" };
      }
    } catch (e) { /* storage unavailable */ }
    onStatus("Downloading the campus from OpenStreetMap…");
    let data = await this.overpass(UG_OSM.areaQuery).catch(() => null);
    if (this.countBuildings(data) < 50) {
      onStatus("Trying a wider map area…");
      data = await this.overpass(UG_OSM.bboxQuery);
    }
    try { localStorage.setItem(UG_OSM.cacheKey, JSON.stringify(data)); } catch (e) { /* too big */ }
    return { data, source: "live" };
  }
};

// --------------------------------------------------------------------------
// Terrain (open elevation tiles, Terrarium encoding)
// --------------------------------------------------------------------------
const UGTerrain = {
  tiles: null,      // Map "x_y" -> Float32Array(256*256) metres
  zoom: 15,
  grid: null,
  ok: false,

  tileXY(lat, lon, z) {
    const n = 2 ** z;
    const x = (lon + 180) / 360 * n;
    const r = lat * Math.PI / 180;
    const y = (1 - Math.log(Math.tan(r) + 1 / Math.cos(r)) / Math.PI) / 2 * n;
    return [x, y];
  },

  loadImage(src) {
    return new Promise((resolve, reject) => {
      const img = new Image();
      img.crossOrigin = "anonymous";
      img.onload = () => resolve(img);
      img.onerror = reject;
      img.src = src;
    });
  },

  decode(img) {
    const c = document.createElement("canvas");
    c.width = c.height = 256;
    const ctx = c.getContext("2d");
    ctx.drawImage(img, 0, 0);
    const d = ctx.getImageData(0, 0, 256, 256).data;
    const out = new Float32Array(256 * 256);
    for (let i = 0; i < out.length; i++) out[i] = d[i * 4] * 256 + d[i * 4 + 1] + d[i * 4 + 2] / 256 - 32768;
    return out;
  },

  async load(onStatus = () => {}) {
    onStatus("Loading real terrain…");
    let list = null;
    try {
      const res = await fetch("terrain/index.json", { cache: "no-cache" });
      if (res.ok) {
        const idx = await res.json();
        this.zoom = idx.zoom;
        list = idx.tiles.map(t => ({ x: t.x, y: t.y, src: t.file }));
      }
    } catch (e) { /* fall back to live tiles */ }
    if (!list) {
      const z = this.zoom = UG_OSM.terrainZoom;
      const b = UG_OSM.terrainBBox;
      const [x0, y0] = this.tileXY(b.n, b.w, z).map(Math.floor);
      const [x1, y1] = this.tileXY(b.s, b.e, z).map(Math.floor);
      list = [];
      for (let x = x0; x <= x1; x++) for (let y = y0; y <= y1; y++) list.push({ x, y, src: `${UG_OSM.terrainUrl}/${z}/${x}/${y}.png` });
    }
    this.tiles = new Map();
    await Promise.all(list.map(async t => {
      try { this.tiles.set(`${t.x}_${t.y}`, this.decode(await this.loadImage(t.src))); } catch (e) { /* missing tile */ }
    }));
    this.ok = this.tiles.size > 0;
    return this.ok;
  },

  metresAt(lat, lon) {
    const [fx, fy] = this.tileXY(lat, lon, this.zoom);
    const tx = Math.floor(fx), ty = Math.floor(fy);
    const arr = this.tiles.get(`${tx}_${ty}`);
    if (!arr) return null;
    const px = Math.min(254.999, (fx - tx) * 256), py = Math.min(254.999, (fy - ty) * 256);
    const ix = Math.floor(px), iy = Math.floor(py), ax = px - ix, ay = py - iy;
    const v = (x, y) => arr[y * 256 + x];
    return (v(ix, iy) * (1 - ax) + v(ix + 1, iy) * ax) * (1 - ay) + (v(ix, iy + 1) * (1 - ax) + v(ix + 1, iy + 1) * ax) * ay;
  },

  // Sample a regular world-space grid so later lookups are cheap
  buildGrid(cx, cz, half, step = 2) {
    const n = Math.ceil(half * 2 / step) + 1;
    const h = new Float32Array(n * n);
    const o = UG_OSM.origin, s = UG_OSM.scale;
    const cosL = Math.cos(o.lat * Math.PI / 180);
    let min = Infinity, have = 0;
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const x = cx - half + i * step, z = cz - half + j * step;
      const lat = o.lat - z / (s * 110574), lon = o.lon + x / (s * 111320 * cosL);
      const m = this.ok ? this.metresAt(lat, lon) : null;
      h[j * n + i] = m == null ? NaN : m;
      if (m != null) { have++; if (m < min) min = m; }
    }
    if (!have) min = 0;
    for (let k = 0; k < h.length; k++) h[k] = isNaN(h[k]) ? 0 : (h[k] - min) * s * UG_OSM.terrainExag;
    this.grid = { x0: cx - half, z0: cz - half, step, n, h };
  },

  heightAt(x, z) {
    const g = this.grid;
    if (!g) return 0;
    let fx = (x - g.x0) / g.step, fz = (z - g.z0) / g.step;
    fx = Math.max(0, Math.min(g.n - 1.001, fx)); fz = Math.max(0, Math.min(g.n - 1.001, fz));
    const i = Math.floor(fx), j = Math.floor(fz), ax = fx - i, az = fz - j;
    const v = (a, b) => g.h[b * g.n + a];
    return (v(i, j) * (1 - ax) + v(i + 1, j) * ax) * (1 - az) + (v(i, j + 1) * (1 - ax) + v(i + 1, j + 1) * ax) * az;
  }
};

// --------------------------------------------------------------------------
// Geometry helpers
// --------------------------------------------------------------------------
const OSMGeo = {
  project(lat, lon) {
    const o = UG_OSM.origin;
    const mx = (lon - o.lon) * 111320 * Math.cos(o.lat * Math.PI / 180);
    const mz = -(lat - o.lat) * 110574;
    return [mx * UG_OSM.scale, mz * UG_OSM.scale];
  },

  rings(el) {
    const out = [];
    const fromGeom = g => {
      if (!g || g.length < 4) return;
      const a = g[0], b = g[g.length - 1];
      if (Math.abs(a.lat - b.lat) > 1e-9 || Math.abs(a.lon - b.lon) > 1e-9) return;
      out.push(g.slice(0, -1).map(p => this.project(p.lat, p.lon)));
    };
    if (el.type === "way") fromGeom(el.geometry);
    else if (el.type === "relation" && el.members) el.members.filter(m => m.role === "outer").forEach(m => fromGeom(m.geometry));
    return out;
  },

  near(x, z) { return Math.hypot(x, z) <= UG_OSM.maxRadiusM * UG_OSM.scale; },

  centroid(ring) {
    let x = 0, z = 0;
    ring.forEach(p => { x += p[0]; z += p[1]; });
    return [x / ring.length, z / ring.length];
  },

  area(ring) {
    let a = 0;
    for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) a += (ring[j][0] + ring[i][0]) * (ring[j][1] - ring[i][1]);
    return Math.abs(a / 2);
  },

  inside(ring, x, z) {
    let c = false;
    for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
      const [xi, zi] = ring[i], [xj, zj] = ring[j];
      if ((zi > z) !== (zj > z) && x < (xj - xi) * (z - zi) / (zj - zi) + xi) c = !c;
    }
    return c;
  },

  shape(ring) {
    const s = new THREE.Shape();
    ring.forEach((p, i) => (i ? s.lineTo(p[0], -p[1]) : s.moveTo(p[0], -p[1])));
    s.closePath();
    return s;
  },

  // Minimum-area bounding rectangle (rotating edges of the footprint)
  minRect(ring) {
    let best = null;
    for (let i = 0; i < ring.length; i++) {
      const [x1, z1] = ring[i], [x2, z2] = ring[(i + 1) % ring.length];
      const len = Math.hypot(x2 - x1, z2 - z1);
      if (len < 1e-6) continue;
      const ux = (x2 - x1) / len, uz = (z2 - z1) / len;
      let a0 = Infinity, a1 = -Infinity, b0 = Infinity, b1 = -Infinity;
      ring.forEach(([x, z]) => {
        const a = x * ux + z * uz, b = -x * uz + z * ux;
        a0 = Math.min(a0, a); a1 = Math.max(a1, a); b0 = Math.min(b0, b); b1 = Math.max(b1, b);
      });
      const area = (a1 - a0) * (b1 - b0);
      if (!best || area < best.area) best = { area, ux, uz, a0, a1, b0, b1 };
    }
    if (!best) return null;
    const ca = (best.a0 + best.a1) / 2, cb = (best.b0 + best.b1) / 2;
    return {
      area: best.area,
      cx: ca * best.ux - cb * best.uz, cz: ca * best.uz + cb * best.ux,
      ux: best.ux, uz: best.uz,
      L: best.a1 - best.a0, W: best.b1 - best.b0
    };
  },

  mergeGrouped(geos, groupCount) {
    const buckets = Array.from({ length: groupCount }, () => ({ pos: [], nor: [], uv: [] }));
    geos.forEach(g => {
      const P = g.attributes.position.array, N = g.attributes.normal.array, U = g.attributes.uv ? g.attributes.uv.array : null;
      const groups = g.groups.length ? g.groups : [{ start: 0, count: g.attributes.position.count, materialIndex: 0 }];
      groups.forEach(gr => {
        const b = buckets[Math.min(gr.materialIndex, groupCount - 1)];
        for (let i = gr.start; i < gr.start + gr.count; i++) {
          b.pos.push(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]);
          b.nor.push(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]);
          if (U) b.uv.push(U[i * 2], U[i * 2 + 1]); else b.uv.push(0, 0);
        }
      });
      g.dispose();
    });
    const out = new THREE.BufferGeometry();
    let start = 0;
    buckets.forEach((b, i) => {
      const count = b.pos.length / 3;
      if (count) out.addGroup(start, count, i);
      start += count;
    });
    const total = buckets.reduce((n, b) => n + b.pos.length, 0);
    const P = new Float32Array(total), N = new Float32Array(total), U = new Float32Array(total / 3 * 2);
    let o = 0, ou = 0;
    buckets.forEach(b => { P.set(b.pos, o); N.set(b.nor, o); U.set(b.uv, ou); o += b.pos.length; ou += b.uv.length; });
    out.setAttribute("position", new THREE.BufferAttribute(P, 3));
    out.setAttribute("normal", new THREE.BufferAttribute(N, 3));
    out.setAttribute("uv", new THREE.BufferAttribute(U, 2));
    return out;
  },

  fromArrays(pos, uv) {
    const g = new THREE.BufferGeometry();
    g.setAttribute("position", new THREE.BufferAttribute(new Float32Array(pos), 3));
    if (uv) g.setAttribute("uv", new THREE.BufferAttribute(new Float32Array(uv), 2));
    g.computeVertexNormals();
    return g;
  },

  buildingHeightM(tags) {
    const h = parseFloat(tags.height);
    if (!isNaN(h) && h > 1) return h;
    const lv = parseFloat(tags["building:levels"]);
    if (!isNaN(lv) && lv > 0) return lv * UG_OSM.levelM + 1;
    const t = tags.building;
    if (t === "dormitory" || t === "hotel" || t === "apartments") return 4 * UG_OSM.levelM;
    if (t === "university" || t === "college" || t === "school" || t === "office" || t === "hospital") return 3 * UG_OSM.levelM;
    if (t === "church" || t === "mosque" || t === "chapel") return 10;
    if (t === "house" || t === "hut" || t === "shed" || t === "garage" || t === "kiosk" || t === "roof") return UG_OSM.levelM;
    return 2 * UG_OSM.levelM;
  },

  roadWidthM(tags) {
    return ({ trunk: 14, primary: 12, secondary: 10, tertiary: 8, unclassified: 7, residential: 6, service: 4.5,
      living_street: 5, pedestrian: 5, footway: 2.2, path: 1.8, cycleway: 2, steps: 2, track: 3 })[tags.highway] || 0;
  }
};

// --------------------------------------------------------------------------
// Procedural textures & tropical tree geometry
// --------------------------------------------------------------------------
const UGLook = {
  canvasTex(w, h, draw, repeat = true) {
    const c = TextureForge.makeCanvas(w, h);
    draw(c.getContext("2d"), w, h);
    const t = new THREE.CanvasTexture(c);
    if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
    t.anisotropy = 8;
    return t;
  },

  // White plaster facade with UG-style windows and louvres; emissive map lights them at night
  facade() {
    const draw = lit => (ctx, w, h) => {
      ctx.fillStyle = lit ? "#000" : "#f1ede4"; ctx.fillRect(0, 0, w, h);
      if (!lit) { ctx.fillStyle = "#d9d2c2"; ctx.fillRect(0, h - 6, w, 6); }
      ctx.fillStyle = lit ? "#ffbe5c" : "#3e5068"; ctx.fillRect(12, 14, 40, 30);
      if (!lit) { ctx.fillStyle = "#cfc7b6"; for (let y = 16; y < 44; y += 5) ctx.fillRect(12, y, 40, 1.5); ctx.fillRect(31, 14, 2, 30); }
    };
    const map = this.canvasTex(64, 64, draw(false)), emi = this.canvasTex(64, 64, draw(true));
    return { map, emi };
  },

  roofTiles() {
    return this.canvasTex(64, 64, (ctx, w, h) => {
      ctx.fillStyle = "#b9542c"; ctx.fillRect(0, 0, w, h);
      for (let y = 0; y < h; y += 8) {
        ctx.fillStyle = y % 16 ? "#a8471f" : "#c45f33"; ctx.fillRect(0, y, w, 3);
        for (let x = (y % 16) / 2; x < w; x += 8) { ctx.fillStyle = "rgba(0,0,0,0.18)"; ctx.fillRect(x, y, 1, 8); }
      }
    });
  },

  road(major) {
    return this.canvasTex(64, 128, (ctx, w, h) => {
      ctx.fillStyle = "#4a4d52"; ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 500; i++) { ctx.fillStyle = `rgba(255,255,255,${Math.random() * 0.05})`; ctx.fillRect(Math.random() * w, Math.random() * h, 1, 1); }
      ctx.fillStyle = "#d9d4c7"; ctx.fillRect(2, 0, 2, h); ctx.fillRect(w - 4, 0, 2, h);
      if (major) { ctx.fillStyle = "#f2d14b"; ctx.fillRect(w / 2 - 1.5, 10, 3, 48); ctx.fillRect(w / 2 - 1.5, 74, 3, 48); }
    });
  },

  paving() {
    return this.canvasTex(64, 64, (ctx, w, h) => {
      ctx.fillStyle = "#c9bca3"; ctx.fillRect(0, 0, w, h);
      ctx.strokeStyle = "rgba(90,70,50,0.25)";
      for (let i = 0; i <= w; i += 16) { ctx.beginPath(); ctx.moveTo(i, 0); ctx.lineTo(i, h); ctx.moveTo(0, i); ctx.lineTo(w, i); ctx.stroke(); }
    });
  },

  // Broadleaf shade tree (neem / mahogany style) and coconut palm, as merged geometries with vertex colours
  treeGeos() {
    const colored = (geo, hex) => {
      const g = geo.index ? geo.toNonIndexed() : geo;
      const c = new THREE.Color(hex), n = g.attributes.position.count, col = new Float32Array(n * 3);
      for (let i = 0; i < n; i++) { col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b; }
      g.setAttribute("color", new THREE.BufferAttribute(col, 3));
      return g;
    };
    const merge = geos => {
      let total = 0; geos.forEach(g => total += g.attributes.position.count);
      const P = new Float32Array(total * 3), C = new Float32Array(total * 3);
      let o = 0;
      geos.forEach(g => { P.set(g.attributes.position.array, o); C.set(g.attributes.color.array, o); o += g.attributes.position.count * 3; });
      const out = new THREE.BufferGeometry();
      out.setAttribute("position", new THREE.BufferAttribute(P, 3));
      out.setAttribute("color", new THREE.BufferAttribute(C, 3));
      out.computeVertexNormals();
      return out;
    };
    // Broadleaf
    const trunk = new THREE.CylinderGeometry(0.12, 0.2, 1.6, 6); trunk.translate(0, 0.8, 0);
    const c1 = new THREE.IcosahedronGeometry(1.0, 0); c1.scale(1.25, 0.8, 1.25); c1.translate(0, 2.0, 0);
    const c2 = new THREE.IcosahedronGeometry(0.75, 0); c2.translate(0.55, 2.35, 0.2);
    const c3 = new THREE.IcosahedronGeometry(0.7, 0); c3.translate(-0.5, 2.3, -0.25);
    const broad = merge([colored(trunk, 0x6b4a2f), colored(c1, 0x3f7d2c), colored(c2, 0x4f8f34), colored(c3, 0x376f27)]);
    // Palm
    const pt = new THREE.CylinderGeometry(0.07, 0.12, 3.2, 6); pt.translate(0, 1.6, 0); pt.rotateZ(0.06);
    const fronds = [];
    for (let i = 0; i < 7; i++) {
      const f = new THREE.BoxGeometry(0.22, 0.04, 1.5); f.translate(0, 0, 0.75);
      f.rotateX(0.45); f.rotateY(i / 7 * Math.PI * 2); f.translate(0.18, 3.2, 0);
      fronds.push(colored(f, i % 2 ? 0x4b8a2a : 0x5c9c35));
    }
    const nut = new THREE.IcosahedronGeometry(0.16, 0); nut.translate(0.18, 3.05, 0);
    const palm = merge([colored(pt, 0x8a6a45), ...fronds, colored(nut, 0x5a4020)]);
    return { broad, palm };
  }
};

// --------------------------------------------------------------------------
// Real Legon mode (mixed into LegonChristmas3D)
// --------------------------------------------------------------------------
const RealLegon = {
  async enterRealMode(onStatus) {
    if (this.realMode) return;
    if (!this.osmGroup) {
      const [{ data, source }] = await Promise.all([
        OSMData.load(onStatus),
        UGTerrain.load(onStatus).catch(() => false)
      ]);
      onStatus("Building the 3D campus…");
      await new Promise(r => setTimeout(r, 30));
      this.buildOSMCampus(data);
      this.osmSource = source;
      this.loadCars(onStatus).catch(e => console.warn("Cars not loaded", e));
    }
    this.realMode = true;
    this.villageGroup = this.villageGroup || this.cityGroup;
    this.villageGroup.visible = false;
    this.osmGroup.visible = true;
    this.cityGroup = this.osmGroup;
    this._saved = this._saved || {
      fog: this.scene.fog.density, fogColor: this.scene.fog.color.clone(), bg: this.scene.background.clone(),
      exposure: this.renderer.toneMappingExposure
    };
    this.camera.far = 2600;
    this.camera.updateProjectionMatrix();
    if (this.controls) this.controls.maxDistance = 900;
    this.setRealTime(this.realTime || "day");
    this.flyToPreset("overview");
  },

  exitRealMode() {
    if (!this.realMode) return;
    this.realMode = false;
    this.osmGroup.visible = false;
    this.cityGroup = this.villageGroup;
    this.villageGroup.visible = true;
    const s = this._saved;
    this.scene.fog.density = s.fog; this.scene.fog.color.copy(s.fogColor); this.scene.background.copy(s.bg);
    this.renderer.toneMappingExposure = s.exposure;
    this.camera.far = 580;
    this.camera.updateProjectionMatrix();
    if (this.controls) this.controls.maxDistance = 240;
    this.setSkyExtras(true);
    if (this.snowPoints) { this.snowPoints.position.set(0, 0, 0); this.snowPoints.visible = true; }
    if (this.dayLights) this.dayLights.forEach(l => (l.visible = false));
    if (this.nightLights) this.nightLights.forEach(l => (l.intensity = l.userData.base));
    this.flyToPreset("overview");
  },

  setSkyExtras(visible) {
    if (this.starPoints) { this.starPoints.visible = visible; this.starPoints.scale.setScalar(visible && this.realMode ? 5 : 1); }
    if (this.santaGroup) this.santaGroup.visible = visible;
    this.scene.traverse(o => {
      if (o.material && o.material.uniforms && o.material.uniforms === this.auroraUniforms) o.visible = visible;
    });
  },

  // "day": sunny Legon. "night": snowy Christmas night with lit windows.
  setRealTime(mode) {
    this.realTime = mode;
    if (!this.realMode) return;
    const day = mode === "day";
    if (!this.nightLights) {
      this.nightLights = [];
      this.scene.children.forEach(o => { if (o.isLight) { o.userData.base = o.intensity; this.nightLights.push(o); } });
    }
    if (!this.dayLights) {
      const sun = new THREE.DirectionalLight(0xfff1d6, 1.35);
      sun.position.set(-260, 420, 180);
      const sky = new THREE.HemisphereLight(0xbfe3ff, 0x5b6b3a, 0.75);
      this.scene.add(sun, sky);
      this.dayLights = [sun, sky];
    }
    this.dayLights.forEach(l => (l.visible = day));
    this.nightLights.forEach(l => (l.intensity = day ? l.userData.base * 0.15 : l.userData.base));
    this.scene.background.set(day ? 0x9ccff2 : 0x030612);
    this.scene.fog.color.set(day ? 0xb7dcf5 : 0x030612);
    this.scene.fog.density = day ? 0.0009 : 0.0016;
    this.renderer.toneMappingExposure = day ? 1.0 : 1.18;
    this.setSkyExtras(!day);
    if (this.snowPoints) this.snowPoints.visible = !day;
    const m = this.osmMats;
    if (m) {
      m.wall.emissiveIntensity = day ? 0 : 1.5;
      m.landmarkWall.emissiveIntensity = day ? 0.15 : 2.2;
      m.ground.color.set(day ? 0xffffff : 0xb9c8e2);
      m.ground.map = day ? m.grassTex : null;
      m.ground.needsUpdate = true;
      m.flatRoof.color.set(day ? 0xb9b4aa : 0xeef4ff);
      m.trees.color.set(day ? 0xffffff : 0x9fb7cf);
      if (m.lampPoints) m.lampPoints.visible = !day;
    }
  },

  buildOSMCampus(data) {
    const grp = new THREE.Group();
    grp.visible = false;
    this.scene.add(grp);
    this.osmGroup = grp;
    this.osmLandmarks = {};
    this.osmLabels = [];
    const els = (data && data.elements) || [];
    const H = UG_OSM.scale * UG_OSM.heightExag;

    // --- Bounds of the in-range data, then the terrain grid
    let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
    els.forEach(el => {
      const g = el.geometry || (el.lat != null ? [el] : null);
      if (!g) return;
      g.forEach(p => {
        const [x, z] = OSMGeo.project(p.lat, p.lon);
        if (!OSMGeo.near(x, z)) return;
        minX = Math.min(minX, x); maxX = Math.max(maxX, x); minZ = Math.min(minZ, z); maxZ = Math.max(maxZ, z);
      });
    });
    if (!isFinite(minX)) { minX = minZ = -200; maxX = maxZ = 200; }
    const cx = (minX + maxX) / 2, cz = (minZ + maxZ) / 2;
    const span = Math.max(maxX - minX, maxZ - minZ, 200);
    UGTerrain.buildGrid(cx, cz, span * 0.85, 2);
    const hAt = (x, z) => UGTerrain.heightAt(x, z);
    this.osmBounds = { cx, cz, span };
    this.heightAt = hAt;

    // --- Materials
    const { map: fMap, emi: fEmi } = UGLook.facade();
    fMap.repeat.set(1 / 1.1, 1 / (UG_OSM.levelM * H)); fEmi.repeat.copy(fMap.repeat);
    const roofTex = UGLook.roofTiles(); roofTex.repeat.set(0.6, 0.6);
    const grassTex = new THREE.TextureLoader().load("assets/textures/grass.jpg");
    grassTex.wrapS = grassTex.wrapT = THREE.RepeatWrapping;
    grassTex.repeat.set(span / 6, span / 6);
    grassTex.anisotropy = 8;
    const m = this.osmMats = {
      wall: new THREE.MeshStandardMaterial({ map: fMap, emissiveMap: fEmi, emissive: new THREE.Color(0xffb54a), emissiveIntensity: 0, roughness: 0.85 }),
      landmarkWall: new THREE.MeshStandardMaterial({ map: fMap, emissiveMap: fEmi, emissive: new THREE.Color(0xffd36e), emissiveIntensity: 0.15, roughness: 0.8, color: 0xfff6e6 }),
      flatRoof: new THREE.MeshStandardMaterial({ color: 0xb9b4aa, roughness: 0.9 }),
      tileRoof: new THREE.MeshStandardMaterial({ map: roofTex, roughness: 0.7, side: THREE.DoubleSide }),
      ground: new THREE.MeshStandardMaterial({ map: grassTex, color: 0xffffff, roughness: 1 }),
      trees: new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.85, flatShading: true }),
      grassTex
    };
    this.osmWallMat = m.wall;

    // --- Ground with real terrain
    const gsz = span * 1.7, seg = 180;
    const groundGeo = new THREE.PlaneGeometry(gsz, gsz, seg, seg);
    groundGeo.rotateX(-Math.PI / 2);
    groundGeo.translate(cx, 0, cz);
    const gp = groundGeo.attributes.position;
    for (let i = 0; i < gp.count; i++) gp.setY(i, hAt(gp.getX(i), gp.getZ(i)) - 0.05);
    groundGeo.computeVertexNormals();
    grp.add(new THREE.Mesh(groundGeo, m.ground));

    // --- Buildings: white walls; UG terracotta hipped roofs on rectangular blocks
    const normalGeos = [], landmarkGeos = [], roofPos = [], roofUV = [];
    const named = [];
    const bGrid = new Map(); // spatial hash of building rings for tree placement
    const cell = 8;
    const addToGrid = (ring, bb) => {
      for (let gx = Math.floor(bb[0] / cell); gx <= Math.floor(bb[1] / cell); gx++)
        for (let gz = Math.floor(bb[2] / cell); gz <= Math.floor(bb[3] / cell); gz++) {
          const k = gx + "," + gz; if (!bGrid.has(k)) bGrid.set(k, []); bGrid.get(k).push(ring);
        }
    };
    this.insideBuilding = (x, z) => {
      const list = bGrid.get(Math.floor(x / cell) + "," + Math.floor(z / cell));
      return !!(list && list.some(r => OSMGeo.inside(r, x, z)));
    };

    const pushTri = (a, b, c, uva, uvb, uvc) => { roofPos.push(...a, ...b, ...c); roofUV.push(...uva, ...uvb, ...uvc); };
    const addHipRoof = (rect, top) => {
      const ov = 0.22;
      let { L, W, ux, uz } = rect;
      let vx = -uz, vz = ux;
      if (W > L) { [L, W] = [W, L]; [ux, uz, vx, vz] = [vx, vz, -ux, -uz]; }
      const hl = L / 2 + ov, hw = W / 2 + ov;
      const rise = Math.min(W * 0.32, 2.6);
      const ridge = Math.max(0, hl - hw);
      const P = (a, b, y) => [rect.cx + a * ux + b * vx, top + y, rect.cz + a * uz + b * vz];
      const c1 = P(-hl, -hw, 0), c2 = P(hl, -hw, 0), c3 = P(hl, hw, 0), c4 = P(-hl, hw, 0);
      const r1 = P(-ridge, 0, rise), r2 = P(ridge, 0, rise);
      const s = 0.5;
      // long sides (trapezoids)
      pushTri(c1, c2, r2, [0, 0], [L * s, 0], [L * s, W * s]); pushTri(c1, r2, r1, [0, 0], [L * s, W * s], [0, W * s]);
      pushTri(c3, c4, r1, [0, 0], [L * s, 0], [0, W * s]); pushTri(c3, r1, r2, [0, 0], [0, W * s], [L * s, W * s]);
      // hip ends (triangles)
      pushTri(c2, c3, r2, [0, 0], [W * s, 0], [W * s * 0.5, W * s]);
      pushTri(c4, c1, r1, [0, 0], [W * s, 0], [W * s * 0.5, W * s]);
    };

    els.forEach(el => {
      const t = el.tags || {};
      if (!t.building || t.building === "no" || t.building === "construction") return;
      const hM = OSMGeo.buildingHeightM(t);
      OSMGeo.rings(el).forEach(ring => {
        if (ring.length < 3 || OSMGeo.area(ring) < 0.4) return;
        const c0 = OSMGeo.centroid(ring);
        if (!OSMGeo.near(c0[0], c0[1])) return;
        let bmin = Infinity, bmax = -Infinity, bb = [Infinity, -Infinity, Infinity, -Infinity];
        ring.forEach(([x, z]) => {
          const h = hAt(x, z); bmin = Math.min(bmin, h); bmax = Math.max(bmax, h);
          bb = [Math.min(bb[0], x), Math.max(bb[1], x), Math.min(bb[2], z), Math.max(bb[3], z)];
        });
        addToGrid(ring, bb);
        const wallH = hM * H + (bmax - bmin);
        const isLandmark = !!(t.name && UG_OSM.landmarks.some(l => l.re.test(t.name)));
        const geo = new THREE.ExtrudeGeometry(OSMGeo.shape(ring), {
          depth: wallH, bevelEnabled: false, UVGenerator: THREE.ExtrudeGeometry.WorldUVGenerator
        });
        geo.rotateX(-Math.PI / 2);
        geo.translate(0, bmin - 0.1, 0);
        (isLandmark ? landmarkGeos : normalGeos).push(geo);
        const top = bmin - 0.1 + wallH;
        const area = OSMGeo.area(ring);
        const rect = OSMGeo.minRect(ring);
        const flatTag = /flat/i.test(t["roof:shape"] || "");
        if (rect && !flatTag && area / rect.area > 0.72 && Math.min(rect.L, rect.W) > 1.0 && Math.max(rect.L, rect.W) < 60) addHipRoof(rect, top);
        if (t.name) named.push({ name: t.name, x: c0[0], z: c0[1], h: top, area, tags: t });
      });
    });
    const addMerged = (geos, mats) => {
      if (!geos.length) return;
      grp.add(new THREE.Mesh(OSMGeo.mergeGrouped(geos, 2), mats));
    };
    addMerged(normalGeos, [m.flatRoof, m.wall]);
    addMerged(landmarkGeos, [m.flatRoof, m.landmarkWall]);
    if (roofPos.length) grp.add(new THREE.Mesh(OSMGeo.fromArrays(roofPos, roofUV), m.tileRoof));

    // --- Green areas, pitches, water, parking (draped on terrain)
    const areaKinds = [
      { test: t => /^(grass|meadow|village_green|recreation_ground)$/.test(t.landuse) || t.leisure === "park" || t.leisure === "garden", color: 0x6aa84f, y: 0.12, trees: 0.004 },
      { test: t => t.landuse === "forest" || t.natural === "wood" || t.natural === "scrub", color: 0x4c8a3a, y: 0.13, trees: 0.03 },
      { test: t => t.leisure === "pitch" || t.leisure === "stadium" || t.leisure === "track", color: 0x5fae4a, y: 0.14 },
      { test: t => t.natural === "water" || t.landuse === "reservoir" || t.landuse === "basin", color: 0x3f8fc9, y: 0.15 },
      { test: t => t.amenity === "parking", color: 0x8e9196, y: 0.14 }
    ];
    const treeSpots = [];
    areaKinds.forEach(kind => {
      const geos = [];
      els.forEach(el => {
        const t = el.tags || {};
        if (t.building || !kind.test(t)) return;
        OSMGeo.rings(el).forEach(ring => {
          if (ring.length < 3) return;
          const ca = OSMGeo.centroid(ring);
          if (!OSMGeo.near(ca[0], ca[1])) return;
          const g = new THREE.ShapeGeometry(OSMGeo.shape(ring));
          g.rotateX(-Math.PI / 2);
          const ng = g.toNonIndexed(); g.dispose();
          const p = ng.attributes.position;
          for (let i = 0; i < p.count; i++) p.setY(i, hAt(p.getX(i), p.getZ(i)) + kind.y);
          ng.computeVertexNormals();
          geos.push(ng);
          if (kind.trees) {
            const n = Math.min(400, Math.floor(OSMGeo.area(ring) * kind.trees));
            const [x0, x1, z0, z1] = ring.reduce((b, [x, z]) => [Math.min(b[0], x), Math.max(b[1], x), Math.min(b[2], z), Math.max(b[3], z)], [Infinity, -Infinity, Infinity, -Infinity]);
            for (let i = 0, tries = 0; i < n && tries < n * 4; tries++) {
              const x = x0 + ugRand() * (x1 - x0), z = z0 + ugRand() * (z1 - z0);
              if (OSMGeo.inside(ring, x, z)) { treeSpots.push([x, z]); i++; }
            }
          }
        });
      });
      if (!geos.length) return;
      grp.add(new THREE.Mesh(OSMGeo.mergeGrouped(geos, 1), new THREE.MeshStandardMaterial({ color: kind.color, roughness: 0.95 })));
    });

    // --- Roads: textured ribbons following the terrain; footways as paving
    const roadSets = { major: { pos: [], uv: [] }, minor: { pos: [], uv: [] }, foot: { pos: [], uv: [] } };
    const lamps = [];
    this.osmRoads = [];   // drivable polylines for cars
    this.osmPaths = [];   // walkable polylines for pedestrians
    els.forEach(el => {
      const t = el.tags || {};
      if (el.type !== "way" || !t.highway || !el.geometry) return;
      const wM = OSMGeo.roadWidthM(t);
      if (!wM) return;
      const set = wM >= 8 ? roadSets.major : wM >= 4 ? roadSets.minor : roadSets.foot;
      const w = wM * UG_OSM.scale / 2;
      const lift = set === roadSets.foot ? 0.16 : 0.18;
      // densify so ribbons follow the hills
      const raw = el.geometry.map(p => OSMGeo.project(p.lat, p.lon)).filter(([x, z]) => OSMGeo.near(x, z));
      const pts = [];
      for (let i = 0; i < raw.length; i++) {
        if (i) {
          const [ax, az] = raw[i - 1], [bx, bz] = raw[i];
          const k = Math.ceil(Math.hypot(bx - ax, bz - az) / 3);
          for (let s = 1; s < k; s++) pts.push([ax + (bx - ax) * s / k, az + (bz - az) * s / k]);
        }
        pts.push(raw[i]);
      }
      if (pts.length < 2) return;
      let dist = 0, sinceLamp = 0;
      const poly = [];
      for (let i = 0; i < pts.length - 1; i++) {
        const [x1, z1] = pts[i], [x2, z2] = pts[i + 1];
        const dx = x2 - x1, dz = z2 - z1, len = Math.hypot(dx, dz);
        if (len < 1e-4) continue;
        const nx = -dz / len * w, nz = dx / len * w;
        const y1 = hAt(x1, z1) + lift, y2 = hAt(x2, z2) + lift;
        const v1 = dist / (w * 4), v2 = (dist + len) / (w * 4);
        set.pos.push(x1 + nx, y1, z1 + nz, x2 + nx, y2, z2 + nz, x2 - nx, y2, z2 - nz,
                     x1 + nx, y1, z1 + nz, x2 - nx, y2, z2 - nz, x1 - nx, y1, z1 - nz);
        set.uv.push(0, v1, 0, v2, 1, v2, 0, v1, 1, v2, 1, v1);
        poly.push({ x: x1, z: z1, d: dist });
        dist += len;
        if (wM >= 7) {
          sinceLamp += len;
          if (sinceLamp > 12) { lamps.push(x2 + nx * 1.4, y2 + 1.4, z2 + nz * 1.4); sinceLamp = 0; }
        }
      }
      const last = pts[pts.length - 1];
      poly.push({ x: last[0], z: last[1], d: dist });
      if (dist > 8) {
        if (wM >= 4 && t.highway !== "pedestrian") this.osmRoads.push({ pts: poly, len: dist, w });
        else this.osmPaths.push({ pts: poly, len: dist, w });
        if (wM >= 6) this.osmPaths.push({ pts: poly, len: dist, w, sidewalk: true });
      }
      // roadside trees along main campus roads
      if (wM >= 6) for (let d = 6; d < dist; d += 9 + ugRand() * 6) {
        const p = this.pointAt({ pts: poly, len: dist }, d);
        const side = ugRand() < 0.5 ? -1 : 1, off = w + 1.6 + ugRand() * 1.2;
        treeSpots.push([p.x - p.dz * off * side, p.z + p.dx * off * side]);
      }
    });
    const roadMat = (tex, rep) => new THREE.MeshStandardMaterial({ map: tex, roughness: 0.95, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -2 });
    const rMajor = UGLook.road(true), rMinor = UGLook.road(false), rFoot = UGLook.paving();
    if (roadSets.major.pos.length) grp.add(new THREE.Mesh(OSMGeo.fromArrays(roadSets.major.pos, roadSets.major.uv), roadMat(rMajor)));
    if (roadSets.minor.pos.length) grp.add(new THREE.Mesh(OSMGeo.fromArrays(roadSets.minor.pos, roadSets.minor.uv), roadMat(rMinor)));
    if (roadSets.foot.pos.length) grp.add(new THREE.Mesh(OSMGeo.fromArrays(roadSets.foot.pos, roadSets.foot.uv), roadMat(rFoot)));
    if (lamps.length) {
      const lg = new THREE.BufferGeometry();
      lg.setAttribute("position", new THREE.BufferAttribute(new Float32Array(lamps), 3));
      m.lampPoints = new THREE.Points(lg, new THREE.PointsMaterial({ map: this.texGlowWarm, size: 3.2, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, color: 0xffd18a }));
      grp.add(m.lampPoints);
    }

    // --- Trees: OSM trees + campus greenery, instanced broadleaf and palm trees
    els.forEach(e => {
      if (e.type !== "node" || !e.tags || e.tags.natural !== "tree") return;
      const [x, z] = OSMGeo.project(e.lat, e.lon);
      if (OSMGeo.near(x, z)) treeSpots.push([x, z]);
    });
    const spots = treeSpots.filter(([x, z]) => !this.insideBuilding(x, z)).slice(0, UG_OSM.maxTrees);
    const { broad, palm } = UGLook.treeGeos();
    const palmIdx = [], broadIdx = [];
    spots.forEach((s, i) => ((ugRand() < 0.28 ? palmIdx : broadIdx).push(i)));
    const plant = (geo, idxs) => {
      if (!idxs.length) return;
      const inst = new THREE.InstancedMesh(geo, m.trees, idxs.length);
      const mat4 = new THREE.Matrix4(), q = new THREE.Quaternion(), sc = new THREE.Vector3(), pos = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0);
      idxs.forEach((si, k) => {
        const [x, z] = spots[si];
        const s = 0.75 + ugRand() * 0.6;
        q.setFromAxisAngle(up, ugRand() * Math.PI * 2);
        sc.set(s, s * (0.9 + ugRand() * 0.3), s);
        pos.set(x, hAt(x, z), z);
        inst.setMatrixAt(k, mat4.compose(pos, q, sc));
      });
      grp.add(inst);
    };
    plant(broad, broadIdx);
    plant(palm, palmIdx);

    // --- Landmarks
    UG_OSM.landmarks.forEach(l => {
      const isAnnex = n => /annex|extension|block\s+[a-z]\b/i.test(n.name) ? 1 : 0;
      const hits = named.filter(n => l.re.test(n.name)).sort((a, b) => isAnnex(a) - isAnnex(b) || b.area - a.area);
      let hit = hits[0];
      if (!hit && l.key === "archway") {
        const gate = els.find(e => e.type === "node" && e.tags && e.tags.barrier === "gate" && e.tags.name && l.re.test(e.tags.name));
        if (gate) {
          const [x, z] = OSMGeo.project(gate.lat, gate.lon);
          if (OSMGeo.near(x, z)) hit = { x, z, h: hAt(x, z), name: gate.tags.name };
        }
      }
      if (!hit) return;
      this.osmLandmarks[l.key] = { ...hit, label: l.label };
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: UGTex.hallLabel({ name: l.label, tag: l.tag, color: l.color }), transparent: true, depthWrite: false }));
      const y = hit.h + 9;
      sp.position.set(hit.x, y, hit.z);
      sp.scale.set(26, 26 * (300 / 1024), 1);
      grp.add(sp);
      this.osmLabels.push({ sprite: sp, baseY: y, phase: ugRand() * TAU });
    });

    // --- Pedestrians (students) walking along paths and sidewalks
    this.buildWalkers(grp);

    this.osmStats = {
      buildings: normalGeos.length + landmarkGeos.length,
      hippedRoofs: roofPos.length / 54,
      trees: spots.length,
      roads: this.osmRoads.length,
      paths: this.osmPaths.length,
      terrain: UGTerrain.ok,
      landmarks: Object.keys(this.osmLandmarks)
    };
  },

  // Point and direction at distance d along a polyline
  pointAt(path, d) {
    const pts = path.pts;
    d = Math.max(0, Math.min(path.len, d));
    let lo = 0, hi = pts.length - 1;
    while (hi - lo > 1) { const mid = (lo + hi) >> 1; if (pts[mid].d <= d) lo = mid; else hi = mid; }
    const a = pts[lo], b = pts[hi];
    const seg = Math.max(1e-6, b.d - a.d), t = (d - a.d) / seg;
    const dx = (b.x - a.x) / seg, dz = (b.z - a.z) / seg;
    return { x: a.x + (b.x - a.x) * t, z: a.z + (b.z - a.z) * t, dx, dz };
  },

  buildWalkers(grp) {
    const paths = this.osmPaths.length ? this.osmPaths : this.osmRoads;
    if (!paths.length) { this.walkers = []; return; }
    const n = UG_OSM.walkerCount;
    // ~1.7 m tall students (scene scale 0.2/m, slight exaggeration so they read from the air)
    const bodyGeo = new THREE.CylinderGeometry(0.07, 0.08, 0.24, 6); bodyGeo.translate(0, 0.25, 0);
    const legGeo = new THREE.CylinderGeometry(0.06, 0.05, 0.14, 6); legGeo.translate(0, 0.07, 0);
    const headGeo = new THREE.SphereGeometry(0.055, 8, 6); headGeo.translate(0, 0.43, 0);
    const mk = (geo, mat) => { const im = new THREE.InstancedMesh(geo, mat, n); im.instanceMatrix.setUsage(THREE.DynamicDrawUsage); grp.add(im); return im; };
    const body = mk(bodyGeo, new THREE.MeshStandardMaterial({ roughness: 0.8 }));
    const legs = mk(legGeo, new THREE.MeshStandardMaterial({ color: 0x23324a, roughness: 0.9 }));
    const head = mk(headGeo, new THREE.MeshStandardMaterial({ color: 0x5a3a24, roughness: 0.7 }));
    const shirts = [0x0b1f4d, 0xc9a43a, 0xffffff, 0x9b1c24, 0x2f7d4f, 0xe7742c, 0x6b4bb5, 0x1e88c7];
    const col = new THREE.Color();
    this.walkers = [];
    // longer paths attract more walkers
    const total = paths.reduce((s, p) => s + p.len, 0);
    for (let i = 0; i < n; i++) {
      let r = ugRand() * total, p = paths[0];
      for (const q of paths) { r -= q.len; if (r <= 0) { p = q; break; } }
      body.setColorAt(i, col.set(shirts[i % shirts.length]));
      this.walkers.push({ path: p, d: ugRand() * p.len, dir: ugRand() < 0.5 ? 1 : -1, speed: 0.22 + ugRand() * 0.16,
        side: (p.sidewalk ? p.w + 0.35 : (ugRand() - 0.5) * p.w), phase: ugRand() * 6 });
    }
    if (body.instanceColor) body.instanceColor.needsUpdate = true;
    this.walkerMeshes = { body, legs, head };
  },

  async loadCars(onStatus) {
    if (!THREE.GLTFLoader || !this.osmRoads || !this.osmRoads.length) { this.cars = []; return; }
    const loader = new THREE.GLTFLoader();
    const models = (await Promise.all(UG_OSM.carModels.map(name =>
      new Promise(res => loader.load(`assets/cars/${name}.glb`, g => res(g.scene), undefined, () => res(null)))
    ))).filter(Boolean);
    if (!models.length) { this.cars = []; return; }
    const total = this.osmRoads.reduce((s, p) => s + p.len, 0);
    this.cars = [];
    for (let i = 0; i < UG_OSM.carCount; i++) {
      let r = ugRand() * total, p = this.osmRoads[0];
      for (const q of this.osmRoads) { r -= q.len; if (r <= 0) { p = q; break; } }
      // Ghana streets: plenty of taxis
      const model = models[ugRand() < 0.35 ? 0 : Math.floor(ugRand() * models.length)];
      const car = model.clone(true);
      car.scale.setScalar(0.34);
      this.osmGroup.add(car);
      this.cars.push({ obj: car, path: p, d: ugRand() * p.len, dir: ugRand() < 0.5 ? 1 : -1, speed: 1.6 + ugRand() * 1.4 });
    }
  },

  updateOSMSim(dt) {
    const hAt = this.heightAt || (() => 0);
    if (this.cars) this.cars.forEach(c => {
      c.d += c.dir * c.speed * dt;
      if (c.d > c.path.len) { c.d = c.path.len; c.dir = -1; } else if (c.d < 0) { c.d = 0; c.dir = 1; }
      const p = this.pointAt(c.path, c.d);
      const lane = c.path.w * 0.45 * c.dir;
      const x = p.x - p.dz * lane, z = p.z + p.dx * lane;
      c.obj.position.set(x, hAt(x, z) + 0.18, z);
      c.obj.rotation.y = Math.atan2(p.dx * c.dir, p.dz * c.dir);
    });
    if (this.walkers && this.walkerMeshes) {
      const { body, legs, head } = this.walkerMeshes;
      const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), sc = new THREE.Vector3(1, 1, 1), pos = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0);
      this.walkers.forEach((w, i) => {
        w.d += w.dir * w.speed * dt;
        if (w.d > w.path.len) { w.d = w.path.len; w.dir = -1; } else if (w.d < 0) { w.d = 0; w.dir = 1; }
        const p = this.pointAt(w.path, w.d);
        const x = p.x - p.dz * w.side, z = p.z + p.dx * w.side;
        const bob = Math.abs(Math.sin(this.time * 7 + w.phase)) * 0.03;
        pos.set(x, hAt(x, z) + 0.17 + bob, z);
        q.setFromAxisAngle(up, Math.atan2(p.dx * w.dir, p.dz * w.dir));
        m4.compose(pos, q, sc);
        body.setMatrixAt(i, m4); legs.setMatrixAt(i, m4); head.setMatrixAt(i, m4);
      });
      body.instanceMatrix.needsUpdate = legs.instanceMatrix.needsUpdate = head.instanceMatrix.needsUpdate = true;
    }
  },

  osmZoneName() {
    const p = this.camera.position;
    if (p.y > 260) return "🦅 Bird's-eye: real Legon";
    let best = null, bd = Infinity;
    Object.values(this.osmLandmarks || {}).forEach(l => {
      const d = Math.hypot(p.x - l.x, p.z - l.z);
      if (d < bd) { bd = d; best = l; }
    });
    if (best && bd < 70) return `📍 Near ${best.label}`;
    return "🗺 University of Ghana, Legon";
  },

  osmFlyTo(presetName) {
    const b = this.osmBounds || { cx: 0, cz: 0, span: 400 };
    const hAt = this.heightAt || (() => 0);
    let pos, target;
    if (presetName === "godview") {
      pos = new THREE.Vector3(b.cx, b.span * 0.95, b.cz + 1);
      target = new THREE.Vector3(b.cx, 0, b.cz);
    } else if (this.osmLandmarks && this.osmLandmarks[presetName]) {
      const l = this.osmLandmarks[presetName];
      const gx = l.x + 30, gz = l.z + 40;
      pos = new THREE.Vector3(gx, Math.max(l.h + 16, hAt(gx, gz) + 12), gz);
      target = new THREE.Vector3(l.x, l.h - 2, l.z);
    } else {
      if (presetName !== "overview" && presetName !== "plaza" && typeof this.onOsmMissing === "function") this.onOsmMissing(presetName);
      pos = new THREE.Vector3(b.cx + b.span * 0.12, b.span * 0.36, b.cz + b.span * 0.55);
      target = new THREE.Vector3(b.cx, 0, b.cz);
    }
    this.camFlight = {
      startPos: this.camera.position.clone(), endPos: pos,
      startTarget: this.controls ? this.controls.target.clone() : new THREE.Vector3(),
      endTarget: target, t: 0, duration: 1.6
    };
  }
};

Object.assign(LegonChristmas3D.prototype, RealLegon);

(() => {
  const proto = LegonChristmas3D.prototype;
  const baseFly = proto.flyToPreset;
  proto.flyToPreset = function (name) {
    if (!this.realMode) return baseFly.call(this, name);
    if (this.freeFly) this.setFreeFly(false);
    this.walkthroughActive = false;
    this.autoRotate = false;
    this.osmFlyTo(name === "walkthrough" ? "overview" : name);
  };
  const baseZone = proto.getCurrentZoneName;
  proto.getCurrentZoneName = function () {
    return this.realMode ? this.osmZoneName() : baseZone.call(this);
  };
  const baseSnow = proto.updateSnow;
  proto.updateSnow = function () {
    baseSnow.call(this);
    if (this.realMode && this.snowPoints) this.snowPoints.position.set(this.camera.position.x, this.camera.position.y - 20, this.camera.position.z);
  };
  const baseScenes = proto.updateNewScenes;
  proto.updateNewScenes = function (dt) {
    baseScenes.call(this, dt);
    if (this.realMode) {
      if (this.osmLabels) for (const l of this.osmLabels) l.sprite.position.y = l.baseY + Math.sin(this.time * 1.1 + l.phase) * 0.8;
      this.updateOSMSim(dt);
    }
  };
})();

window.UG_OSM = UG_OSM;

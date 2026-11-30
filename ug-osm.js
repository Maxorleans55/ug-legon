/* ==========================================================================
   UG-OSM.JS — "Real Legon" mode
   Builds a snowy 3D University of Ghana campus from OpenStreetMap data.
   Map data © OpenStreetMap contributors, available under the Open Database
   License (ODbL): https://www.openstreetmap.org/copyright

   Data source, in order:
     1. ug-osm.json, downloaded by the GitHub deploy workflow (tools/fetch-osm.sh)
     2. Live Overpass API query from the visitor's browser (cached in localStorage)
   ========================================================================== */

const UG_OSM = {
  // Campus area query (University of Ghana polygon), with a bounding-box fallback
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

  // 1 scene unit = 5 m; buildings get a little vertical exaggeration so they read at campus scale
  scale: 0.2,
  maxRadiusM: 2400,
  heightExag: 1.5,
  levelM: 3.2,
  origin: { lat: 5.6505, lon: -0.1870 },

  // Landmarks matched by name; keys match the dock buttons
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

// --------------------------------------------------------------------------
// Data loading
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
    // 1. Pre-downloaded file from the deploy workflow
    try {
      onStatus("Loading campus map data…");
      const res = await fetch("ug-osm.json", { cache: "no-cache" });
      if (res.ok) {
        const data = await res.json();
        if (this.countBuildings(data) > 0) return { data, source: "file" };
      }
    } catch (e) { /* fall through */ }

    // 2. Browser cache from a previous live download
    try {
      const cached = localStorage.getItem(UG_OSM.cacheKey);
      if (cached) {
        const data = JSON.parse(cached);
        if (this.countBuildings(data) > 0) return { data, source: "cache" };
      }
    } catch (e) { /* storage unavailable */ }

    // 3. Live Overpass query
    onStatus("Downloading the campus from OpenStreetMap…");
    let data = await this.overpass(UG_OSM.areaQuery).catch(() => null);
    if (this.countBuildings(data) < 50) {
      onStatus("Trying a wider map area…");
      data = await this.overpass(UG_OSM.bboxQuery);
    }
    try { localStorage.setItem(UG_OSM.cacheKey, JSON.stringify(data)); } catch (e) { /* too big or blocked */ }
    return { data, source: "live" };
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

  // Rings of [x, z] from an element (closed ways and multipolygon outers)
  rings(el) {
    const out = [];
    const fromGeom = g => {
      if (!g || g.length < 4) return;
      const a = g[0], b = g[g.length - 1];
      if (Math.abs(a.lat - b.lat) > 1e-9 || Math.abs(a.lon - b.lon) > 1e-9) return;
      out.push(g.slice(0, -1).map(p => this.project(p.lat, p.lon)));
    };
    if (el.type === "way") fromGeom(el.geometry);
    else if (el.type === "relation" && el.members) {
      el.members.filter(m => m.role === "outer").forEach(m => fromGeom(m.geometry));
    }
    return out;
  },

  near(x, z) {
    return Math.hypot(x, z) <= UG_OSM.maxRadiusM * UG_OSM.scale;
  },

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

  // Shape in the XY plane; after rotateX(-PI/2) shape y maps to world -z
  shape(ring) {
    const s = new THREE.Shape();
    ring.forEach((p, i) => (i ? s.lineTo(p[0], -p[1]) : s.moveTo(p[0], -p[1])));
    s.closePath();
    return s;
  },

  // Merge non-indexed geometries keeping their material groups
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
    buckets.forEach(b => {
      P.set(b.pos, o); N.set(b.nor, o); U.set(b.uv, ou);
      o += b.pos.length; ou += b.uv.length;
    });
    out.setAttribute("position", new THREE.BufferAttribute(P, 3));
    out.setAttribute("normal", new THREE.BufferAttribute(N, 3));
    out.setAttribute("uv", new THREE.BufferAttribute(U, 2));
    return out;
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
    const t = tags.highway;
    return ({ trunk: 14, primary: 12, secondary: 10, tertiary: 8, unclassified: 7, residential: 6, service: 4.5,
      living_street: 5, pedestrian: 5, footway: 2.2, path: 1.8, cycleway: 2, steps: 2, track: 3 })[t] || 0;
  }
};

// --------------------------------------------------------------------------
// Real Legon mode (mixed into LegonChristmas3D)
// --------------------------------------------------------------------------
const RealLegon = {
  async enterRealMode(onStatus) {
    if (this.realMode) return;
    if (!this.osmGroup) {
      const { data, source } = await OSMData.load(onStatus);
      onStatus("Building 3D campus…");
      await new Promise(r => setTimeout(r, 30));
      this.buildOSMCampus(data);
      this.osmSource = source;
    }
    this.realMode = true;
    this.villageGroup = this.villageGroup || this.cityGroup;
    this.villageGroup.visible = false;
    this.osmGroup.visible = true;
    this.cityGroup = this.osmGroup;          // double-click, auto-rotate & fireworks now target the real campus
    this._villageFog = this._villageFog || this.scene.fog.density;
    this.scene.fog.density = 0.0016;
    this.camera.far = 2600;
    this.camera.updateProjectionMatrix();
    if (this.controls) this.controls.maxDistance = 900;
    if (this.starPoints) this.starPoints.scale.setScalar(5);
    this.flyToPreset("overview");
  },

  exitRealMode() {
    if (!this.realMode) return;
    this.realMode = false;
    this.osmGroup.visible = false;
    this.cityGroup = this.villageGroup;
    this.villageGroup.visible = true;
    this.scene.fog.density = this._villageFog;
    this.camera.far = 580;
    this.camera.updateProjectionMatrix();
    if (this.controls) this.controls.maxDistance = 240;
    if (this.starPoints) this.starPoints.scale.setScalar(1);
    if (this.snowPoints) this.snowPoints.position.set(0, 0, 0);
    this.flyToPreset("overview");
  },

  makeWindowTexture() {
    const c = TextureForge.makeCanvas(64, 64);
    const ctx = c.getContext("2d");
    ctx.fillStyle = "#efe9dc"; ctx.fillRect(0, 0, 64, 64);
    ctx.fillStyle = "#d8d0bf"; ctx.fillRect(0, 58, 64, 6);
    ctx.fillStyle = "#ffcf6e"; ctx.fillRect(14, 14, 36, 30);
    ctx.fillStyle = "#c9862b"; ctx.fillRect(31, 14, 2, 30);
    const tex = new THREE.CanvasTexture(c);
    tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
    const e = TextureForge.makeCanvas(64, 64);
    const ex = e.getContext("2d");
    ex.fillStyle = "#000"; ex.fillRect(0, 0, 64, 64);
    ex.fillStyle = "#ffb64a"; ex.fillRect(14, 14, 36, 30);
    const emi = new THREE.CanvasTexture(e);
    emi.wrapS = emi.wrapT = THREE.RepeatWrapping;
    return { tex, emi };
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
    let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
    const grow = (x, z) => { minX = Math.min(minX, x); maxX = Math.max(maxX, x); minZ = Math.min(minZ, z); maxZ = Math.max(maxZ, z); };

    // --- Materials
    const { tex, emi } = this.makeWindowTexture();
    const unitsPerWindow = 1.0;
    tex.repeat.set(1 / unitsPerWindow, 1 / (UG_OSM.levelM * H));
    emi.repeat.copy(tex.repeat);
    const wallMat = new THREE.MeshStandardMaterial({ map: tex, emissiveMap: emi, emissive: new THREE.Color(0xffb54a), emissiveIntensity: 1.6, roughness: 0.8 });
    const landmarkWallMat = new THREE.MeshStandardMaterial({ map: tex, emissiveMap: emi, emissive: new THREE.Color(0xffd36e), emissiveIntensity: 2.3, roughness: 0.7, color: 0xfff3dc });
    const roofMat = new THREE.MeshStandardMaterial({ color: 0xeef4ff, roughness: 0.85 });
    const roofTerracotta = new THREE.MeshStandardMaterial({ color: 0xc0562c, roughness: 0.7 });
    this.osmWallMat = wallMat;

    // --- Buildings
    const normalGeos = [], landmarkGeos = [];
    const named = [];
    els.forEach(el => {
      const t = el.tags || {};
      if (!t.building || t.building === "no" || t.building === "construction") return;
      const hM = OSMGeo.buildingHeightM(t);
      OSMGeo.rings(el).forEach(ring => {
        if (ring.length < 3 || OSMGeo.area(ring) < 0.4) return;
        const c0 = OSMGeo.centroid(ring);
        if (!OSMGeo.near(c0[0], c0[1])) return;
        const isLandmark = !!(t.name && UG_OSM.landmarks.some(l => l.re.test(t.name)));
        const geo = new THREE.ExtrudeGeometry(OSMGeo.shape(ring), {
          depth: hM * H, bevelEnabled: false, UVGenerator: THREE.ExtrudeGeometry.WorldUVGenerator
        });
        geo.rotateX(-Math.PI / 2);
        (isLandmark ? landmarkGeos : normalGeos).push(geo);
        ring.forEach(p => grow(p[0], p[1]));
        if (t.name) {
          const [cx, cz] = OSMGeo.centroid(ring);
          named.push({ name: t.name, x: cx, z: cz, h: hM * H, area: OSMGeo.area(ring), tags: t });
        }
      });
    });
    const addMerged = (geos, mats) => {
      if (!geos.length) return null;
      const m = new THREE.Mesh(OSMGeo.mergeGrouped(geos, 2), mats);
      m.receiveShadow = false; m.castShadow = false;
      grp.add(m);
      return m;
    };
    // ExtrudeGeometry groups: 0 = caps (roof/floor), 1 = walls
    addMerged(normalGeos, [roofMat, wallMat]);
    addMerged(landmarkGeos, [roofTerracotta, landmarkWallMat]);

    // --- Ground areas (grass, parks, pitches, water, parking)
    const areaKinds = [
      { test: t => /^(grass|meadow|village_green|recreation_ground)$/.test(t.landuse) || t.leisure === "park" || t.leisure === "garden", color: 0xd7e6dc, y: 0.02 },
      { test: t => t.landuse === "forest" || t.natural === "wood" || t.natural === "scrub", color: 0xb9d2c1, y: 0.025 },
      { test: t => t.leisure === "pitch" || t.leisure === "stadium" || t.leisure === "track", color: 0xc9e3cf, y: 0.03 },
      { test: t => t.natural === "water" || t.landuse === "reservoir" || t.landuse === "basin", color: 0x7cc4ef, y: 0.035, emissive: 0x0b4a7a },
      { test: t => t.amenity === "parking", color: 0x8c96a8, y: 0.03 }
    ];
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
          g.translate(0, kind.y, 0);
          geos.push(g.toNonIndexed());
          g.dispose();
          ring.forEach(p => grow(p[0], p[1]));
        });
      });
      if (!geos.length) return;
      const mat = new THREE.MeshStandardMaterial({ color: kind.color, roughness: 0.9, emissive: kind.emissive || 0x000000, emissiveIntensity: kind.emissive ? 0.6 : 0 });
      grp.add(new THREE.Mesh(OSMGeo.mergeGrouped(geos, 1), mat));
    });

    // --- Roads as flat ribbons + warm street-light glows along main roads
    const roadPos = [], lamps = [];
    els.forEach(el => {
      const t = el.tags || {};
      if (el.type !== "way" || !t.highway || !el.geometry) return;
      const wM = OSMGeo.roadWidthM(t);
      if (!wM) return;
      const w = wM * UG_OSM.scale / 2;
      const y = wM >= 4 ? 0.06 : 0.05;
      const pts = el.geometry.map(p => OSMGeo.project(p.lat, p.lon));
      let sinceLamp = 0;
      for (let i = 0; i < pts.length - 1; i++) {
        const [x1, z1] = pts[i], [x2, z2] = pts[i + 1];
        const dx = x2 - x1, dz = z2 - z1, len = Math.hypot(dx, dz);
        if (len < 1e-4 || !OSMGeo.near(x1, z1) || !OSMGeo.near(x2, z2)) continue;
        const nx = -dz / len * w, nz = dx / len * w;
        roadPos.push(
          x1 + nx, y, z1 + nz, x2 + nx, y, z2 + nz, x2 - nx, y, z2 - nz,
          x1 + nx, y, z1 + nz, x2 - nx, y, z2 - nz, x1 - nx, y, z1 - nz
        );
        grow(x1, z1);
        if (wM >= 7) {
          sinceLamp += len;
          if (sinceLamp > 14) { lamps.push(x2 + nx * 1.3, 1.3, z2 + nz * 1.3); sinceLamp = 0; }
        }
      }
    });
    if (roadPos.length) {
      const rg = new THREE.BufferGeometry();
      rg.setAttribute("position", new THREE.BufferAttribute(new Float32Array(roadPos), 3));
      rg.computeVertexNormals();
      grp.add(new THREE.Mesh(rg, new THREE.MeshStandardMaterial({ color: 0x3a4152, roughness: 0.95, side: THREE.DoubleSide })));
    }
    if (lamps.length) {
      const lg = new THREE.BufferGeometry();
      lg.setAttribute("position", new THREE.BufferAttribute(new Float32Array(lamps), 3));
      grp.add(new THREE.Points(lg, new THREE.PointsMaterial({
        map: this.texGlowWarm, size: 3.2, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, color: 0xffd18a
      })));
    }

    // --- Trees (OSM tree nodes) as snowy pines, one instanced draw call
    const trees = els.filter(e => {
      if (e.type !== "node" || !e.tags || e.tags.natural !== "tree") return false;
      const [x, z] = OSMGeo.project(e.lat, e.lon);
      return OSMGeo.near(x, z);
    }).slice(0, 4000);
    if (trees.length) {
      const coneGeo = new THREE.ConeGeometry(0.7, 2.2, 6);
      coneGeo.translate(0, 1.5, 0);
      const inst = new THREE.InstancedMesh(coneGeo, new THREE.MeshStandardMaterial({ color: 0x1f6b35, roughness: 0.85 }), trees.length);
      const capGeo = new THREE.ConeGeometry(0.36, 0.8, 6);
      capGeo.translate(0, 2.35, 0);
      const caps = new THREE.InstancedMesh(capGeo, new THREE.MeshStandardMaterial({ color: 0xf2f7ff, roughness: 0.8 }), trees.length);
      const m = new THREE.Matrix4();
      trees.forEach((n, i) => {
        const [x, z] = OSMGeo.project(n.lat, n.lon);
        const s = 0.8 + ((i * 7919) % 100) / 200;
        m.makeScale(s, s, s).setPosition(x, 0, z);
        inst.setMatrixAt(i, m); caps.setMatrixAt(i, m);
      });
      grp.add(inst, caps);
    }

    // --- Snow ground under the campus
    if (!isFinite(minX)) { minX = minZ = -200; maxX = maxZ = 200; }
    const cx = (minX + maxX) / 2, cz = (minZ + maxZ) / 2;
    const span = Math.max(maxX - minX, maxZ - minZ, 200);
    const ground = new THREE.Mesh(new THREE.CircleGeometry(span * 1.6, 64), new THREE.MeshStandardMaterial({ color: 0x8fa3c4, roughness: 0.95 }));
    ground.rotation.x = -Math.PI / 2;
    ground.position.set(cx, 0, cz);
    grp.add(ground);
    this.osmBounds = { cx, cz, span };

    // --- Landmarks: pick the largest named building per landmark
    UG_OSM.landmarks.forEach(l => {
      const isAnnex = n => /annex|extension|block\s+[a-z]\b/i.test(n.name) ? 1 : 0;
      const hits = named.filter(n => l.re.test(n.name)).sort((a, b) => isAnnex(a) - isAnnex(b) || b.area - a.area);
      let hit = hits[0];
      if (!hit && l.key === "archway") {
        const gate = els.find(e => e.type === "node" && e.tags && e.tags.barrier === "gate" && e.tags.name && l.re.test(e.tags.name) && OSMGeo.near(...OSMGeo.project(e.lat, e.lon)));
        if (gate) { const [x, z] = OSMGeo.project(gate.lat, gate.lon); hit = { x, z, h: 0, name: gate.tags.name }; }
      }
      if (!hit) return;
      this.osmLandmarks[l.key] = { ...hit, label: l.label };
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: UGTex.hallLabel({ name: l.label, tag: l.tag, color: l.color }), transparent: true, depthWrite: false }));
      const y = hit.h + 9;
      sp.position.set(hit.x, y, hit.z);
      sp.scale.set(26, 26 * (300 / 1024), 1);
      grp.add(sp);
      this.osmLabels.push({ sprite: sp, baseY: y, phase: Math.random() * TAU });
      const pl = new THREE.PointLight(0xffc266, 2.2, 40, 1.5);
      pl.position.set(hit.x, hit.h + 3, hit.z);
      grp.add(pl);
    });

    // --- General light so the large campus reads at night
    const fill = new THREE.HemisphereLight(0x5a7bb3, 0x2a2016, 0.12);
    grp.add(fill);

    this.osmStats = {
      buildings: normalGeos.length + landmarkGeos.length,
      roads: roadPos.length / 18,
      trees: trees.length,
      landmarks: Object.keys(this.osmLandmarks)
    };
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
    return "🗺 University of Ghana, Legon (OpenStreetMap)";
  },

  osmFlyTo(presetName) {
    const b = this.osmBounds || { cx: 0, cz: 0, span: 400 };
    let pos, target;
    if (presetName === "godview") {
      pos = new THREE.Vector3(b.cx, b.span * 0.95, b.cz + 1);
      target = new THREE.Vector3(b.cx, 0, b.cz);
    } else if (this.osmLandmarks && this.osmLandmarks[presetName]) {
      const l = this.osmLandmarks[presetName];
      pos = new THREE.Vector3(l.x + 34, l.h + 26, l.z + 46);
      target = new THREE.Vector3(l.x, l.h * 0.5, l.z);
    } else {
      if (presetName !== "overview" && presetName !== "plaza" && typeof this.onOsmMissing === "function") this.onOsmMissing(presetName);
      pos = new THREE.Vector3(b.cx + b.span * 0.12, b.span * 0.42, b.cz + b.span * 0.62);
      target = new THREE.Vector3(b.cx, 0, b.cz);
    }
    this.camFlight = {
      startPos: this.camera.position.clone(), endPos: pos,
      startTarget: this.controls ? this.controls.target.clone() : new THREE.Vector3(),
      endTarget: target, t: 0, duration: 1.6
    };
  }
};

// Mix the Real Legon mode into the UG app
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
    if (this.realMode && this.snowPoints) this.snowPoints.position.set(this.camera.position.x, 0, this.camera.position.z);
  };
  const baseScenes = proto.updateNewScenes;
  proto.updateNewScenes = function (dt) {
    baseScenes.call(this, dt);
    if (this.realMode && this.osmLabels) {
      for (const l of this.osmLabels) l.sprite.position.y = l.baseY + Math.sin(this.time * 1.1 + l.phase) * 0.8;
      if (this.osmWallMat) this.osmWallMat.emissiveIntensity = 1.45 + 0.2 * Math.sin(this.time * 1.8);
    }
  };
})();

window.UG_OSM = UG_OSM;

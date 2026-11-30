/* ==========================================================================
   UG-CAMPUS.JS — "Christmas at Legon" layer for Christmas Village 3D
   Extends ChristmasCity3D (city3d.js, by AnhTuan30012005) with University of
   Ghana landmarks, branding and halls of residence. The original engine is
   left untouched; everything UG-specific lives here.

   - Balme Library (white walls, terracotta tiered roofs, central clock tower)
     replaces the Gothic cathedral.
   - The Great Hall sits on "Legon Hill" behind the northern village.
   - The welcome arch becomes the Legon Main Gate in UG midnight blue & gold.
   - Each outer village is labelled as a hall of residence.
   ========================================================================== */

const UG = {
  navy: "#0b1f4d",
  navyDeep: "#06132f",
  gold: "#c9a43a",      // Vegas gold
  lemon: "#f5e663",     // Lemon yellow
  terracotta: 0xc0562c,
  plaster: 0xf3efe6
};

// Zones: centre (x, z), radius for the HUD, and label styling.
// Christmas village style:
//   false = the original Christmas Village look (Gothic cathedral, alpine clock tower, crimson arch)
//   true  = UG landmarks in the village (Balme Library, Great Hall on Legon Hill, Legon Main Gate, hall labels)
// Real Legon mode is unaffected either way.
const UG_VILLAGE_THEME = false;

const UG_HALLS = [
  { key: "icelake",     name: "Legon Hall",                tag: "The Premier Hall",     x: -54, z: 0,   r: 22, icon: "🏛" },
  { key: "fairground",  name: "Commonwealth Hall",         tag: "Vandal City",          x: 54,  z: 0,   r: 22, icon: "🦁", color: "#9b1c24" },
  { key: "workshop",    name: "Akuafo Hall",               tag: "Hall of Excellence",   x: 0,   z: -54, r: 22, icon: "🌾" },
  { key: "icecastle",   name: "Volta Hall",                tag: "Hall of Residence",    x: -42, z: -42, r: 20, icon: "🌊" },
  { key: "skislope",    name: "Mensah Sarbah Hall",        tag: "Hall of Residence",    x: 42,  z: -42, r: 21, icon: "⚽" },
  { key: "windmill",    name: "Jean Nelson Aka Hall",      tag: "Hall of Residence",    x: -40, z: 40,  r: 20, icon: "🏠" },
  { key: "gingerbread", name: "Elizabeth Frances Sey Hall", tag: "Hall of Residence",   x: 40,  z: 40,  r: 20, icon: "🏠" }
];

const GREAT_HALL_POS = { x: 0, z: -88 };

// --------------------------------------------------------------------------
// Texture helpers
// --------------------------------------------------------------------------
const UGTex = {
  // Legon Main Gate banner (replaces the crimson Vietnamese banner)
  welcomeSign(text = "MERRY CHRISTMAS, LEGON") {
    const c = TextureForge.makeCanvas(1024, 256);
    const ctx = c.getContext("2d");
    const bg = ctx.createLinearGradient(0, 0, 0, 256);
    bg.addColorStop(0, "#102a63");
    bg.addColorStop(0.5, UG.navy);
    bg.addColorStop(1, UG.navyDeep);
    ctx.fillStyle = bg;
    ctx.fillRect(0, 0, 1024, 256);

    ctx.strokeStyle = UG.gold;
    ctx.lineWidth = 14;
    ctx.strokeRect(14, 14, 996, 228);
    ctx.strokeStyle = UG.lemon;
    ctx.lineWidth = 3;
    ctx.strokeRect(30, 30, 964, 196);

    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillStyle = UG.gold;
    ctx.font = "bold 34px 'Segoe UI', Arial, sans-serif";
    [[64, 64], [960, 64], [64, 192], [960, 192]].forEach(([sx, sy]) => ctx.fillText("✦", sx, sy));

    const label = `★  ${text.toUpperCase()}  ★`;
    ctx.font = "900 60px 'Segoe UI', Tahoma, Arial, sans-serif";
    ctx.shadowColor = "rgba(245, 230, 99, 0.9)";
    ctx.shadowBlur = 16;
    ctx.fillStyle = "#fff6c2";
    ctx.fillText(label, 512, 132, 880);
    ctx.shadowBlur = 0;
    ctx.lineWidth = 2;
    ctx.strokeStyle = "#8a6d1c";
    ctx.strokeText(label, 512, 132, 880);

    const tex = new THREE.CanvasTexture(c);
    tex.anisotropy = 8;
    return tex;
  },

  // Small gold-on-navy plaque (gate pillars, building name boards)
  plaque(lines, w = 512, h = 160, bg = UG.navy) {
    const c = TextureForge.makeCanvas(w, h);
    const ctx = c.getContext("2d");
    ctx.fillStyle = bg;
    ctx.fillRect(0, 0, w, h);
    ctx.strokeStyle = UG.gold;
    ctx.lineWidth = 8;
    ctx.strokeRect(6, 6, w - 12, h - 12);
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillStyle = "#f6e7a8";
    const n = lines.length;
    lines.forEach((ln, i) => {
      const size = i === 0 ? Math.floor(h * 0.30 / Math.max(1, n * 0.6)) : Math.floor(h * 0.17);
      ctx.font = `${i === 0 ? 800 : 600} ${size}px 'Segoe UI', Arial, sans-serif`;
      ctx.fillText(ln, w / 2, h * ((i + 1) / (n + 1)), w - 40);
    });
    const tex = new THREE.CanvasTexture(c);
    tex.anisotropy = 8;
    return tex;
  },

  // Floating hall-of-residence label (rendered as a camera-facing sprite)
  hallLabel(hall) {
    const w = 1024, h = 300;
    const c = TextureForge.makeCanvas(w, h);
    const ctx = c.getContext("2d");
    const base = hall.color || UG.navy;
    const r = 60;
    ctx.beginPath();
    ctx.moveTo(r, 10);
    ctx.arcTo(w - 10, 10, w - 10, h - 60, r);
    ctx.arcTo(w - 10, h - 60, 10, h - 60, r);
    ctx.arcTo(10, h - 60, 10, 10, r);
    ctx.arcTo(10, 10, w - 10, 10, r);
    ctx.closePath();
    ctx.fillStyle = base;
    ctx.globalAlpha = 0.9;
    ctx.fill();
    ctx.globalAlpha = 1;
    ctx.lineWidth = 10;
    ctx.strokeStyle = UG.gold;
    ctx.stroke();
    // pointer notch
    ctx.beginPath();
    ctx.moveTo(w / 2 - 36, h - 62);
    ctx.lineTo(w / 2, h - 8);
    ctx.lineTo(w / 2 + 36, h - 62);
    ctx.closePath();
    ctx.fillStyle = UG.gold;
    ctx.fill();

    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillStyle = "#ffffff";
    ctx.font = "800 84px 'Segoe UI', Arial, sans-serif";
    ctx.fillText(hall.name.toUpperCase(), w / 2, 100, w - 90);
    ctx.fillStyle = UG.lemon;
    ctx.font = "600 46px 'Segoe UI', Arial, sans-serif";
    ctx.fillText(hall.tag, w / 2, 182, w - 120);
    const tex = new THREE.CanvasTexture(c);
    tex.anisotropy = 8;
    return tex;
  }
};

// The engine builds the arch sign through TextureForge.createWelcomeSign, so
// route it to the UG version (also used by the "Edit gate sign" modal).
const _originalWelcomeSign = TextureForge.createWelcomeSign.bind(TextureForge);
TextureForge.createWelcomeSign = (text) => (UG_VILLAGE_THEME ? UGTex.welcomeSign(text) : _originalWelcomeSign(text));

// --------------------------------------------------------------------------
// Christmas at Legon
// --------------------------------------------------------------------------
class LegonChristmas3D extends ChristmasCity3D {
  initMaterials() {
    super.initMaterials();
    this.mat.plaster = new THREE.MeshStandardMaterial({ color: UG.plaster, roughness: 0.78 });
    this.mat.plasterShade = new THREE.MeshStandardMaterial({ color: 0xd9d2c3, roughness: 0.82 });
    this.mat.terracotta = new THREE.MeshStandardMaterial({ color: UG.terracotta, roughness: 0.7 });
    this.mat.terracottaDark = new THREE.MeshStandardMaterial({ color: 0x8f3b1d, roughness: 0.75 });
    this.mat.ugNavy = new THREE.MeshStandardMaterial({ color: 0x0b1f4d, roughness: 0.55 });
    this.mat.ugGold = new THREE.MeshStandardMaterial({
      color: 0xc9a43a, emissive: 0x7a5a10, emissiveIntensity: 0.9, roughness: 0.35, metalness: 0.7
    });
    this.hallLabels = [];
  }

  // Helper: a flat textured plane (sign / plaque), front-facing +Z in parent space
  addPlane(tex, w, h, x, y, z, parent, rotY = 0, emissive = 1.4) {
    const m = new THREE.Mesh(
      new THREE.PlaneGeometry(w, h),
      new THREE.MeshStandardMaterial({
        map: tex, emissiveMap: tex, emissive: new THREE.Color(0xffffff),
        emissiveIntensity: emissive, roughness: 0.4, transparent: true
      })
    );
    m.position.set(x, y, z);
    m.rotation.y = rotY;
    parent.add(m);
    return m;
  }

  // Helper: Ghanaian-modern hipped roof — terracotta tiers with flared eaves
  // and a light dusting of snow on the upper tiers.
  addHippedRoof(cx, y, cz, w, d, levels, rise, parent, overhang = 0.45) {
    for (let i = 0; i < levels; i++) {
      const u = i / levels;
      const rw = (w + overhang * 2) * (1 - u * 0.92);
      const rd = (d + overhang * 2) * (1 - u * 0.92);
      const mat = i === 0 ? this.mat.terracottaDark : (i >= levels - 2 ? this.mat.snow : this.mat.terracotta);
      this.addBox(cx - rw / 2, y + u * rise, cz - rd / 2, rw, rise / levels + 0.03, rd, mat, parent);
    }
  }

  // ------------------------------------------------------------------------
  // 1. BALME LIBRARY (replaces the Gothic cathedral, same plot)
  // ------------------------------------------------------------------------
  buildGothicCathedral() {
    if (!UG_VILLAGE_THEME) return super.buildGothicCathedral();
    const grp = new THREE.Group();
    const angle = -28 * (Math.PI / 180);
    const radius = 25.6;
    const cx = Math.cos(angle) * radius;
    const cz = Math.sin(angle) * radius;
    grp.position.set(cx, 0, cz);
    grp.rotation.y = Math.atan2(-cx, -cz);
    grp.scale.setScalar(1.05);
    this.cityGroup.add(grp);
    this.balmeGroup = grp;

    const P = this.mat.plaster, PS = this.mat.plasterShade;

    // Raised forecourt & steps
    this.addBox(-6.4, 0, -2.6, 12.8, 0.22, 7.6, this.mat.stoneLight, grp);
    for (let s = 0; s < 3; s++) {
      this.addBox(-2.2 - s * 0.2, 0.22 - s * 0.07, 3.2 + s * 0.32, 4.4 + s * 0.4, 0.08, 0.34, this.mat.stoneLight, grp);
    }

    // Side wings (two storeys) with hipped terracotta roofs
    [-1, 1].forEach(side => {
      const wx = side * 3.9;
      this.addBox(wx - 2.2, 0.22, -2.2, 4.4, 3.4, 4.2, P, grp);
      // Floor band
      this.addBox(wx - 2.25, 1.85, -2.25, 4.5, 0.16, 4.3, PS, grp);
      // Window rows (front)
      for (let i = 0; i < 4; i++) {
        const x = wx - 1.65 + i * 1.1;
        this.addBox(x - 0.28, 0.75, 2.02, 0.56, 0.85, 0.06, this.mat.window, grp);
        this.addBox(x - 0.28, 2.35, 2.02, 0.56, 0.85, 0.06, this.mat.window, grp);
        // brise-soleil fins
        this.addBox(x + 0.36, 0.5, 2.0, 0.08, 3.0, 0.22, PS, grp);
      }
      this.addHippedRoof(wx, 3.62, 0, 4.4, 4.2, 6, 1.1, grp);
    });

    // Central block (three storeys) with colonnaded entrance
    this.addBox(-1.75, 0.22, -2.6, 3.5, 4.9, 5.0, P, grp);
    for (let i = 0; i < 4; i++) {
      const x = -1.35 + i * 0.9;
      this.addBox(x - 0.13, 0.22, 2.4, 0.26, 2.3, 0.26, P, grp);
    }
    this.addBox(-1.75, 2.5, 2.25, 3.5, 0.24, 0.6, PS, grp);
    this.addBox(-1.1, 0.22, 2.42, 2.2, 1.9, 0.06, this.mat.window, grp);
    for (let i = 0; i < 3; i++) {
      this.addBox(-1.3 + i * 0.95, 3.1, 2.42, 0.7, 1.1, 0.06, this.mat.window, grp);
    }
    this.addHippedRoof(0, 5.12, -0.1, 3.5, 5.0, 6, 1.0, grp, 0.5);

    // Name board over entrance
    this.addPlane(UGTex.plaque(["BALME LIBRARY", "UNIVERSITY OF GHANA"], 512, 128), 2.9, 0.72, 0, 2.95, 2.58, grp, 0, 1.0);

    // Clock tower rising through the centre
    const tw = 1.7, tH = 9.2;
    this.addBox(-tw / 2, 5.0, -0.6 - tw / 2, tw, tH - 5.0, tw, P, grp);
    // vertical slit windows
    this.addBox(-0.14, 5.8, -0.6 + tw / 2 + 0.01, 0.28, 1.6, 0.05, this.mat.window, grp);
    // clock faces on all four sides
    const clockY = tH - 0.9;
    [[0, -0.6 + tw / 2 + 0.06, 0], [0, -0.6 - tw / 2 - 0.06, Math.PI], [tw / 2 + 0.06, -0.6, Math.PI / 2], [-tw / 2 - 0.06, -0.6, -Math.PI / 2]]
      .forEach(([fx, fz, ry]) => {
        const face = new THREE.Mesh(new THREE.CircleGeometry(0.62, 24), this.mat.clock);
        face.position.set(fx, clockY, fz);
        face.rotation.y = ry;
        grp.add(face);
      });
    this.addGlow(0, clockY, -0.6 + tw / 2 + 0.4, 2.6, grp, this.texGlowGold, 0.5);
    const clkLight = new THREE.PointLight(0xffd244, 2.0, 8);
    clkLight.position.set(0, clockY, 1.2);
    grp.add(clkLight);
    // Two-tier flared pagoda-style roof
    this.addHippedRoof(0, tH, -0.6, tw, tw, 4, 0.5, grp, 0.5);
    this.addBox(-0.55, tH + 0.55, -1.15, 1.1, 0.6, 1.1, P, grp);
    this.addHippedRoof(0, tH + 1.15, -0.6, 1.1, 1.1, 7, 1.3, grp, 0.4);
    this.addBox(-0.04, tH + 2.4, -0.64, 0.08, 0.5, 0.08, this.mat.ugGold, grp);

    // Christmas dressing: wreath over door, fairy lights on eaves, small tree
    const wreath = new THREE.Mesh(new THREE.TorusGeometry(0.42, 0.11, 8, 18), this.mat.wreath);
    wreath.position.set(0, 4.3, 2.47);
    grp.add(wreath);
    this.addBox(-0.12, 4.62, 2.5, 0.24, 0.2, 0.1, this.mat.red, grp);
    for (let i = 0; i <= 30; i++) {
      const bx = -6.3 + (i / 30) * 12.6;
      if (Math.abs(bx) < 1.9) continue;
      const b = new THREE.Mesh(this.bulbGeo, this.bulbMats[i % this.bulbMats.length]);
      b.position.set(bx, 3.55, 2.62);
      grp.add(b);
    }
    const portalLight = new THREE.PointLight(0xffb030, 3.6, 13, 1.4);
    portalLight.position.set(0, 1.6, 4.2);
    grp.add(portalLight);
    this.addGroundGlow(0, 4.4, 9.5, grp);
  }

  // ------------------------------------------------------------------------
  // 2. Re-skin the old alpine clock tower as a white campus tower
  // ------------------------------------------------------------------------
  buildClockTower() {
    if (!UG_VILLAGE_THEME) return super.buildClockTower();
    const swap = { stone: this.mat.stone, stoneLight: this.mat.stoneLight };
    this.mat.stone = this.mat.plaster;
    this.mat.stoneLight = this.mat.plasterShade;
    super.buildClockTower();
    this.mat.stone = swap.stone;
    this.mat.stoneLight = swap.stoneLight;
  }

  // ------------------------------------------------------------------------
  // 3. LEGON MAIN GATE (recolours the welcome arch + adds plaques)
  // ------------------------------------------------------------------------
  buildEntranceBoulevardAndArchway() {
    if (!UG_VILLAGE_THEME) {
      super.buildEntranceBoulevardAndArchway();
      this.setArchwayText("MERRY CHRISTMAS");
      return;
    }
    const before = new Set(this.cityGroup.children);
    super.buildEntranceBoulevardAndArchway();
    const arch = this.cityGroup.children.find(
      ch => !before.has(ch) && ch.isGroup && Math.abs(ch.position.z - 47.0) < 0.01 && Math.abs(ch.position.x) < 0.01
    );
    this.setArchwayText("MERRY CHRISTMAS, LEGON");
    if (!arch) return;
    this.gateGroup = arch;
    arch.traverse(o => {
      if (!o.isMesh) return;
      if (o.material === this.mat.stoneLight) o.material = this.mat.plaster;
      else if (o.material === this.mat.stoneDark) o.material = this.mat.plasterShade;
      else if (o.material === this.mat.woodDark) o.material = this.mat.ugNavy;
      else if (o.material === this.mat.roofDark) o.material = this.mat.terracotta;
      else if (o.material === this.mat.red) o.material = this.mat.ugGold;
    });
    // Gate plaques on both pillars (front and back)
    const plaqueTex = UGTex.plaque(["UNIVERSITY", "OF GHANA", "LEGON · 1948"], 256, 320);
    const mottoTex = UGTex.plaque(["INTEGRI", "PROCEDAMUS"], 256, 220);
    [-4.35, 4.35].forEach(px => {
      this.addPlane(plaqueTex, 0.86, 1.08, px, 2.9, 0.52, arch, 0, 1.1);
      this.addPlane(mottoTex, 0.86, 0.74, px, 2.9, -0.52, arch, Math.PI, 1.1);
    });
    // Gold strip under the banner
    this.addBox(-3.9, 5.74, 0.29, 7.8, 0.08, 0.04, this.mat.ugGold, arch);
  }

  // ------------------------------------------------------------------------
  // 4. LEGON HILL + GREAT HALL (behind the northern village)
  // ------------------------------------------------------------------------
  buildMountainsAndPineHills() {
    if (!UG_VILLAGE_THEME) return super.buildMountainsAndPineHills();
    const before = new Set(this.cityGroup.children);
    super.buildMountainsAndPineHills();
    // Clear any random peaks that landed on the Legon Hill site
    this.cityGroup.children
      .filter(ch => !before.has(ch) && Math.hypot(ch.position.x - GREAT_HALL_POS.x, ch.position.z - GREAT_HALL_POS.z) < 26)
      .forEach(ch => this.cityGroup.remove(ch));
    this.buildGreatHall();
  }

  buildGreatHall() {
    const grp = new THREE.Group();
    grp.position.set(GREAT_HALL_POS.x, 0, GREAT_HALL_POS.z);
    this.cityGroup.add(grp);
    this.greatHallGroup = grp;

    // Stepped snowy hill (Legon Hill)
    const hillSteps = 6;
    const top = 4.2;
    for (let s = 0; s < hillSteps; s++) {
      const u = s / hillSteps;
      const w = 40 * (1 - u * 0.55);
      const d = 26 * (1 - u * 0.5);
      this.addBox(-w / 2, s * (top / hillSteps), -d / 2, w, top / hillSteps + 0.04, d, s % 2 ? this.mat.snow : this.mat.snowShadow, grp);
    }
    // Grand stairway up the south face
    for (let s = 0; s < 12; s++) {
      const y = s * (top / 12);
      this.addBox(-2.6, y, 13 - s * 0.62 - 0.62, 5.2, top / 12 + 0.02, 0.66, this.mat.stoneLight, grp);
    }
    [-3.0, 3.0].forEach(x => {
      for (let s = 0; s < 3; s++) this.placeStreetLamp(x, 12 - s * 3.2, false);
    });

    const base = top;
    const P = this.mat.plaster, PS = this.mat.plasterShade;
    const hw = 14, hd = 7.5, hh = 5.2;

    // Main auditorium block
    this.addBox(-hw / 2, base, -hd / 2 - 1.5, hw, hh, hd, P, grp);
    this.addHippedRoof(0, base + hh, -1.5, hw, hd, 8, 2.0, grp, 0.6);

    // Front loggia / colonnade
    this.addBox(-hw / 2 + 0.6, base, hd / 2 - 1.5, hw - 1.2, 0.25, 2.2, this.mat.stoneLight, grp);
    for (let i = 0; i < 9; i++) {
      const x = -hw / 2 + 1.2 + i * ((hw - 2.4) / 8);
      this.addBox(x - 0.18, base + 0.25, hd / 2 + 0.3, 0.36, 3.4, 0.36, P, grp);
    }
    this.addBox(-hw / 2 + 0.6, base + 3.65, hd / 2 - 1.5, hw - 1.2, 0.4, 2.3, PS, grp);
    this.addHippedRoof(0, base + 4.05, hd / 2 - 0.4, hw - 1.2, 2.2, 4, 0.6, grp, 0.35);
    // Tall glowing windows behind the colonnade
    for (let i = 0; i < 8; i++) {
      const x = -hw / 2 + 1.55 + i * ((hw - 3.1) / 7);
      this.addBox(x - 0.32, base + 0.6, hd / 2 - 1.47, 0.64, 2.6, 0.06, this.mat.window, grp);
    }
    // Side windows
    [-hw / 2 - 0.03, hw / 2 - 0.03].forEach(x => {
      for (let i = 0; i < 4; i++) this.addBox(x, base + 1.3, -4.8 + i * 1.6, 0.06, 2.4, 0.7, this.mat.window, grp);
    });

    // Name board
    this.addPlane(UGTex.plaque(["THE GREAT HALL", "UNIVERSITY OF GHANA"], 640, 140), 4.6, 1.0, 0, base + 3.05, hd / 2 + 0.72, grp, 0, 1.1);

    // Slender clock tower on the east flank
    const tx = hw / 2 + 2.2, tz = -1.0, tw = 2.0, th = 15;
    this.addBox(tx - tw / 2, base, tz - tw / 2, tw, th, tw, P, grp);
    for (let k = 0; k < 4; k++) {
      this.addBox(tx - tw / 2 - 0.08, base + 3 + k * 3, tz - tw / 2 - 0.08, tw + 0.16, 0.18, tw + 0.16, PS, grp);
    }
    const cy = base + th - 1.3;
    [[tx, tz + tw / 2 + 0.06, 0], [tx, tz - tw / 2 - 0.06, Math.PI], [tx + tw / 2 + 0.06, tz, Math.PI / 2], [tx - tw / 2 - 0.06, tz, -Math.PI / 2]]
      .forEach(([fx, fz, ry]) => {
        const face = new THREE.Mesh(new THREE.CircleGeometry(0.75, 24), this.mat.clock);
        face.position.set(fx, cy, fz);
        face.rotation.y = ry;
        grp.add(face);
      });
    this.addHippedRoof(tx, base + th, tz, tw, tw, 7, 2.2, grp, 0.4);
    this.addBox(tx - 0.05, base + th + 2.2, tz - 0.05, 0.1, 0.7, 0.1, this.mat.ugGold, grp);
    this.addGlow(tx, cy, tz + 1.4, 3.2, grp, this.texGlowGold, 0.5);

    // Christmas: big gold star tree beside the stairs, fairy lights along colonnade
    for (let i = 0; i <= 40; i++) {
      const bx = -hw / 2 + 0.7 + (i / 40) * (hw - 1.4);
      const b = new THREE.Mesh(this.bulbGeo, this.bulbMats[i % this.bulbMats.length]);
      b.scale.setScalar(1.6);
      b.position.set(bx, base + 3.6, hd / 2 + 0.62);
      grp.add(b);
    }
    const hallLight = new THREE.PointLight(0xffb84a, 5.5, 26, 1.3);
    hallLight.position.set(0, base + 2.5, hd / 2 + 4);
    grp.add(hallLight);
    this.addGroundGlow(0, hd / 2 + 2.5, 16, grp, base + 0.06);
    this.addGlow(0, base + 2.2, hd / 2 + 1.2, 9, grp, this.texGlowWarm, 0.4);
  }

  // ------------------------------------------------------------------------
  // 5. HALLS OF RESIDENCE — floating labels above each village
  // ------------------------------------------------------------------------
  buildCity() {
    super.buildCity();
    if (!UG_VILLAGE_THEME) return;
    const beamGeo = new THREE.CylinderGeometry(0.35, 0.9, 1, 16, 1, true);
    UG_HALLS.forEach(hall => {
      const tex = UGTex.hallLabel(hall);
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex, transparent: true, depthWrite: false }));
      const y = 12.5;
      // Soft gold light beam anchoring the label to its hall
      const beam = new THREE.Mesh(beamGeo, new THREE.MeshBasicMaterial({
        color: hall.color ? 0xff6a5a : 0xffd66b, transparent: true, opacity: 0.16,
        blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
      }));
      beam.scale.set(1, y - 1.4, 1);
      beam.position.set(hall.x, (y - 1.4) / 2, hall.z);
      this.cityGroup.add(beam);
      sp.position.set(hall.x, y, hall.z);
      sp.scale.set(13.5, 13.5 * (300 / 1024), 1);
      sp.renderOrder = 10;
      this.cityGroup.add(sp);
      this.hallLabels.push({ sprite: sp, baseY: y, phase: Math.random() * TAU });
    });
    // Label for the Great Hall too
    const ghTex = UGTex.hallLabel({ name: "The Great Hall", tag: "Legon Hill", color: UG.navy });
    const gh = new THREE.Sprite(new THREE.SpriteMaterial({ map: ghTex, transparent: true, depthWrite: false }));
    gh.position.set(GREAT_HALL_POS.x, 28, GREAT_HALL_POS.z);
    gh.scale.set(15, 15 * (300 / 1024), 1);
    this.cityGroup.add(gh);
    this.hallLabels.push({ sprite: gh, baseY: 28, phase: 1.3 });
  }

  updateNewScenes(dt) {
    super.updateNewScenes(dt);
    for (const l of this.hallLabels) {
      l.sprite.position.y = l.baseY + Math.sin(this.time * 1.2 + l.phase) * 0.35;
    }
  }

  // ------------------------------------------------------------------------
  // 6. HUD zone names & camera presets
  // ------------------------------------------------------------------------
  getCurrentZoneName() {
    const p = this.camera.position;
    if (!UG_VILLAGE_THEME) {
      if (p.y > 58) return "🦅 Bird's-eye: the whole valley";
      if (Math.hypot(p.x + 42, p.z + 42) < 20) return "🏰 Crystal Ice Castle";
      if (Math.hypot(p.x - 42, p.z + 42) < 21) return "⛷ Ski Slope & Chairlift";
      if (Math.hypot(p.x + 40, p.z - 40) < 20) return "🦌 Windmill & Reindeer Ranch";
      if (Math.hypot(p.x - 40, p.z - 40) < 20) return "🎠 Gingerbread Village & Carousel";
      if (Math.hypot(p.x + 54, p.z) < 22) return "⛸ Ice Lake Village & Bridge";
      if (Math.hypot(p.x - 54, p.z) < 22) return "🎡 Fairground & Ferris Wheel";
      if (Math.hypot(p.x, p.z + 54) < 22) return "🚂 Santa's Workshop & Station";
      if (Math.abs(p.x) < 15 && p.z > 34) return "⛩ Christmas Archway Street";
      if (Math.hypot(p.x - 21.8, p.z + 11.6) < 11) return "⛪ Gothic Cathedral";
      if (Math.hypot(p.x + 21.0, p.z + 11.2) < 9) return "🕰 Old Clock Tower";
      if (Math.hypot(p.x, p.z) < 15) return "🎄 Christmas Tree Square";
      if (Math.hypot(p.x, p.z) < 37) return "🏘 Old Town";
      return "🏔 Snowy Valley";
    }
    if (p.y > 58) return "🦅 Bird's-eye: all of Legon";
    if (Math.hypot(p.x - GREAT_HALL_POS.x, p.z - GREAT_HALL_POS.z) < 22) return "🎓 The Great Hall · Legon Hill";
    for (const h of UG_HALLS) {
      if (Math.hypot(p.x - h.x, p.z - h.z) < h.r) return `${h.icon} ${h.name}`;
    }
    if (Math.abs(p.x) < 15 && p.z > 34) return "🚪 Main Gate · University Avenue";
    if (Math.hypot(p.x - 22.6, p.z + 12.0) < 11) return "📚 Balme Library";
    if (Math.hypot(p.x + 21.0, p.z + 11.2) < 9) return "🕰 Campus Clock Tower";
    if (Math.hypot(p.x, p.z) < 15) return "🎄 Christmas Tree Square";
    if (Math.hypot(p.x, p.z) < 37) return "🏘 Central Campus";
    return "❄️ Legon in the snow";
  }

  flyToPreset(presetName) {
    if (!UG_VILLAGE_THEME && !this.realMode) {
      if (presetName === "balme") return super.flyToPreset("cathedral");
      if (presetName === "greathall") return super.flyToPreset("overview");
      return super.flyToPreset(presetName);
    }
    const extra = {
      balme:     { pos: new THREE.Vector3(4.0, 8.0, 5.0),    target: new THREE.Vector3(22.6, 5.0, -12.0) },
      greathall: { pos: new THREE.Vector3(-13.0, 15.0, -63.0), target: new THREE.Vector3(2.0, 8.0, -88.0) }
    };
    if (extra[presetName]) {
      if (this.freeFly) this.setFreeFly(false);
      this.walkthroughActive = false;
      this.autoRotate = false;
      const p = extra[presetName];
      this.camFlight = {
        startPos: this.camera.position.clone(),
        endPos: p.pos.clone(),
        startTarget: this.controls ? this.controls.target.clone() : new THREE.Vector3(0, 3, 0),
        endTarget: p.target.clone(),
        t: 0,
        duration: 1.35
      };
      return;
    }
    if (presetName === "cathedral") return this.flyToPreset("balme");
    super.flyToPreset(presetName);
  }
}

window.LegonChristmas3D = LegonChristmas3D;
window.UG_HALLS = UG_HALLS;

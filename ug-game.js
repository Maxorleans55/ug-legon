/* ==========================================================================
   UG-GAME.JS — "Gift Hunt", the Christmas at Legon game
   - A start screen with Play / Explore / Levels / Leaderboard
   - Third-person player you walk, run and jump with (keyboard or touch joystick)
   - 8 levels: 4 in the Christmas village, then 4 on the real campus (Real Legon)
   - Gifts, golden star gifts and clocks (+time), combos, radar, time bonus
   - Online leaderboard through an optional Cloudflare Worker
     (tools/leaderboard-worker.js), with best scores kept on the device as well
   Everything is built from code: no extra models, images or sounds to licence.
   ========================================================================== */

const UG_GAME_CONFIG = {
  // URL of your deployed leaderboard Worker, e.g. "https://ug-leaderboard.<you>.workers.dev".
  // Leave empty to keep scores on each device only.
  leaderboard: ""
};

const UG_GAME_LEVELS = [
  { id: 1, world: "village", name: "Tree Square", sub: "Warm up around the great Christmas tree",
    gifts: 8, stars: 0, clocks: 1, time: 60, region: { r0: 9, r1: 33 }, start: [0, 24] },
  { id: 2, world: "village", name: "Ice Lake & Fairground", sub: "Skate west, ride east",
    gifts: 10, stars: 1, clocks: 2, time: 85, region: { r0: 18, r1: 74, zMax: 26 }, start: [0, 24] },
  { id: 3, world: "village", name: "Santa's Workshop", sub: "The North side: workshop, castle and ski slope",
    gifts: 12, stars: 1, clocks: 2, time: 95, region: { r0: 22, r1: 78, zMaxNorth: -8 }, start: [0, -26] },
  { id: 4, world: "village", name: "The Whole Valley", sub: "Every corner of the village",
    gifts: 15, stars: 2, clocks: 3, time: 125, region: { r0: 8, r1: 80 }, start: [0, 30] },
  { id: 5, world: "real", name: "Balme Library", sub: "The real campus: around the main library",
    landmark: ["balme", "greathall"], radius: 42, gifts: 8, stars: 1, clocks: 1, time: 90 },
  { id: 6, world: "real", name: "The Great Hall", sub: "Up on Legon Hill",
    landmark: ["greathall", "balme"], radius: 46, gifts: 10, stars: 1, clocks: 2, time: 100 },
  { id: 7, world: "real", name: "Commonwealth Hall", sub: "Vandal City",
    landmark: ["fairground", "icelake", "balme"], radius: 48, gifts: 12, stars: 1, clocks: 2, time: 110 },
  { id: 8, world: "real", name: "Akuafo & Legon Hall", sub: "The final hunt",
    landmark: ["workshop", "icelake", "balme"], radius: 55, gifts: 15, stars: 2, clocks: 3, time: 135 }
];

// Movement and camera feel for each world (Real Legon is 1 unit = 5 m, so things are smaller)
const UG_GAME_WORLD = {
  village: { scale: 1.25, run: 8.2, sprint: 13, jump: 8.2, gravity: 24, radius: 0.38, camDist: 6.8, camMin: 3, camMax: 14,
             lookH: 1.5, pickR: 1.5, giftScale: 1.0, beam: 26, bound: 84, radar: 70, metres: 1 },
  real:    { scale: 0.62, run: 6.2, sprint: 10, jump: 5.6, gravity: 17, radius: 0.22, camDist: 5.6, camMin: 2, camMax: 10,
             lookH: 0.9, pickR: 1.0, giftScale: 0.7, beam: 40, bound: 1.55, radar: 55, metres: 5 }
};

const UG_GAME_POINTS = { gift: 100, star: 500, clock: 50, timeBonus: 20, comboWindow: 4, comboMax: 5, clockSeconds: 8 };

/* ---------------------------------------------------------------- scores */
const UGScores = {
  key: "ug-game-scores-v1",
  local() {
    try { return JSON.parse(localStorage.getItem(this.key) || "[]"); } catch (e) { return []; }
  },
  saveLocal(entry) {
    const list = this.local();
    list.push(entry);
    list.sort((a, b) => b.score - a.score);
    try { localStorage.setItem(this.key, JSON.stringify(list.slice(0, 20))); } catch (e) { /* storage full or blocked */ }
    return list.findIndex(e => e === entry) + 1;
  },
  online() { return !!UG_GAME_CONFIG.leaderboard; },
  async request(path, opts = {}) {
    const ctl = new AbortController();
    const t = setTimeout(() => ctl.abort(), 7000);
    try {
      const r = await fetch(UG_GAME_CONFIG.leaderboard.replace(/\/$/, "") + path, { ...opts, signal: ctl.signal });
      const j = await r.json().catch(() => ({}));
      if (!r.ok) throw new Error(j.error || "HTTP " + r.status);
      return j;
    } finally { clearTimeout(t); }
  },
  async top(limit = 10) {
    if (!this.online()) return { scores: this.local().slice(0, limit), online: false };
    try {
      const j = await this.request("/scores?limit=" + limit);
      return { scores: j.scores || [], online: true };
    } catch (e) {
      return { scores: this.local().slice(0, limit), online: false, error: true };
    }
  },
  async submit(entry) {
    const localRank = this.saveLocal(entry);
    if (!this.online()) return { rank: localRank, online: false };
    try {
      const j = await this.request("/scores", {
        method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(entry)
      });
      return { rank: j.rank, online: true };
    } catch (e) {
      return { rank: localRank, online: false, error: e.message };
    }
  }
};

/* ---------------------------------------------------------------- sound effects (Web Audio, generated) */
const UGSfx = {
  ctx: null,
  on: true,
  init() {
    if (this.ctx) return;
    const AC = window.AudioContext || window.webkitAudioContext;
    if (AC) { try { this.ctx = new AC(); } catch (e) { this.ctx = null; } }
  },
  tone(freq, start, dur, type = "sine", vol = 0.18) {
    const c = this.ctx; if (!c || !this.on) return;
    if (c.state === "suspended") c.resume();
    const o = c.createOscillator(), g = c.createGain();
    o.type = type; o.frequency.value = freq;
    const t = c.currentTime + start;
    g.gain.setValueAtTime(0.0001, t);
    g.gain.exponentialRampToValueAtTime(vol, t + 0.015);
    g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    o.connect(g); g.connect(c.destination);
    o.start(t); o.stop(t + dur + 0.05);
  },
  gift(combo) { const b = 660 * Math.pow(1.06, Math.min(combo, 8)); this.tone(b, 0, 0.12, "triangle"); this.tone(b * 1.5, 0.07, 0.18, "triangle"); },
  star() { [880, 1108, 1318, 1760].forEach((f, i) => this.tone(f, i * 0.06, 0.25, "sine", 0.16)); },
  clock() { this.tone(988, 0, 0.1, "square", 0.07); this.tone(1318, 0.1, 0.16, "square", 0.07); },
  beep(hi) { this.tone(hi ? 1046 : 523, 0, hi ? 0.35 : 0.16, "square", 0.08); },
  tick() { this.tone(1500, 0, 0.04, "square", 0.04); },
  jump() { this.tone(330, 0, 0.09, "triangle", 0.07); this.tone(495, 0.04, 0.08, "triangle", 0.05); },
  win() { [523, 659, 784, 1046, 784, 1046].forEach((f, i) => this.tone(f, i * 0.12, 0.3, "triangle", 0.14)); },
  lose() { [523, 466, 415, 349].forEach((f, i) => this.tone(f, i * 0.18, 0.35, "sawtooth", 0.06)); }
};

/* ---------------------------------------------------------------- collision for the Christmas village */
// Upright meshes near the ground become oriented rectangles with a height range.
// Meshes that later move (villagers, carousel, train...) are detected and dropped.
const UGVillageCollide = {
  built: false,
  cell: 4,
  build(group) {
    group.updateMatrixWorld(true);
    const box = new THREE.Box3(), list = [], grid = new Map();
    const e = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(), c = new THREE.Vector3();
    group.traverse(o => {
      if (!o.isMesh || o.isInstancedMesh || o.isSprite || !o.geometry) return;
      let vis = true; for (let p = o; p; p = p.parent) if (!p.visible) { vis = false; break; }
      if (!vis) return;
      const m = o.material;
      if (m && (m.blending === THREE.AdditiveBlending || (m.transparent && m.opacity < 0.35))) return;
      const g = o.geometry;
      if (!g.boundingBox) g.computeBoundingBox();
      box.copy(g.boundingBox).applyMatrix4(o.matrixWorld);
      const sx = box.max.x - box.min.x, sy = box.max.y - box.min.y, sz = box.max.z - box.min.z;
      if (sy < 0.22 || box.max.y < 0.3 || box.min.y > 1.7 || sx > 30 || sz > 30) return;
      if (sx < 0.06 && sz < 0.06) return;
      o.matrixWorld.decompose(c, q, s);
      const up = new THREE.Vector3(0, 1, 0).applyQuaternion(q);
      let ent;
      const lb = g.boundingBox;
      if (up.y > 0.96) {
        const ux = new THREE.Vector3(1, 0, 0).applyQuaternion(q); ux.y = 0; ux.normalize();
        const center = new THREE.Vector3((lb.min.x + lb.max.x) / 2, (lb.min.y + lb.max.y) / 2, (lb.min.z + lb.max.z) / 2).applyMatrix4(o.matrixWorld);
        ent = { cx: center.x, cz: center.z, ux: ux.x, uz: ux.z, hx: (lb.max.x - lb.min.x) / 2 * s.x, hz: (lb.max.z - lb.min.z) / 2 * s.z };
      } else {
        ent = { cx: (box.min.x + box.max.x) / 2, cz: (box.min.z + box.max.z) / 2, ux: 1, uz: 0, hx: sx / 2, hz: sz / 2 };
      }
      if (ent.hx < 0.03 || ent.hz < 0.03) return;
      ent.y0 = box.min.y; ent.y1 = box.max.y; ent.mesh = o;
      ent.snap = [o.matrixWorld.elements[12], o.matrixWorld.elements[14], o.matrixWorld.elements[0], o.matrixWorld.elements[2]];
      ent.dead = false;
      list.push(ent);
      const rr = Math.hypot(ent.hx, ent.hz);
      for (let gx = Math.floor((ent.cx - rr) / this.cell); gx <= Math.floor((ent.cx + rr) / this.cell); gx++)
        for (let gz = Math.floor((ent.cz - rr) / this.cell); gz <= Math.floor((ent.cz + rr) / this.cell); gz++) {
          const k = gx + "," + gz; if (!grid.has(k)) grid.set(k, []); grid.get(k).push(ent);
        }
    });
    this.list = list; this.grid = grid; this.built = true;
    return list.length;
  },
  // Drop anything that has moved since it was indexed
  pruneMoving() {
    let n = 0;
    for (const ent of this.list) {
      if (ent.dead) continue;
      const el = ent.mesh.matrixWorld.elements;
      if (Math.abs(el[12] - ent.snap[0]) > 0.01 || Math.abs(el[14] - ent.snap[1]) > 0.01 ||
          Math.abs(el[0] - ent.snap[2]) > 0.001 || Math.abs(el[2] - ent.snap[3]) > 0.001) { ent.dead = true; n++; }
    }
    return n;
  },
  near(x, z) {
    const out = [];
    const gx = Math.floor(x / this.cell), gz = Math.floor(z / this.cell);
    for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) {
      const l = this.grid.get((gx + i) + "," + (gz + j));
      if (l) for (const e of l) if (!e.dead && out.indexOf(e) < 0) out.push(e);
    }
    return out;
  },
  local(e, x, z) {
    const dx = x - e.cx, dz = z - e.cz;
    return [dx * e.ux + dz * e.uz, -dx * e.uz + dz * e.ux];
  },
  // Highest walkable top under (x,z) that is not above y + step
  groundAt(x, z, y, step) {
    let g = 0;
    for (const e of this.near(x, z)) {
      if (e.y1 > y + step || e.y1 <= g) continue;
      const [lx, lz] = this.local(e, x, z);
      if (Math.abs(lx) <= e.hx && Math.abs(lz) <= e.hz) g = e.y1;
    }
    return g;
  },
  // Push a circle (x,z,r) standing at height y with body height h out of obstacles
  resolve(p, r, h, step) {
    for (let pass = 0; pass < 2; pass++) {
      for (const e of this.near(p.x, p.z)) {
        if (e.y1 <= p.y + step || e.y0 >= p.y + h) continue;
        const [lx, lz] = this.local(e, p.x, p.z);
        const qx = Math.max(-e.hx, Math.min(e.hx, lx)), qz = Math.max(-e.hz, Math.min(e.hz, lz));
        let dx = lx - qx, dz = lz - qz, d = Math.hypot(dx, dz);
        let px, pz;
        if (d > 1e-5) {
          if (d >= r) continue;
          const push = r - d; px = dx / d * push; pz = dz / d * push;
        } else {
          const ox = e.hx - Math.abs(lx) + r, oz = e.hz - Math.abs(lz) + r;
          if (ox < oz) { px = Math.sign(lx || 1) * ox; pz = 0; } else { px = 0; pz = Math.sign(lz || 1) * oz; }
        }
        p.x += px * e.ux - pz * e.uz;
        p.z += px * e.uz + pz * e.ux;
      }
    }
  },
  blocked(x, z, y, r, h) {
    for (const e of this.near(x, z)) {
      if (e.y1 <= y + 0.05 || e.y0 >= y + h) continue;
      const [lx, lz] = this.local(e, x, z);
      if (Math.abs(lx) <= e.hx + r && Math.abs(lz) <= e.hz + r) return true;
    }
    return false;
  }
};

/* ---------------------------------------------------------------- the game */
const UGGame = {
  state: "menu",          // menu | loading | countdown | play | paused | done
  progressKey: "ug-game-progress-v1",

  progress() {
    try { return Object.assign({ unlocked: 1, best: {} }, JSON.parse(localStorage.getItem(this.progressKey) || "{}")); }
    catch (e) { return { unlocked: 1, best: {} }; }
  },
  saveProgress(p) { try { localStorage.setItem(this.progressKey, JSON.stringify(p)); } catch (e) { /* ignore */ } },
  icon(n) { return window.UGIcons ? UGIcons.svg(n) : ""; },
  esc(s) { return String(s).replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]); },
  isTouch() { return window.UGResponsive ? UGResponsive.isTouch : ("ontouchstart" in window); },

  /* ---------- DOM ---------- */
  buildDom() {
    const css = document.createElement("style");
    css.textContent = `
      body.gg-playing .ui-layer, body.gg-playing .guide-fab, body.gg-playing .guide-panel, body.gg-playing .guide-caption,
      body.gg-playing .santa-cta, body.gg-playing .ug-photo-card, body.gg-playing .ug-install, body.gg-playing .hint-badge { display: none !important; }
      body.gg-playing .osm-attrib { bottom: 6px; left: 50%; transform: translateX(-50%); font-size: .58rem; opacity: .75; }
      body.gg-menu .ui-layer, body.gg-menu .guide-fab, body.gg-menu .guide-caption { opacity: 0; pointer-events: none; }
      .gg-overlay { position: fixed; inset: 0; z-index: 80; display: none; align-items: center; justify-content: center; padding: 16px;
        background: radial-gradient(ellipse at center, rgba(4,10,28,.45), rgba(2,4,12,.82)); backdrop-filter: blur(3px); }
      .gg-overlay.open { display: flex; }
      .gg-card { width: min(460px, 100%); max-height: calc(100dvh - 32px); overflow-y: auto; padding: 26px 24px 22px; border-radius: 22px; color: #e8eefc;
        background: linear-gradient(160deg, rgba(14,28,64,.94), rgba(6,12,30,.96)); border: 1px solid rgba(232,196,94,.35);
        box-shadow: 0 24px 70px rgba(0,0,0,.55), inset 0 1px 0 rgba(255,255,255,.06); text-align: center; font-family: inherit; }
      .gg-card.wide { width: min(620px, 100%); }
      .gg-logo { width: 74px; height: 74px; margin: 0 auto 6px; display: block; filter: drop-shadow(0 4px 14px rgba(232,196,94,.35)); }
      .gg-kicker { font-size: .7rem; letter-spacing: .32em; color: #c9a43a; font-weight: 700; }
      .gg-title { font-size: 2rem; font-weight: 800; letter-spacing: .02em; margin: 2px 0 4px; color: #fff; }
      .gg-sub { font-size: .9rem; color: #9fb0d4; margin-bottom: 18px; line-height: 1.45; }
      .gg-btns { display: flex; flex-direction: column; gap: 10px; }
      .gg-row { display: flex; gap: 10px; } .gg-row > * { flex: 1; }
      .gg-btn { display: inline-flex; align-items: center; justify-content: center; gap: 9px; padding: 13px 16px; border-radius: 14px; cursor: pointer;
        font: inherit; font-size: .95rem; font-weight: 600; color: #e8eefc; background: rgba(255,255,255,.07); border: 1px solid rgba(255,255,255,.12);
        transition: transform .12s, background .15s; }
      .gg-btn:hover { background: rgba(255,255,255,.13); } .gg-btn:active { transform: scale(.97); }
      .gg-btn.primary { background: linear-gradient(135deg, #f2d27a, #c99a2e); color: #1a1405; border-color: transparent; font-size: 1.05rem; padding: 15px 18px; }
      .gg-btn.primary:hover { filter: brightness(1.08); }
      .gg-btn svg.ico { width: 18px; height: 18px; }
      .gg-btn[disabled] { opacity: .4; cursor: not-allowed; }
      .gg-levels { display: grid; grid-template-columns: repeat(auto-fill, minmax(132px, 1fr)); gap: 10px; margin: 4px 0 16px; }
      .gg-lv { position: relative; text-align: left; padding: 12px; border-radius: 14px; cursor: pointer; color: #e8eefc; font: inherit;
        background: rgba(255,255,255,.06); border: 1px solid rgba(255,255,255,.1); min-height: 92px; }
      .gg-lv:hover:not([disabled]) { border-color: rgba(232,196,94,.6); }
      .gg-lv[disabled] { opacity: .45; cursor: not-allowed; }
      .gg-lv .n { font-size: .68rem; letter-spacing: .14em; color: #c9a43a; font-weight: 700; }
      .gg-lv .t { font-weight: 700; font-size: .9rem; margin: 3px 0; line-height: 1.2; }
      .gg-lv .w { font-size: .7rem; color: #9fb0d4; }
      .gg-lv .b { font-size: .72rem; color: #f2d27a; margin-top: 4px; }
      .gg-lv svg.ico { position: absolute; right: 10px; top: 10px; width: 15px; height: 15px; }
      .gg-section { font-size: .72rem; letter-spacing: .18em; color: #9fb0d4; text-align: left; margin: 6px 2px 8px; font-weight: 700; }
      .gg-table { width: 100%; border-collapse: collapse; margin: 4px 0 14px; font-size: .9rem; }
      .gg-table td { padding: 8px 6px; border-bottom: 1px solid rgba(255,255,255,.07); text-align: left; }
      .gg-table td.r { text-align: right; font-variant-numeric: tabular-nums; font-weight: 700; color: #f2d27a; }
      .gg-table td.k { width: 34px; color: #9fb0d4; font-weight: 700; }
      .gg-table tr.me td { background: rgba(232,196,94,.12); }
      .gg-note { font-size: .76rem; color: #8597bd; margin: -6px 0 14px; line-height: 1.4; }
      .gg-stats { display: grid; grid-template-columns: 1fr auto; gap: 6px 14px; text-align: left; margin: 6px 0 16px; font-size: .92rem; }
      .gg-stats .v { text-align: right; font-weight: 700; font-variant-numeric: tabular-nums; }
      .gg-stats .tot { font-size: 1.15rem; color: #f2d27a; border-top: 1px solid rgba(255,255,255,.12); padding-top: 8px; }
      .gg-input { width: 100%; padding: 12px 14px; border-radius: 12px; border: 1px solid rgba(255,255,255,.18); background: rgba(0,0,0,.3);
        color: #fff; font: inherit; font-size: 1rem; margin-bottom: 10px; box-sizing: border-box; }
      .gg-howto { text-align: left; font-size: .9rem; line-height: 1.55; color: #c8d3ee; margin: 0 0 16px; padding-left: 18px; }
      .gg-howto b { color: #fff; }
      .gg-loading { display: flex; align-items: center; justify-content: center; gap: 10px; color: #c8d3ee; margin: 10px 0 4px; }
      .gg-spin { width: 18px; height: 18px; border-radius: 50%; border: 2px solid rgba(255,255,255,.2); border-top-color: #f2d27a; animation: ggspin .8s linear infinite; }
      @keyframes ggspin { to { transform: rotate(360deg); } }

      .gg-hud { position: fixed; z-index: 50; left: 50%; top: max(12px, env(safe-area-inset-top)); transform: translateX(-50%); display: none;
        align-items: center; gap: 4px; padding: 6px 8px; border-radius: 999px; color: #fff; font-weight: 700; font-variant-numeric: tabular-nums;
        background: rgba(6,12,30,.72); border: 1px solid rgba(255,255,255,.12); backdrop-filter: blur(10px); white-space: nowrap; }
      body.gg-playing .gg-hud { display: flex; }
      .gg-hud .it { display: inline-flex; align-items: center; gap: 6px; padding: 4px 10px; font-size: .95rem; }
      .gg-hud .lvl { font-size: .78rem; color: #c9a43a; letter-spacing: .06em; }
      .gg-hud svg.ico { width: 17px; height: 17px; opacity: .9; }
      .gg-hud .time.low { color: #ff6b6b; animation: ggpulse .5s ease-in-out infinite alternate; }
      @keyframes ggpulse { to { opacity: .55; } }
      .gg-hud .combo { color: #ffd34d; display: none; } .gg-hud .combo.on { display: inline-flex; }
      .gg-stamina { position: absolute; left: 18px; right: 18px; bottom: -5px; height: 3px; border-radius: 2px; background: rgba(255,255,255,.1); overflow: hidden; }
      .gg-stamina i { display: block; height: 100%; width: 100%; background: #6ee7ff; transform-origin: left; }
      .gg-pausebtn { position: fixed; z-index: 51; right: max(14px, env(safe-area-inset-right)); top: max(12px, env(safe-area-inset-top)); display: none;
        width: 44px; height: 44px; border-radius: 50%; align-items: center; justify-content: center; cursor: pointer; color: #fff;
        background: rgba(6,12,30,.72); border: 1px solid rgba(255,255,255,.14); }
      body.gg-playing .gg-pausebtn { display: flex; }
      .gg-radar { position: fixed; z-index: 50; left: max(14px, env(safe-area-inset-left)); top: max(12px, env(safe-area-inset-top)); width: 132px; height: 132px;
        border-radius: 50%; display: none; background: rgba(6,12,30,.6); border: 1px solid rgba(255,255,255,.14); }
      body.gg-playing .gg-radar { display: block; }
      .gg-near { position: fixed; z-index: 50; left: max(14px, env(safe-area-inset-left)); top: calc(max(12px, env(safe-area-inset-top)) + 138px); width: 132px;
        text-align: center; font-size: .72rem; color: #c8d3ee; display: none; text-shadow: 0 1px 3px #000; }
      body.gg-playing .gg-near { display: block; }
      .gg-keys { position: fixed; z-index: 50; left: 50%; bottom: 22px; transform: translateX(-50%); display: none; font-size: .78rem; color: #c8d3ee;
        padding: 7px 14px; border-radius: 999px; background: rgba(6,12,30,.6); border: 1px solid rgba(255,255,255,.1); white-space: nowrap; }
      body.gg-playing:not(.gg-touch) .gg-keys { display: block; }
      .gg-big { position: fixed; z-index: 52; left: 50%; top: 40%; transform: translate(-50%, -50%) scale(.6); opacity: 0; pointer-events: none;
        font-size: clamp(3rem, 12vw, 7rem); font-weight: 900; color: #fff; text-shadow: 0 6px 30px rgba(0,0,0,.6), 0 0 26px rgba(242,210,122,.6);
        transition: transform .35s cubic-bezier(.2,1.6,.4,1), opacity .25s; text-align: center; white-space: nowrap; }
      .gg-big.show { opacity: 1; transform: translate(-50%, -50%) scale(1); }
      .gg-big small { display: block; font-size: .22em; font-weight: 600; letter-spacing: .1em; color: #c9d6f5; margin-top: 6px; }
      .gg-float { position: fixed; z-index: 49; pointer-events: none; font-weight: 900; font-size: 1.25rem; color: #fff; transform: translate(-50%, -50%);
        text-shadow: 0 2px 8px rgba(0,0,0,.7); white-space: nowrap; }
      .gg-joy { position: fixed; z-index: 51; left: max(18px, env(safe-area-inset-left)); bottom: max(22px, env(safe-area-inset-bottom)); width: 132px; height: 132px;
        border-radius: 50%; display: none; touch-action: none; background: rgba(255,255,255,.07); border: 2px solid rgba(255,255,255,.18); }
      .gg-joy i { position: absolute; left: 50%; top: 50%; width: 58px; height: 58px; margin: -29px 0 0 -29px; border-radius: 50%;
        background: rgba(242,210,122,.55); border: 2px solid rgba(255,255,255,.5); }
      .gg-tbtns { position: fixed; z-index: 51; right: max(18px, env(safe-area-inset-right)); bottom: max(26px, env(safe-area-inset-bottom)); display: none; gap: 14px; align-items: flex-end; }
      .gg-tbtn { width: 70px; height: 70px; border-radius: 50%; display: flex; align-items: center; justify-content: center; touch-action: none; color: #fff;
        background: rgba(255,255,255,.1); border: 2px solid rgba(255,255,255,.25); user-select: none; -webkit-user-select: none; }
      .gg-tbtn.jump { width: 82px; height: 82px; background: rgba(242,210,122,.35); }
      .gg-tbtn.on { background: rgba(110,231,255,.35); }
      .gg-tbtn svg.ico { width: 30px; height: 30px; }
      body.gg-playing.gg-touch .gg-joy, body.gg-playing.gg-touch .gg-tbtns { display: flex; }
      body.gg-playing.gg-touch .gg-joy { display: block; }
      @media (max-width: 640px) {
        .gg-hud { gap: 0; padding: 4px 6px; } .gg-hud .it { padding: 3px 6px; font-size: .85rem; gap: 4px; } .gg-hud .lvl { display: none; }
        .gg-hud svg.ico { width: 15px; height: 15px; }
        .gg-radar { width: 96px; height: 96px; top: calc(max(12px, env(safe-area-inset-top)) + 50px); }
        .gg-near { top: calc(max(12px, env(safe-area-inset-top)) + 150px); width: 96px; }
        .gg-pausebtn { top: calc(max(12px, env(safe-area-inset-top)) + 50px); }
        .gg-title { font-size: 1.7rem; }
      }
      @media (max-height: 480px) {
        .gg-radar { width: 88px; height: 88px; top: max(8px, env(safe-area-inset-top)); }
        .gg-near { top: calc(max(8px, env(safe-area-inset-top)) + 92px); width: 88px; }
        .gg-pausebtn { top: max(8px, env(safe-area-inset-top)); }
        .gg-joy { width: 112px; height: 112px; } .gg-tbtn { width: 60px; height: 60px; } .gg-tbtn.jump { width: 70px; height: 70px; }
        .gg-card { padding: 16px 18px; } .gg-logo { width: 48px; height: 48px; } .gg-sub { margin-bottom: 10px; }
        .gg-hud { padding: 3px 6px; gap: 0; } .gg-hud .it { font-size: .82rem; padding: 3px 7px; } .gg-hud .lvl { display: none; }
      }
    `;
    document.head.appendChild(css);

    const mk = (cls, html, tag = "div") => { const el = document.createElement(tag); el.className = cls; if (html) el.innerHTML = html; document.body.appendChild(el); return el; };
    this.overlay = mk("gg-overlay");
    this.overlay.innerHTML = `<div class="gg-card"></div>`;
    this.card = this.overlay.firstChild;
    this.hud = mk("gg-hud", `
      <span class="it lvl"></span>
      <span class="it gifts">${this.icon("gift")}<b>0/0</b></span>
      <span class="it time">${this.icon("timer")}<b>0:00</b></span>
      <span class="it score">${this.icon("star")}<b>0</b></span>
      <span class="it combo">${this.icon("zap")}<b>x2</b></span>
      <span class="gg-stamina"><i></i></span>`);
    this.hudEls = {
      lvl: this.hud.querySelector(".lvl"), gifts: this.hud.querySelector(".gifts b"), time: this.hud.querySelector(".time b"),
      timeWrap: this.hud.querySelector(".time"), score: this.hud.querySelector(".score b"), combo: this.hud.querySelector(".combo"),
      comboB: this.hud.querySelector(".combo b"), stam: this.hud.querySelector(".gg-stamina i")
    };
    this.pauseBtn = mk("gg-pausebtn", this.icon("pause"), "button");
    this.pauseBtn.setAttribute("aria-label", "Pause");
    this.pauseBtn.addEventListener("click", () => this.pause());
    this.radar = mk("gg-radar", "", "canvas");
    this.radar.width = this.radar.height = 264;
    this.nearEl = mk("gg-near");
    this.keysEl = mk("gg-keys", "WASD / arrows move · Space jump · Shift sprint · drag or Q/E to turn the camera · Esc pause");
    this.big = mk("gg-big");
    this.joy = mk("gg-joy", "<i></i>");
    this.tbtns = mk("gg-tbtns", `<div class="gg-tbtn sprint" aria-label="Sprint">${this.icon("chevrons-up")}</div><div class="gg-tbtn jump" aria-label="Jump">${this.icon("arrow-up")}</div>`);
    if (this.isTouch()) document.body.classList.add("gg-touch");
  },

  show(html, wide = false) {
    this.card.className = "gg-card" + (wide ? " wide" : "");
    this.card.innerHTML = html;
    this.overlay.classList.add("open");
    document.body.classList.add("gg-menu");
    this.card.scrollTop = 0;
    this.card.querySelectorAll("[data-act]").forEach(b => b.addEventListener("click", e => {
      e.preventDefault();
      UGSfx.init();
      this.action(b.dataset.act, b.dataset);
    }));
  },
  hide() { this.overlay.classList.remove("open"); document.body.classList.remove("gg-menu"); },

  action(act, data) {
    switch (act) {
      case "play": return this.startRun(this.progress().unlocked > UG_GAME_LEVELS.length ? 1 : this.progress().unlocked);
      case "level": return this.startRun(+data.level);
      case "levels": return this.levelsScreen();
      case "board": return this.boardScreen();
      case "howto": return this.howtoScreen();
      case "menu": return this.menu();
      case "explore": return this.explore();
      case "resume": return this.resume();
      case "restart": return this.startRun(this.lv.def.id, true);
      case "quit": return this.quitToMenu();
      case "next": return this.nextLevel();
      case "submit": return this.submitScore();
      case "retry": return this.startRun(this.lv.def.id);
    }
  },

  /* ---------- screens ---------- */
  menu() {
    this.endLevel();
    this.state = "menu";
    document.body.classList.remove("gg-playing");
    document.body.classList.add("gg-menu");
    const p = this.progress();
    const next = Math.min(p.unlocked, UG_GAME_LEVELS.length);
    const lvl = UG_GAME_LEVELS[next - 1];
    this.show(`
      <img class="gg-logo" src="assets/brand/logo-mark.svg" alt="">
      <div class="gg-kicker">CHRISTMAS AT LEGON</div>
      <div class="gg-title">Gift Hunt</div>
      <div class="gg-sub">Race the clock to find every Christmas gift hidden around the village and the real University of Ghana campus.</div>
      <div class="gg-btns">
        <button class="gg-btn primary" data-act="play">${this.icon("circle-play")} ${p.unlocked > 1 ? "Continue · Level " + next : "Play"}</button>
        <div class="gg-row">
          <button class="gg-btn" data-act="levels">${this.icon("list-ordered")} Levels</button>
          <button class="gg-btn" data-act="board">${this.icon("trophy")} Leaderboard</button>
        </div>
        <div class="gg-row">
          <button class="gg-btn" data-act="howto">${this.icon("gamepad-2")} How to play</button>
          <button class="gg-btn" data-act="explore">${this.icon("compass")} Explore</button>
        </div>
      </div>
      <div class="gg-note" style="margin:14px 0 0">Next up: ${this.esc(lvl.name)} · ${lvl.world === "real" ? "Real Legon" : "Christmas village"}</div>`);
  },

  explore() {
    this.endLevel();
    this.state = "menu";
    this.hide();
    document.body.classList.remove("gg-menu", "gg-playing");
  },

  levelsScreen() {
    const p = this.progress();
    const card = l => {
      const locked = l.id > p.unlocked;
      const best = p.best[l.id];
      return `<button class="gg-lv" data-act="level" data-level="${l.id}" ${locked ? "disabled" : ""}>
        ${locked ? this.icon("lock") : ""}
        <div class="n">LEVEL ${l.id}</div><div class="t">${this.esc(l.name)}</div>
        <div class="w">${l.gifts} gifts · ${l.time}s</div>
        ${best ? `<div class="b">Best ${best.toLocaleString()}</div>` : ""}</button>`;
    };
    this.show(`
      <div class="gg-title" style="font-size:1.5rem">Levels</div>
      <div class="gg-sub">Finish a level to unlock the next one.</div>
      <div class="gg-section">CHRISTMAS VILLAGE</div>
      <div class="gg-levels">${UG_GAME_LEVELS.filter(l => l.world === "village").map(card).join("")}</div>
      <div class="gg-section">REAL LEGON CAMPUS</div>
      <div class="gg-levels">${UG_GAME_LEVELS.filter(l => l.world === "real").map(card).join("")}</div>
      <button class="gg-btn" data-act="menu" style="width:100%">${this.icon("arrow-left")} Back</button>`, true);
  },

  howtoScreen() {
    const touch = this.isTouch();
    this.show(`
      <div class="gg-title" style="font-size:1.5rem">How to play</div>
      <ul class="gg-howto">
        <li>Find every <b>gift</b> before the timer runs out. Follow the coloured light beams and the <b>radar</b> in the corner.</li>
        <li>Grab gifts quickly one after another for a <b>combo</b> (up to x${UG_GAME_POINTS.comboMax} points).</li>
        <li><b>Golden star gifts</b> are worth ${UG_GAME_POINTS.star} points. <b>Clocks</b> add ${UG_GAME_POINTS.clockSeconds} seconds.</li>
        <li>Time left at the end becomes bonus points.</li>
        <li>${touch ? "Use the <b>joystick</b> to move, the <b>arrow</b> button to jump and the <b>double arrow</b> to sprint. Drag anywhere else to turn the camera."
                  : "<b>WASD</b> or arrow keys to move, <b>Space</b> to jump, <b>Shift</b> to sprint. Drag with the mouse or press <b>Q</b>/<b>E</b> to turn the camera, scroll to zoom, <b>Esc</b> to pause."}</li>
        <li>Levels 1–4 are in the Christmas village. Levels 5–8 move to the real campus, built from OpenStreetMap.</li>
      </ul>
      <button class="gg-btn primary" data-act="play" style="width:100%">${this.icon("circle-play")} Play</button>
      <button class="gg-btn" data-act="menu" style="width:100%;margin-top:10px">${this.icon("arrow-left")} Back</button>`);
  },

  async boardScreen(highlight) {
    this.show(`<div class="gg-title" style="font-size:1.5rem">Leaderboard</div><div class="gg-loading"><span class="gg-spin"></span> Loading scores…</div>`);
    const { scores, online, error } = await UGScores.top(10);
    if (!this.overlay.classList.contains("open")) return;
    const rows = scores.length ? scores.map((s, i) => `<tr class="${highlight && s.name === highlight.name && s.score === highlight.score ? "me" : ""}">
        <td class="k">${i + 1}</td><td>${this.esc(s.name)}<div style="font-size:.7rem;color:#8597bd">Level ${s.level}</div></td><td class="r">${Number(s.score).toLocaleString()}</td></tr>`).join("")
      : `<tr><td style="text-align:center;color:#8597bd;padding:18px">No scores yet. Be the first!</td></tr>`;
    const note = online ? "Top players everywhere." : error ? "Couldn't reach the online leaderboard, showing scores from this device." : "Scores from this device. The online leaderboard isn't connected yet.";
    this.show(`
      <div class="gg-title" style="font-size:1.5rem">Leaderboard</div>
      <div class="gg-note" style="margin:0 0 6px">${note}</div>
      <table class="gg-table">${rows}</table>
      ${this.lastRun && !this.lastRun.submitted && this.lastRun.score > 0 ? `<button class="gg-btn primary" data-act="submitscreen" style="width:100%;margin-bottom:10px">Submit your score</button>` : ""}
      <button class="gg-btn" data-act="menu" style="width:100%">${this.icon("house")} Menu</button>`);
    const sub = this.card.querySelector('[data-act="submitscreen"]');
    if (sub) sub.addEventListener("click", () => this.resultScreen(this.lastRun.kind));
  },

  /* ---------- level flow ---------- */
  async startRun(levelId, keepScore = false) {
    if (!keepScore || !this.run) this.run = { score: 0, gifts: 0, startLevel: levelId, started: Date.now(), levels: 0 };
    else this.run.score = this.run.levelStartScore;
    this.lastRun = null;
    await this.startLevel(levelId);
  },

  async nextLevel() {
    const id = this.lv.def.id + 1;
    if (id > UG_GAME_LEVELS.length) return this.menu();
    await this.startLevel(id);
  },

  async ensureWorld(world) {
    const app = this.app, wantReal = world === "real";
    if (!!app.realMode === wantReal) return true;
    const btn = document.getElementById("btn-real");
    if (!btn) return false;
    btn.click();
    const ov = document.getElementById("osm-overlay"), st = document.getElementById("osm-status");
    const t0 = Date.now();
    while (Date.now() - t0 < 150000) {
      await new Promise(r => setTimeout(r, 200));
      if (!!app.realMode === wantReal) return true;
      const msg = this.card.querySelector(".gg-loadmsg");
      if (msg && st && st.textContent) msg.textContent = st.textContent;
      if (wantReal && Date.now() - t0 > 1200 && ov && !ov.classList.contains("open")) return false;
    }
    return false;
  },

  async startLevel(id) {
    const def = UG_GAME_LEVELS.find(l => l.id === id) || UG_GAME_LEVELS[0];
    this.endLevel();
    this.state = "loading";
    document.body.classList.add("gg-menu");
    if (window.UGGuide && UGGuide.tour) UGGuide.endTour(false);
    if (window.UGSanta && UGSanta.isOpen) UGSanta.close();
    this.show(`<div class="gg-kicker">LEVEL ${def.id}</div><div class="gg-title" style="font-size:1.6rem">${this.esc(def.name)}</div>
      <div class="gg-sub">${this.esc(def.sub)}</div>
      <div class="gg-loading"><span class="gg-spin"></span> <span class="gg-loadmsg">${def.world === "real" ? "Loading the real campus…" : "Getting ready…"}</span></div>`);
    const ok = await this.ensureWorld(def.world);
    if (!ok) {
      this.show(`<div class="gg-title" style="font-size:1.4rem">Couldn't load Real Legon</div>
        <div class="gg-sub">The campus map didn't load. Check your internet connection and try again.</div>
        <div class="gg-btns"><button class="gg-btn primary" data-act="level" data-level="${def.id}">${this.icon("rotate-ccw")} Try again</button>
        <button class="gg-btn" data-act="menu">${this.icon("house")} Menu</button></div>`);
      this.state = "menu";
      return;
    }
    await new Promise(r => setTimeout(r, 60));
    this.setupLevel(def);
    this.hide();
    document.body.classList.remove("gg-menu");
    document.body.classList.add("gg-playing");
    this.countdown();
  },

  setupLevel(def) {
    const app = this.app, W = UG_GAME_WORLD[def.world];
    this.W = W;
    app.autoRotate = false;
    app.walkthroughActive = false;
    app.camFlight = null;
    if (def.world === "village") {
      const vg = app.villageGroup || app.cityGroup;
      if (vg.rotation.y !== 0) { vg.rotation.y = 0; UGVillageCollide.built = false; }
      if (!UGVillageCollide.built) UGVillageCollide.build(vg);
    }
    this.group = new THREE.Group();
    app.scene.add(this.group);
    this.ensurePlayer();
    this.player.root.scale.setScalar(W.scale);
    app.scene.add(this.player.root);

    // Where the level happens
    let center = [0, 0];
    if (def.world === "real") {
      const lm = app.osmLandmarks || {};
      const key = def.landmark.find(k => lm[k]);
      if (key) center = [lm[key].x, lm[key].z];
      else if (app.osmBounds) center = [app.osmBounds.cx, app.osmBounds.cz];
    }
    this.lv = {
      def, center, timeLeft: def.time, combo: 0, lastPick: -99, collected: 0, total: def.gifts, stars: 0, clocks: 0,
      pickups: [], elapsed: 0, levelScore: 0, pruned: 0
    };
    this.run.levelStartScore = this.run.score;

    // Player start
    const startWish = def.world === "real"
      ? [center[0] + def.radius * 0.55, center[1] + def.radius * 0.55]
      : def.start;
    const sp = this.freeSpot(startWish[0], startWish[1], 30);
    const p = this.pl;
    p.x = sp[0]; p.z = sp[1]; p.y = this.groundAt(p.x, p.z, 50); p.vx = p.vz = p.vy = 0; p.onGround = true;
    p.facing = Math.atan2(center[0] - p.x, center[1] - p.z); p.stamina = 1;
    if (def.world === "village" && Math.hypot(p.x, p.z) < 1) p.facing = Math.PI;
    this.camYaw = p.facing + Math.PI;
    this.camPitch = 0.42;
    this.camDist = W.camDist;
    // Start the camera high so it swoops down to the player
    const cam = app.camera;
    cam.position.set(p.x + Math.sin(this.camYaw) * 30, p.y + 28, p.z + Math.cos(this.camYaw) * 30);

    // Pickups
    const taken = [[p.x, p.z]];
    const place = (type, minGap) => {
      for (let t = 0; t < 400; t++) {
        const [x, z] = this.sampleSpot(def, center);
        if (taken.some(([a, b]) => Math.hypot(a - x, b - z) < minGap)) continue;
        if (!this.spotClear(x, z)) continue;
        taken.push([x, z]);
        this.addPickup(type, x, z);
        return true;
      }
      return false;
    };
    const gap = def.world === "real" ? 7 : 7.5;
    for (let i = 0; i < def.gifts; i++) if (!place("gift", gap)) place("gift", gap * 0.4);
    for (let i = 0; i < def.stars; i++) place("star", gap);
    for (let i = 0; i < def.clocks; i++) place("clock", gap);
    this.lv.total = this.lv.pickups.filter(q => q.type !== "clock").length;

    // Controls take over the camera
    this.saved = { target: app.controls ? app.controls.target.clone() : null };
    if (app.controls) app.controls.enabled = false;
    app.freeFly = true;
    app.gameActive = true;
    this.keys = {};
    this.updateHud(true);
  },

  sampleSpot(def, center) {
    if (def.world === "real") {
      const a = Math.random() * Math.PI * 2, r = def.radius * Math.sqrt(0.04 + Math.random() * 0.96);
      return [center[0] + Math.cos(a) * r, center[1] + Math.sin(a) * r];
    }
    const R = def.region;
    for (let t = 0; t < 200; t++) {
      const a = Math.random() * Math.PI * 2, r = Math.sqrt(R.r0 * R.r0 + Math.random() * (R.r1 * R.r1 - R.r0 * R.r0));
      const x = Math.cos(a) * r, z = Math.sin(a) * r;
      if (R.zMax != null && Math.abs(z) > R.zMax) continue;
      if (R.zMaxNorth != null && z > R.zMaxNorth) continue;
      return [x, z];
    }
    return [0, 20];
  },

  spotClear(x, z) {
    const app = this.app, W = this.W;
    if (this.lv.def.world === "real") {
      if (!app.insideBuilding) return true;
      const m = 1.2;
      return ![[0, 0], [m, 0], [-m, 0], [0, m], [0, -m]].some(([dx, dz]) => app.insideBuilding(x + dx, z + dz));
    }
    if (Math.hypot(x, z) > W.bound - 4) return false;
    if (UGVillageCollide.blocked(x, z, 0, 0.9, 1.6)) return false;
    // Reachable without climbing: the ground must be low here
    return UGVillageCollide.groundAt(x, z, 0.5, 0) < 0.45;
  },

  freeSpot(x, z, maxR) {
    for (let r = 0; r <= maxR; r += 1.5)
      for (let i = 0; i < Math.max(1, r * 3); i++) {
        const a = i / Math.max(1, r * 3) * Math.PI * 2;
        const px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r;
        if (this.spotClear(px, pz)) return [px, pz];
      }
    return [x, z];
  },

  groundAt(x, z, fromY) {
    if (this.lv && this.lv.def.world === "real") return this.app.heightAt ? this.app.heightAt(x, z) : 0;
    return UGVillageCollide.groundAt(x, z, fromY, 0.45);
  },

  countdown() {
    this.state = "countdown";
    let n = 3;
    const tick = () => {
      if (this.state !== "countdown") return;
      if (n > 0) {
        this.flash(String(n), n === 3 ? `LEVEL ${this.lv.def.id} · ${this.lv.def.name.toUpperCase()}` : "");
        UGSfx.beep(false);
        n--;
        this._cd = setTimeout(tick, 800);
      } else {
        this.flash("GO!", `Find ${this.lv.total} gifts`);
        UGSfx.beep(true);
        this.state = "play";
        this._cd = setTimeout(() => this.big.classList.remove("show"), 900);
      }
    };
    this._cd = setTimeout(tick, 350);
  },

  flash(text, small = "", keep = false) {
    this.big.innerHTML = this.esc(text) + (small ? `<small>${this.esc(small)}</small>` : "");
    this.big.classList.remove("show");
    void this.big.offsetWidth;
    this.big.classList.add("show");
    clearTimeout(this._flashT);
    if (!keep) this._flashT = setTimeout(() => this.big.classList.remove("show"), 700);
  },

  pause() {
    if (this.state !== "play" && this.state !== "countdown") return;
    this._pausedFrom = this.state;
    if (this.state === "countdown") { clearTimeout(this._cd); this._pausedFrom = "play"; this.big.classList.remove("show"); }
    this.state = "paused";
    this.keys = {};
    this.show(`<div class="gg-kicker">LEVEL ${this.lv.def.id}</div><div class="gg-title" style="font-size:1.6rem">Paused</div>
      <div class="gg-sub">${this.lv.collected}/${this.lv.total} gifts · ${Math.ceil(this.lv.timeLeft)}s left · ${this.run.score.toLocaleString()} points</div>
      <div class="gg-btns">
        <button class="gg-btn primary" data-act="resume">${this.icon("play")} Resume</button>
        <button class="gg-btn" data-act="restart">${this.icon("rotate-ccw")} Restart level</button>
        <button class="gg-btn" data-act="quit">${this.icon("house")} Quit to menu</button>
      </div>`);
  },

  resume() {
    if (this.state !== "paused") return;
    this.hide();
    this.state = this._pausedFrom || "play";
    this.app.lastFrameTime = performance.now();
  },

  quitToMenu() {
    if (this.run && this.run.score > 0 && this.lv) {
      this.lastRun = { kind: "quit", score: this.run.score, level: this.lv.def.id, submitted: false };
      this.endLevel();
      return this.resultScreen("quit");
    }
    this.menu();
  },

  endLevel() {
    clearTimeout(this._cd);
    if (this.big) this.big.classList.remove("show");
    const app = this.app;
    if (this.group) {
      app.scene.remove(this.group);
      this.group.traverse(o => { if (o.geometry && o.userData.own) o.geometry.dispose(); });
      this.group = null;
    }
    if (this.floats) { this.floats.forEach(f => f.el.remove()); this.floats = []; }
    if (this.player && this.player.root.parent) this.player.root.parent.remove(this.player.root);
    if (app && app.gameActive) {
      app.gameActive = false;
      app.freeFly = false;
      app.keys = {};
      if (app.controls) {
        app.controls.enabled = true;
        const p = this.pl;
        app.controls.target.set(p.x, p.y + 1, p.z);
        app.controls.update();
      }
      app.flyToPreset("overview");
    }
    document.body.classList.remove("gg-playing");
  },

  /* ---------- results ---------- */
  levelComplete() {
    const lv = this.lv, def = lv.def;
    this.state = "done";
    const bonus = Math.ceil(lv.timeLeft) * UG_GAME_POINTS.timeBonus;
    this.run.score += bonus;
    lv.levelScore += bonus;
    this.run.levels++;
    const p = this.progress();
    p.unlocked = Math.max(p.unlocked, def.id + 1);
    p.best[def.id] = Math.max(p.best[def.id] || 0, lv.levelScore);
    this.saveProgress(p);
    UGSfx.win();
    if (this.app.launchFireworkSalvo && def.world === "village") this.app.launchFireworkSalvo(4);
    const last = def.id >= UG_GAME_LEVELS.length;
    this.flash(last ? "YOU DID IT!" : "LEVEL COMPLETE!", "", true);
    setTimeout(() => {
      this.big.classList.remove("show");
      this.stats = { lv, bonus };
      if (last) {
        this.lastRun = { kind: "finale", score: this.run.score, level: def.id, submitted: false };
        this.resultScreen("finale");
      } else this.completeScreen();
    }, 1600);
  },

  completeScreen() {
    const { lv, bonus } = this.stats, def = lv.def, next = UG_GAME_LEVELS.find(l => l.id === def.id + 1);
    this.show(`<div class="gg-kicker">LEVEL ${def.id} COMPLETE</div><div class="gg-title" style="font-size:1.6rem">${this.esc(def.name)}</div>
      <div class="gg-stats">
        <span>Gifts found</span><span class="v">${lv.collected}/${lv.total}</span>
        <span>Level points</span><span class="v">${(lv.levelScore - bonus).toLocaleString()}</span>
        <span>Time bonus (${Math.ceil(lv.timeLeft)}s)</span><span class="v">+${bonus.toLocaleString()}</span>
        <span class="tot">Total score</span><span class="v tot">${this.run.score.toLocaleString()}</span>
      </div>
      ${next.world === "real" && def.world === "village" ? `<div class="gg-note">Next: the hunt moves to the real University of Ghana campus.</div>` : ""}
      <div class="gg-btns">
        <button class="gg-btn primary" data-act="next">${this.icon("chevron-right")} Level ${next.id}: ${this.esc(next.name)}</button>
        <button class="gg-btn" data-act="quit">${this.icon("trophy")} Stop and save score</button>
      </div>`);
  },

  timeUp() {
    this.state = "done";
    UGSfx.lose();
    this.flash("TIME'S UP!", "", true);
    this.lastRun = { kind: "gameover", score: this.run.score, level: this.lv.def.id, submitted: false };
    setTimeout(() => { this.big.classList.remove("show"); this.endLevel(); this.resultScreen("gameover"); }, 1500);
  },

  resultScreen(kind) {
    const r = this.lastRun;
    if (!r) return this.menu();
    if (kind === "finale") this.endLevel();
    const title = kind === "finale" ? "You saved Christmas at Legon!" : kind === "gameover" ? "Time's up!" : "Run finished";
    const sub = kind === "finale" ? "Every gift found, in the village and on campus. Amazing!"
      : kind === "gameover" ? `You reached level ${r.level}.` : `You stopped at level ${r.level}.`;
    let name = "";
    try { name = localStorage.getItem("ug-game-name") || ""; } catch (e) { /* ignore */ }
    this.show(`<div class="gg-kicker">${kind === "finale" ? "ALL 8 LEVELS COMPLETE" : "GIFT HUNT"}</div>
      <div class="gg-title" style="font-size:1.5rem">${title}</div>
      <div class="gg-sub">${sub}</div>
      <div class="gg-stats"><span class="tot">Score</span><span class="v tot">${r.score.toLocaleString()}</span></div>
      ${r.submitted ? "" : `<input class="gg-input" id="gg-name" maxlength="16" placeholder="Your name for the leaderboard" value="${this.esc(name)}" autocomplete="nickname">
      <button class="gg-btn primary" data-act="submit" style="width:100%">${this.icon("trophy")} Save to leaderboard</button>`}
      <div class="gg-row" style="margin-top:10px">
        ${kind === "gameover" ? `<button class="gg-btn" data-act="retry">${this.icon("rotate-ccw")} Try again</button>` : ""}
        <button class="gg-btn" data-act="menu">${this.icon("house")} Menu</button>
      </div>`);
    const inp = this.card.querySelector("#gg-name");
    if (inp) inp.addEventListener("keydown", e => { e.stopPropagation(); if (e.key === "Enter") this.submitScore(); });
  },

  async submitScore() {
    const r = this.lastRun;
    if (!r || r.submitted || this._submitting) return;
    const inp = this.card.querySelector("#gg-name");
    const name = (inp ? inp.value : "").replace(/[^\p{L}\p{N} ._\-']/gu, "").trim().slice(0, 16);
    if (name.length < 2) { if (inp) { inp.focus(); inp.placeholder = "Type a name (2–16 letters)"; inp.value = ""; } return; }
    try { localStorage.setItem("ug-game-name", name); } catch (e) { /* ignore */ }
    this._submitting = true;
    const btn = this.card.querySelector('[data-act="submit"]');
    if (btn) { btn.disabled = true; btn.innerHTML = `<span class="gg-spin"></span> Saving…`; }
    const entry = {
      name, score: r.score, level: r.level, levels: this.run ? this.run.levels : 0, gifts: this.run ? this.run.gifts : 0,
      seconds: this.run ? Math.round((Date.now() - this.run.started) / 1000) : 0, date: new Date().toISOString().slice(0, 10)
    };
    await UGScores.submit(entry);
    this._submitting = false;
    r.submitted = true;
    this.boardScreen({ name, score: r.score });
  },

  /* ---------- player ---------- */
  ensurePlayer() {
    if (this.player) return;
    const M = (c, e = 0.12) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.7, emissive: new THREE.Color(c).multiplyScalar(e) });
    const mat = {
      coat: M(0x173a8a), gold: M(0xd8ac34, 0.25), pants: M(0x1c2232), skin: M(0x8d5a3b, 0.1), boot: M(0x3a2414),
      red: M(0xc8172c, 0.18), white: M(0xf3f3f3, 0.2), sack: M(0xcdb489, 0.12), eye: M(0x111111, 0)
    };
    const box = (w, h, d, x, y, z, m, parent) => {
      const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
      b.position.set(x, y, z); b.castShadow = true; parent.add(b); return b;
    };
    const root = new THREE.Group(), body = new THREE.Group();
    root.add(body);
    const limb = (x, y) => { const g = new THREE.Group(); g.position.set(x, y, 0); body.add(g); return g; };
    const legL = limb(-0.1, 0.44), legR = limb(0.1, 0.44);
    [legL, legR].forEach(l => { box(0.15, 0.38, 0.16, 0, -0.19, 0, mat.pants, l); box(0.17, 0.1, 0.24, 0, -0.39, 0.03, mat.boot, l); });
    box(0.42, 0.44, 0.27, 0, 0.64, 0, mat.coat, body);
    box(0.44, 0.06, 0.29, 0, 0.47, 0, mat.gold, body);           // belt
    box(0.06, 0.4, 0.01, 0, 0.65, 0.14, mat.white, body);          // zip / trim
    box(0.46, 0.09, 0.31, 0, 0.86, 0, mat.gold, body);             // scarf
    box(0.09, 0.26, 0.05, 0.12, 0.72, 0.17, mat.gold, body);       // scarf end
    const sack = new THREE.Mesh(new THREE.SphereGeometry(0.22, 10, 8), mat.sack);
    sack.scale.set(1, 1.15, 0.8); sack.position.set(0, 0.7, -0.24); sack.castShadow = true; body.add(sack);
    box(0.12, 0.08, 0.12, 0, 0.95, -0.24, mat.gold, body);
    const armL = limb(-0.27, 0.82), armR = limb(0.27, 0.82);
    [armL, armR].forEach(a => { box(0.12, 0.36, 0.13, 0, -0.17, 0, mat.coat, a); box(0.12, 0.08, 0.12, 0, -0.38, 0, mat.white, a); });
    const head = new THREE.Group(); head.position.set(0, 0.92, 0); body.add(head);
    box(0.3, 0.29, 0.29, 0, 0.15, 0, mat.skin, head);
    box(0.05, 0.05, 0.01, -0.07, 0.18, 0.15, mat.eye, head);
    box(0.05, 0.05, 0.01, 0.07, 0.18, 0.15, mat.eye, head);
    box(0.34, 0.07, 0.33, 0, 0.31, 0, mat.white, head);             // hat brim
    const hat = new THREE.Mesh(new THREE.ConeGeometry(0.16, 0.36, 10), mat.red);
    hat.position.set(0, 0.5, -0.04); hat.rotation.x = -0.45; hat.castShadow = true; head.add(hat);
    const pom = new THREE.Mesh(new THREE.SphereGeometry(0.06, 8, 6), mat.white);
    pom.position.set(0, 0.64, -0.14); head.add(pom);
    // Soft blob shadow so the player reads well on any ground
    const blob = new THREE.Mesh(new THREE.CircleGeometry(0.34, 20), new THREE.MeshBasicMaterial({ color: 0x000000, transparent: true, opacity: 0.32, depthWrite: false }));
    blob.rotation.x = -Math.PI / 2; blob.position.y = 0.03; root.add(blob);
    this.player = { root, body, legL, legR, armL, armR, head, blob, phase: 0 };
    this.pl = { x: 0, y: 0, z: 0, vx: 0, vy: 0, vz: 0, onGround: true, facing: 0, stamina: 1 };
  },

  /* ---------- pickups ---------- */
  mats() {
    if (this._mats) return this._mats;
    const S = (c, e = 0.35) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.45, metalness: 0.1, emissive: new THREE.Color(c), emissiveIntensity: e });
    this._mats = {
      wraps: [0xd7263d, 0x1b998b, 0x2e86de, 0x8e44ad, 0xf39c12, 0x27ae60].map(c => S(c)),
      ribbon: S(0xffe08a, 0.5), white: S(0xffffff, 0.4),
      gold: new THREE.MeshStandardMaterial({ color: 0xffd34d, emissive: 0xffb300, emissiveIntensity: 0.9, metalness: 0.6, roughness: 0.25 }),
      clock: S(0x6ee7ff, 0.8), dark: S(0x0b1e3a, 0.1),
      beams: {
        gift: new THREE.MeshBasicMaterial({ color: 0xffd98a, transparent: true, opacity: 0.22, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide }),
        star: new THREE.MeshBasicMaterial({ color: 0xffc400, transparent: true, opacity: 0.34, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide }),
        clock: new THREE.MeshBasicMaterial({ color: 0x6ee7ff, transparent: true, opacity: 0.26, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide })
      },
      spark: new THREE.MeshBasicMaterial({ color: 0xffe9a8, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending })
    };
    this._geo = {
      body: new THREE.BoxGeometry(0.62, 0.56, 0.62), lid: new THREE.BoxGeometry(0.7, 0.14, 0.7),
      rib1: new THREE.BoxGeometry(0.13, 0.72, 0.64), rib2: new THREE.BoxGeometry(0.64, 0.72, 0.13), bow: new THREE.TorusGeometry(0.12, 0.04, 6, 12),
      star: new THREE.OctahedronGeometry(0.32), ring: new THREE.TorusGeometry(0.36, 0.07, 8, 24), face: new THREE.CylinderGeometry(0.33, 0.33, 0.06, 20),
      hand: new THREE.BoxGeometry(0.04, 0.22, 0.04), beam: new THREE.CylinderGeometry(0.12, 0.45, 1, 12, 1, true), spark: new THREE.BoxGeometry(0.09, 0.09, 0.09)
    };
    return this._mats;
  },

  addPickup(type, x, z) {
    const m = this.mats(), G = this._geo, W = this.W;
    const g = new THREE.Group(), spin = new THREE.Group();
    g.add(spin);
    if (type === "gift" || type === "star") {
      const wrap = type === "star" ? m.gold : m.wraps[(Math.random() * m.wraps.length) | 0];
      const rib = type === "star" ? m.white : m.ribbon;
      const b = new THREE.Mesh(G.body, wrap); b.position.y = 0.28; spin.add(b);
      const l = new THREE.Mesh(G.lid, wrap); l.position.y = 0.6; spin.add(l);
      const r1 = new THREE.Mesh(G.rib1, rib); r1.position.y = 0.36; spin.add(r1);
      const r2 = new THREE.Mesh(G.rib2, rib); r2.position.y = 0.36; spin.add(r2);
      [-1, 1].forEach(sd => { const bw = new THREE.Mesh(G.bow, rib); bw.position.set(sd * 0.11, 0.76, 0); bw.rotation.y = Math.PI / 2; bw.rotation.x = sd * 0.5; spin.add(bw); });
      if (type === "star") { const st = new THREE.Mesh(G.star, m.gold); st.position.y = 1.15; st.scale.set(0.8, 1.1, 0.35); spin.add(st); }
      spin.children.forEach(c => (c.castShadow = true));
    } else {
      const face = new THREE.Mesh(G.face, m.white); face.rotation.x = Math.PI / 2; face.position.y = 0.55; spin.add(face);
      const ring = new THREE.Mesh(G.ring, m.clock); ring.position.y = 0.55; spin.add(ring);
      const h1 = new THREE.Mesh(G.hand, m.dark); h1.position.set(0, 0.62, 0.05); spin.add(h1);
      const h2 = new THREE.Mesh(G.hand, m.dark); h2.position.set(0.06, 0.55, 0.05); h2.rotation.z = -Math.PI / 2; h2.scale.y = 0.7; spin.add(h2);
    }
    const beamH = W.beam;
    const beam = new THREE.Mesh(G.beam, m.beams[type]);
    beam.scale.set(1, beamH, 1); beam.position.y = beamH / 2 + 0.2;
    g.add(beam);
    if (this.app.texGlowWarm) {
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: this.app.texGlowWarm, color: type === "clock" ? 0x8ff0ff : 0xffffff, transparent: true, opacity: 0.8, depthWrite: false, blending: THREE.AdditiveBlending }));
      sp.scale.set(2.2, 2.2, 1); sp.position.y = 0.5; g.add(sp);
    }
    const s = W.giftScale * (type === "star" ? 1.15 : 1);
    g.scale.setScalar(s);
    beam.scale.set(1, beamH / s, 1); beam.position.y = (beamH / s) / 2 + 0.2;
    const y = this.groundAt(x, z, 2);
    g.position.set(x, y, z);
    this.group.add(g);
    this.lv.pickups.push({ type, x, z, y, g, spin, phase: Math.random() * 6.28, alive: true });
  },

  burst(x, y, z, color) {
    const m = this.mats();
    const mat = m.spark.clone(); mat.color.set(color);
    const parts = [];
    for (let i = 0; i < 16; i++) {
      const s = new THREE.Mesh(this._geo.spark, mat);
      s.position.set(x, y, z);
      const a = Math.random() * Math.PI * 2, up = 2 + Math.random() * 4, sp = 2 + Math.random() * 3;
      s.userData.v = new THREE.Vector3(Math.cos(a) * sp, up, Math.sin(a) * sp).multiplyScalar(this.W.giftScale);
      this.group.add(s); parts.push(s);
    }
    (this.bursts = this.bursts || []).push({ parts, mat, t: 0 });
  },

  floatText(text, x, y, z, color = "#fff") {
    const el = document.createElement("div");
    el.className = "gg-float"; el.textContent = text; el.style.color = color;
    document.body.appendChild(el);
    (this.floats = this.floats || []).push({ el, pos: new THREE.Vector3(x, y, z), t: 0 });
  },

  collect(q) {
    q.alive = false;
    this.group.remove(q.g);
    const lv = this.lv, P = UG_GAME_POINTS;
    const y = q.y + 0.8 * this.W.giftScale;
    if (q.type === "clock") {
      lv.timeLeft += P.clockSeconds; lv.clocks++;
      this.run.score += P.clock; lv.levelScore += P.clock;
      UGSfx.clock();
      this.burst(q.x, y, q.z, 0x6ee7ff);
      this.floatText(`+${P.clockSeconds}s`, q.x, y, q.z, "#8ff0ff");
    } else {
      lv.combo = (lv.elapsed - lv.lastPick <= P.comboWindow) ? Math.min(P.comboMax, lv.combo + 1) : 1;
      lv.lastPick = lv.elapsed;
      const pts = (q.type === "star" ? P.star : P.gift) * lv.combo;
      this.run.score += pts; lv.levelScore += pts;
      lv.collected++; this.run.gifts++;
      if (q.type === "star") { lv.stars++; UGSfx.star(); } else UGSfx.gift(lv.combo);
      this.burst(q.x, y, q.z, q.type === "star" ? 0xffd34d : 0xffffff);
      this.floatText(`+${pts}${lv.combo > 1 ? "  x" + lv.combo : ""}`, q.x, y, q.z, q.type === "star" ? "#ffd34d" : "#fff");
      if (lv.collected >= lv.total) this.levelComplete();
    }
    this.updateHud(true);
  },

  /* ---------- per-frame ---------- */
  update(dt) {
    const app = this.app;
    if (!this.lv || !this.player) return;
    const lv = this.lv, W = this.W, p = this.pl, P = this.player;
    const playing = this.state === "play";

    if (playing) {
      lv.elapsed += dt;
      lv.timeLeft -= dt;
      if (lv.def.world === "village" && lv.pruned < 2 && lv.elapsed > (lv.pruned ? 3 : 0.5)) { UGVillageCollide.pruneMoving(); lv.pruned++; }
      const sec = Math.ceil(lv.timeLeft);
      if (sec <= 10 && sec !== this._lastTick && sec > 0) { this._lastTick = sec; UGSfx.tick(); }
      if (lv.timeLeft <= 0) { lv.timeLeft = 0; this.updateHud(true); this.timeUp(); }
    }

    // ---- input
    const k = this.keys || {};
    let ix = 0, iz = 0;
    if (playing) {
      ix = (k.KeyD || k.ArrowRight ? 1 : 0) - (k.KeyA || k.ArrowLeft ? 1 : 0);
      iz = (k.KeyW || k.ArrowUp ? 1 : 0) - (k.KeyS || k.ArrowDown ? 1 : 0);
      if (this.joyVec) { ix += this.joyVec.x; iz += this.joyVec.y; }
      if (k.KeyQ) this.camYaw += dt * 2.2;
      if (k.KeyE) this.camYaw -= dt * 2.2;
    }
    const il = Math.hypot(ix, iz);
    if (il > 1) { ix /= il; iz /= il; }
    const fx = -Math.sin(this.camYaw), fz = -Math.cos(this.camYaw);
    const rx = Math.cos(this.camYaw), rz = -Math.sin(this.camYaw);
    let mx = fx * iz + rx * ix, mz = fz * iz + rz * ix;
    const moving = Math.hypot(mx, mz) > 0.05;
    const wantSprint = playing && moving && (k.ShiftLeft || k.ShiftRight || this.touchSprint) && p.stamina > 0.02;
    p.stamina = Math.max(0, Math.min(1, p.stamina + (wantSprint ? -0.32 : 0.22) * dt));
    const speed = wantSprint ? W.sprint : W.run;
    const damp = 1 - Math.exp(-(p.onGround ? 12 : 4) * dt);
    p.vx += (mx * speed - p.vx) * damp;
    p.vz += (mz * speed - p.vz) * damp;

    // ---- jump & gravity
    if (playing && (k.Space || this.touchJump) && p.onGround) {
      p.vy = W.jump; p.onGround = false; UGSfx.jump();
      this.touchJump = false;
    }
    p.vy -= W.gravity * dt;

    // ---- move with collisions
    const r = W.radius;
    if (lv.def.world === "real") {
      const ib = app.insideBuilding || (() => false);
      const blocked = (x, z) => ib(x, z) || ib(x + r, z) || ib(x - r, z) || ib(x, z + r) || ib(x, z - r);
      const nx = p.x + p.vx * dt, nz = p.z + p.vz * dt;
      if (!blocked(nx, nz)) { p.x = nx; p.z = nz; }
      else if (!blocked(nx, p.z)) { p.x = nx; p.vz *= 0.5; }
      else if (!blocked(p.x, nz)) { p.z = nz; p.vx *= 0.5; }
      else { p.vx = p.vz = 0; }
      const dx = p.x - lv.center[0], dz = p.z - lv.center[1], d = Math.hypot(dx, dz), lim = lv.def.radius * W.bound;
      if (d > lim) { p.x = lv.center[0] + dx / d * lim; p.z = lv.center[1] + dz / d * lim; }
    } else {
      p.x += p.vx * dt; p.z += p.vz * dt;
      UGVillageCollide.resolve(p, r, 1.15 * W.scale, 0.45);
      const d = Math.hypot(p.x, p.z);
      if (d > W.bound) { p.x *= W.bound / d; p.z *= W.bound / d; }
    }
    p.y += p.vy * dt;
    const g = this.groundAt(p.x, p.z, Math.max(p.y, p.y - p.vy * dt));
    if (p.y <= g) {
      if (!p.onGround && p.vy < -6) this.player.body.position.y = -0.08;
      p.y = g; p.vy = 0; p.onGround = true;
    } else if (p.y > g + 0.05) p.onGround = false;

    // ---- animate the character
    const hs = Math.hypot(p.vx, p.vz);
    if (hs > 0.3) {
      const target = Math.atan2(p.vx, p.vz);
      let dy = target - p.facing; dy = Math.atan2(Math.sin(dy), Math.cos(dy));
      p.facing += dy * Math.min(1, dt * 14);
    }
    P.root.position.set(p.x, p.y, p.z);
    P.root.rotation.y = p.facing;
    const runK = Math.min(1, hs / W.run);
    P.phase += dt * (6 + hs * 1.6 / W.scale);
    const sw = Math.sin(P.phase) * 0.85 * runK;
    if (p.onGround) {
      P.legL.rotation.x = sw; P.legR.rotation.x = -sw;
      P.armL.rotation.x = -sw * 0.9; P.armR.rotation.x = sw * 0.9;
      P.body.rotation.x = 0.12 * runK * (wantSprint ? 1.8 : 1);
      P.body.position.y += ((Math.abs(Math.sin(P.phase)) * 0.06 * runK) - P.body.position.y) * Math.min(1, dt * 12);
    } else {
      P.legL.rotation.x = -0.6; P.legR.rotation.x = 0.3; P.armL.rotation.x = -2.4; P.armR.rotation.x = -2.4;
      P.body.rotation.x = 0;
    }
    P.blob.position.y = (g - p.y) / W.scale + 0.03;
    P.blob.scale.setScalar(Math.max(0.4, 1 - (p.y - g) * 0.25));

    // ---- pickups
    const pr = W.pickR;
    for (const q of lv.pickups) {
      if (!q.alive) continue;
      q.phase += dt;
      q.spin.rotation.y += dt * 1.6;
      q.spin.position.y = 0.15 + Math.sin(q.phase * 2.4) * 0.12;
      if (playing && Math.hypot(q.x - p.x, q.z - p.z) < pr && Math.abs(q.y - p.y) < 2.2 * W.scale) this.collect(q);
    }
    if (this.bursts) {
      this.bursts = this.bursts.filter(b => {
        b.t += dt;
        b.parts.forEach(s => { s.userData.v.y -= 9 * dt; s.position.addScaledVector(s.userData.v, dt); s.rotation.x += dt * 8; });
        b.mat.opacity = Math.max(0, 1 - b.t / 0.8);
        if (b.t > 0.8) { b.parts.forEach(s => s.parent && s.parent.remove(s)); b.mat.dispose(); return false; }
        return true;
      });
    }

    // ---- camera
    this.updateCamera(dt);

    // ---- floating texts
    if (this.floats && this.floats.length) {
      const v = new THREE.Vector3();
      this.floats = this.floats.filter(f => {
        f.t += dt;
        v.copy(f.pos); v.y += f.t * 1.6 * W.scale; v.project(app.camera);
        f.el.style.left = ((v.x + 1) / 2 * window.innerWidth) + "px";
        f.el.style.top = ((1 - v.y) / 2 * window.innerHeight) + "px";
        f.el.style.opacity = String(Math.max(0, 1 - f.t / 1.1));
        f.el.style.display = v.z < 1 ? "" : "none";
        if (f.t > 1.1) { f.el.remove(); return false; }
        return true;
      });
    }

    this._hudT = (this._hudT || 0) + dt;
    if (this._hudT > 0.1) { this._hudT = 0; this.updateHud(); this.drawRadar(); }
  },

  updateCamera(dt) {
    const app = this.app, cam = app.camera, p = this.pl, W = this.W;
    const look = new THREE.Vector3(p.x, p.y + W.lookH, p.z);
    let d = this.camDist;
    const cp = Math.cos(this.camPitch), spch = Math.sin(this.camPitch);
    const pos = new THREE.Vector3();
    // Pull the camera in if a wall would block the view
    for (let i = 0; i < 8; i++) {
      pos.set(look.x + Math.sin(this.camYaw) * cp * d, look.y + spch * d, look.z + Math.cos(this.camYaw) * cp * d);
      if (!this.camBlocked(pos)) break;
      d *= 0.78;
    }
    const gy = this.groundAt(pos.x, pos.z, pos.y + 50) + 0.4 * W.scale;
    if (pos.y < gy) pos.y = gy;
    const k = 1 - Math.exp(-(this.state === "countdown" ? 3.2 : 9) * dt);
    cam.position.lerp(pos, k);
    cam.lookAt(look);
  },

  camBlocked(pos) {
    if (this.lv.def.world === "real") return this.app.insideBuilding ? this.app.insideBuilding(pos.x, pos.z) && pos.y < (this.app.heightAt ? this.app.heightAt(pos.x, pos.z) : 0) + 6 : false;
    for (const e of UGVillageCollide.near(pos.x, pos.z)) {
      if (pos.y > e.y1 || pos.y < e.y0 || e.hx < 0.6 || e.hz < 0.6) continue;
      const [lx, lz] = UGVillageCollide.local(e, pos.x, pos.z);
      if (Math.abs(lx) <= e.hx + 0.2 && Math.abs(lz) <= e.hz + 0.2) return true;
    }
    return false;
  },

  updateHud(force) {
    const lv = this.lv; if (!lv) return;
    const h = this.hudEls;
    h.lvl.textContent = `LEVEL ${lv.def.id}`;
    h.gifts.textContent = `${lv.collected}/${lv.total}`;
    const t = Math.max(0, Math.ceil(lv.timeLeft));
    h.time.textContent = `${Math.floor(t / 60)}:${String(t % 60).padStart(2, "0")}`;
    h.timeWrap.classList.toggle("low", t <= 10 && this.state === "play");
    h.score.textContent = this.run.score.toLocaleString();
    const comboOn = lv.combo > 1 && lv.elapsed - lv.lastPick <= UG_GAME_POINTS.comboWindow;
    h.combo.classList.toggle("on", comboOn);
    h.comboB.textContent = "x" + lv.combo;
    h.stam.style.transform = `scaleX(${this.pl.stamina.toFixed(3)})`;
  },

  drawRadar() {
    const c = this.radar, ctx = c.getContext("2d"), S = c.width, R = S / 2 - 8, lv = this.lv, p = this.pl, W = this.W;
    ctx.clearRect(0, 0, S, S);
    ctx.save(); ctx.translate(S / 2, S / 2);
    ctx.strokeStyle = "rgba(255,255,255,.14)"; ctx.lineWidth = 2;
    [R, R * 0.5].forEach(rr => { ctx.beginPath(); ctx.arc(0, 0, rr, 0, Math.PI * 2); ctx.stroke(); });
    const range = W.radar;
    const yaw = this.camYaw;
    let nearest = Infinity;
    for (const q of lv.pickups) {
      if (!q.alive) continue;
      const dx = q.x - p.x, dz = q.z - p.z;
      const dist = Math.hypot(dx, dz);
      if (q.type !== "clock") nearest = Math.min(nearest, dist);
      // rotate so the camera's forward points up
      const sx = dx * Math.cos(yaw) - dz * Math.sin(yaw);
      const sz = dx * Math.sin(yaw) + dz * Math.cos(yaw);
      let px = sx / range * R, py = sz / range * R;
      const pd = Math.hypot(px, py), edge = pd > R;
      if (edge) { px *= R / pd; py *= R / pd; }
      ctx.fillStyle = q.type === "clock" ? "#6ee7ff" : q.type === "star" ? "#ffd34d" : "#ff6b81";
      ctx.globalAlpha = edge ? 0.6 : 1;
      ctx.beginPath(); ctx.arc(px, py, edge ? 6 : 9, 0, Math.PI * 2); ctx.fill();
    }
    ctx.globalAlpha = 1;
    // player arrow (facing relative to camera)
    const rel = p.facing - yaw + Math.PI;
    ctx.rotate(-rel);
    ctx.fillStyle = "#fff";
    ctx.beginPath(); ctx.moveTo(0, -14); ctx.lineTo(10, 10); ctx.lineTo(0, 5); ctx.lineTo(-10, 10); ctx.closePath(); ctx.fill();
    ctx.restore();
    this.nearEl.textContent = isFinite(nearest) ? `Nearest: ${Math.round(nearest * W.metres)} m` : "";
  },

  /* ---------- input ---------- */
  bindInput() {
    const typing = () => { const a = document.activeElement; return a && (a.tagName === "INPUT" || a.tagName === "TEXTAREA"); };
    window.addEventListener("keydown", e => {
      if (!this.app || !this.app.gameActive || typing()) return;
      if (e.code === "Escape" || e.code === "KeyP") { this.state === "paused" ? this.resume() : this.pause(); }
      else this.keys[e.code] = true;
      if (["Space", "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight"].includes(e.code)) e.preventDefault();
      e.stopImmediatePropagation();
    }, true);
    window.addEventListener("keyup", e => {
      if (!this.app || !this.app.gameActive) return;
      this.keys[e.code] = false;
      e.stopImmediatePropagation();
    }, true);
    window.addEventListener("blur", () => { this.keys = {}; if (this.state === "play") this.pause(); });
    document.addEventListener("visibilitychange", () => { if (document.hidden && this.state === "play") this.pause(); });

    // Camera drag (mouse or a finger that isn't on the joystick / buttons)
    const dom = this.app.renderer.domElement;
    let drag = null;
    dom.addEventListener("pointerdown", e => {
      if (!this.app.gameActive) return;
      drag = { id: e.pointerId, x: e.clientX, y: e.clientY };
    });
    window.addEventListener("pointermove", e => {
      if (!drag || e.pointerId !== drag.id || !this.app.gameActive) return;
      const dx = e.clientX - drag.x, dy = e.clientY - drag.y;
      drag.x = e.clientX; drag.y = e.clientY;
      const sens = this.isTouch() ? 0.0065 : 0.0048;
      this.camYaw -= dx * sens;
      this.camPitch = Math.max(0.08, Math.min(1.25, this.camPitch + dy * sens));
    });
    const endDrag = e => { if (drag && e.pointerId === drag.id) drag = null; };
    window.addEventListener("pointerup", endDrag);
    window.addEventListener("pointercancel", endDrag);
    dom.addEventListener("wheel", e => {
      if (!this.app.gameActive || !this.W) return;
      this.camDist = Math.max(this.W.camMin, Math.min(this.W.camMax, this.camDist * (e.deltaY > 0 ? 1.1 : 0.9)));
    }, { passive: true });

    // Joystick
    const joy = this.joy, knob = joy.firstChild;
    let jid = null;
    const setJoy = e => {
      const r = joy.getBoundingClientRect(), cx = r.left + r.width / 2, cy = r.top + r.height / 2, max = r.width * 0.38;
      let dx = e.clientX - cx, dy = e.clientY - cy;
      const d = Math.hypot(dx, dy);
      if (d > max) { dx *= max / d; dy *= max / d; }
      knob.style.transform = `translate(${dx}px, ${dy}px)`;
      this.joyVec = { x: dx / max, y: -dy / max };
    };
    joy.addEventListener("pointerdown", e => { jid = e.pointerId; try { joy.setPointerCapture(jid); } catch (err) { /* synthetic pointer */ } setJoy(e); e.preventDefault(); e.stopPropagation(); });
    joy.addEventListener("pointermove", e => { if (e.pointerId === jid) setJoy(e); });
    const joyEnd = e => { if (e.pointerId !== jid) return; jid = null; this.joyVec = null; knob.style.transform = ""; };
    joy.addEventListener("pointerup", joyEnd);
    joy.addEventListener("pointercancel", joyEnd);
    const jb = this.tbtns.querySelector(".jump"), sb = this.tbtns.querySelector(".sprint");
    jb.addEventListener("pointerdown", e => { this.touchJump = true; e.preventDefault(); e.stopPropagation(); });
    sb.addEventListener("pointerdown", e => { this.touchSprint = true; sb.classList.add("on"); try { sb.setPointerCapture(e.pointerId); } catch (err) { /* synthetic pointer */ } e.preventDefault(); e.stopPropagation(); });
    const sEnd = () => { this.touchSprint = false; sb.classList.remove("on"); };
    sb.addEventListener("pointerup", sEnd);
    sb.addEventListener("pointercancel", sEnd);
  },

  // Android back button: returns true when the game handled it
  onBack() {
    if (this.state === "play" || this.state === "countdown") { this.pause(); return true; }
    if (this.state === "paused") { this.resume(); return true; }
    if (this.overlay && this.overlay.classList.contains("open")) {
      if (this.card.querySelector('[data-act="explore"]')) { this.explore(); return true; }
      this.menu(); return true;
    }
    return false;
  },

  /* ---------- setup ---------- */
  init(app) {
    this.app = app;
    this.buildDom();
    this.bindInput();
    // The game drives the camera while it's active
    const proto = Object.getPrototypeOf(app);
    const baseMove = proto.updateFreeMovement, baseFlight = proto.updateCameraFlight;
    app.updateFreeMovement = function (dt) { if (this.gameActive) return UGGame.update(dt); return baseMove.call(this, dt); };
    app.updateCameraFlight = function (dt) { if (this.gameActive) return; return baseFlight.call(this, dt); };

    // "Play" button in the explore toolbar
    const bar = document.querySelector(".top-actions");
    if (bar) {
      const b = document.createElement("button");
      b.className = "g-btn"; b.id = "btn-play"; b.title = "Play the Gift Hunt game";
      b.innerHTML = window.UGIcons ? `${UGIcons.svg("gamepad-2")}<span class="lbl"> Play</span>` : "🎮 Play";
      b.addEventListener("click", () => { UGSfx.init(); this.menu(); });
      const div = document.createElement("div"); div.className = "g-divider";
      bar.insertBefore(div, bar.firstChild);
      bar.insertBefore(b, bar.firstChild);
    }
    const params = new URLSearchParams(location.search);
    if (params.has("explore") || location.hash === "#explore") return;
    if (params.has("play") || location.hash === "#play") { this.menu(); return; }
    this.menu();
  }
};

window.UGGame = UGGame;
window.UGScores = UGScores;
window.UG_GAME_CONFIG = UG_GAME_CONFIG;
window.UG_GAME_LEVELS = UG_GAME_LEVELS;

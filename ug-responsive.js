/* ==========================================================================
   UG-RESPONSIVE.JS — fit Christmas at Legon to phones, tablets and desktops
   - icon-only buttons on narrow screens (labels move into .lbl spans)
   - camera pulls back in portrait so the whole scene stays in view
   - double-tap to fly on touch screens
   - lighter rendering on phones
   - Android back button (Capacitor) closes overlays in order
   ========================================================================== */

const UGResponsive = {
  isTouch: window.matchMedia("(pointer: coarse)").matches || "ontouchstart" in window,

  // Portrait screens need the camera further back to see the same width of scene
  distanceFactor() {
    const a = window.innerWidth / Math.max(1, window.innerHeight);
    if (a >= 1.3) return 1;
    return Math.min(2.1, Math.max(1, 1.45 / a * 0.62 + 0.25));
  },

  fovFor() {
    const a = window.innerWidth / Math.max(1, window.innerHeight);
    return a < 1 ? 56 : a < 1.3 ? 50 : 46;
  },

  // Split "🎆 Fireworks" into an icon and a label span the CSS can hide on phones
  splitLabel(el) {
    if (!el || el.querySelector(".lbl, .eq, svg.ico")) return;
    // Prefer a professional SVG icon (ug-icons.js) over the emoji
    if (window.UGIcons) {
      UGIcons.decorate(el);
      if (el.querySelector("svg.ico")) return;
    }
    const text = (el.textContent || "").trim();
    const m = text.match(/^(\S+)\s+(.+)$/);
    if (!m || /^[A-Za-z0-9]/.test(m[1])) return;
    el.textContent = "";
    el.appendChild(document.createTextNode(m[1]));
    const s = document.createElement("span");
    s.className = "lbl";
    s.textContent = " " + m[2];
    el.appendChild(s);
  },

  watchLabels() {
    const targets = [...document.querySelectorAll(".top-actions .g-btn, .bottom-dock .g-btn, #audio-label")];
    targets.forEach(b => (b.id === "btn-audio" ? null : this.splitLabel(b)));
    const audio = document.getElementById("audio-label");
    if (audio) this.splitLabel(audio);
    const mo = new MutationObserver(muts => {
      muts.forEach(m => {
        const el = m.target.nodeType === 3 ? m.target.parentElement : m.target;
        const btn = el && (el.id === "audio-label" ? el : el.closest(".g-btn"));
        if (btn && btn.id !== "btn-audio") this.splitLabel(btn);
      });
    });
    targets.forEach(b => mo.observe(b, { childList: true, characterData: true, subtree: true }));
  },

  applyCamera(app) {
    const fov = this.fovFor();
    if (app.camera.fov !== fov) {
      app.camera.fov = fov;
      app.camera.updateProjectionMatrix();
    }
  },

  // Push a camera flight's end position away from its target on portrait screens
  adjustFlight(app) {
    const f = app.camFlight;
    const k = this.distanceFactor();
    if (!f || f.freeFlyFlight || k === 1 || !f.endTarget) return;
    const dir = f.endPos.clone().sub(f.endTarget);
    f.endPos.copy(f.endTarget).add(dir.multiplyScalar(k));
    if (app.controls) app.controls.maxDistance = Math.max(app.controls.maxDistance, dir.length() * 1.1);
  },

  installDoubleTap(app) {
    const dom = app.renderer.domElement;
    let last = 0, lx = 0, ly = 0, downX = 0, downY = 0;
    dom.addEventListener("pointerdown", e => { downX = e.clientX; downY = e.clientY; });
    dom.addEventListener("pointerup", e => {
      if (e.pointerType === "mouse") return;
      if (Math.hypot(e.clientX - downX, e.clientY - downY) > 12) return;
      const now = performance.now();
      if (now - last < 320 && Math.hypot(e.clientX - lx, e.clientY - ly) < 30) {
        dom.dispatchEvent(new MouseEvent("dblclick", { clientX: e.clientX, clientY: e.clientY, bubbles: true }));
        last = 0;
      } else {
        last = now; lx = e.clientX; ly = e.clientY;
      }
    });
  },

  installBackButton(app) {
    const App = window.Capacitor && window.Capacitor.Plugins && window.Capacitor.Plugins.App;
    if (!App || !App.addListener) return;
    App.addListener("backButton", () => {
      if (window.UGGame && UGGame.onBack()) return;
      const modal = document.getElementById("wish-modal");
      if (window.UGSanta && UGSanta.isOpen) return UGSanta.close();
      if (modal && modal.classList.contains("open")) return modal.classList.remove("open");
      if (window.photoCard && photoCard.el.classList.contains("open")) return photoCard.hide();
      if (app.freeFly) return app.setFreeFly(false);
      if (app.realMode) return document.getElementById("btn-real").click();
      App.exitApp();
    });
  },

  init(app) {
    document.documentElement.classList.toggle("touch", this.isTouch);
    if (this.isTouch) {
      // Lighter rendering on phones and tablets
      app.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.5));
      if (window.UG_OSM) {
        UG_OSM.walkerCount = 90;
        UG_OSM.carCount = 26;
        UG_OSM.maxTrees = 3500;
      }
      const hint = document.getElementById("nav-hint");
      if (hint) hint.textContent = "Drag to orbit · Pinch to zoom · Double-tap any building to fly to it";
    }
    this.watchLabels();
    this.applyCamera(app);
    this.installDoubleTap(app);
    this.installBackButton(app);

    // Wrap camera presets (village and Real Legon) so portrait screens see the whole view
    const baseFly = app.flyToPreset.bind(app);
    app.flyToPreset = name => {
      baseFly(name);
      this.adjustFlight(app);
    };
    // Initial view
    const k = this.distanceFactor();
    if (k !== 1 && app.controls) {
      const t = app.controls.target;
      app.camera.position.sub(t).multiplyScalar(k).add(t);
      app.controls.maxDistance = Math.max(app.controls.maxDistance, app.camera.position.distanceTo(t) * 1.1);
      app.controls.update();
    }
    window.addEventListener("resize", () => this.applyCamera(app));
    window.addEventListener("orientationchange", () => setTimeout(() => {
      this.applyCamera(app);
      app.flyToPreset((document.querySelector(".cam-preset.active") || {}).dataset?.preset || "overview");
    }, 350));
  }
};

window.UGResponsive = UGResponsive;

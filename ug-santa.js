/* ==========================================================================
   UG-SANTA.JS — Santa's Village portal
   Opens "Santa Is Coming" (https://github.com/Puppo/santa-is-coming, MIT,
   by Luca Del Puppo) inside the Christmas Village. It is built at deploy time
   into ./santa by tools/build-santa.sh; if that build is missing, the portal
   opens the author's live site instead.
   ========================================================================== */

const UGSanta = {
  localSrc: "santa/",
  liveSrc: "https://puppo.github.io/santa-is-coming/",
  src: null,

  async resolveSrc() {
    if (this.src) return this.src;
    try {
      const res = await fetch(this.localSrc + "index.html", { method: "HEAD", cache: "no-cache" });
      this.src = res.ok ? this.localSrc : this.liveSrc;
    } catch (e) {
      this.src = this.liveSrc;
    }
    return this.src;
  },

  init(app, { audioEl, onOpen, onClose } = {}) {
    this.app = app;
    const el = document.createElement("div");
    el.className = "santa-portal";
    el.innerHTML = `
      <div class="santa-bar">
        <button class="g-btn santa-back">← Back to the Christmas Village</button>
        <span class="santa-title">🎅 Santa's Village</span>
        <span class="santa-credit">“Santa Is Coming” by <a href="https://github.com/Puppo/santa-is-coming" target="_blank" rel="noopener">Luca Del Puppo</a> (MIT) · <a class="santa-credits-link" target="_blank" rel="noopener">asset credits</a></span>
      </div>
      <div class="santa-loading">Loading Santa's Village…</div>
      <iframe class="santa-frame" title="Santa's Village" allow="autoplay; fullscreen" allowfullscreen></iframe>`;
    document.body.appendChild(el);
    this.el = el;
    this.frame = el.querySelector(".santa-frame");
    this.frame.addEventListener("load", () => el.classList.add("loaded"));
    el.querySelector(".santa-back").addEventListener("click", () => this.close());
    window.addEventListener("keydown", e => { if (e.key === "Escape" && this.isOpen) this.close(); });
    this.audioEl = audioEl;
    this.onOpen = onOpen;
    this.onClose = onClose;
  },

  async open() {
    if (this.isOpen) return;
    this.isOpen = true;
    const src = await this.resolveSrc();
    this.el.querySelector(".santa-credits-link").href =
      src === this.localSrc ? "santa/CREDITS.md" : "https://github.com/Puppo/santa-is-coming/blob/main/CREDITS.md";
    if (this.frame.getAttribute("src") !== src) {
      this.el.classList.remove("loaded");
      this.frame.src = src;
    }
    this.el.classList.add("open");
    // Pause the village (rendering and music) while Santa's Village is open
    this.app.paused = true;
    this.musicWasPlaying = !!(this.audioEl && !this.audioEl.paused);
    if (this.musicWasPlaying) this.audioEl.pause();
    if (typeof this.onOpen === "function") this.onOpen();
  },

  close() {
    if (!this.isOpen) return;
    this.isOpen = false;
    this.el.classList.remove("open");
    // Unload so Santa's music and GPU work stop completely
    this.frame.removeAttribute("src");
    this.frame.src = "about:blank";
    this.app.paused = false;
    if (this.musicWasPlaying && this.audioEl) this.audioEl.play().catch(() => {});
    if (typeof this.onClose === "function") this.onClose();
  }
};

// Let the village pause its render loop while the portal is open
(() => {
  const proto = LegonChristmas3D.prototype;
  const baseAnimate = proto.animate;
  proto.animate = function () {
    if (this.paused) {
      this.lastFrameTime = performance.now();
      requestAnimationFrame(() => this.animate());
      return;
    }
    baseAnimate.call(this);
  };
})();

window.UGSanta = UGSanta;

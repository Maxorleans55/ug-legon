/* ==========================================================================
   UG-INSTALL.JS — prompt visitors to install Christmas at Legon
   - Android browsers: download the Android app (APK) built by
     .github/workflows/android.yml and published to the "android-latest" release
   - iPhone / iPad: "Add to Home Screen" instructions (Safari has no install API)
   - Desktop / other browsers that support it: the browser's own "Install app"
   - Never shown inside the Android app itself
   ========================================================================== */

const UGInstall = {
  apkUrl: "https://github.com/Maxorleans55/ug-legon/releases/download/android-latest/christmas-at-legon.apk",
  releaseUrl: "https://github.com/Maxorleans55/ug-legon/releases/tag/android-latest",
  snoozeKey: "ug-install-snoozed-until",
  snoozeDays: 7,
  deferred: null,

  isNativeApp() {
    return !!(window.Capacitor && typeof window.Capacitor.isNativePlatform === "function" && window.Capacitor.isNativePlatform());
  },
  isAndroid() { return /Android/i.test(navigator.userAgent); },
  // iPhone / iPad (iPadOS reports itself as a Mac with touch)
  isIOS() {
    return /iPhone|iPad|iPod/i.test(navigator.userAgent) || (/Macintosh/.test(navigator.userAgent) && navigator.maxTouchPoints > 1);
  },
  isStandalone() {
    return window.matchMedia("(display-mode: standalone), (display-mode: fullscreen)").matches || navigator.standalone === true;
  },
  snoozed() {
    try { return Date.now() < Number(localStorage.getItem(this.snoozeKey) || 0); } catch (e) { return false; }
  },
  snooze() {
    try { localStorage.setItem(this.snoozeKey, String(Date.now() + this.snoozeDays * 864e5)); } catch (e) { /* ignore */ }
  },

  build() {
    const el = document.createElement("div");
    el.className = "ug-install";
    el.setAttribute("role", "dialog");
    el.setAttribute("aria-label", "Install Christmas at Legon");
    el.innerHTML = `
      <img class="ugin-logo" src="assets/brand/logo-mark.svg" alt="">
      <div class="ugin-text">
        <div class="ugin-title"></div>
        <div class="ugin-sub"></div>
      </div>
      <div class="ugin-actions">
        <button class="ugin-later" type="button">Not now</button>
        <a class="ugin-go" role="button"></a>
      </div>`;
    document.body.appendChild(el);
    this.el = el;
    el.querySelector(".ugin-later").addEventListener("click", () => { this.snooze(); this.hide(); });
    el.querySelector(".ugin-go").addEventListener("click", e => this.onInstall(e));
  },

  show(mode) {
    if (!this.el) this.build();
    this.mode = mode;
    const t = this.el.querySelector(".ugin-title"), s = this.el.querySelector(".ugin-sub"), go = this.el.querySelector(".ugin-go");
    if (mode === "android") {
      t.textContent = "Get the Android app";
      s.textContent = "Full-screen, works without the browser. Android will ask you to allow the install.";
      go.textContent = "Install";
      go.href = this.apkUrl;
      go.setAttribute("download", "christmas-at-legon.apk");
    } else if (mode === "ios") {
      t.textContent = "Add to your Home Screen";
      s.innerHTML = 'In Safari, tap <b>Share</b> <svg class="ugin-share" viewBox="0 0 24 24" width="15" height="15" aria-hidden="true"><path d="M12 3v12M7.5 7.5 12 3l4.5 4.5M5 11v9h14v-9" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg> then <b>Add to Home Screen</b>. It opens full-screen like an app.';
      go.textContent = "Got it";
      go.removeAttribute("href");
      go.removeAttribute("download");
    } else {
      t.textContent = "Install Christmas at Legon";
      s.textContent = "Add it to your device and open it like an app.";
      go.textContent = "Install";
      go.removeAttribute("href");
      go.removeAttribute("download");
    }
    requestAnimationFrame(() => this.el.classList.add("show"));
  },

  hide() { if (this.el) this.el.classList.remove("show"); },

  async onInstall(e) {
    if (this.mode === "android") {
      // Let the link download the APK; show a short how-to afterwards
      setTimeout(() => {
        this.el.querySelector(".ugin-title").textContent = "Downloading…";
        this.el.querySelector(".ugin-sub").innerHTML =
          `Open <b>christmas-at-legon.apk</b> from your downloads to install. Not downloading? <a href="${this.releaseUrl}" target="_blank" rel="noopener">Open the release page</a>.`;
      }, 300);
      this.snooze();
      setTimeout(() => this.hide(), 12000);
      return;
    }
    e.preventDefault();
    if (this.mode === "ios") { this.snooze(); return this.hide(); }
    if (!this.deferred) return this.hide();
    this.deferred.prompt();
    try { await this.deferred.userChoice; } catch (err) { /* ignore */ }
    this.deferred = null;
    this.hide();
  },

  // Called by the "Get the app" button: always shows the right option
  open() {
    if (this.isAndroid()) return this.show("android");
    if (this.isIOS()) return this.show("ios");
    if (this.deferred) return this.show("pwa");
    window.open(this.releaseUrl, "_blank", "noopener");
  },

  init() {
    if (this.isNativeApp()) {
      const b = document.getElementById("btn-getapp");
      if (b) b.remove();
      return;
    }
    window.addEventListener("beforeinstallprompt", e => {
      e.preventDefault();
      this.deferred = e;
      if (!this.isAndroid() && !this.snoozed() && !this.isStandalone()) setTimeout(() => this.show("pwa"), 4500);
    });
    window.addEventListener("appinstalled", () => this.hide());
    const btn = document.getElementById("btn-getapp");
    if (btn) btn.addEventListener("click", () => this.open());
    // Android visitors: offer the app shortly after the intro finishes
    if (this.isAndroid() && !this.snoozed() && !this.isStandalone()) setTimeout(() => this.show("android"), 5200);
    // iPhone / iPad visitors: show how to add it to the Home Screen
    if (this.isIOS() && !this.snoozed() && !this.isStandalone()) setTimeout(() => this.show("ios"), 5200);
  }
};

window.UGInstall = UGInstall;

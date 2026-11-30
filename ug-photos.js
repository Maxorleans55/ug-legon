/* ==========================================================================
   UG-PHOTOS.JS — real University of Ghana campus photos for Christmas at Legon
   Photos are freely licensed images on Wikimedia Commons
   (https://commons.wikimedia.org/wiki/Category:University_of_Ghana).
   They load live in the visitor's browser; the photographer and licence are
   read from the Commons API for each image, so the credit always matches
   the file's actual licence.
   ========================================================================== */

const UG_PHOTOS = {
  archway: {
    title: "University Avenue & entrance",
    files: ["J B Danquah Avenue.JPG", "UoG Legon Auffahrt 2007-05 24 B002.jpg"]
  },
  plaza: {
    title: "Around central campus",
    files: ["Sunrise at the University of Ghana.jpg", "George Benneh roundabout at University of Ghana, Legon.jpg"]
  },
  balme: {
    title: "Balme Library",
    files: ["University of Ghana Balme Library.jpg"]
  },
  greathall: {
    title: "The Great Hall & tower",
    files: ["Great hall university of Ghana.jpg", "The University of Ghana tower clock.jpg", "Legon Tower.JPG"]
  },
  workshop: {
    title: "Akuafo Hall",
    files: ["Akuafo Hall.JPG", "Akuafo Hall chapel.jpg", "Akuafo Hall gardens.JPG"]
  },
  icelake: {
    title: "Legon Hall",
    files: ["S-Block (Legon hall) - panoramio.jpg"]
  },
  fairground: { title: "Commonwealth Hall", files: [] },
  icecastle: { title: "Volta Hall", files: [] },
  skislope: { title: "Mensah Sarbah Hall", files: [] },
  windmill: { title: "Jean Nelson Aka Hall", files: [] },
  gingerbread: { title: "Elizabeth Frances Sey Hall", files: [] },
  overview: {
    title: "University of Ghana, Legon",
    files: ["Sunrise at the University of Ghana.jpg", "Great hall university of Ghana.jpg", "University of Ghana Balme Library.jpg"]
  }
};

const CommonsPhotos = {
  api: "https://commons.wikimedia.org/w/api.php",
  cache: new Map(),

  stripHtml(html) {
    const d = document.createElement("div");
    d.innerHTML = html || "";
    return (d.textContent || "").replace(/\s+/g, " ").trim();
  },

  filePath(name, width = 960) {
    return `https://commons.wikimedia.org/wiki/Special:FilePath/${encodeURIComponent(name.replace(/ /g, "_"))}?width=${width}`;
  },

  pageUrl(name) {
    return `https://commons.wikimedia.org/wiki/File:${encodeURIComponent(name.replace(/ /g, "_"))}`;
  },

  // Resolve a Commons file to { src, page, author, license, licenseUrl }.
  async info(name) {
    if (this.cache.has(name)) return this.cache.get(name);
    const fallback = {
      src: this.filePath(name), page: this.pageUrl(name),
      author: null, license: null, licenseUrl: null, ok: true
    };
    const p = (async () => {
      try {
        const params = new URLSearchParams({
          action: "query", format: "json", origin: "*", prop: "imageinfo",
          iiprop: "url|extmetadata", iiurlwidth: "960", titles: `File:${name}`
        });
        const res = await fetch(`${this.api}?${params}`);
        if (!res.ok) return fallback;
        const data = await res.json();
        const page = Object.values((data.query && data.query.pages) || {})[0];
        if (!page || page.missing !== undefined || !page.imageinfo) return { ...fallback, ok: false };
        const ii = page.imageinfo[0];
        const m = ii.extmetadata || {};
        return {
          src: ii.thumburl || ii.url,
          page: ii.descriptionurl || fallback.page,
          author: this.stripHtml(m.Artist && m.Artist.value) || null,
          license: (m.LicenseShortName && m.LicenseShortName.value) || null,
          licenseUrl: (m.LicenseUrl && m.LicenseUrl.value) || null,
          ok: true
        };
      } catch (e) {
        return fallback;
      }
    })();
    this.cache.set(name, p);
    return p;
  }
};

class UGPhotoCard {
  constructor() {
    this.enabled = true;
    this.key = null;
    this.idx = 0;
    this.token = 0;
    this.build();
  }

  build() {
    const el = document.createElement("aside");
    el.className = "ug-photo-card";
    el.setAttribute("aria-live", "polite");
    el.innerHTML = `
      <div class="ugp-head">
        <span class="ugp-kicker">📷 Real campus</span>
        <span class="ugp-title"></span>
        <button class="ugp-close" title="Hide photo">✕</button>
      </div>
      <div class="ugp-frame">
        <img class="ugp-img" alt="" referrerpolicy="no-referrer">
        <div class="ugp-empty"></div>
        <button class="ugp-nav ugp-prev" title="Previous photo">‹</button>
        <button class="ugp-nav ugp-next" title="Next photo">›</button>
      </div>
      <div class="ugp-credit"></div>`;
    document.body.appendChild(el);
    this.el = el;
    this.$ = sel => el.querySelector(sel);
    this.$(".ugp-close").addEventListener("click", () => this.hide());
    this.$(".ugp-prev").addEventListener("click", () => this.step(-1));
    this.$(".ugp-next").addEventListener("click", () => this.step(1));
    this.$(".ugp-img").addEventListener("error", () => this.showEmpty("This photo couldn't be loaded right now."));
    // Warm the cache for the main landmarks
    ["University of Ghana Balme Library.jpg", "Great hall university of Ghana.jpg"].forEach(f => CommonsPhotos.info(f));
  }

  show(key) {
    if (!this.enabled) return;
    const entry = UG_PHOTOS[key];
    if (!entry) { this.hide(); return; }
    this.key = key;
    this.idx = 0;
    this.$(".ugp-title").textContent = entry.title;
    this.el.classList.add("open");
    this.render();
  }

  hide() {
    this.el.classList.remove("open");
    this.key = null;
  }

  step(d) {
    const entry = UG_PHOTOS[this.key];
    if (!entry || entry.files.length < 2) return;
    this.idx = (this.idx + d + entry.files.length) % entry.files.length;
    this.render();
  }

  showEmpty(msg, linkText, href) {
    const img = this.$(".ugp-img");
    img.style.display = "none";
    const empty = this.$(".ugp-empty");
    empty.style.display = "flex";
    empty.innerHTML = "";
    const p = document.createElement("p");
    p.textContent = msg;
    empty.appendChild(p);
    if (linkText && href) {
      const a = document.createElement("a");
      a.href = href; a.target = "_blank"; a.rel = "noopener";
      a.textContent = linkText;
      empty.appendChild(a);
    }
  }

  async render() {
    const entry = UG_PHOTOS[this.key];
    const token = ++this.token;
    const multi = entry.files.length > 1;
    this.$(".ugp-prev").style.display = multi ? "" : "none";
    this.$(".ugp-next").style.display = multi ? "" : "none";
    const credit = this.$(".ugp-credit");
    credit.textContent = "";

    if (!entry.files.length) {
      this.showEmpty(
        `No freely licensed photo of ${entry.title} on Wikimedia Commons yet.`,
        "Add one to Commons →",
        "https://commons.wikimedia.org/wiki/Special:UploadWizard"
      );
      return;
    }

    const name = entry.files[this.idx];
    const img = this.$(".ugp-img");
    this.$(".ugp-empty").style.display = "none";
    img.style.display = "";
    img.classList.add("loading");
    const info = await CommonsPhotos.info(name);
    if (token !== this.token) return;
    if (!info.ok) { this.showEmpty("This photo is no longer on Wikimedia Commons."); return; }

    img.onload = () => img.classList.remove("loading");
    img.src = info.src;
    img.alt = `${entry.title}: ${name.replace(/\.(jpe?g|png)$/i, "")}`;

    // Credit line: "Photo: Author · Licence · Wikimedia Commons (n/m)"
    const add = (text, href) => {
      if (credit.childNodes.length) credit.appendChild(document.createTextNode(" · "));
      if (href) {
        const a = document.createElement("a");
        a.href = href; a.target = "_blank"; a.rel = "noopener";
        a.textContent = text;
        credit.appendChild(a);
      } else {
        credit.appendChild(document.createTextNode(text));
      }
    };
    add(`Photo: ${info.author || "see file page"}`);
    if (info.license) add(info.license, info.licenseUrl);
    add("Wikimedia Commons", info.page);
    if (multi) add(`${this.idx + 1}/${entry.files.length}`);
  }
}

window.UG_PHOTOS = UG_PHOTOS;
window.UGPhotoCard = UGPhotoCard;

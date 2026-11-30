/* ==========================================================================
   UG-GUIDE.JS — the Legon AI Guide
   An in-app tour guide that:
     • walks visitors through the Christmas village or the real Legon campus,
       flying the camera stop by stop with spoken narration and captions
     • answers questions and follows commands typed or spoken in plain English
       ("take me to Balme Library", "start the tour", "switch to night")
   The built-in guide runs entirely in the browser (free, works offline).
   Optional: set UG_GUIDE_CONFIG.endpoint to your own AI proxy
   (see tools/ai-guide-worker.js) to let a large language model answer
   open-ended questions too.
   ========================================================================== */

const UG_GUIDE_CONFIG = {
  // Your own AI proxy URL (e.g. a Cloudflare Worker). Leave empty for the built-in guide only.
  endpoint: "",
  voice: true
};

// --------------------------------------------------------------------------
// Knowledge: places, aliases and narration
// --------------------------------------------------------------------------
const UG_GUIDE_PLACES = [
  // Christmas village
  { key: "overview", mode: "village", name: "the Snowy Valley", aliases: ["valley", "overview", "whole village", "everything"],
    say: "Welcome to the Christmas village. Below you is a whole snowy valley: a market town around a giant Christmas tree, a steam train circling the streets, and seven little villages around it, each with its own winter magic." },
  { key: "archway", mode: "village", name: "the Christmas Archway", aliases: ["archway", "arch", "entrance", "gate", "banner"],
    say: "This is the Christmas Archway, the grand entrance to town. Lanterns line the street and the banner over the arch can say anything you like. Try the pencil button to write your own greeting." },
  { key: "plaza", mode: "both", name: "Christmas Tree Square", aliases: ["tree square", "christmas tree", "plaza", "square", "market"],
    say: "Christmas Tree Square is the heart of the celebrations: a towering tree covered in lights, market stalls, and villagers gathering in the snow. In the village, try the fireworks button for a show above the tree." },
  { key: "balme", mode: "village", name: "the Gothic Cathedral", aliases: ["cathedral", "church", "spires"],
    say: "The Gothic cathedral rises above the rooftops with twin spires and golden crosses. Its windows glow warm through the snowy night." },
  { key: "icelake", mode: "village", name: "Ice Lake Village", aliases: ["ice lake", "lake", "skating", "skaters", "bridge"],
    say: "Ice Lake Village: skaters glide across the frozen lake while a wooden bridge carries villagers to the cottages on the far shore." },
  { key: "fairground", mode: "village", name: "the Fairground", aliases: ["fairground", "ferris wheel", "fair", "funfair"],
    say: "The Fairground, with its giant Ferris wheel turning slowly against the stars, game stalls and the smell of roasted chestnuts." },
  { key: "workshop", mode: "village", name: "Santa's Workshop", aliases: ["santa's workshop", "santas workshop", "workshop", "station", "train"],
    say: "Santa's Workshop and the railway station. This is also a doorway: tap Enter Santa's Village to step inside Santa's own village, with reindeer, elves and a sleigh test flight." },
  { key: "icecastle", mode: "village", name: "the Crystal Ice Castle", aliases: ["ice castle", "castle", "crystal castle"],
    say: "The Crystal Ice Castle, carved from glowing ice, shimmering blue under the aurora." },
  { key: "skislope", mode: "village", name: "the Ski Slope", aliases: ["ski slope", "skiing", "chairlift", "ski"],
    say: "The Ski Slope, where a chairlift carries skiers up the mountain for one more run before dinner." },
  { key: "windmill", mode: "village", name: "the Windmill and Reindeer Ranch", aliases: ["windmill", "reindeer", "ranch", "mill"],
    say: "The old windmill turns beside the reindeer ranch, where Santa's reindeer rest between practice flights." },
  { key: "gingerbread", mode: "village", name: "Gingerbread Village", aliases: ["gingerbread", "carousel", "candy"],
    say: "Gingerbread Village: candy-cane posts, a spinning carousel and houses that look good enough to eat." },

  // Real Legon (University of Ghana)
  { key: "overview", mode: "real", name: "the University of Ghana, Legon", aliases: ["campus", "legon", "university", "overview", "whole campus", "ug"],
    say: "Welcome to the real Legon campus of the University of Ghana, rebuilt in 3D from OpenStreetMap data. The university began in 1948 as the University College of the Gold Coast and became the University of Ghana in 1961. Look for the white walls and terracotta roofs that give Legon its famous look." },
  { key: "archway", mode: "real", name: "the Main Gate", aliases: ["main gate", "gate", "entrance", "okponglo"],
    say: "The main entrance to campus. From here the avenues lead up towards the library and the halls." },
  { key: "balme", mode: "real", name: "Balme Library", aliases: ["balme", "balme library", "library", "main library"],
    say: "Balme Library, the university's main library and one of Legon's best-known landmarks. It is named after David Balme, the first principal of the University College." },
  { key: "greathall", mode: "real", name: "the Great Hall", aliases: ["great hall", "legon hill", "hill", "graduation", "congregation"],
    say: "The Great Hall stands on Legon Hill, overlooking the campus. It is where the university holds its biggest ceremonies, including graduation congregations." },
  { key: "icelake", mode: "real", name: "Legon Hall", aliases: ["legon hall", "premier hall"],
    say: "Legon Hall, proudly known as the Premier Hall, one of the original halls of residence." },
  { key: "fairground", mode: "real", name: "Commonwealth Hall", aliases: ["commonwealth", "commonwealth hall", "vandal", "vandals", "vandal city"],
    say: "Commonwealth Hall, famous across Ghana as Vandal City. Its residents, the Vandals, are known for their loud spirit at hall events." },
  { key: "workshop", mode: "real", name: "Akuafo Hall", aliases: ["akuafo", "akuafo hall"],
    say: "Akuafo Hall. Akuafo means farmers in Twi, a nod to the people whose work helped fund the early university." },
  { key: "icecastle", mode: "real", name: "Volta Hall", aliases: ["volta", "volta hall"],
    say: "Volta Hall, long known as the university's hall for women." },
  { key: "skislope", mode: "real", name: "Mensah Sarbah Hall", aliases: ["sarbah", "mensah sarbah", "mensah sarbah hall"],
    say: "Mensah Sarbah Hall, named after John Mensah Sarbah, the Gold Coast lawyer and nationalist." },
  { key: "windmill", mode: "real", name: "Jean Nelson Aka Hall", aliases: ["jean nelson aka", "nelson aka", "jna", "jean nelson"],
    say: "Jean Nelson Aka Hall, one of Legon's newer halls of residence." },
  { key: "gingerbread", mode: "real", name: "Elizabeth Frances Sey Hall", aliases: ["sey", "e f sey", "ef sey", "elizabeth frances sey", "elizabeth sey"],
    say: "Elizabeth Frances Sey Hall, named in honour of Elizabeth Frances Sey, remembered as the university's first woman graduate." }
];

const UG_GUIDE_TOURS = {
  village: ["overview", "archway", "plaza", "balme", "icelake", "fairground", "workshop", "icecastle", "skislope", "windmill", "gingerbread"],
  real: ["overview", "archway", "balme", "greathall", "icelake", "fairground", "workshop", "icecastle", "skislope", "windmill", "gingerbread"]
};

// --------------------------------------------------------------------------
// The guide
// --------------------------------------------------------------------------
const UGGuide = {
  app: null,
  open: false,
  tour: null,               // { list, i, paused, timer }
  voiceOn: UG_GUIDE_CONFIG.voice,
  history: [],

  ico(name) { return window.UGIcons ? UGIcons.svg(name) : ""; },
  mode() { return this.app && this.app.realMode ? "real" : "village"; },
  place(key, mode = this.mode()) {
    return UG_GUIDE_PLACES.find(p => p.key === key && (p.mode === mode || p.mode === "both"));
  },
  available(p) {
    if (p.mode !== "real" || p.key === "overview") return true;
    return !!(this.app.osmLandmarks && this.app.osmLandmarks[p.key]);
  },

  // ---------------- UI ----------------
  build() {
    const fab = document.createElement("button");
    fab.className = "guide-fab";
    fab.title = "AI Guide: tours and questions";
    fab.innerHTML = this.ico("bot") + '<span class="lbl"> AI Guide</span>';
    fab.addEventListener("click", () => this.toggle());
    document.body.appendChild(fab);
    this.fab = fab;

    const panel = document.createElement("section");
    panel.className = "guide-panel";
    panel.setAttribute("aria-label", "AI Guide");
    panel.innerHTML = `
      <header class="gp-head">
        <span class="gp-avatar">${this.ico("bot")}</span>
        <div class="gp-titles"><div class="gp-title">Legon AI Guide</div><div class="gp-sub">Tours, directions and stories</div></div>
        <button class="gp-icon gp-voice" title="Voice on/off"></button>
        <button class="gp-icon gp-close" title="Close">${this.ico("x")}</button>
      </header>
      <div class="gp-log" role="log" aria-live="polite"></div>
      <div class="gp-chips"></div>
      <form class="gp-form">
        <input class="gp-input" type="text" placeholder="Ask me or tell me where to go…" autocomplete="off" enterkeyhint="send">
        <button type="button" class="gp-icon gp-mic" title="Speak">${this.ico("mic")}</button>
        <button type="submit" class="gp-icon gp-send" title="Send">${this.ico("send-horizontal")}</button>
      </form>`;
    document.body.appendChild(panel);
    this.panel = panel;
    this.log = panel.querySelector(".gp-log");
    this.input = panel.querySelector(".gp-input");
    panel.querySelector(".gp-close").addEventListener("click", () => this.toggle(false));
    panel.querySelector(".gp-form").addEventListener("submit", e => {
      e.preventDefault();
      const t = this.input.value.trim();
      if (!t) return;
      this.input.value = "";
      this.handle(t);
    });
    const voiceBtn = panel.querySelector(".gp-voice");
    const paintVoice = () => { voiceBtn.innerHTML = this.ico(this.voiceOn ? "volume-2" : "volume-x"); };
    paintVoice();
    voiceBtn.addEventListener("click", () => { this.voiceOn = !this.voiceOn; if (!this.voiceOn) this.stopSpeaking(); paintVoice(); });
    this.setupMic(panel.querySelector(".gp-mic"));

    const cap = document.createElement("div");
    cap.className = "guide-caption";
    cap.innerHTML = `
      <div class="gc-top"><span class="gc-step"></span><span class="gc-title"></span></div>
      <div class="gc-text"></div>
      <div class="gc-bar"><span></span></div>
      <div class="gc-ctrl">
        <button class="gc-btn gc-prev" title="Previous stop">${this.ico("skip-back")}</button>
        <button class="gc-btn gc-pause" title="Pause"></button>
        <button class="gc-btn gc-next" title="Next stop">${this.ico("skip-forward")}</button>
        <button class="gc-btn gc-stop" title="End tour">${this.ico("square")}<span> End</span></button>
      </div>`;
    document.body.appendChild(cap);
    this.cap = cap;
    cap.querySelector(".gc-prev").addEventListener("click", () => this.step(-1));
    cap.querySelector(".gc-next").addEventListener("click", () => this.step(1));
    cap.querySelector(".gc-pause").addEventListener("click", () => this.togglePause());
    cap.querySelector(".gc-stop").addEventListener("click", () => this.endTour(true));
  },

  toggle(force) {
    this.open = force === undefined ? !this.open : force;
    this.panel.classList.toggle("open", this.open);
    this.fab.classList.toggle("active", this.open);
    if (this.open) {
      if (!this.history.length) this.greet();
      this.refreshChips();
      if (!("ontouchstart" in window)) setTimeout(() => this.input.focus(), 250);
      if (window.photoCard && window.innerWidth < 760) photoCard.hide();
    }
  },

  add(role, text, opts = {}) {
    const row = document.createElement("div");
    row.className = "gp-msg " + role;
    row.textContent = text;
    this.log.appendChild(row);
    this.log.scrollTop = this.log.scrollHeight;
    this.history.push({ role, text });
    if (role === "bot" && opts.speak !== false) this.speak(text);
    return row;
  },

  chips(list) {
    const box = this.panel.querySelector(".gp-chips");
    box.innerHTML = "";
    list.forEach(([label, text]) => {
      const b = document.createElement("button");
      b.type = "button";
      b.className = "gp-chip";
      b.textContent = label;
      b.addEventListener("click", () => this.handle(text));
      box.appendChild(b);
    });
  },

  refreshChips() {
    if (this.tour) return this.chips([["Next stop", "next"], ["Pause", "pause"], ["End tour", "stop tour"]]);
    if (this.mode() === "real") {
      this.chips([["Start the campus tour", "start the tour"], ["Balme Library", "take me to Balme Library"],
        ["Great Hall", "take me to the Great Hall"], ["Night mode", "switch to night"], ["Christmas village", "go to the Christmas village"]]);
    } else {
      this.chips([["Start the tour", "start the tour"], ["Real Legon campus", "show me the real Legon campus"],
        ["Santa's Village", "open Santa's Village"], ["Fireworks!", "fireworks"], ["What can you do?", "help"]]);
    }
  },

  greet() {
    this.add("bot", this.mode() === "real"
      ? "Akwaaba! I'm your Legon guide. I can walk you through the campus, take you to any hall or landmark, and tell you a little about each one."
      : "Akwaaba! I'm your Legon guide. I can walk you through the Christmas village, fly you anywhere, or take you to the real University of Ghana campus.");
  },

  // ---------------- Voice ----------------
  speak(text) {
    if (!this.voiceOn || !("speechSynthesis" in window)) return null;
    try {
      speechSynthesis.cancel();
      const u = new SpeechSynthesisUtterance(text);
      const voices = speechSynthesis.getVoices();
      u.voice = voices.find(v => /en[-_]GB/i.test(v.lang)) || voices.find(v => /^en/i.test(v.lang)) || null;
      u.rate = 0.98;
      u.pitch = 1.0;
      speechSynthesis.speak(u);
      return u;
    } catch (e) { return null; }
  },
  stopSpeaking() { try { if ("speechSynthesis" in window) speechSynthesis.cancel(); } catch (e) { /* ignore */ } },

  setupMic(btn) {
    const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SR) { btn.remove(); return; }
    let rec = null;
    btn.addEventListener("click", () => {
      if (rec) { rec.stop(); return; }
      rec = new SR();
      rec.lang = "en-GB";
      rec.interimResults = false;
      rec.maxAlternatives = 1;
      btn.classList.add("listening");
      rec.onresult = e => { const t = e.results[0][0].transcript; if (t) this.handle(t); };
      rec.onend = () => { btn.classList.remove("listening"); rec = null; };
      rec.onerror = () => { btn.classList.remove("listening"); rec = null; };
      try { rec.start(); } catch (e) { btn.classList.remove("listening"); rec = null; }
    });
  },

  // ---------------- Understanding requests ----------------
  norm(t) { return " " + t.toLowerCase().replace(/[’']/g, "'").replace(/[^a-z0-9' ]+/g, " ").replace(/\s+/g, " ").trim() + " "; },

  findPlace(text) {
    const t = this.norm(text);
    let best = null, bestLen = 0;
    UG_GUIDE_PLACES.forEach(p => {
      [p.name.replace(/^the /i, ""), ...p.aliases].forEach(a => {
        const n = this.norm(a);
        if (t.includes(n) && n.length > bestLen) {
          // prefer a match in the current mode when names are shared
          const here = p.mode === this.mode() || p.mode === "both";
          if (!best || n.length > bestLen || here) { best = p; bestLen = n.length; }
        }
      });
    });
    if (best && best.mode !== "both" && best.mode !== this.mode()) {
      const same = UG_GUIDE_PLACES.find(p => p.key === best.key && (p.mode === this.mode() || p.mode === "both") &&
        p.aliases.some(a => t.includes(this.norm(a))));
      if (same) best = same;
    }
    return best;
  },

  async handle(text) {
    this.add("user", text, { speak: false });
    const t = this.norm(text);
    // Whole words / phrases only ("hi" must not match "history")
    const has = (...w) => w.some(x => t.includes(" " + x + " "));
    const p = this.findPlace(text);
    const specificPlace = p && p.key !== "overview";

    // Tour control
    if (this.tour && has("next", "skip", "continue")) return this.step(1);
    if (this.tour && has("back", "previous", "go back")) return this.step(-1);
    if (this.tour && has("pause", "wait", "hold on")) { if (!this.tour.paused) this.togglePause(); return this.say("Paused. Say resume when you're ready."); }
    if (this.tour && has("resume", "carry on", "go on")) { if (this.tour.paused) this.togglePause(); return; }
    if (has("stop tour", "end tour", "end the tour", "stop the tour", "finish tour")) return this.endTour(true);
    if (has("tour", "tours", "walk me", "walkthrough", "walk through", "show me around", "guide me")) {
      if (has("real", "campus", "legon", "university") && this.mode() !== "real") await this.switchMode("real");
      if (has("village", "christmas village") && this.mode() !== "village") await this.switchMode("village");
      return this.startTour();
    }

    // A specific place wins over general commands ("Ice Lake Village" is a place, not "village")
    if (specificPlace) return this.goToPlace(p, has);

    // Modes and effects
    if (has("santa's village", "santas village", "santa village", "north pole")) {
      this.say("Opening Santa's Village. Use Back to return here.");
      return setTimeout(() => window.UGSanta && UGSanta.open(), 900);
    }
    if (has("real legon", "real campus", "actual campus", "real university", "real ug", "the campus")) {
      if (this.mode() === "real") return this.say("You're already on the real campus. Try: take me to Balme Library.");
      return this.switchMode("real", true);
    }
    if (has("christmas village", "back to the village", "the village", "village")) {
      if (this.mode() === "village") return this.say("You're in the Christmas village. Try: start the tour.");
      return this.switchMode("village", true);
    }
    if (has("night", "dark", "christmas night")) return this.setTime("night");
    if (has("day", "daytime", "sunny", "daylight")) return this.setTime("day");
    if (has("firework", "fireworks")) { this.click("btn-fireworks"); return this.say("Fireworks over the valley!"); }
    if (has("music", "song", "songs", "carol", "carols")) { this.click("btn-audio"); return this.say("Toggling the music."); }
    if (has("play", "game", "gift hunt", "play a game", "lets play", "let's play") && window.UGGame) {
      this.say("Opening Gift Hunt. Find every gift before the time runs out!");
      return setTimeout(() => { this.toggle(false); UGGame.menu(); }, 700);
    }
    if (has("snow", "snowfall")) { this.click("btn-snow"); return this.say("Toggling the snowfall."); }
    if (has("bird's eye", "birds eye", "top view", "from above", "overhead")) { this.fly("godview"); return this.say("Here's the view from above."); }
    if (has("free fly", "fly myself", "free mode")) {
      if (window.UGResponsive && UGResponsive.isTouch) return this.say("Free-fly needs a keyboard. On touch screens, drag to look around and pinch to zoom.");
      this.click("btn-freefly"); return this.say("Free-fly on. Use W A S D to fly, and F to stop.");
    }
    if (has("help", "what can you do", "how do i", "commands", "options")) return this.help();
    if (has("hello", "hi", "hey", "akwaaba", "good morning", "good evening")) return this.say("Hello! Where would you like to go? You can say: start the tour.");
    if (has("thanks", "thank you", "thank")) return this.say("You're welcome. Merry Christmas!");

    // Overview of the current place ("show me the whole campus")
    if (p) return this.goToPlace(p, has);

    // Open questions: optional AI model
    if (UG_GUIDE_CONFIG.endpoint) return this.askAI(text);
    this.say("I'm not sure about that one yet. I can take you to any place here, start a guided tour, switch to the real campus, or change day and night. Try one of the suggestions below.");
  },

  // "take me to X" / "what is X"
  async goToPlace(p, has) {
    const asking = has("what", "who", "tell me", "about", "explain", "describe", "history", "why", "what's");
    if (p.mode !== "both" && p.mode !== this.mode()) {
      this.say(`${this.cap1(p.name)} is in ${p.mode === "real" ? "Real Legon" : "the Christmas village"}. Switching now…`, false);
      await this.switchMode(p.mode);
    }
    if (!this.available(p)) return this.say(`${this.cap1(p.name)} isn't named in the OpenStreetMap data yet, so I can't find it on the map. ${p.say}`);
    this.fly(p.key);
    return this.say(asking ? p.say : `Flying to ${p.name}. ${p.say}`);
  },

  say(text, speak = true) { this.add("bot", text, { speak }); this.refreshChips(); },
  cap1(s) { return s.charAt(0).toUpperCase() + s.slice(1); },
  click(id) { const b = document.getElementById(id); if (b) b.click(); },

  help() {
    this.say("Here's what I can do: start a guided tour; fly you to any place (\"take me to the Fairground\", \"take me to Commonwealth Hall\"); tell you about a place (\"what is Balme Library?\"); switch between the Christmas village and the real Legon campus; change day and night; set off fireworks; and open Santa's Village.");
  },

  setTime(want) {
    if (this.mode() !== "real") return this.say(want === "night" ? "It's always a snowy Christmas night in the village." : "The village lives in a snowy night. Day mode is in Real Legon. Say: show me the real campus.");
    if ((this.app.realTime || "day") !== want) this.click("btn-daynight");
    this.say(want === "night" ? "Switching to a snowy Christmas night on campus." : "Here comes the Accra sunshine.");
  },

  async switchMode(target, announce = false) {
    if (this.mode() === target) return;
    if (announce) this.say(target === "real" ? "Taking you to the real Legon campus. Loading the map…" : "Back to the Christmas village.", true);
    this.click("btn-real");
    for (let i = 0; i < 120 && this.mode() !== target; i++) await new Promise(r => setTimeout(r, 250));
    await new Promise(r => setTimeout(r, 500));
    this.refreshChips();
  },

  fly(key) {
    if (!this.app) return;
    this.app.flyToPreset(key);
    document.querySelectorAll(".cam-preset").forEach(b => b.classList.toggle("active", b.dataset.preset === key));
    const cta = document.getElementById("santa-cta");
    if (cta) cta.classList.toggle("show", key === "workshop" && !this.app.realMode);
    if (window.photoCard && photoCard.enabled && this.app.realMode && window.innerWidth >= 760) photoCard.show(key);
  },

  // ---------------- Guided tour ----------------
  startTour() {
    const mode = this.mode();
    const list = UG_GUIDE_TOURS[mode].map(k => this.place(k, mode)).filter(p => p && this.available(p));
    this.endTour(false);
    this.tour = { list, i: -1, paused: false, timer: null, mode };
    this.cap.classList.add("show");
    document.body.classList.add("guide-touring");
    if (window.innerWidth < 760) this.toggle(false);
    this.say(mode === "real" ? `Let's tour the campus: ${list.length} stops. Sit back.` : `Let's tour the village: ${list.length} stops. Sit back.`, false);
    this.step(1);
  },

  step(d) {
    const tour = this.tour;
    if (!tour) return;
    clearTimeout(tour.timer);
    const i = tour.i + d;
    if (i >= tour.list.length) return this.endTour(true, true);
    if (i < 0) return;
    tour.i = i;
    tour.paused = false;
    const p = tour.list[i];
    this.fly(p.key);
    this.cap.querySelector(".gc-step").textContent = `${i + 1} / ${tour.list.length}`;
    this.cap.querySelector(".gc-title").textContent = this.cap1(p.name);
    this.cap.querySelector(".gc-text").textContent = p.say;
    this.paintPause();
    this.add("bot", `${this.cap1(p.name)}: ${p.say}`, { speak: false });
    // Narrate after the camera starts moving, then move on when done
    const words = p.say.split(/\s+/).length;
    const ms = Math.max(6500, words * 420 + 2200);
    this.runBar(ms);
    setTimeout(() => {
      if (this.tour !== tour || tour.i !== i) return;
      const u = this.speak(p.say);
      const advance = () => { if (this.tour === tour && tour.i === i && !tour.paused) tour.timer = setTimeout(() => this.step(1), 1600); };
      if (u) {
        u.onend = advance;
        tour.timer = setTimeout(advance, ms + 6000); // safety if the voice never reports the end
      } else {
        tour.timer = setTimeout(() => this.step(1), ms);
      }
    }, 1100);
    this.refreshChips();
  },

  runBar(ms) {
    const bar = this.cap.querySelector(".gc-bar span");
    bar.style.transition = "none";
    bar.style.width = "0%";
    requestAnimationFrame(() => requestAnimationFrame(() => {
      bar.style.transition = `width ${ms}ms linear`;
      bar.style.width = "100%";
    }));
  },

  togglePause() {
    const tour = this.tour;
    if (!tour) return;
    tour.paused = !tour.paused;
    if (tour.paused) {
      clearTimeout(tour.timer);
      try { speechSynthesis.pause(); } catch (e) { /* ignore */ }
      const bar = this.cap.querySelector(".gc-bar span");
      bar.style.width = getComputedStyle(bar).width;
      bar.style.transition = "none";
    } else {
      try { speechSynthesis.resume(); } catch (e) { /* ignore */ }
      tour.timer = setTimeout(() => this.step(1), 4000);
      this.runBar(4000);
    }
    this.paintPause();
  },

  paintPause() {
    const b = this.cap.querySelector(".gc-pause");
    const paused = this.tour && this.tour.paused;
    b.innerHTML = this.ico(paused ? "play" : "pause");
    b.title = paused ? "Resume" : "Pause";
  },

  endTour(announce, finished = false) {
    if (!this.tour) return;
    clearTimeout(this.tour.timer);
    this.tour = null;
    this.stopSpeaking();
    this.cap.classList.remove("show");
    document.body.classList.remove("guide-touring");
    if (announce) {
      this.say(finished
        ? (this.mode() === "real" ? "That's the end of the campus tour. Ask me to take you anywhere, or switch to night for a Christmas campus." : "That's the end of the village tour. Want to see the real Legon campus next?")
        : "Tour ended. Where to next?");
      if (finished && !this.open) this.toggle(true);
    }
    this.refreshChips();
  },

  // ---------------- Optional AI model ----------------
  async askAI(text) {
    const thinking = this.add("bot thinking", "Thinking…", { speak: false });
    const places = UG_GUIDE_PLACES.filter(p => p.mode === this.mode() || p.mode === "both").map(p => ({ key: p.key, name: p.name }));
    try {
      const res = await fetch(UG_GUIDE_CONFIG.endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          question: text,
          mode: this.mode(),
          places,
          history: this.history.slice(-8).filter(m => m.role !== "bot thinking")
        })
      });
      thinking.remove();
      if (!res.ok) throw new Error("AI " + res.status);
      const data = await res.json();
      if (data.action && data.action.fly) {
        const p = this.place(data.action.fly);
        if (p && this.available(p)) this.fly(p.key);
      }
      this.say(data.reply || "Sorry, I didn't catch that.");
    } catch (e) {
      thinking.remove();
      this.say("I couldn't reach the AI service just now. I can still take you anywhere or start a tour.");
    }
  },

  init(app) {
    this.app = app;
    this.build();
    // Stop the tour if the visitor takes over the camera, switches mode or opens Santa's Village
    const stopIfTouring = () => { if (this.tour) this.endTour(true); };
    document.querySelectorAll(".cam-preset").forEach(b => b.addEventListener("click", stopIfTouring));
    ["btn-real", "btn-santa", "btn-freefly"].forEach(id => {
      const b = document.getElementById(id);
      if (b) b.addEventListener("click", () => { if (this.tour && !this._switching) this.endTour(false); });
    });
    window.addEventListener("keydown", e => {
      if (e.key === "Escape" && this.open && document.activeElement === this.input) this.toggle(false);
    });
    if ("speechSynthesis" in window) { try { speechSynthesis.getVoices(); } catch (e) { /* warm up */ } }
  }
};

// Tours that switch modes click the Real Legon button themselves; don't let that end the new tour
(() => {
  const base = UGGuide.switchMode;
  UGGuide.switchMode = async function (target, announce) {
    this._switching = true;
    try { await base.call(this, target, announce); } finally { this._switching = false; }
  };
})();

window.UGGuide = UGGuide;
window.UG_GUIDE_CONFIG = UG_GUIDE_CONFIG;

<p align="center">
  <img src="assets/brand/logo-mark.svg" alt="Christmas at Legon logo" width="120">
</p>

<h1 align="center">Christmas at Legon</h1>

<p align="center">
  A 3D Christmas experience for the web, Android and iOS: a snowy Christmas village, Santa's Village,<br>
  and the real University of Ghana, Legon campus built from open data.
</p>

<p align="center">
  <a href="http://alive-school.me/ug-legon/"><b>Open the live site</b></a> ·
  <a href="../../releases/tag/android-latest">Android app</a> ·
  <a href="../../releases/tag/ios-latest">iOS build</a>
</p>

<p align="center">
  <img src="docs/screenshots/village-desktop.jpg" alt="The Christmas village at night" width="100%">
</p>

> **Not affiliated with the University of Ghana.** This is an independent, non-commercial fan project by students.

---

## Contents
- [Features](#features)
- [Gift Hunt game (Unity)](#-gift-hunt-game-unity)
- [Screenshots](#screenshots)
- [Controls](#controls)
- [Get the app](#get-the-app)
- [Run it locally](#run-it-locally)
- [How it's built](#how-its-built)
- [Project structure](#project-structure)
- [Deployment](#deployment)
- [Credits & licences](#credits--licences)
- [Roadmap](#roadmap)

## Features

### 🎄 Christmas Village
An animated winter valley: a Gothic cathedral, an alpine clock tower, a Christmas tree square, an ice lake with skaters, a fairground with a Ferris wheel, Santa's workshop, an ice castle, a ski slope with a chairlift, a windmill and reindeer ranch, a gingerbread carousel, a steam train circling the town, Santa's sleigh, aurora, fireworks and falling snow. Nearly 200 villagers go about their day. You can change the greeting on the archway with **💌 Arch Banner**.

### 🗺 Real Legon
Switches to the **real University of Ghana campus**, rebuilt in 3D from open data:
- **Real hills** from open elevation data. Legon Hill and the Great Hall sit up high.
- **Every mapped building** from OpenStreetMap, with white walls, louvred windows and UG-style **terracotta hipped roofs**.
- **Real roads** with lane markings, paved footpaths, parks, pitches and thousands of **shade trees and palms**.
- **Traffic and people:** cars (plenty of taxis) drive the campus roads and students walk the paths.
- **Landmarks and halls:** labels for Balme Library, the Great Hall and the halls of residence; the dock buttons fly to their real positions.
- **☀️ Day / 🌙 Night:** a sunny Accra day, or a snowy Christmas night with lit windows and street lights.
- **📷 Real photos:** flying to a landmark shows freely licensed photos of it from Wikimedia Commons, with the photographer and licence credited.

### 🎅 Santa's Village
Opens [**Santa Is Coming**](https://github.com/Puppo/santa-is-coming) by Luca Del Puppo inside the app: Santa's village with camera tours, a sleigh test flight, animated reindeer and elves, and a Christmas jukebox. Use the **🎅 Santa's Village** button, or fly to **Santa's Workshop** and tap **Enter Santa's Village**. The Christmas village pauses while it's open.

### 🤖 Legon AI Guide
Tap **AI Guide** (the gold button) to get a tour guide who:
- **Walks you through** the Christmas village (11 stops) or the real campus (Balme Library, the Great Hall and the halls). The camera flies stop by stop, with spoken narration, captions and back / pause / next / end controls.
- **Takes you anywhere:** *"take me to Commonwealth Hall"*, *"show me the fairground"*. It switches between the village and Real Legon by itself when needed.
- **Tells you about places:** *"what is Balme Library?"*
- **Controls the app:** *"switch to night"*, *"fireworks"*, *"open Santa's Village"*, *"bird's-eye view"*.
- **Listens and speaks:** type or tap the microphone; answers are read aloud (toggle with the speaker icon). This uses the browser's built-in speech features where available.

The built-in guide runs entirely in the app (free, works offline). Optionally, connect it to Claude for open-ended questions; see [AI Guide: optional Claude connection](#ai-guide-optional-claude-connection).

### 🎮 Gift Hunt game (Unity)
A Unity 6 (URP) game in [`unity/`](unity/README.md): race the clock to find every gift across 12 levels, moving between the Christmas village and the real Legon campus (level 2 is Balme Library), built from the same OpenStreetMap data.
- **The real campus, Legon style:** every building has white walls with louvred windows per floor and orange-red clay hipped roofs, at its storey height from the map
- **Landmarks:** the Balme Library clock tower, the University Square pool and palms, the Main Gate arch, J.B. Danquah (University) Avenue, the Great Hall, the halls, Night Market, Athletic Oval and stadium, and the Botanical Gardens. Places the map cannot pin down (Main Gate, University Square, the Commonwealth Hall tower) are labelled "approximate location"
- **Christmas on campus:** lamp posts and light strings along University Avenue, an 18 m tree at University Square, Night Market stalls and lit trees by each landmark
- **Map and navigation:** the radar shows the real campus map; M opens the whole campus map; a gold marker leads to a landmark and N picks the next one
- Third-person elf with procedural animation, sprint, jump, gamepad and phone touch controls
- Gifts, golden stars, clocks, combos, time bonus, level select and an online leaderboard
- Sound effects from the original +1 Wings sound set, and effects made with the Unity (URP) pipeline of the open-source [effekseer-vfx skill](https://github.com/kanaworksai-hue/effekseer-vfx-skill)
- Everything else is generated by code; see [unity/README.md](unity/README.md) to open it

### ✨ Everywhere
- An **animated logo intro** that starts the moment the app opens (tap to skip).
- **Fits every screen:** phones (portrait and landscape), tablets and desktops, with touch controls and notch-safe spacing.
- **Installable** on Android, iPhone/iPad (Home Screen) and desktop (Chrome/Edge).

## Screenshots

| Christmas village | Santa's Village |
|---|---|
| <img src="docs/screenshots/village-cathedral.jpg" alt="Gothic cathedral in the Christmas village"> | <img src="docs/screenshots/santas-village.jpg" alt="Santa's Village opened inside the app"> |

| Logo intro | On a phone |
|---|---|
| <img src="docs/screenshots/logo-intro.jpg" alt="Animated logo intro frames"> | <img src="docs/screenshots/phone.jpg" alt="The app on a phone" width="220"> |

## Controls

| Action | Mouse / keyboard | Touch |
|---|---|---|
| Orbit the view | Drag | Drag |
| Zoom | Scroll | Pinch |
| Fly to a building | Double-click it | Double-tap it |
| Guided tour, directions, questions | **AI Guide** button (type or speak) | Bot button under the logo |
| Jump to a place | Buttons along the bottom | Swipe the bottom bar, tap a button |
| Free-fly | **F**, then WASD, Space/E up, Q/C down, Shift for speed | — |
| Bird's-eye view | **G** | 🦅 button |
| Cinematic tour | 🚶 Tour | 🚶 Tour |

## Get the app

| Platform | How |
|---|---|
| **Android** | Open the site on your phone and tap **Install** when prompted, or download `christmas-at-legon.apk` from the [android-latest release](../../releases/tag/android-latest). Android will ask you to allow installs from your browser. |
| **iPhone / iPad** | Open the site in Safari, tap **Share**, then **Add to Home Screen**. It opens full-screen like an app. |
| **Desktop** | In Chrome or Edge, click **📲 Get the app** or the install icon in the address bar. |

**About iOS builds:** an unsigned `.ipa` is published to the [ios-latest release](../../releases/tag/ios-latest). Apple only lets *signed* apps run on iPhones, so it needs to be signed with an Apple ID (for example with Sideloadly or AltStore), or through the Apple Developer Program for TestFlight or the App Store. The Home Screen version works on every iPhone without signing.

## Run it locally

It's a static site with no build step:

```bash
git clone https://github.com/Maxorleans55/ug-legon.git
cd ug-legon
python -m http.server 8000
# open http://localhost:8000
```

Real Legon downloads its map data in the browser when `ug-osm.json` isn't present. To bundle the data locally (the deploy does this automatically):

```bash
bash tools/fetch-osm.sh          # OpenStreetMap campus data  -> ug-osm.json
bash tools/fetch-terrain.sh      # elevation tiles            -> terrain/
SANTA_BASE_PATH=/santa/ bash tools/build-santa.sh   # Santa's Village -> santa/
```

### AI Guide: optional Claude connection
The built-in guide answers place, tour and app questions on its own. To let it answer **anything** (with Claude), deploy the small proxy in `tools/ai-guide-worker.js` to Cloudflare Workers. It keeps your Anthropic API key secret; never put an API key in the website.

1. `npm create cloudflare@latest legon-guide -- --type hello-world` and replace `src/index.js` with `tools/ai-guide-worker.js`.
2. `npx wrangler secret put ANTHROPIC_API_KEY` (key from console.anthropic.com).
3. Add the variable `ALLOWED_ORIGINS = "http://alive-school.me,https://maxorleans55.github.io,https://localhost,capacitor://localhost"`.
4. `npx wrangler deploy`, then set `UG_GUIDE_CONFIG.endpoint` at the top of `ug-guide.js` to the Worker URL.

Each open question is one small Claude request billed to your Anthropic account. Set a spend limit in the Anthropic console.

### Native apps (Capacitor 8)

```bash
npm install
npm run android:sync     # copy the site into android/ (open with: npm run android:open)
npm run ios:sync         # copy the site into ios/     (open with: npm run ios:open, needs a Mac with Xcode)
```

App icon and splash sources are in `resources/`. Regenerate them with `npm run android:icons`.

## How it's built

| Layer | Technology |
|---|---|
| 3D engine | [Three.js](https://threejs.org) r128 (WebGL), plain JavaScript, no build step |
| Christmas village | `city3d.js`, the original engine (unchanged), extended by `ug-campus.js` |
| Real Legon | `ug-osm.js`: OpenStreetMap → extruded buildings, hipped roofs, road ribbons, instanced trees; terrain from elevation tiles; cars (glTF) and walkers on the road and path network |
| Santa's Village | React + React Three Fiber app built at deploy time, opened in a portal (`ug-santa.js`) |
| AI Guide | `ug-guide.js`: built-in intent understanding, guided tours, Web Speech API (speech synthesis + recognition); optional Claude via `tools/ai-guide-worker.js` |
| Mobile & desktop | `ug-responsive.js` (layout, camera fit, touch, Android back button), `ug-install.js` (install prompts), `manifest.webmanifest` |
| Apps | [Capacitor](https://capacitorjs.com) 8: `android/` and `ios/`, built by GitHub Actions |

## Project structure

```
├── index.html               Page, UI, logo intro, styles
├── city3d.js                Original Christmas Village engine (AnhTuan30012005)
├── ug-campus.js             Extensions; optional UG-themed village (UG_VILLAGE_THEME)
├── ug-osm.js                Real Legon: OpenStreetMap + terrain + traffic + walkers
├── ug-photos.js             Real campus photos from Wikimedia Commons
├── ug-santa.js              Santa's Village portal
├── ug-responsive.js         Phones, tablets, desktops; touch; back button
├── ug-install.js            "Get the app" prompts (Android, iOS, desktop)
├── ug-icons.js              Interface icons (Lucide)
├── ug-guide.js              Legon AI Guide (tours, directions, voice, optional Claude)
├── manifest.webmanifest     Installable web app
├── assets/                  Logo (brand/), cars (cars/), textures/
├── vendor/                  three.js GLTFLoader, licences
├── tools/                   Data and build scripts (OSM, terrain, Santa, www)
├── resources/               App icon and splash sources
├── android/  ios/           Capacitor native projects
├── docs/screenshots/        README images
└── .github/workflows/       deploy.yml (site), android.yml (APK), ios.yml (IPA)
```

## Deployment

Every push to `main` runs three GitHub Actions workflows:

| Workflow | What it does | Output |
|---|---|---|
| `deploy.yml` | Downloads the OpenStreetMap data and terrain, builds Santa's Village, publishes the site (also refreshes the map data weekly) | GitHub Pages site |
| `android.yml` | Bundles everything into the Android app and builds it | `christmas-at-legon.apk` on the **android-latest** release |
| `ios.yml` | Builds the iOS app on macOS | `christmas-at-legon-unsigned.ipa` on the **ios-latest** release |

**Repository settings needed:**
- **Settings → Pages → Source:** GitHub Actions.
- **Settings → Actions → General → Workflow permissions:** Read and write (so the apps can be published as releases).
- GitHub Pages and public app downloads need the repository to be **public** (or a paid plan for Pages on private repositories).

## Credits & licences

| What | By | Licence |
|---|---|---|
| Christmas Village engine (`city3d.js`, `index.html` base) | [AnhTuan30012005/christmas-village-3d](https://github.com/AnhTuan30012005/christmas-village-3d) | No licence published; all rights reserved by the author |
| Santa Is Coming (Santa's Village) | [Luca Del Puppo](https://github.com/Puppo/santa-is-coming) | MIT; its assets are credited in `santa/CREDITS.md` |
| Map data | © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) | ODbL |
| Elevation | [AWS Terrain Tiles](https://registry.opendata.aws/terrain-tiles/) (SRTM and other public sources) | Open data |
| Campus photos | Photographers on [Wikimedia Commons](https://commons.wikimedia.org/wiki/Category:University_of_Ghana), credited in-app | Each file's own licence (CC BY / CC BY-SA / CC0) |
| Cars | [Kenney Car Kit](https://kenney.nl) | CC0 |
| Grass texture, GLTFLoader, Three.js | [three.js](https://github.com/mrdoob/three.js) | MIT |
| Interface icons | [Lucide](https://lucide.dev) (`ug-icons.js`) | ISC |
| App shell | [Capacitor](https://capacitorjs.com) | MIT |
| Gift Hunt effects (textures and particle shader) | [effekseer-vfx skill](https://github.com/kanaworksai-hue/effekseer-vfx-skill) | MIT |
| Gift Hunt sound effects | +1 Wings sound set (jsfxr, UNLICENSE, and code synthesis) | Original, no licence needed |
| Gift Hunt music | *Jingle Bells*, James Lord Pierpont (1857), synthesised in code | Public domain |
| Optional AI answers | [Claude](https://www.anthropic.com) (Anthropic API, via your own proxy) | Anthropic terms |
| Logo, Real Legon, AI Guide, Gift Hunt, intro, apps and extensions | Christmas at Legon team | — |

## Roadmap
- [ ] Permission from the original Christmas Village author (AnhTuan30012005)
- [ ] Replace `music.mp3` with a properly licensed track (for example the CC/public-domain carols used by Santa Is Coming)
- [ ] Realistic students (Microsoft Rocketbox avatars + Mixamo animations) and smarter campus traffic
- [ ] Photoreal campus: Google Photorealistic 3D Tiles do not cover Legon yet (checked December 2026), so the next step is landmark models from photos or photogrammetry scans
- [ ] Signed iOS build via TestFlight

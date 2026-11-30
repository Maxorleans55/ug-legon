# Christmas at Legon 3D — University of Ghana

A snowy, interactive 3D Christmas version of the University of Ghana, Legon campus, running in the browser with Three.js / WebGL.

> **Built on [Christmas Village 3D](https://github.com/AnhTuan30012005/christmas-village-3d) by AnhTuan30012005.**
> The original repository has no licence, so all rights stay with its author. Get the author's permission before publishing this version publicly.

## What's UG-specific
The **Christmas village uses the original look** (Gothic cathedral, alpine clock tower, crimson archway) with an English interface. The UG-themed village below is still in **`ug-campus.js`**. To switch it back on, set `UG_VILLAGE_THEME = true` at the top of that file. The original engine (`city3d.js`) is unchanged.

UG-themed village (off by default):

- **Balme Library** replaces the Gothic cathedral: white walls, terracotta tiered roofs and a central clock tower.
- **The Great Hall** sits on a snowy Legon Hill behind Akuafo Hall, with a colonnade and a slender clock tower.
- **Legon Main Gate** replaces the welcome arch: UG midnight blue and gold, a "MERRY CHRISTMAS, LEGON" banner, and "University of Ghana · Legon · 1948" and "Integri Procedamus" plaques.
- **Halls of residence**: each outer area is labelled and has its own camera button.

| Area | Hall |
|---|---|
| Ice lake (west) | Legon Hall: The Premier Hall |
| Fairground (east) | Commonwealth Hall: Vandal City |
| North village | Akuafo Hall: Hall of Excellence |
| Ice castle (north-west) | Volta Hall |
| Ski slope (north-east) | Mensah Sarbah Hall |
| Windmill & reindeer (south-west) | Jean Nelson Aka Hall |
| Carousel (south-east) | Elizabeth Frances Sey Hall |

- **📷 Real campus photos**: when you fly to a landmark or hall, a card shows real photos of that place from Wikimedia Commons, with the photographer and licence pulled live from Commons. Turn it on or off with the **📷 Photos** button. Photos are set in **`ug-photos.js`** (`UG_PHOTOS`).

- **🗺 Real Legon**: a living 3D University of Ghana built from open data. You get the **real hills** (Legon Hill and the Great Hall) from open elevation data, and every mapped building with **white walls and UG-style terracotta hipped roofs**. The real roads have lane markings and the footpaths are paved. There are thousands of **shade trees and palms**, **cars driving** the campus roads (lots of taxis) and **students walking** the paths. Switch between **☀️ sunny day** and a **🌙 snowy Christmas night** with lit windows. The code is in **`ug-osm.js`**.

The interface is in English. Use the **💌 Gate Banner** button to change the gate text.

## 📱 Apps: Android, iOS and installable web app
The site works on phones, tablets and desktops (responsive layout, touch controls, notch-safe). It opens with an animated **Christmas at Legon** logo intro (`index.html`, `assets/brand/`).

| Platform | How users get it | Built by |
|---|---|---|
| **Android** | The site offers **"Get the Android app"** → downloads `christmas-at-legon.apk` from the [`android-latest` release](../../releases/tag/android-latest) | `.github/workflows/android.yml` (Capacitor + Gradle, on every push) |
| **iPhone / iPad** | The site shows **Add to Home Screen** steps (full-screen web app). An unsigned `.ipa` is also published to the [`ios-latest` release](../../releases/tag/ios-latest) | `.github/workflows/ios.yml` (Capacitor + Xcode on macOS) |
| **Desktop** (Chrome/Edge) | **📲 Get the app** / the browser's *Install app* | `manifest.webmanifest` |

**About iOS signing:** Apple only lets *signed* apps run on iPhones. The `.ipa` is unsigned. You can sideload it with your own Apple ID (e.g. Sideloadly/AltStore, valid for 7 days), or join the Apple Developer Program ($99/year) and add signing to publish through TestFlight or the App Store. The Home Screen web app works on every iPhone today, with no signing.

Native projects live in `android/` and `ios/` (Capacitor 8). Locally: `npm install`, then `npm run android:sync` / `npm run ios:sync`, and open them in Android Studio / Xcode (Xcode needs a Mac). App icon and splash sources are in `resources/`.

## 🎅 Santa's Village
The **🎅 Santa's Village** button, or flying to **Santa's Workshop** and clicking **Enter Santa's Village**, opens [**Santa Is Coming**](https://github.com/Puppo/santa-is-coming) by **Luca Del Puppo** (MIT licence). It's an interactive 3D Santa's Village with camera tours, a sleigh test flight, animated reindeer and elves, and a Christmas jukebox. While it's open, the Christmas Village pauses its rendering and music; **← Back** returns you to the village.

- It is **built at deploy time** by `tools/build-santa.sh` (pinned to a tested commit) into `santa/`, so it's served at `<your site>/santa/`. `santa/` is git-ignored; nothing needs committing.
- If that build ever fails, the portal opens the author's live site instead.
- Its assets (Poly Haven, Kenney, Quaternius, Wikimedia Commons music) are CC0, public domain or Creative Commons. Their credits ship with the build at `santa/CREDITS.md` and are linked from the portal bar.

## Open data & assets used in Real Legon
| What | Source | Licence |
|---|---|---|
| Buildings, roads, green areas, trees | [OpenStreetMap](https://www.openstreetmap.org/copyright) via Overpass (`tools/fetch-osm.sh` → `ug-osm.json`) | ODbL, © OpenStreetMap contributors |
| Hills / elevation | [AWS Terrain Tiles](https://registry.opendata.aws/terrain-tiles/) (Terrarium; SRTM and other public sources), via `tools/fetch-terrain.sh` → `terrain/` | Open data; see the registry page for per-source attribution |
| Cars (taxi, sedan, van, SUV, truck, police) | [Kenney Car Kit](https://kenney.nl), `assets/cars/` | CC0 (public domain) |
| Grass texture | [three.js examples](https://github.com/mrdoob/three.js), `assets/textures/grass.jpg` | MIT |
| glTF loader | three.js r128 `GLTFLoader.js`, `vendor/` | MIT |
| Trees, people, roofs, road textures | Generated in code (`ug-osm.js`) | — |

## Map data
Real Legon uses map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), available under the Open Database License (ODbL). On every deploy (and weekly), `tools/fetch-osm.sh` downloads the campus from the Overpass API into `ug-osm.json`. If that file is missing, the app downloads the data live in the browser.

If a building or hall isn't labelled, its name is missing in OpenStreetMap. You can add it at [openstreetmap.org](https://www.openstreetmap.org) and it'll show up after the next deploy.

## Photo credits
All real photos are freely licensed files from [Wikimedia Commons, Category: University of Ghana](https://commons.wikimedia.org/wiki/Category:University_of_Ghana). They aren't stored in this repo; they load directly from Commons, and each card shows the photographer, licence and a link to the file page. Commonwealth, Volta, Mensah Sarbah, Jean Nelson Aka and E. F. Sey halls have no open-licence photos on Commons yet. Upload your own there and add the file name to `UG_PHOTOS`.

## Controls
- Drag to orbit, scroll to zoom, **double-click** any building to fly to it.
- **F**: free-fly mode (WASD to fly, drag to look, Space/E up, Q/C down, Shift faster).
- **G**: bird's-eye view.
- **🚶 Tour**: a cinematic fly-through.

## Run locally
It's a static site with no build step:

```bash
python3 -m http.server 8000
# open http://localhost:8000
```

## Deploy
`.github/workflows/deploy.yml` publishes to GitHub Pages on every push to `main`.

## To-do before going public
- [ ] Get permission from the original author (AnhTuan30012005).
- [ ] Replace `music.mp3` with a track you have the rights to (its source is unknown).
- [ ] Have UG check the use of the university's name, colours and motto if this becomes official.

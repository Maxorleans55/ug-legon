# Christmas at Legon 3D — University of Ghana

A snowy, interactive 3D Christmas version of the University of Ghana, Legon campus, running in the browser with Three.js / WebGL.

> **Built on [Christmas Village 3D](https://github.com/AnhTuan30012005/christmas-village-3d) by AnhTuan30012005.**
> The original repository has no licence, so all rights stay with its author. Get the author's permission before publishing this version publicly.

## What's UG-specific
All University of Ghana changes live in **`ug-campus.js`**, which extends the original engine (`city3d.js`, unchanged):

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

- **🗺 Real Legon**: switches from the Christmas village to the **real campus layout** built from OpenStreetMap. Every mapped building is extruded in 3D with lit windows and snowy roofs, along with the real roads, street lights, parks, pitches and trees. Labels show Balme Library, the Great Hall and the halls, and the dock buttons fly to their real positions. The code is in **`ug-osm.js`**.

The interface is in English. Use the **💌 Gate Banner** button to change the gate text.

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

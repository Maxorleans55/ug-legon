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

The interface is in English. Use the **💌 Gate Banner** button to change the gate text.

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

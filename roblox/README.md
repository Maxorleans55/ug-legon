# Gift Hunt on Roblox

Christmas at Legon's Gift Hunt as a Roblox experience. Race the clock to find every gift: first in a snowy
Christmas village at night (levels 1–4), then on the real University of Ghana, Legon campus (levels 5–8),
built from OpenStreetMap data.

## Play it in Roblox Studio

1. Install **Roblox Studio** from <https://create.roblox.com> (sign in with a Roblox account).
2. Download [`GiftHunt.rbxlx`](GiftHunt.rbxlx) from this folder.
3. In Studio: **File > Open from File…** and pick `GiftHunt.rbxlx`.
4. Press **Play** (F5). The server builds both worlds when it starts (the campus takes a few seconds), then the menu opens.

Controls: WASD / arrows to move, Space to jump, **Shift to sprint** (a Sprint button appears on phones),
**P** to pause. Gamepads work too (left-stick click to sprint).

### Turn on the online leaderboard

The leaderboard uses Roblox DataStores. In Studio they only work after you publish:

1. **File > Publish to Roblox** (create a new experience).
2. **Home > Game Settings > Security** and switch on **Enable Studio Access to API Services**.

Until then the leaderboard still works, but only for the current server ("Saved on this server only").
Scores are checked on the server: each one must be reachable by that level (the same caps as the
web leaderboard) and each player may submit at most 6 times a minute.

### Music

Roblox only plays audio uploaded to Roblox. To add background music, put an audio asset id you are
allowed to use in `Config.Sounds.music` in `src/ReplicatedStorage/GiftHunt/Config.lua`
(for example `"rbxassetid://1234567890"`). The other sounds ship with every Roblox client.

## What's in the game

| | |
|---|---|
| **Levels 1–4** | Tree Square, Ice Lake & Fairground, Santa's Workshop, The Whole Valley |
| **Levels 5–8** | Balme Library, Volta Hall, Legon Hall, The Great Hall (real campus) |
| **Pickups** | Gift 100 × combo, golden star 500 × combo, clock +8 s |
| **Combo** | Pick up again within 4 s, up to × 5 |
| **Time bonus** | 20 points for every second left |
| **Modes** | Play, level select, explore the village, explore Legon, leaderboard |

The village has the great Christmas tree, houses with glowing windows, a boulevard and archway,
an ice lake, a fairground (Ferris wheel, carousel, cocoa and kelewele stalls), Santa's workshop,
an ice castle, a ski slope, a windmill and a gingerbread house, with walking villagers and falling snow.

The campus is built from the same OpenStreetMap and terrain data as the website and the Unity game:
smooth terrain from the height grid, around 200 buildings with terracotta roofs and window bands,
roads, shade trees, name signs, and a decorated Christmas tree at each level's landmark.

## How it's built

Everything is made by code from plain text files, so it works with Git and with [Rojo](https://rojo.space).

```
roblox/
├── default.project.json                 Rojo project (same layout as the place file)
├── GiftHunt.rbxlx                       Ready-to-open place file (built from src/)
├── assets/vfx/                          Optional textures from the effekseer-vfx skill (MIT)
├── src/
│   ├── ReplicatedStorage/GiftHunt/
│   │   ├── Config.lua                   Palette, levels, scoring, sounds
│   │   ├── Build.lua                    Part helpers: boxes, cylinders, gables, triangles
│   │   ├── Campus.lua                   Decodes the campus data; heights, buildings, landmarks
│   │   ├── LegonData.lua                GENERATED campus data (OpenStreetMap, ODbL)
│   │   ├── UI.lua                       Menus, HUD, radar, toasts
│   │   ├── Fx.lua                       Which effect plays when, colours per world, screen feedback
│   │   └── Vfx/
│   │       ├── Recipes.lua              Effect briefs and layers (effekseer-vfx craft rules)
│   │       └── Player.lua               Plays the recipes on a 60 FPS timeline
│   ├── ServerScriptService/
│   │   ├── GiftHuntServer.server.lua    Builds the worlds, serves the leaderboard
│   │   └── GiftHuntWorld/               Village.lua, Legon.lua, Leaderboard.lua
│   └── StarterPlayer/StarterPlayerScripts/
│       └── GiftHuntClient.client.lua    The game: levels, pickups, timer, sprint, menus
└── tools/
    ├── build-place.py                   src/ -> GiftHunt.rbxlx (no Rojo needed)
    └── mock/                            A small Roblox stand-in to test the game with plain Lua
```

- `tools/roblox-campus-data.py` (in the repo's `tools/`) turns `unity/Assets/GiftHunt/Resources/legon-campus.json`
  into `LegonData.lua`, keeping only the areas around the four real-campus levels.

### Visual effects: effekseer-vfx skill

The effects are made the way the open-source
[effekseer-vfx skill](https://github.com/kanaworksai-hue/effekseer-vfx-skill) (MIT, commit `b0eea10`) works,
adapted to Roblox. The skill itself builds Effekseer effects and renders them in Godot, which Roblox cannot load,
so its method is carried over instead of its files:

- **A brief per effect** (`Vfx/Recipes.lua`): role, dominant shape, palette roles (core, body, dark, matter,
  accent), beats on 60 FPS frames, a layer plan, acceptance lines and things to avoid, in the skill's brief format.
- **Recipes as layers**, with the skill's units: delay and life in 60 FPS frames, curves in percent of life.
  Layer kinds follow its primitives: flash, jagged burst with a dark backing, broken arcs that sweep open and
  erode from the tail, spark tiers with drag and gravity, debris that lands and bounces, smoke, ground rings, a
  seal, a pillar, rising halos, four-point glints, a stepped clock dial and firework rockets.
- **Its craft rules**: time structure (contact, body, secondary, dissipation), value layering, a body that
  changes shape, particles that ease out, and elements that differ in at least three of shape, motion, rhythm,
  material and secondary motion:

| Effect | When | Category | Shape | Motion | Rhythm |
|---|---|---|---|---|---|
| `VFX_Gift_Pop` | gift | hit | jagged burst, ribbon arcs | radial burst, then droop | shortest, 0.9 s |
| `VFX_Star_Rise` | golden star | holy | pillar of light, star seal | rises, eases in, holds | 1.6 s, no white flash |
| `VFX_Clock_Rewind` | clock | charge | glass dial, shards | ticks backwards inward, one release | stepped ticks |
| `VFX_Land_Puff` | landing from a jump | hit | ring of snow or dust at the feet | kicked out along the ground | 0.5 s |
| `VFX_Level_Clear` | level complete | finisher | three firework shells | rockets climb, shells open | 2.4 s |

- **Daylight**: on the sunny campus the bodies switch from glowing Neon to an alpha-blended saturated colour (the
  skill notes additive colour washes out to white on a bright stage) and snow turns into Harmattan dust.
- **Review frame by frame**: `tools/mock/vfx.lua` lints every recipe against those rules, plays each effect
  through the real player at night and in daylight, and can save every frame. The
  browser preview's **Effects lab** plays those frames with a review strip of the beats, next to a 5.5-stud dummy.
- **Textures**: the skill's flash, hit-star and smoke flipbook are in `assets/vfx/`. They are optional (Roblox
  only shows images uploaded to it); see [assets/vfx/README.md](assets/vfx/README.md).
- The skill asks for an independent reviewer to score each effect. These were checked by their author only.
### Working with Rojo

```
rojo serve            # in this folder, then connect from the Rojo plugin in Studio
rojo build -o GiftHunt.rbxlx
```

### Rebuild and test without Studio

```
python3 tools/roblox-campus-data.py unity/Assets/GiftHunt/Resources/legon-campus.json roblox/src/ReplicatedStorage/GiftHunt/LegonData.lua
python3 roblox/tools/build-place.py roblox/src roblox/GiftHunt.rbxlx
cd roblox && luacheck src && lua5.1 tools/mock/vfx.lua src && lua5.1 tools/mock/run.lua src
```

The mock test builds both worlds, checks the terrain voxel arrays, plays all eight levels by walking to
every pickup, checks the leaderboard rules, lets the timer run out, and tries explore mode, pause and sprint.
It is not Roblox itself, so always give the game a real play in Studio after big changes.

## Credits

- Map data © OpenStreetMap contributors, ODbL. Terrain: AWS Terrain Tiles.
- Not affiliated with the University of Ghana or Roblox.

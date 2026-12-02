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
├── src/
│   ├── ReplicatedStorage/GiftHunt/
│   │   ├── Config.lua                   Palette, levels, scoring, sounds
│   │   ├── Build.lua                    Part helpers: boxes, cylinders, gables, triangles
│   │   ├── Campus.lua                   Decodes the campus data; heights, buildings, landmarks
│   │   ├── LegonData.lua                GENERATED campus data (OpenStreetMap, ODbL)
│   │   ├── UI.lua                       Menus, HUD, radar, toasts
│   │   └── Fx.lua                       Pickup and celebration effects
│   ├── ServerScriptService/
│   │   ├── GiftHuntServer.server.lua    Builds the worlds, serves the leaderboard
│   │   └── GiftHuntWorld/               Village.lua, Legon.lua, Leaderboard.lua
│   └── StarterPlayer/StarterPlayerScripts/
│       └── GiftHuntClient.client.lua    The game: levels, pickups, timer, sprint, menus
└── tools/
    ├── build-place.py                   src/ -> GiftHunt.rbxlx (no Rojo needed)
    └── mock/                            A small Roblox stand-in to test the game with plain Lua
```

- The pickup effects follow the craft rules of the open-source
  [effekseer-vfx skill](https://github.com/kanaworksai-hue/effekseer-vfx-skill) used by the Unity version:
  a contact flash, then a ring that grows and thins, then sparks that rise and slow, and a soft puff that fades last.
- `tools/roblox-campus-data.py` (in the repo's `tools/`) turns `unity/Assets/GiftHunt/Resources/legon-campus.json`
  into `LegonData.lua`, keeping only the areas around the four real-campus levels.

### Working with Rojo

```
rojo serve            # in this folder, then connect from the Rojo plugin in Studio
rojo build -o GiftHunt.rbxlx
```

### Rebuild and test without Studio

```
python3 tools/roblox-campus-data.py unity/Assets/GiftHunt/Resources/legon-campus.json roblox/src/ReplicatedStorage/GiftHunt/LegonData.lua
python3 roblox/tools/build-place.py roblox/src roblox/GiftHunt.rbxlx
cd roblox && luacheck src && lua5.1 tools/mock/run.lua src
```

The mock test builds both worlds, checks the terrain voxel arrays, plays all eight levels by walking to
every pickup, checks the leaderboard rules, lets the timer run out, and tries explore mode, pause and sprint.
It is not Roblox itself, so always give the game a real play in Studio after big changes.

## Credits

- Map data © OpenStreetMap contributors, ODbL. Terrain: AWS Terrain Tiles.
- Not affiliated with the University of Ghana or Roblox.

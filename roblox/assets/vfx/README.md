# VFX textures (optional)

Textures from the open-source [effekseer-vfx skill](https://github.com/kanaworksai-hue/effekseer-vfx-skill)
(MIT, see `LICENSE-effekseer-vfx-skill.txt`, commit `b0eea10`), the same ones the Unity version uses.

| File | Used for | Config key |
|---|---|---|
| `T_Flash.png` | contact and release flashes, twinkles | `flash`, `glint` |
| `T_MaskHitStar.png` | the gift's jagged burst | `burst` |
| `T_Smoke_2x2.png` | dust, mist and firework smoke (2 x 2 flipbook) | `smoke` |

The game does **not** need them: without them every sprite is drawn with GUI shapes. To use them, Roblox
needs them uploaded to your account:

1. In Roblox Studio open **View > Asset Manager**, click **Bulk Import** and pick the three PNGs.
2. Right-click each image > **Copy Asset ID**.
3. Paste the ids into `Config.VfxTextures` in `src/ReplicatedStorage/GiftHunt/Config.lua`,
   for example `flash = "rbxassetid://1234567890"` (use the T_Flash id for both `flash` and `glint`).

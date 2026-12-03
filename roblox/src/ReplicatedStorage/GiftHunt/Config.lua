-- Gift Hunt (Christmas at Legon) - shared settings: palette, scale, levels and scoring.
-- Written in plain Lua 5.1 syntax (valid Luau) so it can be syntax-checked outside Roblox.

local Config = {}

-- 1 metre = 3 studs (a Roblox avatar is about 5.5 studs tall)
Config.S = 3

-- The real campus is built away from the village, at this offset
Config.LEGON_ORIGIN = Vector3.new(6000, 0, 0)

-- Art bible: chunky low-poly winter storybook. Night village (cold moon, warm windows); sunny campus.
local function rgb(h)
	return Color3.fromHex(h)
end
Config.Palette = {
	Snow = rgb("EEF3FA"), SnowShade = rgb("C9D6E8"), Stone = rgb("6E7686"), Wall = rgb("8A5A3C"), WallLight = rgb("C9A37A"),
	Timber = rgb("4A2F22"), RoofEdge = rgb("7B2E2E"), Pine = rgb("2F6B45"), PineDark = rgb("1F4A33"), Navy = rgb("173A8A"),
	Gold = rgb("D8AC34"), Ice = rgb("A9D8F2"), Window = rgb("FFC864"), Night = rgb("0B1430"), Shadow = rgb("1B2440"),
	GiftRed = rgb("E03A4E"), Star = rgb("FFD34D"), Clock = rgb("6EE7FF"), Skin = rgb("8D5A3B"),
	Wraps = { rgb("D7263D"), rgb("1B998B"), rgb("2E86DE"), rgb("8E44AD"), rgb("F39C12"), rgb("27AE60") },
	Coats = { rgb("B91C1C"), rgb("166534"), rgb("1E3A8A"), rgb("9A6536"), rgb("6B21A8"), rgb("B45309"), rgb("0F766E") },
}

-- Levels. Village distances are in metres around the plaza; real levels centre on a campus landmark.
Config.Levels = {
	{ id = 1, name = "Tree Square", sub = "Warm up around the great Christmas tree", gifts = 8, stars = 0, clocks = 1, time = 60, r0 = 9, r1 = 40, start = { 0, 30 } },
	{ id = 2, name = "Ice Lake & Fairground", sub = "Skate west, ride east", gifts = 10, stars = 1, clocks = 2, time = 85, r0 = 20, r1 = 100, zAbs = 24, start = { 0, 30 } },
	{ id = 3, name = "Santa's Workshop", sub = "The north side: workshop, ice castle and ski slope", gifts = 12, stars = 1, clocks = 2, time = 95, r0 = 25, r1 = 100, zMax = -10, start = { 0, -30 } },
	{ id = 4, name = "The Whole Valley", sub = "Every corner of the village", gifts = 15, stars = 2, clocks = 3, time = 125, r0 = 8, r1 = 105, start = { 0, 40 } },
	{ id = 5, real = true, landmarks = { "balme", "greathall" }, sub = "The real campus: around the main library", gifts = 8, stars = 1, clocks = 1, time = 90, radius = 130 },
	{ id = 6, real = true, landmarks = { "icecastle", "balme" }, sub = "Next door to Balme", gifts = 10, stars = 1, clocks = 2, time = 100, radius = 140 },
	{ id = 7, real = true, landmarks = { "icelake", "workshop", "balme" }, sub = "Legon Hall and its neighbours", gifts = 12, stars = 1, clocks = 2, time = 110, radius = 150 },
	{ id = 8, real = true, landmarks = { "greathall", "balme" }, sub = "The final hunt, up on Legon Hill", gifts = 15, stars = 2, clocks = 3, time = 135, radius = 165 },
}

Config.Points = { gift = 100, star = 500, clock = 50, timeBonus = 20, comboMax = 5, comboWindow = 4, clockSeconds = 8 }

Config.Speed = { walk = 26, sprint = 40 } -- studs per second (about 8.7 and 13 m/s)

-- Sounds. The rbxasset:// ones ship with every Roblox client. For background music, upload or pick
-- an audio asset you may use and put its id here, e.g. "rbxassetid://1234567890".
Config.Sounds = {
	gift = "rbxasset://sounds/electronicpingshort.wav",
	clock = "rbxasset://sounds/clickfast.wav",
	click = "rbxasset://sounds/clickfast.wav",
	win = "rbxasset://sounds/victory.wav",
	music = "",
}

-- Optional VFX textures from the effekseer-vfx skill (roblox/assets/vfx). Upload the PNGs in Studio
-- (View > Asset Manager > Bulk Import), right-click each image > Copy Asset ID, and paste the ids here,
-- e.g. flash = "rbxassetid://1234567890". Left empty, the effects draw their shapes with GUI frames.
Config.VfxTextures = {
	flash = "", -- T_Flash.png: contact and release flashes
	burst = "", -- T_MaskHitStar.png: the gift's jagged burst
	glint = "", -- T_Flash.png again: twinkles and the star's raise glint
	smoke = "", -- T_Smoke_2x2.png: dust, mist and firework smoke (a 2 x 2 flipbook)
}

-- Name shown for a level (real levels take their landmark's name)
function Config.LevelName(level, campus)
	if level.name then return level.name end
	local lm = campus and campus.landmarks[level.landmarks[1]]
	return lm and lm.label or "Legon"
end

-- Highest score a run can possibly reach by each level (gifts x5 combo, stars x5, clocks, full time bonus).
function Config.MaxScoreAt(level)
	local total = 0
	for i = 1, math.min(level, #Config.Levels) do
		local l = Config.Levels[i]
		total = total + l.gifts * 500 + l.stars * 2500 + l.clocks * 50 + (l.time + l.clocks * 8) * 20
	end
	return total
end

return Config

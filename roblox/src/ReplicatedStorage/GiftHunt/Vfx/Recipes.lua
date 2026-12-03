-- Gift Hunt VFX recipes, written to the effekseer-vfx skill's craft rules
-- (https://github.com/kanaworksai-hue/effekseer-vfx-skill, MIT): every effect has a brief (key frames,
-- palette roles, beats, layer plan, acceptance, avoid) and a layer list the VFX player runs.
--
-- Units, as in the skill: delay and life are 60 FPS frames, curves are { {percent of life, value}, ... },
-- sizes and distances are studs (a character is about 5.5 studs tall), speeds are studs per second.
-- Colour names in layers ("core", "body", "dark", "matter", "accent") refer to the effect's palette roles;
-- the game may override them when it plays an effect (a gift passes its wrapping colour as "body").
--
-- Element differences (the skill asks for at least three of shape, motion, rhythm, material, secondary):
--   gift  : jagged burst + ribbon arcs | radial burst, then droop | shortest (0.9 s) | paper and light | confetti that lands, snow dust
--   star  : pillar of light + seal     | rises, eases in, sustains | long hold (1.6 s) | pure light      | rising halos, twinkles
--   clock : glass dial + shards        | draws inward, one release | stepped ticks     | glass           | falling shards, sinking mist
local R = {}

local function c(r, g, b) return { r, g, b } end

-- Gift: the frequent pickup. A hit-style pop: tiny, fast, gone.
R.gift = {
	id = "VFX_Gift_Pop",
	category = "hit",
	element = "paper",
	traits = { shape = "jagged burst, ribbon arcs", motion = "radial burst, then droop", rhythm = "shortest, one beat",
		material = "paper and light", secondary = "confetti that lands, snow dust" },
	duration = 0.9,
	budget = 60,
	screen = { kick = 0.6, bloom = 0.15 },
	brief = {
		role = "frequent pickup",
		style = "chunky storybook, festive",
		dominant_shape = "jagged burst in the wrapping colour with ribbon arcs peeling off it",
		palette = { core = c(255, 246, 216), body = c(224, 58, 78), dark = c(90, 20, 32), matter = c(168, 184, 212), accent = c(216, 172, 52) },
		beats = {
			{ frame = 2, name = "contact", expect = "a white-gold point where the gift was, gone by f6" },
			{ frame = 8, name = "body", expect = "the burst keeps the wrapping colour after the flash; three ribbon arcs sweep open" },
			{ frame = 20, name = "secondary", expect = "sparks have slowed and droop; ribbon scraps are falling" },
			{ frame = 46, name = "tail", expect = "only scraps on the snow and a thin dust puff remain" },
		},
		acceptance = {
			"The wrapping colour is still readable after the flash has gone",
			"Nothing covers the character for more than a few frames",
			"Scraps land on the ground instead of vanishing in the air",
		},
		avoid = { "A white blob that lasts", "Sparks flying out at a constant speed in a perfect sphere" },
	},
	layers = {
		{ name = "Contact flash", role = "contact", kind = "sprite", shape = "disc", tex = "flash", add = true,
			color = "core", size = 7.5, life = 4, delay = 1,
			size_curve = { { 0, 0.6 }, { 40, 1 }, { 100, 1.1 } }, alpha_curve = { { 0, 1 }, { 100, 0 } } },
		{ name = "Jagged burst", role = "body", kind = "sprite", shape = "burst", tex = "burst", add = true,
			color = "body", hot = "core", size = 7, life = 13, delay = 2, rays = 7, erode = { { 0, 0 }, { 45, 0.1 }, { 100, 1 } },
			backing = { color = "dark", scale = 1.2 },
			size_curve = { { 0, 0.45 }, { 25, 1.05 }, { 100, 1.2 } }, alpha_curve = { { 0, 1 }, { 60, 0.9 }, { 100, 0 } } },
		{ name = "Ribbon arcs", role = "body", kind = "arcs", color = "body", hot = "core", life = 18, delay = 2, sweep = 5, erode_from = 40,
			grow = { { 0, 0.7 }, { 30, 1.25 }, { 100, 1.6 } },
			strokes = {
				{ radius = 3.0, arc = 130, start = 10, tilt = { 35, 0 }, width = 0.38 },
				{ radius = 3.8, arc = 165, start = 160, tilt = { -25, 40 }, width = 0.3 },
				{ radius = 4.4, arc = 95, start = 260, tilt = { 70, -20 }, width = 0.22, color = "accent" },
			} },
		{ name = "Hot sparks", role = "secondary", kind = "sparks", count = 14, color = "core", color_end = "body",
			speed = { 26, 44 }, drag = 5.5, gravity = 34, spray = { 0, 1, 0 }, spread = 80, life = { 12, 18 }, delay = 2,
			size = 0.22, streak = 0.05 },
		{ name = "Gold embers", role = "secondary", kind = "sparks", count = 8, color = "accent", color_end = "dark",
			speed = { 9, 17 }, drag = 3, gravity = 12, spray = { 0, 1, 0 }, spread = 70, life = { 22, 30 }, delay = 4,
			size = 0.18, streak = 0.02 },
		{ name = "Ribbon scraps", role = "matter", kind = "debris", count = 6, colors = { "body", "accent" },
			size = { 0.55, 0.12, 0.95 }, speed = { 15, 24 }, spray = { 0, 1, 0 }, spread = 60, gravity = 70, bounce = 0.35,
			spin = 9, life = { 40, 50 }, delay = 3, fade_from = 70 },
		{ name = "Snow dust", role = "matter", kind = "smoke", count = 4, color = "matter", tex = "smoke",
			size = { 2.5, 6.5 }, speed = { 5, 8 }, ground = true, rise = 2, life = { 26, 34 }, delay = 5,
			alpha_curve = { { 0, 0 }, { 20, 0.55 }, { 100, 0 } } },
		{ name = "Ground ring", role = "ground", kind = "ring", color = "matter", life = 30, delay = 3, ground = true,
			radius = { { 0, 1.5 }, { 35, 4.5 }, { 100, 6 } }, width = 0.35, segments = 20,
			alpha_curve = { { 0, 0.7 }, { 100, 0 } } },
	},
}

-- Star: the rare reward. Holy skeleton: no white flash, a slow fade-in, a rising pillar that holds, then thins.
R.star = {
	id = "VFX_Star_Rise",
	category = "holy",
	element = "light",
	traits = { shape = "pillar and seal", motion = "rises vertically", rhythm = "eases in and sustains",
		material = "pure light", secondary = "rising halos, twinkles" },
	duration = 1.6,
	budget = 80,
	screen = { kick = 1.2, bloom = 0.35 },
	brief = {
		role = "rare reward",
		style = "chunky storybook, festive",
		dominant_shape = "a golden pillar of light rising out of a star seal on the ground",
		palette = { core = c(255, 251, 234), body = c(255, 211, 77), dark = c(122, 74, 0), matter = c(255, 236, 170), accent = c(255, 255, 255) },
		beats = {
			{ frame = 4, name = "raise glint", expect = "a soft four-point glint, no white blob" },
			{ frame = 24, name = "body", expect = "the pillar has risen and the star seal holds on the ground" },
			{ frame = 56, name = "hold", expect = "halos climb the pillar; twinkles pop around it" },
			{ frame = 92, name = "tail", expect = "the pillar has thinned to a thread; a few motes still rising" },
		},
		acceptance = { "Reads as a blessing, not an explosion", "The seal pins the effect to the ground", "The hold keeps moving (halos, twinkles)" },
		avoid = { "An attack-style white flash", "A static column that switches off at once" },
	},
	layers = {
		{ name = "Raise glint", role = "contact", kind = "sprite", shape = "glint", tex = "star", add = true,
			color = "core", size = 10, life = 12, delay = 0, spin = 120,
			size_curve = { { 0, 0.3 }, { 35, 1 }, { 100, 0.6 } }, alpha_curve = { { 0, 0 }, { 30, 1 }, { 100, 0 } } },
		{ name = "Star seal", role = "ground", kind = "seal", color = "body", life = 92, delay = 2, ground = true,
			radius = { { 0, 1 }, { 15, 5.4 }, { 22, 4.8 }, { 100, 5 } }, points = 5, width = 0.3, spin = 25,
			alpha_curve = { { 0, 0 }, { 12, 1 }, { 75, 0.9 }, { 100, 0 } } },
		{ name = "Pillar", role = "body", kind = "column", color = "body", core = "core", life = 84, delay = 4, ground = true,
			height = { { 0, 0 }, { 25, 19 }, { 100, 22 } }, radius = { { 0, 0.4 }, { 20, 1.5 }, { 65, 1.3 }, { 100, 0 } },
			alpha_curve = { { 0, 0 }, { 15, 0.55 }, { 70, 0.45 }, { 100, 0 } } },
		{ name = "Rising halos", role = "secondary", kind = "halos", color = "body", hot = "core", count = 3, every = 14, life = 40, delay = 10,
			rise = { 1, 17 }, radius = { { 0, 3.4 }, { 100, 1.2 } }, width = 0.28, segments = 14,
			alpha_curve = { { 0, 0 }, { 15, 1 }, { 100, 0 } } },
		{ name = "Twinkles", role = "secondary", kind = "glints", count = 10, color = "core", size = 2.6, around = { 2, 5.5 }, height = { 2, 17 },
			delay = { 12, 72 }, pop = 3, hold = 7, pinch = 5 },
		{ name = "Rising motes", role = "dissipation", kind = "motes", count = 18, color = "matter", size = 0.3, around = { 0.5, 3 },
			rise = { 6, 11 }, drag = 0.8, swirl = 2.5, life = { 36, 54 }, delay = { 8, 50 } },
	},
}

-- Clock: time bonus. Charge skeleton inverted to a rewind: a long stepped draw-in, then one release.
R.clock = {
	id = "VFX_Clock_Rewind",
	category = "charge",
	element = "glass",
	traits = { shape = "dial, broken ring, shards", motion = "draws inward, then snaps out", rhythm = "stepped ticks, one release",
		material = "glass", secondary = "falling shards, sinking mist" },
	duration = 1.15,
	budget = 60,
	screen = { kick = 0.8, bloom = 0.2 },
	brief = {
		role = "time bonus",
		style = "chunky storybook, festive",
		dominant_shape = "a glass clock dial that ticks backwards and shrinks, then shatters outward",
		palette = { core = c(232, 253, 255), body = c(110, 231, 255), dark = c(14, 79, 99), matter = c(207, 246, 255), accent = c(255, 255, 255) },
		beats = {
			{ frame = 4, name = "dial", expect = "a glass ring with twelve ticks faces the player" },
			{ frame = 26, name = "rewind", expect = "the hand has stepped backwards and the dial has shrunk in clear ticks" },
			{ frame = 38, name = "release", expect = "the only flash; a broken ring snaps outward" },
			{ frame = 62, name = "tail", expect = "glass shards have fallen; a pale mist sinks" },
		},
		acceptance = { "The rhythm is stepped (tick, tick, tick), not a smooth zoom", "Exactly one flash, at the release", "Shards fall under gravity" },
		avoid = { "A recoloured gift burst", "Smooth constant shrinking" },
	},
	layers = {
		{ name = "Glass dial", role = "anticipation", kind = "dial", color = "body", hot = "core", dark = "dark", life = 40, delay = 0, face_camera = true,
			radius = { { 0, 5.5 }, { 20, 5.5 }, { 25, 4.6 }, { 40, 4.6 }, { 45, 3.8 }, { 60, 3.8 }, { 65, 3.1 }, { 80, 3.1 }, { 88, 2.4 }, { 100, 2.2 } },
			hand = { { 0, 0 }, { 20, 0 }, { 25, -90 }, { 40, -90 }, { 45, -180 }, { 60, -180 }, { 65, -270 }, { 80, -270 }, { 88, -360 }, { 100, -360 } },
			alpha_curve = { { 0, 0 }, { 8, 1 }, { 88, 1 }, { 100, 0 } } },
		{ name = "Inward motes", role = "anticipation", kind = "motes", count = 14, color = "body", size = 0.28, inward = 7,
			life = { 12, 16 }, delay = { 0, 22 }, face_camera = true },
		{ name = "Release flash", role = "contact", kind = "sprite", shape = "disc", tex = "flash", add = true,
			color = "core", size = 9, life = 5, delay = 37,
			size_curve = { { 0, 0.5 }, { 40, 1 }, { 100, 1.2 } }, alpha_curve = { { 0, 1 }, { 100, 0 } } },
		{ name = "Snap ring", role = "body", kind = "arcs", color = "body", hot = "core", life = 18, delay = 37, sweep = 2, erode_from = 30,
			face_camera = true, grow = { { 0, 0.4 }, { 30, 1.3 }, { 100, 1.8 } },
			strokes = {
				{ radius = 2.6, arc = 100, start = 20, width = 0.32 },
				{ radius = 2.9, arc = 110, start = 150, width = 0.26 },
				{ radius = 2.7, arc = 90, start = 270, width = 0.3 },
			} },
		{ name = "Glass shards", role = "matter", kind = "debris", count = 9, colors = { "matter", "body" }, material = "Glass",
			size = { 0.35, 0.35, 0.8 }, speed = { 14, 22 }, spray = { 0, 0.4, 0 }, spread = 160, gravity = 55, bounce = 0,
			spin = 12, life = { 22, 30 }, delay = 38, fade_from = 55 },
		{ name = "Sinking mist", role = "dissipation", kind = "smoke", count = 3, color = "matter", tex = "smoke",
			size = { 3, 6 }, speed = { 1, 3 }, rise = -2.5, life = { 26, 32 }, delay = 40,
			alpha_curve = { { 0, 0 }, { 25, 0.45 }, { 100, 0 } } },
	},
}

-- Landing puff: a light, frequent ground hit. No flash.
R.land = {
	id = "VFX_Land_Puff",
	category = "hit",
	element = "snow",
	duration = 0.5,
	budget = 20,
	brief = {
		role = "frequent footstep feedback",
		style = "chunky storybook, festive",
		dominant_shape = "a low ring of snow (or Harmattan dust on the campus) kicked out along the ground",
		palette = { core = c(255, 255, 255), body = c(238, 243, 250), dark = c(120, 136, 168), matter = c(160, 176, 206) },
		beats = {
			{ frame = 3, name = "kick", expect = "puffs leave the feet along the ground" },
			{ frame = 24, name = "tail", expect = "puffs have slowed, grown and thinned" },
		},
		acceptance = { "Stays at the feet; never covers the character" },
		avoid = { "A flash or ring on every landing" },
	},
	layers = {
		{ name = "Kicked snow", role = "matter", kind = "smoke", count = 6, color = "matter", tex = "smoke", ring = true,
			size = { 1.4, 4 }, speed = { 9, 13 }, ground = true, rise = 1, drag = 4, life = { 18, 26 }, delay = 0,
			alpha_curve = { { 0, 0.6 }, { 100, 0 } } },
		{ name = "Flakes", role = "secondary", kind = "sparks", count = 7, color = "body", color_end = "matter",
			speed = { 8, 14 }, drag = 2, gravity = 40, spray = { 0, 1, 0 }, spread = 55, life = { 10, 16 }, delay = 1,
			size = 0.16, streak = 0, ground = true },
	},
}

-- Level clear: the finisher. Three fireworks shells, each its own colour family.
local function shell(n, at, delay, color, dark)
	local p = "Shell " .. n .. " "
	return {
		{ name = p .. "rocket", role = "anticipation", kind = "rocket", color = "core", from = { at[1], 0, at[3] }, to = at, life = 22, delay = delay },
		{ name = p .. "flash", role = "contact", kind = "sprite", shape = "disc", tex = "flash", add = true, color = "core", offset = at,
			size = 9, life = 4, delay = delay + 22, alpha_curve = { { 0, 1 }, { 100, 0 } } },
		{ name = p .. "burst", role = "body", kind = "sparks", count = 30, color = color, color_end = dark, offset = at,
			speed = { 30, 40 }, drag = 2.4, gravity = 9, spread = 180, life = { 34, 46 }, delay = delay + 23, size = 0.45, streak = 0.07 },
		{ name = p .. "crackle", role = "secondary", kind = "glints", count = 6, color = "core", size = 2.2, offset = at,
			around = { 6, 12 }, height = { -4, 4 }, delay = { delay + 36, delay + 50 }, pop = 2, hold = 3, pinch = 4 },
		{ name = p .. "smoke", role = "dissipation", kind = "smoke", count = 2, color = "matter", tex = "smoke", offset = at,
			size = { 7, 13 }, speed = { 1, 2 }, rise = -1, life = { 44, 52 }, delay = delay + 40,
			alpha_curve = { { 0, 0 }, { 30, 0.1 }, { 100, 0 } } },
	}
end
R.clear = {
	id = "VFX_Level_Clear",
	category = "finisher",
	element = "fireworks",
	duration = 2.4,
	budget = 150,
	screen = { kick = 1.5, bloom = 0.5 },
	brief = {
		role = "level finisher",
		style = "chunky storybook, festive",
		dominant_shape = "three fireworks shells opening above the player, red, gold and ice blue",
		palette = { core = c(255, 250, 235), body = c(255, 211, 77), dark = c(60, 30, 20), matter = c(120, 125, 150) },
		beats = {
			{ frame = 12, name = "rockets", expect = "the first trail climbs" },
			{ frame = 24, name = "first shell", expect = "red shell opens with one short flash" },
			{ frame = 70, name = "crackle", expect = "the third shell crackles while the first fades" },
			{ frame = 140, name = "tail", expect = "drifting smoke only" },
		},
		acceptance = { "Each shell has its own colour family", "The sparks slow and droop instead of flying forever" },
		avoid = { "All three shells at once", "Smoke covering the player" },
	},
	layers = {},
}
for _, l in ipairs(shell(1, { -10, 20, 4 }, 0, { 255, 90, 110 }, { 120, 20, 40 })) do table.insert(R.clear.layers, l) end
for _, l in ipairs(shell(2, { 11, 24, -3 }, 18, { 255, 211, 77 }, { 140, 70, 0 })) do table.insert(R.clear.layers, l) end
for _, l in ipairs(shell(3, { 1, 28, 8 }, 36, { 120, 235, 255 }, { 20, 70, 110 })) do table.insert(R.clear.layers, l) end

R.order = { "gift", "star", "clock", "land", "clear" }
return R

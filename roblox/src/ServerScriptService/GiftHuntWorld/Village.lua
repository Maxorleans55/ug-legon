-- Gift Hunt - builds the snowy Christmas village (levels 1 to 4) around the world origin.
-- Layout in metres (x 3 = studs): plaza r24 with the great tree, house rings at r32 and r50,
-- a boulevard and archway to the south, and six attractions around the valley.
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")

local GH = ReplicatedStorage:WaitForChild("GiftHunt")
local Config = require(GH.Config)
local Build = require(GH.Build)

local S = Config.S
local P = Config.Palette
local M = Enum.Material

local Village = {}
Village.BOUND = 108 -- metres

Village.SPOTS = {
	icelake = { -80, 0 }, fair = { 80, 0 }, workshop = { 0, -82 }, castle = { -64, -64 },
	ski = { 64, -66 }, windmill = { -64, 64 }, ginger = { 64, 64 },
}

local seed = 2512
local function rnd()
	seed = (seed * 1103515245 + 12345) % 2147483648
	return seed / 2147483648
end

local function v(x, y, z)
	return Vector3.new(x * S, y * S, z * S)
end

local function folder(name, parent)
	local f = Instance.new("Folder")
	f.Name = name
	f.Parent = parent
	return f
end

local function model(name, parent)
	local m = Instance.new("Model")
	m.Name = name
	m.Parent = parent
	return m
end

local function glow(parent, pos, color, radius, range, brightness)
	local b = Build.ball(parent, pos, radius, color, M.Neon, false)
	if range then
		local l = Instance.new("PointLight")
		l.Color = color
		l.Range = range
		l.Brightness = brightness or 1.5
		l.Shadows = false
		l.Parent = b
	end
	return b
end

local function sign(part, face, text, bg, fg)
	local g = Instance.new("SurfaceGui")
	g.Face = face
	g.LightInfluence = 0
	g.SizingMode = Enum.SurfaceGuiSizingMode.PixelsPerStud
	g.PixelsPerStud = 20
	g.Parent = part
	local t = Instance.new("TextLabel")
	t.Size = UDim2.fromScale(1, 1)
	t.BackgroundColor3 = bg or P.Navy
	t.TextColor3 = fg or P.Star
	t.Font = Enum.Font.FredokaOne
	t.TextScaled = true
	t.Text = text
	t.Parent = g
	return g
end

-- ground ---------------------------------------------------------------------------------------
local function ground(root)
	local terrain = Workspace.Terrain
	terrain:FillCylinder(CFrame.new(0, -3 * S / 2, 0), 3 * S, 128 * S, M.Snow)
	-- rolling snow hills and rocky mountains beyond the fence
	for i = 0, 27 do
		local a = i / 28 * math.pi * 2 + rnd() * 0.15
		local r = 150 + rnd() * 40
		local rad = 34 + rnd() * 30
		terrain:FillBall(Vector3.new(math.cos(a) * r * S, -rad * 0.35 * S, math.sin(a) * r * S), rad * S, M.Snow)
		if rnd() < 0.6 then
			terrain:FillBall(Vector3.new(math.cos(a) * (r + 30) * S, -rad * 0.1 * S, math.sin(a) * (r + 30) * S), rad * 0.9 * S, M.Rock)
		end
	end
	for i = 0, 17 do
		local a = i / 18 * math.pi * 2 + 0.2
		local r = 116 + rnd() * 10
		terrain:FillBall(Vector3.new(math.cos(a) * r * S, -7 * S, math.sin(a) * r * S), (12 + rnd() * 6) * S, M.Snow)
	end
	terrain:SetMaterialColor(M.Snow, P.Snow)
	terrain:SetMaterialColor(M.Ice, P.Ice)
	terrain:SetMaterialColor(M.Rock, P.Stone)

	-- invisible fence at the edge of the village
	local fence = folder("Fence", root)
	for i = 0, 63 do
		local a = i / 64 * math.pi * 2
		local p = Vector3.new(math.cos(a) * Village.BOUND * S, 30 * S, math.sin(a) * Village.BOUND * S)
		local w = Build.box(fence, CFrame.lookAt(p, Vector3.new(0, 30 * S, 0)), Vector3.new(Village.BOUND * S * 2 * math.pi / 64 + 4, 60 * S, 2), P.Snow, M.SmoothPlastic)
		w.Transparency = 1
	end
end

-- the great tree --------------------------------------------------------------------------------
local function greatTree(root)
	local m = model("GreatTree", root)
	Build.cyl(m, v(0, 0, 0), 1.6 * S, 3 * S, P.Timber, M.Wood)
	local tiers = Build.tiers(m, v(0, 2, 0), 8 * S, 22 * S, 7, P.Pine, M.Grass, true)
	for i, t in ipairs(tiers) do
		if i % 2 == 0 then t.Color = P.PineDark end
	end
	glow(m, v(0, 25.2, 0), P.Star, 1.6 * S, 60, 3)
	local spin = glow(m, v(0, 25.2, 0), P.Gold, 2.4 * S, nil)
	spin.Transparency = 0.6
	spin:SetAttribute("Pulse", true)
	-- ornaments and a spiral of fairy lights
	for i = 1, 46 do
		local t = (i - 1) / 46
		local a = i * 2.39
		local r = 7.6 * (1 - t * 0.92)
		glow(m, v(math.cos(a) * r, 2.6 + t * 20, math.sin(a) * r), P.Wraps[i % #P.Wraps + 1], 0.55 * S, nil)
	end
	for i = 1, 70 do
		local t = (i - 1) / 70
		local a = t * math.pi * 2 * 5
		local r = 7.9 * (1 - t * 0.93)
		glow(m, v(math.cos(a) * r, 2.2 + t * 21, math.sin(a) * r), P.Window, 0.22 * S, nil)
	end
	-- presents under the tree
	for i = 1, 9 do
		local a = i / 9 * math.pi * 2
		local s = (1.2 + rnd() * 1) * S
		local c = P.Wraps[i % #P.Wraps + 1]
		local pos = v(math.cos(a) * 9.2, 0, math.sin(a) * 9.2) + Vector3.new(0, s / 2, 0)
		local b = Build.box(m, CFrame.new(pos) * CFrame.Angles(0, a, 0), Vector3.new(s, s, s), c, M.SmoothPlastic)
		Build.box(m, b.CFrame, Vector3.new(s + 0.1, s + 0.1, s * 0.2), P.Gold, M.SmoothPlastic, false)
		Build.box(m, b.CFrame, Vector3.new(s * 0.2, s + 0.1, s + 0.1), P.Gold, M.SmoothPlastic, false)
	end
	Build.light(m, v(0, 6, 0), P.Window, 2, 60)
end

-- plaza and boulevard ---------------------------------------------------------------------------
local function lamp(parent, x, z)
	Build.cyl(parent, v(x, 0, z), 0.18 * S, 4.2 * S, P.Shadow, M.Metal)
	Build.box(parent, v(x, 4.3, z), Vector3.new(0.7 * S, 0.3 * S, 0.7 * S), P.Shadow, M.Metal, false)
	glow(parent, v(x, 4.0, z), P.Window, 0.32 * S, 26, 1.6)
end

local function plaza(root)
	local m = model("Plaza", root)
	local disc = Build.cyl(m, Vector3.new(0, 0, 0), 24 * S, 0.8, Color3.fromHex("B8C2D3"), M.Slate)
	disc:SetAttribute("Ground", true)
	local ring = Build.cyl(m, Vector3.new(0, 0.05, 0), 11 * S, 0.8, Color3.fromHex("8F9BB0"), M.Cobblestone)
	ring:SetAttribute("Ground", true)
	for i = 0, 11 do
		local a = i / 12 * math.pi * 2 + 0.26
		lamp(m, math.cos(a) * 22, math.sin(a) * 22)
	end
	-- benches
	for i = 0, 5 do
		local a = i / 6 * math.pi * 2
		local c = CFrame.lookAt(v(math.cos(a) * 15, 0.5, math.sin(a) * 15), Vector3.new(0, 0.5 * S, 0))
		Build.box(m, c, Vector3.new(3.2 * S, 0.25 * S, 0.8 * S), P.Wall, M.Wood)
		Build.box(m, c * CFrame.new(0, 0.5 * S, 0.45 * S), Vector3.new(3.2 * S, 0.8 * S, 0.15 * S), P.Wall, M.Wood)
	end
	-- boulevard south to the archway
	local road = Build.box(m, CFrame.new(0, 0.4, 62 * S), Vector3.new(7 * S, 0.8, 76 * S), Color3.fromHex("A9B4C6"), M.Cobblestone)
	road:SetAttribute("Ground", true)
	for z = 28, 98, 10 do
		lamp(m, -5, z)
		lamp(m, 5, z)
	end
	local arch = model("Archway", root)
	for _, x in ipairs({ -6, 6 }) do
		Build.box(arch, v(x, 4.5, 72), Vector3.new(1.6 * S, 9 * S, 1.6 * S), P.RoofEdge, M.Brick)
		Build.tiers(arch, v(x, 9, 72), 1.2 * S, 2.4 * S, 3, P.Snow, M.Snow, false)
	end
	local beam = Build.box(arch, v(0, 8.6, 72), Vector3.new(13.6 * S, 2.4 * S, 1.2 * S), P.Navy, M.SmoothPlastic)
	sign(beam, Enum.NormalId.Front, "Christmas at Legon")
	sign(beam, Enum.NormalId.Back, "Christmas at Legon")
	for i = 0, 12 do
		glow(arch, v(-6 + i, 10, 72), P.Wraps[i % #P.Wraps + 1], 0.25 * S, nil)
	end
end

-- houses ------------------------------------------------------------------------------------------
local ROOF_TRIM = { P.RoofEdge, P.Navy, P.PineDark, Color3.fromHex("5B2A86") }

local function house(parent, x, z, scale)
	local m = model("House", parent)
	local w, d, h = 7 * scale * S, 6 * scale * S, 4.4 * scale * S
	local base = CFrame.lookAt(Vector3.new(x * S, h / 2, z * S), Vector3.new(0, h / 2, 0))
	local wall = rnd() < 0.5 and P.Wall or P.WallLight
	Build.box(m, base, Vector3.new(w, h, d), wall, M.WoodPlanks)
	-- gable roof along the house's width, snow on top, coloured trim
	local roofH = 2.6 * scale * S
	Build.gable(m, base * CFrame.Angles(0, math.pi / 2, 0), d, w, h, roofH, P.Snow, M.Snow)
	Build.box(m, base * CFrame.new(0, h / 2 + 0.2, 0), Vector3.new(w + 1.4, 0.6, d + 1.4), ROOF_TRIM[math.floor(rnd() * #ROOF_TRIM) + 1], M.SmoothPlastic, false)
	-- door and glowing windows on the side facing the plaza (-Z after lookAt)
	Build.box(m, base * CFrame.new(0, -h / 2 + 1.1 * S * scale, -d / 2 - 0.1), Vector3.new(1.4 * S * scale, 2.2 * S * scale, 0.4), P.Timber, M.Wood)
	for _, sx in ipairs({ -1, 1 }) do
		local win = Build.box(m, base * CFrame.new(sx * w * 0.3, 0.3 * S * scale, -d / 2 - 0.1), Vector3.new(1.3 * S * scale, 1.3 * S * scale, 0.3), P.Window, M.Neon, false)
		win.Name = "Window"
	end
	-- wreath on the door
	glow(m, (base * CFrame.new(0, -h / 2 + 1.9 * S * scale, -d / 2 - 0.35)).Position, P.Pine, 0.35 * S, nil)
	-- chimney
	Build.box(m, base * CFrame.new(w * 0.28, h / 2 + roofH * 0.6, d * 0.1), Vector3.new(0.9 * S, roofH * 1.1, 0.9 * S), P.RoofEdge, M.Brick)
	Build.light(m, (base * CFrame.new(0, 0, -d / 2 - 2)).Position, P.Window, 1.2, 22)
	return m
end

local function houses(root)
	local f = folder("Houses", root)
	local function onBoulevard(a)
		-- skip the south gap where the boulevard leaves the plaza (+Z, angle pi/2)
		local d = math.abs(((a - math.pi / 2) + math.pi) % (math.pi * 2) - math.pi)
		return d < 0.32
	end
	for i = 0, 7 do
		local a = i / 8 * math.pi * 2 + math.pi / 8
		if not onBoulevard(a) then
			house(f, math.cos(a) * 32, math.sin(a) * 32, 0.95)
		end
	end
	for i = 0, 13 do
		local a = i / 14 * math.pi * 2
		if not onBoulevard(a) then
			house(f, math.cos(a) * 50, math.sin(a) * 50, 1.1)
		end
	end
end

-- attractions -------------------------------------------------------------------------------------
local function iceLake(root)
	local c = Village.SPOTS.icelake
	Workspace.Terrain:FillCylinder(CFrame.new(c[1] * S, -0.4 * S, c[2] * S), 0.8 * S, 17 * S, M.Ice)
	local m = model("IceLake", root)
	for i = 0, 15 do
		local a = i / 16 * math.pi * 2
		Build.ball(m, v(c[1] + math.cos(a) * 18, -0.3, c[2] + math.sin(a) * 18), (1 + rnd() * 0.8) * S, P.SnowShade, M.Snow)
	end
	for i = 0, 5 do
		local a = i / 6 * math.pi * 2 + 0.3
		lamp(m, c[1] + math.cos(a) * 20.5, c[2] + math.sin(a) * 20.5)
	end
	-- a skating snowman in the middle
	local sx, sz = c[1] + 4, c[2] - 3
	Build.ball(m, v(sx, 1.1, sz), 1.2 * S, P.Snow, M.Snow)
	Build.ball(m, v(sx, 2.7, sz), 0.85 * S, P.Snow, M.Snow)
	Build.ball(m, v(sx, 3.8, sz), 0.6 * S, P.Snow, M.Snow)
	Build.cyl(m, v(sx, 4.25, sz), 0.45 * S, 0.7 * S, P.Shadow, M.SmoothPlastic)
	Build.box(m, CFrame.new(v(sx, 3.8, sz - 0.7)), Vector3.new(0.25 * S, 0.25 * S, 0.8 * S), Color3.fromHex("F08A24"), M.SmoothPlastic, false)
end

-- The client turns models marked like this: axis "X"/"Y" is the world axis, "Look" is the
-- PrimaryPart's facing; the pivot is the PrimaryPart's position.
local function spinner(m, axis, speed)
	m:SetAttribute("SpinAxis", axis)
	m:SetAttribute("SpinSpeed", speed)
	return m
end

local function fairground(root)
	local c = Village.SPOTS.fair
	local m = model("Fairground", root)
	local cx, cz = c[1], c[2]
	-- Ferris wheel facing the plaza (wheel in the Z-Y plane)
	local hub = v(cx + 6, 13, cz)
	for _, side in ipairs({ -1.6, 1.6 }) do
		for _, leg in ipairs({ -6, 6 }) do
			local foot = v(cx + 6 + side, 0, cz + leg)
			local pos = (foot + hub + Vector3.new(side * S, 0, 0)) / 2
			Build.box(m, CFrame.lookAt(pos, hub + Vector3.new(side * S, 0, 0)), Vector3.new(0.5 * S, 0.5 * S, (hub - foot).Magnitude), P.Gold, M.Metal)
		end
	end
	local wheel = model("FerrisWheel", m)
	local hubPart = Build.cyl(wheel, hub - Vector3.new(0, 0.5 * S, 0), 0.9 * S, 1 * S, P.Gold, M.Metal, false)
	wheel.PrimaryPart = hubPart
	local R = 10
	for i = 0, 11 do
		local a = i / 12 * math.pi * 2
		local p = hub + Vector3.new(0, math.sin(a) * R * S, math.cos(a) * R * S)
		Build.box(wheel, CFrame.lookAt((hub + p) / 2, p), Vector3.new(0.3 * S, 0.3 * S, R * S), P.Snow, M.Metal, false)
		local a2 = (i + 1) / 12 * math.pi * 2
		local p2 = hub + Vector3.new(0, math.sin(a2) * R * S, math.cos(a2) * R * S)
		Build.box(wheel, CFrame.lookAt((p + p2) / 2, p2), Vector3.new(0.35 * S, 0.35 * S, (p2 - p).Magnitude), P.GiftRed, M.Metal, false)
		local cab = Build.box(wheel, CFrame.new(p - Vector3.new(0, 1 * S, 0)), Vector3.new(1.6 * S, 1.4 * S, 1.6 * S), P.Wraps[i % #P.Wraps + 1], M.SmoothPlastic, false)
		cab.Name = "Cabin"
		glow(wheel, p, P.Window, 0.3 * S, nil)
	end
	spinner(wheel, "X", 0.25)
	-- carousel
	local car = model("Carousel", m)
	local cc = v(cx - 6, 0, cz + 10)
	local base = Build.cyl(car, cc, 7 * S, 0.6 * S, P.Navy, M.SmoothPlastic)
	base:SetAttribute("Ground", true)
	car.PrimaryPart = Build.cyl(car, cc, 0.6 * S, 6 * S, P.Gold, M.Metal)
	Build.tiers(car, cc + Vector3.new(0, 6 * S, 0), 7.4 * S, 3 * S, 3, P.GiftRed, M.Fabric, false)
	for i = 0, 7 do
		local a = i / 8 * math.pi * 2
		local p = cc + Vector3.new(math.cos(a) * 5 * S, 0, math.sin(a) * 5 * S)
		Build.cyl(car, p, 0.12 * S, 6 * S, P.Gold, M.Metal, false)
		Build.box(car, CFrame.new(p + Vector3.new(0, 2 * S, 0)) * CFrame.Angles(0, -a, 0), Vector3.new(0.6 * S, 1.2 * S, 2 * S), P.Snow, M.SmoothPlastic, false)
		glow(car, p + Vector3.new(0, 6.2 * S, 0), P.Window, 0.3 * S, nil)
	end
	spinner(car, "Y", 0.6)
	-- stalls
	for i, z in ipairs({ -12, -4 }) do
		local sx = cx - 10
		Build.box(m, v(sx, 1, cz + z), Vector3.new(3 * S, 2 * S, 5 * S), P.Wall, M.WoodPlanks)
		for k = 0, 4 do
			Build.box(m, CFrame.new(v(sx, 3.4, cz + z - 2 + k)) * CFrame.Angles(0, 0, -0.35), Vector3.new(3.8 * S, 0.3 * S, 1 * S), k % 2 == 0 and P.GiftRed or P.Snow, M.Fabric, false)
		end
		glow(m, v(sx - 1.7, 2.6, cz + z), P.Window, 0.3 * S, 18, 1.2)
		local board = Build.box(m, CFrame.lookAt(v(sx - 1.6, 4.4, cz + z), v(sx - 10, 4.4, cz + z)), Vector3.new(4 * S, 1 * S, 0.3), P.Navy, M.SmoothPlastic, false)
		sign(board, Enum.NormalId.Front, i == 1 and "Hot Cocoa" or "Kelewele & Chips")
	end
end

local function workshop(root)
	local c = Village.SPOTS.workshop
	local m = model("Workshop", root)
	local w, d, h = 18 * S, 12 * S, 8 * S
	local base = CFrame.new(c[1] * S, h / 2, c[2] * S)
	Build.box(m, base, Vector3.new(w, h, d), P.RoofEdge, M.Brick)
	Build.gable(m, base * CFrame.Angles(0, math.pi / 2, 0), d, w, h, 5 * S, P.Snow, M.Snow)
	Build.box(m, base * CFrame.new(0, -h / 2 + 2.5 * S, d / 2 + 0.1), Vector3.new(5 * S, 5 * S, 0.5), P.Timber, M.Wood)
	for _, sx in ipairs({ -1, 1 }) do
		Build.box(m, base * CFrame.new(sx * 6 * S, 1 * S, d / 2 + 0.1), Vector3.new(2.6 * S, 2.2 * S, 0.3), P.Window, M.Neon, false)
	end
	local board = Build.box(m, base * CFrame.new(0, h / 2 - 0.6 * S, d / 2 + 0.4), Vector3.new(11 * S, 1.8 * S, 0.4), P.Navy, M.SmoothPlastic, false)
	sign(board, Enum.NormalId.Back, "Santa's Workshop") -- the +Z face looks at the village
	Build.light(m, (base * CFrame.new(0, 0, d / 2 + 6)).Position, P.Window, 2, 40)
	-- stacks of presents and a sleigh
	for i = 0, 10 do
		local s = (0.9 + rnd() * 1.1) * S
		local px = c[1] - 8 + rnd() * 16
		local pz = c[2] + 8 + rnd() * 3
		local b = Build.box(m, CFrame.new(px * S, s / 2, pz * S) * CFrame.Angles(0, rnd() * 3, 0), Vector3.new(s, s, s), P.Wraps[i % #P.Wraps + 1], M.SmoothPlastic)
		Build.box(m, b.CFrame, Vector3.new(s + 0.1, s + 0.1, s * 0.22), P.Gold, M.SmoothPlastic, false)
	end
	local sl = CFrame.new(v(c[1] + 12, 1, c[2] + 9)) * CFrame.Angles(0, 0.4, 0)
	Build.box(m, sl, Vector3.new(2.4 * S, 1.4 * S, 4 * S), P.GiftRed, M.SmoothPlastic)
	Build.box(m, sl * CFrame.new(0, 1.2 * S, 1.4 * S), Vector3.new(2.4 * S, 1.2 * S, 0.5 * S), P.GiftRed, M.SmoothPlastic)
	for _, sx in ipairs({ -1, 1 }) do
		Build.box(m, sl * CFrame.new(sx * 1.1 * S, -0.8 * S, 0), Vector3.new(0.25 * S, 0.25 * S, 5 * S), P.Gold, M.Metal)
	end
end

local function iceCastle(root)
	local c = Village.SPOTS.castle
	local m = model("IceCastle", root)
	local ice = P.Ice
	local corners = { { -7, -7 }, { 7, -7 }, { 7, 7 }, { -7, 7 } }
	for i, k in ipairs(corners) do
		local tp = v(c[1] + k[1], 0, c[2] + k[2])
		local t = Build.cyl(m, tp, 2.4 * S, 11 * S, ice, M.Glacier)
		t.Transparency = 0.1
		Build.tiers(m, tp + Vector3.new(0, 11 * S, 0), 2.9 * S, 5 * S, 4, P.Navy, M.Glacier, false)
		glow(m, tp + Vector3.new(0, 16.4 * S, 0), P.Clock, 0.4 * S, 28, 1.5)
		local n = corners[i % 4 + 1]
		local np = v(c[1] + n[1], 0, c[2] + n[2])
		local mid = (tp + np) / 2 + Vector3.new(0, 3.5 * S, 0)
		local wall = Build.box(m, CFrame.lookAt(mid, np + Vector3.new(0, 3.5 * S, 0)), Vector3.new(1.4 * S, 7 * S, 14 * S), ice, M.Glacier)
		wall.Transparency = 0.15
	end
	-- gate on the side facing the village centre (+X, +Z)
	local keep = Build.cyl(m, v(c[1], 0, c[2]), 3.6 * S, 15 * S, ice, M.Glacier)
	keep.Transparency = 0.05
	Build.tiers(m, v(c[1], 15, c[2]), 4.2 * S, 7 * S, 5, P.Navy, M.Glacier, false)
	glow(m, v(c[1], 22.6, c[2]), P.Clock, 0.6 * S, 40, 2)
end

local function skiSlope(root)
	local c = Village.SPOTS.ski
	-- the slope rises away from the village (towards -Z)
	local cf = CFrame.new(c[1] * S, 5 * S, (c[2] - 6) * S) * CFrame.Angles(0, math.pi, 0)
	Workspace.Terrain:FillWedge(cf, Vector3.new(14 * S, 10 * S, 30 * S), M.Snow)
	Workspace.Terrain:FillBlock(CFrame.new(c[1] * S, 5 * S, (c[2] - 26) * S), Vector3.new(14 * S, 10 * S, 10 * S), M.Snow)
	local m = model("SkiSlope", root)
	for i = 0, 5 do
		local z = c[2] + 8 - i * 6
		local y = math.clamp((c[2] + 9 - z) / 30 * 10, 0, 10)
		for _, sx in ipairs({ -8, 8 }) do
			Build.cyl(m, v(c[1] + sx, y, z), 0.12 * S, 2.2 * S, P.GiftRed, M.SmoothPlastic, false)
			Build.box(m, CFrame.new(v(c[1] + sx, y + 1.9, z + 0.4)), Vector3.new(0.1 * S, 0.7 * S, 0.8 * S), i % 2 == 0 and P.GiftRed or P.Navy, M.Fabric, false)
		end
	end
	-- ski lift pylons
	for i = 0, 3 do
		local z = c[2] + 6 - i * 10
		local y = math.clamp((c[2] + 9 - z) / 30 * 10, 0, 10)
		Build.cyl(m, v(c[1] + 10, y, z), 0.3 * S, 9 * S, P.Stone, M.Metal)
		Build.box(m, v(c[1] + 10, y + 9, z), Vector3.new(4 * S, 0.4 * S, 0.4 * S), P.Stone, M.Metal)
	end
	-- the hut at the top
	local top = v(c[1], 10, c[2] - 26)
	local hut = CFrame.new(top + Vector3.new(0, 1.8 * S, 0))
	Build.box(m, hut, Vector3.new(6 * S, 3.6 * S, 5 * S), P.Wall, M.WoodPlanks)
	Build.gable(m, hut, 6 * S, 5 * S, 3.6 * S, 2.2 * S, P.Snow, M.Snow)
	Build.box(m, hut * CFrame.new(0, 0, 2.55 * S), Vector3.new(1.6 * S, 1.2 * S, 0.3), P.Window, M.Neon, false)
end

local function windmill(root)
	local c = Village.SPOTS.windmill
	local m = model("Windmill", root)
	local base = v(c[1], 0, c[2])
	Build.tiers(m, base, 4.2 * S, 14 * S, 8, P.WallLight, M.Plaster, true)
	Build.tiers(m, base + Vector3.new(0, 13 * S, 0), 2.6 * S, 4 * S, 4, P.RoofEdge, M.Slate, false)
	local hubPos = base + Vector3.new(2.6 * S, 12 * S, 2.6 * S)
	local sails = model("Sails", m)
	-- the sails face the plaza (diagonal, towards +X +Z)
	local face = CFrame.lookAt(hubPos, Vector3.new(0, hubPos.Y, 0))
	sails.PrimaryPart = Build.box(sails, face, Vector3.new(1.2 * S, 1.2 * S, 1.2 * S), P.Timber, M.Wood, false)
	for i = 0, 3 do
		local a = i / 4 * math.pi * 2
		local arm = face * CFrame.Angles(0, 0, a) * CFrame.new(0, 5.5 * S, -0.8 * S)
		Build.box(sails, arm, Vector3.new(0.4 * S, 11 * S, 0.3 * S), P.Timber, M.Wood, false)
		Build.box(sails, arm * CFrame.new(1.1 * S, 0.8 * S, 0), Vector3.new(1.8 * S, 8 * S, 0.15 * S), P.Snow, M.Fabric, false)
	end
	spinner(sails, "Look", 0.5)
	Build.box(m, CFrame.lookAt(base + Vector3.new(3.4 * S, 1.3 * S, 3.4 * S), Vector3.new(0, 1.3 * S, 0)), Vector3.new(1.6 * S, 2.6 * S, 0.4), P.Timber, M.Wood)
	glow(m, base + Vector3.new(2.2 * S, 6 * S, 2.2 * S), P.Window, 0.5 * S, 24, 1.5)
end

local function gingerbread(root)
	local c = Village.SPOTS.ginger
	local m = model("Gingerbread", root)
	local brown = Color3.fromHex("A0612B")
	local w, d, h = 10 * S, 8 * S, 6 * S
	local base = CFrame.lookAt(Vector3.new(c[1] * S, h / 2, c[2] * S), Vector3.new(0, h / 2, 0))
	Build.box(m, base, Vector3.new(w, h, d), brown, M.Sand)
	Build.gable(m, base * CFrame.Angles(0, math.pi / 2, 0), d, w, h, 4 * S, Color3.fromHex("6B3A1A"), M.Sand)
	-- icing trims
	for _, y in ipairs({ -h / 2 + 0.3, h / 2 }) do
		Build.box(m, base * CFrame.new(0, y, 0), Vector3.new(w + 0.8, 0.7, d + 0.8), P.Snow, M.SmoothPlastic, false)
	end
	Build.box(m, base * CFrame.new(0, -h / 2 + 1.3 * S, -d / 2 - 0.1), Vector3.new(2 * S, 2.6 * S, 0.4), P.GiftRed, M.SmoothPlastic)
	for _, sx in ipairs({ -1, 1 }) do
		Build.box(m, base * CFrame.new(sx * w * 0.3, 0.5 * S, -d / 2 - 0.1), Vector3.new(1.6 * S, 1.6 * S, 0.3), P.Window, M.Neon, false)
		-- candy canes by the door
		local cane = base * CFrame.new(sx * 2.2 * S, -h / 2, -d / 2 - 2 * S)
		for k = 0, 7 do
			Build.cyl(m, cane.Position + Vector3.new(0, k * 0.5 * S, 0), 0.35 * S, 0.5 * S, k % 2 == 0 and P.GiftRed or P.Snow, M.SmoothPlastic)
		end
	end
	-- gumdrops on the roof ridge
	for k = -2, 2 do
		local p = (base * CFrame.new(k * 1.8 * S, h / 2 + 4 * S, 0)).Position
		glow(m, p, P.Wraps[(k + 3) % #P.Wraps + 1], 0.6 * S, nil)
	end
	Build.light(m, (base * CFrame.new(0, 0, -d / 2 - 3 * S)).Position, P.Window, 1.6, 30)
end

-- pines, snowmen and villagers --------------------------------------------------------------------
local function clearOfAttractions(x, z, pad)
	for _, c in pairs(Village.SPOTS) do
		if (x - c[1]) ^ 2 + (z - c[2]) ^ 2 < (pad + 22) ^ 2 then return false end
	end
	if math.abs(x) < 9 and z > 20 then return false end -- boulevard
	return true
end

local function pines(root)
	local f = folder("Pines", root)
	local placed = 0
	local tries = 0
	while placed < 150 and tries < 3000 do
		tries = tries + 1
		local a = rnd() * math.pi * 2
		local r = 58 + rnd() * 46
		local x, z = math.cos(a) * r, math.sin(a) * r
		if clearOfAttractions(x, z, 0) then
			local s = 0.7 + rnd() * 0.8
			local base = v(x, 0, z)
			Build.cyl(f, base, 0.35 * S * s, 1.6 * S * s, P.Timber, M.Wood)
			local tiers = Build.tiers(f, base + Vector3.new(0, 1.2 * S * s, 0), 2.6 * S * s, 7 * S * s, 3, rnd() < 0.5 and P.Pine or P.PineDark, M.Grass, true)
			tiers[#tiers].Color = P.Snow
			tiers[#tiers].Material = M.Snow
			placed = placed + 1
		end
	end
	-- a ring of tall pines just outside the fence
	for i = 0, 47 do
		local a = i / 48 * math.pi * 2 + rnd() * 0.05
		local r = 110 + rnd() * 8
		local s = 1.3 + rnd() * 0.7
		Build.tiers(f, v(math.cos(a) * r, 0, math.sin(a) * r), 3 * S * s, 9 * S * s, 3, P.PineDark, M.Grass, false)
	end
end

local function snowman(parent, x, z, face)
	local m = model("Snowman", parent)
	Build.ball(m, v(x, 1.1, z), 1.3 * S, P.Snow, M.Snow)
	Build.ball(m, v(x, 2.8, z), 0.9 * S, P.Snow, M.Snow)
	Build.ball(m, v(x, 4.0, z), 0.65 * S, P.Snow, M.Snow)
	local look = CFrame.lookAt(v(x, 4.0, z), v(face[1], 4.0, face[2]))
	Build.box(m, look * CFrame.new(0, 0, -0.75 * S), Vector3.new(0.22 * S, 0.22 * S, 0.9 * S), Color3.fromHex("F08A24"), M.SmoothPlastic, false)
	Build.cyl(m, v(x, 4.5, z), 0.5 * S, 0.8 * S, P.Shadow, M.SmoothPlastic, false)
	Build.box(m, look * CFrame.new(0, -0.6 * S, 0), Vector3.new(1.5 * S, 0.3 * S, 1.5 * S), P.GiftRed, M.Fabric, false)
end

local function villagers(root)
	local f = folder("Walkers", root)
	for i = 1, 12 do
		local m = model("Villager", f)
		local coat = P.Coats[i % #P.Coats + 1]
		local body = Build.box(m, CFrame.new(0, 2.1 * S, 0), Vector3.new(1.1 * S, 1.4 * S, 0.7 * S), coat, M.Fabric, false)
		body.PivotOffset = CFrame.new(0, -2.1 * S, 0) -- pivot at the feet
		m.PrimaryPart = body
		Build.box(m, CFrame.new(0, 3.2 * S, 0), Vector3.new(0.8 * S, 0.8 * S, 0.8 * S), P.Skin, M.SmoothPlastic, false)
		Build.box(m, CFrame.new(0, 3.7 * S, 0), Vector3.new(0.85 * S, 0.35 * S, 0.85 * S), P.GiftRed, M.Fabric, false)
		Build.ball(m, Vector3.new(0, 4.05 * S, 0), 0.2 * S, P.Snow, M.SmoothPlastic, false)
		Build.box(m, CFrame.new(0, 2.65 * S, 0), Vector3.new(1.15 * S, 0.25 * S, 0.75 * S), P.Snow, M.Fabric, false)
		for _, sx in ipairs({ -0.28, 0.28 }) do
			local leg = Build.box(m, CFrame.new(sx * S, 0.7 * S, 0), Vector3.new(0.4 * S, 1.4 * S, 0.45 * S), P.Shadow, M.SmoothPlastic, false)
			leg.Name = "Leg"
		end
		local r = (i % 3 == 0) and 41 or ((i % 3 == 1) and 27 or 60)
		m:SetAttribute("WalkRadius", r * S)
		m:SetAttribute("WalkSpeed", (1.2 + rnd() * 0.6) * S / r * (i % 2 == 0 and 1 or -1))
		m:SetAttribute("WalkPhase", rnd() * math.pi * 2)
		m:PivotTo(CFrame.new(r * S, 0, 0))
	end
end

function Village.build()
	local root = folder("GiftHuntVillage", Workspace)
	local t0 = os.clock()
	ground(root)
	greatTree(root)
	plaza(root)
	houses(root)
	iceLake(root)
	fairground(root)
	workshop(root)
	iceCastle(root)
	skiSlope(root)
	windmill(root)
	gingerbread(root)
	pines(root)
	local sm = folder("Snowmen", root)
	snowman(sm, 14, 12, { 0, 0 })
	snowman(sm, -16, -10, { 0, 0 })
	snowman(sm, 40, -30, { 0, 0 })
	snowman(sm, -38, 34, { 0, 0 })
	villagers(root)
	local spawn = Instance.new("SpawnLocation")
	spawn.Anchored = true
	spawn.Size = Vector3.new(8, 1, 8)
	spawn.CFrame = CFrame.new(0, 0.2, 30 * S)
	spawn.Transparency = 1
	spawn.CanCollide = false
	spawn.Duration = 0
	spawn.Parent = root
	local n = 0
	for _, d in ipairs(root:GetDescendants()) do
		if d:IsA("BasePart") then n = n + 1 end
	end
	print(string.format("[GiftHunt] Village built: %d parts in %.1fs", n, os.clock() - t0))
	return root
end

return Village

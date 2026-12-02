-- Gift Hunt - builds the real University of Ghana campus (levels 5 to 8) from OpenStreetMap data.
-- Sunny Accra afternoon: green grass, cream walls, terracotta roofs, shade trees along the roads.
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")

local GH = ReplicatedStorage:WaitForChild("GiftHunt")
local Config = require(GH.Config)
local Build = require(GH.Build)
local Campus = require(GH.Campus)

local S = Config.S
local P = Config.Palette

local Legon = {}

local WALLS = { Color3.fromHex("F3EEDF"), Color3.fromHex("EADFC8"), Color3.fromHex("F5F1E6"), Color3.fromHex("E2D2B0") }
local ROOFS = { Color3.fromHex("9C3B26"), Color3.fromHex("8A3324"), Color3.fromHex("A8472C"), Color3.fromHex("6F6A62") }
local GLASS = Color3.fromHex("2B3A55")
local ASPHALT = Color3.fromHex("4A4D52")
local LEAVES = { Color3.fromHex("3E7B32"), Color3.fromHex("4F8A3C"), Color3.fromHex("2F6B2A"), Color3.fromHex("5B9440") }
local BARK = Color3.fromHex("5A4030")

-- Deterministic random numbers so every server builds the same campus
local seed = 5650
local function rnd()
	seed = (seed * 1103515245 + 12345) % 2147483648
	return seed / 2147483648
end

local function folder(name, parent)
	local f = Instance.new("Folder")
	f.Name = name
	f.Parent = parent
	return f
end

-- Smooth terrain from the height grid, written in 64 x 64 voxel chunks
local function buildTerrain(terrain)
	local RES = 4 -- studs per voxel
	local CH = 64
	local grass = Enum.Material.Grass
	local air = Enum.Material.Air
	for _, r in ipairs(Campus.regions) do
		local rr = (r.r + 25) * S
		local cx, cz = Config.LEGON_ORIGIN.X + r.x * S, Config.LEGON_ORIGIN.Z + r.z * S
		local gx0 = math.floor((cx - rr) / RES)
		local gz0 = math.floor((cz - rr) / RES)
		local gx1 = math.ceil((cx + rr) / RES)
		local gz1 = math.ceil((cz + rr) / RES)
		for bx = gx0, gx1, CH do
			for bz = gz0, gz1, CH do
				-- skip chunks that miss the circle completely
				local nearX = math.clamp(cx, bx * RES, (bx + CH) * RES)
				local nearZ = math.clamp(cz, bz * RES, (bz + CH) * RES)
				if (nearX - cx) ^ 2 + (nearZ - cz) ^ 2 <= rr * rr then
					local hs = {}
					local lo, hi = math.huge, -math.huge
					for i = 1, CH do
						hs[i] = {}
						for k = 1, CH do
							local wx = (bx + i - 0.5) * RES
							local wz = (bz + k - 0.5) * RES
							local h = nil
							if (wx - cx) ^ 2 + (wz - cz) ^ 2 <= rr * rr then
								local mx, mz = (wx - Config.LEGON_ORIGIN.X) / S, (wz - Config.LEGON_ORIGIN.Z) / S
								h = Config.LEGON_ORIGIN.Y + Campus.heightM(mx, mz) * S
								lo = math.min(lo, h)
								hi = math.max(hi, h)
							end
							hs[i][k] = h
						end
					end
					if lo < math.huge then
						local y0 = math.floor((lo - 16) / RES) * RES
						local y1 = math.ceil((hi + 2) / RES) * RES
						local ny = (y1 - y0) / RES
						local mats, occ = {}, {}
						for i = 1, CH do
							mats[i], occ[i] = {}, {}
							for j = 1, ny do
								local mrow, orow = {}, {}
								local vy = y0 + (j - 1) * RES
								for k = 1, CH do
									local h = hs[i][k]
									local o = 0
									if h then
										o = math.clamp((h - vy) / RES, 0, 1)
									end
									orow[k] = o
									mrow[k] = o > 0 and grass or air
								end
								mats[i][j], occ[i][j] = mrow, orow
							end
						end
						local region = Region3.new(Vector3.new(bx * RES, y0, bz * RES), Vector3.new((bx + CH) * RES, y1, (bz + CH) * RES))
						terrain:WriteVoxels(region, RES, mats, occ)
						task.wait()
					end
				end
			end
		end
	end
	terrain:SetMaterialColor(Enum.Material.Grass, Color3.fromHex("6FA046"))
end

local function roads(parent)
	local n = 0
	for _, road in ipairs(Campus.roads) do
		local w = math.max(road.w, 4) * S
		for i = 1, #road.pts - 1 do
			local a, b = road.pts[i], road.pts[i + 1]
			local len = math.sqrt((b[1] - a[1]) ^ 2 + (b[2] - a[2]) ^ 2)
			local pieces = math.max(1, math.ceil(len / 9))
			for k = 0, pieces - 1 do
				local t0, t1 = k / pieces, (k + 1) / pieces
				local ax, az = a[1] + (b[1] - a[1]) * t0, a[2] + (b[2] - a[2]) * t0
				local bx, bz = a[1] + (b[1] - a[1]) * t1, a[2] + (b[2] - a[2]) * t1
				local pa = Campus.world(ax, az, 0.1)
				local pb = Campus.world(bx, bz, 0.1)
				local d = pb - pa
				if d.Magnitude > 0.5 then
					local cf = CFrame.lookAt((pa + pb) / 2, pb) * CFrame.new(0, -0.5, 0)
					local p = Build.box(parent, cf, Vector3.new(w, 1.2, d.Magnitude + w * 0.5), ASPHALT, Enum.Material.Asphalt)
					p:SetAttribute("Ground", true)
					n = n + 1
				end
			end
		end
	end
	return n
end

local function landmarkFor(name)
	if name == "" then return nil end
	local lname = string.lower(name)
	for _, l in pairs(Campus.landmarks) do
		local ll = string.lower(l.label)
		if lname == ll or string.find(lname, ll, 1, true) or string.find(ll, lname, 1, true) then
			return l
		end
	end
	return nil
end

local function label(parent, pos, text, big)
	local anchor = Build.box(parent, pos, Vector3.new(1, 1, 1), P.Snow, Enum.Material.SmoothPlastic, false)
	anchor.Transparency = 1
	local gui = Instance.new("BillboardGui")
	gui.Size = big and UDim2.fromOffset(320, 56) or UDim2.fromOffset(220, 40)
	gui.MaxDistance = big and 1400 or 260
	gui.AlwaysOnTop = false
	gui.LightInfluence = 0
	gui.Parent = anchor
	local t = Instance.new("TextLabel")
	t.Size = UDim2.fromScale(1, 1)
	t.BackgroundColor3 = big and P.Navy or Color3.fromHex("1B2440")
	t.BackgroundTransparency = big and 0.1 or 0.35
	t.TextColor3 = big and P.Star or Color3.new(1, 1, 1)
	t.Font = Enum.Font.GothamBold
	t.TextScaled = true
	t.Text = text
	t.Parent = gui
	local c = Instance.new("UICorner")
	c.CornerRadius = UDim.new(0, 10)
	c.Parent = t
	local pad = Instance.new("UIPadding")
	pad.PaddingLeft = UDim.new(0, 8)
	pad.PaddingRight = UDim.new(0, 8)
	pad.PaddingTop = UDim.new(0, 4)
	pad.PaddingBottom = UDim.new(0, 4)
	pad.Parent = t
	return anchor
end

local function buildings(parent, labels)
	local count = 0
	for _, b in ipairs(Campus.buildings) do
		local ring = b.ring
		local lo, hi = math.huge, -math.huge
		for _, p in ipairs(ring) do
			local h = Campus.heightM(p[1], p[2])
			lo = math.min(lo, h)
			hi = math.max(hi, h)
		end
		local lm = landmarkFor(b.name)
		local height = math.max(3, b.h)
		local y0 = (lo - 0.6) * S
		local y1 = (hi + height) * S
		local wallColor = WALLS[math.floor(rnd() * #WALLS) + 1]
		local roofColor = lm and Color3.fromHex("8A2F22") or ROOFS[math.floor(rnd() * #ROOFS) + 1]
		local model = Instance.new("Model")
		model.Name = b.name ~= "" and b.name or "Building"
		local floors = math.max(1, math.min(3, math.floor(height / 3.4)))
		for i = 1, #ring do
			local a, c = ring[i], ring[i % #ring + 1]
			local ax, az = a[1] * S, a[2] * S
			local cx, cz = c[1] * S, c[2] * S
			local len = math.sqrt((cx - ax) ^ 2 + (cz - az) ^ 2)
			if len > 0.3 then
				local mid = Config.LEGON_ORIGIN + Vector3.new((ax + cx) / 2, (y0 + y1) / 2, (az + cz) / 2)
				local dir = Vector3.new(cx - ax, 0, cz - az).Unit
				local cf = CFrame.lookAt(mid, mid + dir)
				Build.box(model, cf, Vector3.new(1.6, y1 - y0, len + 1.6), wallColor, Enum.Material.Plaster)
				-- window bands, one per floor, on longer walls
				if len > 12 then
					local top = (hi + height) * S
					for f = 1, floors do
						local wy = top - (height * S) * (f - 0.45) / floors
						local band = CFrame.lookAt(Config.LEGON_ORIGIN + Vector3.new((ax + cx) / 2, wy, (az + cz) / 2), Config.LEGON_ORIGIN + Vector3.new((ax + cx) / 2, wy, (az + cz) / 2) + dir)
						Build.box(model, band, Vector3.new(1.9, 2.4, len - 4), GLASS, Enum.Material.Glass, false)
					end
				end
			end
		end
		-- flat roof (terracotta), triangulated outline
		local tris = Build.triangulate(ring)
		for _, t in ipairs(tris) do
			local A = Config.LEGON_ORIGIN + Vector3.new(ring[t[1]][1] * S, y1 + 0.4, ring[t[1]][2] * S)
			local B = Config.LEGON_ORIGIN + Vector3.new(ring[t[2]][1] * S, y1 + 0.4, ring[t[2]][2] * S)
			local C = Config.LEGON_ORIGIN + Vector3.new(ring[t[3]][1] * S, y1 + 0.4, ring[t[3]][2] * S)
			Build.triangle(model, A, B, C, roofColor, Enum.Material.Slate, 1.2)
		end
		model.Parent = parent
		if lm and not labels[lm.key] then
			labels[lm.key] = true
			label(parent, Config.LEGON_ORIGIN + Vector3.new(b.cx * S, y1 + 14, b.cz * S), lm.label, true)
		elseif b.name ~= "" and b.size > 14 then
			label(parent, Config.LEGON_ORIGIN + Vector3.new(b.cx * S, y1 + 6, b.cz * S), b.name, false)
		end
		count = count + 1
		if count % 25 == 0 then task.wait() end
	end
	return count
end

local function tree(parent, x, z)
	local base = Campus.world(x, z, -0.2)
	local s = 0.8 + rnd() * 0.5
	Build.cyl(parent, base, 0.45 * S * s, 4.2 * S * s, BARK, Enum.Material.Wood)
	local leaf = LEAVES[math.floor(rnd() * #LEAVES) + 1]
	Build.ball(parent, base + Vector3.new(0, 5.2 * S * s, 0), 3.2 * S * s, leaf, Enum.Material.Grass, false)
	Build.ball(parent, base + Vector3.new(1.4 * S * s, 4.6 * S * s, 0.8 * S * s), 2.3 * S * s, leaf, Enum.Material.Grass, false)
end

local function trees(parent)
	local n = 0
	for _, t in ipairs(Campus.trees) do
		tree(parent, t[1], t[2])
		n = n + 1
	end
	-- shade trees along the main roads, as on the real campus
	for _, road in ipairs(Campus.roads) do
		if road.w >= 6 then
			for i = 1, #road.pts - 1 do
				local a, b = road.pts[i], road.pts[i + 1]
				local dx, dz = b[1] - a[1], b[2] - a[2]
				local len = math.sqrt(dx * dx + dz * dz)
				if len > 1 then
					local nx, nz = -dz / len, dx / len
					local d = 6 + rnd() * 10
					while d < len do
						for side = -1, 1, 2 do
							if rnd() < 0.55 then
								local off = road.w / 2 + 3 + rnd() * 2
								local x = a[1] + dx * d / len + nx * off * side
								local z = a[2] + dz * d / len + nz * off * side
								if Campus.inRegions(x, z, -10) and not Campus.insideBuilding(x, z, 4) then
									tree(parent, x, z)
									n = n + 1
								end
							end
						end
						d = d + 20 + rnd() * 10
					end
				end
			end
		end
	end
	return n
end

-- A decorated Christmas tree at each level's landmark: "Christmas at Legon"
local function christmasTree(parent, x, z)
	local base = Campus.world(x, z, -0.2)
	Build.cyl(parent, base, 0.9 * S, 2 * S, BARK, Enum.Material.Wood)
	Build.tiers(parent, base + Vector3.new(0, 1.5 * S, 0), 4.5 * S, 11 * S, 5, P.Pine, Enum.Material.Grass, true)
	local top = base + Vector3.new(0, 13 * S, 0)
	local star = Build.ball(parent, top, 1.1 * S, P.Star, Enum.Material.Neon, false)
	local l = Instance.new("PointLight")
	l.Color = P.Star
	l.Range = 30
	l.Brightness = 2
	l.Parent = star
	for i = 1, 22 do
		local t = i / 22
		local a = i * 2.4
		local r = 4.3 * S * (1 - t * 0.85)
		Build.ball(parent, base + Vector3.new(math.cos(a) * r, (1.8 + t * 10.5) * S, math.sin(a) * r), 0.35 * S,
			P.Wraps[i % #P.Wraps + 1], Enum.Material.Neon, false)
	end
end

function Legon.build()
	local root = folder("GiftHuntLegon", Workspace)
	local t0 = os.clock()
	buildTerrain(Workspace.Terrain)
	local ground = folder("Roads", root)
	local nr = roads(ground)
	local labels = {}
	local nb = buildings(folder("Buildings", root), labels)
	local nt = trees(folder("Trees", root))
	local deco = folder("Decorations", root)
	local used = {}
	for _, l in ipairs(Config.Levels) do
		if l.real and not used[l.landmarks[1]] then
			used[l.landmarks[1]] = true
			local lm = Campus.landmarks[l.landmarks[1]]
			if lm then
				-- find open ground near the landmark for the tree
				for k = 0, 40 do
					local a = k * 0.9
					local rr = 14 + k * 1.2
					local x, z = lm.x + math.cos(a) * rr, lm.z + math.sin(a) * rr
					if not Campus.insideBuilding(x, z, 6) then
						christmasTree(deco, x, z)
						break
					end
				end
				if not labels[lm.key] then
					labels[lm.key] = true
					label(deco, lm.pos + Vector3.new(0, 30 * S, 0), lm.label, true)
				end
			end
		end
	end
	print(string.format("[GiftHunt] Legon built: %d buildings, %d road pieces, %d trees in %.1fs", nb, nr, nt, os.clock() - t0))
	return root
end

return Legon

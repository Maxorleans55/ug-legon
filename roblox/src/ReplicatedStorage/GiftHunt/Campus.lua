-- Gift Hunt - the real University of Ghana campus data, decoded once and shared by server and client.
-- All campus coordinates are metres (x = east, z = south); world() turns them into studs in the place.
local Config = require(script.Parent.Config)
local D = require(script.Parent.LegonData)

local S = Config.S
local O = Config.LEGON_ORIGIN

local Campus = {}
Campus.attribution = D.attribution

local T = D.terrain
local H = {}
for v in string.gmatch(T.h, "[^,]+") do
	H[#H + 1] = tonumber(v) / 10
end

local function clamp(v, lo, hi)
	if v < lo then return lo end
	if v > hi then return hi end
	return v
end

-- Ground height in metres at a campus point (bilinear over the 12 m grid)
function Campus.heightM(x, z)
	local fx = clamp((x - T.x0) / T.step, 0, T.nx - 1.001)
	local fz = clamp((z - T.z0) / T.step, 0, T.nz - 1.001)
	local i, j = math.floor(fx), math.floor(fz)
	local ax, az = fx - i, fz - j
	local base = j * T.nx + i + 1
	local a, b = H[base], H[base + 1]
	local c, d = H[base + T.nx], H[base + T.nx + 1]
	local top = a + (b - a) * ax
	local bottom = c + (d - c) * ax
	return top + (bottom - top) * az
end

-- Campus metres -> world position in studs (on the ground, plus an optional lift in metres)
function Campus.world(x, z, liftM)
	return O + Vector3.new(x * S, (Campus.heightM(x, z) + (liftM or 0)) * S, z * S)
end

-- World position -> campus metres
function Campus.metres(pos)
	local p = pos - O
	return p.X / S, p.Z / S
end

local function numbers(s)
	local out = {}
	for v in string.gmatch(s, "[^,]+") do
		out[#out + 1] = tonumber(v)
	end
	return out
end

local function lines(s)
	local out = {}
	for line in string.gmatch(s, "[^\n]+") do
		out[#out + 1] = line
	end
	return out
end

-- Buildings: { h = metres, name = string, ring = { {x, z}, ... } }
Campus.buildings = {}
for _, line in ipairs(lines(D.buildings)) do
	local h, name, coords = string.match(line, "^([^|]*)|([^|]*)|(.*)$")
	if h then
		local n = numbers(coords)
		local ring = {}
		for k = 1, #n - 1, 2 do
			ring[#ring + 1] = { n[k], n[k + 1] }
		end
		if #ring >= 3 then
			Campus.buildings[#Campus.buildings + 1] = { h = tonumber(h) or 8, name = name, ring = ring }
		end
	end
end

-- Roads: { w = metres, pts = { {x, z}, ... } }
Campus.roads = {}
for _, line in ipairs(lines(D.roads)) do
	local w, coords = string.match(line, "^([^|]*)|(.*)$")
	if w then
		local n = numbers(coords)
		local pts = {}
		for k = 1, #n - 1, 2 do
			pts[#pts + 1] = { n[k], n[k + 1] }
		end
		if #pts >= 2 then
			Campus.roads[#Campus.roads + 1] = { w = tonumber(w) or 6, pts = pts }
		end
	end
end

Campus.trees = {}
do
	local n = numbers(D.trees)
	for k = 1, #n - 1, 2 do
		Campus.trees[#Campus.trees + 1] = { n[k], n[k + 1] }
	end
end

Campus.regions = D.regions

-- Landmarks: key -> { label, x, z (metres), pos (world, on the ground) }
Campus.landmarks = {}
for key, l in pairs(D.landmarks) do
	Campus.landmarks[key] = { key = key, label = l.label, x = l.x, z = l.z, pos = Campus.world(l.x, l.z) }
end

function Campus.inRegions(x, z, extraM)
	extraM = extraM or 0
	for _, r in ipairs(D.regions) do
		local dx, dz = x - r.x, z - r.z
		local rr = r.r + extraM
		if dx * dx + dz * dz <= rr * rr then return true end
	end
	return false
end

-- Point-in-building test through a coarse grid of building outlines
local CELL = 40
local grid = {}
local function key(gx, gz)
	return gx * 100000 + gz
end
for idx, b in ipairs(Campus.buildings) do
	local minX, maxX, minZ, maxZ = math.huge, -math.huge, math.huge, -math.huge
	for _, p in ipairs(b.ring) do
		minX = math.min(minX, p[1]); maxX = math.max(maxX, p[1])
		minZ = math.min(minZ, p[2]); maxZ = math.max(maxZ, p[2])
	end
	b.cx, b.cz = (minX + maxX) / 2, (minZ + maxZ) / 2
	b.size = math.max(maxX - minX, maxZ - minZ)
	for gx = math.floor(minX / CELL), math.floor(maxX / CELL) do
		for gz = math.floor(minZ / CELL), math.floor(maxZ / CELL) do
			local k = key(gx, gz)
			grid[k] = grid[k] or {}
			table.insert(grid[k], idx)
		end
	end
end

local function inside(ring, x, z)
	local hit = false
	local j = #ring
	for i = 1, #ring do
		local xi, zi = ring[i][1], ring[i][2]
		local xj, zj = ring[j][1], ring[j][2]
		if ((zi > z) ~= (zj > z)) and (x < (xj - xi) * (z - zi) / (zj - zi) + xi) then
			hit = not hit
		end
		j = i
	end
	return hit
end

function Campus.insideBuilding(x, z, padM)
	padM = padM or 0
	local list = grid[key(math.floor(x / CELL), math.floor(z / CELL))]
	if not list then return false end
	for _, idx in ipairs(list) do
		local ring = Campus.buildings[idx].ring
		if inside(ring, x, z) then return true end
		if padM > 0 and (inside(ring, x + padM, z) or inside(ring, x - padM, z) or inside(ring, x, z + padM) or inside(ring, x, z - padM)) then
			return true
		end
	end
	return false
end

return Campus

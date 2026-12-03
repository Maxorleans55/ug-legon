-- Gift Hunt VFX check: lints every recipe against the effekseer-vfx skill's craft rules, plays each one
-- frame by frame through the real VFX player (on the mock engine), and can capture the frames as JSON
-- for the browser review strip.
-- usage: lua5.1 tools/mock/vfx.lua <roblox/src> [capture.json]
local SRC = assert(arg[1], "pass the roblox/src folder")
local OUT = arg[2]
local R = dofile(SRC .. "/../tools/mock/roblox.lua")
local Inst = R.Instance

-- a minimal game: services, terrain, camera, require
local services = {}
R.services = services
local game = Instance.new("DataModel")
_G.game = game
function Inst:GetService(name)
	if not services[name] then
		local s = Instance.new(name)
		s.Name = name
		s.Parent = game
		services[name] = s
	end
	return services[name]
end
local RunService = game:GetService("RunService")
RunService._props.Heartbeat = R.signal()
RunService._props.RenderStepped = R.signal()
local Workspace = game:GetService("Workspace")
local terrain = Instance.new("Terrain")
terrain.Name = "Terrain"
terrain.Parent = Workspace
local camera = Instance.new("Camera")
camera.CFrame = CFrame.lookAt(Vector3.new(0, 12, 34), Vector3.new(0, 4, 0))
camera.FieldOfView = 70
camera.Parent = Workspace
Workspace._props.CurrentCamera = camera

local cache = {}
function _G.require(inst)
	if cache[inst] == nil then
		local chunk = assert(loadfile(inst._file))
		setfenv(chunk, setmetatable({ script = inst }, { __index = _G }))
		cache[inst] = chunk()
	end
	return cache[inst]
end
local function module(name, parent, file)
	local m = Instance.new("ModuleScript")
	m.Name = name
	m._file = file
	m.Parent = parent
	return m
end
local GH = Instance.new("Folder")
GH.Name = "GiftHunt"
GH.Parent = game:GetService("ReplicatedStorage")
local VF = Instance.new("Folder")
VF.Name = "Vfx"
VF.Parent = GH
module("Config", GH, SRC .. "/ReplicatedStorage/GiftHunt/Config.lua")
module("Recipes", VF, SRC .. "/ReplicatedStorage/GiftHunt/Vfx/Recipes.lua")
local playerModule = module("Player", VF, SRC .. "/ReplicatedStorage/GiftHunt/Vfx/Player.lua")

local Recipes = require(VF.Recipes)
local Player = require(playerModule)
Player.autoUpdate = false

local failures, warnings = 0, 0
local function check(cond, msg)
	if cond then return true end
	print("  FAIL " .. msg)
	failures = failures + 1
	return false
end
local function warn(cond, msg)
	if not cond then
		print("  warn " .. msg)
		warnings = warnings + 1
	end
end

local function lum(rgb) return 0.2126 * rgb[1] + 0.7152 * rgb[2] + 0.0722 * rgb[3] end
local function lastFrame(L)
	local d = L.delay or 0
	if type(d) == "table" then d = d[2] end
	local life = L.life or 0
	if type(life) == "table" then life = life[2] end
	if L.kind == "glints" then life = L.pop + L.hold + L.pinch end
	if L.kind == "halos" then d = d + (L.count - 1) * (L.every or 10) end
	return d + life + 2
end
local PARTICLE_KINDS = { sparks = true, motes = true, debris = true, smoke = true, glints = true, sprite = true, halos = true }

print("LINT (effekseer-vfx craft rules)")
for _, name in ipairs(Recipes.order) do
	local r = Recipes[name]
	local b = r.brief
	print(" " .. r.id)
	local frames = math.ceil(r.duration * 60)
	-- brief completeness, as the skill's brief schema asks
	check(b and b.role and b.style and b.dominant_shape and b.palette and b.beats and b.acceptance and b.avoid, "brief is complete")
	for _, beat in ipairs(b.beats) do
		check(beat.frame >= 0 and beat.frame <= frames + 12, "beat '" .. beat.name .. "' inside the duration")
	end
	-- value layering: a hot core, a saturated body, a darker rim or residue
	local pal = b.palette
	check(lum(pal.core) > lum(pal.body) and lum(pal.body) > lum(pal.dark), "value layering: core > body > dark")
	-- every layer has a name and a role; budget
	local particles, contacts, roles = 0, 0, {}
	local lastEnd = 0
	for _, L in ipairs(r.layers) do
		check(L.name and L.role, "layer has a name and role")
		roles[L.role] = true
		if PARTICLE_KINDS[L.kind] then particles = particles + (L.count or 1) end
		if L.role == "contact" then
			contacts = contacts + 1
			if r.category ~= "holy" then
				check(L.life >= 2 and L.life <= 6, L.name .. ": contact lasts 2-5 frames (has " .. L.life .. ")")
			end
		end
		if (L.kind == "sparks" or L.kind == "motes") and L.speed then
			check((L.drag or 0) > 0, L.name .. ": particles ease out (drag > 0), never constant speed")
		end
		lastEnd = math.max(lastEnd, lastFrame(L))
	end
	check(particles <= r.budget, string.format("particle budget %d <= %d", particles, r.budget))
	warn(lastEnd <= frames + 12, string.format("last layer ends by f%d (duration %d)", lastEnd, frames))
	-- time structure: body and an exit for everything; contact for hits and finishers; one release for a charge
	check(roles.body or r.category == "hit" and roles.matter, "has a body")
	check(roles.dissipation or roles.matter or roles.ground, "has an exit (dissipation, matter or ground)")
	if r.category == "charge" then check(contacts == 1, "a charge has exactly one flash, at the release") end
	if r.category == "holy" then
		for _, L in ipairs(r.layers) do
			check(not (L.role == "contact" and L.shape == "disc"), "holy effects use a soft glint, not an attack flash")
		end
	end
	-- the body changes shape, never only scales and fades
	for _, L in ipairs(r.layers) do
		if L.role == "body" then
			local changes = L.erode or L.sweep or L.kind == "column" or L.kind == "dial" or L.kind == "sparks"
			check(changes, L.name .. ": body changes shape (erode, sweep, column, dial)")
		end
	end
end
-- element differences: at least three of shape, motion, rhythm, material, secondary
local named = {}
for _, name in ipairs(Recipes.order) do if Recipes[name].traits then named[#named + 1] = Recipes[name] end end
for i = 1, #named do
	for j = i + 1, #named do
		local a, b, n = named[i].traits, named[j].traits, 0
		for _, k in ipairs({ "shape", "motion", "rhythm", "material", "secondary" }) do
			if a[k] ~= b[k] then n = n + 1 end
		end
		check(n >= 3, string.format("%s vs %s differ in %d of 5 traits", named[i].id, named[j].id, n))
	end
end

-- play every effect through the real player and the renderer
print("PLAY")
local capture = {}
local function hex(c)
	local function b(x) return math.max(0, math.min(255, math.floor(x * 255 + 0.5))) end
	return string.format("%02x%02x%02x", b(c.R), b(c.G), b(c.B))
end
local function r2(v) return math.floor(v * 100 + 0.5) / 100 end
local function quat(cf)
	local m00, m01, m02 = cf.r.X, cf.u.X, cf.b.X
	local m10, m11, m12 = cf.r.Y, cf.u.Y, cf.b.Y
	local m20, m21, m22 = cf.r.Z, cf.u.Z, cf.b.Z
	local tr = m00 + m11 + m22
	if tr > 0 then
		local s = math.sqrt(tr + 1) * 2
		return (m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25 * s
	elseif m00 > m11 and m00 > m22 then
		local s = math.sqrt(1 + m00 - m11 - m22) * 2
		return 0.25 * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s
	elseif m11 > m22 then
		local s = math.sqrt(1 + m11 - m00 - m22) * 2
		return (m01 + m10) / s, 0.25 * s, (m12 + m21) / s, (m02 - m20) / s
	end
	local s = math.sqrt(1 + m22 - m00 - m11) * 2
	return (m02 + m20) / s, (m12 + m21) / s, 0.25 * s, (m10 - m01) / s
end
local function encode(d)
	if d.t == "part" then
		local x, y, z, w = quat(d.cf)
		return { "p", d.shape, r2(d.cf.p.X), r2(d.cf.p.Y), r2(d.cf.p.Z), r2(d.size.X), r2(d.size.Y), r2(d.size.Z),
			r2(x), r2(y), r2(z), r2(w), hex(d.color), r2(d.alpha), d.material }
	end
	local rays = {}
	for i, ray in ipairs(d.rays or {}) do rays[i] = { r2(ray.angle), r2(ray.len) } end
	return { "s", d.shape, r2(d.pos.X), r2(d.pos.Y), r2(d.pos.Z), r2(d.size), r2(d.rot or 0), hex(d.color), hex(d.hot or d.color),
		r2(d.alpha), d.add and 1 or 0, rays, d.backing and hex(d.backing.color) or "", d.backing and d.backing.scale or 1, d.frame or 0 }
end

for _, name in ipairs(Recipes.order) do
	local r = Recipes[name]
	-- where the game plays them: landing at the feet, the clock lifted 3.5 studs (see Fx.lua)
	local origin = name == "land" and Vector3.new(0, 0.2, 0) or (name == "clock" and Vector3.new(0, 6.7, 0) or Vector3.new(0, 3.2, 0))
	local runs = {}
	for _, day in ipairs({ false, true }) do
	Player.clear()
	-- the campus (day) plays with Harmattan dust as matter, as Fx.lua does
	local fx = Player.play(name, origin, { ground = 0, seed = 2512, camera = camera.CFrame, day = day,
		palette = day and { matter = Color3.fromRGB(194, 162, 122) } or nil })
	local frames, peak, maxInst = {}, 0, 0
	local f = 0
	while true do
		Player.update(1 / 60)
		local snap = Player.snapshot()
		local enc = {}
		for i, d in ipairs(snap) do enc[i] = encode(d) end
		frames[#frames + 1] = enc
		peak = math.max(peak, #snap)
		local live = 0
		for _, d in ipairs(Workspace:GetDescendants()) do
			if d:IsA("BasePart") or d.ClassName == "BillboardGui" then live = live + 1 end
		end
		maxInst = math.max(maxInst, live)
		f = f + 1
		if fx.frame >= fx.length or f > 600 then break end
	end
	Player.update(1 / 60)
	local left = 0
	for _, d in ipairs(Workspace:GetDescendants()) do
		if d:IsA("BasePart") and d.Name == "Vfx" then left = left + 1 end
	end
	check(left == 0, r.id .. ": every instance is cleaned up after the effect (" .. left .. " left)")
	check(#frames[1] + #frames[2] + #frames[3] > 0, r.id .. ": something reads within the first 3 frames")
	print(string.format("  %-18s %-5s %3d frames, up to %3d draws, %3d instances at once", r.id, day and "day" or "night", #frames, peak, maxInst))
	runs[day and "day" or "night"] = frames
	end
	local frames = runs.night
	local palette = {}
	for role, rgb in pairs(r.brief.palette) do palette[role] = string.format("%02x%02x%02x", rgb[1], rgb[2], rgb[3]) end
	capture[#capture + 1] = { key = name, id = r.id, category = r.category, element = r.element, duration = r.duration,
		brief = r.brief, palette = palette, traits = r.traits or {}, frames = frames, frames_day = runs.day,
		layers = (function()
			local t = {}
			for i, L in ipairs(r.layers) do t[i] = { name = L.name, role = L.role, kind = L.kind } end
			return t
		end)() }
end

if OUT then
	local E = dofile(SRC .. "/../tools/mock/export.lua")
	E.write(OUT, capture)
end
print(string.format("\n%d failure(s), %d warning(s)", failures, warnings))
if failures > 0 then os.exit(1) end

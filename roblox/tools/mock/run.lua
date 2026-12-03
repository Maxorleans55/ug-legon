-- Runs the Gift Hunt server and client scripts against the mock engine and plays through the game.
-- usage: lua5.1 tools/mock/run.lua <path to roblox/src>
local SRC = assert(arg[1], "pass the roblox/src folder")
package.path = SRC .. "/../tools/mock/?.lua;" .. package.path
local R = dofile(SRC .. "/../tools/mock/roblox.lua")
local Inst = R.Instance
_ = nil

local failures = 0
local function check(cond, msg)
	if cond then
		print("  ok   " .. msg)
	else
		print("  FAIL " .. msg)
		failures = failures + 1
	end
end

-- module loading with a per-script `script` global
local cache = {}
local function loadScript(inst)
	local chunk, err = loadfile(inst._file)
	assert(chunk, err)
	local env = setmetatable({ script = inst }, { __index = _G })
	setfenv(chunk, env)
	return chunk
end
function _G.require(inst)
	assert(type(inst) == "table" and inst._file, "require expects a ModuleScript")
	if cache[inst] == nil then
		cache[inst] = loadScript(inst)()
		assert(cache[inst] ~= nil, "module returned nil: " .. inst._file)
	end
	return cache[inst]
end

-- remotes
function Inst:InvokeServer(...)
	assert(self.ClassName == "RemoteFunction")
	return self._props.OnServerInvoke(R.player, ...)
end
function Inst:FireServer(...)
	self.OnServerEvent:Fire(R.player, ...)
end

-- data model -----------------------------------------------------------------------------------
local services = {}
R.services = services
local game = Instance.new("DataModel")
game.Name = "Game"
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
Inst.GetService = Inst.GetService

local RunService = game:GetService("RunService")
RunService._props.Heartbeat = R.signal()
RunService._props.RenderStepped = R.signal()
local Workspace = game:GetService("Workspace")
_G.workspace = Workspace

-- terrain that checks WriteVoxels input
local terrain = Instance.new("Terrain")
terrain.Name = "Terrain"
terrain.Parent = Workspace
R.terrainOps = {}
-- terrain fills are counted, and kept (with their shapes) for the browser preview
R.fills = {}
local function mname(m) return (tostring(m):gsub("^Enum%.Material%.", "")) end
local function keepFill(kind, cf, a, b, mat)
	local rec = { kind = kind, mat = mname(mat) }
	if typeof(cf) == "CFrame" then
		rec.x, rec.y, rec.z = cf.p.X, cf.p.Y, cf.p.Z
		rec.look = { -cf.b.X, -cf.b.Y, -cf.b.Z }
	else
		rec.x, rec.y, rec.z = cf.X, cf.Y, cf.Z
	end
	if type(a) == "number" then rec.a = a else rec.sx, rec.sy, rec.sz = a.X, a.Y, a.Z end
	if type(b) == "number" then rec.b = b end
	table.insert(R.fills, rec)
end
function Inst:FillCylinder(cf, h, r, mat) assert(getmetatable(cf) and h > 0 and r > 0 and mat) R.terrainOps.cyl = (R.terrainOps.cyl or 0) + 1 keepFill("cyl", cf, h, r, mat) end
function Inst:FillBall(c, r, mat) assert(c.X and r > 0 and mat) R.terrainOps.ball = (R.terrainOps.ball or 0) + 1 keepFill("ball", c, r, nil, mat) end
function Inst:FillWedge(cf, size, mat) assert(cf.Position and size.X > 0 and mat) R.terrainOps.wedge = (R.terrainOps.wedge or 0) + 1 keepFill("wedge", cf, size, nil, mat) end
function Inst:FillBlock(cf, size, mat) assert(cf.Position and size.X > 0 and mat) R.terrainOps.block = (R.terrainOps.block or 0) + 1 keepFill("block", cf, size, nil, mat) end
function Inst:SetMaterialColor() end
R.voxels = 0
function Inst:WriteVoxels(region, res, mats, occ)
	assert(res == 4, "resolution must be 4")
	local s = region.Size
	for _, v in ipairs({ region.min.X, region.min.Y, region.min.Z, region.max.X, region.max.Y, region.max.Z }) do
		assert(v % 4 == 0, "region not on the voxel grid: " .. v)
	end
	local nx, ny, nz = s.X / 4, s.Y / 4, s.Z / 4
	assert(#mats == nx and #occ == nx, "x size mismatch " .. #mats .. " vs " .. nx)
	for i = 1, nx do
		assert(#mats[i] == ny and #occ[i] == ny, "y size mismatch " .. #mats[i] .. " vs " .. ny)
		for j = 1, ny do
			assert(#mats[i][j] == nz and #occ[i][j] == nz, "z size mismatch")
			for k = 1, nz do
				local o = occ[i][j][k]
				assert(o >= 0 and o <= 1, "occupancy out of range")
				assert((o > 0) == (mats[i][j][k] ~= Enum.Material.Air), "material/occupancy mismatch")
			end
		end
	end
	R.voxels = R.voxels + nx * ny * nz
	R.terrainOps.voxelWrites = (R.terrainOps.voxelWrites or 0) + 1
end

local camera = Instance.new("Camera")
camera.Name = "Camera"
camera.CFrame = CFrame.new(0, 50, 50)
camera.FieldOfView = 70
camera.Parent = Workspace
Workspace._props.CurrentCamera = camera

-- players
local Players = game:GetService("Players")
local player = Instance.new("Player")
player.Name = "Maxwell"
player.DisplayName = "Maxwell"
player.UserId = 4242
player.Parent = Players
R.player = player
Players._props.LocalPlayer = player
local playerGui = Instance.new("PlayerGui")
playerGui.Name = "PlayerGui"
playerGui.Parent = player
function Inst:GetPlayers() return { player } end
function Inst:GetPlayerByUserId(id) return id == player.UserId and player or nil end
function Inst:GetNameFromUserIdAsync(id) return "User" .. id end
local function makeCharacter()
	local c = Instance.new("Model")
	c.Name = "Maxwell"
	local h = Instance.new("Humanoid")
	h.Name = "Humanoid"
	h.WalkSpeed = 16
	h.MoveDirection = Vector3.zero
	h.HipHeight = 2
	h.FloorMaterial = Enum.Material.Snow
	h.Parent = c
	local root = Instance.new("Part")
	root.Name = "HumanoidRootPart"
	root.CFrame = CFrame.new(0, 3, 90)
	root.Parent = c
	c.PrimaryPart = root
	c.Parent = Workspace
	return c
end
player.Character = makeCharacter()

-- data stores (a working in-memory version)
local DataStoreService = game:GetService("DataStoreService")
local stores = {}
local function store(name, ordered)
	stores[name] = stores[name] or { data = {} }
	local st = stores[name]
	local api = {}
	function api:GetAsync(k) return st.data[k] end
	function api:UpdateAsync(k, f)
		local v = f(st.data[k])
		if v ~= nil then st.data[k] = v end
		return st.data[k]
	end
	function api:GetSortedAsync(asc, size)
		local list = {}
		for k, v in pairs(st.data) do list[#list + 1] = { key = k, value = v } end
		table.sort(list, function(a, b) return a.value > b.value end)
		while #list > size do table.remove(list) end
		return { GetCurrentPage = function() return list end }
	end
	return api
end
function Inst:GetOrderedDataStore(n) return store(n, true) end
function Inst:GetDataStore(n) return store(n, false) end
_ = DataStoreService

local TweenService = game:GetService("TweenService")
function Inst:Create() return { Play = function() end, Completed = R.signal() } end
_ = TweenService
function Inst:AddItem() end
local CAS = game:GetService("ContextActionService")
R.actions = {}
function Inst:BindAction(name, f) R.actions[name] = f end
function Inst:SetTitle() end
function Inst:SetPosition() end
_ = CAS
game:GetService("UserInputService")._props.InputBegan = R.signal()

-- spatial queries: the village is flat snow (plaza disc near the centre), Legon follows the campus heights
local Config, Campus
local fakeRoof = Instance.new("Part")
fakeRoof.Name = "Roof"
local plazaPart = Instance.new("Part")
plazaPart:SetAttribute("Ground", true)
R.rays = 0
function Inst:Raycast(origin, dir)
	R.rays = R.rays + 1
	assert(getmetatable(origin) == getmetatable(Vector3.zero) and dir.Y < 0)
	if origin.X > 1500 then
		local mx, mz = Campus.metres(origin)
		if Campus.insideBuilding(mx, mz) then
			return { Instance = fakeRoof, Position = Campus.world(mx, mz, 10) }
		end
		return { Instance = terrain, Position = Campus.world(mx, mz) }
	end
	local r = math.sqrt(origin.X ^ 2 + origin.Z ^ 2)
	if r < 24 * 3 then return { Instance = plazaPart, Position = Vector3.new(origin.X, 0.8, origin.Z) } end
	return { Instance = terrain, Position = Vector3.new(origin.X, 0, origin.Z) }
end
function Inst:GetPartBoundsInBox() return {} end

-- build the instance tree like Rojo would ------------------------------------------------------
local function folder(name, parent)
	local f = Instance.new("Folder")
	f.Name = name
	f.Parent = parent
	return f
end
local function module(name, parent, file)
	local m = Instance.new("ModuleScript")
	m.Name = name
	m._file = file
	m.Parent = parent
	return m
end
local RS = game:GetService("ReplicatedStorage")
-- mirror a folder of .lua files like Rojo: sub-folders become Folders, files ModuleScripts
local function mirror(dir, parent)
	local p = io.popen('ls -1 "' .. dir .. '"')
	for entry in p:lines() do
		local full = dir .. "/" .. entry
		if entry:match("%.lua$") then
			module(entry:gsub("%.lua$", ""), parent, full)
		else
			mirror(full, folder(entry, parent))
		end
	end
	p:close()
end
local GH = folder("GiftHunt", RS)
mirror(SRC .. "/ReplicatedStorage/GiftHunt", GH)
local SSS = game:GetService("ServerScriptService")
local world = folder("GiftHuntWorld", SSS)
for _, n in ipairs({ "Village", "Legon", "Leaderboard" }) do
	module(n, world, SRC .. "/ServerScriptService/GiftHuntWorld/" .. n .. ".lua")
end
local serverScript = Instance.new("Script")
serverScript.Name = "GiftHuntServer"
serverScript._file = SRC .. "/ServerScriptService/GiftHuntServer.server.lua"
serverScript.Parent = SSS
local SP = game:GetService("StarterPlayer")
local SPS = folder("StarterPlayerScripts", SP)
local clientScript = Instance.new("LocalScript")
clientScript.Name = "GiftHuntClient"
clientScript._file = SRC .. "/StarterPlayer/StarterPlayerScripts/GiftHuntClient.client.lua"
clientScript.Parent = SPS

Config = require(GH.Config)
Campus = require(GH.Campus)

-- run the server -------------------------------------------------------------------------------
print("SERVER")
task.spawn(loadScript(serverScript))
for _ = 1, 4000 do
	if Workspace:GetAttribute("GiftHuntReady") then break end
	R.step(0.03)
end
check(Workspace:GetAttribute("GiftHuntReady") == true, "worlds finished building")
local function countParts(root)
	local n = 0
	for _, d in ipairs(root:GetDescendants()) do
		if d:IsA("BasePart") then n = n + 1 end
	end
	return n
end
local village = Workspace:FindFirstChild("GiftHuntVillage")
local legon = Workspace:FindFirstChild("GiftHuntLegon")
check(village ~= nil and legon ~= nil, "both world folders exist")
local nv, nl = countParts(village), countParts(legon)
print(string.format("       village parts %d, Legon parts %d, voxels written %d", nv, nl, R.voxels))
for k, v in pairs(R.terrainOps) do print("       terrain " .. k .. " x" .. v) end
check(nv > 800 and nv < 8000, "village part count is reasonable")
local EXPORT = os.getenv("GH_EXPORT")
local Export = EXPORT and dofile(SRC .. "/../tools/mock/export.lua")
if EXPORT then
	local vw = Export.world(village)
	vw.fills = R.fills
	Export.write(EXPORT .. "/village.json", vw)
	local lw = Export.world(legon)
	local D = require(GH.LegonData)
	lw.terrain = { x0 = D.terrain.x0, z0 = D.terrain.z0, step = D.terrain.step, nx = D.terrain.nx, nz = D.terrain.nz, h = D.terrain.h }
	lw.regions = D.regions
	lw.origin = { Config.LEGON_ORIGIN.X, Config.LEGON_ORIGIN.Y, Config.LEGON_ORIGIN.Z }
	lw.S = Config.S
	lw.attribution = D.attribution
	Export.write(EXPORT .. "/legon.json", lw)
end
check(nl > 1500 and nl < 30000, "Legon part count is reasonable")
check(RS:FindFirstChild("GiftHuntRemotes") ~= nil, "remotes created")
check(player:FindFirstChild("leaderstats") ~= nil, "leaderstats added for the player")

-- spinners and walkers are marked for the client
local spin, walk = 0, 0
for _, d in ipairs(village:GetDescendants()) do
	if d:GetAttribute("SpinAxis") then
		spin = spin + 1
		check(d.PrimaryPart ~= nil, "spinning model " .. d.Name .. " has a PrimaryPart")
	end
	if d:GetAttribute("WalkRadius") then walk = walk + 1 end
end
check(spin == 3, "3 spinning models (wheel, carousel, sails)")
check(walk == 12, "12 villagers")
-- villagers stand on the ground
local v1 = village.Walkers:GetChildren()[1]
check(math.abs(v1:GetPivot().Position.Y) < 0.01, "villager pivot is at the feet")

-- server-side checks of the leaderboard rules
local submit = RS.GiftHuntRemotes.SubmitScore
local cheat = submit:InvokeServer(999999, 1)
check(cheat.ok == false, "an impossible level-1 score is refused")
check(submit:InvokeServer(-5, 1).ok == false, "a negative score is refused")
check(submit:InvokeServer(100, 9).ok == false, "level 9 is refused")
check(submit:InvokeServer("100", 1).ok == false, "a text score is refused")

-- run the client -------------------------------------------------------------------------------
print("CLIENT")
task.spawn(loadScript(clientScript))
for _ = 1, 20 do R.step(0.05) end
local gui = playerGui:FindFirstChild("GiftHuntUI")
check(gui ~= nil, "UI created")

local function panelTitle()
	local dim = gui:GetChildren()[1]
	local panel = dim:GetChildren()[1]
	for _, c in ipairs(panel:GetChildren()) do
		if c.ClassName == "TextLabel" then return c.Text, dim.Visible end
	end
end
local function findButton(text)
	for _, d in ipairs(gui:GetDescendants()) do
		if d.ClassName == "TextButton" and d.Text == text then return d end
	end
end
local function click(text)
	local b = findButton(text)
	assert(b, "no button " .. text)
	task.spawn(function() b.Activated:Fire() end)
end

local title = panelTitle()
check(title == "Gift Hunt", "main menu is showing (" .. tostring(title) .. ")")

local root = player.Character.HumanoidRootPart
local function pickupsLeft()
	local lf = Workspace:FindFirstChild("GiftHuntLevel")
	local list = {}
	if not lf then return list end
	for _, p in ipairs(lf:GetChildren()) do
		if p:FindFirstChild("PointLight") then list[#list + 1] = p end
	end
	return list
end

-- play all eight levels by walking to every pickup
click("Play")
local levelsDone = 0
for level = 1, 8 do
	for _ = 1, 100 do R.step(0.05) end -- countdown
	local left = pickupsLeft()
	local def = Config.Levels[level]
	check(#left == def.gifts + def.stars + def.clocks, string.format("level %d: %d pickups placed", level, #left))
	-- every pickup is on the right world and inside the level area
	local okArea = true
	for _, p in ipairs(left) do
		local pos = p.Position
		if def.real then
			local lm = Campus.landmarks[def.landmarks[1]]
			local mx, mz = Campus.metres(pos)
			if (mx - lm.x) ^ 2 + (mz - lm.z) ^ 2 > (def.radius + 2) ^ 2 or Campus.insideBuilding(mx, mz) then okArea = false end
		else
			local r = math.sqrt(pos.X ^ 2 + pos.Z ^ 2) / 3
			if r > def.r1 + 1 or r < def.r0 - 1 then okArea = false end
		end
	end
	check(okArea, string.format("level %d: pickups are inside the hunt area and outside buildings", level))
	if EXPORT then
		local lf = Workspace:FindFirstChild("GiftHuntLevel")
		local out = { parts = {}, start = { root.Position.X, root.Position.Y, root.Position.Z } }
		for _, p in ipairs(lf:GetDescendants()) do
			if p:IsA("BasePart") and p.Transparency < 0.9 then out.parts[#out.parts + 1] = Export.part(p, 0) end
		end
		local name = Config.LevelName(def, Campus)
		out.name, out.real, out.time = name, def.real or false, def.time
		out.gifts, out.stars, out.clocks = def.gifts, def.stars, def.clocks
		Export.write(EXPORT .. "/level" .. level .. ".json", out)
	end
	local guard = 0
	while #pickupsLeft() > 0 and guard < 400 do
		guard = guard + 1
		local p = pickupsLeft()[1]
		root.CFrame = CFrame.new(p.Position)
		R.step(0.05)
	end
	for _ = 1, 10 do R.step(0.05) end
	local t = panelTitle()
	if level < 8 then
		check(t == "Level complete!", string.format("level %d complete panel (%s)", level, tostring(t)))
		levelsDone = levelsDone + 1
		click("Next level")
	else
		for _ = 1, 60 do R.step(0.05) end
		t = panelTitle()
		check(t == "You saved Christmas!", "final victory panel (" .. tostring(t) .. ")")
	end
end
-- the final score reached the leaderboard
local top = RS.GiftHuntRemotes.GetTop:InvokeServer()
check(#top >= 1 and top[1].name == "Maxwell" and top[1].level == 8, "run is on the leaderboard at level 8")
print("       final score " .. tostring(top[1] and top[1].score) .. " (cap " .. Config.MaxScoreAt(8) .. ")")
check(top[1] and top[1].score <= Config.MaxScoreAt(8), "score is within the cap")

-- a run that times out
click("Menu")
R.step(0.05)
click("Play")
for _ = 1, 100 do R.step(0.05) end
root.CFrame = CFrame.new(0, 3, 300)
for _ = 1, 1400 do R.step(0.05) end
check(panelTitle() == "Time's up!", "timer runs out on level 1 (" .. tostring(panelTitle()) .. ")")

-- explore modes and pause
click("Menu")
R.step(0.05)
click("Explore Legon")
for _ = 1, 10 do R.step(0.05) end
check(root.Position.X > 1500, "explore Legon moves the player to the campus")
game:GetService("UserInputService").InputBegan:Fire({ KeyCode = Enum.KeyCode.P }, false)
R.step(0.05)
check(panelTitle() == "Gift Hunt", "pause in explore returns to the menu")
check(root.Position.X < 1000, "back in the village")
click("Levels")
R.step(0.05)
local lock = findButton("8. " .. Campus.landmarks.greathall.label)
check(lock ~= nil, "level select lists real-campus levels by landmark name")

-- sprint drains stamina
click("Back")
click("Explore village")
for _ = 1, 5 do R.step(0.05) end
player.Character.Humanoid.MoveDirection = Vector3.new(1, 0, 0)
R.actions.GiftHuntSprint("GiftHuntSprint", Enum.UserInputState.Begin)
R.step(0.1)
check(player.Character.Humanoid.WalkSpeed == Config.Speed.sprint, "sprinting raises the walk speed")
for _ = 1, 120 do R.step(0.05) end
check(player.Character.Humanoid.WalkSpeed == Config.Speed.walk, "running out of stamina drops back to walking")

print(string.format("\n%d raycasts, instances: %d parts, %d wedges", R.rays, R.counts.Part or 0, R.counts.WedgePart or 0))
if failures > 0 then
	print(failures .. " check(s) FAILED")
	os.exit(1)
end
print("all checks passed")

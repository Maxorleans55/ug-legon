-- Gift Hunt (Christmas at Legon) - the game, client side.
-- Menu -> countdown -> hunt the gifts before the clock runs out -> next level.
-- Levels 1-4 are in the snowy Christmas village, levels 5-8 on the real University of Ghana campus.
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local ContextActionService = game:GetService("ContextActionService")
local UserInputService = game:GetService("UserInputService")
local Lighting = game:GetService("Lighting")
local SoundService = game:GetService("SoundService")
local Workspace = game:GetService("Workspace")

local GH = ReplicatedStorage:WaitForChild("GiftHunt")
local Config = require(GH.Config)
local Build = require(GH.Build)
local UI = require(GH.UI)
local Fx = require(GH.Fx)
local remotes = ReplicatedStorage:WaitForChild("GiftHuntRemotes")

local S = Config.S
local P = Config.Palette
local Points = Config.Points
local player = Players.LocalPlayer
local camera = Workspace.CurrentCamera

-- sounds ---------------------------------------------------------------------------------------
local sounds = {}
for name, id in pairs(Config.Sounds) do
	if id ~= "" then
		local s = Instance.new("Sound")
		s.Name = "GiftHunt_" .. name
		s.SoundId = id
		s.Volume = name == "music" and 0.35 or 0.6
		s.Looped = name == "music"
		s.Parent = SoundService
		sounds[name] = s
	end
end
if sounds.music then sounds.music:Play() end

local ui = UI.new(player, sounds)
ui:loading("Building the Christmas village")

-- Campus data is only needed for levels 5-8; load it lazily (it is the largest module)
local Campus
local function campus()
	if not Campus then Campus = require(GH.Campus) end
	return Campus
end

-- character -------------------------------------------------------------------------------------
local character, humanoid, rootPart
local fallSpeed = 0
local function bindCharacter(c)
	character = c
	humanoid = c:WaitForChild("Humanoid")
	rootPart = c:WaitForChild("HumanoidRootPart")
	humanoid.WalkSpeed = Config.Speed.walk
	-- a puff of snow (or dust on the campus) when landing from a real jump or fall
	humanoid.StateChanged:Connect(function(_, new)
		if new == Enum.HumanoidStateType.Landed and fallSpeed < -24 and rootPart then
			Fx.land(rootPart.Position - Vector3.new(0, humanoid.HipHeight + rootPart.Size.Y / 2, 0))
		end
	end)
end
if player.Character then task.spawn(bindCharacter, player.Character) end
player.CharacterAdded:Connect(bindCharacter)

-- lighting: night village, sunny (Harmattan-hazy) Legon -----------------------------------------
local atmosphere = Lighting:FindFirstChildOfClass("Atmosphere") or Instance.new("Atmosphere")
atmosphere.Parent = Lighting
local bloom = Lighting:FindFirstChild("GiftHuntBloom") or Instance.new("BloomEffect")
bloom.Name = "GiftHuntBloom"
bloom.Intensity = 0.8
bloom.Size = 28
bloom.Threshold = 0.9
bloom.Parent = Lighting
local grade = Lighting:FindFirstChild("GiftHuntGrade") or Instance.new("ColorCorrectionEffect")
grade.Name = "GiftHuntGrade"
grade.Parent = Lighting

local snowPart
local function setWorld(real)
	if real then
		Lighting.ClockTime = 15.2
		Lighting.Brightness = 2.6
		Lighting.Ambient = Color3.fromHex("6E6458")
		Lighting.OutdoorAmbient = Color3.fromHex("A89C88")
		Lighting.EnvironmentDiffuseScale = 0.6
		Lighting.EnvironmentSpecularScale = 0.4
		atmosphere.Density = 0.32
		atmosphere.Offset = 0.1
		atmosphere.Color = Color3.fromHex("E8D6B8")
		atmosphere.Decay = Color3.fromHex("C9A980")
		atmosphere.Glare = 0.4
		atmosphere.Haze = 1.6
		grade.TintColor = Color3.fromHex("FFF6E8")
		grade.Saturation = 0.1
		bloom.Intensity = 0.5
	else
		Lighting.ClockTime = 21.5
		Lighting.Brightness = 1.2
		Lighting.Ambient = Color3.fromHex("3A4670")
		Lighting.OutdoorAmbient = Color3.fromHex("5B6A9C")
		Lighting.EnvironmentDiffuseScale = 0.4
		Lighting.EnvironmentSpecularScale = 0.6
		atmosphere.Density = 0.36
		atmosphere.Offset = 0
		atmosphere.Color = Color3.fromHex("7C8FC4")
		atmosphere.Decay = Color3.fromHex("1C2550")
		atmosphere.Glare = 0
		atmosphere.Haze = 1.2
		grade.TintColor = Color3.fromHex("E8EEFF")
		grade.Saturation = 0.05
		bloom.Intensity = 0.9
	end
	if snowPart then
		snowPart.ParticleEmitter.Enabled = not real
	end
	Fx.real = real
end

do
	snowPart = Instance.new("Part")
	snowPart.Name = "GiftHuntSnow"
	snowPart.Anchored = true
	snowPart.CanCollide = false
	snowPart.CanQuery = false
	snowPart.CanTouch = false
	snowPart.Transparency = 1
	snowPart.Size = Vector3.new(260, 1, 260)
	snowPart.Parent = Workspace
	local e = Instance.new("ParticleEmitter")
	e.Texture = "rbxasset://textures/particles/sparkles_main.dds"
	e.Rate = 260
	e.Lifetime = NumberRange.new(7, 9)
	e.Speed = NumberRange.new(7, 11)
	e.EmissionDirection = Enum.NormalId.Bottom
	e.SpreadAngle = Vector2.new(18, 18)
	e.Size = NumberSequence.new(0.35)
	e.Transparency = NumberSequence.new({ NumberSequenceKeypoint.new(0, 1), NumberSequenceKeypoint.new(0.1, 0.1), NumberSequenceKeypoint.new(0.85, 0.2), NumberSequenceKeypoint.new(1, 1) })
	e.Acceleration = Vector3.new(2, 0, 1)
	e.LightEmission = 0.4
	e.Color = ColorSequence.new(Color3.new(1, 1, 1))
	e.Parent = snowPart
end
setWorld(false)

-- village animation: spinning rides, the windmill, walking villagers, the pulsing star ----------
local spinners, walkers, pulses = {}, {}, {}
local function scanVillage()
	local village = Workspace:FindFirstChild("GiftHuntVillage")
	if not village then return end
	for _, m in ipairs(village:GetDescendants()) do
		if m:IsA("Model") and m:GetAttribute("SpinAxis") and m.PrimaryPart then
			local pivot = m.PrimaryPart.Position
			local axisName = m:GetAttribute("SpinAxis")
			local axis = axisName == "X" and Vector3.xAxis or (axisName == "Y" and Vector3.yAxis or m.PrimaryPart.CFrame.LookVector)
			local list = {}
			for _, p in ipairs(m:GetDescendants()) do
				if p:IsA("BasePart") then
					list[#list + 1] = { part = p, offset = CFrame.new(pivot):ToObjectSpace(p.CFrame), upright = p.Name == "Cabin", rot = p.CFrame - p.CFrame.Position }
				end
			end
			spinners[#spinners + 1] = { pivot = pivot, axis = axis, speed = m:GetAttribute("SpinSpeed") or 0.3, parts = list, angle = 0 }
		elseif m:IsA("Model") and m:GetAttribute("WalkRadius") then
			walkers[#walkers + 1] = m
		elseif m:IsA("BasePart") and m:GetAttribute("Pulse") then
			pulses[#pulses + 1] = { part = m, size = m.Size }
		end
	end
end

local clockT = 0
RunService.RenderStepped:Connect(function(dt)
	clockT = clockT + dt
	for _, s in ipairs(spinners) do
		s.angle = s.angle + s.speed * dt
		local rot = CFrame.fromAxisAngle(s.axis, s.angle)
		local base = CFrame.new(s.pivot) * rot
		for _, e in ipairs(s.parts) do
			local cf = base * e.offset
			if e.upright then
				e.part.CFrame = CFrame.new(cf.Position) * e.rot
			else
				e.part.CFrame = cf
			end
		end
	end
	for _, m in ipairs(walkers) do
		local r = m:GetAttribute("WalkRadius")
		local sp = m:GetAttribute("WalkSpeed")
		local a = m:GetAttribute("WalkPhase") + clockT * sp
		local pos = Vector3.new(math.cos(a) * r, math.abs(math.sin(clockT * 7 + a)) * 0.35, math.sin(a) * r)
		local dir = Vector3.new(-math.sin(a), 0, math.cos(a)) * (sp >= 0 and 1 or -1)
		m:PivotTo(CFrame.lookAt(pos, pos + dir))
	end
	for _, p in ipairs(pulses) do
		p.part.Size = p.size * (1 + 0.15 * math.sin(clockT * 3))
	end
	if snowPart and camera then
		snowPart.CFrame = CFrame.new(camera.CFrame.Position + Vector3.new(0, 70, 0))
	end
end)

-- game state ------------------------------------------------------------------------------------
local state = "Loading" -- Loading, Menu, Countdown, Playing, Paused, LevelDone, Ended, Explore
local def, levelIndex
local center = Vector3.zero
local levelFolder
local pickups = {}
local timeLeft, lastPick, combo, collected, total, levelScore = 0, -99, 0, 0, 0, 0
local runScore, runStartLevel = 0, 1
local stamina, sprinting, sprintHeld, exhausted = 1, false, false, false
local unlocked = 1
local profileBest = 0
local startPos = Vector3.zero

local showMenu -- forward declarations
local startLevel

local function rayParams()
	local rp = RaycastParams.new()
	local ignore = { Fx.folder(), snowPart }
	if character then ignore[#ignore + 1] = character end
	if levelFolder then ignore[#ignore + 1] = levelFolder end
	rp.FilterDescendantsInstances = ignore
	rp.FilterType = Enum.RaycastFilterType.Exclude
	rp.IgnoreWater = true
	return rp
end

local function isGround(inst)
	return inst == Workspace.Terrain or inst:GetAttribute("Ground") == true
end

-- a spot on open ground with room to stand, or nil
local function spotClear(wish)
	if def.real then
		local mx, mz = campus().metres(wish)
		if campus().insideBuilding(mx, mz, 2) then return nil end
	elseif Vector3.new(wish.X, 0, wish.Z).Magnitude > (108 - 6) * S then
		return nil
	end
	local top = def.real and (campus().world(campus().metres(wish)).Y + 150) or 300
	local hit = Workspace:Raycast(Vector3.new(wish.X, top, wish.Z), Vector3.new(0, -top - 600, 0), rayParams())
	if not hit or not isGround(hit.Instance) then return nil end
	local p = hit.Position
	local op = OverlapParams.new()
	op.FilterDescendantsInstances = rayParams().FilterDescendantsInstances
	op.FilterType = Enum.RaycastFilterType.Exclude
	for _, part in ipairs(Workspace:GetPartBoundsInBox(CFrame.new(p + Vector3.new(0, 4.5, 0)), Vector3.new(5, 7, 5), op)) do
		if part.CanCollide and part ~= Workspace.Terrain and part:GetAttribute("Ground") ~= true then
			return nil
		end
	end
	return p
end

local function freeSpot(wish, maxR)
	for r = 0, maxR, 4 do
		local n = math.max(1, math.floor(r * 0.6))
		for k = 0, n - 1 do
			local a = k / n * math.pi * 2 + r * 0.37
			local p = spotClear(wish + Vector3.new(math.cos(a) * r, 0, math.sin(a) * r))
			if p then return p end
		end
	end
	return wish
end

local function sample()
	if def.real then
		local a = math.random() * math.pi * 2
		local rr = def.radius * math.sqrt(0.04 + 0.96 * math.random())
		return center + Vector3.new(math.cos(a) * rr * S, 0, math.sin(a) * rr * S)
	end
	for _ = 1, 200 do
		local a = math.random() * math.pi * 2
		local rr = math.sqrt(def.r0 * def.r0 + math.random() * (def.r1 * def.r1 - def.r0 * def.r0))
		local x, z = math.cos(a) * rr, math.sin(a) * rr
		if not (def.zAbs and math.abs(z) > def.zAbs) and not (def.zMax and z > def.zMax) then
			return Vector3.new(x * S, 0, z * S)
		end
	end
	return Vector3.new(0, 0, 30 * S)
end

-- pickups --------------------------------------------------------------------------------------
local function addPart(list, parent, p, offset)
	p.CanCollide = false
	p.CanQuery = false
	p.CanTouch = false
	p.Parent = parent
	list[#list + 1] = { part = p, offset = offset }
	return p
end

local function makePickup(kind, pos, beamM)
	local parent = levelFolder
	local parts = {}
	local color
	local size = 1
	if kind == "gift" then
		color = P.Wraps[math.random(1, #P.Wraps)]
		local s = 2.8
		addPart(parts, parent, Build.box(nil, CFrame.new(), Vector3.new(s, s, s), color, Enum.Material.SmoothPlastic, false), CFrame.new())
		addPart(parts, parent, Build.box(nil, CFrame.new(), Vector3.new(s + 0.15, s + 0.15, s * 0.22), P.Gold, Enum.Material.SmoothPlastic, false), CFrame.new())
		addPart(parts, parent, Build.box(nil, CFrame.new(), Vector3.new(s * 0.22, s + 0.15, s + 0.15), P.Gold, Enum.Material.SmoothPlastic, false), CFrame.new())
		addPart(parts, parent, Build.ball(nil, Vector3.zero, 0.55, P.Gold, Enum.Material.Neon, false), CFrame.new(-0.5, s / 2 + 0.3, 0))
		addPart(parts, parent, Build.ball(nil, Vector3.zero, 0.55, P.Gold, Enum.Material.Neon, false), CFrame.new(0.5, s / 2 + 0.3, 0))
	elseif kind == "star" then
		color = P.Star
		size = 1.3
		addPart(parts, parent, Build.ball(nil, Vector3.zero, 1.6, P.Star, Enum.Material.Neon, false), CFrame.new())
		for i = 0, 4 do
			local a = i / 5 * math.pi * 2
			local spike = Build.box(nil, CFrame.new(), Vector3.new(0.9, 2.2, 0.6), P.Star, Enum.Material.Neon, false)
			addPart(parts, parent, spike, CFrame.Angles(0, 0, a) * CFrame.new(0, 2.1, 0))
		end
	else
		color = P.Clock
		-- discs stand upright facing -Z (a cylinder's axis is its local X; turning 90 degrees about Y puts it along Z)
		local face = Build.cyl(nil, Vector3.zero, 1.6, 0.5, Color3.new(1, 1, 1), Enum.Material.SmoothPlastic, false)
		addPart(parts, parent, face, CFrame.Angles(0, math.pi / 2, 0))
		local rim = Build.cyl(nil, Vector3.zero, 1.9, 0.4, P.Clock, Enum.Material.Neon, false)
		addPart(parts, parent, rim, CFrame.new(0, 0, 0.15) * CFrame.Angles(0, math.pi / 2, 0))
		addPart(parts, parent, Build.box(nil, CFrame.new(), Vector3.new(0.18, 1.2, 0.2), P.Shadow, Enum.Material.SmoothPlastic, false), CFrame.new(0, 0.5, -0.3))
		addPart(parts, parent, Build.box(nil, CFrame.new(), Vector3.new(0.8, 0.18, 0.2), P.Shadow, Enum.Material.SmoothPlastic, false), CFrame.new(0.35, 0, -0.3))
	end
	-- light and a beam of light so gifts can be spotted from afar
	local glowPart = parts[1].part
	local light = Instance.new("PointLight")
	light.Color = color
	light.Range = 14
	light.Brightness = 2
	light.Parent = glowPart
	local beamH = beamM * S
	local beam = Build.cyl(parent, pos, 0.35, beamH, color, Enum.Material.Neon, false)
	beam.Transparency = 0.55
	beam.CastShadow = false
	local p = { kind = kind, pos = pos + Vector3.new(0, 3.2 * size, 0), ground = pos.Y, parts = parts, beam = beam, color = color, phase = math.random() * 6 }
	pickups[#pickups + 1] = p
	return p
end

local function place(kind, count, taken, minDist)
	for _ = 1, count do
		local spot
		for _ = 1, 260 do
			local s = spotClear(sample())
			if s then
				local ok = true
				for _, t in ipairs(taken) do
					if (Vector3.new(t.X - s.X, 0, t.Z - s.Z)).Magnitude < minDist then
						ok = false
						break
					end
				end
				if ok then
					spot = s
					break
				end
			end
		end
		spot = spot or freeSpot(center, 60 * S)
		taken[#taken + 1] = spot
		makePickup(kind, spot, def.real and 45 or 28)
	end
end

local function clearLevel()
	if levelFolder then levelFolder:Destroy() end
	levelFolder = nil
	pickups = {}
end

local function levelLabel()
	return "Level " .. def.id .. " - " .. Config.LevelName(def, def.real and campus() or nil)
end

local function countLeft()
	local n = 0
	for _, p in ipairs(pickups) do
		if p.kind ~= "clock" then n = n + 1 end
	end
	return n
end

local function refreshHud()
	ui:setHud({
		time = timeLeft,
		score = runScore + levelScore,
		level = levelLabel(),
		gifts = "Gifts " .. collected .. "/" .. total,
		stamina = stamina,
	})
end

-- teleport -------------------------------------------------------------------------------------
local function teleport(pos, lookAt)
	if not rootPart then return end
	local flat = Vector3.new(lookAt.X, pos.Y, lookAt.Z)
	if (flat - pos).Magnitude < 1 then flat = pos + Vector3.new(0, 0, -1) end
	rootPart.AssemblyLinearVelocity = Vector3.zero
	character:PivotTo(CFrame.lookAt(pos + Vector3.new(0, 3.5, 0), flat + Vector3.new(0, 3.5, 0)))
	camera.CFrame = CFrame.lookAt(pos + (pos - flat).Unit * 26 + Vector3.new(0, 16, 0), pos + Vector3.new(0, 4, 0))
end

local function waitForWorld(real)
	local attr = real and "GiftHuntReady" or "GiftHuntVillageReady"
	if not Workspace:GetAttribute(attr) then
		ui:loading(real and "Building the real Legon campus" or "Building the Christmas village")
		while not Workspace:GetAttribute(attr) do
			task.wait(0.25)
		end
	end
	ui:loading(nil)
end

-- level flow -----------------------------------------------------------------------------------
local function setupLevel(index)
	levelIndex = index
	def = Config.Levels[index]
	clearLevel()
	levelFolder = Instance.new("Folder")
	levelFolder.Name = "GiftHuntLevel"
	levelFolder.Parent = Workspace
	waitForWorld(def.real)
	setWorld(def.real)
	timeLeft, lastPick, combo, collected, levelScore = def.time, -99, 0, 0, 0
	if def.real then
		local lm = campus().landmarks[def.landmarks[1]]
		center = lm and lm.pos or campus().world(0, 0)
		-- an invisible fence keeps the hunt near the landmark
		local fr = def.radius * 1.35 * S
		for i = 0, 63 do
			local a = i / 64 * math.pi * 2
			local fp = center + Vector3.new(math.cos(a) * fr, 0, math.sin(a) * fr)
			local mx, mz = campus().metres(fp)
			fp = campus().world(mx, mz, 30)
			local w = Build.box(levelFolder, CFrame.lookAt(fp, Vector3.new(center.X, fp.Y, center.Z)), Vector3.new(fr * 2 * math.pi / 64 + 6, 100 * S, 2), P.Snow, Enum.Material.ForceField)
			w.Transparency = 0.92
			w.CanQuery = false
		end
		startPos = freeSpot(center + Vector3.new(def.radius * 0.45 * S, 0, -def.radius * 0.45 * S), 40 * S)
	else
		center = Vector3.zero
		startPos = freeSpot(Vector3.new(def.start[1] * S, 0, def.start[2] * S), 20 * S)
	end
	teleport(startPos, center)
	local taken = { startPos }
	local spacing = (def.real and 16 or 9) * S
	place("gift", def.gifts, taken, spacing)
	place("star", def.stars, taken, spacing)
	place("clock", def.clocks, taken, spacing)
	total = countLeft()
	refreshHud()
end

local function finishRun(won)
	state = "Ended"
	ui:showHud(false)
	if rootPart then rootPart.Anchored = false end
	local final = runScore
	local reached = levelIndex
	if won then
		ui:play("win")
		if rootPart then Fx.celebrate(rootPart.Position) end
	end
	ui:show(won and "You saved Christmas!" or "Time's up!", "Final score " .. final .. "  ·  reached level " .. reached, { { "Sending your score...", "" } }, {}, nil)
	task.spawn(function()
		local res
		if final > 0 then
			local ok, r = pcall(function()
				return remotes.SubmitScore:InvokeServer(final, reached)
			end)
			res = ok and r or { ok = false, message = "Could not reach the leaderboard" }
		else
			res = { ok = false, message = "No points this time" }
		end
		local okTop, top = pcall(function()
			return remotes.GetTop:InvokeServer()
		end)
		local rows = {}
		if okTop and top then
			for i, e in ipairs(top) do
				local me = e.name == player.DisplayName
				rows[#rows + 1] = { i .. ".  " .. e.name .. "  (lvl " .. e.level .. ")", tostring(e.score), me and P.Star or nil }
			end
		end
		if #rows == 0 then rows = { { "No scores yet - be the first!", "" } } end
		local note = res.ok and ("Your best: " .. tostring(res.best) .. (res.message and ("  ·  " .. res.message) or "")) or (res.message or "")
		if res.ok and res.best then profileBest = math.max(profileBest, res.best) end
		ui:show(won and "You saved Christmas!" or "Time's up!", "Final score " .. final .. "  ·  reached level " .. reached, rows, {
			{ "Play again", function() startLevel(runStartLevel, true) end, P.GiftRed },
			{ "Menu", function() showMenu() end, P.Navy },
		}, note)
	end)
end

local function completeLevel()
	state = "LevelDone"
	local bonus = math.floor(math.max(0, timeLeft)) * Points.timeBonus
	runScore = runScore + levelScore + bonus
	ui:play("win")
	if rootPart then
		Fx.celebrate(rootPart.Position)
		rootPart.Anchored = true
	end
	if levelIndex >= #Config.Levels then
		task.delay(1.2, function() finishRun(true) end)
		return
	end
	unlocked = math.max(unlocked, levelIndex + 1)
	remotes.Unlock:FireServer(levelIndex + 1)
	local nextDef = Config.Levels[levelIndex + 1]
	local nextNote = "Next up: " .. Config.LevelName(nextDef, nextDef.real and campus() or nil) .. (nextDef.real and "  ·  the real Legon campus" or "  ·  Christmas village")
	if nextDef.real and not def.real then
		nextNote = "Next: the hunt moves to the real University of Ghana campus!"
	end
	ui:showHud(false)
	ui:show("Level complete!", levelLabel(), {
		{ "Gifts found", collected .. "/" .. total },
		{ "Level points", tostring(levelScore) },
		{ "Time bonus (" .. math.floor(math.max(0, timeLeft)) .. " s x " .. Points.timeBonus .. ")", tostring(bonus) },
		{ "Run score", tostring(runScore), P.Star },
	}, {
		{ "Next level", function() startLevel(levelIndex + 1, false) end, P.GiftRed },
		{ "Menu", function() showMenu() end, P.Navy },
	}, nextNote)
end

local function collect(p, i)
	table.remove(pickups, i)
	for _, e in ipairs(p.parts) do e.part:Destroy() end
	p.beam:Destroy()
	local now = os.clock()
	if p.kind == "clock" then
		timeLeft = timeLeft + Points.clockSeconds
		levelScore = levelScore + Points.clock
		Fx.clock(p.pos, p.ground)
		Fx.popup(p.pos + Vector3.new(0, 3, 0), "+" .. Points.clockSeconds .. "s", P.Clock)
		ui:play("clock")
	else
		if now - lastPick <= Points.comboWindow then
			combo = math.min(combo + 1, Points.comboMax)
		else
			combo = 1
		end
		lastPick = now
		local base = p.kind == "star" and Points.star or Points.gift
		local pts = base * combo
		levelScore = levelScore + pts
		collected = collected + 1
		if p.kind == "star" then Fx.star(p.pos, p.ground) else Fx.gift(p.pos, p.color, p.ground) end
		Fx.popup(p.pos + Vector3.new(0, 3, 0), "+" .. pts, p.kind == "star" and P.Star or Color3.new(1, 1, 1))
		if sounds.gift then
			sounds.gift.PlaybackSpeed = 1 + (combo - 1) * 0.12
			sounds.gift:Play()
		end
		if combo > 1 then ui:combo(combo) end
	end
	refreshHud()
	if countLeft() == 0 then completeLevel() end
end

local function countdown()
	state = "Countdown"
	ui:hide()
	ui:showHud(true)
	if rootPart then rootPart.Anchored = true end
	for n = 3, 1, -1 do
		ui:bigText(tostring(n))
		ui:play("click")
		task.wait(0.8)
	end
	ui:bigText("Go!")
	ui:toast(levelLabel(), P.Star)
	if rootPart then rootPart.Anchored = false end
	state = "Playing"
	task.delay(0.7, function() ui:bigText(nil) end)
end

startLevel = function(index, newRun)
	if newRun then
		runScore = 0
		runStartLevel = index
	end
	ui:hide()
	state = "Loading"
	setupLevel(index)
	countdown()
end

-- explore mode ---------------------------------------------------------------------------------
local function explore(real)
	clearLevel()
	ui:hide()
	waitForWorld(real)
	setWorld(real)
	state = "Explore"
	def = { id = 0, real = real }
	local target, look
	if real then
		local lm = campus().landmarks.balme
		look = lm.pos
		levelFolder = Instance.new("Folder")
		levelFolder.Name = "GiftHuntLevel"
		levelFolder.Parent = Workspace
		target = freeSpot(lm.pos + Vector3.new(30 * S, 0, 30 * S), 40 * S)
	else
		look = Vector3.zero
		target = freeSpot(Vector3.new(0, 0, 30 * S), 20 * S)
	end
	teleport(target, look)
	ui:showHud(true)
	ui:setHud({ time = 0, score = 0, level = real and "Exploring the real Legon campus" or "Exploring the Christmas village", gifts = "", stamina = stamina })
	ui.hTime.Text = "Free"
	ui:setRadar(nil, real and "Walk around the real campus. Pause to go back." or "Walk around the village. Pause to go back.")
end

-- menu -----------------------------------------------------------------------------------------
local function levelsMenu()
	local buttons = {}
	for i, l in ipairs(Config.Levels) do
		local name = Config.LevelName(l, l.real and campus() or nil)
		buttons[#buttons + 1] = { i .. ". " .. name, function() startLevel(i, true) end, l.real and Color3.fromHex("1B7A5A") or P.GiftRed, i > unlocked }
	end
	buttons[#buttons + 1] = { "Back", function() showMenu() end, P.Navy }
	ui:show("Choose a level", "Levels 1-4: the Christmas village.  Levels 5-8: the real Legon campus, built from OpenStreetMap.", nil, buttons,
		"Finish a level to unlock the next one.")
end

local function leaderboardMenu()
	ui:show("Leaderboard", "Top 10 Gift Hunters", { { "Loading...", "" } }, { { "Back", function() showMenu() end, P.Navy } })
	task.spawn(function()
		local ok, top = pcall(function() return remotes.GetTop:InvokeServer() end)
		local rows = {}
		if ok and top then
			for i, e in ipairs(top) do
				rows[#rows + 1] = { i .. ".  " .. e.name .. "  (lvl " .. e.level .. ")", tostring(e.score), e.name == player.DisplayName and P.Star or nil }
			end
		end
		if #rows == 0 then rows = { { "No scores yet - be the first!", "" } } end
		if state == "Menu" then
			ui:show("Leaderboard", "Top 10 Gift Hunters", rows, { { "Back", function() showMenu() end, P.Navy } })
		end
	end)
end

showMenu = function()
	state = "Menu"
	clearLevel()
	ui:showHud(false)
	ui:bigText(nil)
	if rootPart then
		rootPart.Anchored = false
		-- back to the village if we were on the campus
		if Vector3.new(rootPart.Position.X, 0, rootPart.Position.Z).Magnitude > 400 * S then
			teleport(Vector3.new(0, 1, 30 * S), Vector3.zero)
		end
	end
	setWorld(false)
	ui:show("Gift Hunt", "Race the clock to find every Christmas gift hidden around the village and the real University of Ghana campus.", {
		{ "Gift", "100 x combo" },
		{ "Golden star", "500 x combo" },
		{ "Clock", "+" .. Points.clockSeconds .. " seconds" },
		{ "Combo", "pick up within " .. Points.comboWindow .. " s (up to x" .. Points.comboMax .. ")" },
		{ "Time left at the end", Points.timeBonus .. " per second" },
		{ "Sprint", "hold Shift (or the Sprint button)" },
		{ "Your best", tostring(profileBest), P.Star },
	}, {
		{ "Play", function() startLevel(1, true) end, P.GiftRed },
		{ "Levels", levelsMenu, Color3.fromHex("1B7A5A") },
		{ "Explore village", function() explore(false) end, P.Navy },
		{ "Explore Legon", function() explore(true) end, P.Navy },
		{ "Leaderboard", leaderboardMenu, Color3.fromHex("8E44AD") },
	}, "Christmas at Legon  ·  " .. (Campus and Campus.attribution or "Map data (c) OpenStreetMap contributors"))
end

local function pause()
	if state == "Playing" then
		state = "Paused"
		if rootPart then rootPart.Anchored = true end
		ui:show("Paused", levelLabel(), nil, {
			{ "Resume", function()
				ui:hide()
				if rootPart then rootPart.Anchored = false end
				state = "Playing"
			end, P.GiftRed },
			{ "Restart level", function() startLevel(levelIndex, false) end, P.Navy },
			{ "Quit to menu", function() showMenu() end, Color3.fromHex("39456A") },
		}, "Score so far: " .. (runScore + levelScore))
	elseif state == "Explore" then
		showMenu()
	end
end
ui.pauseBtn.Activated:Connect(pause)
UserInputService.InputBegan:Connect(function(input, processed)
	if processed then return end
	if input.KeyCode == Enum.KeyCode.P or input.KeyCode == Enum.KeyCode.M then
		pause()
	end
end)

-- sprint (Shift, gamepad left stick click, or the on-screen button on phones) ---------------
ContextActionService:BindAction("GiftHuntSprint", function(_, inputState)
	sprintHeld = inputState == Enum.UserInputState.Begin
	return Enum.ContextActionResult.Pass
end, true, Enum.KeyCode.LeftShift, Enum.KeyCode.RightShift, Enum.KeyCode.ButtonL3)
ContextActionService:SetTitle("GiftHuntSprint", "Sprint")
ContextActionService:SetPosition("GiftHuntSprint", UDim2.new(1, -170, 1, -150))

-- main loop ------------------------------------------------------------------------------------
RunService.Heartbeat:Connect(function(dt)
	if not rootPart or not humanoid then return end
	local vy = rootPart.AssemblyLinearVelocity.Y
	if vy < fallSpeed or humanoid.FloorMaterial ~= Enum.Material.Air then fallSpeed = humanoid.FloorMaterial == Enum.Material.Air and vy or math.min(0, fallSpeed + 400 * dt) end
	-- sprint and stamina
	local moving = humanoid.MoveDirection.Magnitude > 0.1
	if exhausted and stamina > 0.3 then exhausted = false end
	sprinting = sprintHeld and moving and not exhausted and (state == "Playing" or state == "Explore")
	if sprinting then
		stamina = math.max(0, stamina - 0.22 * dt)
		if stamina <= 0 then exhausted = true end
	else
		stamina = math.min(1, stamina + 0.16 * dt)
	end
	humanoid.WalkSpeed = sprinting and Config.Speed.sprint or Config.Speed.walk

	-- spin and bob the pickups
	for _, p in ipairs(pickups) do
		local cf = CFrame.new(p.pos + Vector3.new(0, math.sin(clockT * 2.2 + p.phase) * 0.6, 0)) * CFrame.Angles(0, clockT * 1.6 + p.phase, 0)
		for _, e in ipairs(p.parts) do
			e.part.CFrame = cf * e.offset
		end
	end

	if state == "Explore" then
		ui:setHud({ stamina = stamina })
		return
	end
	if state ~= "Playing" then return end

	timeLeft = timeLeft - dt
	if timeLeft <= 0 then
		timeLeft = 0
		refreshHud()
		runScore = runScore + levelScore
		levelScore = 0
		finishRun(false)
		return
	end

	-- pick up anything within reach
	local here = rootPart.Position
	for i = #pickups, 1, -1 do
		local p = pickups[i]
		local d = p.pos - here
		if Vector3.new(d.X, 0, d.Z).Magnitude < 7 and math.abs(d.Y) < 9 then
			collect(p, i)
			if state ~= "Playing" then return end
		end
	end

	-- fell out of the world? back to the start
	if here.Y < startPos.Y - 120 then
		teleport(startPos, center)
	end

	-- radar: arrow to the nearest gift or star
	local best, bestD
	for _, p in ipairs(pickups) do
		if p.kind ~= "clock" then
			local d = (p.pos - here).Magnitude
			if not bestD or d < bestD then best, bestD = p, d end
		end
	end
	if best then
		local f = camera.CFrame.LookVector
		local d = best.pos - here
		local angle = math.deg(math.atan2(f.X * d.Z - f.Z * d.X, f.X * d.X + f.Z * d.Z))
		ui:setRadar(angle, (best.kind == "star" and "Nearest star: " or "Nearest gift: ") .. math.floor(bestD / S + 0.5) .. " m")
	end
	refreshHud()
end)

-- if the character respawns mid-level, put it back at the start
player.CharacterAdded:Connect(function()
	task.wait(0.2)
	if state == "Playing" or state == "Paused" or state == "Countdown" then
		teleport(startPos, center)
		if state ~= "Playing" and rootPart then rootPart.Anchored = true end
	elseif state == "Explore" then
		showMenu()
	end
end)

-- boot -----------------------------------------------------------------------------------------
waitForWorld(false)
scanVillage()
task.spawn(function()
	local ok, prof = pcall(function() return remotes.GetProfile:InvokeServer() end)
	if ok and prof then
		unlocked = math.max(unlocked, prof.level or 1)
		profileBest = prof.best or 0
		if state == "Menu" and ui.dim.Visible and ui.title.Text == "Gift Hunt" then showMenu() end
	end
end)
showMenu()

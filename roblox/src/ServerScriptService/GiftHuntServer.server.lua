-- Gift Hunt (Christmas at Legon) - server entry point.
-- Builds both worlds (the Christmas village and the real Legon campus), then serves the leaderboard.
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")

local World = script.Parent:WaitForChild("GiftHuntWorld")
local Village = require(World.Village)
local Legon = require(World.Legon)
local Leaderboard = require(World.Leaderboard)

-- Remotes
local remotes = Instance.new("Folder")
remotes.Name = "GiftHuntRemotes"
local function remote(className, name)
	local r = Instance.new(className)
	r.Name = name
	r.Parent = remotes
	return r
end
local submit = remote("RemoteFunction", "SubmitScore")
local getTop = remote("RemoteFunction", "GetTop")
local getProfile = remote("RemoteFunction", "GetProfile")
local unlock = remote("RemoteEvent", "Unlock")
remotes.Parent = ReplicatedStorage

-- leaderstats: shows each player's best run in the player list
local function addStats(player)
	local stats = Instance.new("Folder")
	stats.Name = "leaderstats"
	local best = Instance.new("IntValue")
	best.Name = "Best"
	best.Parent = stats
	stats.Parent = player
	task.spawn(function()
		local p = Leaderboard.profile(player)
		best.Value = p.best
	end)
end
Players.PlayerAdded:Connect(addStats)
for _, p in ipairs(Players:GetPlayers()) do
	addStats(p)
end

submit.OnServerInvoke = function(player, score, level)
	local res = Leaderboard.submit(player, score, level)
	if res.ok then
		local stats = player:FindFirstChild("leaderstats")
		local best = stats and stats:FindFirstChild("Best")
		if best and res.best then best.Value = math.max(best.Value, res.best) end
	end
	return res
end

getTop.OnServerInvoke = function()
	return Leaderboard.top()
end

getProfile.OnServerInvoke = function(player)
	return Leaderboard.profile(player)
end

unlock.OnServerEvent:Connect(function(player, level)
	if type(level) == "number" then
		Leaderboard.unlock(player, level)
	end
end)

-- Build the worlds. Players wait on the "GiftHuntReady" attribute before the menu opens.
Workspace:SetAttribute("GiftHuntReady", false)
local ok, err = pcall(Village.build)
if not ok then warn("[GiftHunt] village failed: " .. tostring(err)) end
Workspace:SetAttribute("GiftHuntVillageReady", true)
ok, err = pcall(Legon.build)
if not ok then warn("[GiftHunt] Legon failed: " .. tostring(err)) end
Workspace:SetAttribute("GiftHuntReady", true)

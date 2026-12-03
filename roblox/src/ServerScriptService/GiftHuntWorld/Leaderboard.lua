-- Gift Hunt - online leaderboard on Roblox DataStores, with the same caps as the web version.
-- Each player's best run is kept; the board shows the top 10. Scores above what a run could
-- possibly reach by that level are refused, and each player may submit at most 6 times a minute.
--
-- In Roblox Studio, DataStores only work once the place is published and
-- "Enable Studio Access to API Services" is on (Game Settings > Security). Until then the
-- board runs in memory, so you can still test it.
local DataStoreService = game:GetService("DataStoreService")
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local Config = require(ReplicatedStorage:WaitForChild("GiftHunt").Config)

local Leaderboard = {}

local board, profiles
local online = pcall(function()
	board = DataStoreService:GetOrderedDataStore("GiftHuntBest_v1")
	profiles = DataStoreService:GetDataStore("GiftHuntPlayers_v1")
end)

local memory = {} -- userId -> { best, level, name } when DataStores are not available
local names = {}
local recent = {} -- userId -> { times }
local cache = { at = -100, list = {} }

local function nameOf(userId)
	if names[userId] then return names[userId] end
	local p = Players:GetPlayerByUserId(userId)
	if p then
		names[userId] = p.DisplayName
		return names[userId]
	end
	local ok, n = pcall(function()
		return Players:GetNameFromUserIdAsync(userId)
	end)
	names[userId] = ok and n or ("Player " .. tostring(userId))
	return names[userId]
end

local function rateLimited(userId)
	local now = os.clock()
	local list = recent[userId] or {}
	local kept = {}
	for _, t in ipairs(list) do
		if now - t < 60 then kept[#kept + 1] = t end
	end
	recent[userId] = kept
	if #kept >= 6 then return true end
	kept[#kept + 1] = now
	return false
end

-- Profile: { best = number, level = highest level unlocked }
function Leaderboard.profile(player)
	local uid = player.UserId
	if online and uid > 0 then
		local ok, data = pcall(function()
			return profiles:GetAsync(tostring(uid))
		end)
		if ok then
			data = type(data) == "table" and data or {}
			return { best = tonumber(data.best) or 0, level = tonumber(data.level) or 1, online = true }
		end
	end
	local m = memory[uid] or {}
	return { best = m.best or 0, level = m.level or 1, online = false }
end

function Leaderboard.unlock(player, level)
	level = math.clamp(math.floor(tonumber(level) or 1), 1, #Config.Levels)
	local uid = player.UserId
	memory[uid] = memory[uid] or {}
	memory[uid].level = math.max(memory[uid].level or 1, level)
	if online and uid > 0 then
		pcall(function()
			profiles:UpdateAsync(tostring(uid), function(old)
				old = type(old) == "table" and old or {}
				old.level = math.max(tonumber(old.level) or 1, level)
				return old
			end)
		end)
	end
end

-- Returns { ok, best, message }
function Leaderboard.submit(player, score, level)
	if type(score) ~= "number" or type(level) ~= "number" then
		return { ok = false, message = "Bad score" }
	end
	score, level = math.floor(score), math.floor(level)
	if level < 1 or level > #Config.Levels or score < 0 or score ~= score then
		return { ok = false, message = "Bad score" }
	end
	if score > Config.MaxScoreAt(level) then
		return { ok = false, message = "That score is higher than a run can reach" }
	end
	local uid = player.UserId
	if rateLimited(uid) then
		return { ok = false, message = "Too many scores, try again in a minute" }
	end
	names[uid] = player.DisplayName
	memory[uid] = memory[uid] or {}
	local best = math.max(memory[uid].best or 0, score)
	if best == score then memory[uid].bestLevel = level end
	memory[uid].best = best
	memory[uid].name = player.DisplayName
	if online and uid > 0 then
		-- the ordered store keeps score * 10 + level so the board can show both
		local ok = pcall(function()
			board:UpdateAsync(tostring(uid), function(old)
				old = tonumber(old) or 0
				local packed = score * 10 + level
				if packed > old then return packed end
				return nil
			end)
			profiles:UpdateAsync(tostring(uid), function(old)
				old = type(old) == "table" and old or {}
				if score > (tonumber(old.best) or 0) then old.best = score end
				old.name = player.DisplayName
				best = math.max(best, tonumber(old.best) or 0)
				return old
			end)
		end)
		if ok then
			cache.at = -100
			return { ok = true, best = best, online = true }
		end
	end
	cache.at = -100
	return { ok = true, best = best, online = false, message = "Saved on this server only" }
end

-- Top 10: { { name, score, level }, ... }
function Leaderboard.top()
	if os.clock() - cache.at < 20 then return cache.list end
	local list = {}
	local fromStore = false
	if online then
		local ok, page = pcall(function()
			return board:GetSortedAsync(false, 10):GetCurrentPage()
		end)
		if ok and page then
			fromStore = true
			for _, entry in ipairs(page) do
				local uid = tonumber(entry.key) or 0
				local packed = tonumber(entry.value) or 0
				list[#list + 1] = { name = nameOf(uid), score = math.floor(packed / 10), level = packed % 10 }
			end
		end
	end
	if not fromStore then
		for uid, m in pairs(memory) do
			if (m.best or 0) > 0 then
				list[#list + 1] = { name = m.name or nameOf(uid), score = m.best, level = m.bestLevel or 1 }
			end
		end
		table.sort(list, function(a, b) return a.score > b.score end)
		while #list > 10 do table.remove(list) end
	end
	cache.at = os.clock()
	cache.list = list
	return list
end

Leaderboard.online = online
return Leaderboard

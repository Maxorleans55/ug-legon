-- A small stand-in for the Roblox engine, so the game scripts can be run and tested with plain Lua 5.1.
-- It models just enough: Vector3/CFrame maths, instances and properties, a fake terrain that checks
-- WriteVoxels arrays, remotes wired straight from client to server, and a task scheduler.
local M = {}

local function cls(name)
	local c = {}
	c.__index = c
	c.__type = name
	return c
end

-- typeof / math / table / string helpers -------------------------------------------------------
function math.clamp(v, lo, hi)
	assert(type(v) == "number" and type(lo) == "number" and type(hi) == "number", "math.clamp expects numbers")
	assert(lo <= hi, "math.clamp: min > max")
	if v < lo then return lo end
	if v > hi then return hi end
	return v
end
function math.round(v) return math.floor(v + 0.5) end
function math.sign(v) return v > 0 and 1 or (v < 0 and -1 or 0) end
function table.find(t, v)
	for i, x in ipairs(t) do if x == v then return i end end
	return nil
end

-- Vector3 --------------------------------------------------------------------------------------
local V = cls("Vector3")
local function vnew(x, y, z)
	local v = setmetatable({ X = x or 0, Y = y or 0, Z = z or 0 }, V)
	assert(v.X == v.X and v.Y == v.Y and v.Z == v.Z, "NaN in Vector3")
	return v
end
V.__add = function(a, b) assert(getmetatable(b) == V and getmetatable(a) == V, "Vector3 + non-vector") return vnew(a.X + b.X, a.Y + b.Y, a.Z + b.Z) end
V.__sub = function(a, b) assert(getmetatable(b) == V and getmetatable(a) == V, "Vector3 - non-vector") return vnew(a.X - b.X, a.Y - b.Y, a.Z - b.Z) end
V.__unm = function(a) return vnew(-a.X, -a.Y, -a.Z) end
V.__mul = function(a, b)
	if type(a) == "number" then a, b = b, a end
	if type(b) == "number" then return vnew(a.X * b, a.Y * b, a.Z * b) end
	return vnew(a.X * b.X, a.Y * b.Y, a.Z * b.Z)
end
V.__div = function(a, b)
	if type(b) == "number" then return vnew(a.X / b, a.Y / b, a.Z / b) end
	return vnew(a.X / b.X, a.Y / b.Y, a.Z / b.Z)
end
V.__eq = function(a, b) return a.X == b.X and a.Y == b.Y and a.Z == b.Z end
V.__tostring = function(a) return string.format("(%.2f, %.2f, %.2f)", a.X, a.Y, a.Z) end
local vget = V.__index
V.__index = function(t, k)
	if k == "Magnitude" then return math.sqrt(t.X * t.X + t.Y * t.Y + t.Z * t.Z) end
	if k == "Unit" then
		local m = math.sqrt(t.X * t.X + t.Y * t.Y + t.Z * t.Z)
		assert(m > 0, "Unit of zero vector")
		return vnew(t.X / m, t.Y / m, t.Z / m)
	end
	if k == "x" or k == "y" or k == "z" then return rawget(t, string.upper(k)) end
	local f = rawget(V, k)
	if f then return f end
	error("Vector3 has no member " .. tostring(k), 2)
end
function V.Dot(a, b) return a.X * b.X + a.Y * b.Y + a.Z * b.Z end
function V.Cross(a, b) return vnew(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X) end
function V.Lerp(a, b, t) return a + (b - a) * t end
_G.Vector3 = { new = vnew, zero = vnew(0, 0, 0), one = vnew(1, 1, 1), xAxis = vnew(1, 0, 0), yAxis = vnew(0, 1, 0), zAxis = vnew(0, 0, 1) }
V._get = vget

-- CFrame: position p and rotation columns r (right), u (up), b (back) ----------------------------
local C = cls("CFrame")
local function cnew(p, r, u, b)
	return setmetatable({ p = p, r = r or vnew(1, 0, 0), u = u or vnew(0, 1, 0), b = b or vnew(0, 0, 1) }, C)
end
local function rotate(cf, v) return cf.r * v.X + cf.u * v.Y + cf.b * v.Z end
C.__mul = function(a, b)
	if getmetatable(b) == V then return a.p + rotate(a, b) end
	assert(getmetatable(b) == C, "CFrame * " .. type(b))
	return cnew(a.p + rotate(a, b.p), rotate(a, b.r), rotate(a, b.u), rotate(a, b.b))
end
C.__add = function(a, v) assert(getmetatable(v) == V) return cnew(a.p + v, a.r, a.u, a.b) end
C.__sub = function(a, v) assert(getmetatable(v) == V, "CFrame - non-vector") return cnew(a.p - v, a.r, a.u, a.b) end
C.__index = function(t, k)
	if k == "Position" then return t.p end
	if k == "LookVector" then return -t.b end
	if k == "RightVector" then return t.r end
	if k == "UpVector" then return t.u end
	if k == "X" then return t.p.X end
	if k == "Y" then return t.p.Y end
	if k == "Z" then return t.p.Z end
	local f = rawget(C, k)
	if f then return f end
	error("CFrame has no member " .. tostring(k), 2)
end
function C.Inverse(a)
	-- transpose of the rotation
	local r = vnew(a.r.X, a.u.X, a.b.X)
	local u = vnew(a.r.Y, a.u.Y, a.b.Y)
	local b = vnew(a.r.Z, a.u.Z, a.b.Z)
	local inv = cnew(vnew(0, 0, 0), r, u, b)
	inv.p = -(rotate(inv, a.p))
	return inv
end
function C.ToObjectSpace(a, b) return a:Inverse() * b end
function C.PointToWorldSpace(a, v) return a * v end
local function axisAngle(axis, ang)
	local a = axis.Unit
	local c, s, t = math.cos(ang), math.sin(ang), 1 - math.cos(ang)
	local x, y, z = a.X, a.Y, a.Z
	-- columns of the rotation matrix
	return cnew(vnew(0, 0, 0),
		vnew(t * x * x + c, t * x * y + s * z, t * x * z - s * y),
		vnew(t * x * y - s * z, t * y * y + c, t * y * z + s * x),
		vnew(t * x * z + s * y, t * y * z - s * x, t * z * z + c))
end
_G.CFrame = {
	new = function(x, y, z)
		if x == nil then return cnew(vnew(0, 0, 0)) end
		if getmetatable(x) == V then
			if getmetatable(y) == V then error("CFrame.new(pos, look) is deprecated; use CFrame.lookAt") end
			return cnew(x)
		end
		assert(type(x) == "number" and type(y) == "number" and type(z) == "number", "CFrame.new expects numbers")
		return cnew(vnew(x, y, z))
	end,
	Angles = function(rx, ry, rz)
		return axisAngle(vnew(1, 0, 0), rx) * axisAngle(vnew(0, 1, 0), ry) * axisAngle(vnew(0, 0, 1), rz)
	end,
	fromAxisAngle = function(axis, ang) return axisAngle(axis, ang) end,
	lookAt = function(at, target, up)
		up = up or vnew(0, 1, 0)
		local look = (target - at).Unit
		local right = look:Cross(up)
		if right.Magnitude < 1e-6 then right = vnew(1, 0, 0) end
		right = right.Unit
		local u = right:Cross(look).Unit
		return cnew(at, right, u, -look)
	end,
	fromMatrix = function(pos, vx, vy, vz)
		vz = vz or vx:Cross(vy).Unit
		return cnew(pos, vx, vy, vz)
	end,
}

-- Color3, UDim, misc value types ---------------------------------------------------------------
local Col = cls("Color3")
local function col(r, g, b) return setmetatable({ R = r or 0, G = g or 0, B = b or 0 }, Col) end
function Col.Lerp(a, b, t) return col(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t) end
_G.Color3 = {
	new = col,
	fromRGB = function(r, g, b) return col(r / 255, g / 255, b / 255) end,
	fromHex = function(h)
		assert(#h == 6 and h:match("^%x+$"), "bad hex colour " .. tostring(h))
		return col(tonumber(h:sub(1, 2), 16) / 255, tonumber(h:sub(3, 4), 16) / 255, tonumber(h:sub(5, 6), 16) / 255)
	end,
}
local function valueType(name, fields)
	return function(...)
		local args = { ... }
		local t = { __type = name }
		for i, f in ipairs(fields) do t[f] = args[i] end
		return t
	end
end
_G.UDim = { new = valueType("UDim", { "Scale", "Offset" }) }
_G.UDim2 = {
	new = valueType("UDim2", { "xs", "xo", "ys", "yo" }),
	fromScale = valueType("UDim2", { "xs", "ys" }),
	fromOffset = valueType("UDim2", { "xo", "yo" }),
}
_G.Vector2 = { new = valueType("Vector2", { "X", "Y" }) }
_G.NumberRange = { new = valueType("NumberRange", { "Min", "Max" }) }
_G.NumberSequenceKeypoint = { new = valueType("NumberSequenceKeypoint", { "Time", "Value" }) }
_G.NumberSequence = { new = function(k)
	if type(k) == "table" then
		assert(#k >= 2, "NumberSequence needs at least 2 keypoints")
		assert(k[1].Time == 0 and k[#k].Time == 1, "NumberSequence must start at 0 and end at 1")
		for i = 2, #k do assert(k[i].Time > k[i - 1].Time, "NumberSequence times must increase") end
	end
	return { __type = "NumberSequence" }
end }
_G.ColorSequenceKeypoint = { new = valueType("ColorSequenceKeypoint", { "Time", "Value" }) }
_G.ColorSequence = { new = function(a)
	if type(a) == "table" and a.__type ~= nil then return { __type = "ColorSequence" } end
	if type(a) == "table" and getmetatable(a) ~= Col then
		assert(a[1].Time == 0 and a[#a].Time == 1, "ColorSequence must start at 0 and end at 1")
	end
	return { __type = "ColorSequence" }
end }
_G.TweenInfo = { new = valueType("TweenInfo", { "Time", "EasingStyle", "EasingDirection" }) }
_G.Region3 = { new = function(a, b)
	assert(getmetatable(a) == V and getmetatable(b) == V)
	return { __type = "Region3", min = a, max = b, Size = b - a }
end }
local function params(name)
	return { new = function() return { __type = name, FilterDescendantsInstances = {}, FilterType = nil } end }
end
_G.RaycastParams = params("RaycastParams")
_G.OverlapParams = params("OverlapParams")

-- Enum: any path resolves to a named item -------------------------------------------------------
local function enumProxy(path)
	return setmetatable({ __enum = path }, {
		__index = function(t, k) local p = enumProxy(path .. "." .. k) rawset(t, k, p) return p end,
		__tostring = function() return path end,
	})
end
_G.Enum = enumProxy("Enum")

function _G.typeof(v)
	local mt = getmetatable(v)
	if mt == V then return "Vector3" end
	if mt == C then return "CFrame" end
	if mt == Col then return "Color3" end
	if type(v) == "table" and v.__type then return v.__type end
	if type(v) == "table" and v.ClassName then return "Instance" end
	return type(v)
end
function _G.warn(...) print("WARN", ...) end

-- Luau lets code yield inside pcall; Lua 5.1 does not, so run the protected call in a coroutine
-- and pass any yields through to the caller (the classic coxpcall trick).
local rawpcall = pcall
local function handle(co, ok, ...)
	if not ok then return false, (...) end
	if coroutine.status(co) == "dead" then return true, ... end
	return handle(co, coroutine.resume(co, coroutine.yield(...)))
end
local parentOf = setmetatable({}, { __mode = "k" })
M.parentOf = parentOf
function _G.pcall(f, ...)
	local co = coroutine.create(f)
	parentOf[co] = coroutine.running()
	return handle(co, coroutine.resume(co, ...))
end
_ = rawpcall

-- signals --------------------------------------------------------------------------------------
local function signal()
	local s = { handlers = {} }
	function s:Connect(f) table.insert(self.handlers, f) return { Disconnect = function() end } end
	function s:Fire(...) for _, f in ipairs(self.handlers) do f(...) end end
	function s:Wait() return end
	return s
end
M.signal = signal

-- task scheduler -------------------------------------------------------------------------------
M.clock = 0
local sleeping = {}
local function resume(co, ...)
	local ok, err = coroutine.resume(co, ...)
	if not ok then error(debug.traceback(co, tostring(err)), 0) end
	if coroutine.status(co) == "dead" then return end
end
_G.task = {
	spawn = function(f, ...)
		local co = coroutine.create(f)
		resume(co, ...)
		return co
	end,
	defer = function(f, ...) return _G.task.spawn(f, ...) end,
	delay = function(t, f, ...)
		local args = { ... }
		local co = coroutine.create(function() f(unpack(args)) end)
		table.insert(sleeping, { co = co, at = M.clock + (t or 0) })
		return co
	end,
	wait = function(t)
		local co, main = coroutine.running()
		if co == nil or main then return t or 0 end
		while M.parentOf[co] do co = M.parentOf[co] end -- wake the outermost task (see pcall)
		table.insert(sleeping, { co = co, at = M.clock + (t or 0.03) })
		return coroutine.yield()
	end,
}
-- advance the fake clock, waking coroutines and firing Heartbeat/RenderStepped
function M.step(dt)
	M.clock = M.clock + dt
	local due = {}
	for i = #sleeping, 1, -1 do
		if sleeping[i].at <= M.clock then
			table.insert(due, 1, sleeping[i].co)
			table.remove(sleeping, i)
		end
	end
	for _, co in ipairs(due) do
		if coroutine.status(co) == "suspended" then resume(co, dt) end
	end
	M.services.RunService.RenderStepped:Fire(dt)
	M.services.RunService.Heartbeat:Fire(dt)
end
_G.os.clock = function() return M.clock end

-- instances ------------------------------------------------------------------------------------
local Inst = {}
M.counts = {}
local CLASS_IS = {
	Part = { "BasePart" }, WedgePart = { "BasePart" }, SpawnLocation = { "BasePart", "Part" }, Terrain = { "BasePart" },
	TextLabel = { "GuiObject" }, TextButton = { "GuiObject" }, Frame = { "GuiObject" }, ScrollingFrame = { "GuiObject" },
	ImageLabel = { "GuiObject" },
}
local EVENTS = { StateChanged = true, Activated = true, Changed = true, OnServerEvent = true, OnClientEvent = true, CharacterAdded = true, PlayerAdded = true, Heartbeat = true, RenderStepped = true, InputBegan = true, Touched = true }

local function newInstance(className)
	local o = { ClassName = className, Name = className, _children = {}, _attrs = {}, _props = {} }
	M.counts[className] = (M.counts[className] or 0) + 1
	if CLASS_IS[className] and CLASS_IS[className][1] == "BasePart" then
		o._props.CFrame = CFrame.new()
		o._props.Size = Vector3.new(4, 1, 2)
		o._props.CanCollide = true
		o._props.CanQuery = true
		o._props.Anchored = false
		o._props.Transparency = 0
		o._props.PivotOffset = CFrame.new()
		o._props.AssemblyLinearVelocity = Vector3.new(0, 0, 0)
	end
	return setmetatable(o, Inst)
end

Inst.__index = function(o, k)
	local m = rawget(Inst, k)
	if m then return m end
	local props = rawget(o, "_props")
	if k == "Parent" then return rawget(o, "_parent") end
	if k == "Position" and props.CFrame then return props.CFrame.Position end
	if props[k] ~= nil then return props[k] end
	if EVENTS[k] then
		local s = signal()
		props[k] = s
		return s
	end
	-- child by name
	for _, c in ipairs(rawget(o, "_children")) do
		if c.Name == k then return c end
	end
	if k == "PrimaryPart" or k == "Character" then return nil end
	error(string.format("%s is not a valid member of %s %q", tostring(k), o.ClassName, o.Name), 2)
end

local VALID = {
	BasePart = { Anchored = 1, Size = 1, CFrame = 1, Color = 1, Material = 1, CanCollide = 1, CanQuery = 1, CanTouch = 1, TopSurface = 1, BottomSurface = 1, Shape = 1, Transparency = 1, CastShadow = 1, Position = 1, Name = 1, Parent = 1, PivotOffset = 1, AssemblyLinearVelocity = 1, Duration = 1, Neutral = 1, Reflectance = 1 },
}
Inst.__newindex = function(o, k, v)
	if k == "Parent" then
		local old = rawget(o, "_parent")
		if old then
			for i, c in ipairs(old._children) do
				if c == o then table.remove(old._children, i) break end
			end
		end
		rawset(o, "_parent", v)
		if v then table.insert(v._children, o) end
		return
	end
	if o:IsA("BasePart") then
		if not VALID.BasePart[k] then error("cannot set " .. k .. " on " .. o.ClassName, 2) end
		if k == "Size" then
			assert(v.X >= 0 and v.Y >= 0 and v.Z >= 0, "negative part size")
			if o.ClassName == "Part" and rawget(o, "_props").Shape == Enum.PartType.Ball then
				-- balls are uniform; fine
			end
		end
		if k == "Shape" and v == Enum.PartType.Cylinder then M.counts.Cylinder = (M.counts.Cylinder or 0) + 1 end
		if k == "Position" then
			local cf = o._props.CFrame
			o._props.CFrame = cf + (v - cf.Position)
			return
		end
		if k == "CFrame" then
			assert(getmetatable(v) == C, "CFrame must be a CFrame")
			-- keep rotations orthonormal, as the engine does
			local r = v.r.Unit
			local u = (v.u - r * r:Dot(v.u)).Unit
			v = cnew(v.p, r, u, r:Cross(u))
		end
	end
	rawget(o, "_props")[k] = v
end

function Inst:IsA(name)
	if self.ClassName == name then return true end
	if name == "Instance" then return true end
	for _, c in ipairs(CLASS_IS[self.ClassName] or {}) do
		if c == name then return true end
	end
	return false
end
function Inst:GetChildren()
	local t = {}
	for i, c in ipairs(self._children) do t[i] = c end
	return t
end
function Inst:GetDescendants()
	local t = {}
	local function walk(o)
		for _, c in ipairs(o._children) do
			t[#t + 1] = c
			walk(c)
		end
	end
	walk(self)
	return t
end
function Inst:FindFirstChild(name)
	for _, c in ipairs(self._children) do if c.Name == name then return c end end
	return nil
end
function Inst:FindFirstChildOfClass(cn)
	for _, c in ipairs(self._children) do if c.ClassName == cn then return c end end
	return nil
end
function Inst:WaitForChild(name)
	local c = self:FindFirstChild(name)
	if not c then error("WaitForChild would hang: " .. self.Name .. "." .. name, 2) end
	return c
end
function Inst:SetAttribute(k, v) self._attrs[k] = v end
function Inst:GetAttribute(k) return self._attrs[k] end
function Inst:Destroy()
	self.Parent = nil
	rawget(self, "_attrs").__destroyed = true
end
function Inst:ClearAllChildren() for _, c in ipairs(self:GetChildren()) do c:Destroy() end end
function Inst:Emit(n) assert(type(n) == "number") end
function Inst:Play() end
function Inst:Stop() end
function Inst:GetPivot()
	local pp = self._props.PrimaryPart
	if pp then return pp.CFrame * pp.PivotOffset end
	return CFrame.new()
end
function Inst:PivotTo(cf)
	if self:IsA("BasePart") then self.CFrame = cf return end
	local old = self:GetPivot()
	local delta = cf * old:Inverse()
	for _, d in ipairs(self:GetDescendants()) do
		if d:IsA("BasePart") then d.CFrame = delta * d.CFrame end
	end
end
function Inst:Connect() end
function Inst:IsClient() return true end
function Inst:IsServer() return true end
M.Instance = Inst

_G.Instance = { new = function(className, parent)
	local o = newInstance(className)
	if parent then o.Parent = parent end
	return o
end }

return M

-- Gift Hunt VFX player: runs the recipes in Vfx/Recipes.lua on a fixed 60 FPS timeline.
-- Each layer produces "draws" every frame (a part or a camera-facing sprite); the renderer below turns
-- them into Roblox instances. Everything is driven here (no engine particles), so an effect plays the
-- same way every time and can be captured frame by frame for review (see roblox/tools/mock/vfx.lua).
local Workspace = game:GetService("Workspace")
local RunService = game:GetService("RunService")

local Recipes = require(script.Parent.Recipes)

local Player = {}
-- Optional textures from the effekseer-vfx skill once uploaded to Roblox (see roblox/assets/vfx):
-- flash = T_Flash, burst = T_MaskHitStar, glint = T_Flash, smoke = T_Smoke_2x2 (a 2x2 flipbook).
-- Without them every sprite is drawn from GUI shapes, so nothing has to be uploaded.
Player.textures = {}
Player.onScreen = nil -- function(screen) for camera kick and bloom (set by the game)
Player.autoUpdate = true

local FRAME = 1 / 60
local active = {}
local seedCounter = 0

-- maths --------------------------------------------------------------------------------------------
local function clamp(v, a, b) if v < a then return a elseif v > b then return b end return v end
local function easeOut(t) t = clamp(t, 0, 1) return 1 - (1 - t) ^ 3 end
local function easeIn(t) t = clamp(t, 0, 1) return t * t * t end
local function lerp(a, b, t) return a + (b - a) * t end

local function curve(keys, p, default)
	if not keys then return default end
	if type(keys) == "number" then return keys end
	if p <= keys[1][1] then return keys[1][2] end
	for i = 2, #keys do
		local k0, k1 = keys[i - 1], keys[i]
		if p <= k1[1] then
			local t = (p - k0[1]) / math.max(k1[1] - k0[1], 1e-6)
			local a, b = k0[2], k1[2]
			if type(a) == "number" then return a + (b - a) * t end
			return a:Lerp(b, t)
		end
	end
	return keys[#keys][2]
end
Player.curve = curve

local function rng(seed)
	local s = seed % 2147483647
	if s <= 0 then s = s + 2147483646 end
	return function(a, b)
		s = (s * 16807) % 2147483647
		local r = (s - 1) / 2147483646
		if a == nil then return r end
		return a + (b - a) * r
	end
end

local function range(r, v)
	if type(v) == "table" then return r(v[1], v[2]) end
	return v
end

-- a direction in a cone around `axis` (spread in degrees; 180 = whole sphere)
local function cone(r, axis, spread)
	local cosMax = math.cos(math.rad(math.min(spread, 180)))
	local z = r(cosMax, 1)
	local a = r(0, math.pi * 2)
	local s = math.sqrt(math.max(0, 1 - z * z))
	local local3 = Vector3.new(math.cos(a) * s, z, math.sin(a) * s)
	if not axis then return local3 end
	axis = axis.Unit
	if math.abs(axis.Y) > 0.999 then
		return axis.Y > 0 and local3 or Vector3.new(local3.X, -local3.Y, local3.Z)
	end
	local right = Vector3.yAxis:Cross(axis).Unit
	local fwd = axis:Cross(right)
	return right * local3.X + axis * local3.Y + fwd * local3.Z
end

-- plane basis (u, v span the plane, n is its normal)
local function basis(n)
	n = n.Unit
	local ref = math.abs(n.Y) < 0.95 and Vector3.yAxis or Vector3.xAxis
	local u = ref:Cross(n).Unit
	local v = n:Cross(u).Unit
	return u, v, n
end

local function tiltNormal(tilt)
	local cf = CFrame.Angles(math.rad(tilt[1] or 0), math.rad(tilt[2] or 0), 0)
	return cf * Vector3.yAxis
end

-- colours: role names, {r,g,b} tables or Color3
local function toColor(fx, v)
	if v == nil then return Color3.new(1, 1, 1) end
	if type(v) == "string" then return fx.palette[v] or Color3.new(1, 1, 1) end
	if type(v) == "table" and v[1] then return Color3.fromRGB(v[1], v[2], v[3]) end
	return v
end

-- the body's material: Neon glows at night; in daylight Neon washes out to white, so the body becomes
-- an alpha-blended saturated colour and only hot cores and glints stay Neon (effekseer-vfx stylized rule)
local function bodyMat(fx) return fx.day and "SmoothPlastic" or "Neon" end

local function segmentDraw(a, b, normal, width, color, alpha, material)
	local d = b - a
	local len = d.Magnitude
	if len < 0.01 then return nil end
	local mid = (a + b) / 2
	return { t = "part", shape = "Block", cf = CFrame.lookAt(mid, b, normal), size = Vector3.new(width, width * 0.6, len + width * 0.5),
		color = color, alpha = alpha, material = material or "Neon" }
end

-- layer kinds --------------------------------------------------------------------------------------
-- Each kind returns a list of items {birth, life, produce(item, f, out)} where f is the item's own frame.
local Kinds = {}

function Kinds.sprite(fx, L)
	local r = fx.rand
	local item = { birth = L.delay or 0, life = L.life, rot0 = r(0, 360) }
	if L.shape == "burst" then
		item.rays = {}
		for i = 1, L.rays or 7 do
			item.rays[i] = { angle = (i - 1) * 180 / (L.rays or 7) + r(-10, 10), len = r(0.55, 1) }
		end
	end
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local d = {
			t = "sprite", shape = L.shape, tex = L.tex, add = L.add ~= false and not (fx.day and L.role == "body"),
			pos = fx.origin + (L.offset and Vector3.new(L.offset[1], L.offset[2], L.offset[3]) or Vector3.zero),
			size = L.size * curve(L.size_curve, p, 1), rot = it.rot0 + (L.spin or 0) * f / 60,
			color = toColor(fx, L.color), hot = toColor(fx, L.hot or "core"), alpha = curve(L.alpha_curve, p, 1),
		}
		if it.rays then
			local e = curve(L.erode, p, 0)
			d.rays = {}
			for i, ray in ipairs(it.rays) do
				d.rays[i] = { angle = ray.angle, len = ray.len * clamp(1 - e * (1.6 - ray.len), 0, 1) }
			end
		end
		if L.backing then
			d.backing = { color = toColor(fx, L.backing.color), scale = L.backing.scale or 1.2 }
		end
		out[#out + 1] = d
	end
	return { item }
end

-- broken strokes that sweep open, grow, then erode from their tail (thinnest first)
function Kinds.arcs(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	local normal0 = fx.cameraNormal
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local reveal = easeOut(f / math.max(L.sweep or 4, 1))
		local e = 0
		if p > (L.erode_from or 50) then e = easeIn((p - L.erode_from) / (100 - L.erode_from)) end
		local grow = curve(L.grow, p, 1)
		local hotAlpha = clamp(1 - p / 40, 0, 1)
		for _, s in ipairs(L.strokes) do
			local n = L.face_camera and normal0 or tiltNormal(s.tilt or { 0, 0 })
			local u, v = basis(n)
			local radius = s.radius * grow
			local a0 = math.rad(s.start or 0)
			local arc = math.rad(s.arc)
			local head = arc * reveal
			local tail = arc * e
			local steps = math.max(3, math.floor(s.arc / 15))
			local color = toColor(fx, s.color or L.color)
			for i = 0, steps - 1 do
				local t0, t1 = i / steps * arc, (i + 1) / steps * arc
				if t1 <= head and t0 >= tail then
					local along = (t0 - tail) / math.max(head - tail, 1e-3) -- 0 at the eroding tail, 1 at the head
					local w = s.width * (0.35 + 0.65 * along) * (1 - 0.5 * e)
					local pa = fx.origin + (u * math.cos(a0 + t0) + v * math.sin(a0 + t0)) * radius
					local pb = fx.origin + (u * math.cos(a0 + t1) + v * math.sin(a0 + t1)) * radius
					local d = segmentDraw(pa, pb, n, w, color, 1 - e * 0.6, bodyMat(fx))
					if d then out[#out + 1] = d end
					if hotAlpha > 0 then
						local h = segmentDraw(pa, pb, n, w * 0.38, toColor(fx, L.hot or "core"), hotAlpha)
						if h then
							h.cf = h.cf * CFrame.new(0, w * 0.25, 0)
							out[#out + 1] = h
						end
					end
				end
			end
		end
	end
	return { item }
end

local function particleBase(fx, L, i, count)
	local r = fx.rand
	local delay = L.delay or 0
	if type(delay) == "table" then delay = delay[1] + (delay[2] - delay[1]) * (i - 1) / math.max(count - 1, 1) + r(-2, 2) end
	return { birth = math.max(0, math.floor(delay + r(0, 2))), life = math.floor(range(r, L.life or 20)) }
end

local function groundY(fx) return fx.ground end

-- fast streaks that burst out, slow down (drag) and droop (gravity)
function Kinds.sparks(fx, L)
	local r = fx.rand
	local items = {}
	local base = fx.origin + (L.offset and Vector3.new(L.offset[1], L.offset[2], L.offset[3]) or Vector3.zero)
	if L.ground then base = Vector3.new(base.X, groundY(fx) + 0.3, base.Z) end
	for i = 1, L.count do
		local it = particleBase(fx, L, i, L.count)
		local spray = L.spray and Vector3.new(L.spray[1], L.spray[2], L.spray[3]) or nil
		it.pos = base
		it.vel = cone(r, spray, L.spread or 180) * range(r, L.speed)
		function it.produce(self, f, out)
			if f > 0 then
				self.vel = self.vel * math.exp(-(L.drag or 0) * FRAME) - Vector3.new(0, (L.gravity or 0) * FRAME, 0)
				self.pos = self.pos + self.vel * FRAME
				if self.pos.Y < groundY(fx) + 0.1 then
					self.pos = Vector3.new(self.pos.X, groundY(fx) + 0.1, self.pos.Z)
					self.vel = Vector3.new(self.vel.X * 0.5, 0, self.vel.Z * 0.5)
				end
			end
			local p = f / self.life
			local speed = self.vel.Magnitude
			local len = L.size + speed * (L.streak or 0)
			local dir = speed > 0.01 and self.vel.Unit or Vector3.yAxis
			out[#out + 1] = {
				t = "part", shape = "Block", material = "Neon",
				cf = CFrame.lookAt(self.pos, self.pos + dir, math.abs(dir.Y) > 0.99 and Vector3.xAxis or Vector3.yAxis),
				size = Vector3.new(L.size, L.size, len),
				color = toColor(fx, L.color):Lerp(toColor(fx, L.color_end or L.color), clamp(p * 1.2, 0, 1)),
				alpha = 1 - p * p,
			}
		end
		items[#items + 1] = it
	end
	return items
end

-- small lights: rising with a swirl, or drawn inward to the centre
function Kinds.motes(fx, L)
	local r = fx.rand
	local items = {}
	for i = 1, L.count do
		local it = particleBase(fx, L, i, L.count)
		if L.inward then
			local u, v = basis(fx.cameraNormal)
			local a = r(0, math.pi * 2)
			it.dir = u * math.cos(a) + v * math.sin(a)
			it.r0 = L.inward * r(0.8, 1.1)
		else
			it.angle = r(0, math.pi * 2)
			it.radius = range(r, L.around or { 0, 1 })
			it.y = 0
			it.vy = range(r, L.rise or { 4, 8 })
			it.swirl = (L.swirl or 0) * (r() < 0.5 and -1 or 1)
		end
		it.twinkle = r(0, 6)
		function it.produce(self, f, out)
			local p = f / self.life
			local pos
			if self.dir then
				pos = fx.origin + self.dir * self.r0 * (1 - easeIn(p))
			else
				if f > 0 then
					self.vy = self.vy * math.exp(-(L.drag or 0) * FRAME)
					self.y = self.y + self.vy * FRAME
					self.angle = self.angle + self.swirl * FRAME
				end
				pos = Vector3.new(fx.origin.X + math.cos(self.angle) * self.radius, groundY(fx) + 0.5 + self.y, fx.origin.Z + math.sin(self.angle) * self.radius)
			end
			local a = clamp(math.min(p * 6, (1 - p) * 3), 0, 1) * (0.65 + 0.35 * math.sin(f * 0.6 + self.twinkle))
			out[#out + 1] = { t = "part", shape = "Ball", material = "Neon", cf = CFrame.new(pos), size = Vector3.new(L.size, L.size, L.size),
				color = toColor(fx, L.color), alpha = a }
		end
		items[#items + 1] = it
	end
	return items
end

-- matter that flies, tumbles, lands and bounces
function Kinds.debris(fx, L)
	local r = fx.rand
	local items = {}
	for i = 1, L.count do
		local it = particleBase(fx, L, i, L.count)
		local spray = L.spray and Vector3.new(L.spray[1], L.spray[2], L.spray[3]) or nil
		it.pos = fx.origin
		it.vel = cone(r, spray and (spray.Magnitude > 0 and spray or nil), L.spread or 90) * range(r, L.speed)
		it.rot = CFrame.Angles(r(0, 6), r(0, 6), r(0, 6))
		it.spin = Vector3.new(r(-1, 1), r(-1, 1), r(-1, 1)) * (L.spin or 6)
		it.color = toColor(fx, L.colors[(i - 1) % #L.colors + 1])
		it.landed = false
		function it.produce(self, f, out)
			if f > 0 then
				self.vel = self.vel - Vector3.new(0, (L.gravity or 50) * FRAME, 0)
				self.pos = self.pos + self.vel * FRAME
				local floor = groundY(fx) + L.size[2] / 2
				if self.pos.Y < floor then
					self.pos = Vector3.new(self.pos.X, floor, self.pos.Z)
					if self.vel.Y < -3 and (L.bounce or 0) > 0 then
						self.vel = Vector3.new(self.vel.X * 0.6, -self.vel.Y * L.bounce, self.vel.Z * 0.6)
						self.spin = self.spin * 0.5
					else
						self.vel = Vector3.zero
						self.spin = self.spin * 0.8
						self.landed = true
					end
				end
				local s = self.spin * FRAME
				self.rot = self.rot * CFrame.Angles(s.X, s.Y, s.Z)
				if self.landed and not self.flat then
					-- lie flat once it has landed
					local look = self.rot.LookVector
					local flat = Vector3.new(look.X, 0, look.Z)
					self.rot = CFrame.lookAt(Vector3.zero, flat.Magnitude > 0.05 and flat.Unit or Vector3.xAxis)
					self.spin = Vector3.zero
					self.flat = true
				end
			end
			local p = f / self.life * 100
			local a = 1
			if p > (L.fade_from or 70) then a = 1 - (p - L.fade_from) / (100 - L.fade_from) end
			out[#out + 1] = { t = "part", shape = "Block", material = L.material or "SmoothPlastic", cf = CFrame.new(self.pos) * self.rot,
				size = Vector3.new(L.size[1], L.size[2], L.size[3]), color = self.color, alpha = a * (L.material == "Glass" and 0.75 or 1) }
		end
		items[#items + 1] = it
	end
	return items
end

-- soft puffs (alpha-blended): dust, mist, firework smoke
function Kinds.smoke(fx, L)
	local r = fx.rand
	local items = {}
	local base = fx.origin + (L.offset and Vector3.new(L.offset[1], L.offset[2], L.offset[3]) or Vector3.zero)
	for i = 1, L.count do
		local it = particleBase(fx, L, i, L.count)
		local a = L.ring and ((i - 1) / L.count * math.pi * 2 + r(-0.3, 0.3)) or r(0, math.pi * 2)
		local dir = Vector3.new(math.cos(a), 0, math.sin(a))
		it.pos = L.ground and Vector3.new(base.X, groundY(fx) + 0.8, base.Z) or base
		it.vel = dir * range(r, L.speed or { 1, 3 }) + Vector3.new(0, L.rise or 0, 0)
		it.rot0 = r(0, 360)
		it.spin = r(-40, 40)
		function it.produce(self, f, out)
			if f > 0 then
				local drag = math.exp(-(L.drag or 2) * FRAME)
				self.vel = Vector3.new(self.vel.X * drag, self.vel.Y, self.vel.Z * drag)
				self.pos = self.pos + self.vel * FRAME
			end
			local p = f / self.life
			out[#out + 1] = { t = "sprite", shape = "smoke", tex = L.tex, add = false, pos = self.pos,
				size = lerp(L.size[1], L.size[2], easeOut(p)), rot = self.rot0 + self.spin * f / 60,
				color = toColor(fx, L.color), hot = toColor(fx, L.color), alpha = curve(L.alpha_curve, p * 100, 1 - p),
				frame = math.min(3, math.floor(p * 4)) }
		end
		items[#items + 1] = it
	end
	return items
end

local function circleDraws(_fx, out, center, normal, radius, width, segments, color, alpha, material)
	local u, v = basis(normal)
	for i = 0, segments - 1 do
		local a0, a1 = i / segments * math.pi * 2, (i + 1) / segments * math.pi * 2
		local d = segmentDraw(center + (u * math.cos(a0) + v * math.sin(a0)) * radius, center + (u * math.cos(a1) + v * math.sin(a1)) * radius,
			normal, width, color, alpha, material)
		if d then out[#out + 1] = d end
	end
end

function Kinds.ring(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local c = L.ground and Vector3.new(fx.origin.X, groundY(fx) + 0.15, fx.origin.Z) or fx.origin
		circleDraws(fx, out, c, Vector3.yAxis, curve(L.radius, p, 3), L.width, L.segments or 20, toColor(fx, L.color), curve(L.alpha_curve, p, 1), "SmoothPlastic")
	end
	return { item }
end

-- a star seal on the ground: star outline inside a circle, turning slowly
function Kinds.seal(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local R = curve(L.radius, p, 4)
		local alpha = curve(L.alpha_curve, p, 1)
		local color = toColor(fx, L.color)
		local c = Vector3.new(fx.origin.X, groundY(fx) + 0.12, fx.origin.Z)
		local turn = math.rad((L.spin or 0) * f / 60)
		local n = (L.points or 5) * 2
		local pts = {}
		for i = 0, n - 1 do
			local a = turn + i / n * math.pi * 2
			local rr = (i % 2 == 0) and R or R * 0.42
			pts[i + 1] = c + Vector3.new(math.cos(a) * rr, 0, math.sin(a) * rr)
		end
		for i = 1, n do
			local d = segmentDraw(pts[i], pts[i % n + 1], Vector3.yAxis, L.width, color, alpha, bodyMat(fx))
			if d then out[#out + 1] = d end
		end
		circleDraws(fx, out, c, Vector3.yAxis, R * 1.12, L.width * 0.7, 24, color, alpha * 0.8, bodyMat(fx))
	end
	return { item }
end

-- a pillar of light with a hot core
function Kinds.column(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local h = math.max(curve(L.height, p, 10), 0.05)
		local rad = math.max(curve(L.radius, p, 1), 0.02)
		local a = curve(L.alpha_curve, p, 1)
		local base = Vector3.new(fx.origin.X, groundY(fx), fx.origin.Z)
		local cf = CFrame.new(base + Vector3.new(0, h / 2, 0)) * CFrame.Angles(0, 0, math.pi / 2)
		out[#out + 1] = { t = "part", shape = "Cylinder", material = bodyMat(fx), cf = cf, size = Vector3.new(h, rad * 2, rad * 2), color = toColor(fx, L.color), alpha = a }
		out[#out + 1] = { t = "part", shape = "Cylinder", material = "Neon", cf = cf, size = Vector3.new(h * 1.02, rad * 0.7, rad * 0.7),
			color = toColor(fx, L.core or "core"), alpha = clamp(a * 1.6, 0, 1) }
	end
	return { item }
end

-- rings that climb and shrink, one after another
function Kinds.halos(fx, L)
	local items = {}
	for i = 1, L.count do
		local it = { birth = (L.delay or 0) + (i - 1) * (L.every or 10), life = L.life }
		function it.produce(self, f, out)
			local p = f / self.life * 100
			local y = lerp(L.rise[1], L.rise[2], easeOut(p / 100))
			local c = Vector3.new(fx.origin.X, groundY(fx) + y, fx.origin.Z)
			local a = curve(L.alpha_curve, p, 1)
			local rad = curve(L.radius, p, 2)
			circleDraws(fx, out, c, Vector3.yAxis, rad, L.width, L.segments or 18, toColor(fx, L.color), a, bodyMat(fx))
			if p < 45 then -- the hot inner line leaves first; the coloured ring carries on
				circleDraws(fx, out, c + Vector3.new(0, 0.05, 0), Vector3.yAxis, rad, L.width * 0.4, L.segments or 18, toColor(fx, L.hot or "core"), a * (1 - p / 45))
			end
		end
		items[#items + 1] = it
	end
	return items
end

-- four-point star glints that pop, hold and pinch out
function Kinds.glints(fx, L)
	local r = fx.rand
	local items = {}
	local base = fx.origin + (L.offset and Vector3.new(L.offset[1], L.offset[2], L.offset[3]) or Vector3.zero)
	for i = 1, L.count do
		local it = particleBase(fx, L, i, L.count)
		it.life = L.pop + L.hold + L.pinch
		local a = r(0, math.pi * 2)
		local rr = range(r, L.around)
		local y = range(r, L.height)
		it.pos = L.offset and (base + Vector3.new(math.cos(a) * rr, y, math.sin(a) * rr))
			or Vector3.new(base.X + math.cos(a) * rr, groundY(fx) + y, base.Z + math.sin(a) * rr)
		it.rot = r() < 0.5 and 0 or 45
		function it.produce(self, f, out)
			local s
			if f < L.pop then s = easeOut(f / L.pop) * 1.2
			elseif f < L.pop + L.hold then s = 1.2 - 0.2 * (f - L.pop) / L.hold
			else s = 1 - (f - L.pop - L.hold) / L.pinch end
			out[#out + 1] = { t = "sprite", shape = "glint", tex = "glint", add = true, pos = self.pos, size = L.size * math.max(s, 0),
				rot = self.rot, color = toColor(fx, L.color), hot = toColor(fx, "core"), alpha = clamp(s, 0, 1) }
		end
		items[#items + 1] = it
	end
	return items
end

-- a glass clock face that faces the player, ticks backwards and shrinks in steps
function Kinds.dial(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	function item.produce(it, f, out)
		local p = f / it.life * 100
		local R = curve(L.radius, p, 4)
		local a = curve(L.alpha_curve, p, 1)
		local n = fx.cameraNormal
		local u, v = basis(n)
		local c = fx.origin
		-- dark glass backing, body ring, hot ticks and hand
		out[#out + 1] = { t = "part", shape = "Cylinder", material = "Glass", cf = CFrame.fromMatrix(c, n, u, n:Cross(u)),
			size = Vector3.new(0.15, R * 1.9, R * 1.9), color = toColor(fx, L.dark), alpha = a * 0.55 }
		circleDraws(fx, out, c, n, R, 0.34, 24, toColor(fx, L.color), a, "Neon")
		for i = 0, 11 do
			local ang = i / 12 * math.pi * 2
			local dir = u * math.cos(ang) + v * math.sin(ang)
			local d = segmentDraw(c + dir * R * 0.72, c + dir * R * (i % 3 == 0 and 0.95 or 0.88), n, 0.18, toColor(fx, L.hot), a)
			if d then out[#out + 1] = d end
		end
		local h = math.rad(90 + curve(L.hand, p, 0))
		local hd = u * math.cos(h) + v * math.sin(h)
		local d = segmentDraw(c, c + hd * R * 0.75, n, 0.22, toColor(fx, L.hot), a)
		if d then out[#out + 1] = d end
	end
	return { item }
end

-- a firework rocket: a head that climbs and slows, with a fading trail
function Kinds.rocket(fx, L)
	local item = { birth = L.delay or 0, life = L.life }
	local from = fx.origin + Vector3.new(L.from[1], L.from[2], L.from[3])
	local to = fx.origin + Vector3.new(L.to[1], L.to[2], L.to[3])
	function item.produce(it, f, out)
		for k = 0, 6 do
			local t = easeOut((f - k * 1.5) / it.life)
			if f - k * 1.5 >= 0 then
				local pos = from:Lerp(to, t)
				local s = k == 0 and 0.55 or 0.4 * (1 - k / 8)
				out[#out + 1] = { t = "part", shape = "Ball", material = "Neon", cf = CFrame.new(pos), size = Vector3.new(s, s, s),
					color = toColor(fx, L.color), alpha = k == 0 and 1 or 0.7 * (1 - k / 7) }
			end
		end
	end
	return { item }
end

-- playing ----------------------------------------------------------------------------------------------
function Player.play(name, origin, opts)
	opts = opts or {}
	local recipe = Recipes[name]
	assert(recipe, "unknown effect " .. tostring(name))
	seedCounter = seedCounter + 1
	local fx = {
		name = name, recipe = recipe, origin = origin, frame = -1, acc = 0, items = {},
		ground = opts.ground or (origin.Y - 3), rand = rng(opts.seed or (seedCounter * 7919 + 17)), day = opts.day == true,
		palette = {},
	}
	for role, rgb in pairs(recipe.brief.palette) do
		fx.palette[role] = Color3.fromRGB(rgb[1], rgb[2], rgb[3])
	end
	for role, col in pairs(opts.palette or {}) do
		fx.palette[role] = col
	end
	local cam = opts.camera or (Workspace.CurrentCamera and Workspace.CurrentCamera.CFrame) or CFrame.new()
	local look = cam.LookVector
	fx.cameraNormal = Vector3.new(-look.X, 0, -look.Z).Magnitude > 0.1 and Vector3.new(-look.X, 0, -look.Z).Unit or Vector3.zAxis
	for li, L in ipairs(recipe.layers) do
		local kind = Kinds[L.kind]
		assert(kind, "unknown layer kind " .. tostring(L.kind))
		for _, it in ipairs(kind(fx, L)) do
			it.layer = li
			it.instances = {}
			fx.items[#fx.items + 1] = it
		end
	end
	fx.length = math.ceil(recipe.duration * 60)
	for _, it in ipairs(fx.items) do
		fx.length = math.max(fx.length, it.birth + it.life + 1)
	end
	active[#active + 1] = fx
	if recipe.screen and Player.onScreen then Player.onScreen(recipe.screen) end
	return fx
end

-- draws for one frame of one effect (also used to capture review strips)
local function frameDraws(fx)
	local draws = {}
	for _, it in ipairs(fx.items) do
		local f = fx.frame - it.birth
		local list = {}
		if f >= 0 and f < it.life then
			it.produce(it, f, list)
		end
		it.current = list
		for _, d in ipairs(list) do draws[#draws + 1] = d end
	end
	return draws
end

-- renderer: draws -> Roblox instances -----------------------------------------------------------------
local folder
local function fxFolder()
	if not folder or not folder.Parent then
		folder = Instance.new("Folder")
		folder.Name = "GiftHuntVfx"
		folder.Parent = Workspace
	end
	return folder
end

local SHAPES = { Block = Enum.PartType.Block, Ball = Enum.PartType.Ball, Cylinder = Enum.PartType.Cylinder }

local function newPart(d)
	local p = Instance.new("Part")
	p.Name = "Vfx"
	p.Anchored = true
	p.CanCollide = false
	p.CanQuery = false
	p.CanTouch = false
	p.CastShadow = false
	p.Shape = SHAPES[d.shape] or Enum.PartType.Block
	p.Parent = fxFolder()
	return p
end

local function circle(parent, size, z)
	local f = Instance.new("Frame")
	f.AnchorPoint = Vector2.new(0.5, 0.5)
	f.Position = UDim2.fromScale(0.5, 0.5)
	f.Size = UDim2.fromScale(size, size)
	f.BorderSizePixel = 0
	f.ZIndex = z or 1
	local c = Instance.new("UICorner")
	c.CornerRadius = UDim.new(0.5, 0)
	c.Parent = f
	f.Parent = parent
	return f
end

local TAPER = nil
local function bar(parent, w, h, rot, z)
	local f = Instance.new("Frame")
	f.AnchorPoint = Vector2.new(0.5, 0.5)
	f.Position = UDim2.fromScale(0.5, 0.5)
	f.Size = UDim2.fromScale(w, h)
	f.Rotation = rot
	f.BorderSizePixel = 0
	f.ZIndex = z or 1
	local g = Instance.new("UIGradient")
	TAPER = TAPER or NumberSequence.new({ NumberSequenceKeypoint.new(0, 1), NumberSequenceKeypoint.new(0.5, 0), NumberSequenceKeypoint.new(1, 1) })
	g.Transparency = TAPER
	g.Parent = f
	f.Parent = parent
	return f
end

-- build the frames that draw one sprite shape (no uploaded texture needed)
local function shapeFrames(parent, d, z)
	local parts = {}
	local tex = d.tex and Player.textures[d.tex]
	if tex and tex ~= "" then
		local img = Instance.new("ImageLabel")
		img.BackgroundTransparency = 1
		img.Size = UDim2.fromScale(1, 1)
		img.Image = tex
		img.ZIndex = z
		img.Parent = parent
		parts.image = img
		return parts
	end
	if d.shape == "disc" or d.shape == "smoke" then
		if d.shape == "smoke" then
			parts.a = circle(parent, 0.8, z); parts.b = circle(parent, 0.56, z); parts.c = circle(parent, 0.6, z)
			parts.b.Position = UDim2.fromScale(0.36, 0.44); parts.c.Position = UDim2.fromScale(0.63, 0.56)
		else
			parts.a = circle(parent, 1, z); parts.b = circle(parent, 0.62, z); parts.c = circle(parent, 0.3, z)
		end
	elseif d.shape == "glint" then
		parts.h = bar(parent, 1, 0.08, 0, z); parts.v = bar(parent, 1, 0.08, 90, z)
		parts.d1 = bar(parent, 0.5, 0.05, 45, z); parts.d2 = bar(parent, 0.5, 0.05, -45, z)
		parts.c = circle(parent, 0.2, z)
	elseif d.shape == "burst" then
		parts.rays = {}
		for i, ray in ipairs(d.rays or {}) do parts.rays[i] = bar(parent, ray.len, 0.11, ray.angle, z) end
		parts.c = circle(parent, 0.32, z)
	end
	return parts
end

local function paintShape(parts, d, color, hot, alpha)
	if parts.image then
		parts.image.ImageColor3 = color
		parts.image.ImageTransparency = 1 - alpha
		if d.shape == "smoke" and d.frame then
			parts.image.ImageRectSize = Vector2.new(256, 256)
			parts.image.ImageRectOffset = Vector2.new((d.frame % 2) * 256, math.floor(d.frame / 2) * 256)
		end
		return
	end
	local function set(f, c, a)
		if f then
			f.BackgroundColor3 = c
			f.BackgroundTransparency = 1 - clamp(a, 0, 1)
		end
	end
	if d.shape == "disc" then
		set(parts.a, color, alpha * 0.35); set(parts.b, color, alpha * 0.7); set(parts.c, hot, alpha)
	elseif d.shape == "smoke" then
		set(parts.a, color, alpha * 0.8); set(parts.b, color, alpha * 0.6); set(parts.c, color, alpha * 0.7)
	elseif d.shape == "glint" then
		set(parts.h, color, alpha); set(parts.v, color, alpha); set(parts.d1, color, alpha * 0.7); set(parts.d2, color, alpha * 0.7); set(parts.c, hot, alpha)
	elseif d.shape == "burst" then
		for i, f in ipairs(parts.rays) do
			local ray = d.rays[i]
			f.Size = UDim2.fromScale(ray.len, 0.11)
			set(f, color, alpha * (ray.len > 0.02 and 1 or 0))
		end
		set(parts.c, hot, alpha)
	end
end

local function newSprite(d)
	local att = Instance.new("Attachment")
	att.Parent = Workspace.Terrain
	local gui = Instance.new("BillboardGui")
	gui.LightInfluence = d.add and 0 or 0.6
	gui.Brightness = d.add and 2 or 1
	gui.AlwaysOnTop = false
	gui.MaxDistance = 2000
	gui.ZIndexBehavior = Enum.ZIndexBehavior.Sibling
	gui.Parent = att
	local holder = Instance.new("Frame")
	holder.BackgroundTransparency = 1
	holder.AnchorPoint = Vector2.new(0.5, 0.5)
	holder.Position = UDim2.fromScale(0.5, 0.5)
	holder.Size = UDim2.fromScale(1, 1)
	holder.Parent = gui
	-- with a dark backing the gui is drawn larger: the backing fills it, the main shape sits inside at 1/scale
	local scale = d.backing and d.backing.scale or 1
	local mainHolder = Instance.new("Frame")
	mainHolder.BackgroundTransparency = 1
	mainHolder.AnchorPoint = Vector2.new(0.5, 0.5)
	mainHolder.Position = UDim2.fromScale(0.5, 0.5)
	mainHolder.Size = UDim2.fromScale(1 / scale, 1 / scale)
	mainHolder.ZIndex = 2
	mainHolder.Parent = holder
	local s = { kind = "sprite", shape = d.shape, att = att, gui = gui, holder = holder, main = shapeFrames(mainHolder, d, 2) }
	if d.backing then
		s.back = shapeFrames(holder, d, 1)
	end
	return s
end

local function apply(it)
	local list = it.current or {}
	for i, d in ipairs(list) do
		local rec = it.instances[i]
		if d.t == "part" then
			if not rec or rec.kind ~= "part" or rec.shape ~= d.shape then
				if rec then rec.destroy() end
				local p = newPart(d)
				rec = { kind = "part", shape = d.shape, part = p, destroy = function() p:Destroy() end }
				it.instances[i] = rec
			end
			local inst = rec.part
			inst.CFrame = d.cf
			inst.Size = d.size
			inst.Color = d.color
			inst.Material = Enum.Material[d.material or "Neon"]
			inst.Transparency = 1 - clamp(d.alpha, 0, 1)
		else
			if not rec or rec.kind ~= "sprite" or rec.shape ~= d.shape then
				if rec then rec.destroy() end
				rec = newSprite(d)
				local att = rec.att
				rec.destroy = function() att:Destroy() end
				it.instances[i] = rec
			end
			local scale = d.backing and d.backing.scale or 1
			rec.gui.Enabled = true
			rec.att.WorldPosition = d.pos
			rec.gui.Size = UDim2.fromScale(d.size * scale, d.size * scale)
			rec.holder.Rotation = d.rot or 0
			if rec.back then paintShape(rec.back, d, d.backing.color, d.backing.color, d.alpha * 0.75) end
			paintShape(rec.main, d, d.color, d.hot or d.color, d.alpha)
		end
	end
	-- hide anything this item did not draw this frame
	for i = #list + 1, #it.instances do
		local rec = it.instances[i]
		if rec then
			if rec.kind == "part" then rec.part.Transparency = 1 else rec.gui.Enabled = false end
		end
	end
end

local function destroyItem(it)
	for _, rec in ipairs(it.instances) do rec.destroy() end
	it.instances = {}
end

-- advance every running effect; renders once per call
function Player.update(dt, render)
	for i = #active, 1, -1 do
		local fx = active[i]
		fx.acc = fx.acc + dt
		local stepped = false
		while fx.acc >= FRAME or fx.frame < 0 do
			fx.acc = math.max(0, fx.acc - FRAME)
			fx.frame = fx.frame + 1
			frameDraws(fx)
			stepped = true
			if fx.frame >= fx.length then break end
		end
		if stepped and render ~= false then
			for _, it in ipairs(fx.items) do
				if it.current and #it.current == 0 and #it.instances > 0 and fx.frame >= it.birth + it.life then
					destroyItem(it)
				else
					apply(it)
				end
			end
		end
		if fx.frame >= fx.length then
			for _, it in ipairs(fx.items) do destroyItem(it) end
			table.remove(active, i)
		end
	end
end

-- every draw currently on screen (for review captures)
function Player.snapshot()
	local out = {}
	for _, fx in ipairs(active) do
		for _, it in ipairs(fx.items) do
			for _, d in ipairs(it.current or {}) do out[#out + 1] = d end
		end
	end
	return out
end

function Player.clear()
	for _, fx in ipairs(active) do
		for _, it in ipairs(fx.items) do destroyItem(it) end
	end
	active = {}
end

Player.Recipes = Recipes
if RunService:IsClient() then
	RunService.RenderStepped:Connect(function(dt)
		if Player.autoUpdate then Player.update(dt) end
	end)
end

return Player

-- Gift Hunt - pickup and celebration effects (client side).
-- Built to the effekseer-vfx-skill craft rules the Unity version used: a contact flash first,
-- then a body that changes shape (an expanding ring), then an eased secondary (sparks that
-- rise and slow), and the matter thins last (a soft puff that fades after everything else).
local TweenService = game:GetService("TweenService")
local Debris = game:GetService("Debris")
local Workspace = game:GetService("Workspace")

local Config = require(script.Parent.Config)
local P = Config.Palette

local Fx = {}

local SPARK = "rbxasset://textures/particles/sparkles_main.dds"
local SMOKE = "rbxasset://textures/particles/smoke_main.dds"

local folder
local function root()
	if not folder or not folder.Parent then
		folder = Instance.new("Folder")
		folder.Name = "GiftHuntFx"
		folder.Parent = Workspace
	end
	return folder
end
Fx.folder = root

local function part(shape, cf, size, color)
	local p = Instance.new("Part")
	p.Anchored = true
	p.CanCollide = false
	p.CanQuery = false
	p.CanTouch = false
	p.CastShadow = false
	p.Material = Enum.Material.Neon
	p.Color = color
	p.Size = size
	p.CFrame = cf
	if shape then p.Shape = shape end
	p.Parent = root()
	return p
end

local function tween(o, t, props, style, dir, delay)
	local tw = TweenService:Create(o, TweenInfo.new(t, style or Enum.EasingStyle.Quint, dir or Enum.EasingDirection.Out, 0, false, delay or 0), props)
	tw:Play()
	return tw
end

local function emitter(pos, props, count, life)
	local a = part(nil, CFrame.new(pos), Vector3.new(0.2, 0.2, 0.2), Color3.new(1, 1, 1))
	a.Transparency = 1
	local e = Instance.new("ParticleEmitter")
	e.Enabled = false
	e.LightEmission = 1
	e.LightInfluence = 0
	for k, v in pairs(props) do
		e[k] = v
	end
	e.Parent = a
	e:Emit(count)
	Debris:AddItem(a, life or 3)
	return e
end

local function numbers(...)
	local args = { ... }
	local kps = {}
	for i = 1, #args, 2 do
		kps[#kps + 1] = NumberSequenceKeypoint.new(args[i], args[i + 1])
	end
	return NumberSequence.new(kps)
end

-- the shared shape of every pickup burst
local function burst(pos, color, scale, sparks)
	scale = scale or 1
	-- 1. contact flash: small, white-hot, gone in a blink
	local flash = part(Enum.PartType.Ball, CFrame.new(pos), Vector3.new(1, 1, 1) * 1.5 * scale, Color3.new(1, 1, 0.92))
	tween(flash, 0.08, { Size = Vector3.new(1, 1, 1) * 6 * scale })
	tween(flash, 0.18, { Transparency = 1 }, Enum.EasingStyle.Quad, Enum.EasingDirection.Out, 0.06)
	Debris:AddItem(flash, 0.4)
	-- 2. body that changes shape: a flat ring that grows and thins
	local ring = part(Enum.PartType.Cylinder, CFrame.new(pos) * CFrame.Angles(0, 0, math.pi / 2), Vector3.new(0.25, 2, 2) * scale, color)
	ring.Transparency = 0.15
	tween(ring, 0.5, { Size = Vector3.new(0.05, 16, 16) * scale })
	tween(ring, 0.45, { Transparency = 1 }, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0.08)
	Debris:AddItem(ring, 0.7)
	-- 3. eased secondary: sparks that rise and slow down
	emitter(pos, {
		Texture = SPARK,
		Color = ColorSequence.new(Color3.new(1, 1, 1), color),
		Size = numbers(0, 0.9 * scale, 1, 0),
		Transparency = numbers(0, 0, 0.7, 0.2, 1, 1),
		Lifetime = NumberRange.new(0.6, 1.1),
		Speed = NumberRange.new(10 * scale, 22 * scale),
		SpreadAngle = Vector2.new(180, 180),
		Drag = 4,
		Acceleration = Vector3.new(0, 6, 0),
		Rotation = NumberRange.new(0, 360),
		RotSpeed = NumberRange.new(-200, 200),
	}, sparks or 26, 2)
	-- 4. matter thins last: a soft puff that lingers and fades after the rest
	emitter(pos, {
		Texture = SMOKE,
		LightEmission = 0.3,
		Color = ColorSequence.new(color:Lerp(Color3.new(1, 1, 1), 0.6)),
		Size = numbers(0, 2 * scale, 1, 7 * scale),
		Transparency = numbers(0, 0.55, 1, 1),
		Lifetime = NumberRange.new(1.1, 1.6),
		Speed = NumberRange.new(2, 5),
		SpreadAngle = Vector2.new(180, 180),
		Drag = 2,
	}, 6, 3)
end

function Fx.gift(pos, color)
	burst(pos, color or P.GiftRed, 1, 26)
	-- ribbon scraps tumbling out
	for i = 1, 6 do
		local a = i / 6 * math.pi * 2
		local bit = part(nil, CFrame.new(pos), Vector3.new(0.5, 0.15, 0.9), i % 2 == 0 and P.Gold or (color or P.GiftRed))
		bit.Material = Enum.Material.SmoothPlastic
		local out = pos + Vector3.new(math.cos(a) * 6, 4 + (i % 3), math.sin(a) * 6)
		tween(bit, 0.5, { CFrame = CFrame.new(out) * CFrame.Angles(a * 3, a, a * 2) })
		tween(bit, 0.5, { Position = out - Vector3.new(0, 5, 0), Transparency = 1 }, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0.5)
		Debris:AddItem(bit, 1.2)
	end
end

function Fx.star(pos)
	burst(pos, P.Star, 1.6, 50)
	local pillar = part(Enum.PartType.Cylinder, CFrame.new(pos + Vector3.new(0, 20, 0)) * CFrame.Angles(0, 0, math.pi / 2), Vector3.new(40, 3, 3), P.Star)
	pillar.Transparency = 0.2
	tween(pillar, 0.7, { Size = Vector3.new(60, 0.2, 0.2), Transparency = 1 }, Enum.EasingStyle.Quad, Enum.EasingDirection.In)
	Debris:AddItem(pillar, 0.8)
end

function Fx.clock(pos)
	burst(pos, P.Clock, 0.9, 18)
	local ring2 = part(Enum.PartType.Cylinder, CFrame.new(pos) * CFrame.Angles(0, 0, math.pi / 2), Vector3.new(0.2, 1, 1), P.Clock)
	ring2.Transparency = 0.3
	tween(ring2, 0.7, { Size = Vector3.new(0.05, 24, 24), Transparency = 1 }, Enum.EasingStyle.Quint, Enum.EasingDirection.Out, 0.12)
	Debris:AddItem(ring2, 1)
end

function Fx.celebrate(pos)
	for i = 0, 2 do
		task.delay(i * 0.25, function()
			local p = pos + Vector3.new(math.random(-10, 10), 10 + i * 4, math.random(-10, 10))
			burst(p, P.Wraps[math.random(1, #P.Wraps)], 1.4, 30)
		end)
	end
	emitter(pos + Vector3.new(0, 12, 0), {
		Texture = SPARK,
		Color = ColorSequence.new({
			ColorSequenceKeypoint.new(0, P.GiftRed), ColorSequenceKeypoint.new(0.33, P.Star),
			ColorSequenceKeypoint.new(0.66, P.Clock), ColorSequenceKeypoint.new(1, P.Pine),
		}),
		Size = numbers(0, 0.8, 1, 0.5),
		Transparency = numbers(0, 0, 0.8, 0, 1, 1),
		Lifetime = NumberRange.new(2, 3),
		Speed = NumberRange.new(18, 30),
		SpreadAngle = Vector2.new(70, 70),
		Acceleration = Vector3.new(0, -18, 0),
		Drag = 1,
		EmissionDirection = Enum.NormalId.Top,
		Rotation = NumberRange.new(0, 360),
		RotSpeed = NumberRange.new(-300, 300),
	}, 120, 4)
end

-- floating "+200" text
function Fx.popup(pos, msg, color)
	local a = part(nil, CFrame.new(pos), Vector3.new(0.2, 0.2, 0.2), Color3.new(1, 1, 1))
	a.Transparency = 1
	local g = Instance.new("BillboardGui")
	g.Size = UDim2.fromOffset(200, 50)
	g.AlwaysOnTop = true
	g.LightInfluence = 0
	g.Parent = a
	local t = Instance.new("TextLabel")
	t.BackgroundTransparency = 1
	t.Size = UDim2.fromScale(1, 1)
	t.Font = Enum.Font.FredokaOne
	t.TextScaled = true
	t.TextColor3 = color or P.Star
	t.TextStrokeTransparency = 0.3
	t.Text = msg
	t.Parent = g
	tween(a, 1.1, { Position = pos + Vector3.new(0, 9, 0) })
	tween(t, 0.5, { TextTransparency = 1, TextStrokeTransparency = 1 }, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0.6)
	Debris:AddItem(a, 1.3)
end

return Fx

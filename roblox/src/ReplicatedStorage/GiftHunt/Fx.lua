-- Gift Hunt - effects the game plays (client side).
-- The effects themselves are recipes in Vfx/Recipes.lua, written to the craft rules of the open-source
-- effekseer-vfx skill and played by Vfx/Player.lua. This module picks the recipe, the colours for the
-- world (snow in the village, Harmattan dust on the campus) and adds the screen feedback.
local TweenService = game:GetService("TweenService")
local Debris = game:GetService("Debris")
local Lighting = game:GetService("Lighting")
local Workspace = game:GetService("Workspace")

local Config = require(script.Parent.Config)
local Vfx = require(script.Parent.Vfx.Player)
local P = Config.Palette

local Fx = {}
Fx.Vfx = Vfx
Vfx.textures = Config.VfxTextures or {}

local DUST = Color3.fromRGB(194, 162, 122) -- Harmattan dust on the campus
local folder
function Fx.folder()
	if not folder or not folder.Parent then
		folder = Instance.new("Folder")
		folder.Name = "GiftHuntFx"
		folder.Parent = Workspace
	end
	return folder
end

-- screen feedback from the recipe: a small camera kick and a bloom pulse (the effects read without it too)
Vfx.onScreen = function(screen)
	local cam = Workspace.CurrentCamera
	if cam and screen.kick and screen.kick > 0 then
		local fov = Fx.baseFov or cam.FieldOfView
		Fx.baseFov = fov
		cam.FieldOfView = fov + screen.kick * 2
		TweenService:Create(cam, TweenInfo.new(0.35, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), { FieldOfView = fov }):Play()
	end
	local bloom = Lighting:FindFirstChild("GiftHuntBloom")
	if bloom and screen.bloom and screen.bloom > 0 then
		local base = Fx.baseBloom or bloom.Intensity
		Fx.baseBloom = base
		bloom.Intensity = base + screen.bloom
		TweenService:Create(bloom, TweenInfo.new(0.5, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), { Intensity = base }):Play()
	end
end

-- the world sets the matter colour: snow at night, dust on the sunny campus
Fx.real = false
local function matter(palette)
	palette = palette or {}
	if Fx.real then palette.matter = DUST end
	return palette
end

function Fx.gift(pos, color, groundY)
	local dark = color:Lerp(Color3.new(0, 0, 0), 0.6)
	return Vfx.play("gift", pos, { ground = groundY, day = Fx.real, palette = matter({ body = color, dark = dark }) })
end

function Fx.star(pos, groundY)
	return Vfx.play("star", pos, { ground = groundY, day = Fx.real })
end

function Fx.clock(pos, groundY)
	-- the dial is up to 5.5 studs in radius: lift it so the ground never cuts it
	return Vfx.play("clock", pos + Vector3.new(0, 3.5, 0), { ground = groundY, day = Fx.real, palette = matter() })
end

function Fx.land(feet)
	return Vfx.play("land", feet + Vector3.new(0, 0.2, 0), { ground = feet.Y, day = Fx.real, palette = matter(Fx.real and { body = DUST:Lerp(Color3.new(1, 1, 1), 0.3) } or nil) })
end

function Fx.celebrate(pos)
	return Vfx.play("clear", pos, { ground = pos.Y - 3, day = Fx.real, palette = matter() })
end

-- floating "+200" text
function Fx.popup(pos, msg, color)
	local a = Instance.new("Part")
	a.Anchored = true
	a.CanCollide = false
	a.CanQuery = false
	a.CanTouch = false
	a.Transparency = 1
	a.Size = Vector3.new(0.2, 0.2, 0.2)
	a.CFrame = CFrame.new(pos)
	a.Parent = Fx.folder()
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
	TweenService:Create(a, TweenInfo.new(1.1, Enum.EasingStyle.Quint, Enum.EasingDirection.Out), { Position = pos + Vector3.new(0, 9, 0) }):Play()
	TweenService:Create(t, TweenInfo.new(0.5, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0, false, 0.6), { TextTransparency = 1, TextStrokeTransparency = 1 }):Play()
	Debris:AddItem(a, 1.3)
end

return Fx

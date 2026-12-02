-- Gift Hunt - all on-screen UI, built in code: menu and panels, HUD, radar, toasts, countdown.
local TweenService = game:GetService("TweenService")

local Config = require(script.Parent.Config)
local P = Config.Palette

local UI = {}
UI.__index = UI

local FONT = Enum.Font.FredokaOne
local BODY = Enum.Font.GothamMedium
local BOLD = Enum.Font.GothamBold

local function new(className, props, parent)
	local o = Instance.new(className)
	for k, v in pairs(props) do
		o[k] = v
	end
	o.Parent = parent
	return o
end

local function corner(parent, r)
	return new("UICorner", { CornerRadius = UDim.new(0, r or 14) }, parent)
end

local function stroke(parent, color, t)
	return new("UIStroke", { Color = color or P.Gold, Thickness = t or 2, ApplyStrokeMode = Enum.ApplyStrokeMode.Border }, parent)
end

local function text(parent, props)
	local t = new("TextLabel", {
		BackgroundTransparency = 1,
		TextColor3 = Color3.new(1, 1, 1),
		Font = BODY,
		TextScaled = true,
		Size = UDim2.fromScale(1, 0.1),
	}, parent)
	for k, v in pairs(props) do
		t[k] = v
	end
	return t
end

function UI.new(player, sounds)
	local self = setmetatable({}, UI)
	self.sounds = sounds
	local gui = new("ScreenGui", {
		Name = "GiftHuntUI",
		ResetOnSpawn = false,
		IgnoreGuiInset = true,
		ZIndexBehavior = Enum.ZIndexBehavior.Sibling,
		DisplayOrder = 5,
	}, player:WaitForChild("PlayerGui"))
	self.gui = gui

	-- dimmer + centre panel (menus, results, pause)
	self.dim = new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = P.Night, BackgroundTransparency = 0.35, Visible = false }, gui)
	local panel = new("Frame", {
		AnchorPoint = Vector2.new(0.5, 0.5),
		Position = UDim2.fromScale(0.5, 0.5),
		Size = UDim2.fromScale(0.9, 0.86),
		BackgroundColor3 = Color3.fromHex("10204A"),
		BackgroundTransparency = 0.05,
	}, self.dim)
	new("UISizeConstraint", { MaxSize = Vector2.new(620, 640) }, panel)
	corner(panel, 22)
	stroke(panel, P.Gold, 3)
	new("UIPadding", { PaddingLeft = UDim.new(0, 18), PaddingRight = UDim.new(0, 18), PaddingTop = UDim.new(0, 14), PaddingBottom = UDim.new(0, 16) }, panel)
	new("UIListLayout", { Padding = UDim.new(0, 8), SortOrder = Enum.SortOrder.LayoutOrder, HorizontalAlignment = Enum.HorizontalAlignment.Center }, panel)
	self.panel = panel
	self.title = text(panel, { Font = FONT, TextColor3 = P.Star, Size = UDim2.new(1, 0, 0, 52), LayoutOrder = 1 })
	self.sub = text(panel, { TextColor3 = Color3.fromHex("DCE6F7"), Size = UDim2.new(1, 0, 0, 40), LayoutOrder = 2, TextWrapped = true })
	self.list = new("ScrollingFrame", {
		Size = UDim2.new(1, 0, 0, 220),
		BackgroundColor3 = P.Night,
		BackgroundTransparency = 0.4,
		BorderSizePixel = 0,
		ScrollBarThickness = 6,
		AutomaticCanvasSize = Enum.AutomaticSize.Y,
		CanvasSize = UDim2.new(),
		LayoutOrder = 3,
	}, panel)
	corner(self.list, 12)
	new("UIListLayout", { Padding = UDim.new(0, 4), SortOrder = Enum.SortOrder.LayoutOrder }, self.list)
	new("UIPadding", { PaddingLeft = UDim.new(0, 10), PaddingRight = UDim.new(0, 10), PaddingTop = UDim.new(0, 8), PaddingBottom = UDim.new(0, 8) }, self.list)
	self.buttons = new("Frame", { Size = UDim2.new(1, 0, 0, 120), BackgroundTransparency = 1, LayoutOrder = 4, AutomaticSize = Enum.AutomaticSize.Y }, panel)
	new("UIGridLayout", { CellSize = UDim2.new(0.48, 0, 0, 50), CellPadding = UDim2.new(0.04, 0, 0, 8), HorizontalAlignment = Enum.HorizontalAlignment.Center, SortOrder = Enum.SortOrder.LayoutOrder }, self.buttons)
	self.note = text(panel, { TextColor3 = Color3.fromHex("9FB2D9"), Size = UDim2.new(1, 0, 0, 22), LayoutOrder = 5, TextWrapped = true })

	-- HUD
	local hud = new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundTransparency = 1, Visible = false }, gui)
	self.hud = hud
	local top = new("Frame", { AnchorPoint = Vector2.new(0.5, 0), Position = UDim2.new(0.5, 0, 0, 10), Size = UDim2.new(0, 520, 0, 62), BackgroundColor3 = P.Night, BackgroundTransparency = 0.25 }, hud)
	new("UISizeConstraint", { MaxSize = Vector2.new(520, 62) }, top)
	top.Size = UDim2.new(0.96, 0, 0, 62)
	corner(top, 16)
	stroke(top, P.Gold, 2)
	self.hTime = text(top, { Font = FONT, TextColor3 = P.Star, Position = UDim2.fromScale(0.02, 0.08), Size = UDim2.fromScale(0.26, 0.84) })
	self.hScore = text(top, { Font = FONT, Position = UDim2.fromScale(0.3, 0.08), Size = UDim2.fromScale(0.36, 0.5) })
	self.hLevel = text(top, { Position = UDim2.fromScale(0.3, 0.58), Size = UDim2.fromScale(0.36, 0.34), TextColor3 = Color3.fromHex("BFD0F0") })
	self.hGifts = text(top, { Font = FONT, Position = UDim2.fromScale(0.68, 0.08), Size = UDim2.fromScale(0.3, 0.84), TextColor3 = Color3.fromHex("FFB3BE") })
	self.hCombo = text(hud, { Font = FONT, TextColor3 = P.Star, AnchorPoint = Vector2.new(0.5, 0), Position = UDim2.new(0.5, 0, 0, 78), Size = UDim2.new(0, 260, 0, 34), TextTransparency = 1, TextStrokeTransparency = 0.4 })

	-- radar: arrow towards the nearest gift
	local radar = new("Frame", { AnchorPoint = Vector2.new(0.5, 1), Position = UDim2.new(0.5, 0, 1, -18), Size = UDim2.new(0, 220, 0, 74), BackgroundColor3 = P.Night, BackgroundTransparency = 0.3 }, hud)
	corner(radar, 16)
	stroke(radar, P.Clock, 2)
	self.arrow = text(radar, { Text = "▲", Font = BOLD, TextColor3 = P.Star, Position = UDim2.new(0, 8, 0, 8), Size = UDim2.new(0, 58, 0, 58) })
	self.radarText = text(radar, { Position = UDim2.new(0, 70, 0, 10), Size = UDim2.new(1, -78, 1, -20), TextXAlignment = Enum.TextXAlignment.Left, TextWrapped = true })
	self.radar = radar

	-- stamina bar
	local bar = new("Frame", { AnchorPoint = Vector2.new(0.5, 1), Position = UDim2.new(0.5, 0, 1, -98), Size = UDim2.new(0, 180, 0, 8), BackgroundColor3 = P.Night, BackgroundTransparency = 0.3 }, hud)
	corner(bar, 4)
	self.stamina = new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = P.Clock }, bar)
	corner(self.stamina, 4)

	-- pause / menu button
	self.pauseBtn = new("TextButton", {
		AnchorPoint = Vector2.new(1, 0), Position = UDim2.new(1, -12, 0, 82), Size = UDim2.new(0, 96, 0, 40),
		BackgroundColor3 = P.Navy, Text = "Pause", Font = FONT, TextScaled = true, TextColor3 = Color3.new(1, 1, 1),
	}, hud)
	corner(self.pauseBtn, 12)
	stroke(self.pauseBtn, P.Gold, 2)

	-- toast and countdown
	self.toastLabel = text(gui, { Font = FONT, AnchorPoint = Vector2.new(0.5, 0.5), Position = UDim2.fromScale(0.5, 0.3), Size = UDim2.new(0.8, 0, 0, 44), TextTransparency = 1, TextStrokeTransparency = 1, TextColor3 = Color3.new(1, 1, 1) })
	self.big = text(gui, { Font = FONT, AnchorPoint = Vector2.new(0.5, 0.5), Position = UDim2.fromScale(0.5, 0.45), Size = UDim2.new(0, 300, 0, 160), TextColor3 = P.Star, TextStrokeTransparency = 0.2, Visible = false })

	-- loading screen
	self.loadingFrame = new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = P.Night, Visible = false, ZIndex = 20 }, gui)
	self.loadingText = text(self.loadingFrame, { Font = FONT, AnchorPoint = Vector2.new(0.5, 0.5), Position = UDim2.fromScale(0.5, 0.5), Size = UDim2.new(0.8, 0, 0, 46), TextColor3 = P.Star, ZIndex = 21 })
	self.loadingDots = text(self.loadingFrame, { AnchorPoint = Vector2.new(0.5, 0.5), Position = UDim2.new(0.5, 0, 0.5, 46), Size = UDim2.new(0, 200, 0, 30), ZIndex = 21, Text = "" })
	return self
end

function UI:play(name)
	if self.sounds and self.sounds[name] then
		self.sounds[name]:Play()
	end
end

function UI:loading(msg)
	self.loadingFrame.Visible = msg ~= nil
	if msg then
		self.loadingText.Text = msg
		local id = {}
		self.loadingId = id
		task.spawn(function()
			local n = 0
			while self.loadingId == id and self.loadingFrame.Visible do
				n = n % 3 + 1
				self.loadingDots.Text = string.rep("*  ", n)
				task.wait(0.35)
			end
		end)
	end
end

-- Panel: title, sub, rows = { {left, right, color?} } or nil, buttons = { {text, fn, color?} }, note
function UI:show(title, sub, rows, buttons, note)
	self.dim.Visible = true
	self.title.Text = title or ""
	self.sub.Text = sub or ""
	self.sub.Visible = sub ~= nil and sub ~= ""
	for _, c in ipairs(self.list:GetChildren()) do
		if c:IsA("GuiObject") then c:Destroy() end
	end
	self.list.Visible = rows ~= nil and #rows > 0
	if rows then
		for i, r in ipairs(rows) do
			local row = new("Frame", { Size = UDim2.new(1, 0, 0, 28), BackgroundTransparency = 1, LayoutOrder = i }, self.list)
			text(row, { Text = r[1], Size = UDim2.fromScale(0.68, 1), TextXAlignment = Enum.TextXAlignment.Left, TextColor3 = r[3] or Color3.new(1, 1, 1), Font = BOLD })
			text(row, { Text = r[2] or "", Position = UDim2.fromScale(0.68, 0), Size = UDim2.fromScale(0.32, 1), TextXAlignment = Enum.TextXAlignment.Right, TextColor3 = r[3] or P.Star, Font = FONT })
		end
	end
	for _, c in ipairs(self.buttons:GetChildren()) do
		if c:IsA("GuiObject") then c:Destroy() end
	end
	for i, b in ipairs(buttons or {}) do
		local btn = new("TextButton", {
			BackgroundColor3 = b[3] or P.GiftRed, Text = b[1], Font = FONT, TextScaled = true,
			TextColor3 = Color3.new(1, 1, 1), LayoutOrder = i, AutoButtonColor = true,
		}, self.buttons)
		corner(btn, 14)
		stroke(btn, Color3.new(1, 1, 1), 1.5).Transparency = 0.6
		new("UIPadding", { PaddingTop = UDim.new(0, 8), PaddingBottom = UDim.new(0, 8), PaddingLeft = UDim.new(0, 8), PaddingRight = UDim.new(0, 8) }, btn)
		if b[4] then
			btn.AutoButtonColor = false
			btn.BackgroundColor3 = Color3.fromHex("39456A")
			btn.TextColor3 = Color3.fromHex("8C98B8")
		end
		btn.Activated:Connect(function()
			if b[4] then return end
			self:play("click")
			b[2]()
		end)
	end
	self.note.Text = note or ""
	self.note.Visible = note ~= nil and note ~= ""
	self.panel.Size = UDim2.fromScale(0.9, 0.86)
	self.panel.Position = UDim2.fromScale(0.5, 0.53)
	TweenService:Create(self.panel, TweenInfo.new(0.25, Enum.EasingStyle.Back, Enum.EasingDirection.Out), { Position = UDim2.fromScale(0.5, 0.5) }):Play()
end

function UI:hide()
	self.dim.Visible = false
end

function UI:showHud(on)
	self.hud.Visible = on
end

function UI:setHud(t)
	if t.time then
		local s = math.max(0, math.ceil(t.time))
		self.hTime.Text = string.format("%d:%02d", math.floor(s / 60), s % 60)
		self.hTime.TextColor3 = s <= 10 and P.GiftRed or P.Star
	end
	if t.score then
		local s = tostring(math.floor(t.score))
		local formatted = s:reverse():gsub("(%d%d%d)", "%1,"):reverse():gsub("^,", "")
		self.hScore.Text = formatted
	end
	if t.level then self.hLevel.Text = t.level end
	if t.gifts then self.hGifts.Text = t.gifts end
	if t.stamina then
		self.stamina.Size = UDim2.fromScale(math.clamp(t.stamina, 0, 1), 1)
		self.stamina.BackgroundColor3 = t.stamina < 0.2 and P.GiftRed or P.Clock
	end
end

function UI:combo(n)
	self.hCombo.Text = n > 1 and ("Combo x" .. n .. "!") or ""
	self.hCombo.TextTransparency = 0
	self.hCombo.TextStrokeTransparency = 0.4
	TweenService:Create(self.hCombo, TweenInfo.new(1.2, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0, false, 0.6), { TextTransparency = 1, TextStrokeTransparency = 1 }):Play()
end

-- angle in degrees (0 = straight ahead, clockwise), text under it
function UI:setRadar(angleDeg, msg)
	self.arrow.Visible = angleDeg ~= nil
	if angleDeg then self.arrow.Rotation = angleDeg end
	self.radarText.Text = msg or ""
end

function UI:toast(msg, color)
	self.toastLabel.Text = msg
	self.toastLabel.TextColor3 = color or Color3.new(1, 1, 1)
	self.toastLabel.TextTransparency = 0
	self.toastLabel.TextStrokeTransparency = 0.3
	TweenService:Create(self.toastLabel, TweenInfo.new(0.8, Enum.EasingStyle.Quad, Enum.EasingDirection.In, 0, false, 2), { TextTransparency = 1, TextStrokeTransparency = 1 }):Play()
end

function UI:bigText(msg)
	self.big.Visible = msg ~= nil
	if msg then
		self.big.Text = msg
		self.big.Size = UDim2.new(0, 420, 0, 220)
		TweenService:Create(self.big, TweenInfo.new(0.35, Enum.EasingStyle.Back, Enum.EasingDirection.Out), { Size = UDim2.new(0, 300, 0, 160) }):Play()
	end
end

return UI

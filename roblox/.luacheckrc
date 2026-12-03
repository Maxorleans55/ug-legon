-- luacheck settings for Roblox Luau written in Lua 5.1-compatible syntax
std = "lua51"
max_line_length = false
read_globals = {
	"game", "workspace", "script", "plugin", "task", "typeof", "tick", "warn", "wait", "delay", "spawn",
	"Instance", "Vector3", "Vector2", "CFrame", "Color3", "UDim", "UDim2", "Enum", "Region3", "Ray",
	"RaycastParams", "OverlapParams", "TweenInfo", "NumberSequence", "NumberSequenceKeypoint",
	"ColorSequence", "ColorSequenceKeypoint", "NumberRange", "BrickColor", "Rect", "PhysicalProperties",
	math = { fields = { "clamp", "sign", "round", "noise" } },
	table = { fields = { "find", "clear", "create", "freeze" } },
	string = { fields = { "split" } },
}

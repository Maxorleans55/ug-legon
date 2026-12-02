-- Writes what the Roblox build scripts made (parts, terrain fills, signs, moving models, pickups)
-- to JSON, so the world can be previewed in a web browser. Used by run.lua when GH_EXPORT is set.
local E = {}

local SHAPES = { Block = 0, Ball = 1, Cylinder = 2 }

local function r3(v) return math.floor(v * 1000 + 0.5) / 1000 end
local function r1(v) return math.floor(v * 10 + 0.5) / 10 end

local function hex(c)
	local function b(x) return math.max(0, math.min(255, math.floor(x * 255 + 0.5))) end
	return string.format("%02x%02x%02x", b(c.R), b(c.G), b(c.B))
end

-- rotation matrix (columns r, u, b) -> quaternion x, y, z, w
local function quat(cf)
	local m00, m01, m02 = cf.r.X, cf.u.X, cf.b.X
	local m10, m11, m12 = cf.r.Y, cf.u.Y, cf.b.Y
	local m20, m21, m22 = cf.r.Z, cf.u.Z, cf.b.Z
	local tr = m00 + m11 + m22
	local x, y, z, w
	if tr > 0 then
		local s = math.sqrt(tr + 1) * 2
		w = 0.25 * s; x = (m21 - m12) / s; y = (m02 - m20) / s; z = (m10 - m01) / s
	elseif m00 > m11 and m00 > m22 then
		local s = math.sqrt(1 + m00 - m11 - m22) * 2
		w = (m21 - m12) / s; x = 0.25 * s; y = (m01 + m10) / s; z = (m02 + m20) / s
	elseif m11 > m22 then
		local s = math.sqrt(1 + m11 - m00 - m22) * 2
		w = (m02 - m20) / s; x = (m01 + m10) / s; y = 0.25 * s; z = (m12 + m21) / s
	else
		local s = math.sqrt(1 + m22 - m00 - m11) * 2
		w = (m10 - m01) / s; x = (m02 + m20) / s; y = (m12 + m21) / s; z = 0.25 * s
	end
	return x, y, z, w
end

local function json(v)
	local t = type(v)
	if t == "number" then
		if v == math.floor(v) and math.abs(v) < 1e15 then return string.format("%d", v) end
		return (string.format("%.3f", v):gsub("0+$", ""):gsub("%.$", ""))
	elseif t == "string" then
		return '"' .. v:gsub('[%c"\\]', function(c) return string.format("\\u%04x", c:byte()) end) .. '"'
	elseif t == "boolean" then
		return tostring(v)
	elseif t == "table" then
		if #v > 0 or next(v) == nil then
			local out = {}
			for i = 1, #v do out[i] = json(v[i]) end
			return "[" .. table.concat(out, ",") .. "]"
		end
		local out = {}
		for k, x in pairs(v) do out[#out + 1] = json(tostring(k)) .. ":" .. json(x) end
		table.sort(out)
		return "{" .. table.concat(out, ",") .. "}"
	end
	return "null"
end
E.json = json

local function matName(m)
	return tostring(m):gsub("^Enum%.Material%.", "")
end

-- one part: [shape, x, y, z, sx, sy, sz, qx, qy, qz, qw, colour, material, transparency, group]
function E.part(p, group)
	local cf = p.CFrame
	local shape = p.ClassName == "WedgePart" and 3 or (SHAPES[(tostring(p._props.Shape or "Enum.PartType.Block"):gsub("^Enum%.PartType%.", ""))] or 0)
	local x, y, z, w = quat(cf)
	return { shape, r1(cf.p.X), r1(cf.p.Y), r1(cf.p.Z), r1(p.Size.X), r1(p.Size.Y), r1(p.Size.Z),
		r3(x), r3(y), r3(z), r3(w), hex(p.Color or Color3.new(0.6, 0.6, 0.6)), matName(p.Material), r3(p.Transparency or 0), group or 0 }
end

local function textOf(gui)
	for _, c in ipairs(gui:GetChildren()) do
		if c.ClassName == "TextLabel" then return c.Text, c end
	end
end

-- a world folder: parts, signs, moving groups
function E.world(root)
	local parts, signs, groups = {}, {}, {}
	local groupOf = {}
	for _, d in ipairs(root:GetDescendants()) do
		if d.ClassName == "Model" and (d:GetAttribute("SpinAxis") or d:GetAttribute("WalkRadius")) then
			local g = { id = #groups + 1 }
			if d:GetAttribute("SpinAxis") then
				local pp = d.PrimaryPart
				g.kind = "spin"
				g.axis = d:GetAttribute("SpinAxis")
				local look = pp.CFrame.LookVector
				g.look = { r3(look.X), r3(look.Y), r3(look.Z) }
				g.pivot = { r1(pp.Position.X), r1(pp.Position.Y), r1(pp.Position.Z) }
				g.speed = d:GetAttribute("SpinSpeed")
			else
				g.kind = "walk"
				g.radius = d:GetAttribute("WalkRadius")
				g.speed = d:GetAttribute("WalkSpeed")
				g.phase = r3(d:GetAttribute("WalkPhase"))
				local pv = d:GetPivot()
				g.pivot = { r1(pv.p.X), r1(pv.p.Y), r1(pv.p.Z) }
				local qx, qy, qz, qw = quat(pv)
				g.q = { r3(qx), r3(qy), r3(qz), r3(qw) }
			end
			groups[#groups + 1] = g
			for _, p in ipairs(d:GetDescendants()) do
				if p:IsA("BasePart") then groupOf[p] = g.id end
			end
		end
	end
	for _, d in ipairs(root:GetDescendants()) do
		if d:IsA("BasePart") and d.Transparency < 1 then
			parts[#parts + 1] = E.part(d, groupOf[d])
		end
		if d.ClassName == "BillboardGui" or d.ClassName == "SurfaceGui" then
			local txt, label = textOf(d)
			local p = d.Parent
			if txt and p then
				local face = nil
				if d.ClassName == "SurfaceGui" then
					local n = tostring(d.Face):gsub("^Enum%.NormalId%.", "")
					local cf = p.CFrame
					local dir = ({ Front = -cf.b, Back = cf.b, Left = -cf.r, Right = cf.r, Top = cf.u, Bottom = -cf.u })[n]
					local depth = (n == "Left" or n == "Right") and p.Size.X or ((n == "Top" or n == "Bottom") and p.Size.Y or p.Size.Z)
					face = { r3(dir.X), r3(dir.Y), r3(dir.Z), r1(p.Size.X), r1(p.Size.Y), r1(depth) }
				end
				signs[#signs + 1] = {
					text = txt, x = r1(p.Position.X), y = r1(p.Position.Y), z = r1(p.Position.Z),
					big = d.ClassName == "SurfaceGui" or (d.MaxDistance and d.MaxDistance > 1000) or false,
					bg = label.BackgroundColor3 and hex(label.BackgroundColor3) or "173a8a",
					fg = label.TextColor3 and hex(label.TextColor3) or "ffffff",
					face = face,
				}
			end
		end
	end
	return { parts = parts, signs = signs, groups = groups }
end

function E.write(path, data)
	local f = assert(io.open(path, "w"))
	f:write(json(data))
	f:close()
	print("       wrote " .. path)
end

return E

-- Gift Hunt - small helpers that create anchored parts (used by the server world builders and the client).
local Build = {}

local function make(className, parent, cf, size, color, material, collide)
	local p = Instance.new(className)
	p.Anchored = true
	p.Size = size
	p.CFrame = cf
	p.Color = color
	p.Material = material or Enum.Material.SmoothPlastic
	p.CanCollide = collide ~= false
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	if not p.CanCollide then
		p.CanQuery = false
		p.CanTouch = false
	end
	p.Parent = parent
	return p
end
Build.make = make

-- Box by centre
function Build.box(parent, cf, size, color, material, collide)
	if typeof(cf) == "Vector3" then cf = CFrame.new(cf) end
	return make("Part", parent, cf, size, color, material, collide)
end

-- Upright cylinder standing on basePos (Roblox cylinders run along X, so turn them on their side)
function Build.cyl(parent, basePos, radius, height, color, material, collide)
	local p = make("Part", parent, CFrame.new(basePos + Vector3.new(0, height / 2, 0)) * CFrame.Angles(0, 0, math.pi / 2),
		Vector3.new(height, radius * 2, radius * 2), color, material, collide)
	p.Shape = Enum.PartType.Cylinder
	return p
end

function Build.ball(parent, center, radius, color, material, collide)
	local p = make("Part", parent, CFrame.new(center), Vector3.new(radius * 2, radius * 2, radius * 2), color, material, collide)
	p.Shape = Enum.PartType.Ball
	return p
end

function Build.wedge(parent, cf, size, color, material, collide)
	return make("WedgePart", parent, cf, size, color, material, collide)
end

-- A cone made of stacked, shrinking cylinders (a stylised fir or spire)
function Build.tiers(parent, base, radius, height, count, color, material, collide)
	local parts = {}
	for i = 0, count - 1 do
		local t = i / count
		local h = height / count
		parts[#parts + 1] = Build.cyl(parent, base + Vector3.new(0, t * height, 0), math.max(radius * (1 - t), radius * 0.08), h * 1.02, color, material, collide and i == 0)
	end
	return parts
end

-- Gable roof on top of a box: ridge runs along the box's local Z, slopes face +-X.
-- (A WedgePart is full height at its back, +Z, and slopes down to its front, -Z.)
function Build.gable(parent, boxCF, w, d, h, roofH, color, material)
	local half = (w + 0.8) / 2
	local a = Build.wedge(parent, boxCF * CFrame.new(-half / 2, h / 2 + roofH / 2, 0) * CFrame.Angles(0, math.pi / 2, 0),
		Vector3.new(d + 0.8, roofH, half), color, material, false)
	local b = Build.wedge(parent, boxCF * CFrame.new(half / 2, h / 2 + roofH / 2, 0) * CFrame.Angles(0, -math.pi / 2, 0),
		Vector3.new(d + 0.8, roofH, half), color, material, false)
	return a, b
end

-- Any 3D triangle as two thin wedges (the well-known EgoMoose method)
function Build.triangle(parent, a, b, c, color, material, thickness)
	thickness = thickness or 0.4
	local ab, ac, bc = b - a, c - a, c - b
	local abd, acd, bcd = ab:Dot(ab), ac:Dot(ac), bc:Dot(bc)
	if abd > acd and abd > bcd then
		c, a = a, c
	elseif acd > bcd and acd > abd then
		a, b = b, a
	end
	ab, ac, bc = b - a, c - a, c - b
	if ab.Magnitude < 0.05 or ac.Magnitude < 0.05 or bc.Magnitude < 0.05 then return end
	local right = ac:Cross(ab).Unit
	local up = bc:Cross(right).Unit
	local back = bc.Unit
	local height = math.abs(ab:Dot(up))
	if height < 0.05 then return end
	local w1 = make("WedgePart", parent, CFrame.fromMatrix((a + b) / 2, right, up, back), Vector3.new(thickness, height, math.abs(ab:Dot(back))), color, material, false)
	local w2 = make("WedgePart", parent, CFrame.fromMatrix((a + c) / 2, -right, up, -back), Vector3.new(thickness, height, math.abs(ac:Dot(back))), color, material, false)
	return w1, w2
end

function Build.light(parent, pos, color, brightness, range)
	local p = make("Part", parent, CFrame.new(pos), Vector3.new(0.2, 0.2, 0.2), color, Enum.Material.SmoothPlastic, false)
	p.Transparency = 1
	local l = Instance.new("PointLight")
	l.Color = color
	l.Brightness = brightness
	l.Range = range
	l.Shadows = false
	l.Parent = p
	return p
end

-- Ear-clipping triangulation of a simple polygon given as { {x, z}, ... }. Returns index triples.
function Build.triangulate(pts)
	local n = #pts
	local res = {}
	if n < 3 then return res end
	local area = 0
	local j = n
	for i = 1, n do
		area = area + pts[j][1] * pts[i][2] - pts[i][1] * pts[j][2]
		j = i
	end
	local idx = {}
	if area > 0 then
		for i = 1, n do idx[#idx + 1] = i end
	else
		for i = n, 1, -1 do idx[#idx + 1] = i end
	end
	local function inTri(p, a, b, c)
		local d1 = (p[1] - b[1]) * (a[2] - b[2]) - (a[1] - b[1]) * (p[2] - b[2])
		local d2 = (p[1] - c[1]) * (b[2] - c[2]) - (b[1] - c[1]) * (p[2] - c[2])
		local d3 = (p[1] - a[1]) * (c[2] - a[2]) - (c[1] - a[1]) * (p[2] - a[2])
		local neg = d1 < 0 or d2 < 0 or d3 < 0
		local pos = d1 > 0 or d2 > 0 or d3 > 0
		return not (neg and pos)
	end
	local guard = 0
	while #idx > 3 and guard < 4000 do
		guard = guard + 1
		local clipped = false
		local m = #idx
		for i = 1, m do
			local ia, ib, ic = idx[(i - 2) % m + 1], idx[i], idx[i % m + 1]
			local A, B, C = pts[ia], pts[ib], pts[ic]
			if (B[1] - A[1]) * (C[2] - A[2]) - (B[2] - A[2]) * (C[1] - A[1]) > 0 then
				local inside = false
				for k = 1, m do
					local ip = idx[k]
					if ip ~= ia and ip ~= ib and ip ~= ic and inTri(pts[ip], A, B, C) then
						inside = true
						break
					end
				end
				if not inside then
					res[#res + 1] = { ia, ib, ic }
					table.remove(idx, i)
					clipped = true
					break
				end
			end
		end
		if not clipped then break end
	end
	if #idx == 3 then res[#res + 1] = { idx[1], idx[2], idx[3] } end
	return res
end

return Build

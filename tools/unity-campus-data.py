#!/usr/bin/env python3
"""Convert the campus map (ug-osm.json from OpenStreetMap) and the terrain tiles (terrain/*.png)
into one compact file for the Unity game: unity/Assets/GiftHunt/Resources/legon-campus.json

Everything is in metres, centred on the campus (x = east, z = south, like the web app).
Map data (c) OpenStreetMap contributors, ODbL. Terrain: AWS Terrain Tiles (Terrarium).

Usage: python3 tools/unity-campus-data.py [ug-osm.json] [terrain-dir] [output.json] [ug-osm-landmarks.json]

Every landmark records the OpenStreetMap feature it came from in "src". A landmark that cannot be found
is listed in "missing" instead of being placed by guesswork.
"""
import json, math, os, re, sys

ORIGIN = (5.6505, -0.1870)       # lat, lon (same as the web app)
MAX_RADIUS_M = 2400
LEVEL_M = 3.2
TERRAIN_STEP = 12.0               # metres between terrain samples
TERRAIN_EXAG = 1.3                # gentle exaggeration so Legon Hill reads

LANDMARKS = [
    ("balme", "Balme Library", "name", r"balme"),
    ("greathall", "The Great Hall", "name", r"great\s*hall"),
    ("icelake", "Legon Hall", "name", r"^legon\s+hall"),
    ("fairground", "Commonwealth Hall", "name", r"commonwealth|vandal\s*city"),
    ("workshop", "Akuafo Hall", "name", r"akuafo"),
    ("icecastle", "Volta Hall", "name", r"volta\s+hall"),
    ("skislope", "Mensah Sarbah Hall", "name", r"sarbah"),
    ("windmill", "Jean Nelson Aka Hall", "name", r"nelson\s*aka"),
    ("gingerbread", "Elizabeth Frances Sey Hall", "name", r"frances\s*sey|e\.?\s*f\.?\s*sey"),
    ("archway", "Main Gate", "name", r"main\s*gate|okponglo"),
    ("avenue", "University Avenue", "road", r"university\s+avenue|j\.?\s*b\.?\s*danquah"),
    ("square", "University Square", "name", r"university\s+square"),
    ("cafeteria", "Central Cafeteria", "name", r"central\s+cafeteria"),
    ("oval", "Athletic Oval", "oval", r"athletic|\boval\b"),
    ("market", "Night Market", "market", r"night\s*market"),
    ("stadium", "University of Ghana Sports Stadium", "stadium", r"stadium"),
    ("gardens", "Botanical Gardens", "name", r"botanical"),
    ("jqb", "Jones Quartey Building (JQB)", "name", r"quartey|\bjqb\b"),
]
DRIVE = {"trunk", "primary", "secondary", "tertiary", "unclassified", "residential", "service", "living_street"}

# Places that OpenStreetMap does not name, derived from published descriptions of the campus.
# Each one is marked "approx" with the reference it follows.
REF_MAIN_GATE = "UG: the main boulevard (J.B. Danquah Avenue) runs from the main gate; the gate is on the N4, opposite the Legon Police Station"
AVENUE_RX = re.compile(r"university\s+avenue|j\.?\s*b\.?\s*danquah", re.I)
N4_RX = re.compile(r"rawlings|liberation|dodowa", re.I)
REF_AVENUE = "UG profile: from the main gate, University Avenue extends to Commonwealth Hall on Legon Hill"
REF_SQUARE = "UG profile: mid-way along the avenue, the University Square is overlooked by the Balme Library"
AREA_KINDS = {"stadium", "track", "pitch", "park", "garden", "sports_centre"}
ROAD_W = {"trunk": 14, "primary": 12, "secondary": 10, "tertiary": 8, "unclassified": 7, "residential": 6, "service": 4.5,
          "living_street": 5, "pedestrian": 5, "footway": 2.2, "path": 1.8, "cycleway": 2, "steps": 2, "track": 3}

COS = math.cos(math.radians(ORIGIN[0]))


def project(lat, lon):
    return ((lon - ORIGIN[1]) * 111320 * COS, -(lat - ORIGIN[0]) * 110574)


def near(x, z):
    return math.hypot(x, z) <= MAX_RADIUS_M


def building_height(t):
    try:
        h = float(str(t.get("height", "")).replace("m", "").strip())
        if h > 1:
            return h
    except ValueError:
        pass
    try:
        lv = float(t.get("building:levels", ""))
        if lv > 0:
            return lv * LEVEL_M + 1
    except ValueError:
        pass
    b = t.get("building")
    if b in ("dormitory", "hotel", "apartments"):
        return 4 * LEVEL_M
    if b in ("university", "college", "school", "office", "hospital"):
        return 3 * LEVEL_M
    if b in ("church", "mosque", "chapel"):
        return 10
    if b in ("house", "hut", "shed", "garage", "kiosk", "roof"):
        return LEVEL_M
    return 2 * LEVEL_M


def rings(el):
    out = []

    def from_geom(g):
        if not g or len(g) < 4:
            return
        a, b = g[0], g[-1]
        if abs(a["lat"] - b["lat"]) > 1e-9 or abs(a["lon"] - b["lon"]) > 1e-9:
            return
        out.append([project(p["lat"], p["lon"]) for p in g[:-1]])

    if el.get("type") == "way":
        from_geom(el.get("geometry"))
    elif el.get("type") == "relation":
        for m in el.get("members", []):
            if m.get("role") == "outer":
                from_geom(m.get("geometry"))
    return out


def area(ring):
    a = 0
    for i in range(len(ring)):
        x1, z1 = ring[i - 1]
        x2, z2 = ring[i]
        a += (x1 + x2) * (z1 - z2)
    return abs(a / 2)


def centroid(ring):
    return (sum(p[0] for p in ring) / len(ring), sum(p[1] for p in ring) / len(ring))


# ---------------------------------------------------------------- terrain
def tile_xy(lat, lon, z):
    n = 2 ** z
    x = (lon + 180) / 360 * n
    r = math.radians(lat)
    y = (1 - math.log(math.tan(r) + 1 / math.cos(r)) / math.pi) / 2 * n
    return x, y


def load_terrain(tdir):
    idx = os.path.join(tdir, "index.json")
    if not os.path.exists(idx):
        return None, 15
    try:
        from PIL import Image
    except ImportError:
        print("Pillow not installed; terrain will be flat")
        return None, 15
    meta = json.load(open(idx))
    tiles = {}
    for t in meta.get("tiles", []):
        path = os.path.join(tdir, os.path.basename(t["file"]))
        if not os.path.exists(path):
            continue
        im = Image.open(path).convert("RGB")
        px = im.load()
        w, h = im.size
        arr = [[0.0] * w for _ in range(h)]
        for yy in range(h):
            row = arr[yy]
            for xx in range(w):
                r, g, b = px[xx, yy]
                row[xx] = r * 256 + g + b / 256 - 32768
        tiles[(t["x"], t["y"])] = (arr, w, h)
    return (tiles or None), meta.get("zoom", 15)


def metres_at(tiles, zoom, lat, lon):
    fx, fy = tile_xy(lat, lon, zoom)
    tx, ty = int(math.floor(fx)), int(math.floor(fy))
    t = tiles.get((tx, ty))
    if not t:
        return None
    arr, w, h = t
    px = min(w - 1.001, (fx - tx) * w)
    py = min(h - 1.001, (fy - ty) * h)
    ix, iy = int(px), int(py)
    ax, ay = px - ix, py - iy
    v = lambda a, b: arr[b][a]
    return (v(ix, iy) * (1 - ax) + v(ix + 1, iy) * ax) * (1 - ay) + (v(ix, iy + 1) * (1 - ax) + v(ix + 1, iy + 1) * ax) * ay


def feature_points(el):
    """Position and size of an OSM element: largest outer ring centroid, a node, or the middle of a line."""
    if el.get("type") == "node" and "lat" in el:
        x, z = project(el["lat"], el["lon"])
        return x, z, 0.0
    rs = rings(el)
    if rs:
        big = max(rs, key=area)
        c = centroid(big)
        return c[0], c[1], area(big)
    geom = el.get("geometry") or []
    if el.get("type") == "relation":
        geom = [p for m in el.get("members", []) for p in (m.get("geometry") or [])]
    pts = [project(p["lat"], p["lon"]) for p in geom if "lat" in p]
    if not pts:
        return None
    length = sum(math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]) for i in range(1, len(pts)))
    mid = pts[len(pts) // 2]
    return mid[0], mid[1], length


def find_landmarks(els, named):
    """Match every landmark to a real OpenStreetMap feature; return (landmarks, missing keys)."""
    annex = re.compile(r"annex|extension|block\s+[a-z]\b", re.I)
    found, missing = [], []
    for key, label, how, pattern in LANDMARKS:
        rx = re.compile(pattern, re.I)
        cands = []
        for el in els:
            t = el.get("tags") or {}
            name = t.get("name", "")
            if how == "road":
                ok = bool(t.get("highway")) and bool(rx.search(name))
            elif how == "oval":
                ok = t.get("leisure") == "track" or (bool(rx.search(name)) and bool(t.get("leisure") or t.get("landuse")))
            elif how == "stadium":
                ok = t.get("leisure") == "stadium" or (bool(rx.search(name)) and "accra sports" not in name.lower())
            elif how == "market":
                ok = bool(rx.search(name))
            else:
                ok = bool(name) and bool(rx.search(name)) and not t.get("highway")
            if not ok:
                continue
            fp = feature_points(el)
            if not fp or not near(fp[0], fp[1]):
                continue
            if how == "road":
                tier = 0
            elif t.get("building") or t.get("leisure") == "stadium" or t.get("leisure") == "track":
                tier = 0
            elif t.get("leisure") or t.get("landuse") or t.get("amenity"):
                tier = 1
            elif el.get("type") == "node":
                tier = 2
            else:
                tier = 3
            named_match = 0 if rx.search(name) else 1
            score = (1 if annex.search(name) else 0, named_match, tier, -fp[2])
            cands.append((score, fp, el, name))
        if cands:
            cands.sort(key=lambda c: c[0])
            _, fp, el, name = cands[0]
            found.append({"key": key, "label": label, "x": r1(fp[0]), "z": r1(fp[1]),
                          "src": f"osm:{el.get('type')}/{el.get('id')}" + (f" {name}" if name else "")})
        else:
            missing.append(key)
    return found, missing


def way_points(els, rx):
    pts = []
    for el in els:
        t = el.get("tags") or {}
        if el.get("type") == "way" and t.get("highway") and rx.search(t.get("name", "")) and el.get("geometry"):
            pts += [project(p["lat"], p["lon"]) for p in el["geometry"]]
    return pts


def gate_at_avenue_end(els):
    """The main gate: where the main boulevard (J.B. Danquah Avenue) meets the N4."""
    av, n4 = way_points(els, AVENUE_RX), way_points(els, N4_RX)
    if not av or not n4:
        return None
    d, x, z = min((math.hypot(ax - nx, az - nz), ax, az) for ax, az in av for nx, nz in n4)
    if d > 60:
        return None
    return {"key": "archway", "label": "Main Gate", "x": r1(x), "z": r1(z), "approx": True,
            "src": f"where J.B. Danquah Avenue meets the N4 ({d:.0f} m apart); {REF_MAIN_GATE}"}


def main_gate(els, jx, jz):
    """Where a campus road meets the N4 (mapped as a trunk road) nearest JQB; snapped to a mapped gate within 80 m."""
    trunk, local = set(), set()
    for el in els:
        t = el.get("tags") or {}
        hw = t.get("highway")
        if el.get("type") != "way" or hw not in DRIVE or not el.get("geometry"):
            continue
        keys = {(round(x, 1), round(z, 1)) for x, z in (project(p["lat"], p["lon"]) for p in el["geometry"])}
        (trunk if hw in ("trunk", "primary") and t.get("name") else local).update(keys)
    joins = trunk & local
    if not joins:
        return None
    jxz = min(joins, key=lambda k: (k[0] - jx) ** 2 + (k[1] - jz) ** 2)
    d = math.hypot(jxz[0] - jx, jxz[1] - jz)
    if d > 600:
        return None
    x, z, how = jxz[0], jxz[1], f"junction of a campus road with the N4 nearest JQB ({d:.0f} m)"
    for el in els:
        t = el.get("tags") or {}
        if el.get("type") == "node" and t.get("barrier") == "gate":
            gx, gz = project(el["lat"], el["lon"])
            if math.hypot(gx - jxz[0], gz - jxz[1]) < 80:
                x, z, how = gx, gz, f"osm:node/{el.get('id')} gate at the N4 junction nearest JQB ({d:.0f} m)"
                break
    return {"key": "archway", "label": "Main Gate", "x": r1(x), "z": r1(z), "approx": True, "src": f"{how}; {REF_MAIN_GATE}"}


def road_graph(els, prefer=None):
    """Graph of drivable roads; nodes are shared coordinates. Roads whose name matches prefer cost less."""
    adj = {}
    for el in els:
        t = el.get("tags") or {}
        if el.get("type") != "way" or t.get("highway") not in DRIVE or not el.get("geometry"):
            continue
        pts = [project(p["lat"], p["lon"]) for p in el["geometry"]]
        keys = [(round(x, 1), round(z, 1)) for x, z in pts]
        cost = 0.4 if prefer and prefer.search(t.get("name", "")) else 1.0
        for a, b in zip(keys, keys[1:]):
            d = math.hypot(a[0] - b[0], a[1] - b[1]) * cost
            adj.setdefault(a, []).append((b, d))
            adj.setdefault(b, []).append((a, d))
    return adj


def nearest_node(adj, x, z):
    return min(adj, key=lambda k: (k[0] - x) ** 2 + (k[1] - z) ** 2) if adj else None


def shortest_path(adj, a, b):
    import heapq
    dist, prev, heap = {a: 0.0}, {}, [(0.0, a)]
    while heap:
        d, u = heapq.heappop(heap)
        if u == b:
            break
        if d > dist.get(u, math.inf):
            continue
        for v, w in adj.get(u, []):
            nd = d + w
            if nd < dist.get(v, math.inf):
                dist[v], prev[v] = nd, u
                heapq.heappush(heap, (nd, v))
    if b not in dist:
        return []
    path = [b]
    while path[-1] != a:
        path.append(prev[path[-1]])
    return path[::-1]


def derive_unnamed(els, landmarks, missing):
    """Place the Main Gate, University Avenue and University Square from published descriptions."""
    by = {l["key"]: l for l in landmarks}
    route = []
    if "archway" in missing:
        g = gate_at_avenue_end(els)
        if not g and "jqb" in by:
            g = main_gate(els, by["jqb"]["x"], by["jqb"]["z"])
        if g:
            landmarks.append(g); missing.remove("archway"); by["archway"] = g
    adj = road_graph(els, AVENUE_RX)
    if "archway" in by and "fairground" in by and adj:
        a = nearest_node(adj, by["archway"]["x"], by["archway"]["z"])
        b = nearest_node(adj, by["fairground"]["x"], by["fairground"]["z"])
        route = shortest_path(adj, a, b)
    if route and "avenue" in missing:
        mid = route[len(route) // 2]
        length = sum(math.hypot(route[i][0] - route[i - 1][0], route[i][1] - route[i - 1][1]) for i in range(1, len(route)))
        landmarks.append({"key": "avenue", "label": "University Avenue", "x": r1(mid[0]), "z": r1(mid[1]), "approx": True,
                          "src": f"shortest drivable road Main Gate to Commonwealth Hall ({length:.0f} m); {REF_AVENUE}"})
        missing.remove("avenue")
    if route and "square" in missing and "balme" in by:
        bx, bz = by["balme"]["x"], by["balme"]["z"]
        sx, sz = min(route, key=lambda p: (p[0] - bx) ** 2 + (p[1] - bz) ** 2)
        landmarks.append({"key": "square", "label": "University Square", "x": r1((sx + bx) / 2), "z": r1((sz + bz) / 2), "approx": True,
                          "src": f"between Balme Library and the avenue; {REF_SQUARE}"})
        missing.remove("square")
    return route


def r1(v):
    return round(v, 1)


def main():
    src = sys.argv[1] if len(sys.argv) > 1 else "ug-osm.json"
    tdir = sys.argv[2] if len(sys.argv) > 2 else "terrain"
    out = sys.argv[3] if len(sys.argv) > 3 else "unity/Assets/GiftHunt/Resources/legon-campus.json"
    if not os.path.exists(src):
        print(f"{src} not found; nothing to convert")
        return 0
    els = json.load(open(src)).get("elements", [])
    extra = sys.argv[4] if len(sys.argv) > 4 else "ug-osm-landmarks.json"
    if os.path.exists(extra):
        seen = {(e.get("type"), e.get("id")) for e in els}
        more = [e for e in json.load(open(extra)).get("elements", []) if (e.get("type"), e.get("id")) not in seen]
        els = els + more
        print(f"Added {len(more)} elements from {extra}")

    buildings, named = [], []
    min_x = min_z = math.inf
    max_x = max_z = -math.inf
    for el in els:
        t = el.get("tags") or {}
        if not t.get("building") or t.get("building") in ("no", "construction"):
            continue
        h = building_height(t)
        for ring in rings(el):
            if len(ring) < 3 or area(ring) < 10:
                continue
            c = centroid(ring)
            if not near(*c):
                continue
            for x, z in ring:
                min_x, max_x, min_z, max_z = min(min_x, x), max(max_x, x), min(min_z, z), max(max_z, z)
            name = t.get("name", "")
            buildings.append({"n": name, "h": r1(h), "p": [r1(v) for xz in ring for v in xz]})
            if name:
                named.append({"name": name, "x": c[0], "z": c[1], "area": area(ring)})

    roads = []
    for el in els:
        t = el.get("tags") or {}
        if el.get("type") != "way" or not t.get("highway") or not el.get("geometry"):
            continue
        w = ROAD_W.get(t["highway"], 0)
        if not w:
            continue
        pts = [project(p["lat"], p["lon"]) for p in el["geometry"]]
        pts = [p for p in pts if near(*p)]
        if len(pts) < 2:
            continue
        road = {"w": w, "p": [r1(v) for xz in pts for v in xz]}
        if t.get("name"):
            road["n"] = t["name"]
        roads.append(road)

    trees = []
    for el in els:
        t = el.get("tags") or {}
        if el.get("type") == "node" and t.get("natural") == "tree":
            x, z = project(el["lat"], el["lon"])
            if near(x, z):
                trees += [r1(x), r1(z)]

    areas = []
    for el in els:
        t = el.get("tags") or {}
        kind = t.get("leisure") if t.get("leisure") in AREA_KINDS else ("market" if t.get("amenity") == "marketplace" else None)
        if not kind:
            continue
        for ring in rings(el):
            if len(ring) >= 3 and area(ring) >= 50 and near(*centroid(ring)):
                areas.append({"k": kind, "n": t.get("name", ""), "p": [r1(v) for xz in ring for v in xz]})

    landmarks, missing = find_landmarks(els, named)
    route = derive_unnamed(els, landmarks, missing)
    if not math.isfinite(min_x):
        min_x = min_z = -500
        max_x = max_z = 500
    pad = 150
    x0, z0 = min_x - pad, min_z - pad
    nx = int(math.ceil((max_x - min_x + 2 * pad) / TERRAIN_STEP)) + 1
    nz = int(math.ceil((max_z - min_z + 2 * pad) / TERRAIN_STEP)) + 1

    tiles, zoom = load_terrain(tdir)
    heights = [0.0] * (nx * nz)
    if tiles:
        raw = [None] * (nx * nz)
        for j in range(nz):
            for i in range(nx):
                x, z = x0 + i * TERRAIN_STEP, z0 + j * TERRAIN_STEP
                lat = ORIGIN[0] - z / 110574
                lon = ORIGIN[1] + x / (111320 * COS)
                raw[j * nx + i] = metres_at(tiles, zoom, lat, lon)
        have = [v for v in raw if v is not None]
        lo = min(have) if have else 0
        heights = [r1(((v if v is not None else lo) - lo) * TERRAIN_EXAG) for v in raw]

    data = {
        "attribution": "Map data (c) OpenStreetMap contributors, ODbL. Terrain: AWS Terrain Tiles.",
        "origin": {"lat": ORIGIN[0], "lon": ORIGIN[1]},
        "terrain": {"x0": r1(x0), "z0": r1(z0), "step": TERRAIN_STEP, "nx": nx, "nz": nz, "h": heights},
        "buildings": buildings,
        "roads": roads,
        "trees": trees,
        "landmarks": landmarks,
        "areas": areas,
        "avenue": [r1(v) for xz in route for v in xz],
        "missing": missing,
    }
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    with open(out, "w") as f:
        json.dump(data, f, separators=(",", ":"))
    print(f"Wrote {out}: {len(buildings)} buildings, {len(roads)} roads, {len(trees)//2} trees, "
          f"{len(landmarks)} landmarks, {len(areas)} areas, terrain {nx}x{nz}{' (flat)' if not tiles else ''}, {os.path.getsize(out)//1024} KB")
    if missing:
        print("Not found in OpenStreetMap: " + ", ".join(missing))
    return 0


if __name__ == "__main__":
    sys.exit(main())

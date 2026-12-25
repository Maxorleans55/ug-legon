"""Self-test for tools/unity-campus-data.py with a small made-up map: python3 tools/test/campus_fixture.py"""
import json, os, subprocess, sys, tempfile

LAT, LON = 5.6505, -0.1870


def sq(id_, dlat, dlon, size, tags):
    g = [(dlat, dlon), (dlat, dlon + size), (dlat + size, dlon + size), (dlat + size, dlon), (dlat, dlon)]
    return {"type": "way", "id": id_, "tags": tags, "geometry": [{"lat": LAT + a, "lon": LON + b} for a, b in g]}


def line(id_, pts, tags):
    return {"type": "way", "id": id_, "tags": tags, "geometry": [{"lat": LAT + a, "lon": LON + b} for a, b in pts]}


main = {"elements": [
    sq(1, 0.000, 0.000, 0.0006, {"building": "university", "name": "The Balme Library"}),
    sq(2, 0.000, 0.0010, 0.0002, {"building": "yes", "name": "Balme Library extension"}),
    line(3, [(0.0001, -0.002), (0.0001, 0.003)], {"highway": "service", "name": "Balme Library Road"}),
    sq(4, 0.002, 0.000, 0.0005, {"building": "yes", "name": "Great Hall"}),
    line(5, [(-0.0045, 0.0), (-0.004, 0.0), (-0.002, 0.0), (0.0, 0.0), (0.0012, 0.0)], {"highway": "primary", "name": "Dr. J.B. Danquah Avenue"}),
    line(16, [(-0.004, 0.0), (-0.004, 0.0008), (-0.002, 0.0008), (-0.002, 0.0)], {"highway": "residential", "name": "Short Cut"}),
    sq(9, -0.0049, 0.0003, 0.0002, {"building": "university", "name": "James Quartey Building, JQB"}),
    line(15, [(-0.0045, -0.002), (-0.0045, 0.0), (-0.0045, 0.002)], {"highway": "trunk", "name": "J.J. Rawlings Avenue"}),
    sq(13, 0.0014, -0.0002, 0.0004, {"building": "dormitory", "name": "Commonwealth Hall"}),
    sq(6, -0.003, 0.002, 0.0008, {"leisure": "track", "name": "Athletic Oval"}),
    sq(17, 0.008, 0.008, 0.0030, {"leisure": "track"}),
    sq(7, 0.006, 0.000, 0.0003, {"building": "dormitory", "name": "Akuafo Hall Annex A"}),
    line(8, [(0.007, -0.002), (0.007, 0.004)], {"highway": "residential", "name": "Akuafo Road"}),
]}
extra = {"elements": [
    sq(10, 0.004, 0.004, 0.0015, {"leisure": "stadium", "name": "University of Ghana Sports Stadium"}),
    sq(11, -0.005, -0.004, 0.0020, {"leisure": "garden", "name": "Legon Botanical Gardens"}),
    {"type": "node", "id": 12, "lat": LAT - 0.0045, "lon": LON, "tags": {"barrier": "gate"}},
    {"type": "node", "id": 14, "lat": LAT + 0.009, "lon": LON + 0.009, "tags": {"barrier": "gate"}},
    sq(1, 0.000, 0.000, 0.0006, {"building": "university", "name": "The Balme Library"}),
]}

with tempfile.TemporaryDirectory() as d:
    a, b, out = os.path.join(d, "a.json"), os.path.join(d, "b.json"), os.path.join(d, "out.json")
    json.dump(main, open(a, "w")); json.dump(extra, open(b, "w"))
    tool = os.path.join(os.path.dirname(__file__), "..", "unity-campus-data.py")
    r = subprocess.run([sys.executable, tool, a, os.path.join(d, "none"), out, b], capture_output=True, text=True)
    print(r.stdout.strip()); assert r.returncode == 0, r.stderr
    data = json.load(open(out))
    lm = {l["key"]: l for l in data["landmarks"]}
    checks = {
        "balme picks the main building, not the road or the annex": lm["balme"]["src"] == "osm:way/1 The Balme Library",
        "a hall is never matched to a road of the same name": lm["workshop"]["src"] == "osm:way/7 Akuafo Hall Annex A",
        "University Avenue is J.B. Danquah Avenue": "Danquah" in lm["avenue"]["src"] and not lm["avenue"].get("approx"),
        "avenue route follows the boulevard to Commonwealth Hall": len(data["avenue"]) == 10,
        "University Square placed next to Balme Library": lm["square"].get("approx") and abs(lm["square"]["x"] - lm["balme"]["x"]) < 60,
        "athletic oval prefers the named track over a bigger unnamed one": lm["oval"]["src"].startswith("osm:way/6"),
        "stadium found in the landmark file": lm["stadium"]["src"].startswith("osm:way/10"),
        "gardens found": lm["gardens"]["src"].startswith("osm:way/11"),
        "main gate is where the avenue meets the N4": "Danquah Avenue meets the N4" in lm["archway"]["src"] and lm["archway"]["z"] > 480,
        "duplicate element not added twice": sum(1 for x in data["buildings"] if x["n"] == "The Balme Library") == 1,
        "road names kept": any(r.get("n") == "Balme Library Road" for r in data["roads"]),
        "areas kept": {x["k"] for x in data["areas"]} >= {"track", "stadium", "garden"},
        "missing listed, not invented": "market" in data["missing"] and "market" not in lm and "cafeteria" in data["missing"],
    }
    bad = [k for k, ok in checks.items() if not ok]
    for k, ok in checks.items():
        print(("PASS " if ok else "FAIL ") + k)
    sys.exit(1 if bad else 0)

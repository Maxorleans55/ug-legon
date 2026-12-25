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
    line(5, [(-0.004, 0.0), (-0.002, 0.0), (0.0, 0.0)], {"highway": "primary", "name": "University Avenue"}),
    sq(6, -0.003, 0.002, 0.0008, {"leisure": "track", "name": "Athletics track"}),
]}
extra = {"elements": [
    sq(10, 0.004, 0.004, 0.0015, {"leisure": "stadium", "name": "University of Ghana Sports Stadium"}),
    sq(11, -0.005, -0.004, 0.0020, {"leisure": "garden", "name": "Legon Botanical Gardens"}),
    {"type": "node", "id": 12, "lat": LAT - 0.006, "lon": LON, "tags": {"barrier": "gate", "name": "University of Ghana Main Gate"}},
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
        "University Avenue found as a road": lm["avenue"]["src"].startswith("osm:way/5"),
        "athletic oval found from leisure=track": lm["oval"]["src"].startswith("osm:way/6"),
        "stadium found in the landmark file": lm["stadium"]["src"].startswith("osm:way/10"),
        "gardens found": lm["gardens"]["src"].startswith("osm:way/11"),
        "main gate found from the gate node": lm["archway"]["src"].startswith("osm:node/12"),
        "duplicate element not added twice": sum(1 for x in data["buildings"] if x["n"] == "The Balme Library") == 1,
        "road names kept": any(r.get("n") == "University Avenue" for r in data["roads"]),
        "areas kept": {x["k"] for x in data["areas"]} >= {"track", "stadium", "garden"},
        "missing listed, not invented": "market" in data["missing"] and "market" not in lm and "fairground" in data["missing"],
    }
    bad = [k for k, ok in checks.items() if not ok]
    for k, ok in checks.items():
        print(("PASS " if ok else "FAIL ") + k)
    sys.exit(1 if bad else 0)

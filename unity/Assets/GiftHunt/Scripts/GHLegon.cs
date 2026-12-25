// Gift Hunt - the real University of Ghana (Legon) campus, built from OpenStreetMap data
// converted by tools/unity-campus-data.py into Resources/legon-campus.json.
// Map data (c) OpenStreetMap contributors, ODbL. Terrain: AWS Terrain Tiles.
// Unity axes: x = east, z = north (the converter's z points south, so it is flipped here).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    [Serializable] public class CampusTerrain { public float x0, z0, step; public int nx, nz; public float[] h; }
    [Serializable] public class CampusBuilding { public string n; public float h; public float[] p; }
    [Serializable] public class CampusRoad { public float w; public string n; public float[] p; }
    [Serializable] public class CampusLandmark { public string key, label, src; public float x, z; public bool approx; }
    [Serializable] public class CampusArea { public string k, n; public float[] p; }
    [Serializable]
    public class CampusData
    {
        public string attribution;
        public CampusTerrain terrain;
        public CampusBuilding[] buildings;
        public CampusRoad[] roads;
        public float[] trees;
        public CampusLandmark[] landmarks;
        public CampusArea[] areas;
        public float[] avenue;
        public string[] missing;
    }

    public class GHLegon
    {
        public Transform Root;
        public CampusData Data;
        public readonly Dictionary<string, Vector3> Landmarks = new Dictionary<string, Vector3>();
        public readonly Dictionary<string, string> LandmarkNames = new Dictionary<string, string>();
        public readonly HashSet<string> Approximate = new HashSet<string>();
        public int BuildingCount;
        readonly List<Transform> labels = new List<Transform>();
        readonly List<Vector2[]> rings = new List<Vector2[]>();
        readonly Dictionary<long, List<int>> ringGrid = new Dictionary<long, List<int>>();
        const float Cell = 40f;
        readonly System.Random rnd = new System.Random(5650);

        public static CampusData Load()
        {
            var ta = Resources.Load<TextAsset>("legon-campus");
            if (ta == null) return null;
            try
            {
                var d = JsonUtility.FromJson<CampusData>(ta.text);
                return d != null && d.buildings != null && d.buildings.Length > 0 ? d : null;
            }
            catch (Exception) { return null; }
        }

        public float HeightAt(float x, float zUnity)
        {
            var t = Data != null ? Data.terrain : null;
            if (t == null || t.h == null || t.h.Length < t.nx * t.nz || t.nx < 2) return 0f;
            float fx = Mathf.Clamp((x - t.x0) / t.step, 0f, t.nx - 1.001f);
            float fz = Mathf.Clamp((-zUnity - t.z0) / t.step, 0f, t.nz - 1.001f);
            int i = (int)fx, j = (int)fz;
            float ax = fx - i, az = fz - j;
            float a = t.h[j * t.nx + i], b = t.h[j * t.nx + i + 1], c = t.h[(j + 1) * t.nx + i], d = t.h[(j + 1) * t.nx + i + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, ax), Mathf.Lerp(c, d, ax), az);
        }

        public bool InsideBuilding(float x, float z)
        {
            List<int> list;
            if (!ringGrid.TryGetValue(Key(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out list)) return false;
            foreach (int k in list) if (Inside(rings[k], x, z)) return true;
            return false;
        }

        static long Key(int gx, int gz) { return ((long)gx << 32) ^ (uint)gz; }

        static bool Inside(Vector2[] r, float x, float z)
        {
            bool c = false;
            for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
                if ((r[i].y > z) != (r[j].y > z) && x < (r[j].x - r[i].x) * (z - r[i].y) / (r[j].y - r[i].y) + r[i].x) c = !c;
            return c;
        }

        public void Build(CampusData data)
        {
            Data = data;
            Root = new GameObject("Real Legon").transform;
            Terrain();
            Areas();
            Buildings();
            Roads();
            Trees();
            Labels();
            new GHLegonXmas(this).Build();
        }

        void Terrain()
        {
            var t = Data.terrain;
            var batch = new GHMeshBatch("Ground", Root, GHMat.Lit(new Color(0.42f, 0.62f, 0.3f), 0.05f), true);
            int stride = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(t.nx, t.nz) / 220f));
            for (int j = 0; j + stride < t.nz; j += stride)
                for (int i = 0; i + stride < t.nx; i += stride)
                {
                    Vector3 a = TV(i, j), b = TV(i + stride, j), c = TV(i + stride, j + stride), d = TV(i, j + stride);
                    Up(batch, a, b, c); Up(batch, a, c, d);
                }
            batch.Flush();
        }

        Vector3 TV(int i, int j)
        {
            var t = Data.terrain;
            i = Mathf.Min(i, t.nx - 1); j = Mathf.Min(j, t.nz - 1);
            float h = t.h != null && t.h.Length == t.nx * t.nz ? t.h[j * t.nx + i] : 0f;
            return new Vector3(t.x0 + i * t.step, h, -(t.z0 + j * t.step));
        }

        // Adds a triangle wound so it faces up
        static void Up(GHMeshBatch b, Vector3 a, Vector3 c1, Vector3 c2)
        {
            if (Vector3.Cross(c1 - a, c2 - a).y >= 0f) b.Tri(a, c1, c2, Color.white); else b.Tri(a, c2, c1, Color.white);
        }

        // Sports fields, the oval track, parks and the market, drawn just above the ground from their OpenStreetMap outlines
        void Areas()
        {
            if (Data.areas == null) return;
            var order = new[] { "park", "market", "stadium", "track", "pitch" };
            for (int o = 0; o < order.Length; o++)
            {
                string kind = order[o];
                var batch = new GHMeshBatch("Area " + kind, Root, GHMat.Lit(AreaColor(kind), kind == "track" ? 0.05f : 0.08f), false);
                float lift = 0.05f + o * 0.03f;
                foreach (var a in Data.areas)
                {
                    if (a.k != kind || a.p == null || a.p.Length < 6) continue;
                    int n = a.p.Length / 2;
                    var ring = new List<Vector2>(n);
                    for (int i = 0; i < n; i++) ring.Add(new Vector2(a.p[i * 2], -a.p[i * 2 + 1]));
                    if (ring.Count > 3 && (ring[0] - ring[ring.Count - 1]).sqrMagnitude < 0.01f) ring.RemoveAt(ring.Count - 1);
                    var tris = GHMesh.Triangulate(ring);
                    for (int k = 0; k + 2 < tris.Count; k += 3)
                        Up(batch, G(ring[tris[k]], lift), G(ring[tris[k + 1]], lift), G(ring[tris[k + 2]], lift));
                }
                batch.Flush();
            }
        }

        static Color AreaColor(string kind)
        {
            switch (kind)
            {
                case "pitch": return new Color(0.27f, 0.6f, 0.26f);
                case "track": return new Color(0.68f, 0.31f, 0.24f);
                case "stadium": return new Color(0.6f, 0.58f, 0.55f);
                case "market": return new Color(0.74f, 0.63f, 0.47f);
                default: return new Color(0.3f, 0.52f, 0.27f);
            }
        }

        void Buildings()
        {
            var walls = new GHMeshBatch("Buildings", Root, GHMat.Lit(new Color(0.95f, 0.93f, 0.87f), 0.1f), true);
            var landmarkWalls = new GHMeshBatch("Landmarks", Root, GHMat.Lit(new Color(1f, 0.92f, 0.72f), 0.15f), true);
            var roofs = new GHMeshBatch("Roofs", Root, GHMat.Lit(new Color(0.72f, 0.36f, 0.24f), 0.1f), false);
            var landmarkNames = new HashSet<string>();
            if (Data.landmarks != null) foreach (var l in Data.landmarks) landmarkNames.Add(l.label);
            foreach (var b in Data.buildings)
            {
                if (b.p == null || b.p.Length < 6) continue;
                int n = b.p.Length / 2;
                var ring = new Vector2[n];
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    ring[i] = new Vector2(b.p[i * 2], -b.p[i * 2 + 1]);
                    float h = HeightAt(ring[i].x, ring[i].y);
                    lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                }
                float y0 = lo - 0.4f, y1 = hi + Mathf.Max(3f, b.h);
                bool lm = !string.IsNullOrEmpty(b.n) && IsLandmarkName(b.n);
                Extrude(lm ? landmarkWalls : walls, roofs, ring, y0, y1);
                int idx = rings.Count;
                rings.Add(ring);
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var p in ring) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y); }
                for (int gx = Mathf.FloorToInt(minX / Cell); gx <= Mathf.FloorToInt(maxX / Cell); gx++)
                    for (int gz = Mathf.FloorToInt(minZ / Cell); gz <= Mathf.FloorToInt(maxZ / Cell); gz++)
                    {
                        List<int> list;
                        long k = Key(gx, gz);
                        if (!ringGrid.TryGetValue(k, out list)) { list = new List<int>(); ringGrid[k] = list; }
                        list.Add(idx);
                    }
            }
            walls.Flush(); landmarkWalls.Flush(); roofs.Flush();
            BuildingCount = rings.Count;
        }

        bool IsLandmarkName(string name)
        {
            string s = name.ToLowerInvariant();
            return s.Contains("balme") || s.Contains("great hall") || s.Contains("commonwealth") || s.Contains("akuafo") ||
                   s.Contains("legon hall") || s.Contains("volta hall") || s.Contains("sarbah") || s.Contains("nelson") || s.Contains("sey hall");
        }

        static void Extrude(GHMeshBatch walls, GHMeshBatch roofs, Vector2[] ring, float y0, float y1)
        {
            int n = ring.Length;
            float area = 0f;
            for (int i = 0, j = n - 1; i < n; j = i++) area += ring[j].x * ring[i].y - ring[i].x * ring[j].y;
            for (int i = 0; i < n; i++)
            {
                var p = ring[i]; var q = ring[(i + 1) % n];
                Vector3 a = new Vector3(p.x, y0, p.y), b = new Vector3(p.x, y1, p.y), c = new Vector3(q.x, y1, q.y), d = new Vector3(q.x, y0, q.y);
                var e = q - p;
                var outward = area > 0f ? new Vector3(e.y, 0f, -e.x) : new Vector3(-e.y, 0f, e.x);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) walls.Quad(a, b, c, d, Color.white);
                else walls.Quad(a, d, c, b, Color.white);
            }
            var tris = GHMesh.Triangulate(ring);
            for (int k = 0; k + 2 < tris.Count; k += 3)
            {
                var a = new Vector3(ring[tris[k]].x, y1, ring[tris[k]].y);
                var b = new Vector3(ring[tris[k + 1]].x, y1, ring[tris[k + 1]].y);
                var c = new Vector3(ring[tris[k + 2]].x, y1, ring[tris[k + 2]].y);
                Up(roofs, a, b, c);
            }
        }

        void Roads()
        {
            if (Data.roads == null) return;
            var major = new GHMeshBatch("Roads", Root, GHMat.Lit(new Color(0.27f, 0.28f, 0.3f), 0.2f), false);
            var foot = new GHMeshBatch("Paths", Root, GHMat.Lit(new Color(0.72f, 0.66f, 0.56f), 0.1f), false);
            foreach (var r in Data.roads)
            {
                if (r.p == null || r.p.Length < 4) continue;
                var set = r.w >= 4f ? major : foot;
                float hw = r.w / 2f, lift = r.w >= 4f ? 0.12f : 0.1f;
                int n = r.p.Length / 2;
                for (int i = 0; i + 1 < n; i++)
                {
                    var p = new Vector2(r.p[i * 2], -r.p[i * 2 + 1]);
                    var q = new Vector2(r.p[i * 2 + 2], -r.p[i * 2 + 3]);
                    float len = (q - p).magnitude;
                    if (len < 0.01f) continue;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
                    var nrm = new Vector2(-(q.y - p.y), q.x - p.x) / len * hw;
                    for (int s = 0; s < steps; s++)
                    {
                        var u = Vector2.Lerp(p, q, (float)s / steps);
                        var v = Vector2.Lerp(p, q, (float)(s + 1) / steps);
                        Vector3 a = G(u + nrm, lift), b = G(v + nrm, lift), c = G(v - nrm, lift), d = G(u - nrm, lift);
                        Up(set, a, b, c); Up(set, a, c, d);
                    }
                }
            }
            major.Flush(); foot.Flush();
        }

        Vector3 G(Vector2 p, float lift) { return new Vector3(p.x, HeightAt(p.x, p.y) + lift, p.y); }

        void Trees()
        {
            var spots = new List<Vector2>();
            if (Data.trees != null)
                for (int i = 0; i + 1 < Data.trees.Length; i += 2) spots.Add(new Vector2(Data.trees[i], -Data.trees[i + 1]));
            // Extra shade trees along the main roads, like the real campus
            if (Data.roads != null)
                foreach (var r in Data.roads)
                {
                    if (r.w < 6f || r.p == null) continue;
                    for (int i = 0; i + 3 < r.p.Length; i += 2)
                    {
                        var p = new Vector2(r.p[i], -r.p[i + 1]); var q = new Vector2(r.p[i + 2], -r.p[i + 3]);
                        float len = (q - p).magnitude;
                        if (len < 1f) continue;
                        var dir = (q - p) / len;
                        for (float d = 5f; d < len; d += 14f + (float)rnd.NextDouble() * 8f)
                        {
                            float side = rnd.Next(2) == 0 ? -1f : 1f;
                            spots.Add(p + dir * d + new Vector2(-dir.y, dir.x) * side * (r.w / 2f + 3f));
                        }
                    }
                }
            var trunks = new GHMeshBatch("Tree Trunks", Root, GHMat.Lit(new Color(0.38f, 0.26f, 0.17f)), false);
            var crowns = new GHMeshBatch("Tree Crowns", Root, GHMat.Lit(new Color(0.24f, 0.5f, 0.24f), 0.05f), false);
            int count = 0;
            foreach (var s in spots)
            {
                if (count >= 2500) break;
                if (InsideBuilding(s.x, s.y)) continue;
                float h = 6f + (float)rnd.NextDouble() * 5f;
                var b = new Vector3(s.x, HeightAt(s.x, s.y), s.y);
                Prism(trunks, b, 0.25f, h * 0.45f, 5);
                Blob(crowns, b + Vector3.up * h * 0.62f, h * 0.38f, h * 0.24f);
                count++;
            }
            trunks.Flush(); crowns.Flush();
        }

        static void Prism(GHMeshBatch m, Vector3 b, float r, float h, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = b + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r);
                var p1 = b + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                var mid = b + new Vector3(Mathf.Cos((a0 + a1) / 2f), 0, Mathf.Sin((a0 + a1) / 2f));
                Side(m, p0, p0 + Vector3.up * h, p1 + Vector3.up * h, p1, mid - b);
            }
        }

        static void Side(GHMeshBatch m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) m.Quad(a, b, c, d, Color.white); else m.Quad(a, d, c, b, Color.white);
        }

        // Low-poly round crown: a 7-sided double cone
        static void Blob(GHMeshBatch m, Vector3 c, float r, float h)
        {
            const int seg = 7;
            var top = c + Vector3.up * h; var bot = c - Vector3.up * h * 0.6f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = c + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r);
                var p1 = c + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                var o = new Vector3(Mathf.Cos((a0 + a1) / 2f), 0f, Mathf.Sin((a0 + a1) / 2f));
                Face(m, p0, top, p1, o + Vector3.up);
                Face(m, p0, p1, bot, o - Vector3.up);
            }
        }

        static void Face(GHMeshBatch m, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) m.Tri(a, b, c, Color.white); else m.Tri(a, c, b, Color.white);
        }

        void Labels()
        {
            if (Data.landmarks == null) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var l in Data.landmarks)
            {
                var pos = new Vector3(l.x, 0f, -l.z);
                pos.y = HeightAt(pos.x, pos.z);
                Landmarks[l.key] = pos;
                LandmarkNames[l.key] = l.label;
                if (l.approx) Approximate.Add(l.key);
                var g = new GameObject("Label " + l.label);
                g.transform.SetParent(Root, false);
                g.transform.localPosition = pos + Vector3.up * 30f;
                var tm = g.AddComponent<TextMesh>();
                tm.text = l.approx ? l.label + "\n<size=48>approximate location</size>" : l.label;
                tm.richText = true;
                tm.font = font;
                tm.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                tm.fontSize = 80; tm.characterSize = 0.12f; tm.anchor = TextAnchor.MiddleCenter;
                tm.fontStyle = FontStyle.Bold;
                tm.color = new Color(0.09f, 0.23f, 0.54f);
                labels.Add(g.transform);
            }
        }

        public void Tick(Camera cam)
        {
            if (cam == null) return;
            float t = Time.time;
            for (int i = 0; i < labels.Count; i++)
            {
                var l = labels[i];
                l.rotation = Quaternion.LookRotation(l.position - cam.transform.position);
                var p = l.localPosition;
                p.y += Mathf.Sin(t * 1.1f + i) * 0.004f;
                l.localPosition = p;
            }
        }

        public static void ApplyDay(Camera cam, Light sun)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.93f);
            RenderSettings.fogDensity = 0.0022f;
            RenderSettings.skybox = null;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f); cam.farClipPlane = 1600f; }
            if (sun != null)
            {
                sun.color = new Color(1f, 0.94f, 0.84f);
                sun.intensity = 1.25f;
                sun.transform.rotation = Quaternion.Euler(52f, -40f, 0f);
                sun.shadows = LightShadows.Soft;
            }
        }
    }
}

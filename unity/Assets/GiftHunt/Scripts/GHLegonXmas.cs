// Gift Hunt - Christmas dressing for the real Legon campus: the Main Gate arch, lights along University Avenue,
// the big tree at University Square, Night Market stalls and small trees by each landmark.
// Every piece is placed from the landmark positions in legon-campus.json; nothing here moves a real place.
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public class GHLegonXmas
    {
        readonly GHLegon campus;
        readonly Transform root;
        readonly System.Random rnd = new System.Random(2512);
        GHMeshBatch bulbs, poles;

        static readonly Color[] BulbColors =
        {
            new Color(1f, 0.25f, 0.25f), new Color(0.3f, 1f, 0.45f), new Color(1f, 0.82f, 0.3f), new Color(0.4f, 0.7f, 1f), new Color(1f, 0.95f, 0.85f)
        };

        public GHLegonXmas(GHLegon campus)
        {
            this.campus = campus;
            root = new GameObject("Christmas at Legon").transform;
            root.SetParent(campus.Root, false);
        }

        public void Build()
        {
            bulbs = new GHMeshBatch("Christmas Lights", root, GHMat.Glow(Color.white), false);
            poles = new GHMeshBatch("Lamp Posts", root, GHMat.Lit(new Color(0.16f, 0.18f, 0.22f), 0.3f), false);
            var avenue = AvenuePath();
            MainGate(avenue);
            AvenueLights(avenue);
            SquareTree();
            NightMarket();
            LandmarkTrees();
            bulbs.Flush();
            poles.Flush();
        }

        // ------------------------------------------------------------- data helpers
        List<Vector3> AvenuePath()
        {
            var path = new List<Vector3>();
            var a = campus.Data.avenue;
            if (a == null) return path;
            for (int i = 0; i + 1 < a.Length; i += 2) path.Add(Ground(a[i], -a[i + 1]));
            return path;
        }

        Vector3 Ground(float x, float z) { return new Vector3(x, campus.HeightAt(x, z), z); }

        bool Landmark(string key, out Vector3 p) { return campus.Landmarks.TryGetValue(key, out p); }

        // Nearest spot to p that is not inside a building, searching outward in rings
        Vector3 Clear(Vector3 p, float maxR = 40f)
        {
            if (!campus.InsideBuilding(p.x, p.z)) return Ground(p.x, p.z);
            for (float r = 4f; r <= maxR; r += 4f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                    if (!campus.InsideBuilding(x, z)) return Ground(x, z);
                }
            return Ground(p.x, p.z);
        }

        // ------------------------------------------------------------- Main Gate
        void MainGate(List<Vector3> avenue)
        {
            Vector3 gate;
            if (!Landmark("archway", out gate)) return;
            Vector3 dir = Vector3.forward;
            if (avenue.Count >= 2)
            {
                int far = Mathf.Min(3, avenue.Count - 1);
                bool startsHere = (avenue[0] - gate).sqrMagnitude <= (avenue[avenue.Count - 1] - gate).sqrMagnitude;
                dir = startsHere ? avenue[far] - avenue[0] : avenue[avenue.Count - 1 - far] - avenue[avenue.Count - 1];
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            }
            var t = new GameObject("Main Gate arch").transform;
            t.SetParent(root, false);
            t.position = gate;
            t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            var stone = GHMat.Lit(new Color(0.86f, 0.83f, 0.76f), 0.1f);
            var navy = GHMat.Lit(GHPalette.Navy, 0.2f);
            var pine = GHMat.Lit(GHPalette.Pine, 0.05f);
            const float half = 8f, height = 7.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                GHMesh.Box(t, new Vector3(side * half, height * 0.5f, 0f), new Vector3(1.8f, height, 1.8f), stone);
                GHMesh.Box(t, new Vector3(side * half, height + 0.35f, 0f), new Vector3(2.3f, 0.7f, 2.3f), stone, false);
                // wreath on each pillar
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    GHMesh.Ball(t, new Vector3(side * half + Mathf.Cos(a) * 0.55f, 4.2f + Mathf.Sin(a) * 0.55f, -0.95f), 0.22f, pine);
                    GHMesh.Ball(t, new Vector3(side * half + Mathf.Cos(a) * 0.55f, 4.2f + Mathf.Sin(a) * 0.55f, 0.95f), 0.22f, pine);
                }
                GHMesh.Box(t, new Vector3(side * half, 3.55f, -1f), new Vector3(0.4f, 0.3f, 0.1f), GHMat.Lit(GHPalette.GiftRed), false);
                GHMesh.Box(t, new Vector3(side * half, 3.55f, 1f), new Vector3(0.4f, 0.3f, 0.1f), GHMat.Lit(GHPalette.GiftRed), false);
            }
            GHMesh.Box(t, new Vector3(0f, height + 1.2f, 0f), new Vector3(half * 2f + 2.4f, 1.6f, 1.2f), navy, false);
            foreach (float face in new[] { -1f, 1f }) Sign(t, "UNIVERSITY OF GHANA", new Vector3(0f, height + 1.2f, face * 0.62f), face, GHPalette.Gold);
            // string of lights across the top
            for (float x = -half - 1f; x <= half + 1f; x += 0.7f)
                Bulb(t.TransformPoint(new Vector3(x, height + 2.15f, 0f)), 0.16f);
        }

        void Sign(Transform parent, string text, Vector3 local, float face, Color color)
        {
            var g = new GameObject("Sign " + text);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local;
            g.transform.localRotation = Quaternion.Euler(0f, face > 0f ? 180f : 0f, 0f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = color;
            g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // ------------------------------------------------------------- University Avenue
        void AvenueLights(List<Vector3> path)
        {
            if (path.Count < 2) return;
            const float spacing = 24f, offset = 7f, poleH = 5.5f;
            var lastTop = new Vector3?[2];
            float carry = 0f;
            int colour = 0;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var p = path[i]; var q = path[i + 1];
                var flat = new Vector3(q.x - p.x, 0f, q.z - p.z);
                float len = flat.magnitude;
                if (len < 0.5f) continue;
                var dir = flat / len;
                var side = new Vector3(-dir.z, 0f, dir.x);
                for (float d = carry; d < len; d += spacing)
                {
                    var c = p + flat * (d / len);
                    for (int s = 0; s < 2; s++)
                    {
                        var at = c + side * (s == 0 ? offset : -offset);
                        if (campus.InsideBuilding(at.x, at.z)) { lastTop[s] = null; continue; }
                        at = Ground(at.x, at.z);
                        var top = at + Vector3.up * poleH;
                        Pole(at, poleH);
                        Bulb(top + Vector3.up * 0.25f, 0.32f, BulbColors[2]);
                        if (lastTop[s].HasValue && (lastTop[s].Value - top).magnitude < spacing * 1.6f)
                            Garland(lastTop[s].Value, top, ref colour);
                        lastTop[s] = top;
                    }
                }
                carry = Mathf.Repeat(carry - len, spacing);
            }
        }

        void Pole(Vector3 at, float h)
        {
            const int seg = 6;
            const float r = 0.12f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = at + new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
                var p1 = at + new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
                var o = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));
                Side(poles, p0, p0 + Vector3.up * h, p1 + Vector3.up * h, p1, o);
            }
        }

        // A sagging string of coloured bulbs between two posts
        void Garland(Vector3 a, Vector3 b, ref int colour)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 1.6f));
            for (int i = 1; i < n; i++)
            {
                float t = (float)i / n;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * len * 0.06f);
                Bulb(p, 0.13f, BulbColors[colour++ % 4]);
            }
        }

        // ------------------------------------------------------------- University Square
        void SquareTree()
        {
            Vector3 sq;
            if (!Landmark("square", out sq)) return;
            // past the far end of the square's pool, away from the library
            Vector3 balme, dir = Vector3.forward;
            if (Landmark("balme", out balme)) { dir = sq - balme; dir.y = 0f; if (dir.sqrMagnitude < 1f) dir = Vector3.forward; }
            var p = Clear(sq + dir.normalized * 38f);
            var t = new GameObject("University Square Christmas tree").transform;
            t.SetParent(root, false);
            t.position = p;
            GHMesh.Cyl(t, Vector3.zero, 1.6f, 0.6f, GHMat.Lit(new Color(0.78f, 0.75f, 0.7f)));
            GHMesh.Cyl(t, new Vector3(0f, 0.6f, 0f), 0.7f, 2.4f, GHMat.Lit(GHPalette.Timber));
            for (int i = 0; i < 6; i++)
            {
                float w = 9f - i * 1.35f;
                GHMesh.MeshObj("Tier", t, GHMesh.Cone(12), GHMat.Lit(i % 2 == 0 ? GHPalette.Pine : GHPalette.PineDark), new Vector3(0f, 2.2f + i * 2.4f, 0f), new Vector3(w, 4f, w), i * 17f);
            }
            var collider = t.gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 8f, 0f); collider.radius = 2.6f; collider.height = 16f;
            for (int i = 0; i < 140; i++)
            {
                float h = (float)rnd.NextDouble(), a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(4.4f, 0.6f, h);
                Bulb(t.TransformPoint(new Vector3(Mathf.Cos(a) * r, 2.6f + h * 13.5f, Mathf.Sin(a) * r)), 0.2f);
            }
            for (int i = 0; i < 18; i++)
            {
                float h = (float)rnd.NextDouble(), a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(4.2f, 0.8f, h);
                GHMesh.Ball(t, new Vector3(Mathf.Cos(a) * r, 2.8f + h * 12.5f, Mathf.Sin(a) * r), 0.38f, GHMat.Lit(GHPalette.Wraps[i % GHPalette.Wraps.Length], 0.7f));
            }
            var star = GHMesh.Box(t, new Vector3(0f, 17.6f, 0f), Vector3.one * 1.3f, GHMat.Glow(GHPalette.Star), false);
            star.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            star.AddComponent<GHSpinner>();
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f + 0.2f;
                var c = GHPalette.Wraps[i % GHPalette.Wraps.Length];
                float s = 0.7f + (float)rnd.NextDouble() * 0.5f;
                GHMesh.Box(t, new Vector3(Mathf.Cos(a) * 3.1f, 0.6f + s * 0.5f, Mathf.Sin(a) * 3.1f), Vector3.one * s, GHMat.Lit(c, 0.3f), true, a * Mathf.Rad2Deg);
            }
        }

        // ------------------------------------------------------------- Night Market
        void NightMarket()
        {
            Vector3 m;
            if (!Landmark("market", out m)) return;
            var t = new GameObject("Night Market stalls").transform;
            t.SetParent(root, false);
            var tops = new List<Vector3>();
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                var want = m + new Vector3(Mathf.Cos(a) * 16f, 0f, Mathf.Sin(a) * 16f);
                if (campus.InsideBuilding(want.x, want.z)) continue;
                var p = Ground(want.x, want.z);
                float yaw = -a * Mathf.Rad2Deg + 90f;
                var stall = new GameObject("Stall").transform;
                stall.SetParent(t, false);
                stall.position = p;
                stall.rotation = Quaternion.Euler(0f, yaw, 0f);
                GHMesh.Box(stall, new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1f, 1.4f), GHMat.Lit(new Color(0.55f, 0.36f, 0.22f)));
                foreach (float x in new[] { -1.4f, 1.4f }) GHMesh.Box(stall, new Vector3(x, 1.3f, -0.6f), new Vector3(0.12f, 2.6f, 0.12f), GHMat.Lit(GHPalette.Timber), false);
                var awning = GHPalette.Wraps[i % GHPalette.Wraps.Length];
                for (int k = 0; k < 5; k++)
                    GHMesh.Box(stall, new Vector3(-1.2f + k * 0.6f, 2.65f, -0.2f), new Vector3(0.6f, 0.1f, 1.9f), GHMat.Lit(k % 2 == 0 ? awning : Color.white), false, 0f);
                for (int k = 0; k < 3; k++)
                    GHMesh.Box(stall, new Vector3(-0.9f + k * 0.9f, 1.15f, 0.1f), Vector3.one * 0.35f, GHMat.Lit(GHPalette.Wraps[(i + k + 2) % GHPalette.Wraps.Length], 0.4f), false);
                tops.Add(stall.TransformPoint(new Vector3(0f, 2.75f, -0.9f)));
            }
            int colour = 0;
            for (int i = 0; i < tops.Count; i++)
            {
                var a = tops[i]; var b = tops[(i + 1) % tops.Count];
                if ((a - b).magnitude < 20f) Garland(a, b, ref colour);
                Bulb(a + Vector3.up * 0.2f, 0.28f, BulbColors[2]);
            }
        }

        // ------------------------------------------------------------- small trees by the halls, library and sports grounds
        void LandmarkTrees()
        {
            foreach (var kv in campus.Landmarks)
            {
                if (kv.Key == "square" || kv.Key == "archway" || kv.Key == "avenue" || kv.Key == "market") continue;
                var p = Clear(kv.Value + new Vector3(9f, 0f, 6f), 50f);
                SmallTree(p);
            }
        }

        void SmallTree(Vector3 p)
        {
            var t = new GameObject("Landmark Christmas tree").transform;
            t.SetParent(root, false);
            t.position = p;
            GHMesh.Cyl(t, Vector3.zero, 0.35f, 1f, GHMat.Lit(GHPalette.Timber));
            for (int i = 0; i < 4; i++)
                GHMesh.MeshObj("Tier", t, GHMesh.Cone(9), GHMat.Lit(GHPalette.Pine), new Vector3(0f, 0.9f + i * 1.3f, 0f), new Vector3(2.8f - i * 0.6f, 2.2f, 2.8f - i * 0.6f), i * 20f);
            for (int i = 0; i < 30; i++)
            {
                float h = (float)rnd.NextDouble(), a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(1.4f, 0.3f, h);
                Bulb(t.TransformPoint(new Vector3(Mathf.Cos(a) * r, 1.1f + h * 5f, Mathf.Sin(a) * r)), 0.1f);
            }
            var star = GHMesh.Box(t, new Vector3(0f, 6.6f, 0f), Vector3.one * 0.55f, GHMat.Glow(GHPalette.Star), false);
            star.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        }

        // ------------------------------------------------------------- mesh helpers
        int bulbIndex;
        void Bulb(Vector3 c, float r) { Bulb(c, r, BulbColors[bulbIndex++ % BulbColors.Length]); }

        // Small glowing octahedron
        void Bulb(Vector3 c, float r, Color k)
        {
            var up = c + Vector3.up * r; var dn = c - Vector3.up * r;
            var e = new[] { c + Vector3.right * r, c + Vector3.forward * r, c - Vector3.right * r, c - Vector3.forward * r };
            for (int i = 0; i < 4; i++)
            {
                var a = e[i]; var b = e[(i + 1) % 4];
                var o = (a + b) * 0.5f - c;
                Face(bulbs, a, up, b, o + Vector3.up, k);
                Face(bulbs, a, b, dn, o - Vector3.up, k);
            }
        }

        static void Face(GHMeshBatch m, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color k)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) m.Tri(a, b, c, k); else m.Tri(a, c, b, k);
        }

        static void Side(GHMeshBatch m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) m.Quad(a, b, c, d, Color.white); else m.Quad(a, d, c, b, Color.white);
        }
    }
}

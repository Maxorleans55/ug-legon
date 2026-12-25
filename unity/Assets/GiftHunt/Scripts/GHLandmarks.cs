// Gift Hunt - hand-made pieces of the real Legon landmarks that a map outline cannot show:
// the clock tower in the middle of the Balme Library, the ornamental pool of University Square that the library
// overlooks, and the Commonwealth Hall tower on Legon Hill.
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public class GHLandmarks
    {
        readonly GHLegon campus;
        readonly Transform root;
        static readonly Color White = new Color(0.96f, 0.95f, 0.91f);
        static readonly Color Terracotta = new Color(0.74f, 0.33f, 0.2f);

        public GHLandmarks(GHLegon campus)
        {
            this.campus = campus;
            root = new GameObject("Landmark models").transform;
            root.SetParent(campus.Root, false);
        }

        public void Build()
        {
            BalmeTower();
            SquarePool();
            CommonwealthTower();
        }

        Vector3 Ground(Vector2 p) { return new Vector3(p.x, campus.HeightAt(p.x, p.y), p.y); }

        static Vector2 Centroid(Vector2[] r)
        {
            float a = 0f, cx = 0f, cz = 0f;
            for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
            {
                float f = r[j].x * r[i].y - r[i].x * r[j].y;
                a += f; cx += (r[j].x + r[i].x) * f; cz += (r[j].y + r[i].y) * f;
            }
            if (Mathf.Abs(a) < 1e-3f) return r[0];
            return new Vector2(cx / (3f * a), cz / (3f * a));
        }

        bool Ring(string contains, out Vector2[] ring)
        {
            foreach (var kv in campus.NamedRings)
                if (kv.Key.ToLowerInvariant().Contains(contains)) { ring = kv.Value; return true; }
            ring = null;
            return false;
        }

        // ------------------------------------------------------------- Balme Library clock tower
        void BalmeTower()
        {
            Vector2[] ring;
            Vector2 at;
            if (Ring("the balme library", out ring)) at = Centroid(ring);
            else
            {
                Vector3 lp;
                if (!campus.Landmarks.TryGetValue("balme", out lp)) return;
                at = new Vector2(lp.x, lp.z);
            }
            Tower("Balme Library clock tower", Ground(at), 6f, 24f, true);
        }

        // ------------------------------------------------------------- Commonwealth Hall tower (position estimated)
        void CommonwealthTower()
        {
            Vector3 lp;
            if (!campus.Landmarks.TryGetValue("fairground", out lp)) return;
            var at = new Vector2(lp.x, lp.z);
            for (float r = 0f; r < 60f && campus.InsideBuilding(at.x, at.y); r += 4f) at = new Vector2(lp.x + r, lp.z - r * 0.5f);
            var t = Tower("Commonwealth Hall tower", Ground(at), 5f, 34f, false);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Label Commonwealth Hall tower");
            g.transform.SetParent(t, false);
            g.transform.localPosition = new Vector3(0f, 48f, 0f);
            var tm = g.AddComponent<TextMesh>();
            tm.text = "Commonwealth Hall tower\n<size=48>approximate location</size>";
            tm.richText = true; tm.font = font; tm.fontSize = 80; tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = new Color(0.09f, 0.23f, 0.54f);
            g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            g.AddComponent<GHFaceCamera>();
        }

        // A white square tower: shaft, clock stage (or slotted belfry), open arcade and a clay pyramid roof
        Transform Tower(string name, Vector3 b, float w, float shaft, bool clock)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.position = b;
            var white = GHMat.Lit(White, 0.15f);
            var trim = GHMat.Lit(new Color(0.85f, 0.83f, 0.78f), 0.1f);
            GHMesh.Box(t, new Vector3(0f, shaft * 0.5f - 1f, 0f), new Vector3(w, shaft + 2f, w), white);
            GHMesh.Box(t, new Vector3(0f, 0.6f, 0f), new Vector3(w + 0.8f, 1.2f, w + 0.8f), trim, false);
            // string courses
            for (float y = 6f; y < shaft - 4f; y += 6f) GHMesh.Box(t, new Vector3(0f, y, 0f), new Vector3(w + 0.3f, 0.3f, w + 0.3f), trim, false);
            // tall window slots on each face
            var dark = GHMat.Lit(new Color(0.2f, 0.25f, 0.3f), 0.3f);
            for (int f = 0; f < 4; f++)
            {
                var rot = Quaternion.Euler(0f, f * 90f, 0f);
                for (float y = 4f; y < shaft - 7f; y += 6f)
                {
                    var slot = GHMesh.Box(t, rot * new Vector3(0f, y + 2.2f, -w * 0.5f - 0.02f), new Vector3(w * 0.18f, 3.2f, 0.06f), dark, false);
                    slot.transform.localRotation = rot;
                }
            }
            // clock stage
            float top = shaft;
            GHMesh.Box(t, new Vector3(0f, top + 2.2f, 0f), new Vector3(w + 0.8f, 4.4f, w + 0.8f), white);
            GHMesh.Box(t, new Vector3(0f, top + 4.55f, 0f), new Vector3(w + 1.3f, 0.5f, w + 1.3f), trim, false);
            for (int f = 0; f < 4; f++)
            {
                var rot = Quaternion.Euler(0f, f * 90f, 0f);
                var face = rot * new Vector3(0f, top + 2.2f, -(w + 0.8f) * 0.5f - 0.05f);
                if (clock)
                {
                    var disc = GHMesh.Prim(PrimitiveType.Cylinder, t, face, new Vector3(3.2f, 0.05f, 3.2f), GHMat.Lit(new Color(0.97f, 0.96f, 0.9f), 0.4f), false);
                    disc.transform.localRotation = rot * Quaternion.Euler(90f, 0f, 0f);
                    var rim = GHMesh.Prim(PrimitiveType.Cylinder, t, face - rot * new Vector3(0f, 0f, -0.02f), new Vector3(3.5f, 0.04f, 3.5f), GHMat.Lit(new Color(0.12f, 0.14f, 0.18f)), false);
                    rim.transform.localRotation = rot * Quaternion.Euler(90f, 0f, 0f);
                    var hour = GHMesh.Box(t, face + rot * new Vector3(0.35f, 0.25f, -0.08f), new Vector3(0.14f, 0.9f, 0.04f), GHMat.Lit(Color.black), false);
                    hour.transform.localRotation = rot * Quaternion.Euler(0f, 0f, -55f);
                    var minute = GHMesh.Box(t, face + rot * new Vector3(0f, 0.6f, -0.1f), new Vector3(0.1f, 1.3f, 0.04f), GHMat.Lit(Color.black), false);
                    minute.transform.localRotation = rot;
                }
                else
                {
                    var louvre = GHMesh.Box(t, face, new Vector3(w * 0.5f, 3f, 0.08f), dark, false);
                    louvre.transform.localRotation = rot;
                }
            }
            // open arcade (belfry) and roof
            float a0 = top + 4.8f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * (w * 0.5f), sz = (i < 2 ? -1f : 1f) * (w * 0.5f);
                GHMesh.Box(t, new Vector3(sx, a0 + 1.6f, sz), new Vector3(0.8f, 3.2f, 0.8f), white, false);
            }
            GHMesh.Box(t, new Vector3(0f, a0 + 3.4f, 0f), new Vector3(w + 1.2f, 0.5f, w + 1.2f), trim, false);
            GHMesh.MeshObj("Roof", t, GHMesh.Cone(4), GHMat.Lit(Terracotta, 0.08f), new Vector3(0f, a0 + 3.6f, 0f), new Vector3(w * 1.15f, 4.5f, w * 1.15f), 45f);
            return t;
        }

        // ------------------------------------------------------------- University Square
        void SquarePool()
        {
            Vector3 sq, balme;
            if (!campus.Landmarks.TryGetValue("square", out sq)) return;
            Vector3 dir = Vector3.forward;
            if (campus.Landmarks.TryGetValue("balme", out balme))
            {
                dir = sq - balme; dir.y = 0f;
                if (dir.sqrMagnitude < 1f) dir = Vector3.forward;
            }
            var t = new GameObject("University Square pool").transform;
            t.SetParent(root, false);
            t.position = Ground(new Vector2(sq.x, sq.z));
            t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            const float len = 46f, wid = 11f;
            GHMesh.Box(t, new Vector3(0f, 0.05f, 0f), new Vector3(wid + 16f, 0.3f, len + 16f), GHMat.Lit(new Color(0.78f, 0.76f, 0.72f), 0.1f), true);
            GHMesh.Box(t, new Vector3(0f, 0.22f, 0f), new Vector3(wid, 0.1f, len), GHMat.Lit(new Color(0.36f, 0.6f, 0.72f), 0.92f), false);
            var rim = GHMat.Lit(White, 0.2f);
            GHMesh.Box(t, new Vector3(-wid * 0.5f - 0.3f, 0.45f, 0f), new Vector3(0.6f, 0.6f, len + 1.2f), rim);
            GHMesh.Box(t, new Vector3(wid * 0.5f + 0.3f, 0.45f, 0f), new Vector3(0.6f, 0.6f, len + 1.2f), rim);
            GHMesh.Box(t, new Vector3(0f, 0.45f, -len * 0.5f - 0.3f), new Vector3(wid + 1.2f, 0.6f, 0.6f), rim);
            GHMesh.Box(t, new Vector3(0f, 0.45f, len * 0.5f + 0.3f), new Vector3(wid + 1.2f, 0.6f, 0.6f), rim);
            // the palms lining the square
            var trunk = GHMat.Lit(new Color(0.55f, 0.47f, 0.38f));
            var frond = GHMat.Lit(new Color(0.2f, 0.45f, 0.2f), 0.05f);
            for (int s = -1; s <= 1; s += 2)
                for (float z = -len * 0.5f; z <= len * 0.5f + 0.1f; z += 11.5f)
                {
                    var b = new Vector3(s * (wid * 0.5f + 5f), 0.2f, z);
                    GHMesh.Box(t, b + Vector3.up * 4f, new Vector3(0.45f, 8f, 0.45f), trunk, true);
                    for (int k = 0; k < 6; k++)
                    {
                        var leaf = GHMesh.Box(t, b + Vector3.up * 8f, new Vector3(0.5f, 0.12f, 4.2f), frond, false);
                        leaf.transform.localRotation = Quaternion.Euler(18f, k * 60f, 0f);
                        leaf.transform.localPosition += leaf.transform.localRotation * new Vector3(0f, 0f, 1.6f);
                    }
                }
        }
    }
}

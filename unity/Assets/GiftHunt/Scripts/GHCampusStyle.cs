// Gift Hunt - the look of the real Legon buildings: white walls with rows of louvred windows, floors from the map
// heights, and orange-red clay hipped roofs with overhanging eaves ("beaming white walls and red roofs").
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public static class GHCampusStyle
    {
        public const float Floor = 3.4f;   // metres per storey
        public const float Bay = 3.6f;     // metres per window bay
        static Texture2D wallTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { wallTex = null; }

        public static readonly Color[] RoofColors =
        {
            new Color(0.74f, 0.33f, 0.2f), new Color(0.68f, 0.29f, 0.19f), new Color(0.79f, 0.4f, 0.24f)
        };

        // One window bay of one storey: white wall, glass with louvres, a frame and a sill
        public static Texture2D WallTexture()
        {
            if (wallTex != null) return wallTex;
            const int n = 128;
            wallTex = new Texture2D(n, n, TextureFormat.RGBA32, true);
            wallTex.wrapMode = TextureWrapMode.Repeat;
            wallTex.filterMode = FilterMode.Trilinear;
            wallTex.anisoLevel = 4;
            var px = new Color32[n * n];
            var rnd = new System.Random(48);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    int g = 236 - rnd.Next(6);
                    var c = new Color32((byte)g, (byte)(g - 4), (byte)(g - 16), 255);
                    bool frame = u > 0.18f && u < 0.82f && v > 0.23f && v < 0.84f;
                    bool glass = u > 0.21f && u < 0.79f && v > 0.26f && v < 0.81f;
                    bool sill = u > 0.16f && u < 0.84f && v > 0.2f && v < 0.24f;
                    if (frame) c = new Color32(250, 250, 248, 255);
                    if (glass)
                    {
                        bool louvre = ((int)(v * n) % 5) < 2;
                        bool mullion = Mathf.Abs(u - 0.5f) < 0.012f;
                        c = mullion ? new Color32(240, 240, 236, 255) : louvre ? new Color32(96, 112, 122, 255) : new Color32(46, 60, 72, 255);
                    }
                    if (sill) c = new Color32(205, 200, 190, 255);
                    if (v < 0.03f) c = new Color32(214, 208, 196, 255);
                    px[y * n + x] = c;
                }
            wallTex.SetPixels32(px);
            wallTex.Apply(true);
            return wallTex;
        }

        /// Walls with windows and a hipped roof for one building outline (x, z in Unity space).
        /// Returns the eave height.
        public static float Building(GHMeshBatch walls, GHMeshBatch roof, IList<Vector2> outline, float ground, float lowest, float height)
        {
            var ring = Clean(outline);
            if (ring.Count < 3) return ground;
            int floors = Mathf.Max(1, Mathf.RoundToInt(height / Floor));
            float y0 = lowest - 0.4f;
            float y1 = ground + floors * Floor + 0.6f;

            // walls
            int n = ring.Count;
            float area = SignedArea(ring);
            for (int i = 0; i < n; i++)
            {
                var p = ring[i]; var q = ring[(i + 1) % n];
                float len = (q - p).magnitude;
                int bays = Mathf.RoundToInt(len / Bay);
                float u1 = bays > 0 ? bays : Mathf.Min(0.15f, len / Bay);
                float vb = (y0 - ground) / Floor, vt = (y1 - ground) / Floor;
                Vector3 a = new Vector3(p.x, y0, p.y), b = new Vector3(p.x, y1, p.y), c = new Vector3(q.x, y1, q.y), d = new Vector3(q.x, y0, q.y);
                var e = q - p;
                var outward = area > 0f ? new Vector3(e.y, 0f, -e.x) : new Vector3(-e.y, 0f, e.x);
                Vector2 ua = new Vector2(0, vb), ub = new Vector2(0, vt), uc = new Vector2(u1, vt), ud = new Vector2(u1, vb);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) walls.QuadUV(a, b, c, d, ua, ub, uc, ud);
                else walls.QuadUV(a, d, c, b, ua, ud, uc, ub);
            }

            Roof(roof, ring, y1);
            return y1;
        }

        // Hipped roof: slopes from an overhanging eave up to an inset ridge outline, closed on top
        static void Roof(GHMeshBatch roof, List<Vector2> ring, float y1)
        {
            if (SignedArea(ring) < 0f) ring.Reverse();
            float area = SignedArea(ring), per = 0f;
            int n = ring.Count;
            for (int i = 0; i < n; i++) per += (ring[(i + 1) % n] - ring[i]).magnitude;
            float width = 2f * area / Mathf.Max(1f, per);
            float d = Mathf.Clamp(width * 0.55f, 0.8f, 6f);
            float rise = d * 0.58f;
            var eave = Offset(ring, -0.6f);
            var ridge = Offset(ring, d);
            float yTop = y1 + rise;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 a = new Vector3(eave[i].x, y1, eave[i].y), b = new Vector3(eave[j].x, y1, eave[j].y);
                Vector3 c = new Vector3(ridge[j].x, yTop, ridge[j].y), e = new Vector3(ridge[i].x, yTop, ridge[i].y);
                UpQuad(roof, a, b, c, e);
            }
            var tris = GHMesh.Triangulate(ridge);
            for (int k = 0; k + 2 < tris.Count; k += 3)
            {
                Vector3 a = new Vector3(ridge[tris[k]].x, yTop, ridge[tris[k]].y);
                Vector3 b = new Vector3(ridge[tris[k + 1]].x, yTop, ridge[tris[k + 1]].y);
                Vector3 c = new Vector3(ridge[tris[k + 2]].x, yTop, ridge[tris[k + 2]].y);
                if (Vector3.Cross(b - a, c - a).y >= 0f) roof.Tri(a, b, c, Color.white); else roof.Tri(a, c, b, Color.white);
            }
        }

        static void UpQuad(GHMeshBatch m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var nrm = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (nrm.y >= 0f) m.Quad(a, b, c, d, Color.white); else m.Quad(a, d, c, b, Color.white);
        }

        /// Moves every edge inward by d (outward when d is negative), mitred and clamped at sharp corners.
        /// The ring must be counter-clockwise.
        public static List<Vector2> Offset(List<Vector2> ring, float d)
        {
            int n = ring.Count;
            var res = new List<Vector2>(n);
            float limit = Mathf.Abs(d) * 2.5f;
            for (int i = 0; i < n; i++)
            {
                var prev = ring[(i + n - 1) % n]; var p = ring[i]; var next = ring[(i + 1) % n];
                var e1 = (p - prev).normalized; var e2 = (next - p).normalized;
                var n1 = new Vector2(-e1.y, e1.x); var n2 = new Vector2(-e2.y, e2.x);
                var m = n1 + n2;
                if (m.sqrMagnitude < 1e-6f) m = n1; else m.Normalize();
                float k = Vector2.Dot(m, n1);
                float len = Mathf.Min(limit, Mathf.Abs(d) / Mathf.Max(0.2f, k));
                res.Add(p + m * len * Mathf.Sign(d));
            }
            return res;
        }

        public static float SignedArea(IList<Vector2> r)
        {
            float a = 0f;
            for (int i = 0, j = r.Count - 1; i < r.Count; j = i++) a += r[j].x * r[i].y - r[i].x * r[j].y;
            return a * 0.5f;
        }

        // Drops repeated points, the closing point and nearly straight corners
        static List<Vector2> Clean(IList<Vector2> src)
        {
            var pts = new List<Vector2>();
            foreach (var p in src) if (pts.Count == 0 || (p - pts[pts.Count - 1]).sqrMagnitude > 0.09f) pts.Add(p);
            if (pts.Count > 2 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 0.09f) pts.RemoveAt(pts.Count - 1);
            bool changed = true;
            while (changed && pts.Count > 3)
            {
                changed = false;
                for (int i = 0; i < pts.Count; i++)
                {
                    var a = pts[(i + pts.Count - 1) % pts.Count]; var b = pts[i]; var c = pts[(i + 1) % pts.Count];
                    var ab = (b - a).normalized; var bc = (c - b).normalized;
                    if (Mathf.Abs(ab.x * bc.y - ab.y * bc.x) < 0.04f && Vector2.Dot(ab, bc) > 0f) { pts.RemoveAt(i); changed = true; break; }
                }
            }
            return pts;
        }
    }
}

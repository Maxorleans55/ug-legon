// Gift Hunt (Christmas at Legon) - shared helpers: art bible palette, materials, meshes, levels, sound, scores.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace GiftHunt
{
    /// <summary>Settings you may want to change.</summary>
    public static class GHConfig
    {
        /// URL of your deployed leaderboard Worker (tools/leaderboard-worker.js in the repo),
        /// e.g. "https://ug-leaderboard.yourname.workers.dev". Empty = scores stay on this device.
        public static string LeaderboardUrl = "";
    }

    // ------------------------------------------------------------------ art bible
    // Style: chunky low-poly winter storybook - flat-shaded blocks, glowing windows, gold-and-navy interface.
    // Palette: every colour below is named for its job. Mood: moonlit Christmas night in the village
    // (cold blue moon key, warm window and lamp glow); a bright Accra afternoon on the real campus.
    public static class GHPalette
    {
        public static readonly Color Snow = Hex("#EEF3FA");
        public static readonly Color SnowShade = Hex("#C9D6E8");
        public static readonly Color Stone = Hex("#6E7686");
        public static readonly Color Wall = Hex("#8A5A3C");
        public static readonly Color WallLight = Hex("#C9A37A");
        public static readonly Color Timber = Hex("#4A2F22");
        public static readonly Color RoofEdge = Hex("#7B2E2E");
        public static readonly Color Pine = Hex("#2F6B45");
        public static readonly Color PineDark = Hex("#1F4A33");
        public static readonly Color Navy = Hex("#173A8A");
        public static readonly Color Gold = Hex("#D8AC34");
        public static readonly Color Ice = Hex("#A9D8F2");
        public static readonly Color Window = Hex("#FFC864");
        public static readonly Color Night = Hex("#0B1430");
        public static readonly Color Shadow = Hex("#1B2440");
        public static readonly Color GiftRed = Hex("#E03A4E");
        public static readonly Color Star = Hex("#FFD34D");
        public static readonly Color Clock = Hex("#6EE7FF");
        public static readonly Color Skin = Hex("#8D5A3B");
        public static readonly Color[] Wraps = { Hex("#D7263D"), Hex("#1B998B"), Hex("#2E86DE"), Hex("#8E44AD"), Hex("#F39C12"), Hex("#27AE60") };
        public static readonly Color[] Coats = { Hex("#B91C1C"), Hex("#166534"), Hex("#1E3A8A"), Hex("#9A6536"), Hex("#6B21A8"), Hex("#B45309"), Hex("#0F766E") };

        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
    }

    // ------------------------------------------------------------------ materials
    public static class GHMat
    {
        static Material litBase;
        static Shader glowShader;
        static Texture2D softTex;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { litBase = null; glowShader = null; softTex = null; cache.Clear(); }

        // The render pipeline's default lit material (URP Lit in the Universal 3D template), taken from a primitive
        // so it is always included in builds.
        static Material LitBase()
        {
            if (litBase == null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.SetActive(false);
                litBase = g.GetComponent<MeshRenderer>().sharedMaterial;
                UnityEngine.Object.Destroy(g);
            }
            return litBase;
        }

        public static Material Lit(Color c, float smoothness = 0.12f)
        {
            string key = "L" + ColorUtility.ToHtmlStringRGBA(c) + smoothness.ToString("0.00");
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(LitBase());
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            cache[key] = m;
            return m;
        }

        /// Lit material with a texture repeated by the mesh's UVs (for walls with windows)
        public static Material LitTex(string key, Texture2D tex, Color tint, float smoothness = 0.1f, bool twoSided = false)
        {
            key = "T" + key + (twoSided ? "2" : "");
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(LitBase());
            m.color = tint;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (twoSided && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            cache[key] = m;
            return m;
        }

        public static Material LitTwoSided(Color c, float smoothness = 0.12f)
        {
            string key = "D" + ColorUtility.ToHtmlStringRGBA(c) + smoothness.ToString("0.00");
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Lit(c, smoothness));
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            cache[key] = m;
            return m;
        }

        /// Self-lit colour for windows, bulbs, beams and sparks (unlit, ignores scene lights).
        public static Material Glow(Color c, bool soft = false)
        {
            string key = "G" + ColorUtility.ToHtmlStringRGBA(c) + (soft ? "s" : "");
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            if (glowShader == null) glowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            m = new Material(glowShader);
            m.color = c;
            if (soft) m.mainTexture = SoftTexture();
            cache[key] = m;
            return m;
        }

        public static Texture2D SoftTexture()
        {
            if (softTex != null) return softTex;
            const int n = 64;
            softTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            softTex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            softTex.SetPixels32(px);
            softTex.Apply();
            return softTex;
        }
    }

    // ------------------------------------------------------------------ meshes and primitives
    public static class GHMesh
    {
        static readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();
        static Mesh roof;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cones.Clear(); roof = null; }

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider, float rotY = 0f)
        {
            var g = GameObject.CreatePrimitive(t);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider)
            {
                var c = g.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return g;
        }

        /// Box by centre and size.
        public static GameObject Box(Transform p, Vector3 center, Vector3 size, Material m, bool collider = true, float rotY = 0f)
        {
            return Prim(PrimitiveType.Cube, p, center, size, m, collider, rotY);
        }

        /// Cylinder standing on y (Unity's cylinder is 2 units tall).
        public static GameObject Cyl(Transform p, Vector3 basePos, float radius, float height, Material m, bool collider = true)
        {
            return Prim(PrimitiveType.Cylinder, p, basePos + Vector3.up * height * 0.5f, new Vector3(radius * 2f, height * 0.5f, radius * 2f), m, collider);
        }

        public static GameObject Ball(Transform p, Vector3 center, float radius, Material m, bool collider = false)
        {
            return Prim(PrimitiveType.Sphere, p, center, Vector3.one * radius * 2f, m, collider);
        }

        public static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 scale, float rotY = 0f)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        /// Flat-shaded cone, base radius 1 at y=0, tip at y=1.
        public static Mesh Cone(int seg = 8)
        {
            Mesh m;
            if (cones.TryGetValue(seg, out m) && m != null) return m;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = v.Count;
                v.Add(p0); v.Add(Vector3.up); v.Add(p1);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(Vector3.zero);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            m = new Mesh();
            m.name = "Cone" + seg;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cones[seg] = m;
            return m;
        }

        /// Gable roof: width 1 on x, depth 1 on z (ridge along z), height 1, base at y=0.
        public static Mesh Roof()
        {
            if (roof != null) return roof;
            var a = new Vector3(-0.5f, 0, -0.5f); var b = new Vector3(0.5f, 0, -0.5f);
            var c = new Vector3(0.5f, 0, 0.5f); var d = new Vector3(-0.5f, 0, 0.5f);
            var r0 = new Vector3(0, 1, -0.5f); var r1 = new Vector3(0, 1, 0.5f);
            var v = new List<Vector3> { a, r0, r1, d, b, c, r1, r0, a, b, r0, d, r1, c };
            var t = new List<int> { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 10, 9, 11, 12, 13 };
            roof = new Mesh();
            roof.name = "Roof";
            roof.SetVertices(v);
            roof.SetTriangles(t, 0);
            roof.RecalculateNormals();
            roof.RecalculateBounds();
            return roof;
        }

        /// Ear-clipping triangulation of a simple polygon (x,y = world x,z). Returns indices into pts.
        public static List<int> Triangulate(IList<Vector2> pts)
        {
            var res = new List<int>();
            int n = pts.Count;
            if (n < 3) return res;
            var idx = new List<int>();
            float area = 0f;
            for (int i = 0, j = n - 1; i < n; j = i++) area += pts[j].x * pts[i].y - pts[i].x * pts[j].y;
            if (area > 0f) for (int i = 0; i < n; i++) idx.Add(i);
            else for (int i = n - 1; i >= 0; i--) idx.Add(i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 A = pts[ia], B = pts[ib], C = pts[ic];
                    if ((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x) <= 0f) continue;
                    bool inside = false;
                    for (int k = 0; k < idx.Count && !inside; k++)
                    {
                        int ip = idx[k];
                        if (ip == ia || ip == ib || ip == ic) continue;
                        inside = InTri(pts[ip], A, B, C);
                    }
                    if (inside) continue;
                    res.Add(ia); res.Add(ib); res.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
    }

    /// Collects triangles into big meshes (one per material) so thousands of shapes draw cheaply.
    public class GHMeshBatch
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();
        readonly List<Color> col = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        bool hasUV;
        readonly string name;
        readonly Transform parent;
        readonly Material mat;
        readonly bool collider;
        public readonly List<GameObject> Built = new List<GameObject>();

        public GHMeshBatch(string name, Transform parent, Material mat, bool collider)
        {
            this.name = name; this.parent = parent; this.mat = mat; this.collider = collider;
        }

        public int Count { get { return v.Count; } }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color k)
        {
            if (v.Count > 60000) Flush();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            col.Add(k); col.Add(k); col.Add(k);
            uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// Textured triangle: ua, ub, uc are the texture coordinates of a, b, c
        public void TriUV(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Tri(a, b, c, Color.white);
            int n = uv.Count;
            uv[n - 3] = ua; uv[n - 2] = ub; uv[n - 1] = uc;
            hasUV = true;
        }

        public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            TriUV(a, b, c, ua, ub, uc); TriUV(a, c, d, ua, uc, ud);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { Tri(a, b, c, k); Tri(a, c, d, k); }

        public void Flush()
        {
            if (v.Count == 0) return;
            var m = new Mesh();
            m.name = name;
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetColors(col);
            if (hasUV) m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            var g = GHMesh.MeshObj(name, parent, m, mat, Vector3.zero, Vector3.one);
            if (collider) g.AddComponent<MeshCollider>().sharedMesh = m;
            Built.Add(g);
            v.Clear(); t.Clear(); col.Clear(); uv.Clear();
        }
    }

    // ------------------------------------------------------------------ levels
    public class LevelDef
    {
        public int id;
        public bool real;
        public string name, sub;
        public int gifts, stars, clocks;
        public float time;
        // Christmas village: ring between r0 and r1 (metres), optional limits on z
        public float r0, r1, zAbsMax = -1f, zMax = 9999f;
        public Vector2 start;
        // Real Legon: landmark keys to centre on (first one found) and the hunt radius
        public string[] landmarks;
        public float radius;
        // Activities in order (see GHActivities): "gifts", "rings:8", "trees:4", "deliver:2", "elves:4", "snow:6"
        public string[] tasks;
    }

    public static class GHLevels
    {
        public static readonly LevelDef[] All =
        {
            new LevelDef { id = 1, name = "Tree Square", sub = "Warm up around the great Christmas tree", gifts = 8, stars = 0, clocks = 1, time = 95, r0 = 9, r1 = 40, start = new Vector2(0, 30) , tasks = new[] { "trees:4", "gifts" } },
            new LevelDef { id = 2, real = true, name = "Balme Library", sub = "The real campus: around the main library", landmarks = new[] { "balme", "greathall" }, radius = 130, gifts = 8, stars = 1, clocks = 1, time = 130 , tasks = new[] { "rings:8", "gifts" } },
            new LevelDef { id = 3, name = "Ice Lake & Fairground", sub = "Skate west, ride east", gifts = 10, stars = 1, clocks = 2, time = 125, r0 = 20, r1 = 100, zAbsMax = 24, start = new Vector2(0, 30) , tasks = new[] { "elves:4", "gifts" } },
            new LevelDef { id = 4, name = "Santa's Workshop", sub = "The north side: workshop, ice castle and ski slope", gifts = 12, stars = 1, clocks = 2, time = 165, r0 = 25, r1 = 100, zMax = -10, start = new Vector2(0, -30) , tasks = new[] { "deliver:2", "snow:6", "gifts" } },
            new LevelDef { id = 5, name = "The Whole Valley", sub = "Every corner of the village", gifts = 15, stars = 2, clocks = 3, time = 190, r0 = 8, r1 = 105, start = new Vector2(0, 40) , tasks = new[] { "trees:5", "elves:5", "gifts" } },
            new LevelDef { id = 6, real = true, name = "The Great Hall", sub = "Up on Legon Hill", landmarks = new[] { "greathall", "balme" }, radius = 140, gifts = 10, stars = 1, clocks = 2, time = 150 , tasks = new[] { "snow:6", "gifts" } },
            new LevelDef { id = 7, real = true, name = "Commonwealth Hall", sub = "Vandal City", landmarks = new[] { "fairground", "icelake", "balme" }, radius = 150, gifts = 12, stars = 1, clocks = 2, time = 175 , tasks = new[] { "deliver:3", "gifts" } },
            new LevelDef { id = 8, real = true, name = "Akuafo & Legon Hall", sub = "Akuafo Hall and Legon Hall", landmarks = new[] { "workshop", "icelake", "balme" }, radius = 165, gifts = 15, stars = 2, clocks = 3, time = 195 , tasks = new[] { "elves:5", "deliver:2", "gifts" } },
            new LevelDef { id = 9, real = true, name = "Main Gate", sub = "Down University Avenue", landmarks = new[] { "archway", "avenue", "jqb" }, radius = 150, gifts = 12, stars = 1, clocks = 2, time = 190 , tasks = new[] { "rings:10", "deliver:2", "gifts" } },
            new LevelDef { id = 10, real = true, name = "Night Market", sub = "Around the market", landmarks = new[] { "market", "oval" }, radius = 140, gifts = 12, stars = 1, clocks = 2, time = 190 , tasks = new[] { "snow:8", "elves:4", "gifts" } },
            new LevelDef { id = 11, real = true, name = "Athletic Oval & Stadium", sub = "Laps around the sports fields", landmarks = new[] { "oval", "stadium" }, radius = 170, gifts = 14, stars = 2, clocks = 3, time = 205 , tasks = new[] { "rings:12", "snow:6", "gifts" } },
            new LevelDef { id = 12, real = true, name = "Botanical Gardens", sub = "The final hunt", landmarks = new[] { "gardens" }, radius = 180, gifts = 16, stars = 2, clocks = 3, time = 250 , tasks = new[] { "rings:10", "deliver:3", "elves:5", "gifts" } },
        };

        public const int GiftPoints = 100, StarPoints = 500, ClockPoints = 50, TimeBonus = 20, ComboMax = 5;
        public const float ComboWindow = 4f, ClockSeconds = 8f;

        public static LevelDef Get(int id)
        {
            foreach (var l in All) if (l.id == id) return l;
            return All[0];
        }
    }

    // ------------------------------------------------------------------ sound (generated, nothing to licence)
    public static class GHSfx
    {
        static AudioSource sfx, music;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sfx = null; music = null; clips.Clear(); }
        const int Rate = 44100;

        public static void Init(GameObject host)
        {
            sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.22f;
            Make("gift", new[] { 784f, 1175f }, 0.09f, 0.16f, 2);
            Make("star", new[] { 880f, 1109f, 1319f, 1760f }, 0.07f, 0.24f, 0);
            Make("clock", new[] { 988f, 1319f }, 0.1f, 0.14f, 1);
            Make("beep", new[] { 523f }, 0.18f, 0.16f, 1);
            Make("go", new[] { 1046f }, 0.4f, 0.35f, 1);
            Make("tick", new[] { 1500f }, 0.05f, 0.04f, 1);
            Make("jump", new[] { 330f, 495f }, 0.05f, 0.09f, 2);
            Make("land", new[] { 180f }, 0.06f, 0.08f, 2);
            Make("win", new[] { 523f, 659f, 784f, 1046f, 784f, 1046f }, 0.12f, 0.3f, 2);
            Make("lose", new[] { 523f, 466f, 415f, 349f }, 0.18f, 0.35f, 3);
            Make("click", new[] { 1200f }, 0.03f, 0.04f, 1);
            UseWingsSounds();
            // shooter sounds, synthesised: noise bursts through a falling low-pass filter plus a low thump
            Shot("rifle", 0.32f, 0.55f, 70f, 0.9f);
            Shot("pistol", 0.22f, 0.45f, 110f, 0.75f);
            Shot("shotgun", 0.5f, 0.35f, 55f, 1f);
            Shot("enemy", 0.28f, 0.25f, 80f, 0.45f);
            Shot("boom", 1.3f, 0.12f, 38f, 1f);
            Shot("impact", 0.08f, 0.7f, 0f, 0.35f);
            Make("hit", new[] { 1800f }, 0.02f, 0.05f, 1);
            Make("hurt", new[] { 220f, 180f }, 0.05f, 0.12f, 3);
            Make("reload", new[] { 900f, 600f, 1300f }, 0.18f, 0.05f, 1);
            Make("empty", new[] { 2400f }, 0.02f, 0.03f, 1);
            music.clip = JingleLoop();
        }

        // The +1 Wings sound set (original sounds, no licence needed) in Resources/SFX replaces the
        // generated blips where a file is present; the generated ones stay as the fallback.
        static readonly string[,] WingsSounds =
        {
            { "gift", "coin" }, { "star", "ring" }, { "clock", "power_gain" },
            { "beep", "countdown" }, { "go", "race_go" }, { "tick", "ui_hover" },
            { "jump", "train_hit" }, { "land", "land" }, { "win", "level_up" },
            { "finale", "victory" }, { "lose", "deny" }, { "click", "ui_click" },
            { "unlock", "unlock" }, { "map", "whoosh" }, { "target", "notify" },
        };

        static void UseWingsSounds()
        {
            for (int i = 0; i < WingsSounds.GetLength(0); i++)
            {
                var c = Resources.Load<AudioClip>("SFX/" + WingsSounds[i, 1]);
                if (c != null) clips[WingsSounds[i, 0]] = c;
            }
        }

        public static bool MusicOn
        {
            get { return music != null && music.isPlaying; }
            set { if (music == null) return; if (value && !music.isPlaying) music.Play(); else if (!value) music.Stop(); }
        }

        public static void Play(string name, float pitch = 1f, float vol = 1f)
        {
            AudioClip c;
            if (sfx == null || !clips.TryGetValue(name, out c)) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(c, vol);
        }

        static float Wave(int type, float ph)
        {
            float s = Mathf.Sin(ph * Mathf.PI * 2f);
            if (type == 1) return s >= 0 ? 0.6f : -0.6f;                       // square
            if (type == 2) return 1f - 4f * Mathf.Abs(Mathf.Repeat(ph + 0.25f, 1f) - 0.5f); // triangle
            if (type == 3) return 2f * Mathf.Repeat(ph, 1f) - 1f;              // saw
            return s;
        }

        static void Shot(string name, float dur, float bright, float thump, float vol)
        {
            int total = Mathf.CeilToInt(dur * Rate);
            var data = new float[total];
            var rnd = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t / (dur * 0.22f));
                float a = Mathf.Lerp(bright, 0.04f, Mathf.Clamp01(t / dur));
                lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * a;
                float body = thump > 0f ? Mathf.Sin(2f * Mathf.PI * thump * t * (1f - t * 0.6f)) * Mathf.Exp(-t / (dur * 0.3f)) : 0f;
                data[i] = Mathf.Clamp((lp * 1.6f + body * 0.8f) * env * vol, -1f, 1f);
            }
            var clip = AudioClip.Create(name, total, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        /// Plays a sound from a point in the world (enemy gunfire, explosions)
        public static void PlayAt(string name, Vector3 at, float vol = 1f)
        {
            AudioClip c;
            if (!clips.TryGetValue(name, out c)) return;
            AudioSource.PlayClipAtPoint(c, at, vol);
        }

        static void Make(string name, float[] notes, float step, float dur, int type)
        {
            int total = Mathf.CeilToInt((step * (notes.Length - 1) + dur + 0.05f) * Rate);
            var data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(step * n * Rate), len = Mathf.RoundToInt(dur * Rate);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float tt = (float)i / Rate;
                    float env = Mathf.Min(1f, tt / 0.01f) * Mathf.Exp(-tt / (dur * 0.35f));
                    data[start + i] += Wave(type, notes[n] * tt) * env * 0.35f;
                }
            }
            var clip = AudioClip.Create(name, total, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        // "Jingle Bells" (James Lord Pierpont, 1857 - public domain), soft music-box loop.
        static AudioClip JingleLoop()
        {
            int[] mel = { 64, 64, 64, 0, 64, 64, 64, 0, 64, 67, 60, 62, 64, 0, 0, 0, 65, 65, 65, 65, 65, 64, 64, 64, 64, 62, 62, 64, 62, 0, 67, 0,
                          64, 64, 64, 0, 64, 64, 64, 0, 64, 67, 60, 62, 64, 0, 0, 0, 65, 65, 65, 65, 65, 64, 64, 64, 67, 67, 65, 62, 60, 0, 0, 0 };
            int[] bass = { 48, 55, 48, 55, 53, 48, 50, 55, 48, 55, 48, 55, 53, 48, 43, 48 };
            float beat = 0.24f;
            int total = Mathf.RoundToInt(mel.Length * beat * Rate);
            var data = new float[total];
            for (int n = 0; n < mel.Length; n++)
            {
                int start = Mathf.RoundToInt(n * beat * Rate);
                AddNote(data, start, mel[n], beat * 1.6f, 0.16f, 0);
                if (n % 4 == 0) AddNote(data, start, bass[(n / 4) % bass.Length], beat * 3.5f, 0.1f, 2);
            }
            var clip = AudioClip.Create("jingle", total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void AddNote(float[] data, int start, int midi, float dur, float vol, int type)
        {
            if (midi <= 0) return;
            float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            int len = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < len; i++)
            {
                int k = (start + i) % data.Length;
                float tt = (float)i / Rate;
                float env = Mathf.Min(1f, tt / 0.005f) * Mathf.Exp(-tt / (dur * 0.3f));
                data[k] += (Wave(type, f * tt) + 0.3f * Wave(0, f * 2f * tt)) * env * vol;
            }
        }
    }

    // ------------------------------------------------------------------ scores
    [Serializable]
    public class ScoreEntry
    {
        public string name;
        public int score;
        public int level;
        public int levels;
        public int gifts;
        public int seconds;
        public string date;
    }

    [Serializable] class ScoreList { public List<ScoreEntry> scores = new List<ScoreEntry>(); }
    [Serializable] class RankReply { public bool ok; public int rank; public string error; }

    public static class GHScores
    {
        const string Key = "gh-scores-v1";

        public static bool Online { get { return !string.IsNullOrEmpty(GHConfig.LeaderboardUrl); } }

        public static List<ScoreEntry> Local()
        {
            string s = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(s)) return new List<ScoreEntry>();
            try
            {
                var l = JsonUtility.FromJson<ScoreList>(s);
                return l != null && l.scores != null ? l.scores : new List<ScoreEntry>();
            }
            catch (Exception) { return new List<ScoreEntry>(); }
        }

        public static int SaveLocal(ScoreEntry e)
        {
            var list = Local();
            list.Add(e);
            list.Sort((a, b) => b.score.CompareTo(a.score));
            if (list.Count > 20) list.RemoveRange(20, list.Count - 20);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new ScoreList { scores = list }));
            PlayerPrefs.Save();
            return list.IndexOf(e) + 1;
        }

        static string Url(string path) { return GHConfig.LeaderboardUrl.TrimEnd('/') + path; }

        public static IEnumerator Top(int limit, Action<List<ScoreEntry>, bool> done)
        {
            if (!Online) { done(Local(), false); yield break; }
            using (var req = UnityWebRequest.Get(Url("/scores?limit=" + limit)))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    ScoreList l = null;
                    try { l = JsonUtility.FromJson<ScoreList>(req.downloadHandler.text); } catch (Exception) { }
                    if (l != null && l.scores != null) { done(l.scores, true); yield break; }
                }
                done(Local(), false);
            }
        }

        public static IEnumerator Submit(ScoreEntry e, Action<int, bool> done)
        {
            int localRank = SaveLocal(e);
            if (!Online) { done(localRank, false); yield break; }
            using (var req = new UnityWebRequest(Url("/scores"), "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(e)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    RankReply r = null;
                    try { r = JsonUtility.FromJson<RankReply>(req.downloadHandler.text); } catch (Exception) { }
                    if (r != null && r.ok) { done(r.rank, true); yield break; }
                }
                done(localRank, false);
            }
        }
    }

    /// Level unlocks and best scores, kept on the device.
    public static class GHProgress
    {
        public static int Unlocked
        {
            get { return Mathf.Max(1, PlayerPrefs.GetInt("gh-unlocked", 1)); }
            set { PlayerPrefs.SetInt("gh-unlocked", value); PlayerPrefs.Save(); }
        }
        public static int Best(int level) { return PlayerPrefs.GetInt("gh-best-" + level, 0); }
        public static void SetBest(int level, int score)
        {
            if (score > Best(level)) { PlayerPrefs.SetInt("gh-best-" + level, score); PlayerPrefs.Save(); }
        }
        public static string Name
        {
            get { return PlayerPrefs.GetString("gh-name", ""); }
            set { PlayerPrefs.SetString("gh-name", value); PlayerPrefs.Save(); }
        }
    }
}

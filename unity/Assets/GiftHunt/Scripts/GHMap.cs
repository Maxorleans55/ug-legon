// Gift Hunt - campus map and navigation for the real Legon levels:
// a top-down map drawn once from legon-campus.json, shown turning inside the radar (minimap),
// a full campus map on M (or the Map button), and an on-screen marker that leads to a chosen landmark.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHMap
    {
        const int N = 1024;
        GHLegon campus;
        Texture2D tex;
        float minX, minZ, size;

        RectTransform radar, miniRt, fullRoot, fullMap, fullYou, marker, markerArrow, root;
        Text markerText, fullTitle;
        readonly List<Image> fullDots = new List<Image>();
        readonly List<string> targets = new List<string>();
        int targetIndex;
        bool fullOpen;
        Font font;
        Sprite circle;

        public bool FullOpen { get { return fullOpen; } }
        public string TargetKey { get { return targets.Count > 0 ? targets[targetIndex] : null; } }

        // ------------------------------------------------------------- set up
        public void Build(GHUI ui, GHLegon c)
        {
            campus = c;
            root = ui.Root;
            radar = ui.RadarRect;
            font = ui.UIFont;
            circle = ui.CircleSprite;
            Bounds();
            tex = Render();

            // minimap inside the round radar
            if (radar.GetComponent<Mask>() == null) radar.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var mg = new GameObject("Campus Minimap", typeof(RectTransform), typeof(RawImage));
            miniRt = mg.GetComponent<RectTransform>();
            miniRt.SetParent(radar, false);
            miniRt.SetAsFirstSibling();
            miniRt.anchorMin = miniRt.anchorMax = new Vector2(0.5f, 0.5f);
            var raw = mg.GetComponent<RawImage>();
            raw.texture = tex; raw.color = new Color(1f, 1f, 1f, 0.85f); raw.raycastTarget = false;
            mg.SetActive(false);

            BuildFull();
            BuildMarker();

            foreach (var key in new[] { "balme", "square", "greathall", "fairground", "icelake", "workshop", "icecastle", "skislope", "jqb", "archway", "avenue", "cafeteria", "oval", "market", "stadium", "gardens" })
                if (campus.Landmarks.ContainsKey(key)) targets.Add(key);
            foreach (var key in campus.Landmarks.Keys) if (!targets.Contains(key)) targets.Add(key);
        }

        void Bounds()
        {
            var t = campus.Data.terrain;
            float x1 = t.x0 + (t.nx - 1) * t.step;
            float zTop = -t.z0, zBot = -(t.z0 + (t.nz - 1) * t.step);
            size = Mathf.Max(x1 - t.x0, zTop - zBot);
            minX = (t.x0 + x1) * 0.5f - size * 0.5f;
            minZ = (zTop + zBot) * 0.5f - size * 0.5f;
        }

        Vector2 ToUV(Vector3 p) { return new Vector2((p.x - minX) / size, (p.z - minZ) / size); }
        Vector2 ToPx(float x, float zUnity) { return new Vector2((x - minX) / size * N, (zUnity - minZ) / size * N); }

        // ------------------------------------------------------------- drawing the campus once
        Texture2D Render()
        {
            var px = new Color32[N * N];
            var grass = new Color32(86, 128, 70, 255);
            for (int i = 0; i < px.Length; i++) px[i] = grass;
            var d = campus.Data;
            if (d.areas != null)
                foreach (var kind in new[] { "park", "market", "stadium", "track", "pitch" })
                {
                    var col = AreaColor(kind);
                    foreach (var a in d.areas) if (a.k == kind) Fill(px, Ring(a.p), col);
                }
            if (d.roads != null)
                foreach (var r in d.roads)
                {
                    if (r.p == null || r.p.Length < 4) continue;
                    bool major = r.w >= 4f;
                    var col = major ? new Color32(236, 232, 220, 255) : new Color32(200, 186, 150, 255);
                    float rad = Mathf.Max(major ? 1.4f : 0.7f, r.w * 0.5f / size * N);
                    var pts = Ring(r.p);
                    for (int i = 0; i + 1 < pts.Count; i++) Line(px, pts[i], pts[i + 1], rad, col);
                }
            if (d.buildings != null)
            {
                var wall = new Color32(92, 96, 108, 255);
                foreach (var b in d.buildings) if (b.p != null && b.p.Length >= 6) Fill(px, Ring(b.p), wall);
            }
            if (d.avenue != null)
            {
                var pts = Ring(d.avenue);
                for (int i = 0; i + 1 < pts.Count; i++) Line(px, pts[i], pts[i + 1], 2.4f, new Color32(255, 214, 90, 255));
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 2;
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Color32 AreaColor(string kind)
        {
            switch (kind)
            {
                case "pitch": return new Color32(96, 168, 82, 255);
                case "track": return new Color32(186, 92, 70, 255);
                case "stadium": return new Color32(160, 156, 150, 255);
                case "market": return new Color32(196, 168, 120, 255);
                default: return new Color32(70, 120, 62, 255);
            }
        }

        // converter points are x, z-south pairs; flip to Unity z then to pixels
        List<Vector2> Ring(float[] p)
        {
            var list = new List<Vector2>(p.Length / 2);
            for (int i = 0; i + 1 < p.Length; i += 2) list.Add(ToPx(p[i], -p[i + 1]));
            return list;
        }

        static void Fill(Color32[] px, List<Vector2> poly, Color32 col)
        {
            int n = poly.Count;
            if (n < 3) return;
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in poly) { y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            int r0 = Mathf.Max(0, Mathf.CeilToInt(y0 - 0.5f)), r1 = Mathf.Min(N - 1, Mathf.FloorToInt(y1 - 0.5f));
            var xs = new List<float>();
            for (int row = r0; row <= r1; row++)
            {
                float y = row + 0.5f;
                xs.Clear();
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    var a = poly[i]; var b = poly[j];
                    if ((a.y > y) != (b.y > y)) xs.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int c0 = Mathf.Max(0, Mathf.CeilToInt(xs[k] - 0.5f)), c1 = Mathf.Min(N - 1, Mathf.FloorToInt(xs[k + 1] - 0.5f));
                    int baseIdx = row * N;
                    for (int c = c0; c <= c1; c++) px[baseIdx + c] = col;
                }
            }
        }

        static void Line(Color32[] px, Vector2 a, Vector2 b, float r, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r)), x1 = Mathf.Min(N - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r)), y1 = Mathf.Min(N - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r));
            var ab = b - a;
            float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude), r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    if ((a + ab * t - p).sqrMagnitude <= r2) px[y * N + x] = col;
                }
        }

        // ------------------------------------------------------------- full map
        void BuildFull()
        {
            var g = new GameObject("Campus Map", typeof(RectTransform), typeof(Image));
            fullRoot = g.GetComponent<RectTransform>();
            fullRoot.SetParent(root, false);
            fullRoot.anchorMin = fullRoot.anchorMax = new Vector2(0.5f, 0.5f);
            fullRoot.sizeDelta = new Vector2(640, 680);
            fullRoot.anchoredPosition = new Vector2(0, -10);
            var bg = g.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.06f, 0.14f, 0.94f);
            bg.raycastTarget = false;

            fullTitle = Label(fullRoot, "UNIVERSITY OF GHANA, LEGON  ·  M to close  ·  N next landmark", 15, new Color(0.95f, 0.82f, 0.48f), FontStyle.Bold);
            Place(fullTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(620, 24));

            var mg = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            fullMap = mg.GetComponent<RectTransform>();
            fullMap.SetParent(fullRoot, false);
            Place(fullMap, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(600, 600));
            var raw = mg.GetComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;

            foreach (var kv in campus.Landmarks)
            {
                var uv = ToUV(kv.Value);
                var pin = Img(fullMap, "Pin " + kv.Key, new Color(1f, 0.83f, 0.3f), circle);
                Place(pin, Vector2.zero, Vector2.zero, new Vector2(10, 10));
                pin.anchoredPosition = new Vector2(uv.x * 600f, uv.y * 600f);
                string name = campus.LandmarkNames[kv.Key] + (campus.Approximate.Contains(kv.Key) ? " (approx.)" : "");
                var label = Label(fullMap, name, 12, Color.white, FontStyle.Bold);
                label.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
                Place(label.rectTransform, Vector2.zero, pin.anchoredPosition + new Vector2(0, 13), new Vector2(200, 18));
            }
            for (int i = 0; i < 24; i++)
            {
                var dot = Img(fullMap, "Gift", Color.white, circle);
                Place(dot.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero, new Vector2(8, 8));
                fullDots.Add(dot.GetComponent<Image>());
            }
            fullYou = Img(fullMap, "You", new Color(0.43f, 0.9f, 1f), null);
            Place(fullYou, Vector2.zero, Vector2.zero, new Vector2(10, 16));
            var tip = Img(fullYou, "Tip", Color.white, null);
            Place(tip, new Vector2(0.5f, 1f), new Vector2(0, -3), new Vector2(6, 6));
            fullRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------- landmark marker
        void BuildMarker()
        {
            marker = new GameObject("Landmark Marker", typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(root, false);
            marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(240, 60);
            markerArrow = Img(marker, "Arrow", new Color(1f, 0.83f, 0.3f), null);
            Place(markerArrow, new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(16, 16));
            markerArrow.localRotation = Quaternion.Euler(0, 0, 45);
            markerText = Label(marker, "", 16, Color.white, FontStyle.Bold);
            markerText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            Place(markerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(240, 24));
            marker.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------- per frame
        public void SetTarget(string key)
        {
            int i = targets.IndexOf(key);
            if (i >= 0) targetIndex = i;
        }

        public void NextTarget() { if (targets.Count > 0) targetIndex = (targetIndex + 1) % targets.Count; }

        public void ToggleFull() { fullOpen = !fullOpen; }

        public void Destroy()
        {
            if (miniRt != null) UnityEngine.Object.Destroy(miniRt.gameObject);
            if (fullRoot != null) UnityEngine.Object.Destroy(fullRoot.gameObject);
            if (marker != null) UnityEngine.Object.Destroy(marker.gameObject);
            if (tex != null) UnityEngine.Object.Destroy(tex);
        }

        public void Hide()
        {
            fullOpen = false;
            if (miniRt != null) miniRt.gameObject.SetActive(false);
            if (fullRoot != null) fullRoot.gameObject.SetActive(false);
            if (marker != null) marker.gameObject.SetActive(false);
        }

        /// gifts: world positions with the pickup type in w (0 gift, 1 star, 2 clock)
        public void Tick(Camera cam, Vector3 player, float playerYaw, float camYaw, float radarRange, List<Vector4> gifts)
        {
            // minimap: the player sits at the radar centre, the map turns with the camera
            float R = radar.rect.width * 0.5f;
            float ui = size / radarRange * (R - 10f);
            miniRt.gameObject.SetActive(true);
            miniRt.sizeDelta = new Vector2(ui, ui);
            var uv = ToUV(player);
            miniRt.pivot = uv;
            miniRt.anchoredPosition = Vector2.zero;
            miniRt.localRotation = Quaternion.Euler(0, 0, camYaw);

            // full map
            fullRoot.gameObject.SetActive(fullOpen);
            if (fullOpen)
            {
                fullYou.anchoredPosition = new Vector2(uv.x * 600f, uv.y * 600f);
                fullYou.localRotation = Quaternion.Euler(0, 0, -playerYaw);
                for (int i = 0; i < fullDots.Count; i++)
                {
                    if (i >= gifts.Count) { fullDots[i].gameObject.SetActive(false); continue; }
                    var g = gifts[i];
                    var guv = ToUV(new Vector3(g.x, 0, g.z));
                    fullDots[i].gameObject.SetActive(true);
                    fullDots[i].rectTransform.anchoredPosition = new Vector2(guv.x * 600f, guv.y * 600f);
                    fullDots[i].color = g.w > 1.5f ? GHPalette.Clock : g.w > 0.5f ? GHPalette.Star : new Color(1f, 0.42f, 0.5f);
                }
            }

            // marker on screen, or pinned to the edge when the landmark is off screen
            Vector3 target;
            string key = TargetKey;
            if (key == null || cam == null || !campus.Landmarks.TryGetValue(key, out target)) { marker.gameObject.SetActive(false); return; }
            marker.gameObject.SetActive(!fullOpen);
            var world = target + Vector3.up * 12f;
            float dist = new Vector2(target.x - player.x, target.z - player.z).magnitude;
            string name = campus.LandmarkNames[key] + (campus.Approximate.Contains(key) ? " (approx.)" : "");
            markerText.text = name + "  " + Mathf.RoundToInt(dist) + " m";
            var sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) sp = new Vector3(Screen.width - sp.x, Screen.height - sp.y, 0f);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
            var half = root.rect.size * 0.5f - new Vector2(130f, 70f);
            bool off = behind || Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y;
            if (off)
            {
                var dir = local.sqrMagnitude < 1f ? Vector2.down : local.normalized;
                float k = Mathf.Min(Mathf.Abs(dir.x) > 1e-3f ? half.x / Mathf.Abs(dir.x) : float.MaxValue, Mathf.Abs(dir.y) > 1e-3f ? half.y / Mathf.Abs(dir.y) : float.MaxValue);
                local = dir * k;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                markerArrow.localRotation = Quaternion.Euler(0, 0, ang + 45f);
                markerArrow.anchoredPosition = dir * 22f;
            }
            else
            {
                markerArrow.localRotation = Quaternion.Euler(0, 0, -135f + 180f);
                markerArrow.anchoredPosition = new Vector2(0, -16);
            }
            marker.anchoredPosition = local;
        }

        // ------------------------------------------------------------- small UI helpers
        RectTransform Img(Transform parent, string name, Color c, Sprite s)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = g.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = g.GetComponent<Image>();
            img.color = c; img.raycastTarget = false;
            if (s != null) img.sprite = s;
            return rt;
        }

        Text Label(Transform parent, string s, int size, Color c, FontStyle style)
        {
            var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
            g.transform.SetParent(parent, false);
            var t = g.GetComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 sz)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sz;
        }
    }
}

// Gift Hunt - the Christmas village, built from code (metres; plaza at the origin, +z is south toward the archway).
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public class GHVillage
    {
        public Transform Root;
        public const float Bound = 108f;
        readonly System.Random rnd = new System.Random(1225);
        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Vector3> busy = new List<Vector3>();   // x, z, radius of built-up zones (keeps pines out)

        class Walker { public GHCharacter c; public Vector3 center; public float radius, angle, speed; }

        float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        public void Build()
        {
            Root = new GameObject("Christmas Village").transform;
            var snow = GHMat.Lit(GHPalette.Snow, 0.3f);
            // Ground and an invisible wall around the valley
            GHMesh.Box(Root, new Vector3(0, -0.5f, 0), new Vector3(420, 1, 420), snow).name = "Ground";
            for (int i = 0; i < 72; i++)
            {
                float a = i * Mathf.PI * 2f / 72f;
                var w = new GameObject("Edge");
                w.transform.SetParent(Root, false);
                w.transform.localPosition = new Vector3(Mathf.Cos(a) * (Bound + 3f), 4f, Mathf.Sin(a) * (Bound + 3f));
                w.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                w.AddComponent<BoxCollider>().size = new Vector3(2f, 8f, 11f);
            }

            Plaza();
            HouseRings();
            Boulevard();
            IceLake(new Vector3(-80, 0, 0));
            Fairground(new Vector3(80, 0, 0));
            Workshop(new Vector3(0, 0, -82));
            IceCastle(new Vector3(-64, 0, -64));
            SkiSlope(new Vector3(64, 0, -66));
            Windmill(new Vector3(-64, 0, 64));
            Gingerbread(new Vector3(64, 0, 64));
            Pines();
            Mountains();
            Stars();
            Villagers();
        }

        // ------------------------------------------------------------- centre
        void Plaza()
        {
            busy.Add(new Vector3(0, 0, 40));
            GHMesh.Cyl(Root, new Vector3(0, -0.02f, 0), 24f, 0.06f, GHMat.Lit(GHPalette.Stone, 0.25f), false).name = "Plaza";
            GHMesh.Cyl(Root, Vector3.zero, 4.6f, 0.6f, GHMat.Lit(GHPalette.Timber)).name = "Tree Planter";
            var tree = new GameObject("Christmas Tree").transform;
            tree.SetParent(Root, false);
            GHMesh.Cyl(tree, new Vector3(0, 0.6f, 0), 0.6f, 2.2f, GHMat.Lit(GHPalette.Timber), false);
            var pine = GHMat.Lit(GHPalette.Pine);
            var cone = GHMesh.Cone(10);
            for (int i = 0; i < 5; i++)
            {
                float r = 4.3f - i * 0.75f;
                GHMesh.MeshObj("Tier", tree, cone, pine, new Vector3(0, 2.0f + i * 2.1f, 0), new Vector3(r, 3.3f, r), i * 17f);
            }
            var col = tree.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 6.5f, 0); col.radius = 3.6f; col.height = 13f;
            string[] bulbHex = { "#FF4D5E", "#FFD34D", "#5EC8FF", "#9BFF7A", "#FF9F43", "#F78CFF" };
            for (int i = 0; i < 60; i++)
            {
                float h = R(0.1f, 0.95f);
                float r = Mathf.Lerp(4.2f, 0.6f, h) + 0.05f;
                float a = R(0, Mathf.PI * 2f);
                var c = GHPalette.Hex(bulbHex[i % bulbHex.Length]);
                GHMesh.Ball(tree, new Vector3(Mathf.Cos(a) * r, 2.3f + h * 10.5f, Mathf.Sin(a) * r), 0.16f, GHMat.Glow(c));
            }
            var star = GHMesh.Box(tree, new Vector3(0, 13.6f, 0), Vector3.one * 0.9f, GHMat.Glow(GHPalette.Star), false);
            star.transform.localRotation = Quaternion.Euler(45, 0, 45);
            Light(tree, new Vector3(0, 13.5f, 0), new Color(1f, 0.8f, 0.45f), 4f, 34f);
            // Benches and lamps around the square
            var wood = GHMat.Lit(GHPalette.Wall);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 13f, 0, Mathf.Sin(a) * 13f);
                GHMesh.Box(Root, p + Vector3.up * 0.25f, new Vector3(2.6f, 0.5f, 0.7f), wood, true, -a * Mathf.Rad2Deg + 90f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Lamp(new Vector3(Mathf.Cos(a) * 19f, 0, Mathf.Sin(a) * 19f), true);
            }
        }

        void HouseRings()
        {
            Ring(32f, 22.5f, 11f, 6.5f);
            Ring(50f, 15f, 8f, 7f);
            // villagers walk the promenade between the rings
        }

        void Ring(float radius, float stepDeg, float streetGap, float depth)
        {
            for (float deg = stepDeg / 2f; deg < 360f; deg += stepDeg)
            {
                float m = Mathf.Repeat(deg, 90f);
                if (m < streetGap || m > 90f - streetGap) continue;
                float a = deg * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                float face = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;   // front (+z) toward the plaza
                House(pos, face, R(5.5f, 7.5f), R(4f, 6.2f), depth, (int)(deg / stepDeg) % 2 == 0 ? GHPalette.WallLight : GHPalette.Wall, false);
            }
        }

        void Boulevard()
        {
            busy.Add(new Vector3(0, 70, 14));
            GHMesh.Box(Root, new Vector3(0, 0.01f, 66), new Vector3(9, 0.04f, 84), GHMat.Lit(GHPalette.Stone, 0.25f), false).name = "Boulevard";
            var post = GHMat.Lit(GHPalette.RoofEdge);
            GHMesh.Box(Root, new Vector3(-6.5f, 4f, 72), new Vector3(1.6f, 8f, 1.6f), post);
            GHMesh.Box(Root, new Vector3(6.5f, 4f, 72), new Vector3(1.6f, 8f, 1.6f), post);
            GHMesh.Box(Root, new Vector3(0, 8.6f, 72), new Vector3(15f, 1.6f, 1.2f), post, false);
            GHMesh.Box(Root, new Vector3(0, 8.6f, 71.35f), new Vector3(12.5f, 1.1f, 0.1f), GHMat.Glow(new Color(1f, 0.85f, 0.45f)), false);
            var sign = new GameObject("Archway Banner");
            sign.transform.SetParent(Root, false);
            sign.transform.localPosition = new Vector3(0, 8.6f, 71.25f);
            var tm = sign.AddComponent<TextMesh>();
            tm.text = "MERRY CHRISTMAS";
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            tm.fontSize = 64; tm.characterSize = 0.1f; tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.55f, 0.1f, 0.12f);
            for (float z = 30; z <= 104; z += 12)
            {
                Lamp(new Vector3(-5.6f, 0, z), z < 45f);
                Lamp(new Vector3(5.6f, 0, z), false);
            }
            for (int i = 0; i < 3; i++) Stall(new Vector3(-9.5f, 0, 82 + i * 7), 90f);
            for (int i = 0; i < 3; i++) Stall(new Vector3(9.5f, 0, 82 + i * 7), -90f);
        }

        // ------------------------------------------------------------- villages
        void IceLake(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 30));
            GHMesh.Cyl(Root, c + Vector3.up * 0.01f, 18f, 0.05f, GHMat.Lit(GHPalette.Ice, 0.92f), false).name = "Ice Lake";
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 15f) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Cos(a) * 25f, 0, Mathf.Sin(a) * 25f);
                House(p, Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg, 5f, 3.6f, 5f, GHPalette.WallLight, false);
            }
            for (int i = 0; i < 3; i++) Snowman(c + new Vector3(R(-8, 8), 0, 21f + i * 2f));
            for (int i = 0; i < 8; i++) AddWalker(c, R(6f, 15f), 0.35f);
        }

        void Fairground(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 30));
            GHMesh.Cyl(Root, c + Vector3.up * -0.01f, 26f, 0.05f, GHMat.Lit(new Color(0.42f, 0.36f, 0.34f), 0.2f), false);
            // Ferris wheel
            var wc = c + new Vector3(10, 0, -8);
            var steel = GHMat.Lit(new Color(0.85f, 0.86f, 0.9f), 0.5f);
            foreach (float sx in new[] { -1.4f, 1.4f })
            {
                var leg1 = GHMesh.Box(Root, wc + new Vector3(sx, 6.5f, -3f), new Vector3(0.5f, 13.5f, 0.5f), steel);
                leg1.transform.localRotation = Quaternion.Euler(-13f, 0, 0);
                var leg2 = GHMesh.Box(Root, wc + new Vector3(sx, 6.5f, 3f), new Vector3(0.5f, 13.5f, 0.5f), steel);
                leg2.transform.localRotation = Quaternion.Euler(13f, 0, 0);
            }
            var wheel = new GameObject("Ferris Wheel").transform;
            wheel.SetParent(Root, false);
            wheel.localPosition = wc + Vector3.up * 13f;
            wheel.localRotation = Quaternion.Euler(0, 90, 0);
            var rim = GHMat.Glow(new Color(1f, 0.8f, 0.4f));
            var cabins = new List<Transform>();
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f;
                var seg = GHMesh.Box(wheel, Quaternion.Euler(0, 0, a) * new Vector3(10f, 0, 0), new Vector3(0.35f, 2.7f, 0.35f), rim, false);
                seg.transform.localRotation = Quaternion.Euler(0, 0, a);
                if (i % 2 == 0)
                {
                    var spoke = GHMesh.Box(wheel, Quaternion.Euler(0, 0, a) * new Vector3(5f, 0, 0), new Vector3(10f, 0.15f, 0.15f), steel, false);
                    spoke.transform.localRotation = Quaternion.Euler(0, 0, a);
                    var cab = new GameObject("Cabin").transform;
                    cab.SetParent(wheel, false);
                    cab.localPosition = Quaternion.Euler(0, 0, a) * new Vector3(10f, 0, 0);
                    GHMesh.Box(cab, new Vector3(0, -1.1f, 0), new Vector3(1.6f, 1.4f, 1.6f), GHMat.Lit(GHPalette.Coats[(i / 2) % GHPalette.Coats.Length]), false);
                    cabins.Add(cab);
                }
            }
            var sp = wheel.gameObject.AddComponent<GHSpinner>();
            sp.axis = Vector3.forward; sp.degreesPerSecond = 9f; sp.keepUpright = cabins.ToArray();
            Light(Root, wc + Vector3.up * 13f, new Color(1f, 0.75f, 0.4f), 3f, 26f);
            // Carousel
            var cc = c + new Vector3(-8, 0, 10);
            GHMesh.Cyl(Root, cc, 6.5f, 0.5f, GHMat.Lit(GHPalette.Gold, 0.4f));
            GHMesh.Cyl(Root, cc, 0.4f, 6f, GHMat.Lit(GHPalette.Snow));
            var top = new GameObject("Carousel").transform;
            top.SetParent(Root, false);
            top.localPosition = cc;
            GHMesh.MeshObj("Roof", top, GHMesh.Cone(16), GHMat.Lit(GHPalette.GiftRed), new Vector3(0, 5.2f, 0), new Vector3(7.2f, 2.6f, 7.2f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 4.6f, 0, Mathf.Sin(a) * 4.6f);
                GHMesh.Cyl(top, p + Vector3.up * 0.5f, 0.07f, 4.8f, GHMat.Lit(GHPalette.Gold, 0.6f), false);
                GHMesh.Box(top, p + Vector3.up * 1.7f, new Vector3(0.5f, 0.9f, 1.5f), GHMat.Lit(GHPalette.Snow), false, -a * Mathf.Rad2Deg);
            }
            var cs = top.gameObject.AddComponent<GHSpinner>();
            cs.degreesPerSecond = 25f;
            for (int i = 0; i < 5; i++) Stall(c + new Vector3(-16 + i * 7f, 0, -16f), 0f);
            for (int i = 0; i < 10; i++) AddWalker(c, R(9f, 20f), 0.3f);
        }

        void Workshop(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 26));
            House(c, 0f, 22f, 9f, 13f, GHPalette.Wall, true);
            var gear = GHMesh.Cyl(Root, c + new Vector3(0, 13f, 6.7f), 2.2f, 0.3f, GHMat.Lit(GHPalette.Gold, 0.6f), false);
            gear.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var gs = gear.AddComponent<GHSpinner>(); gs.degreesPerSecond = 30f;
            for (int i = 0; i < 4; i++) CandyCane(c + new Vector3(-12 + i * 8f, 0, 10f));
            for (int i = 0; i < 4; i++)
            {
                var p = c + new Vector3(R(-18, 18), 0, R(10, 18));
                GHMesh.Box(Root, p + Vector3.up * 0.6f, new Vector3(1.2f, 1.2f, 1.2f), GHMat.Lit(GHPalette.Wraps[i % GHPalette.Wraps.Length]));
            }
            Light(Root, c + new Vector3(0, 3f, 8f), new Color(1f, 0.7f, 0.35f), 2.5f, 18f);
            for (int i = 0; i < 6; i++) AddWalker(c + new Vector3(0, 0, 14f), R(3f, 8f), 0.25f);
        }

        void IceCastle(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 20));
            var ice = GHMat.Lit(GHPalette.Ice, 0.85f);
            var iceRoof = GHMat.Lit(new Color(0.85f, 0.95f, 1f), 0.9f);
            float h = 8f;
            foreach (var p in new[] { new Vector2(-8, -8), new Vector2(8, -8), new Vector2(-8, 8), new Vector2(8, 8) })
            {
                var tp = c + new Vector3(p.x, 0, p.y);
                GHMesh.Cyl(Root, tp, 2.4f, 13f, ice);
                GHMesh.MeshObj("Spire", Root, GHMesh.Cone(8), iceRoof, tp + Vector3.up * 13f, new Vector3(2.9f, 5f, 2.9f));
            }
            GHMesh.Box(Root, c + new Vector3(0, h / 2f, -8), new Vector3(16, h, 1.5f), ice);
            GHMesh.Box(Root, c + new Vector3(-8, h / 2f, 0), new Vector3(1.5f, h, 16), ice);
            GHMesh.Box(Root, c + new Vector3(8, h / 2f, 0), new Vector3(1.5f, h, 16), ice);
            GHMesh.Box(Root, c + new Vector3(-5, h / 2f, 8), new Vector3(6, h, 1.5f), ice);
            GHMesh.Box(Root, c + new Vector3(5, h / 2f, 8), new Vector3(6, h, 1.5f), ice);
            GHMesh.Box(Root, c + new Vector3(0, h + 1.5f, 8), new Vector3(4.5f, 3f, 1.5f), ice, false);
            GHMesh.Cyl(Root, c, 4f, 15f, ice);
            GHMesh.MeshObj("Spire", Root, GHMesh.Cone(10), iceRoof, c + Vector3.up * 15f, new Vector3(4.6f, 8f, 4.6f));
            Light(Root, c + new Vector3(0, 6, 10), new Color(0.6f, 0.85f, 1f), 2.5f, 22f);
        }

        void SkiSlope(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 26));
            var s = GHMat.Lit(GHPalette.Snow, 0.4f);
            // A climbable ramp up to a lookout - the best view of the valley
            var ramp = GHMesh.Box(Root, c + new Vector3(0, 5.2f, 0), new Vector3(12f, 1f, 32f), s);
            ramp.transform.localRotation = Quaternion.Euler(19f, 0, 0);
            GHMesh.Box(Root, c + new Vector3(0, 5.6f, -19f), new Vector3(14f, 11.2f, 8f), s);
            var hut = GHMat.Lit(GHPalette.Wall);
            GHMesh.Box(Root, c + new Vector3(4f, 12.7f, -20f), new Vector3(4f, 3f, 4f), hut);
            for (int i = 0; i < 4; i++)
                GHMesh.Box(Root, c + new Vector3(9f, 2.5f + i * 2.6f, 12f - i * 9f), new Vector3(0.4f, 5f + i * 5.2f, 0.4f), GHMat.Lit(GHPalette.Stone), true);
            for (int i = 0; i < 10; i++) Pine(c + new Vector3(R(-14, -8), 0, R(-10, 14)), R(4, 7));
        }

        void Windmill(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 24));
            GHMesh.Cyl(Root, c, 3.2f, 11f, GHMat.Lit(GHPalette.WallLight));
            GHMesh.MeshObj("Cap", Root, GHMesh.Cone(10), GHMat.Lit(GHPalette.RoofEdge), c + Vector3.up * 11f, new Vector3(3.8f, 3.5f, 3.8f));
            var hub = new GameObject("Blades").transform;
            hub.SetParent(Root, false);
            hub.localPosition = c + new Vector3(0, 9f, 3.5f);
            for (int i = 0; i < 4; i++)
            {
                var b = GHMesh.Box(hub, Quaternion.Euler(0, 0, i * 90f) * new Vector3(0, 4f, 0), new Vector3(1.4f, 8f, 0.15f), GHMat.Lit(GHPalette.Snow), false);
                b.transform.localRotation = Quaternion.Euler(0, 0, i * 90f);
            }
            var sp = hub.gameObject.AddComponent<GHSpinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 35f;
            // Reindeer pen with a low fence you can hop over
            var pen = c + new Vector3(14, 0, 10);
            var wood = GHMat.Lit(GHPalette.Timber);
            for (int side = 0; side < 4; side++)
                for (int k = 0; k < 6; k++)
                {
                    float t = -7f + k * 2.8f;
                    var p = side == 0 ? new Vector3(t, 0, -7) : side == 1 ? new Vector3(t, 0, 7) : side == 2 ? new Vector3(-7, 0, t) : new Vector3(7, 0, t);
                    GHMesh.Box(Root, pen + p + Vector3.up * 0.55f, new Vector3(0.25f, 1.1f, 0.25f), wood);
                }
            GHMesh.Box(Root, pen + new Vector3(0, 0.8f, -7), new Vector3(14, 0.15f, 0.15f), wood);
            GHMesh.Box(Root, pen + new Vector3(0, 0.8f, 7), new Vector3(14, 0.15f, 0.15f), wood);
            GHMesh.Box(Root, pen + new Vector3(-7, 0.8f, 0), new Vector3(0.15f, 0.15f, 14), wood);
            GHMesh.Box(Root, pen + new Vector3(7, 0.8f, 0), new Vector3(0.15f, 0.15f, 14), wood);
            for (int i = 0; i < 5; i++) Reindeer(pen + new Vector3(R(-5, 5), 0, R(-5, 5)), R(0, 360));
        }

        void Gingerbread(Vector3 c)
        {
            busy.Add(new Vector3(c.x, c.z, 24));
            var ginger = new Color(0.62f, 0.38f, 0.2f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Cos(a) * 14f, 0, Mathf.Sin(a) * 14f);
                House(p, Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg, 6f, 4f, 6f, ginger, false, true);
            }
            for (int i = 0; i < 6; i++) CandyCane(c + new Vector3(Mathf.Cos(i * 1.05f + 0.5f) * 7f, 0, Mathf.Sin(i * 1.05f + 0.5f) * 7f));
            for (int i = 0; i < 6; i++) AddWalker(c, R(4f, 9f), 0.3f);
        }

        // ------------------------------------------------------------- props
        void House(Vector3 pos, float face, float w, float h, float d, Color wall, bool big, bool icing = false)
        {
            var g = new GameObject(big ? "Workshop" : "House").transform;
            g.SetParent(Root, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0, face, 0);
            GHMesh.Box(g, new Vector3(0, h / 2f, 0), new Vector3(w, h, d), GHMat.Lit(wall));
            float rh = Mathf.Min(w, d) * 0.45f;
            GHMesh.MeshObj("Roof", g, GHMesh.Roof(), GHMat.Lit(GHPalette.Snow, 0.3f), new Vector3(0, h, 0), new Vector3(w + 0.8f, rh, d + 0.8f));
            GHMesh.Box(g, new Vector3(0, h + 0.05f, d / 2f + 0.35f), new Vector3(w + 0.8f, 0.25f, 0.15f), GHMat.Lit(icing ? Color.white : GHPalette.RoofEdge), false);
            var win = GHMat.Glow(GHPalette.Window);
            int floors = Mathf.Max(1, Mathf.FloorToInt(h / 2.6f));
            for (int f = 0; f < floors; f++)
                for (float x = -w / 2f + 1.3f; x <= w / 2f - 1.2f; x += 2.2f)
                {
                    if (f == 0 && Mathf.Abs(x) < 1.2f) continue;
                    GHMesh.Box(g, new Vector3(x, 1.6f + f * 2.4f, d / 2f + 0.03f), new Vector3(0.9f, 1.1f, 0.06f), win, false);
                }
            GHMesh.Box(g, new Vector3(0, 1.05f, d / 2f + 0.03f), new Vector3(big ? 3.5f : 1.1f, big ? 3.2f : 2.1f, 0.08f), big ? win : GHMat.Lit(GHPalette.Timber), false);
            if (!big) GHMesh.Box(g, new Vector3(w * 0.25f, h + rh * 0.7f, -d * 0.15f), new Vector3(0.7f, rh * 1.2f, 0.7f), GHMat.Lit(GHPalette.Stone), false);
        }

        void Lamp(Vector3 p, bool withLight)
        {
            GHMesh.Cyl(Root, p, 0.09f, 3.3f, GHMat.Lit(GHPalette.Shadow), true);
            GHMesh.Ball(Root, p + Vector3.up * 3.45f, 0.28f, GHMat.Glow(new Color(1f, 0.82f, 0.5f)));
            if (withLight) Light(Root, p + Vector3.up * 3.3f, new Color(1f, 0.72f, 0.4f), 2.2f, 14f);
        }

        void Stall(Vector3 p, float rot)
        {
            var g = new GameObject("Stall").transform;
            g.SetParent(Root, false); g.localPosition = p; g.localRotation = Quaternion.Euler(0, rot, 0);
            GHMesh.Box(g, new Vector3(0, 0.55f, 0), new Vector3(3f, 1.1f, 1.6f), GHMat.Lit(GHPalette.Wall));
            for (int i = 0; i < 5; i++)
                GHMesh.Box(g, new Vector3(-1.2f + i * 0.6f, 2.6f, 0.1f), new Vector3(0.6f, 0.2f, 2.2f), GHMat.Lit(i % 2 == 0 ? GHPalette.GiftRed : Color.white), false);
            GHMesh.Box(g, new Vector3(-1.4f, 1.6f, 0.8f), new Vector3(0.1f, 2f, 0.1f), GHMat.Lit(GHPalette.Timber), false);
            GHMesh.Box(g, new Vector3(1.4f, 1.6f, 0.8f), new Vector3(0.1f, 2f, 0.1f), GHMat.Lit(GHPalette.Timber), false);
            GHMesh.Ball(g, new Vector3(0, 2.3f, 0.9f), 0.12f, GHMat.Glow(GHPalette.Window));
        }

        void Snowman(Vector3 p)
        {
            var s = GHMat.Lit(GHPalette.Snow, 0.3f);
            GHMesh.Ball(Root, p + Vector3.up * 0.6f, 0.65f, s, true);
            GHMesh.Ball(Root, p + Vector3.up * 1.5f, 0.45f, s, false);
            GHMesh.Ball(Root, p + Vector3.up * 2.15f, 0.32f, s, false);
            GHMesh.Box(Root, p + new Vector3(0, 2.55f, 0), new Vector3(0.45f, 0.4f, 0.45f), GHMat.Lit(GHPalette.Shadow), false);
            GHMesh.MeshObj("Nose", Root, GHMesh.Cone(6), GHMat.Lit(new Color(1f, 0.5f, 0.1f)), p + new Vector3(0, 2.15f, 0.3f), new Vector3(0.06f, 0.3f, 0.06f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        void CandyCane(Vector3 p)
        {
            for (int i = 0; i < 6; i++)
                GHMesh.Cyl(Root, p + Vector3.up * (i * 0.5f), 0.16f, 0.5f, GHMat.Lit(i % 2 == 0 ? GHPalette.GiftRed : Color.white, 0.5f), i == 0);
            GHMesh.Box(Root, p + new Vector3(0.3f, 3.1f, 0), new Vector3(0.7f, 0.3f, 0.3f), GHMat.Lit(GHPalette.GiftRed, 0.5f), false);
        }

        void Reindeer(Vector3 p, float rot)
        {
            var g = new GameObject("Reindeer").transform;
            g.SetParent(Root, false); g.localPosition = p; g.localRotation = Quaternion.Euler(0, rot, 0);
            var fur = GHMat.Lit(new Color(0.45f, 0.3f, 0.18f));
            GHMesh.Box(g, new Vector3(0, 1.1f, 0), new Vector3(0.7f, 0.7f, 1.5f), fur);
            foreach (var l in new[] { new Vector2(-0.25f, -0.55f), new Vector2(0.25f, -0.55f), new Vector2(-0.25f, 0.55f), new Vector2(0.25f, 0.55f) })
                GHMesh.Box(g, new Vector3(l.x, 0.4f, l.y), new Vector3(0.15f, 0.8f, 0.15f), fur, false);
            GHMesh.Box(g, new Vector3(0, 1.7f, 0.85f), new Vector3(0.45f, 0.5f, 0.6f), fur, false);
            GHMesh.Box(g, new Vector3(-0.2f, 2.15f, 0.8f), new Vector3(0.06f, 0.5f, 0.06f), GHMat.Lit(GHPalette.WallLight), false);
            GHMesh.Box(g, new Vector3(0.2f, 2.15f, 0.8f), new Vector3(0.06f, 0.5f, 0.06f), GHMat.Lit(GHPalette.WallLight), false);
            GHMesh.Ball(g, new Vector3(0, 1.65f, 1.2f), 0.09f, GHMat.Glow(new Color(1f, 0.2f, 0.2f)));
        }

        void Pine(Vector3 p, float h)
        {
            GHMesh.Cyl(Root, p, 0.3f * h / 5f, h * 0.25f, GHMat.Lit(GHPalette.Timber), true);
            var pine = GHMat.Lit((rnd.Next(2) == 0) ? GHPalette.Pine : GHPalette.PineDark);
            var snowTip = GHMat.Lit(GHPalette.SnowShade, 0.3f);
            var cone = GHMesh.Cone(7);
            for (int i = 0; i < 3; i++)
            {
                float r = h * (0.36f - i * 0.09f);
                GHMesh.MeshObj("Pine", Root, cone, pine, p + Vector3.up * (h * (0.2f + i * 0.24f)), new Vector3(r, h * 0.42f, r), i * 25f);
            }
            GHMesh.MeshObj("Snow", Root, cone, snowTip, p + Vector3.up * (h * 0.83f), new Vector3(h * 0.09f, h * 0.18f, h * 0.09f));
        }

        void Pines()
        {
            int placed = 0;
            for (int t = 0; t < 2000 && placed < 200; t++)
            {
                float a = R(0, Mathf.PI * 2f), r = R(58f, 125f);
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                bool ok = true;
                foreach (var b in busy) if (new Vector2(p.x - b.x, p.z - b.y).magnitude < b.z) { ok = false; break; }
                if (!ok) continue;
                if (Mathf.Abs(p.x) < 10f && p.z > 0f) continue;
                if (r < 60f && Mathf.Repeat(a * Mathf.Rad2Deg, 90f) < 12f) continue;
                Pine(p, R(4.5f, 9f));
                placed++;
            }
        }

        void Mountains()
        {
            var cone = GHMesh.Cone(7);
            for (int i = 0; i < 30; i++)
            {
                float a = i * 12f * Mathf.Deg2Rad + R(-0.1f, 0.1f);
                float r = R(150f, 200f), h = R(40f, 85f), w = R(35f, 60f);
                var p = new Vector3(Mathf.Cos(a) * r, -1f, Mathf.Sin(a) * r);
                GHMesh.MeshObj("Mountain", Root, cone, GHMat.Lit(i % 3 == 0 ? GHPalette.SnowShade : new Color(0.32f, 0.36f, 0.46f)), p, new Vector3(w, h, w), R(0, 90));
                GHMesh.MeshObj("Peak", Root, cone, GHMat.Lit(GHPalette.Snow), p + Vector3.up * h * 0.62f, new Vector3(w * 0.38f, h * 0.38f, w * 0.38f), R(0, 90));
            }
        }

        void Stars()
        {
            var batch = new GHMeshBatch("Stars", Root, GHMat.Glow(Color.white), false);
            for (int i = 0; i < 700; i++)
            {
                var d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 0.9f + 0.1f;
                var p = d.normalized * 450f;
                float s = R(0.6f, 1.6f);
                var right = Vector3.Cross(d, Vector3.up).normalized * s;
                var up = Vector3.Cross(right, d).normalized * s;
                var k = Color.Lerp(new Color(0.7f, 0.8f, 1f), Color.white, R(0, 1));
                batch.Tri(p - right - up, p + up, p + right - up, k);
            }
            batch.Flush();
        }

        void Light(Transform parent, Vector3 pos, Color c, float intensity, float range)
        {
            var g = new GameObject("Light");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------- villagers
        void Villagers()
        {
            for (int i = 0; i < 18; i++) AddWalker(Vector3.zero, R(8f, 21f), 0.35f);
            for (int i = 0; i < 20; i++) AddWalker(Vector3.zero, R(40f, 42.5f), 0.12f);
        }

        void AddWalker(Vector3 center, float radius, float speed)
        {
            var c = GHCharacter.Build(Root, "Villager", GHPalette.Coats[rnd.Next(GHPalette.Coats.Length)],
                GHPalette.Wraps[rnd.Next(GHPalette.Wraps.Length)], rnd.Next(2) == 0 ? GHPalette.GiftRed : GHPalette.Coats[rnd.Next(GHPalette.Coats.Length)],
                rnd.Next(3) == 0 ? GHPalette.Hex("#F1C29B") : GHPalette.Skin, false);
            float sc = R(0.8f, 1f);
            c.root.localScale = Vector3.one * sc;
            float metresPerSecond = R(1.1f, 1.6f) * (speed > 0.3f ? 1f : 0.85f);
            walkers.Add(new Walker { c = c, center = center, radius = radius, angle = R(0, Mathf.PI * 2f), speed = metresPerSecond / radius * (rnd.Next(2) == 0 ? 1f : -1f) });
        }

        public void Tick(float dt)
        {
            foreach (var w in walkers)
            {
                w.angle += w.speed * dt;
                var p = w.center + new Vector3(Mathf.Cos(w.angle) * w.radius, 0, Mathf.Sin(w.angle) * w.radius);
                var dir = new Vector3(-Mathf.Sin(w.angle), 0, Mathf.Cos(w.angle)) * Mathf.Sign(w.speed);
                w.c.root.localPosition = p;
                w.c.root.localRotation = Quaternion.LookRotation(dir);
                w.c.Animate(dt, dir * Mathf.Abs(w.speed) * w.radius, 2.2f, true, false);
            }
        }

        // ------------------------------------------------------------- look
        public static void ApplyNight(Camera cam, Light sun)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.2f, 0.25f, 0.4f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.17f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.09f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = GHPalette.Night;
            RenderSettings.fogDensity = 0.0065f;
            RenderSettings.skybox = null;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = GHPalette.Night; cam.farClipPlane = 900f; }
            if (sun != null)
            {
                sun.color = new Color(0.62f, 0.72f, 0.98f);
                sun.intensity = 0.6f;
                sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                sun.shadows = LightShadows.Soft;
            }
        }
    }
}

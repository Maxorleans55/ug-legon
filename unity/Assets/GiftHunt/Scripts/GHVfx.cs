// Gift Hunt - visual effects, made with the effekseer-vfx skill's Unity (URP) pipeline:
// its procedurally generated textures (Resources/VFX, written by `vfx unity-install`) and its soft particle shader
// (Resources/GHParticleSoft.shader). Each effect follows the skill's craft rules:
//   time structure  contact flash -> body that changes shape -> secondary with direction -> matter that thins last
//   value layering  small white-hot core, saturated body in the element colour, low-saturation matter
//   motion          particles ease out (fast, then slow); a frequent pickup gets no long smoke tail
// effekseer-vfx skill: https://github.com/kanaworksai-hue/effekseer-vfx-skill (MIT).
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public static class GHVfx
    {
        static Shader shader;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { shader = null; mats.Clear(); }

        // ------------------------------------------------------------- materials
        static Material Mat(string tex, bool additive)
        {
            string key = tex + (additive ? "+" : "");
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            if (shader == null) shader = Resources.Load<Shader>("GHParticleSoft");
            var t = Resources.Load<Texture2D>("VFX/" + tex);
            if (shader != null && shader.isSupported)
            {
                m = new Material(shader);
                m.SetFloat("_SrcBlend", additive ? 1f : 5f);   // One / SrcAlpha
                m.SetFloat("_DstBlend", additive ? 1f : 10f);  // One / OneMinusSrcAlpha
                m.SetFloat("_SoftOn", 0f);
                m.SetFloat("_CameraFade", 0.4f);
            }
            else
            {
                m = new Material(Shader.Find("Sprites/Default"));
            }
            if (t != null) m.mainTexture = t; else m.mainTexture = GHMat.SoftTexture();
            mats[key] = m;
            return m;
        }

        // ------------------------------------------------------------- one particle layer
        class Layer
        {
            public string tex = "T_Flash"; public bool additive = true;
            public int count = 1; public float delay;
            public Vector2 life = new Vector2(0.3f, 0.3f), size = new Vector2(1f, 1f), speed = Vector2.zero;
            public Color color = Color.white, color2 = Color.white;
            public float gravity, drag, shapeRadius, upBias, spin;
            public AnimationCurve sizeCurve;              // over life
            public bool ground;                           // lies flat on the ground
            public int tiles;                             // 2 = 2x2 sheet, random cell
            public bool hemisphere;
        }

        static void Emit(Vector3 at, Layer L)
        {
            var go = new GameObject("VFX " + L.tex);
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.1f + L.delay;
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = L.delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(L.life.x, L.life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(L.speed.x, L.speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(L.size.x, L.size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(L.color, L.color2);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = L.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(1, L.count);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)L.count) });

            var sh = ps.shape;
            sh.enabled = L.shapeRadius > 0f || L.speed.y > 0f;
            sh.shapeType = L.hemisphere ? ParticleSystemShapeType.Hemisphere : ParticleSystemShapeType.Sphere;
            sh.radius = Mathf.Max(0.01f, L.shapeRadius);
            if (L.hemisphere) sh.rotation = new Vector3(-90f, 0f, 0f);

            if (L.drag > 0f)
            {
                var lv = ps.limitVelocityOverLifetime;   // ease out: fast, then slow
                lv.enabled = true;
                lv.drag = L.drag;
                lv.multiplyDragByParticleSize = false;
                lv.multiplyDragByParticleVelocity = true;
            }
            if (L.upBias > 0f)
            {
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y = new ParticleSystem.MinMaxCurve(L.upBias, L.upBias);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            }
            if (L.sizeCurve != null)
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, L.sizeCurve);
            }
            if (Mathf.Abs(L.spin) > 0f)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(L.spin * Mathf.Deg2Rad * 0.6f, L.spin * Mathf.Deg2Rad);
            }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            if (L.tiles > 1)
            {
                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.numTilesX = L.tiles; tsa.numTilesY = L.tiles;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, (L.tiles * L.tiles - 0.01f) / (L.tiles * L.tiles));
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = L.ground ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Mat(L.tex, L.additive);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        static AnimationCurve Curve(params float[] kv)
        {
            var c = new AnimationCurve();
            for (int i = 0; i + 1 < kv.Length; i += 2) c.AddKey(kv[i], kv[i + 1]);
            return c;
        }

        static Color Hot(Color c) { return Color.Lerp(c, Color.white, 0.75f); }

        // ------------------------------------------------------------- the effects
        /// Gift picked up (~0.6 s, frequent: short, no smoke tail). wrap = the gift's colour family.
        public static void Gift(Vector3 at, Color wrap, float scale = 1f)
        {
            var ground = new Vector3(at.x, at.y - 1.1f * scale, at.z);
            // contact: a small white-hot flash, gone in ~5 frames
            Emit(at, new Layer { tex = "T_Flash", count = 1, life = V(0.09f), size = V(2.6f * scale), color = Hot(wrap), sizeCurve = Curve(0, 0.6f, 0.3f, 1f, 1, 0.2f) });
            // body: a star burst in the gift colour that opens and twists (changes shape, not only scale)
            Emit(at, new Layer { tex = "T_MaskHitStar", count = 1, delay = 0.02f, life = V(0.26f), size = V(2.2f * scale), color = wrap, spin = 220f, sizeCurve = Curve(0, 0.35f, 0.35f, 1f, 1, 1.25f) });
            // ground ring: where it happened, ripples out and thins
            Emit(ground, new Layer { tex = "T_MaskRing", count = 1, delay = 0.03f, life = V(0.42f), size = V(3.4f * scale), color = Color.Lerp(wrap, Color.white, 0.3f), ground = true, sizeCurve = Curve(0, 0.25f, 1, 1f) });
            // secondary: ribbon confetti burst up and out, easing out under gravity
            Emit(at, new Layer { tex = "T_Flash", count = 16, delay = 0.02f, life = new Vector2(0.45f, 0.7f), size = new Vector2(0.18f, 0.3f) * scale, speed = new Vector2(5f, 9f) * scale,
                color = Hot(wrap), color2 = GHPalette.Star, gravity = 1.1f, drag = 2.2f, shapeRadius = 0.2f, hemisphere = true });
            // matter: two soft snow puffs that drift and thin last
            Emit(ground + Vector3.up * 0.3f, new Layer { tex = "T_Smoke_2x2", additive = false, tiles = 2, count = 3, delay = 0.05f, life = new Vector2(0.55f, 0.7f), size = new Vector2(0.9f, 1.3f) * scale,
                speed = new Vector2(0.6f, 1.2f), color = new Color(0.92f, 0.95f, 1f, 0.55f), drag = 2f, shapeRadius = 0.4f, sizeCurve = Curve(0, 0.6f, 1, 1.3f) });
        }

        /// Golden star gift (~1 s): a bigger contact and a second ring - it is worth five gifts.
        public static void Star(Vector3 at, float scale = 1f)
        {
            Gift(at, GHPalette.Star, scale * 1.25f);
            var ground = new Vector3(at.x, at.y - 1.1f * scale, at.z);
            Emit(ground, new Layer { tex = "T_MaskRing", count = 1, delay = 0.12f, life = V(0.6f), size = V(6f * scale), color = new Color(1f, 0.85f, 0.4f), ground = true, sizeCurve = Curve(0, 0.2f, 1, 1f) });
            Emit(at, new Layer { tex = "T_Flash", count = 26, delay = 0.08f, life = new Vector2(0.6f, 1f), size = new Vector2(0.16f, 0.32f) * scale, speed = new Vector2(3f, 7f) * scale,
                color = Color.white, color2 = GHPalette.Star, gravity = -0.15f, drag = 2.5f, shapeRadius = 0.5f });
        }

        /// Clock (+time): cool cyan, ticks outward in two quick rings.
        public static void Clock(Vector3 at, float scale = 1f)
        {
            var ground = new Vector3(at.x, at.y - 1.1f * scale, at.z);
            Emit(at, new Layer { tex = "T_Flash", count = 1, life = V(0.1f), size = V(2.2f * scale), color = Hot(GHPalette.Clock), sizeCurve = Curve(0, 0.6f, 0.3f, 1f, 1, 0.2f) });
            Emit(at, new Layer { tex = "T_MaskRing", count = 1, delay = 0.02f, life = V(0.3f), size = V(2.6f * scale), color = GHPalette.Clock, sizeCurve = Curve(0, 0.3f, 1, 1f) });
            Emit(ground, new Layer { tex = "T_MaskRing", count = 1, delay = 0.12f, life = V(0.45f), size = V(4f * scale), color = GHPalette.Clock, ground = true, sizeCurve = Curve(0, 0.2f, 1, 1f) });
            Emit(at, new Layer { tex = "T_Flash", count = 10, delay = 0.03f, life = new Vector2(0.35f, 0.5f), size = new Vector2(0.15f, 0.25f) * scale, speed = new Vector2(4f, 6f) * scale,
                color = Hot(GHPalette.Clock), color2 = GHPalette.Clock, drag = 3f, shapeRadius = 0.2f });
        }

        /// Landing from a jump or a drop: snow (or dust on campus) kicked out sideways.
        public static void Land(Vector3 feet, bool dust)
        {
            var c = dust ? new Color(0.78f, 0.68f, 0.55f, 0.45f) : new Color(0.93f, 0.96f, 1f, 0.6f);
            Emit(feet + Vector3.up * 0.15f, new Layer { tex = "T_Smoke_2x2", additive = false, tiles = 2, count = 5, life = new Vector2(0.4f, 0.55f), size = new Vector2(0.5f, 0.8f),
                speed = new Vector2(2f, 3.2f), color = c, drag = 4f, shapeRadius = 0.3f, sizeCurve = Curve(0, 0.5f, 1, 1.4f) });
            Emit(feet + Vector3.up * 0.03f, new Layer { tex = "T_Decal", additive = false, count = 1, life = V(0.5f), size = V(1.6f), color = new Color(c.r, c.g, c.b, 0.35f), ground = true, sizeCurve = Curve(0, 0.6f, 1, 1f) });
        }

        /// Level complete: three firework bursts above the player in gift colours.
        public static void Celebrate(Vector3 at)
        {
            for (int i = 0; i < 3; i++)
            {
                var c = GHPalette.Wraps[(i * 2 + 1) % GHPalette.Wraps.Length];
                var p = at + new Vector3((i - 1) * 6f, 14f + i * 2f, 4f);
                float d = i * 0.25f;
                Emit(p, new Layer { tex = "T_Flash", count = 1, delay = d, life = V(0.14f), size = V(7f), color = Hot(c), sizeCurve = Curve(0, 0.5f, 0.3f, 1f, 1, 0.3f) });
                Emit(p, new Layer { tex = "T_Flash", count = 60, delay = d + 0.02f, life = new Vector2(0.9f, 1.4f), size = new Vector2(0.3f, 0.5f), speed = new Vector2(9f, 13f),
                    color = Hot(c), color2 = c, gravity = 0.35f, drag = 1.6f, shapeRadius = 0.3f });
            }
        }

        static Vector2 V(float v) { return new Vector2(v, v); }
    }
}

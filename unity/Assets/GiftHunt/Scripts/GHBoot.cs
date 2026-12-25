// Gift Hunt - starts the game automatically when you press Play in any scene of this project.
using UnityEngine;
using UnityEngine.Rendering;

namespace GiftHunt
{
    public static class GHBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<GHGame>() != null) return;
            GHGraphics.Apply();
            new GameObject("Gift Hunt").AddComponent<GHGame>();
        }
    }

    // Sharper picture on the render pipeline asset: 4x anti-aliasing and shadows that reach across the campus.
    // Set through reflection so the game still compiles in a project without the Universal Render Pipeline.
    public static class GHGraphics
    {
        public const int Msaa = 4;
        public const float ShadowDistance = 150f;

        public static void Apply()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) { QualitySettings.antiAliasing = Msaa; QualitySettings.shadowDistance = ShadowDistance; return; }
            Set(rp, "msaaSampleCount", Msaa);
            Set(rp, "shadowDistance", ShadowDistance);
        }

        static void Set(object target, string name, object value)
        {
            var p = target.GetType().GetProperty(name);
            if (p == null || !p.CanWrite) return;
            try { p.SetValue(target, System.Convert.ChangeType(value, p.PropertyType)); }
            catch (System.Exception) { }
        }
    }
}

// Gift Hunt - gifts, golden star gifts and clocks, each with a light beam so they can be found from afar.
using UnityEngine;

namespace GiftHunt
{
    public enum PickupType { Gift, Star, Clock }

    public class GHPickup
    {
        public PickupType type;
        public Transform root, spin;
        public Vector3 pos;
        public bool alive = true;
        public Color color = Color.white;   // wrap colour, used by the pickup effect
        float phase;

        public static GHPickup Create(Transform parent, PickupType type, Vector3 pos, float beamHeight)
        {
            var p = new GHPickup { type = type, pos = pos, phase = Random.value * 6f };
            p.root = new GameObject(type.ToString()).transform;
            p.root.SetParent(parent, false);
            p.root.position = pos;
            p.spin = new GameObject("Spin").transform;
            p.spin.SetParent(p.root, false);
            float s = type == PickupType.Star ? 1.15f : 1f;
            if (type == PickupType.Clock)
            {
                p.color = GHPalette.Clock;
                var face = GHMesh.Cyl(p.spin, new Vector3(0, 0.25f, 0), 0.45f, 0.08f, GHMat.Lit(Color.white, 0.6f), false);
                face.transform.localRotation = Quaternion.Euler(90, 0, 0);
                face.transform.localPosition = new Vector3(0, 0.85f, 0);
                var rim = GHMesh.Cyl(p.spin, Vector3.zero, 0.55f, 0.06f, GHMat.Glow(GHPalette.Clock), false);
                rim.transform.localRotation = Quaternion.Euler(90, 0, 0);
                rim.transform.localPosition = new Vector3(0, 0.85f, -0.04f);
                GHMesh.Box(p.spin, new Vector3(0, 0.97f, 0.06f), new Vector3(0.05f, 0.28f, 0.03f), GHMat.Lit(GHPalette.Shadow), false);
                var h2 = GHMesh.Box(p.spin, new Vector3(0.08f, 0.85f, 0.06f), new Vector3(0.05f, 0.2f, 0.03f), GHMat.Lit(GHPalette.Shadow), false);
                h2.transform.localRotation = Quaternion.Euler(0, 0, -90);
            }
            else
            {
                p.color = type == PickupType.Star ? GHPalette.Star : GHPalette.Wraps[Random.Range(0, GHPalette.Wraps.Length)];
                var wrap = GHMat.Lit(p.color, type == PickupType.Star ? 0.7f : 0.35f);
                var ribbon = type == PickupType.Star ? GHMat.Lit(Color.white, 0.6f) : GHMat.Lit(GHPalette.Hex("#FFE08A"), 0.5f);
                GHMesh.Box(p.spin, new Vector3(0, 0.4f, 0) * s, new Vector3(0.8f, 0.72f, 0.8f) * s, wrap, false);
                GHMesh.Box(p.spin, new Vector3(0, 0.82f, 0) * s, new Vector3(0.9f, 0.18f, 0.9f) * s, wrap, false);
                GHMesh.Box(p.spin, new Vector3(0, 0.5f, 0) * s, new Vector3(0.16f, 0.94f, 0.82f) * s, ribbon, false);
                GHMesh.Box(p.spin, new Vector3(0, 0.5f, 0) * s, new Vector3(0.82f, 0.94f, 0.16f) * s, ribbon, false);
                var bowL = GHMesh.Box(p.spin, new Vector3(-0.14f, 1.02f, 0) * s, new Vector3(0.26f, 0.18f, 0.1f) * s, ribbon, false);
                bowL.transform.localRotation = Quaternion.Euler(0, 0, 30);
                var bowR = GHMesh.Box(p.spin, new Vector3(0.14f, 1.02f, 0) * s, new Vector3(0.26f, 0.18f, 0.1f) * s, ribbon, false);
                bowR.transform.localRotation = Quaternion.Euler(0, 0, -30);
                if (type == PickupType.Star)
                {
                    var st = GHMesh.Box(p.spin, new Vector3(0, 1.55f, 0), new Vector3(0.42f, 0.42f, 0.14f), GHMat.Glow(GHPalette.Star), false);
                    st.transform.localRotation = Quaternion.Euler(0, 0, 45);
                }
            }
            foreach (var mr in p.spin.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // Beam of light: thin glowing column, coloured by type
            Color bc = type == PickupType.Clock ? new Color(0.43f, 0.9f, 1f, 0.28f) : type == PickupType.Star ? new Color(1f, 0.8f, 0.2f, 0.38f) : new Color(1f, 0.86f, 0.55f, 0.26f);
            var beam = GHMesh.Cyl(p.root, new Vector3(0, 0.2f, 0), 0.32f, beamHeight, GHMat.Glow(bc, true), false);
            beam.name = "Beam";
            beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var halo = GHMesh.Prim(PrimitiveType.Quad, p.root, new Vector3(0, 0.7f, 0), Vector3.one * 2.6f, GHMat.Glow(new Color(bc.r, bc.g, bc.b, 0.6f), true), false);
            halo.name = "Halo";
            halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        public void Tick(float dt, Camera cam)
        {
            phase += dt;
            spin.localRotation = Quaternion.Euler(0, phase * 90f, 0);
            spin.localPosition = new Vector3(0, 0.2f + Mathf.Sin(phase * 2.4f) * 0.15f, 0);
            var halo = root.Find("Halo");
            if (halo != null && cam != null) halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position);
        }
    }
}

// Legon Ops - loads the CC0 Ultimate Gun Pack by Quaternius from Resources/Guns at runtime.
// The models are kept as plain OBJ/MTL text (name_obj.txt and name_mtl.txt), so Unity's model importer and its
// materials are not involved: each material becomes a lit colour that always matches the render pipeline.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GiftHunt
{
    public static class GHObj
    {
        class Model { public Mesh mesh; public Color[] colors; public Bounds bounds; }
        static readonly Dictionary<string, Model> cache = new Dictionary<string, Model>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); }

        /// Builds the model under parent, turned so its barrel (+X in the file) points along +Z, scaled so it is
        /// `length` metres long. Returns null if the files are missing. muzzle: barrel tip in parent space.
        public static Transform Spawn(string name, Transform parent, float length, out Vector3 muzzle, out float top)
        {
            muzzle = Vector3.zero; top = 0f;
            var m = Load(name);
            if (m == null) return null;
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var holder = new GameObject("Mesh");
            holder.transform.SetParent(g.transform, false);
            float s = length / Mathf.Max(0.01f, m.bounds.size.x);
            holder.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);   // barrel (-X after the mirror) -> +Z
            holder.transform.localScale = Vector3.one * s;
            holder.AddComponent<MeshFilter>().sharedMesh = m.mesh;
            var r = holder.AddComponent<MeshRenderer>();
            var mats = new Material[m.colors.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = GHMat.Lit(m.colors[i], 0.35f);
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            muzzle = new Vector3(m.bounds.center.z * s, BarrelY(m) * s, -m.bounds.min.x * s);
            top = m.bounds.max.y * s;
            return g.transform;
        }

        static float BarrelY(Model m)
        {
            var v = m.mesh.vertices;
            float minX = m.bounds.min.x, sum = 0f; int n = 0;
            foreach (var p in v) if (p.x < minX + 0.08f) { sum += p.y; n++; }
            return n > 0 ? sum / n : m.bounds.center.y;
        }

        static Model Load(string name)
        {
            Model m;
            if (cache.TryGetValue(name, out m) && m != null && m.mesh != null) return m;
            var obj = Resources.Load<TextAsset>("Guns/" + name + "_obj");
            var mtl = Resources.Load<TextAsset>("Guns/" + name + "_mtl");
            if (obj == null) return null;
            var kd = new Dictionary<string, Color>();
            if (mtl != null)
            {
                string cur = null;
                foreach (var raw in mtl.text.Split('\n'))
                {
                    var l = raw.Trim();
                    if (l.StartsWith("newmtl ")) cur = l.Substring(7).Trim();
                    else if (l.StartsWith("Kd ") && cur != null)
                    {
                        var p = l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                        // MTL colours are linear; Color in code is sRGB, so convert
                        kd[cur] = new Color(F(p[1]), F(p[2]), F(p[3])).gamma;
                    }
                }
            }
            var pos = new List<Vector3>();
            var verts = new List<Vector3>();
            var subs = new List<List<int>>();
            var subNames = new List<string>();
            List<int> tris = null;
            foreach (var raw in obj.text.Split('\n'))
            {
                var l = raw.Trim();
                if (l.StartsWith("v "))
                {
                    var p = l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    pos.Add(new Vector3(-F(p[1]), F(p[2]), F(p[3])));   // OBJ is right-handed, Unity left-handed: mirror X
                }
                else if (l.StartsWith("usemtl "))
                {
                    string mn = l.Substring(7).Trim();
                    int idx = subNames.IndexOf(mn);
                    if (idx < 0) { subNames.Add(mn); subs.Add(new List<int>()); idx = subs.Count - 1; }
                    tris = subs[idx];
                }
                else if (l.StartsWith("f "))
                {
                    if (tris == null) { subNames.Add("default"); subs.Add(new List<int>()); tris = subs[0]; }
                    var p = l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    var ids = new int[p.Length - 1];
                    for (int i = 1; i < p.Length; i++)
                    {
                        int k = int.Parse(p[i].Split('/')[0], CultureInfo.InvariantCulture);
                        ids[i - 1] = k > 0 ? k - 1 : pos.Count + k;
                    }
                    // fan triangulation, one vertex per corner for flat (faceted) shading; reversed for the mirror
                    for (int i = 1; i + 1 < ids.Length; i++)
                    {
                        int b = verts.Count;
                        verts.Add(pos[ids[0]]); verts.Add(pos[ids[i + 1]]); verts.Add(pos[ids[i]]);
                        tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    }
                }
            }
            var mesh = new Mesh { name = name };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var colors = new Color[subs.Count];
            for (int i = 0; i < subs.Count; i++) colors[i] = kd.ContainsKey(subNames[i]) ? kd[subNames[i]] : new Color(0.2f, 0.2f, 0.2f);
            m = new Model { mesh = mesh, colors = colors, bounds = mesh.bounds };
            cache[name] = m;
            return m;
        }

        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    }
}

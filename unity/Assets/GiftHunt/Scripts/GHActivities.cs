// Gift Hunt - the activities that make up a level besides the gift hunt:
//   rings     run a course of glowing rings in order
//   trees     switch on the lights of dark Christmas trees (village levels only; the real campus has none)
//   deliver   pick up parcels and carry them to a named place
//   elves     catch runaway elves (sprint to keep up)
//   snow      throw snowballs (F, right mouse, gamepad RB or the Throw button) at Grinch balloons
//   gifts     the classic hunt; gifts found early still count
// A level runs its tasks in order. Each finished task pays points and time.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHActivities
    {
        public const int TaskPoints = 500;
        public const float TaskSeconds = 12f;

        public class Ctx
        {
            public Transform root;
            public Vector3 center;
            public float radius;
            public bool real;
            public GHLegon campus;
            public Func<Vector3> sample;
            public SpotCheck spotClear;
            public Func<float, float, float> groundY;
            public Func<int> giftsFound, giftsTotal;
        }
        public delegate bool SpotCheck(ref Vector3 p);

        public event Action<Vector3, int, string> Reward;      // where, points, popup text
        public event Action<string, string> Announce;           // big text, small text
        public event Action<string> Sound;
        public event Action TaskDone;

        abstract class Task
        {
            public GHActivities owner;
            public int need, got;
            public bool Done { get { return got >= need; } }
            public abstract string Name { get; }
            public abstract string Verb { get; }
            public virtual void Begin() { }
            public virtual void Tick(float dt, Vector3 player, Transform playerT) { }
            public virtual bool Target(out Vector3 at, out string label) { at = Vector3.zero; label = null; return false; }
            public virtual void End() { }
        }

        readonly List<Task> tasks = new List<Task>();
        int index;
        Ctx c;
        Transform root;
        readonly System.Random rnd = new System.Random();
        readonly List<Vector3> used = new List<Vector3>();

        // ------------------------------------------------------------- setup
        public void Setup(Ctx ctx, string[] plan)
        {
            c = ctx;
            root = new GameObject("Activities").transform;
            root.SetParent(c.root, false);
            tasks.Clear();
            index = 0;
            used.Clear();
            if (plan == null || plan.Length == 0) plan = new[] { "gifts" };
            foreach (var entry in plan)
            {
                var parts = entry.Split(':');
                int n = parts.Length > 1 ? int.Parse(parts[1]) : 0;
                Task t = null;
                switch (parts[0])
                {
                    case "rings": t = new Rings { need = n > 0 ? n : 8 }; break;
                    case "trees": t = new Trees { need = n > 0 ? n : 4 }; break;
                    case "deliver": t = new Deliver { need = n > 0 ? n : 2 }; break;
                    case "elves": t = new Elves { need = n > 0 ? n : 4 }; break;
                    case "snow": t = new Snow { need = n > 0 ? n : 6 }; break;
                    default: t = new Gifts(); break;
                }
                t.owner = this;
                tasks.Add(t);
            }
            tasks[0].Begin();
        }

        public int Count { get { return tasks.Count; } }
        public int Finished { get { int n = 0; foreach (var t in tasks) if (t.Done) n++; return n; } }
        public bool AllDone { get { return index >= tasks.Count; } }

        public bool Throwing { get { return !AllDone && tasks[index] is Snow; } }

        public string FirstGoal { get { return tasks.Count > 0 ? tasks[0].Verb : ""; } }

        public string Hud
        {
            get
            {
                if (AllDone) return "All tasks done!";
                var t = tasks[index];
                return "Task " + (index + 1) + "/" + tasks.Count + ":  " + t.Name + "  " + t.got + "/" + t.need;
            }
        }

        public bool Target(out Vector3 at, out string label)
        {
            at = Vector3.zero; label = null;
            return !AllDone && tasks[index].Target(out at, out label);
        }

        public void Tick(float dt, Transform player)
        {
            if (AllDone) return;
            var t = tasks[index];
            t.Tick(dt, player.position, player);
            if (!t.Done) return;
            t.End();
            if (TaskDone != null) TaskDone();
            if (Reward != null) Reward(player.position + Vector3.up * 2f, TaskPoints, "Task done! +" + TaskPoints);
            index++;
            if (Sound != null) Sound(AllDone ? "win" : "unlock");
            if (!AllDone)
            {
                tasks[index].Begin();
                if (Announce != null) Announce("TASK " + (index + 1) + "/" + tasks.Count, tasks[index].Verb);
            }
        }

        public void Clear()
        {
            foreach (var t in tasks) t.End();
            tasks.Clear();
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = null;
        }

        // ------------------------------------------------------------- shared helpers
        float R { get { return Mathf.Max(30f, c.radius); } }

        // A clear ground spot at least gap metres from everything placed this level
        Vector3 Spot(float gap, Func<Vector3> wish = null)
        {
            for (int t = 0; t < 400; t++)
            {
                var p = wish != null ? wish() : c.sample();
                bool near = false;
                foreach (var q in used) if (new Vector2(q.x - p.x, q.z - p.z).magnitude < (t < 250 ? gap : gap * 0.4f)) { near = true; break; }
                if (near || !c.spotClear(ref p)) continue;
                used.Add(p);
                return p;
            }
            var f = c.sample();
            f.y = c.groundY(f.x, f.z);
            return f;
        }

        float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        void Pay(Vector3 at, int pts, string text) { if (Reward != null) Reward(at, pts, text); }
        void Play(string s) { if (Sound != null) Sound(s); }

        static GameObject Beam(Transform parent, Vector3 at, Color c, float h)
        {
            var b = GHMesh.Prim(PrimitiveType.Cylinder, parent, at + Vector3.up * h * 0.5f, new Vector3(0.5f, h * 0.5f, 0.5f), GHMat.Glow(new Color(c.r, c.g, c.b, 0.35f), true), false);
            b.name = "Beam";
            return b;
        }

        static TextMesh Sign(Transform parent, string text, Vector3 local, Color color)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Sign");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local;
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = 0.07f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = color;
            g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            g.AddComponent<GHFaceCamera>();
            return tm;
        }

        // ============================================================= gifts
        class Gifts : Task
        {
            public override string Name { get { return "Find the gifts"; } }
            public override string Verb { get { return "Find all " + need + " gifts"; } }
            public override void Begin() { need = Mathf.Max(1, owner.c.giftsTotal()); got = owner.c.giftsFound(); }
            public override void Tick(float dt, Vector3 player, Transform playerT) { need = Mathf.Max(1, owner.c.giftsTotal()); got = Mathf.Min(need, owner.c.giftsFound()); }
        }

        // ============================================================= rings
        class Rings : Task
        {
            readonly List<Transform> rings = new List<Transform>();
            readonly List<Vector3> pos = new List<Vector3>();
            GameObject beam;
            public override string Name { get { return "Ring run"; } }
            public override string Verb { get { return "Run through " + need + " rings in order"; } }

            public override void Begin()
            {
                var o = owner;
                float r = o.R * 0.55f, a0 = o.Rand(0f, Mathf.PI * 2f), dir = o.rnd.Next(2) == 0 ? 1f : -1f;
                for (int i = 0; i < need; i++)
                {
                    float a = a0 + dir * i * (Mathf.PI * 1.6f / need);
                    float rr = r * o.Rand(0.75f, 1.15f);
                    var p = o.Spot(6f, () => o.c.center + new Vector3(Mathf.Cos(a) * rr + o.Rand(-6f, 6f), 0f, Mathf.Sin(a) * rr + o.Rand(-6f, 6f)));
                    pos.Add(p);
                }
                for (int i = 0; i < need; i++)
                {
                    var p = pos[i];
                    var next = i + 1 < need ? pos[i + 1] : p + (p - pos[Mathf.Max(0, i - 1)]);
                    var fwd = next - p; fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    var t = new GameObject("Ring " + (i + 1)).transform;
                    t.SetParent(o.root, false);
                    t.position = p + Vector3.up * 2.4f;
                    t.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                    for (int s = 0; s < 20; s++)
                    {
                        float ang = s * Mathf.PI * 2f / 20f;
                        var seg = GHMesh.Box(t, new Vector3(Mathf.Cos(ang) * 2.2f, Mathf.Sin(ang) * 2.2f, 0f), new Vector3(0.75f, 0.3f, 0.3f), GHMat.Glow(GHPalette.Gold), false);
                        seg.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                    }
                    rings.Add(t);
                }
                Highlight();
            }

            void Highlight()
            {
                for (int i = 0; i < rings.Count; i++)
                {
                    if (rings[i] == null) continue;
                    bool cur = i == got, nxt = i == got + 1;
                    rings[i].gameObject.SetActive(i >= got);
                    rings[i].localScale = Vector3.one * (cur ? 1.15f : nxt ? 0.85f : 0.6f);
                }
                if (beam != null) UnityEngine.Object.Destroy(beam);
                if (got < pos.Count) beam = Beam(owner.root, pos[got], GHPalette.Gold, 40f);
            }

            public override void Tick(float dt, Vector3 player, Transform playerT)
            {
                if (got < rings.Count && rings[got] != null) rings[got].Rotate(0f, 0f, 60f * dt, Space.Self);
                if (got >= pos.Count) return;
                var d = player - pos[got];
                if (new Vector2(d.x, d.z).magnitude < 2.6f && d.y < 4.5f && d.y > -2f)
                {
                    owner.Pay(pos[got] + Vector3.up * 2.4f, 60 + 15 * got, "+" + (60 + 15 * got));
                    GHVfx.Star(pos[got] + Vector3.up * 2.4f, 0.7f);
                    owner.Play("star");
                    if (rings[got] != null) UnityEngine.Object.Destroy(rings[got].gameObject);
                    got++;
                    Highlight();
                }
            }

            public override bool Target(out Vector3 at, out string label)
            {
                at = got < pos.Count ? pos[got] : Vector3.zero; label = "Ring " + (got + 1) + "/" + need;
                return got < pos.Count;
            }

            public override void End()
            {
                foreach (var r in rings) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
                if (beam != null) UnityEngine.Object.Destroy(beam);
            }
        }

        // ============================================================= trees
        class Trees : Task
        {
            class T { public Transform t; public Vector3 p; public bool lit; public List<GameObject> bulbs = new List<GameObject>(); public GameObject beam, star; }
            readonly List<T> trees = new List<T>();
            public override string Name { get { return "Light the trees"; } }
            public override string Verb { get { return "Switch on the lights of " + need + " dark trees"; } }

            public override void Begin()
            {
                for (int i = 0; i < need; i++)
                {
                    var p = owner.Spot(14f);
                    var tr = new T { p = p };
                    tr.t = new GameObject("Dark tree").transform;
                    tr.t.SetParent(owner.root, false);
                    tr.t.position = p;
                    GHMesh.Cyl(tr.t, Vector3.zero, 0.35f, 1f, GHMat.Lit(GHPalette.Timber));
                    for (int k = 0; k < 4; k++)
                        GHMesh.MeshObj("Tier", tr.t, GHMesh.Cone(9), GHMat.Lit(GHPalette.PineDark), new Vector3(0, 0.9f + k * 1.3f, 0), new Vector3(2.6f - k * 0.55f, 2.1f, 2.6f - k * 0.55f), k * 20f);
                    for (int k = 0; k < 22; k++)
                    {
                        float h = owner.Rand(0f, 1f), a = owner.Rand(0f, Mathf.PI * 2f), r = Mathf.Lerp(1.3f, 0.3f, h);
                        var b = GHMesh.Ball(tr.t, new Vector3(Mathf.Cos(a) * r, 1.1f + h * 4.8f, Mathf.Sin(a) * r), 0.13f, GHMat.Lit(new Color(0.25f, 0.25f, 0.28f)));
                        tr.bulbs.Add(b);
                    }
                    tr.star = GHMesh.Box(tr.t, new Vector3(0, 6.4f, 0), Vector3.one * 0.5f, GHMat.Lit(new Color(0.4f, 0.38f, 0.3f)), false);
                    tr.star.transform.localRotation = Quaternion.Euler(45, 0, 45);
                    tr.beam = Beam(tr.t, Vector3.zero, new Color(0.5f, 1f, 0.6f), 30f);
                    Sign(tr.t, "LIGHT ME", new Vector3(0, 8f, 0), new Color(0.6f, 1f, 0.7f));
                    trees.Add(tr);
                }
            }

            public override void Tick(float dt, Vector3 player, Transform playerT)
            {
                foreach (var tr in trees)
                {
                    if (tr.lit || tr.t == null) continue;
                    var d = player - tr.p;
                    if (new Vector2(d.x, d.z).magnitude > 3.4f) continue;
                    tr.lit = true;
                    got++;
                    for (int k = 0; k < tr.bulbs.Count; k++) tr.bulbs[k].GetComponent<Renderer>().sharedMaterial = GHMat.Glow(GHPalette.Wraps[k % GHPalette.Wraps.Length]);
                    tr.star.GetComponent<Renderer>().sharedMaterial = GHMat.Glow(GHPalette.Star);
                    tr.star.AddComponent<GHSpinner>();
                    if (tr.beam != null) UnityEngine.Object.Destroy(tr.beam);
                    foreach (var tm in tr.t.GetComponentsInChildren<TextMesh>()) UnityEngine.Object.Destroy(tm.gameObject);
                    GHVfx.Celebrate(tr.p + Vector3.up * 3f);
                    owner.Pay(tr.p + Vector3.up * 4f, 150, "Lights on! +150");
                    owner.Play("star");
                }
            }

            public override bool Target(out Vector3 at, out string label)
            {
                at = Vector3.zero; label = null;
                float best = float.MaxValue;
                var cam = Camera.main;
                var from = cam != null ? cam.transform.position : owner.c.center;
                foreach (var tr in trees)
                {
                    if (tr.lit) continue;
                    float d = (tr.p - from).sqrMagnitude;
                    if (d < best) { best = d; at = tr.p; label = "Dark tree"; }
                }
                return label != null;
            }
        }

        // ============================================================= deliver
        class Deliver : Task
        {
            Transform parcel, goal;
            Vector3 pickAt, dropAt;
            string dropName;
            bool carrying;
            GameObject beam;
            readonly List<int> usedLandmarks = new List<int>();
            public override string Name { get { return carrying ? "Deliver to " + dropName : "Pick up the parcel"; } }
            public override string Verb { get { return "Deliver " + need + " parcels across campus"; } }

            public override void Begin() { Next(); }

            void Next()
            {
                var o = owner;
                pickAt = o.Spot(10f);
                parcel = new GameObject("Parcel").transform;
                parcel.SetParent(o.root, false);
                parcel.position = pickAt;
                var wrap = GHPalette.Wraps[o.rnd.Next(GHPalette.Wraps.Length)];
                GHMesh.Box(parcel, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 0.9f, 0.8f), GHMat.Lit(new Color(0.72f, 0.55f, 0.36f), 0.1f), false);
                GHMesh.Box(parcel, new Vector3(0, 0.55f, 0), new Vector3(1.12f, 0.92f, 0.14f), GHMat.Lit(wrap), false);
                GHMesh.Box(parcel, new Vector3(0, 0.55f, 0), new Vector3(0.14f, 0.92f, 0.82f), GHMat.Lit(wrap), false);
                if (beam != null) UnityEngine.Object.Destroy(beam);
                beam = Beam(o.root, pickAt, new Color(0.4f, 0.85f, 1f), 40f);
                carrying = false;

                // drop-off: a real landmark near the level when there is one, otherwise a far spot
                dropName = null;
                if (o.c.real && o.c.campus != null)
                {
                    var keys = new List<string>(o.c.campus.Landmarks.Keys);
                    float bestScore = float.MaxValue;
                    int pick = -1;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        if (usedLandmarks.Contains(i)) continue;
                        var lp = o.c.campus.Landmarks[keys[i]];
                        float d = new Vector2(lp.x - pickAt.x, lp.z - pickAt.z).magnitude;
                        if (d < 40f || d > o.R * 2.4f) continue;
                        float score = Mathf.Abs(d - o.R) + o.Rand(0f, 40f);
                        if (score < bestScore) { bestScore = score; pick = i; }
                    }
                    if (pick >= 0)
                    {
                        usedLandmarks.Add(pick);
                        var lp = o.c.campus.Landmarks[keys[pick]];
                        dropAt = o.Spot(4f, () => lp + new Vector3(o.Rand(-12f, 12f), 0f, o.Rand(-12f, 12f)));
                        dropName = o.c.campus.LandmarkNames[keys[pick]];
                    }
                }
                if (dropName == null)
                {
                    for (int t = 0; t < 30; t++)
                    {
                        dropAt = o.Spot(10f);
                        if ((dropAt - pickAt).magnitude > o.R * 0.7f) break;
                    }
                    dropName = "the red ring";
                }
                if (goal != null) UnityEngine.Object.Destroy(goal.gameObject);
                goal = new GameObject("Drop-off").transform;
                goal.SetParent(o.root, false);
                goal.position = dropAt;
                for (int s = 0; s < 24; s++)
                {
                    float a = s * Mathf.PI * 2f / 24f;
                    GHMesh.Box(goal, new Vector3(Mathf.Cos(a) * 2.6f, 0.15f, Mathf.Sin(a) * 2.6f), new Vector3(0.5f, 0.2f, 0.3f), GHMat.Glow(GHPalette.GiftRed), false, -a * Mathf.Rad2Deg);
                }
                Sign(goal, "DELIVER HERE", new Vector3(0, 4f, 0), new Color(1f, 0.55f, 0.6f));
                goal.gameObject.SetActive(false);
            }

            public override void Tick(float dt, Vector3 player, Transform playerT)
            {
                if (parcel == null) return;
                if (!carrying)
                {
                    parcel.Rotate(0f, 50f * dt, 0f);
                    var d = player - pickAt;
                    if (new Vector2(d.x, d.z).magnitude < 2.2f)
                    {
                        carrying = true;
                        parcel.SetParent(playerT, true);
                        parcel.localPosition = new Vector3(0f, 2.2f, -0.1f);
                        parcel.localRotation = Quaternion.identity;
                        parcel.localScale = Vector3.one * 0.7f;
                        goal.gameObject.SetActive(true);
                        if (beam != null) UnityEngine.Object.Destroy(beam);
                        beam = Beam(owner.root, dropAt, GHPalette.GiftRed, 40f);
                        owner.Play("click");
                        if (owner.Announce != null) owner.Announce("PARCEL!", "Take it to " + dropName);
                    }
                }
                else
                {
                    var d = player - dropAt;
                    if (new Vector2(d.x, d.z).magnitude < 3f)
                    {
                        got++;
                        GHVfx.Gift(dropAt + Vector3.up, GHPalette.GiftRed, 1.4f);
                        owner.Pay(dropAt + Vector3.up * 2f, 250, "Delivered! +250");
                        owner.Play("star");
                        UnityEngine.Object.Destroy(parcel.gameObject);
                        parcel = null;
                        if (!Done) Next(); else End();
                    }
                }
            }

            public override bool Target(out Vector3 at, out string label)
            {
                at = carrying ? dropAt : pickAt;
                label = carrying ? "Deliver to " + dropName : "Parcel";
                return parcel != null;
            }

            public override void End()
            {
                if (parcel != null) UnityEngine.Object.Destroy(parcel.gameObject);
                if (goal != null) UnityEngine.Object.Destroy(goal.gameObject);
                if (beam != null) UnityEngine.Object.Destroy(beam);
                parcel = null; goal = null; beam = null;
            }
        }

        // ============================================================= elves
        class Elves : Task
        {
            class E { public Transform t; public Vector3 dir; public float turn, hop; public bool caught; }
            readonly List<E> elves = new List<E>();
            public override string Name { get { return "Catch the runaway elves"; } }
            public override string Verb { get { return "Catch " + need + " runaway elves (sprint!)"; } }

            public override void Begin()
            {
                for (int i = 0; i < need; i++)
                {
                    var p = owner.Spot(16f);
                    var e = new E();
                    e.t = new GameObject("Runaway elf").transform;
                    e.t.SetParent(owner.root, false);
                    e.t.position = p;
                    var coat = GHPalette.Coats[i % GHPalette.Coats.Length];
                    GHMesh.Box(e.t, new Vector3(0, 0.75f, 0), new Vector3(0.6f, 0.75f, 0.4f), GHMat.Lit(new Color(0.16f, 0.55f, 0.25f)), false);
                    GHMesh.Box(e.t, new Vector3(0, 0.3f, 0), new Vector3(0.55f, 0.3f, 0.38f), GHMat.Lit(coat), false);
                    GHMesh.Ball(e.t, new Vector3(0, 1.38f, 0), 0.3f, GHMat.Lit(GHPalette.Skin));
                    GHMesh.MeshObj("Hat", e.t, GHMesh.Cone(8), GHMat.Lit(GHPalette.GiftRed), new Vector3(0, 1.55f, 0), new Vector3(0.5f, 0.6f, 0.5f));
                    GHMesh.Ball(e.t, new Vector3(0, 2.15f, 0), 0.1f, GHMat.Lit(Color.white));
                    GHMesh.Ball(e.t, new Vector3(0, 1.05f, -0.22f), 0.08f, GHMat.Glow(GHPalette.Gold));
                    Sign(e.t, "!", new Vector3(0, 2.7f, 0), GHPalette.Gold);
                    float a = owner.Rand(0f, Mathf.PI * 2f);
                    e.dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    elves.Add(e);
                }
            }

            public override void Tick(float dt, Vector3 player, Transform playerT)
            {
                foreach (var e in elves)
                {
                    if (e.caught || e.t == null) continue;
                    var p = e.t.position;
                    var away = p - player; away.y = 0f;
                    float dist = away.magnitude;
                    if (dist < 1.8f)
                    {
                        e.caught = true;
                        got++;
                        GHVfx.Celebrate(p + Vector3.up);
                        owner.Pay(p + Vector3.up * 2f, 200, "Caught! +200");
                        owner.Play("star");
                        UnityEngine.Object.Destroy(e.t.gameObject);
                        continue;
                    }
                    bool scared = dist < 14f;
                    e.turn -= dt;
                    if (scared) e.dir = Vector3.Slerp(e.dir, away.normalized, dt * 3f);
                    else if (e.turn <= 0f)
                    {
                        float a = owner.Rand(0f, Mathf.PI * 2f);
                        e.dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        e.turn = owner.Rand(1.5f, 3.5f);
                    }
                    // stay in the hunt area: steer back toward the middle near the edge
                    var fromCenter = p - owner.c.center; fromCenter.y = 0f;
                    if (fromCenter.magnitude > owner.R * 0.95f) e.dir = Vector3.Slerp(e.dir, -fromCenter.normalized, dt * 4f);
                    float speed = scared ? 8.6f : 2.2f;
                    var step = p + e.dir.normalized * speed * dt;
                    var test = step;
                    if (!owner.c.spotClear(ref test))
                    {
                        // blocked: try turning left or right
                        var left = new Vector3(-e.dir.z, 0f, e.dir.x);
                        var alt = p + left * speed * dt * (owner.rnd.Next(2) == 0 ? 1f : -1f);
                        test = alt;
                        if (!owner.c.spotClear(ref test)) { e.dir = -e.dir; continue; }
                        e.dir = (alt - p).normalized;
                    }
                    e.hop += dt * (scared ? 14f : 6f);
                    test.y += Mathf.Abs(Mathf.Sin(e.hop)) * (scared ? 0.35f : 0.12f);
                    e.t.position = test;
                    if (e.dir.sqrMagnitude > 0.01f) e.t.rotation = Quaternion.LookRotation(-e.dir, Vector3.up);
                }
            }

            public override bool Target(out Vector3 at, out string label)
            {
                at = Vector3.zero; label = null;
                float best = float.MaxValue;
                foreach (var e in elves)
                {
                    if (e.caught || e.t == null) continue;
                    var cam = Camera.main;
                    float d = cam != null ? (e.t.position - cam.transform.position).sqrMagnitude : 0f;
                    if (d < best) { best = d; at = e.t.position; label = "Runaway elf"; }
                }
                return label != null;
            }
        }

        // ============================================================= snowball targets
        class Snow : Task
        {
            class B { public Transform t; public Vector3 basePos; public float phase; public bool hit; }
            class Ball { public Transform t; public Vector3 v; public float life; }
            readonly List<B> balloons = new List<B>();
            readonly List<Ball> balls = new List<Ball>();
            float cooldown;
            public override string Name { get { return "Snowball the Grinch balloons"; } }
            public override string Verb { get { return "Hit " + need + " Grinch balloons with snowballs (F / right mouse / Throw)"; } }

            public override void Begin()
            {
                for (int i = 0; i < need; i++)
                {
                    var p = owner.Spot(12f);
                    var b = new B { basePos = p + Vector3.up * owner.Rand(4f, 7f), phase = owner.Rand(0f, 6f) };
                    b.t = new GameObject("Grinch balloon").transform;
                    b.t.SetParent(owner.root, false);
                    b.t.position = b.basePos;
                    GHMesh.Ball(b.t, Vector3.zero, 0.95f, GHMat.Lit(new Color(0.35f, 0.7f, 0.2f), 0.5f));
                    GHMesh.Ball(b.t, new Vector3(-0.3f, 0.2f, -0.82f), 0.17f, GHMat.Lit(new Color(1f, 0.95f, 0.3f)));
                    GHMesh.Ball(b.t, new Vector3(0.3f, 0.2f, -0.82f), 0.17f, GHMat.Lit(new Color(1f, 0.95f, 0.3f)));
                    GHMesh.Box(b.t, new Vector3(0f, -0.3f, -0.85f), new Vector3(0.7f, 0.12f, 0.1f), GHMat.Lit(new Color(0.15f, 0.25f, 0.1f)), false);
                    GHMesh.MeshObj("Hat", b.t, GHMesh.Cone(8), GHMat.Lit(GHPalette.GiftRed), new Vector3(0f, 0.75f, 0f), new Vector3(0.9f, 1f, 0.9f));
                    GHMesh.Box(b.t, new Vector3(0f, -1.9f, 0f), new Vector3(0.03f, 2f, 0.03f), GHMat.Lit(Color.white), false);
                    balloons.Add(b);
                }
            }

            public override void Tick(float dt, Vector3 player, Transform playerT)
            {
                float time = Time.time;
                foreach (var b in balloons)
                {
                    if (b.hit || b.t == null) continue;
                    b.t.position = b.basePos + new Vector3(Mathf.Sin(time * 0.7f + b.phase) * 1.2f, Mathf.Sin(time * 1.3f + b.phase) * 0.6f, 0f);
                    var cam = Camera.main;
                    if (cam != null) { var look = b.t.position - cam.transform.position; look.y = 0f; if (look.sqrMagnitude > 0.01f) b.t.rotation = Quaternion.LookRotation(look); }
                }

                cooldown -= dt;
                if (GHInput.ThrowPressed() && cooldown <= 0f)
                {
                    cooldown = 0.35f;
                    var cam = Camera.main;
                    var fwd = cam != null ? cam.transform.forward : playerT.forward;
                    fwd.y = Mathf.Clamp(fwd.y + 0.2f, -0.2f, 0.9f);
                    // gentle aim help toward the nearest balloon in front
                    B best = null; float bestDot = 0.9f;
                    foreach (var b in balloons)
                    {
                        if (b.hit || b.t == null) continue;
                        var to = (b.t.position - (player + Vector3.up * 1.6f)).normalized;
                        float dot = Vector3.Dot(to, fwd.normalized);
                        if (dot > bestDot) { bestDot = dot; best = b; }
                    }
                    var start = player + Vector3.up * 1.7f + playerT.forward * 0.6f;
                    Vector3 v;
                    if (best != null)
                    {
                        var to = best.t.position - start;
                        float flight = Mathf.Clamp(to.magnitude / 28f, 0.25f, 1.4f);
                        v = to / flight - 0.5f * Physics.gravity * flight;
                    }
                    else v = fwd.normalized * 28f;
                    var ball = new Ball { v = v, life = 2.5f };
                    ball.t = GHMesh.Ball(owner.root, start, 0.22f, GHMat.Lit(Color.white, 0.3f)).transform;
                    balls.Add(ball);
                    owner.Play("jump");
                }

                for (int i = balls.Count - 1; i >= 0; i--)
                {
                    var bl = balls[i];
                    bl.life -= dt;
                    bl.v += Physics.gravity * dt;
                    var p = bl.t.position + bl.v * dt;
                    bl.t.position = p;
                    bool gone = bl.life <= 0f || p.y < owner.c.groundY(p.x, p.z) - 0.2f;
                    foreach (var b in balloons)
                    {
                        if (b.hit || b.t == null) continue;
                        if ((b.t.position - p).sqrMagnitude < 1.6f * 1.6f)
                        {
                            b.hit = true;
                            got++;
                            GHVfx.Star(b.t.position, 1f);
                            owner.Pay(b.t.position, 180, "Splat! +180");
                            owner.Play("star");
                            UnityEngine.Object.Destroy(b.t.gameObject);
                            gone = true;
                            break;
                        }
                    }
                    if (gone) { UnityEngine.Object.Destroy(bl.t.gameObject); balls.RemoveAt(i); }
                }
            }

            public override bool Target(out Vector3 at, out string label)
            {
                at = Vector3.zero; label = null;
                float best = float.MaxValue;
                var cam = Camera.main;
                foreach (var b in balloons)
                {
                    if (b.hit || b.t == null) continue;
                    float d = cam != null ? (b.t.position - cam.transform.position).sqrMagnitude : 0f;
                    if (d < best) { best = d; at = b.t.position - Vector3.up * 4f; label = "Grinch balloon"; }
                }
                return label != null;
            }

            public override void End()
            {
                foreach (var bl in balls) if (bl.t != null) UnityEngine.Object.Destroy(bl.t.gameObject);
                balls.Clear();
            }
        }
    }
}

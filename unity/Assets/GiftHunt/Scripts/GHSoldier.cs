// Legon Ops - an enemy soldier. A small state machine (fps-shooter and game-ai skills):
//   Advance  move toward the player's last known position, steering around walls
//   Alert    spotted the player: turn and wait a reaction delay before the first shot
//   Attack   burst fire with pauses and reloads; the first shots of an engagement miss on purpose
//   Search   lost sight: go to the last known position, then advance again
// Shots are resolved by a hit chance that falls with distance, player movement and crouching.
using UnityEngine;

namespace GiftHunt
{
    public class GHSoldier : MonoBehaviour
    {
        enum State { Advance, Alert, Attack, Search }

        public float health = 100f;
        public bool Alive { get { return health > 0f; } }
        public float speed = 3.6f;
        public float accuracy = 1f;     // mission scales this up
        public float damage = 9f;

        public static int Layer = 1;
        // Attack tokens: only a few soldiers may fire at once, so the player is never shot by everyone together.
        // (Idea from the open-source FirstPersonEngine; written fresh here.)
        public static int TokensFree = 3;
        bool hasToken;
        public float LastShot = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TokensFree = 3; }

        void ReleaseToken() { if (hasToken) { hasToken = false; TokensFree++; } }
        void OnDisable() { ReleaseToken(); }    // hitboxes live on TransparentFX so walking and sight checks skip them
        const int WorldMask = ~((1 << 1) | (1 << 2));

        GHFpsPlayer player;
        GHLegon campus;
        State state = State.Advance;
        Vector3 lastKnown, steer;
        float stateTime, steerTime, burstLeft, nextShot, cooldown, engagementShots, deadTime, walkPhase, repathTime;
        int magazine = 30;
        Transform body, legL, legR, armR, gun, muzzle;
        readonly System.Random rnd = new System.Random();

        public static GHSoldier Spawn(Transform parent, Vector3 at, GHFpsPlayer player, GHLegon campus, float accuracy)
        {
            var go = new GameObject("Hostile");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var s = go.AddComponent<GHSoldier>();
            s.player = player; s.campus = campus; s.accuracy = accuracy;
            s.lastKnown = player.transform.position;
            s.Build();
            return s;
        }

        // ------------------------------------------------------------- model and hitboxes
        void Build()
        {
            var camo = GHMat.Lit(new Color(0.32f, 0.34f, 0.24f), 0.1f);
            var camoDark = GHMat.Lit(new Color(0.22f, 0.24f, 0.17f), 0.1f);
            var vest = GHMat.Lit(new Color(0.18f, 0.19f, 0.15f), 0.15f);
            var skin = GHMat.Lit(new Color(0.45f, 0.3f, 0.22f), 0.2f);
            var boots = GHMat.Lit(new Color(0.08f, 0.08f, 0.08f), 0.2f);
            var metal = GHMat.Lit(new Color(0.1f, 0.1f, 0.11f), 0.4f);

            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            legL = Limb("Leg L", new Vector3(-0.13f, 0.9f, 0f), new Vector3(0.18f, 0.9f, 0.2f), camoDark, boots);
            legR = Limb("Leg R", new Vector3(0.13f, 0.9f, 0f), new Vector3(0.18f, 0.9f, 0.2f), camoDark, boots);
            GHMesh.Box(body, new Vector3(0, 1.25f, 0), new Vector3(0.5f, 0.65f, 0.28f), camo, false);
            GHMesh.Box(body, new Vector3(0, 1.3f, -0.02f), new Vector3(0.54f, 0.45f, 0.34f), vest, false);
            GHMesh.Ball(body, new Vector3(0, 1.75f, 0), 0.15f, skin);
            GHMesh.Ball(body, new Vector3(0, 1.82f, 0), 0.17f, camoDark).transform.localScale = new Vector3(0.36f, 0.24f, 0.38f);
            GHMesh.Box(body, new Vector3(-0.3f, 1.3f, -0.12f), new Vector3(0.14f, 0.5f, 0.14f), camo, false).transform.localRotation = Quaternion.Euler(-60f, 0, 0);
            armR = new GameObject("Arm R").transform;
            armR.SetParent(body, false);
            armR.localPosition = new Vector3(0.3f, 1.48f, 0f);
            GHMesh.Box(armR, new Vector3(0, -0.2f, -0.05f), new Vector3(0.14f, 0.5f, 0.14f), camo, false);
            armR.localRotation = Quaternion.Euler(-70f, 0, 0);
            gun = new GameObject("Rifle").transform;
            gun.SetParent(body, false);
            gun.localPosition = new Vector3(0.1f, 1.35f, -0.1f);
            gun.localRotation = Quaternion.Euler(0f, 180f, 0f);   // soldiers face -Z
            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(gun, false);
            Vector3 mz; float top;
            if (GHObj.Spawn("AssaultRifle_1", gun, 0.85f, out mz, out top) != null) muzzle.localPosition = mz;
            else
            {
                GHMesh.Box(gun, new Vector3(0, 0, 0.2f), new Vector3(0.06f, 0.09f, 0.7f), metal, false);
                GHMesh.Box(gun, new Vector3(0, -0.1f, 0.15f), new Vector3(0.04f, 0.14f, 0.06f), metal, false);
                muzzle.localPosition = new Vector3(0, 0, 0.6f);
            }

            // hitboxes: head (2.5x via the weapon), torso, legs (0.75x)
            Hitbox(new Vector3(0, 1.78f, 0), new Vector3(0.3f, 0.32f, 0.3f), 1f, true);
            Hitbox(new Vector3(0, 1.25f, 0), new Vector3(0.56f, 0.7f, 0.36f), 1f, false);
            Hitbox(new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.9f, 0.26f), 0.75f, false);
        }

        Transform Limb(string name, Vector3 hip, Vector3 size, Material m, Material boot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(body, false);
            t.localPosition = hip;
            GHMesh.Box(t, new Vector3(0, -size.y * 0.5f, 0), size, m, false);
            GHMesh.Box(t, new Vector3(0, -size.y + 0.06f, -0.05f), new Vector3(size.x + 0.02f, 0.12f, size.z + 0.12f), boot, false);
            return t;
        }

        void Hitbox(Vector3 center, Vector3 size, float mult, bool head)
        {
            var g = new GameObject(head ? "Head hitbox" : "Hitbox");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = center;
            g.layer = Layer;
            var b = g.AddComponent<BoxCollider>();
            b.size = size;
            var hb = g.AddComponent<GHHitbox>();
            hb.soldier = this; hb.multiplier = mult; hb.head = head;
        }

        // ------------------------------------------------------------- damage
        /// Returns true when this hit kills the soldier
        public bool TakeDamage(float dmg, Vector3 from)
        {
            if (!Alive) return false;
            health -= dmg;
            lastKnown = from;
            if (state == State.Advance || state == State.Search) { state = State.Alert; stateTime = 0f; }
            if (health > 0f) return false;
            deadTime = 0f;
            ReleaseToken();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            return true;
        }

        // ------------------------------------------------------------- AI
        Vector3 Eye { get { return transform.position + Vector3.up * 1.7f; } }

        bool CanSee()
        {
            var target = player.HeadPosition;
            var d = target - Eye;
            if (d.magnitude > 95f) return false;
            return !Physics.Raycast(Eye, d.normalized, d.magnitude - 0.5f, WorldMask, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!Alive) { Die(dt); return; }
            if (player == null || !player.Alive) { Animate(0f, dt); return; }

            stateTime += dt;
            bool sees = CanSee();
            if (sees) lastKnown = player.transform.position;
            float dist = Vector3.Distance(transform.position, player.transform.position);
            float move = 0f;

            switch (state)
            {
                case State.Advance:
                    if (sees && dist < 70f) { state = State.Alert; stateTime = 0f; engagementShots = 0; break; }
                    move = MoveToward(lastKnown, dt, 1f);
                    if (stateTime > 2f) { lastKnown = player.transform.position; stateTime = 0f; }
                    break;
                case State.Alert:
                    Face(player.transform.position, dt * 8f);
                    if (stateTime > 0.35f + (float)rnd.NextDouble() * 0.3f) { state = State.Attack; stateTime = 0f; burstLeft = 0; cooldown = 0f; }
                    break;
                case State.Attack:
                    if (!sees) { state = State.Search; stateTime = 0f; ReleaseToken(); break; }
                    Face(player.transform.position, dt * 10f);
                    if (dist > 45f) move = MoveToward(player.transform.position, dt, 0.6f);
                    Shoot(dt, dist);
                    break;
                case State.Search:
                    if (sees) { state = State.Alert; stateTime = 0f; break; }
                    move = MoveToward(lastKnown, dt, 1.1f);
                    if (stateTime > 6f || Vector3.Distance(transform.position, lastKnown) < 2f) { state = State.Advance; stateTime = 0f; lastKnown = player.transform.position; }
                    break;
            }
            Animate(move, dt);
        }

        void Shoot(float dt, float dist)
        {
            cooldown -= dt;
            if (cooldown > 0f) return;
            if (burstLeft <= 0)
            {
                if (magazine <= 0) { magazine = 30; cooldown = 2.2f; return; }
                if (!hasToken)
                {
                    if (TokensFree <= 0) { cooldown = 0.3f; return; }
                    TokensFree--; hasToken = true;
                }
                burstLeft = 3 + rnd.Next(3);
            }
            nextShot -= dt;
            if (nextShot > 0f) return;
            nextShot = 0.11f;
            burstLeft--; magazine--;
            if (burstLeft <= 0) { cooldown = 0.9f + (float)rnd.NextDouble() * 1.1f; ReleaseToken(); }
            LastShot = Time.time;

            // hit chance: falls with distance, a moving or crouching player, and the first shots always miss
            var pv = player.GetComponent<CharacterController>().velocity;
            float chance = 0.5f * accuracy - dist * 0.006f - (new Vector2(pv.x, pv.z).magnitude > 6f ? 0.16f : 0f) - (player.transform.position.y + 1.2f > player.HeadPosition.y ? 0.1f : 0f);
            chance = Mathf.Clamp(chance, 0.05f, 0.55f);
            bool hit = engagementShots >= 2 && rnd.NextDouble() < chance;
            engagementShots++;
            var target = player.HeadPosition + Vector3.down * 0.35f;
            if (!hit) target += new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.3f, (float)rnd.NextDouble() - 0.5f) * Mathf.Lerp(1.5f, 3.5f, dist / 60f);
            var from = muzzle.position;
            var tr = GHFpsPlayer.MakeTracer(from, target, new Color(1f, 0.75f, 0.4f, 0.8f), 0.025f);
            Destroy(tr.gameObject, 0.06f);
            GHSfx.PlayAt("enemy", from, 0.7f);
            if (hit) player.TakeDamage(damage, transform.position);
        }

        void Face(Vector3 p, float rate)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-d.normalized, Vector3.up), Mathf.Clamp01(rate));
        }

        // Steering: head for the goal; if a wall is ahead, try angles to the side and keep that for a moment
        float MoveToward(Vector3 goal, float dt, float pace)
        {
            var to = goal - transform.position; to.y = 0f;
            if (to.magnitude < 1.5f) return 0f;
            var want = to.normalized;
            steerTime -= dt;
            if (steerTime <= 0f || Blocked(steer)) steer = want;
            if (Blocked(steer))
            {
                foreach (float a in new[] { 40f, -40f, 80f, -80f, 120f, -120f })
                {
                    var alt = Quaternion.Euler(0, a, 0) * want;
                    if (!Blocked(alt)) { steer = alt; steerTime = 0.8f; break; }
                }
            }
            var step = transform.position + steer * speed * pace * dt;
            if (campus != null && campus.InsideBuilding(step.x, step.z)) { steerTime = 0f; return 0f; }
            RaycastHit g;
            if (Physics.Raycast(step + Vector3.up * 2f, Vector3.down, out g, 6f, WorldMask, QueryTriggerInteraction.Ignore)) step.y = g.point.y;
            else if (campus != null) step.y = campus.HeightAt(step.x, step.z);
            transform.position = step;
            Face(transform.position + steer, dt * 6f);
            return speed * pace;
        }

        bool Blocked(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.01f) return true;
            return Physics.SphereCast(transform.position + Vector3.up * 1f, 0.35f, dir, out _, 1.6f, WorldMask, QueryTriggerInteraction.Ignore);
        }

        void Animate(float speedNow, float dt)
        {
            walkPhase += dt * speedNow * 2.6f;
            float swing = speedNow > 0.1f ? Mathf.Sin(walkPhase) * 32f : 0f;
            legL.localRotation = Quaternion.Euler(swing, 0, 0);
            legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            body.localPosition = new Vector3(0, speedNow > 0.1f ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.05f : 0f, 0);
        }

        void Die(float dt)
        {
            deadTime += dt;
            float t = Mathf.Clamp01(deadTime / 0.45f);
            body.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 88f, t * t), 0, 0);
            body.localPosition = new Vector3(0, Mathf.Lerp(0f, -0.05f, t), 0);
            if (deadTime > 6f) Destroy(gameObject);
        }
    }
}

// Legon Ops - the first-person soldier: movement (walk, sprint, crouch, jump), mouse look with ADS scaling,
// three weapons written as data (rifle, shotgun, pistol), hitscan shots from the camera with disc spread,
// fire timing on a scheduled clock, recoil as a decaying offset, reloads, grenades, health with regeneration,
// and camera shake from decaying trauma (fps-shooter and game-feel skills).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GiftHunt
{
    public class GHWeaponDef
    {
        public string name;
        public float damage, headMult, rate, near, far, minFalloff;
        public int pellets = 1, mag, reserve;
        public float reload, hipSpread, adsSpread, spreadPerShot, maxSpread;
        public float recoilPitch, recoilYaw, adsFov;
        public bool auto;
        public string sound;
    }

    public class GHFpsPlayer : MonoBehaviour
    {
        // ---- weapon data (mid "military" TTK band: rifle body kill in 0.18 s, one headshot plus one body)
        public static readonly GHWeaponDef[] Weapons =
        {
            new GHWeaponDef { name = "M-16 Rifle", damage = 34, headMult = 2.5f, rate = 11f, near = 30, far = 70, minFalloff = 0.6f, mag = 30, reserve = 150, reload = 2.1f, hipSpread = 1.8f, adsSpread = 0.12f, spreadPerShot = 0.35f, maxSpread = 4f, recoilPitch = 0.75f, recoilYaw = 0.25f, adsFov = 42f, auto = true, sound = "rifle" },
            new GHWeaponDef { name = "Pump Shotgun", damage = 14, headMult = 1.5f, rate = 1.25f, near = 8, far = 25, minFalloff = 0.2f, pellets = 8, mag = 6, reserve = 36, reload = 2.8f, hipSpread = 5f, adsSpread = 3.5f, spreadPerShot = 0f, maxSpread = 5f, recoilPitch = 4.5f, recoilYaw = 0.6f, adsFov = 52f, auto = false, sound = "shotgun" },
            new GHWeaponDef { name = "Sidearm", damage = 40, headMult = 2.5f, rate = 5f, near = 20, far = 45, minFalloff = 0.5f, mag = 12, reserve = 72, reload = 1.4f, hipSpread = 1.1f, adsSpread = 0.1f, spreadPerShot = 0.5f, maxSpread = 3f, recoilPitch = 1.6f, recoilYaw = 0.3f, adsFov = 50f, auto = false, sound = "pistol" },
        };

        public const float HipFov = 62f;          // vertical; about 95 degrees horizontal at 16:9
        const float ViewScale = 0.3f;
        public const float MaxHealth = 100f;
        public float sensitivity = 0.08f;        // degrees per mouse pixel at hip
        public float walk = 5.2f, sprint = 8.4f, crouchSpeed = 2.8f, jumpHeight = 1.1f, gravity = -24f;

        public bool controlEnabled;
        public float Health { get; private set; }
        public bool Alive { get { return Health > 0f; } }
        public int Current { get; private set; }
        public int Grenades { get; private set; }
        public int ShotsFired, ShotsHit;
        public int[] InMag = new int[3], Reserve = new int[3];
        public bool Reloading { get { return reloadLeft > 0f; } }
        public float SpreadNow { get { return spread; } }
        public bool Aiming { get { return aim > 0.5f; } }

        public event Action<GHSoldier, bool, bool> Hit;          // soldier, headshot, killed
        public event Action<Vector3> Hurt;                       // direction the damage came from
        public event Action Died;

        CharacterController cc;
        Camera cam;
        Transform head, viewRoot;
        readonly Transform[] models = new Transform[3];
        readonly Transform[] muzzles = new Transform[3];
        GameObject flash;
        static readonly Vector3 FlashSize = new Vector3(0.05f, 0.05f, 0.08f);   // viewmodel units (x ViewScale = about 1.5 cm)
        Light flashLight;
        float yaw, pitch, vy, aim, spread, recoilPitch, recoilYaw, nextShot, lastShot = -9f, reloadLeft, switchLeft;
        float lastHurt = -9f, trauma, shakeT, bob, flashLeft, standHeight = 1.8f;
        int shotIndex;
        bool grounded, triggerWasDown, crouchWasDown;
        float slideLeft;
        Vector3 slideDir;
        readonly System.Random rnd = new System.Random();
        readonly List<Tracer> tracers = new List<Tracer>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Grenade> grenades = new List<Grenade>();

        class Tracer { public LineRenderer lr; public float life; }
        class Spark { public Transform t; public Vector3 v; public float life; }
        class Grenade { public Rigidbody rb; public float fuse; }

        // ------------------------------------------------------------- setup
        public void Init(Camera camera)
        {
            cc = GetComponent<CharacterController>();
            cc.height = standHeight; cc.radius = 0.35f; cc.center = new Vector3(0, standHeight * 0.5f, 0);
            cc.stepOffset = 0.45f; cc.slopeLimit = 50f;
            cam = camera;
            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            head.localPosition = new Vector3(0, 1.62f, 0);
            cam.transform.SetParent(head, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.02f;
            cam.fieldOfView = HipFov;
            viewRoot = new GameObject("Viewmodel").transform;
            viewRoot.SetParent(cam.transform, false);
            // The gun is drawn at 30% size and 30% distance: from the eye it looks exactly the same, but it stays
            // inside the player's body radius, so it no longer pokes through walls (no second camera needed).
            viewRoot.localScale = Vector3.one * ViewScale;
            for (int i = 0; i < 3; i++) BuildModel(i);
            flash = GHMesh.Box(viewRoot, Vector3.zero, FlashSize, GHMat.Glow(new Color(1f, 0.7f, 0.3f)), false);
            flash.transform.localRotation = Quaternion.Euler(0, 0, 45);
            flash.SetActive(false);
            flashLight = new GameObject("Muzzle light").AddComponent<Light>();
            flashLight.transform.SetParent(viewRoot, false);
            flashLight.type = LightType.Point; flashLight.range = 5f; flashLight.intensity = 1.2f;
            flashLight.color = new Color(1f, 0.8f, 0.5f);
            flashLight.enabled = false;
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        }

        public void Spawn(Vector3 pos, float facing)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = facing; pitch = 0f; vy = 0f;
            // the menu flies the camera around the campus, so take it back into the head every spawn
            cam.transform.SetParent(head, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.fieldOfView = HipFov;
            Health = MaxHealth;
            Grenades = 3;
            for (int i = 0; i < 3; i++) { InMag[i] = Weapons[i].mag; Reserve[i] = Weapons[i].reserve; }
            Current = 0;
            reloadLeft = 0f; switchLeft = 0f; recoilPitch = recoilYaw = 0f; trauma = 0f; spread = Weapons[0].hipSpread;
            ShotsFired = ShotsHit = 0;
            ShowModel();
        }

        public void AddAmmo(int fraction)
        {
            for (int i = 0; i < 3; i++) Reserve[i] = Mathf.Min(Weapons[i].reserve * 2, Reserve[i] + Mathf.Max(2, Weapons[i].mag / fraction));
        }

        public void Heal(float amount) { if (Alive) Health = Mathf.Min(MaxHealth, Health + amount); }

        public void AddTrauma(float t) { trauma = Mathf.Min(1f, trauma + t); }

        public Vector3 HeadPosition { get { return head.position; } }
        public float Yaw { get { return yaw; } }

        // ------------------------------------------------------------- weapon models (built from boxes)
        // CC0 models from the Ultimate Gun Pack by Quaternius (Resources/Guns), with the box guns as a fallback
        static readonly string[] ModelFiles = { "AssaultRifle2_1", "Shotgun_1", "Pistol_1" };
        static readonly float[] ModelLengths = { 0.9f, 0.95f, 0.22f };
        readonly float[] sightY = { 0.125f, 0.11f, 0.105f };

        void BuildModel(int i)
        {
            var root = new GameObject(Weapons[i].name).transform;
            root.SetParent(viewRoot, false);
            Vector3 mz; float top;
            var real = GHObj.Spawn(ModelFiles[i], root, ModelLengths[i], out mz, out top);
            if (real != null)
            {
                var mm = new GameObject("Muzzle").transform;
                mm.SetParent(root, false);
                mm.localPosition = mz;
                sightY[i] = Mathf.Max(0.05f, top - 0.012f);
                models[i] = root; muzzles[i] = mm;
                return;
            }
            var metal = GHMat.Lit(new Color(0.13f, 0.14f, 0.15f), 0.45f);
            var dark = GHMat.Lit(new Color(0.07f, 0.07f, 0.08f), 0.3f);
            var furniture = GHMat.Lit(new Color(0.24f, 0.22f, 0.18f), 0.2f);
            var wood = GHMat.Lit(new Color(0.42f, 0.27f, 0.15f), 0.25f);
            Vector3 muzzle;
            if (i == 0)
            {
                GHMesh.Box(root, new Vector3(0, 0, 0.1f), new Vector3(0.07f, 0.09f, 0.42f), metal, false);         // receiver
                GHMesh.Box(root, new Vector3(0, 0.005f, 0.42f), new Vector3(0.06f, 0.07f, 0.26f), furniture, false); // handguard
                GHMesh.Box(root, new Vector3(0, 0.015f, 0.68f), new Vector3(0.022f, 0.022f, 0.3f), dark, false);   // barrel
                GHMesh.Box(root, new Vector3(0, -0.1f, 0.14f), new Vector3(0.045f, 0.16f, 0.07f), dark, false);   // magazine
                GHMesh.Box(root, new Vector3(0, -0.07f, -0.04f), new Vector3(0.04f, 0.11f, 0.05f), furniture, false); // grip
                GHMesh.Box(root, new Vector3(0, -0.01f, -0.26f), new Vector3(0.05f, 0.08f, 0.22f), furniture, false); // stock
                GHMesh.Box(root, new Vector3(0, 0.075f, 0.08f), new Vector3(0.03f, 0.05f, 0.14f), dark, false);   // carry handle / sight
                muzzle = new Vector3(0, 0.015f, 0.85f);
            }
            else if (i == 1)
            {
                GHMesh.Box(root, new Vector3(0, 0, 0.05f), new Vector3(0.075f, 0.09f, 0.32f), metal, false);
                GHMesh.Box(root, new Vector3(0, 0.02f, 0.5f), new Vector3(0.04f, 0.04f, 0.62f), dark, false);
                GHMesh.Box(root, new Vector3(0, -0.03f, 0.42f), new Vector3(0.06f, 0.05f, 0.22f), wood, false);    // pump
                GHMesh.Box(root, new Vector3(0, -0.06f, -0.05f), new Vector3(0.045f, 0.1f, 0.05f), wood, false);
                GHMesh.Box(root, new Vector3(0, -0.02f, -0.27f), new Vector3(0.055f, 0.09f, 0.26f), wood, false);
                muzzle = new Vector3(0, 0.02f, 0.82f);
            }
            else
            {
                GHMesh.Box(root, new Vector3(0, 0.02f, 0.06f), new Vector3(0.045f, 0.055f, 0.2f), metal, false);   // slide
                GHMesh.Box(root, new Vector3(0, -0.06f, -0.01f), new Vector3(0.04f, 0.12f, 0.06f), dark, false);   // grip
                muzzle = new Vector3(0, 0.025f, 0.17f);
            }
            var m = new GameObject("Muzzle").transform;
            m.SetParent(root, false);
            m.localPosition = muzzle;
            models[i] = root; muzzles[i] = m;
        }

        void ShowModel() { for (int i = 0; i < 3; i++) models[i].gameObject.SetActive(i == Current); }

        Vector3 HipPos(int i) { return i == 2 ? new Vector3(0.17f, -0.17f, 0.34f) : new Vector3(0.19f, -0.2f, 0.32f); }
        Vector3 AdsPos(int i) { return new Vector3(0f, -sightY[i], i == 2 ? 0.3f : 0.22f); }

        // ------------------------------------------------------------- damage
        public void TakeDamage(float dmg, Vector3 from)
        {
            if (!Alive) return;
            Health = Mathf.Max(0f, Health - dmg);
            lastHurt = Time.time;
            AddTrauma(0.18f);
            GHSfx.Play("hurt", UnityEngine.Random.Range(0.9f, 1.1f), 0.7f);
            if (Hurt != null) Hurt(from);
            if (!Alive)
            {
                controlEnabled = false;
                if (Died != null) Died();
            }
        }

        // ------------------------------------------------------------- per frame
        void Update()
        {
            float dt = Time.deltaTime;
            UpdateEffects(dt);
            if (Time.timeScale <= 0f) return;
            if (!controlEnabled || !Alive) { ApplyCamera(dt, false, false); return; }

            // regeneration after 4 s without damage
            if (Time.time - lastHurt > 4f && Health < MaxHealth) Health = Mathf.Min(MaxHealth, Health + 28f * dt);

            var w = Weapons[Current];
            bool wantAim = GHInput.AimHeld() && switchLeft <= 0f;
            bool crouchHeld = GHInput.CrouchHeld();
            var move = GHInput.MoveAxis();
            bool wasSprinting = GHInput.Sprint() && move.y > 0.3f && !wantAim && !GHInput.FireHeld();
            // slide: press crouch while sprinting
            if (crouchHeld && !crouchWasDown && wasSprinting && cc.isGrounded && slideLeft <= 0f)
            {
                slideLeft = 0.75f;
                slideDir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                AddTrauma(0.12f);
                GHSfx.Play("land", 0.8f, 0.6f);
            }
            crouchWasDown = crouchHeld;
            bool crouch = crouchHeld || slideLeft > 0f;
            bool sprinting = wasSprinting && !crouch;
            aim = Mathf.MoveTowards(aim, wantAim && !sprinting ? 1f : 0f, dt * 6f);

            // look: mouse delta is a distance (no dt); zoomed look scales with the FOV ratio
            float fov = Mathf.Lerp(HipFov, w.adsFov, aim);
            float ratio = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(HipFov * 0.5f * Mathf.Deg2Rad);
            var look = GHInput.LookDelta() * sensitivity * ratio;
            yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);

            // movement
            float speed = sprinting ? sprint : crouch ? crouchSpeed : walk;
            if (aim > 0.5f) speed *= 0.6f;
            var rot = Quaternion.Euler(0, yaw, 0);
            var dir = rot * new Vector3(move.x, 0, move.y);
            grounded = cc.isGrounded;
            if (grounded && vy < 0f) vy = -2f;
            if (grounded && GHInput.JumpPressed() && !crouch) { vy = Mathf.Sqrt(2f * -gravity * jumpHeight); GHSfx.Play("jump", 1f, 0.4f); }
            vy += gravity * dt;
            if (slideLeft > 0f)
            {
                slideLeft -= dt;
                dir = slideDir;
                speed = Mathf.Lerp(3f, 12f, slideLeft / 0.75f);
            }
            cc.Move((dir * speed + Vector3.up * vy) * dt);
            float targetH = crouch ? 1.15f : standHeight;
            cc.height = Mathf.MoveTowards(cc.height, targetH, dt * 4f);
            cc.center = new Vector3(0, cc.height * 0.5f, 0);
            head.localPosition = new Vector3(0, cc.height - 0.18f, 0);
            float moving = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            bob += moving * dt * (sprinting ? 1.5f : 1.9f);

            // weapon switching
            int pick = GHInput.WeaponPressed();
            if (pick == 99) pick = (Current + 1) % 3;
            if (pick >= 0 && pick != Current) { Current = pick; switchLeft = 0.45f; reloadLeft = 0f; shotIndex = 0; ShowModel(); GHSfx.Play("reload", 1.4f, 0.4f); }
            switchLeft -= dt;

            // reload
            if (reloadLeft > 0f)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0f)
                {
                    int need = w.mag - InMag[Current];
                    int take = Mathf.Min(need, Reserve[Current]);
                    InMag[Current] += take; Reserve[Current] -= take;
                }
            }
            else if ((GHInput.ReloadPressed() || InMag[Current] == 0) && InMag[Current] < w.mag && Reserve[Current] > 0 && switchLeft <= 0f)
            {
                reloadLeft = w.reload;
                GHSfx.Play("reload", 1f, 0.6f);
            }

            // spread: grows with shots and movement, shrinks when still or aiming
            float baseSpread = Mathf.Lerp(w.hipSpread, w.adsSpread, aim) * (1f + moving * 0.12f) * (crouch ? 0.7f : 1f);
            spread = Mathf.MoveTowards(spread, baseSpread, dt * 8f);
            spread = Mathf.Max(spread, baseSpread);

            // firing on a scheduled clock (several shots in one long frame, never banked)
            bool trigger = GHInput.FireHeld();
            bool can = !sprinting && reloadLeft <= 0f && switchLeft <= 0f;
            float interval = 1f / w.rate;
            if (trigger && can && (w.auto || !triggerWasDown))
            {
                float now = Time.time;
                if (nextShot < now - interval) nextShot = now;
                int guard = 0;
                while (nextShot <= now && guard++ < 4)
                {
                    if (InMag[Current] <= 0) { GHSfx.Play("empty", 1f, 0.6f); nextShot = now + 0.25f; break; }
                    Fire(w);
                    nextShot += interval;
                    if (!w.auto) break;
                }
            }
            triggerWasDown = trigger;
            if (Time.time - lastShot > 0.4f) shotIndex = 0;

            // grenade
            if (GHInput.GrenadePressed() && Grenades > 0) ThrowGrenade();

            ApplyCamera(dt, sprinting, crouch);
        }

        void Fire(GHWeaponDef w)
        {
            InMag[Current]--;
            ShotsFired++;
            lastShot = Time.time;
            GHSfx.Play(w.sound, UnityEngine.Random.Range(0.95f, 1.05f), 0.8f);
            bool anyHit = false, headHit = false, kill = false;
            GHSoldier hitSoldier = null;
            float total = 0f;
            for (int p = 0; p < w.pellets; p++)
            {
                var dir = Spread(cam.transform.forward, (w.pellets > 1 ? Mathf.Lerp(w.hipSpread, w.adsSpread, aim) : spread) * Mathf.Deg2Rad);
                RaycastHit hit;
                Vector3 end = cam.transform.position + dir * 250f;
                if (Physics.Raycast(cam.transform.position, dir, out hit, 250f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    var hb = hit.collider.GetComponent<GHHitbox>();
                    if (hb != null && hb.soldier != null && hb.soldier.Alive)
                    {
                        float fall = hit.distance <= w.near ? 1f : hit.distance >= w.far ? w.minFalloff : Mathf.Lerp(1f, w.minFalloff, (hit.distance - w.near) / (w.far - w.near));
                        float dmg = w.damage * fall * (hb.head ? w.headMult : hb.multiplier);
                        total += dmg;
                        anyHit = true; headHit |= hb.head; hitSoldier = hb.soldier;
                        if (hb.soldier.TakeDamage(dmg, transform.position)) kill = true;
                    }
                    else Sparks(hit.point, hit.normal);
                }
                if (p == 0) AddTracer(muzzles[Current].position, end);
            }
            if (anyHit) { ShotsHit++; GHSfx.Play("hit", headHit ? 1.4f : 1f, 0.7f); if (Hit != null) Hit(hitSoldier, headHit, kill); }

            // recoil as an offset that decays; a learnable pattern (up, then alternating sideways)
            recoilPitch += w.recoilPitch * (1f - aim * 0.35f);
            recoilYaw += w.recoilYaw * (shotIndex % 4 < 2 ? 1f : -1f) * (shotIndex > 2 ? 1f : 0.3f);
            shotIndex++;
            spread = Mathf.Min(w.maxSpread, spread + w.spreadPerShot);
            AddTrauma(w.pellets > 1 ? 0.22f : 0.06f);
            flashLeft = 0.05f;
        }

        // A random direction inside a cone (uniform over the disc)
        Vector3 Spread(Vector3 dir, float rad)
        {
            if (rad <= 0f) return dir;
            float r = rad * Mathf.Sqrt((float)rnd.NextDouble()), th = (float)rnd.NextDouble() * Mathf.PI * 2f;
            var right = cam.transform.right; var up = cam.transform.up;
            return (dir + right * Mathf.Tan(r) * Mathf.Cos(th) + up * Mathf.Tan(r) * Mathf.Sin(th)).normalized;
        }

        void ApplyCamera(float dt, bool sprinting, bool crouch)
        {
            recoilPitch = Mathf.MoveTowards(recoilPitch, 0f, dt * (Time.time - lastShot > 0.12f ? 14f : 3f));
            recoilYaw = Mathf.MoveTowards(recoilYaw, 0f, dt * 10f);
            trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.6f);
            shakeT += Time.unscaledDeltaTime * 30f;
            float shake = trauma * trauma;
            float sp = Mathf.Sin(shakeT * 1.7f) * 1.6f * shake, sy = Mathf.Sin(shakeT * 2.3f) * 1.6f * shake, sr = Mathf.Sin(shakeT * 1.1f) * 2.5f * shake;
            transform.rotation = Quaternion.Euler(0, yaw + recoilYaw, 0);
            head.localRotation = Quaternion.Euler(pitch - recoilPitch + sp, sy, sr);
            var w = Weapons[Current];
            cam.fieldOfView = Mathf.Lerp(HipFov, w.adsFov, aim) + (sprinting ? 4f : 0f);

            // viewmodel: hip/ADS blend, bob, sprint tilt, reload dip, kick
            float b = Mathf.Sin(bob) * (1f - aim * 0.85f);
            var pos = Vector3.Lerp(HipPos(Current), AdsPos(Current), aim) + new Vector3(b * 0.012f, Mathf.Abs(b) * 0.012f, 0f);
            if (sprinting) pos += new Vector3(-0.05f, -0.06f, -0.04f);
            float kick = Mathf.Clamp01(1f - (Time.time - lastShot) * 12f);
            pos += new Vector3(0, 0, -0.05f * kick * (w.pellets > 1 ? 2f : 1f));
            float dip = reloadLeft > 0f ? Mathf.Sin(Mathf.Clamp01(1f - reloadLeft / w.reload) * Mathf.PI) : 0f;
            if (switchLeft > 0f) dip = Mathf.Max(dip, switchLeft / 0.45f);
            pos += new Vector3(0, -0.2f * dip, 0);
            viewRoot.localPosition = Vector3.Lerp(viewRoot.localPosition, pos * ViewScale, dt * 18f);
            viewRoot.localRotation = Quaternion.Slerp(viewRoot.localRotation, Quaternion.Euler(-kick * 4f + dip * 25f, 0, sprinting ? 18f : 0f), dt * 14f);
            // a small flash just past the barrel tip; the light sits further out so it does not blow out the gun
            Transform mz = muzzles[Current];
            flash.transform.position = mz.position + mz.forward * 0.02f;
            flashLight.transform.position = mz.position + mz.forward * 0.4f;
        }

        // ------------------------------------------------------------- effects
        void UpdateEffects(float dt)
        {
            flashLeft -= dt;
            bool f = flashLeft > 0f;
            bool show = f && aim < 0.5f;   // looking down the sights: no flash over the target, only a faint light
            if (flash.activeSelf != show) flash.SetActive(show);
            flashLight.enabled = f;
            flashLight.intensity = aim < 0.5f ? 1.2f : 0.5f;
            if (show) flash.transform.localScale = FlashSize * UnityEngine.Random.Range(0.8f, 1.2f);
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                tracers[i].life -= dt;
                if (tracers[i].life <= 0f) { Destroy(tracers[i].lr.gameObject); tracers.RemoveAt(i); }
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.life -= dt; s.v += Physics.gravity * dt; s.t.position += s.v * dt;
                s.t.localScale = Vector3.one * Mathf.Max(0f, s.life) * 0.25f;
                if (s.life <= 0f) { Destroy(s.t.gameObject); sparks.RemoveAt(i); }
            }
            for (int i = grenades.Count - 1; i >= 0; i--)
            {
                var g = grenades[i];
                g.fuse -= dt;
                if (g.fuse <= 0f) { Explode(g.rb.position); Destroy(g.rb.gameObject); grenades.RemoveAt(i); }
            }
        }

        public static LineRenderer MakeTracer(Vector3 a, Vector3 b, Color c, float width)
        {
            var go = new GameObject("Tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
            lr.startWidth = width; lr.endWidth = width * 0.4f;
            lr.material = GHMat.Glow(c, true);
            lr.startColor = c; lr.endColor = new Color(c.r, c.g, c.b, 0.1f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        void AddTracer(Vector3 a, Vector3 b)
        {
            tracers.Add(new Tracer { lr = MakeTracer(a, b, new Color(1f, 0.9f, 0.6f, 0.9f), 0.03f), life = 0.05f });
        }

        void Sparks(Vector3 at, Vector3 n)
        {
            GHSfx.PlayAt("impact", at, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                var t = GHMesh.Box(null, at, Vector3.one * 0.06f, GHMat.Glow(new Color(1f, 0.8f, 0.4f)), false).transform;
                var v = (n + UnityEngine.Random.insideUnitSphere * 0.8f).normalized * UnityEngine.Random.Range(2f, 5f);
                sparks.Add(new Spark { t = t, v = v, life = UnityEngine.Random.Range(0.15f, 0.35f) });
            }
            var dust = GHMesh.Box(null, at + n * 0.05f, Vector3.one * 0.25f, GHMat.Glow(new Color(0.7f, 0.65f, 0.55f, 0.5f), true), false).transform;
            sparks.Add(new Spark { t = dust, v = n * 0.8f, life = 0.4f });
        }

        void ThrowGrenade()
        {
            Grenades--;
            var g = GHMesh.Ball(null, cam.transform.position + cam.transform.forward * 0.6f, 0.12f, GHMat.Lit(new Color(0.2f, 0.28f, 0.16f)), true);
            g.layer = 0;
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.linearVelocity = cam.transform.forward * 17f + Vector3.up * 4f + cc.velocity * 0.5f;
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
            foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, g.GetComponent<Collider>());
            grenades.Add(new Grenade { rb = rb, fuse = 2.4f });
            GHSfx.Play("whoosh", 1.3f, 0.5f);
        }

        void Explode(Vector3 at)
        {
            GHSfx.PlayAt("boom", at, 1f);
            var ball = GHMesh.Ball(null, at, 1f, GHMat.Glow(new Color(1f, 0.6f, 0.2f, 0.85f), true)).transform;
            var light = ball.gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.range = 20f; light.intensity = 8f; light.color = new Color(1f, 0.6f, 0.3f);
            ball.gameObject.AddComponent<GHBlast>();
            const float radius = 8f;
            var done = new HashSet<GHSoldier>();
            foreach (var c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var hb = c.GetComponent<GHHitbox>();
                if (hb == null || hb.soldier == null || !hb.soldier.Alive || done.Contains(hb.soldier)) continue;
                done.Add(hb.soldier);
                float d = Vector3.Distance(at, hb.soldier.transform.position + Vector3.up);
                float dmg = Mathf.Lerp(160f, 20f, d / radius);
                bool killed = hb.soldier.TakeDamage(dmg, at);
                if (Hit != null) Hit(hb.soldier, false, killed);
            }
            float pd = Vector3.Distance(at, transform.position + Vector3.up);
            if (pd < radius) TakeDamage(Mathf.Lerp(90f, 10f, pd / radius), at);
            AddTrauma(Mathf.Lerp(0.9f, 0.2f, Mathf.Clamp01(pd / 40f)));
        }
    }
}

// Legon Ops - a first-person military shooter on the real University of Ghana campus (built from OpenStreetMap).
// Owns the game: menus, mission select, loading the campus, waves of hostile soldiers, hold-the-zone objectives,
// scoring, death and results. Missions are written as data below.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GiftHunt
{
    public class MissionDef
    {
        public int id;
        public string name, brief;
        public string[] landmarks;
        public float radius;
        public int[] waves;          // hostiles per wave
        public float hold;           // seconds to hold the zone after the waves (0 = none)
        public float accuracy = 1f;  // enemy accuracy scale
    }

    public class GHWar : MonoBehaviour
    {
        public static readonly MissionDef[] Missions =
        {
            new MissionDef { id = 1, name = "Library Siege", brief = "Hostiles have taken the area around the Balme Library. Clear them out.", landmarks = new[] { "balme" }, radius = 120, waves = new[] { 4, 6 }, accuracy = 0.8f },
            new MissionDef { id = 2, name = "Hill Assault", brief = "Push up Legon Hill and secure the Great Hall.", landmarks = new[] { "greathall" }, radius = 130, waves = new[] { 5, 7 }, accuracy = 0.9f },
            new MissionDef { id = 3, name = "Vandal City", brief = "Clear the grounds of Commonwealth Hall, then hold them.", landmarks = new[] { "fairground" }, radius = 130, waves = new[] { 5, 7 }, hold = 30, accuracy = 0.95f },
            new MissionDef { id = 4, name = "Hall to Hall", brief = "Fight between Akuafo Hall and Legon Hall.", landmarks = new[] { "workshop", "icelake" }, radius = 150, waves = new[] { 6, 8, 8 }, accuracy = 1f },
            new MissionDef { id = 5, name = "Main Gate", brief = "Hold the Main Gate on University Avenue.", landmarks = new[] { "archway", "jqb" }, radius = 140, waves = new[] { 6, 8 }, hold = 45, accuracy = 1f },
            new MissionDef { id = 6, name = "Market Sweep", brief = "Sweep the Night Market area.", landmarks = new[] { "market" }, radius = 130, waves = new[] { 7, 9 }, accuracy = 1.05f },
            new MissionDef { id = 7, name = "Stadium", brief = "Take the Athletic Oval and the stadium.", landmarks = new[] { "oval", "stadium" }, radius = 170, waves = new[] { 8, 10 }, hold = 40, accuracy = 1.1f },
            new MissionDef { id = 8, name = "Last Stand", brief = "Final battle at the Botanical Gardens.", landmarks = new[] { "gardens" }, radius = 170, waves = new[] { 8, 10, 12 }, hold = 60, accuracy = 1.15f },
        };

        enum State { Menu, Loading, Playing, Paused, Done }
        State state;
        Camera cam;
        Light sun;
        GHUI ui;
        GHWarHud hud;
        GHLegon campus;
        GHMap map;
        GHFpsPlayer player;
        MissionDef mission;
        Transform missionRoot;
        Vector3 center;
        readonly List<GHSoldier> soldiers = new List<GHSoldier>();
        int wave, kills, headshots, score;
        float elapsed, holdLeft, waveBreak, zoneRadius = 12f;
        bool holding;
        int streak;
        float uavLeft;
        class Drop { public Transform t; public bool medkit; public float life; }
        readonly List<Drop> drops = new List<Drop>();
        GameObject zone;
        string hintLine = "";

        const string ProgressKey = "legonops-unlocked";
        static int Unlocked { get { return Mathf.Max(1, PlayerPrefs.GetInt(ProgressKey, 1)); } set { PlayerPrefs.SetInt(ProgressKey, value); PlayerPrefs.Save(); } }
        static int Best(int id) { return PlayerPrefs.GetInt("legonops-best-" + id, 0); }
        static void SetBest(int id, int s) { if (s > Best(id)) { PlayerPrefs.SetInt("legonops-best-" + id, s); PlayerPrefs.Save(); } }

        // ------------------------------------------------------------- setup
        void Start()
        {
            Application.targetFrameRate = 60;
            GHSfx.Init(gameObject);
            GHSfx.MusicOn = false;

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            sun = RenderSettings.sun;
            if (sun == null) { var any = FindAnyObjectByType<Light>(); if (any != null && any.type == LightType.Directional) sun = any; }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                var m = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                m.AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            ui = new GHUI();
            ui.Build(TogglePause);
            ui.SetPlaying(false, false);
            ui.OnMap = () => { if (map != null && state == State.Playing) map.ToggleFull(); };
            ui.OnNextTarget = () => { if (map != null) map.NextTarget(); };
            hud = new GHWarHud();
            hud.Build(ui);

            var pg = new GameObject("Player");
            pg.layer = 2;
            pg.AddComponent<CharacterController>();
            player = pg.AddComponent<GHFpsPlayer>();
            player.Init(cam);
            player.Hit += OnHit;
            player.Hurt += from =>
            {
                var d = from - player.transform.position; d.y = 0f;
                float ang = Vector3.SignedAngle(player.transform.forward, d, Vector3.up);
                hud.Hurt(ang);
            };
            player.Died += () => { streak = 0; StartCoroutine(Killed()); };
            pg.SetActive(false);

            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            state = State.Loading;
            ui.Card();
            ui.Kicker("UNIVERSITY OF GHANA, LEGON");
            ui.Title("Legon Ops", 52);
            ui.Spinner("Building the real Legon campus");
            yield return null; yield return null;
            var data = GHLegon.Load();
            if (data == null)
            {
                ui.Card();
                ui.Title("Campus data missing", 34);
                ui.Sub("Legon Ops needs Resources/legon-campus.json. Run the \"Update campus data for the Unity game\" workflow on GitHub, then pull the project again.");
                yield break;
            }
            campus = new GHLegon();
            campus.Build(data);
            GHLegon.ApplyDay(cam, sun);
            map = new GHMap();
            map.Build(ui, campus);
            yield return null;
            ShowMenu();
        }

        void Cursor(bool locked)
        {
            UnityEngine.Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !locked;
        }

        // ------------------------------------------------------------- menus
        void ShowMenu()
        {
            EndMission();
            state = State.Menu;
            Cursor(false);
            int next = Mathf.Min(Unlocked, Missions.Length);
            ui.Card(560f);
            ui.Kicker("UNIVERSITY OF GHANA, LEGON");
            ui.Title("Legon Ops", 56);
            ui.Sub("A first-person shooter on the real campus, built from OpenStreetMap. Clear the waves, hold the zones, take back Legon.");
            ui.Btn(Unlocked > 1 ? "Continue  ·  Mission " + next : "Play", () => StartCoroutine(StartMission(next)), true);
            var r = ui.Row();
            ui.Btn("Missions", ShowMissions, false, r);
            ui.Btn("Controls", ShowControls, false, r);
            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) ui.Btn("Quit", Application.Quit);
        }

        void ShowMissions()
        {
            ui.Card(620f);
            ui.Title("Missions", 38);
            ui.Sub("Finish a mission to unlock the next one.");
            foreach (var m in Missions)
            {
                var md = m;
                bool locked = m.id > Unlocked;
                int best = Best(m.id);
                var b = ui.Btn(m.id + ".  " + m.name + (locked ? "   (locked)" : best > 0 ? "   ·   best " + best.ToString("N0") : ""), () => StartCoroutine(StartMission(md.id)));
                b.GetComponent<Button>().interactable = !locked;
                b.GetComponent<LayoutElement>().preferredHeight = 42;
            }
            ui.Btn("Back", ShowMenu, true);
        }

        void ShowControls()
        {
            ui.Card(620f);
            ui.Title("Controls", 38);
            ui.Sub("Mouse: look  ·  Left click: fire  ·  Right click: aim down sights");
            ui.Sub("WASD: move  ·  Shift: sprint  ·  C or Ctrl: crouch  ·  Space: jump");
            ui.Sub("R: reload  ·  1 / 2 / 3 or mouse wheel: rifle, shotgun, sidearm  ·  G: grenade");
            ui.Sub("M: campus map  ·  N: next landmark  ·  Esc: pause");
            ui.Sub("Gamepad: sticks, RT fire, LT aim, X reload, Y switch, RB grenade, B crouch, A jump.");
            ui.Note("Health comes back after a few seconds out of fire. Kills refill some ammo. Headshots deal 2.5x damage.");
            ui.Btn("Back", ShowMenu, true);
        }

        // ------------------------------------------------------------- missions
        IEnumerator StartMission(int id)
        {
            EndMission();
            mission = Missions[Mathf.Clamp(id - 1, 0, Missions.Length - 1)];
            state = State.Loading;
            ui.Card();
            ui.Kicker("MISSION " + mission.id);
            ui.Title(mission.name, 40);
            ui.Sub(mission.brief);
            yield return null;

            missionRoot = new GameObject("Mission " + mission.id).transform;
            center = new Vector3(0, campus.HeightAt(0, 0), 0);
            foreach (var k in mission.landmarks) { Vector3 lp; if (campus.Landmarks.TryGetValue(k, out lp)) { center = lp; map.SetTarget(k); break; } }
            Fence();

            var start = FreeSpot(center + new Vector3(mission.radius * 0.35f, 0, -mission.radius * 0.35f), 40f);
            var face = center - start; face.y = 0f;
            player.gameObject.SetActive(true);
            player.Spawn(start + Vector3.up * 0.1f, face.sqrMagnitude > 1f ? Quaternion.LookRotation(face).eulerAngles.y : 0f);
            kills = headshots = score = 0; elapsed = 0f; wave = 0; holding = false; holdLeft = mission.hold;
            streak = 0; uavLeft = 0f; drops.Clear();
            GHSoldier.TokensFree = 2 + mission.id / 3;
            ui.HideCard();
            hud.Show(true);
            ui.ShowRadar(true);
            ui.MapButtons(true);
            Cursor(true);
            state = State.Playing;
            player.controlEnabled = true;
            ui.Flash("MISSION " + mission.id, mission.name.ToUpperInvariant(), 1.8f);
            waveBreak = 2.5f;
        }

        void Fence()
        {
            float fr = mission.radius * 1.35f;
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                var w = new GameObject("Boundary");
                w.transform.SetParent(missionRoot, false);
                var fp = center + new Vector3(Mathf.Cos(a) * fr, 0, Mathf.Sin(a) * fr);
                fp.y = campus.HeightAt(fp.x, fp.z) + 10f;
                w.transform.position = fp;
                w.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                w.AddComponent<BoxCollider>().size = new Vector3(2f, 60f, fr * 2f * Mathf.PI / 64f + 2f);
            }
        }

        void SpawnWave()
        {
            int n = mission.waves[wave];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = center;
                for (int t = 0; t < 60; t++)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    float r = mission.radius * Random.Range(0.75f, 1.2f);
                    var c = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    if (Vector3.Distance(c, player.transform.position) < 45f) continue;
                    if (!SpotClear(ref c)) continue;
                    p = c; break;
                }
                var s = GHSoldier.Spawn(missionRoot, p, player, campus, mission.accuracy * (1f + wave * 0.06f));
                soldiers.Add(s);
            }
            wave++;
            ui.Flash("WAVE " + wave + " / " + mission.waves.Length, n + " hostiles incoming", 1.6f);
            GHSfx.Play("go", 0.8f, 0.6f);
        }

        void OnHit(GHSoldier s, bool head, bool killed)
        {
            hud.HitMarker(killed);
            if (!killed) return;
            kills++;
            if (head) headshots++;
            int pts = 100 + (head ? 50 : 0);
            score += pts;
            hud.Feed((head ? "HEADSHOT  " : "Hostile down  ") + "+" + pts, head ? new Color(1f, 0.85f, 0.4f) : Color.white);
            player.AddAmmo(3);
            player.AddTrauma(0.08f);

            // kill streak: 3 kills in a row (without dying) calls in a UAV that shows every hostile on the radar
            streak++;
            if (streak == 3 || (streak > 3 && streak % 5 == 3))
            {
                uavLeft = 25f;
                ui.Flash("UAV ONLINE", "All hostiles on the radar for 25 seconds", 1.6f);
                hud.Feed("Kill streak: UAV online", new Color(0.5f, 0.9f, 1f));
                GHSfx.Play("target", 1f, 0.8f);
            }

            // drops: ammo crates and medkits (idea from open-source wave shooters)
            float roll = Random.value;
            if (roll < 0.35f) SpawnDrop(s.transform.position, roll < 0.12f);
        }

        void SpawnDrop(Vector3 at, bool medkit)
        {
            var t = new GameObject(medkit ? "Medkit" : "Ammo").transform;
            t.SetParent(missionRoot, false);
            t.position = at + Vector3.up * 0.3f;
            if (medkit)
            {
                GHMesh.Box(t, Vector3.zero, new Vector3(0.5f, 0.3f, 0.35f), GHMat.Lit(Color.white, 0.3f), false);
                GHMesh.Box(t, new Vector3(0, 0, -0.18f), new Vector3(0.28f, 0.08f, 0.02f), GHMat.Glow(new Color(0.9f, 0.1f, 0.1f)), false);
                GHMesh.Box(t, new Vector3(0, 0, -0.18f), new Vector3(0.08f, 0.24f, 0.02f), GHMat.Glow(new Color(0.9f, 0.1f, 0.1f)), false);
            }
            else
            {
                GHMesh.Box(t, Vector3.zero, new Vector3(0.6f, 0.3f, 0.3f), GHMat.Lit(new Color(0.28f, 0.32f, 0.2f), 0.2f), false);
                GHMesh.Box(t, new Vector3(0, 0.16f, 0), new Vector3(0.5f, 0.04f, 0.2f), GHMat.Glow(new Color(1f, 0.8f, 0.3f)), false);
            }
            drops.Add(new Drop { t = t, medkit = medkit, life = 30f });
        }

        void TickDrops(float dt)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (d.t == null) { drops.RemoveAt(i); continue; }
                d.life -= dt;
                d.t.Rotate(0f, 90f * dt, 0f);
                var off = player.transform.position - d.t.position; off.y = 0f;
                if (off.magnitude < 1.6f)
                {
                    if (d.medkit) { player.Heal(50f); hud.Feed("Medkit  +50 health", new Color(0.6f, 1f, 0.6f)); }
                    else { player.AddAmmo(1); hud.Feed("Ammo picked up", new Color(1f, 0.85f, 0.45f)); }
                    GHSfx.Play("reload", 1.2f, 0.7f);
                    Destroy(d.t.gameObject); drops.RemoveAt(i); continue;
                }
                if (d.life <= 0f) { Destroy(d.t.gameObject); drops.RemoveAt(i); }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            ui.Tick(Time.unscaledDeltaTime, cam);
            if (GHInput.PausePressed() && (state == State.Playing || state == State.Paused)) TogglePause();
            if (state == State.Playing && UnityEngine.Cursor.lockState != CursorLockMode.Locked && GHInput.ClickPressed() && !ui.CardOpen) Cursor(true);

            if (state == State.Menu || state == State.Loading)
            {
                float a = Time.unscaledTime * 0.04f;
                var c = new Vector3(0, campus != null ? campus.HeightAt(0, 0) + 10f : 10f, 0);
                if (cam.transform.parent != null) cam.transform.SetParent(null, true);
                cam.transform.position = c + new Vector3(Mathf.Sin(a) * 260f, 120f, Mathf.Cos(a) * 260f);
                cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position);
                cam.fieldOfView = 60f;
                return;
            }
            if (campus != null) campus.Tick(cam);
            if (state != State.Playing) return;

            elapsed += dt;
            uavLeft -= dt;
            TickDrops(dt);
            soldiers.RemoveAll(s => s == null);
            int alive = 0;
            foreach (var s in soldiers) if (s.Alive) alive++;

            string obj;
            if (wave < mission.waves.Length || alive > 0)
            {
                if (alive == 0)
                {
                    waveBreak -= dt;
                    hintLine = wave == 0 ? "" : "Wave cleared. Next wave in " + Mathf.CeilToInt(waveBreak);
                    if (waveBreak <= 0f) { SpawnWave(); waveBreak = 5f; hintLine = ""; }
                }
                obj = "WAVE " + Mathf.Max(1, wave) + "/" + mission.waves.Length + "  ·  Hostiles left: " + alive;
            }
            else if (mission.hold > 0f && holdLeft > 0f)
            {
                if (zone == null) MakeZone();
                var d = player.transform.position - center; d.y = 0f;
                holding = d.magnitude < zoneRadius;
                if (holding) holdLeft -= dt;
                // reinforcements keep coming while the zone is held
                if (alive < 3 && Random.value < dt * 0.6f) SpawnReinforcement();
                obj = holding ? "HOLD THE ZONE  ·  " + Mathf.CeilToInt(holdLeft) + "s" : "GET TO THE ZONE (gold ring)";
                hintLine = holding ? "" : "Move into the gold ring to hold it";
            }
            else { StartCoroutine(Complete()); return; }

            hud.Tick(dt, player, obj, "Score " + score.ToString("N0") + "   ·   Kills " + kills + "   ·   " + FormatTime(elapsed), hintLine);

            // radar and map: hostiles as red dots
            var list = new List<Vector3>();
            var gifts = new List<Vector4>();
            float yawRad = player.Yaw * Mathf.Deg2Rad;
            var fwd = new Vector3(Mathf.Sin(yawRad), 0, Mathf.Cos(yawRad));
            var right = new Vector3(fwd.z, 0, -fwd.x);
            foreach (var s in soldiers)
            {
                if (!s.Alive) continue;
                var d = s.transform.position - player.transform.position; d.y = 0f;
                // like the shooters it copies: hostiles show only when they fire or are close, or with a UAV up
                bool seen = uavLeft > 0f || Time.time - s.LastShot < 2f || d.magnitude < 20f;
                if (!seen) continue;
                list.Add(new Vector3(Vector3.Dot(d, right), Vector3.Dot(d, fwd), 0));
                gifts.Add(new Vector4(s.transform.position.x, 0, s.transform.position.z, 0));
            }
            ui.Radar(list, 90f, 0f, uavLeft > 0f ? "UAV " + Mathf.CeilToInt(uavLeft) + "s" : "Hostiles: " + alive);
            map.Tick(cam, player.transform.position, player.Yaw, player.Yaw, 90f, gifts);
            if (GHInput.MapPressed()) map.ToggleFull();
            if (GHInput.NextTargetPressed()) map.NextTarget();
        }

        void SpawnReinforcement()
        {
            for (int t = 0; t < 40; t++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var c = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * mission.radius * Random.Range(0.8f, 1.1f);
                if (Vector3.Distance(c, player.transform.position) < 50f || !SpotClear(ref c)) continue;
                soldiers.Add(GHSoldier.Spawn(missionRoot, c, player, campus, mission.accuracy * 1.1f));
                return;
            }
        }

        void MakeZone()
        {
            zone = new GameObject("Hold zone");
            zone.transform.SetParent(missionRoot, false);
            zone.transform.position = FreeSpot(center, 30f);
            center = zone.transform.position;
            for (int s = 0; s < 40; s++)
            {
                float a = s * Mathf.PI * 2f / 40f;
                GHMesh.Box(zone.transform, new Vector3(Mathf.Cos(a) * zoneRadius, 0.15f, Mathf.Sin(a) * zoneRadius), new Vector3(1.2f, 0.25f, 0.35f), GHMat.Glow(GHPalette.Gold), false, -a * Mathf.Rad2Deg);
            }
            var beam = GHMesh.Prim(PrimitiveType.Cylinder, zone.transform, Vector3.up * 25f, new Vector3(0.6f, 25f, 0.6f), GHMat.Glow(new Color(1f, 0.85f, 0.3f, 0.3f), true), false);
            beam.name = "Beam";
            ui.Flash("HOLD THE ZONE", Mathf.CeilToInt(mission.hold) + " seconds inside the gold ring", 2f);
            GHSfx.Play("target", 1f, 0.8f);
        }

        static string FormatTime(float t) { int s = Mathf.FloorToInt(t); return (s / 60) + ":" + (s % 60).ToString("00"); }

        IEnumerator Complete()
        {
            state = State.Done;
            player.controlEnabled = false;
            Cursor(false);
            int accuracy = player.ShotsFired > 0 ? Mathf.RoundToInt(100f * player.ShotsHit / player.ShotsFired) : 0;
            int bonus = Mathf.RoundToInt(player.Health * 5f) + accuracy * 10;
            score += bonus;
            SetBest(mission.id, score);
            bool last = mission.id >= Missions.Length;
            Unlocked = Mathf.Max(Unlocked, mission.id + 1);
            GHSfx.Play(last ? "finale" : "win");
            ui.Flash("MISSION COMPLETE", "", 1.5f);
            yield return new WaitForSecondsRealtime(1.6f);
            hud.Show(false);
            ui.ShowRadar(false);
            ui.Card();
            ui.Kicker("MISSION " + mission.id + " COMPLETE");
            ui.Title(mission.name, 38);
            ui.Stats(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Kills", kills.ToString()),
                new KeyValuePair<string, string>("Headshots", headshots.ToString()),
                new KeyValuePair<string, string>("Accuracy", accuracy + "%"),
                new KeyValuePair<string, string>("Time", FormatTime(elapsed)),
                new KeyValuePair<string, string>("Health and accuracy bonus", "+" + bonus.ToString("N0")),
            }, "Score", score.ToString("N0"));
            if (!last) ui.Btn("Mission " + (mission.id + 1) + ": " + Missions[mission.id].name, () => StartCoroutine(StartMission(mission.id + 1)), true);
            else ui.Note("Every mission complete. Legon is secure.");
            ui.Btn("Replay", () => StartCoroutine(StartMission(mission.id)));
            ui.Btn("Menu", ShowMenu);
        }

        IEnumerator Killed()
        {
            state = State.Done;
            Cursor(false);
            GHSfx.Play("lose");
            ui.Flash("KILLED IN ACTION", "", 1.6f);
            yield return new WaitForSecondsRealtime(1.8f);
            hud.Show(false);
            ui.ShowRadar(false);
            ui.Card();
            ui.Kicker("MISSION " + mission.id + " FAILED");
            ui.Title("Killed in action", 38);
            ui.Stats(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Wave reached", wave + " / " + mission.waves.Length),
                new KeyValuePair<string, string>("Kills", kills.ToString()),
                new KeyValuePair<string, string>("Headshots", headshots.ToString()),
            }, "Score", score.ToString("N0"));
            ui.Btn("Retry", () => StartCoroutine(StartMission(mission.id)), true);
            ui.Btn("Menu", ShowMenu);
        }

        void TogglePause()
        {
            if (state == State.Playing)
            {
                state = State.Paused;
                Time.timeScale = 0f;
                Cursor(false);
                ui.Card();
                ui.Kicker("MISSION " + mission.id);
                ui.Title("Paused", 40);
                ui.Btn("Resume", TogglePause, true);
                ui.Btn("Restart mission", () => { Time.timeScale = 1f; StartCoroutine(StartMission(mission.id)); });
                ui.Btn("Quit to menu", () => { Time.timeScale = 1f; ShowMenu(); });
            }
            else if (state == State.Paused)
            {
                state = State.Playing;
                Time.timeScale = 1f;
                ui.HideCard();
                Cursor(true);
            }
        }

        void EndMission()
        {
            Time.timeScale = 1f;
            soldiers.Clear();
            if (missionRoot != null) Destroy(missionRoot.gameObject);
            missionRoot = null;
            zone = null;
            if (player != null) { player.controlEnabled = false; player.gameObject.SetActive(false); }
            if (cam != null && player != null && cam.transform.parent != null) cam.transform.SetParent(null, true);
            if (hud != null) hud.Show(false);
            if (ui != null) { ui.ShowRadar(false); ui.MapButtons(false); ui.ClearFloats(); }
            if (map != null) map.Hide();
            hintLine = "";
        }

        // ------------------------------------------------------------- placement
        float GroundY(float x, float z)
        {
            float top = campus.HeightAt(x, z) + 120f;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(x, top, z), Vector3.down, out hit, 400f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore)) return hit.point.y;
            return campus.HeightAt(x, z);
        }

        bool SpotClear(ref Vector3 p)
        {
            if (campus.InsideBuilding(p.x, p.z)) return false;
            float ground = campus.HeightAt(p.x, p.z);
            float hitY = GroundY(p.x, p.z);
            if (hitY > ground + 0.8f) return false;
            p.y = hitY;
            return !Physics.CheckCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 2.4f, 0.6f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore);
        }

        Vector3 FreeSpot(Vector3 wish, float maxR)
        {
            for (float r = 0f; r <= maxR; r += 1.5f)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(r * 3f));
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    var p = wish + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    if (SpotClear(ref p)) return p;
                }
            }
            wish.y = GroundY(wish.x, wish.z);
            return wish;
        }
    }
}

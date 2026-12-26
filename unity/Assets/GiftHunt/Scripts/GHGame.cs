// Gift Hunt - the one owner of run state: menus, levels, scoring, pause, results and the leaderboard.
// Everything else (UI, sound, worlds) hangs off its state changes.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GiftHunt
{
    public class GHGame : MonoBehaviour
    {
        public enum State { Menu, Loading, Countdown, Playing, Paused, LevelDone, Ended }
        public State Current { get; private set; }
        public event Action<State> StateChanged;

        GHUI ui;
        Camera cam;
        GHCameraRig rig;
        Light sun;
        GHPlayer player;
        GHVillage village;
        GHLegon legon;
        GHMap map;
        GHActivities acts;
        ParticleSystem snow;
        bool isTouch, menuSub;

        // level
        LevelDef def;
        Transform levelRoot;
        readonly List<GHPickup> pickups = new List<GHPickup>();
        Vector3 center, startPos;
        float timeLeft, elapsed, lastPick = -99f;
        int combo, collected, total, levelScore, lastTick;

        // run
        int runScore, runGifts, runLevels, runLevelStartScore;
        float runStarted;
        ScoreEntry lastRun;
        string lastKind;
        bool lastSubmitted, submitting;

        void Set(State s)
        {
            Current = s;
            Time.timeScale = s == State.Paused ? 0f : 1f;
            if (player != null) player.controlEnabled = s == State.Playing;
            if (rig != null) { rig.enabled = s != State.Menu && s != State.Loading; rig.swoop = s == State.Countdown; }
            if (ui != null) ui.SetPlaying(s == State.Countdown || s == State.Playing || s == State.LevelDone, isTouch);
            if (map != null && s != State.Playing && s != State.Countdown) map.Hide();
            if (StateChanged != null) StateChanged(s);
        }

        // ------------------------------------------------------------- setup
        void Start()
        {
            Application.targetFrameRate = 60;
            isTouch = GHInput.IsTouch();
            GHSfx.Init(gameObject);

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            rig = cam.GetComponent<GHCameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<GHCameraRig>();
            rig.enabled = false;

            sun = RenderSettings.sun;
            if (sun == null)
            {
                var any = FindAnyObjectByType<Light>();
                if (any != null && any.type == LightType.Directional) sun = any;
            }
            if (sun == null)
            {
                sun = new GameObject("Moon / Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }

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
            ui.OnMap = () => { if (map != null && def != null && def.real && Current == State.Playing) { map.ToggleFull(); GHSfx.Play("map", 1f, 0.6f); } };
            ui.OnNextTarget = () => { if (map != null && def != null && def.real) { map.NextTarget(); GHSfx.Play("target", 1f, 0.6f); } };

            village = new GHVillage();
            village.Build();
            GHVillage.ApplyNight(cam, sun);
            MakeSnow();

            var pg = new GameObject("Player");
            pg.layer = 2; // Ignore Raycast: the camera's wall check skips the player
            var cc = pg.AddComponent<CharacterController>();
            var character = GHCharacter.Build(pg.transform, "Elf", GHPalette.Navy, GHPalette.Gold, GHPalette.GiftRed, GHPalette.Skin, true);
            foreach (var t in pg.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            player = pg.AddComponent<GHPlayer>();
            player.Init(character);
            pg.SetActive(false);
            rig.target = pg.transform;
            cc.enabled = true;

            GHSfx.MusicOn = PlayerPrefs.GetInt("gh-music", 1) == 1;
            ShowMenu();
        }

        void MakeSnow()
        {
            var go = new GameObject("Snowfall");
            snow = go.AddComponent<ParticleSystem>();
            var main = snow.main;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.maxParticles = 2500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = snow.emission;
            em.rateOverTime = 260f;
            var sh = snow.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(70f, 1f, 70f);
            var vel = snow.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GHMat.Glow(Color.white, true);
        }

        // ------------------------------------------------------------- per frame
        void Update()
        {
            if (ui == null) return;
            float dt = Time.deltaTime, udt = Time.unscaledDeltaTime;
            ui.Tick(udt, cam);

            if (GHInput.PausePressed()) OnBack();

            if (Current == State.Menu || Current == State.Loading)
            {
                // Attract mode: slow orbit over the village
                float a = Time.unscaledTime * 0.05f;
                var c = new Vector3(0, 6, 0);
                cam.transform.position = c + new Vector3(Mathf.Sin(a) * 95f, 42f, Mathf.Cos(a) * 95f);
                cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position);
            }

            if (village != null && village.Root.gameObject.activeSelf) village.Tick(dt);
            if (legon != null && legon.Root != null && legon.Root.gameObject.activeSelf) legon.Tick(cam);
            if (snow != null) snow.transform.position = cam.transform.position + new Vector3(0, 18f, 0);

            if (def == null || !player.gameObject.activeSelf) return;
            foreach (var p in pickups) if (p.alive) p.Tick(dt, cam);
            player.cameraYaw = rig.yaw;

            if (Current == State.Playing && def.real && map != null)
            {
                if (GHInput.MapPressed()) { map.ToggleFull(); GHSfx.Play("map", 1f, 0.6f); }
                if (GHInput.NextTargetPressed()) { map.NextTarget(); GHSfx.Play("target", 1f, 0.6f); }
            }

            if (Current == State.Playing)
            {
                elapsed += dt;
                timeLeft -= dt;
                int sec = Mathf.CeilToInt(timeLeft);
                if (sec <= 10 && sec > 0 && sec != lastTick) { lastTick = sec; GHSfx.Play("tick", 1f, 0.6f); }
                var pp = player.transform.position;
                foreach (var p in pickups)
                {
                    if (!p.alive) continue;
                    var d = p.pos - pp;
                    if (new Vector2(d.x, d.z).magnitude < 1.7f && Mathf.Abs(d.y) < 2.6f) Collect(p);
                    if (Current != State.Playing) break;
                }
                if (Current == State.Playing && acts != null)
                {
                    acts.Tick(dt, player.transform);
                    if (acts.AllDone) StartCoroutine(LevelComplete());
                }
                if (Current == State.Playing && timeLeft <= 0f) { timeLeft = 0f; StartCoroutine(TimeUp()); }
                if (pp.y < GroundY(pp.x, pp.z) - 25f) player.Teleport(startPos, 0f);
            }
            UpdateHud();
        }

        void UpdateHud()
        {
            bool comboOn = combo > 1 && elapsed - lastPick <= GHLevels.ComboWindow;
            ui.Hud(def.id, collected, total, timeLeft, runScore, combo, comboOn, player.stamina, timeLeft <= 10f && Current == State.Playing);
            if (acts != null)
            {
                ui.Task(acts.Hud, acts.Throwing);
                Vector3 tgt; string tl;
                bool has = acts.Target(out tgt, out tl) && Current == State.Playing;
                ui.ActivityMarker(cam, has, tgt, tl, player.transform.position);
            }
            var list = new List<Vector3>();
            float yaw = rig.yaw * Mathf.Deg2Rad;
            var fwd = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
            var right = new Vector3(fwd.z, 0, -fwd.x);
            float nearest = float.MaxValue;
            var pp = player.transform.position;
            foreach (var p in pickups)
            {
                if (!p.alive) continue;
                var d = p.pos - pp; d.y = 0f;
                if (p.type != PickupType.Clock) nearest = Mathf.Min(nearest, d.magnitude);
                list.Add(new Vector3(Vector3.Dot(d, right), Vector3.Dot(d, fwd), (int)p.type));
            }
            float rel = Mathf.DeltaAngle(rig.yaw, player.transform.eulerAngles.y);
            ui.Radar(list, def.real ? 120f : 70f, rel, nearest < float.MaxValue ? "Nearest gift: " + Mathf.RoundToInt(nearest) + " m" : "");
            if (def.real && map != null && (Current == State.Playing || Current == State.Countdown))
            {
                var gifts = new List<Vector4>();
                foreach (var p in pickups) if (p.alive) gifts.Add(new Vector4(p.pos.x, p.pos.y, p.pos.z, (int)p.type));
                map.Tick(cam, pp, player.transform.eulerAngles.y, rig.yaw, 120f, gifts);
            }
        }

        // ------------------------------------------------------------- screens
        void ShowMenu()
        {
            EndLevel();
            Set(State.Menu);
            menuSub = false;
            int next = Mathf.Min(GHProgress.Unlocked, GHLevels.All.Length);
            var nl = GHLevels.Get(next);
            ui.Card();
            ui.Kicker("CHRISTMAS AT LEGON");
            ui.Title("Gift Hunt", 56);
            ui.Sub("Race the clock to find every Christmas gift hidden around the village and the real University of Ghana campus.");
            ui.Btn(GHProgress.Unlocked > 1 ? "Continue  ·  Level " + next : "Play", () => StartCoroutine(StartRun(next)), true);
            var r = ui.Row();
            ui.Btn("Levels", ShowLevels, false, r);
            ui.Btn("Leaderboard", () => StartCoroutine(ShowBoard(null, 0)), false, r);
            var r2 = ui.Row();
            ui.Btn("How to play", ShowHowTo, false, r2);
            ui.Btn(GHSfx.MusicOn ? "Music: on" : "Music: off", ToggleMusic, false, r2);
            ui.Note("Next up: " + nl.name + (nl.real ? " · Real Legon" : " · Christmas village"));
            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) ui.Btn("Quit", Application.Quit);
        }

        void ToggleMusic()
        {
            GHSfx.MusicOn = !GHSfx.MusicOn;
            PlayerPrefs.SetInt("gh-music", GHSfx.MusicOn ? 1 : 0);
            ShowMenu();
        }

        void ShowLevels()
        {
            menuSub = true;
            ui.Card(720f);
            ui.Title("Levels", 38);
            ui.Sub("Finish a level to unlock the next one.");
            ui.LevelGrid(GHLevels.All, false, GHProgress.Unlocked, id => StartCoroutine(StartRun(id)));
            ui.LevelGrid(GHLevels.All, true, GHProgress.Unlocked, id => StartCoroutine(StartRun(id)));
            ui.Btn("Back", ShowMenu);
        }

        void ShowHowTo()
        {
            menuSub = true;
            ui.Card(600f);
            ui.Title("How to play", 38);
            ui.Sub("Each level is a set of tasks shown under the timer: run through rings, switch on dark Christmas trees in the village, deliver parcels, catch runaway elves, snowball Grinch balloons (F, right mouse or Throw) and find the gifts. Follow the cyan marker. Each task done gives +" + GHActivities.TaskPoints + " points and +" + GHActivities.TaskSeconds + " seconds.");
            ui.Sub("Gifts: follow the light beams and the radar in the corner. On the campus the radar shows the real map: press M (or Map) for the whole campus, and N (or Next) to point the gold marker at another landmark.");
            ui.Sub("Grab gifts quickly one after another for a combo (up to x" + GHLevels.ComboMax + " points).");
            ui.Sub("Golden star gifts are worth " + GHLevels.StarPoints + " points. Clocks add " + GHLevels.ClockSeconds + " seconds. Time left at the end becomes bonus points.");
            ui.Sub(isTouch ? "Move with the joystick, tap JUMP to jump and hold RUN to sprint. Drag anywhere else to turn the camera."
                           : "WASD or arrow keys to move, Space to jump, Shift to sprint. Drag with the mouse or press Q/E to turn the camera, scroll to zoom, Esc to pause. A gamepad works too.");
            ui.Sub("Levels move between the Christmas village and the real Legon campus, built from OpenStreetMap. Level 2 is Balme Library.");
            ui.Btn("Play", () => StartCoroutine(StartRun(Mathf.Min(GHProgress.Unlocked, GHLevels.All.Length))), true);
            ui.Btn("Back", ShowMenu);
        }

        IEnumerator ShowBoard(string hiName, int hiScore)
        {
            menuSub = true;
            ui.Card(560f);
            ui.Title("Leaderboard", 38);
            ui.Spinner("Loading scores");
            List<ScoreEntry> list = null;
            bool online = false;
            yield return GHScores.Top(10, (l, o) => { list = l; online = o; });
            ui.Card(560f);
            ui.Title("Leaderboard", 38);
            ui.Note(online ? "Top players everywhere." : GHScores.Online ? "Couldn't reach the online leaderboard, showing scores from this device." : "Scores from this device. Add your leaderboard URL in GHConfig to go online.");
            ui.Table(list, hiName, hiScore);
            if (lastRun != null && !lastSubmitted && lastRun.score > 0) ui.Btn("Save your score", () => ShowResult(lastKind), true);
            ui.Btn("Menu", ShowMenu);
        }

        // ------------------------------------------------------------- levels
        IEnumerator StartRun(int levelId)
        {
            runScore = 0; runGifts = 0; runLevels = 0; runStarted = Time.time;
            lastRun = null; lastSubmitted = false;
            yield return StartLevel(levelId);
        }

        IEnumerator StartLevel(int id)
        {
            var d = GHLevels.Get(id);
            EndLevel();
            Set(State.Loading);
            menuSub = false;
            ui.Card();
            ui.Kicker("LEVEL " + d.id);
            ui.Title(d.name, 40);
            ui.Sub(d.sub);
            ui.Spinner(d.real ? "Building the real Legon campus" : "Getting ready");
            yield return null;
            yield return null;
            if (d.real && legon == null)
            {
                var data = GHLegon.Load();
                if (data == null)
                {
                    ui.Card();
                    ui.Title("Campus data missing", 34);
                    ui.Sub("Real Legon levels need Resources/legon-campus.json. Run the \"Update campus data for the Unity game\" workflow on GitHub, then pull the project again.");
                    ui.Btn("Menu", ShowMenu, true);
                    Set(State.Menu);
                    menuSub = true;
                    yield break;
                }
                legon = new GHLegon();
                legon.Build(data);
                map = new GHMap();
                map.Build(ui, legon);
                yield return null;
            }
            village.Root.gameObject.SetActive(!d.real);
            if (legon != null && legon.Root != null) legon.Root.gameObject.SetActive(d.real);
            if (d.real) GHLegon.ApplyDay(cam, sun); else GHVillage.ApplyNight(cam, sun);
            var em = snow.emission; em.enabled = !d.real;
            Physics.SyncTransforms();
            SetupLevel(d);
            ui.HideCard();
            yield return Countdown();
        }

        void SetupLevel(LevelDef d)
        {
            def = d;
            levelRoot = new GameObject("Level " + d.id).transform;
            pickups.Clear();
            timeLeft = d.time; elapsed = 0f; lastPick = -99f; combo = 0; collected = 0; levelScore = 0; lastTick = 0;
            runLevelStartScore = runScore;

            center = Vector3.zero;
            if (d.real)
            {
                center = new Vector3(0, legon.HeightAt(0, 0), 0);
                foreach (var k in d.landmarks)
                {
                    Vector3 lp;
                    if (legon.Landmarks.TryGetValue(k, out lp)) { center = lp; if (map != null) map.SetTarget(k); break; }
                }
                // a fence keeps the hunt near the landmark
                float fr = d.radius * 1.35f;
                for (int i = 0; i < 64; i++)
                {
                    float a = i * Mathf.PI * 2f / 64f;
                    var w = new GameObject("Fence");
                    w.transform.SetParent(levelRoot, false);
                    var fp = center + new Vector3(Mathf.Cos(a) * fr, 0, Mathf.Sin(a) * fr);
                    fp.y = legon.HeightAt(fp.x, fp.z) + 10f;
                    w.transform.position = fp;
                    w.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                    w.AddComponent<BoxCollider>().size = new Vector3(2f, 60f, fr * 2f * Mathf.PI / 64f + 2f);
                }
            }
            Physics.SyncTransforms();
            ui.MapButtons(d.real && map != null);
            if (map != null && !d.real) map.Hide();

            Vector3 wish = d.real ? center + new Vector3(d.radius * 0.45f, 0, -d.radius * 0.45f) : new Vector3(d.start.x, 0, d.start.y);
            startPos = FreeSpot(wish, 40f) + Vector3.up * 0.1f;
            var toCenter = center - startPos; toCenter.y = 0f;
            float facing = toCenter.sqrMagnitude > 1f ? Quaternion.LookRotation(toCenter).eulerAngles.y : 180f;
            player.gameObject.SetActive(true);
            player.Teleport(startPos, facing);
            player.dustyGround = d.real;
            rig.SnapBehind(facing);
            cam.transform.position = startPos + Quaternion.Euler(0, facing, 0) * new Vector3(0, 26f, -30f);

            var taken = new List<Vector3> { startPos };
            float beam = d.real ? 45f : 28f;
            Place(PickupType.Gift, d.gifts, taken, beam);
            Place(PickupType.Star, d.stars, taken, beam);
            Place(PickupType.Clock, d.clocks, taken, beam);
            total = 0;
            foreach (var p in pickups) if (p.type != PickupType.Clock) total++;

            acts = new GHActivities();
            acts.Reward += (at, pts, text) => { runScore += pts; levelScore += pts; ui.Float(at, text, new Color(0.75f, 0.95f, 1f)); };
            acts.Announce += (big, small) => ui.Flash(big, small, 1.8f);
            acts.Sound += name => GHSfx.Play(name);
            acts.TaskDone += () => { timeLeft += GHActivities.TaskSeconds; rig.Shake(0.2f, 0.25f); };
            acts.Setup(new GHActivities.Ctx
            {
                root = levelRoot,
                center = center,
                radius = d.real ? d.radius : (d.r1 > 0f ? d.r1 * 0.85f : 60f),
                real = d.real,
                campus = d.real ? legon : null,
                sample = Sample,
                spotClear = SpotClear,
                groundY = GroundY,
                giftsFound = () => collected,
                giftsTotal = () => total,
            }, d.tasks);
        }

        void Place(PickupType type, int count, List<Vector3> taken, float beam)
        {
            for (int n = 0; n < count; n++)
            {
                for (int t = 0; t < 500; t++)
                {
                    var p = Sample();
                    float gap = t < 300 ? 9f : 4f;
                    bool near = false;
                    foreach (var q in taken) if (new Vector2(q.x - p.x, q.z - p.z).magnitude < gap) { near = true; break; }
                    if (near || !SpotClear(ref p)) continue;
                    taken.Add(p);
                    pickups.Add(GHPickup.Create(levelRoot, type, p, beam));
                    break;
                }
            }
        }

        Vector3 Sample()
        {
            if (def.real)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, rr = def.radius * Mathf.Sqrt(0.04f + 0.96f * UnityEngine.Random.value);
                return center + new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
            }
            for (int t = 0; t < 200; t++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                float rr = Mathf.Sqrt(def.r0 * def.r0 + UnityEngine.Random.value * (def.r1 * def.r1 - def.r0 * def.r0));
                var p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                if (def.zAbsMax > 0f && Mathf.Abs(p.z) > def.zAbsMax) continue;
                if (p.z > def.zMax) continue;
                return p;
            }
            return new Vector3(0, 0, 30);
        }

        float GroundY(float x, float z)
        {
            float top = (def != null && def.real && legon != null ? legon.HeightAt(x, z) : 0f) + 120f;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(x, top, z), Vector3.down, out hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return hit.point.y;
            return def != null && def.real && legon != null ? legon.HeightAt(x, z) : 0f;
        }

        /// Ground-level spot with headroom and nothing standing on it; snaps p.y to the ground.
        bool SpotClear(ref Vector3 p)
        {
            if (!def.real && new Vector2(p.x, p.z).magnitude > GHVillage.Bound - 5f) return false;
            float ground = def.real && legon != null ? legon.HeightAt(p.x, p.z) : 0f;
            if (def.real && legon != null && legon.InsideBuilding(p.x, p.z)) return false;
            float hitY = GroundY(p.x, p.z);
            if (hitY > ground + 0.6f) return false;   // on a roof or a prop
            p.y = hitY;
            var bottom = p + Vector3.up * 1.25f;
            return !Physics.CheckCapsule(bottom, p + Vector3.up * 2.6f, 0.85f, ~(1 << 2), QueryTriggerInteraction.Ignore);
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

        IEnumerator Countdown()
        {
            Set(State.Countdown);
            yield return new WaitForSecondsRealtime(0.35f);
            for (int n = 3; n > 0; n--)
            {
                if (Current != State.Countdown) yield break;
                ui.Flash(n.ToString(), n == 3 ? "LEVEL " + def.id + " · " + def.name.ToUpperInvariant() : "", 0.75f);
                GHSfx.Play("beep");
                yield return new WaitForSecondsRealtime(0.8f);
            }
            if (Current != State.Countdown) yield break;
            ui.Flash("GO!", acts != null ? acts.FirstGoal : "Find " + total + " gifts", 1.4f);
            GHSfx.Play("go");
            Set(State.Playing);
        }

        // ------------------------------------------------------------- scoring
        void Collect(GHPickup p)
        {
            p.alive = false;
            Destroy(p.root.gameObject);
            var at = p.pos + Vector3.up * 1.2f;
            if (p.type == PickupType.Clock)
            {
                timeLeft += GHLevels.ClockSeconds;
                runScore += GHLevels.ClockPoints; levelScore += GHLevels.ClockPoints;
                GHSfx.Play("clock");
                GHVfx.Clock(at, def.real ? 0.9f : 1f);
                ui.Float(at, "+" + GHLevels.ClockSeconds + "s", GHPalette.Clock);
                return;
            }
            combo = elapsed - lastPick <= GHLevels.ComboWindow ? Mathf.Min(GHLevels.ComboMax, combo + 1) : 1;
            lastPick = elapsed;
            int pts = (p.type == PickupType.Star ? GHLevels.StarPoints : GHLevels.GiftPoints) * combo;
            runScore += pts; levelScore += pts;
            collected++; runGifts++;
            if (p.type == PickupType.Star) GHSfx.Play("star"); else GHSfx.Play("gift", Mathf.Pow(1.06f, combo - 1));
            if (p.type == PickupType.Star) { GHVfx.Star(at); rig.Shake(0.25f, 0.3f); }
            else GHVfx.Gift(at, p.color);
            ui.Float(at, "+" + pts + (combo > 1 ? "  x" + combo : ""), p.type == PickupType.Star ? GHPalette.Star : Color.white);
        }

        IEnumerator LevelComplete()
        {
            Set(State.LevelDone);
            int bonus = Mathf.CeilToInt(timeLeft) * GHLevels.TimeBonus;
            runScore += bonus; levelScore += bonus; runLevels++;
            bool unlockedNew = def.id + 1 > GHProgress.Unlocked && def.id < GHLevels.All.Length;
            GHProgress.Unlocked = Mathf.Max(GHProgress.Unlocked, def.id + 1);
            GHProgress.SetBest(def.id, levelScore);
            bool last = def.id >= GHLevels.All.Length;
            GHSfx.Play(last ? "finale" : "win");
            if (unlockedNew) StartCoroutine(PlayLater("unlock", 1.6f));
            GHVfx.Celebrate(player.transform.position);
            ui.Flash(last ? "YOU DID IT!" : "LEVEL COMPLETE!", "", 1.5f);
            yield return new WaitForSecondsRealtime(1.6f);
            if (last)
            {
                lastRun = Entry(def.id); lastKind = "finale"; lastSubmitted = false;
                EndLevel();
                ShowResult("finale");
                yield break;
            }
            var next = GHLevels.Get(def.id + 1);
            ui.Card();
            ui.Kicker("LEVEL " + def.id + " COMPLETE");
            ui.Title(def.name, 38);
            ui.Stats(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Tasks done", (acts != null ? acts.Finished + "/" + acts.Count : "-")),
                new KeyValuePair<string, string>("Gifts found", collected + "/" + total),
                new KeyValuePair<string, string>("Level points", (levelScore - bonus).ToString("N0")),
                new KeyValuePair<string, string>("Time bonus (" + Mathf.CeilToInt(timeLeft) + "s)", "+" + bonus.ToString("N0")),
            }, "Total score", runScore.ToString("N0"));
            if (next.real && !def.real) ui.Note("Next: the hunt moves to the real University of Ghana campus.");
            else if (!next.real && def.real) ui.Note("Next: back to the Christmas village.");
            ui.Btn("Level " + next.id + ": " + next.name, () => StartCoroutine(StartLevel(next.id)), true);
            ui.Btn("Stop and save score", () => { lastRun = Entry(def.id); lastKind = "quit"; lastSubmitted = false; EndLevel(); ShowResult("quit"); });
        }

        Vector3 LevelCenter(LevelDef d)
        {
            Vector3 lp;
            foreach (var k in d.landmarks) if (legon.Landmarks.TryGetValue(k, out lp)) return lp;
            return new Vector3(0, legon.HeightAt(0, 0), 0);
        }

        IEnumerator PlayLater(string sound, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            GHSfx.Play(sound, 1f, 0.8f);
        }

        IEnumerator TimeUp()
        {
            Set(State.Ended);
            GHSfx.Play("lose");
            ui.Flash("TIME'S UP!", "", 1.4f);
            lastRun = Entry(def.id); lastKind = "gameover"; lastSubmitted = false;
            yield return new WaitForSecondsRealtime(1.5f);
            int lvl = def.id;
            EndLevel();
            ShowResult("gameover", lvl);
        }

        ScoreEntry Entry(int level)
        {
            return new ScoreEntry
            {
                score = runScore, level = level, levels = runLevels, gifts = runGifts,
                seconds = Mathf.RoundToInt(Time.time - runStarted), date = DateTime.UtcNow.ToString("yyyy-MM-dd")
            };
        }

        void ShowResult(string kind, int retryLevel = 0)
        {
            Set(State.Menu);
            menuSub = true;
            var r = lastRun;
            ui.Card();
            ui.Kicker(kind == "finale" ? "ALL " + GHLevels.All.Length + " LEVELS COMPLETE" : "GIFT HUNT");
            ui.Title(kind == "finale" ? "You saved Christmas at Legon!" : kind == "gameover" ? "Time's up!" : "Run finished", 34);
            ui.Sub(kind == "finale" ? "Every gift found, in the village and on campus." : (kind == "gameover" ? "You reached level " : "You stopped at level ") + r.level + ".");
            ui.Stats(new List<KeyValuePair<string, string>>(), "Score", r.score.ToString("N0"));
            if (!lastSubmitted && r.score > 0)
            {
                ui.NameInput(GHProgress.Name, "Your name for the leaderboard");
                ui.Btn("Save to leaderboard", () => StartCoroutine(Submit()), true);
            }
            var row = ui.Row();
            if (kind == "gameover" && retryLevel > 0) ui.Btn("Try again", () => StartCoroutine(StartRun(retryLevel)), false, row);
            ui.Btn("Menu", ShowMenu, false, row);
        }

        IEnumerator Submit()
        {
            if (submitting || lastRun == null || lastSubmitted) yield break;
            string name = ui.NameField != null ? ui.NameField.text : "";
            var clean = new System.Text.StringBuilder();
            foreach (char ch in name.Trim()) if (char.IsLetterOrDigit(ch) || ch == ' ' || ch == '.' || ch == '_' || ch == '-' || ch == '\'') clean.Append(ch);
            name = clean.ToString().Trim();
            if (name.Length > 16) name = name.Substring(0, 16);
            if (name.Length < 2) { if (ui.NameField != null) { ui.NameField.text = ""; ui.NameField.ActivateInputField(); } yield break; }
            GHProgress.Name = name;
            lastRun.name = name;
            submitting = true;
            ui.Card();
            ui.Title("Saving…", 34);
            yield return GHScores.Submit(lastRun, (rank, online) => { });
            submitting = false;
            lastSubmitted = true;
            yield return ShowBoard(name, lastRun.score);
        }

        // ------------------------------------------------------------- pause / back
        void TogglePause()
        {
            if (Current == State.Playing || Current == State.Countdown) Pause();
            else if (Current == State.Paused) Resume();
        }

        void Pause()
        {
            if (Current == State.Countdown) { StopAllCoroutines(); ui.Flash("", "", 0f); }
            Set(State.Paused);
            ui.Card();
            ui.Kicker("LEVEL " + def.id);
            ui.Title("Paused", 40);
            ui.Sub(collected + "/" + total + " gifts  ·  " + Mathf.CeilToInt(timeLeft) + "s left  ·  " + runScore.ToString("N0") + " points");
            ui.Btn("Resume", Resume, true);
            ui.Btn("Restart level", () => { Time.timeScale = 1f; runScore = runLevelStartScore; StartCoroutine(StartLevel(def.id)); });
            ui.Btn("Quit to menu", () =>
            {
                Time.timeScale = 1f;
                if (runScore > 0) { lastRun = Entry(def.id); lastKind = "quit"; lastSubmitted = false; EndLevel(); ShowResult("quit"); }
                else ShowMenu();
            });
        }

        void Resume()
        {
            ui.HideCard();
            Set(State.Playing);
        }

        void OnBack()
        {
            if (Current == State.Playing || Current == State.Countdown) Pause();
            else if (Current == State.Paused) Resume();
            else if (Current == State.Menu && menuSub && !submitting) ShowMenu();
        }

        void OnApplicationPause(bool paused) { if (paused && Current == State.Playing) Pause(); }
        void OnApplicationFocus(bool focus) { if (!focus && Current == State.Playing && !Application.isEditor) Pause(); }

        void EndLevel()
        {
            Time.timeScale = 1f;
            if (acts != null) { acts.Clear(); acts = null; }
            if (levelRoot != null) Destroy(levelRoot.gameObject);
            levelRoot = null;
            pickups.Clear();
            if (ui != null) ui.ClearFloats();
            if (player != null) player.gameObject.SetActive(false);
            def = null;
            if (village != null && !village.Root.gameObject.activeSelf)
            {
                village.Root.gameObject.SetActive(true);
                if (legon != null && legon.Root != null) legon.Root.gameObject.SetActive(false);
                GHVillage.ApplyNight(cam, sun);
                if (snow != null) { var em = snow.emission; em.enabled = true; }
            }
        }
    }
}

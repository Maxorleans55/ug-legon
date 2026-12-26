// Gift Hunt - the whole interface built from code with Unity UI (uGUI): menu cards, HUD, radar,
// big countdown text, floating score pop-ups and touch controls.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHUI
    {
        public Canvas Canvas;
        public RectTransform Root;
        Font font;
        Sprite rounded, circle;

        RectTransform overlay, card;
        GameObject hud, pauseBtn, touch, keysHint, dragArea;
        Text hudLevel, hudGifts, hudTime, hudScore, hudCombo, nearText, big, bigSmall;
        RectTransform stamina, radar, radarArrow;
        readonly List<Image> dots = new List<Image>();
        readonly List<FloatText> floats = new List<FloatText>();
        float bigTimer;
        public InputField NameField;
        public Action OnMap, OnNextTarget;
        GameObject mapBtn, nextBtn;
        Text keysText, taskText, actText;
        RectTransform actMarker, actArrow;
        GameObject throwBtn;
        bool mapButtons;

        public RectTransform RadarRect { get { return radar; } }
        public Font UIFont { get { return font; } }
        public Sprite CircleSprite { get { return circle; } }

        static readonly Color CardTop = new Color(0.055f, 0.11f, 0.25f, 0.97f);
        static readonly Color Gold = new Color(0.95f, 0.82f, 0.48f);
        static readonly Color GoldDeep = new Color(0.79f, 0.6f, 0.18f);
        static readonly Color Muted = new Color(0.62f, 0.69f, 0.83f);

        class FloatText { public RectTransform rt; public Text t; public Vector3 world; public float age; }

        public void Build(Action onPause)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = MakeRounded(64, 18);
            circle = MakeRounded(64, 32);

            var cgo = new GameObject("Gift Hunt UI");
            Canvas = cgo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 50;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.6f;
            cgo.AddComponent<GraphicRaycaster>();
            Root = cgo.GetComponent<RectTransform>();

            // Invisible drag area behind everything: drag to turn the camera
            dragArea = Panel("Drag Area", Root, new Color(0, 0, 0, 0)).gameObject;
            Stretch(dragArea.GetComponent<RectTransform>());
            dragArea.AddComponent<GHDragArea>();
            dragArea.SetActive(false);

            // ---- HUD (top centre)
            var hudRt = Panel("HUD", Root, new Color(0.024f, 0.047f, 0.12f, 0.78f), rounded);
            hud = hudRt.gameObject;
            Anchor(hudRt, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(620, 54));
            var hl = hud.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(18, 18, 6, 6); hl.spacing = 18; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;
            hudLevel = Label(hudRt, "LEVEL 1", 18, Gold, FontStyle.Bold);
            hudGifts = Label(hudRt, "Gifts 0/0", 24, Color.white, FontStyle.Bold);
            hudTime = Label(hudRt, "1:00", 24, Color.white, FontStyle.Bold);
            hudScore = Label(hudRt, "0", 24, Color.white, FontStyle.Bold);
            hudCombo = Label(hudRt, "x2", 22, new Color(1f, 0.83f, 0.3f), FontStyle.Bold);
            var st = Panel("Stamina", hudRt, new Color(0.43f, 0.9f, 1f, 0.9f));
            st.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            st.anchorMin = new Vector2(0.06f, 0); st.anchorMax = new Vector2(0.94f, 0); st.pivot = new Vector2(0, 0);
            st.sizeDelta = new Vector2(0, 4); st.anchoredPosition = new Vector2(0, -7);
            stamina = st;

            // ---- current task (under the HUD)
            taskText = Label(Root, "", 19, new Color(0.95f, 0.82f, 0.48f), FontStyle.Bold);
            Anchor(taskText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -86), new Vector2(900, 28));
            taskText.alignment = TextAnchor.MiddleCenter;
            taskText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.75f);
            taskText.gameObject.SetActive(false);

            // ---- activity marker (cyan): points at the current task's target
            actMarker = new GameObject("Activity Marker", typeof(RectTransform)).GetComponent<RectTransform>();
            actMarker.SetParent(Root, false);
            Anchor(actMarker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 60));
            actArrow = Panel("Arrow", actMarker, new Color(0.43f, 0.9f, 1f), null);
            Anchor(actArrow, new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(16, 16));
            actArrow.localRotation = Quaternion.Euler(0, 0, 45);
            actArrow.GetComponent<Image>().raycastTarget = false;
            actText = Label(actMarker, "", 16, new Color(0.75f, 0.95f, 1f), FontStyle.Bold);
            actText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            Anchor(actText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(240, 24));
            actText.alignment = TextAnchor.MiddleCenter;
            actMarker.gameObject.SetActive(false);

            // ---- radar (top left)
            radar = Panel("Radar", Root, new Color(0.024f, 0.047f, 0.12f, 0.6f), circle);
            Anchor(radar, new Vector2(0f, 1f), new Vector2(92, -92), new Vector2(150, 150));
            var ring = Panel("Ring", radar, new Color(1, 1, 1, 0.12f), circle);
            Anchor(ring, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76, 76));
            radarArrow = Panel("You", radar, Color.white, null);
            Anchor(radarArrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 18));
            for (int i = 0; i < 24; i++)
            {
                var d = Panel("Dot", radar, Color.white, circle);
                Anchor(d, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12));
                dots.Add(d.GetComponent<Image>());
            }
            nearText = Label(Root, "", 16, new Color(0.8f, 0.85f, 0.95f), FontStyle.Normal);
            Anchor(nearText.rectTransform, new Vector2(0f, 1f), new Vector2(92, -182), new Vector2(170, 24));
            nearText.alignment = TextAnchor.MiddleCenter;
            radar.gameObject.SetActive(false); nearText.gameObject.SetActive(false);

            // ---- pause button (top right)
            var pb = Button(Root, "II", onPause, false, 26);
            Anchor(pb, new Vector2(1f, 1f), new Vector2(-46, -44), new Vector2(60, 60));
            pb.GetComponent<Image>().sprite = circle;
            pauseBtn = pb.gameObject;

            // ---- campus map and next-landmark buttons (real Legon levels)
            var mb = Button(Root, "Map", () => { if (OnMap != null) OnMap(); }, false, 18);
            Anchor(mb, new Vector2(1f, 1f), new Vector2(-46, -114), new Vector2(64, 48));
            mapBtn = mb.gameObject;
            var nb = Button(Root, "Next", () => { if (OnNextTarget != null) OnNextTarget(); }, false, 16);
            Anchor(nb, new Vector2(1f, 1f), new Vector2(-46, -170), new Vector2(64, 44));
            nextBtn = nb.gameObject;
            mapBtn.SetActive(false); nextBtn.SetActive(false);

            // ---- keyboard hint (bottom centre, desktop)
            var kh = Panel("Keys", Root, new Color(0.024f, 0.047f, 0.12f, 0.6f), rounded);
            Anchor(kh, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(980, 36));
            var kt = keysText = Label(kh, "WASD / arrows move  ·  Space jump  ·  Shift sprint  ·  drag or Q/E turn the camera  ·  scroll zoom  ·  Esc pause", 15, new Color(0.8f, 0.85f, 0.95f), FontStyle.Normal);
            Stretch(kt.rectTransform); kt.alignment = TextAnchor.MiddleCenter;
            keysHint = kh.gameObject;

            // ---- touch controls
            var tr = new GameObject("Touch", typeof(RectTransform)).GetComponent<RectTransform>();
            tr.SetParent(Root, false); Stretch(tr);
            touch = tr.gameObject;
            var joy = Panel("Joystick", tr, new Color(1, 1, 1, 0.08f), circle);
            Anchor(joy, new Vector2(0f, 0f), new Vector2(130, 130), new Vector2(200, 200));
            var knob = Panel("Knob", joy, new Color(0.95f, 0.82f, 0.48f, 0.6f), circle);
            Anchor(knob, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86));
            joy.gameObject.AddComponent<GHJoystick>().knob = knob;
            var jump = Panel("Jump", tr, new Color(0.95f, 0.82f, 0.48f, 0.4f), circle);
            Anchor(jump, new Vector2(1f, 0f), new Vector2(-110, 120), new Vector2(124, 124));
            Stretch(Label(jump, "JUMP", 22, Color.white, FontStyle.Bold).rectTransform).GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            jump.gameObject.AddComponent<GHHoldButton>().isJump = true;
            var sprint = Panel("Sprint", tr, new Color(1, 1, 1, 0.14f), circle);
            Anchor(sprint, new Vector2(1f, 0f), new Vector2(-250, 80), new Vector2(100, 100));
            Stretch(Label(sprint, "RUN", 20, Color.white, FontStyle.Bold).rectTransform).GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            sprint.gameObject.AddComponent<GHHoldButton>().isJump = false;
            var thr = Panel("Throw", tr, new Color(0.6f, 0.85f, 1f, 0.3f), circle);
            Anchor(thr, new Vector2(1f, 0f), new Vector2(-120, 270), new Vector2(96, 96));
            Stretch(Label(thr, "THROW", 18, Color.white, FontStyle.Bold).rectTransform).GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            thr.gameObject.AddComponent<GHHoldButton>().isThrow = true;
            throwBtn = thr.gameObject;

            // ---- big centre text
            big = Label(Root, "", 110, Color.white, FontStyle.Bold);
            Anchor(big.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1200, 150));
            big.alignment = TextAnchor.MiddleCenter;
            var sh = big.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(3, -4);
            bigSmall = Label(Root, "", 26, new Color(0.8f, 0.85f, 0.97f), FontStyle.Bold);
            Anchor(bigSmall.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0, -92), new Vector2(1000, 40));
            bigSmall.alignment = TextAnchor.MiddleCenter;
            bigSmall.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);

            // ---- overlay + card (menus)
            overlay = Panel("Overlay", Root, new Color(0.01f, 0.02f, 0.06f, 0.62f));
            Stretch(overlay);
            card = Panel("Card", overlay, CardTop, rounded);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(520, 400);
            var vl = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(34, 34, 28, 28); vl.spacing = 12; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.91f, 0.77f, 0.37f, 0.35f); outline.effectDistance = new Vector2(1.5f, -1.5f);

            SetPlaying(false, false);
        }

        // ------------------------------------------------------------- card building
        public void Card(float width = 520f)
        {
            for (int i = card.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(card.GetChild(i).gameObject);
            card.sizeDelta = new Vector2(width, card.sizeDelta.y);
            NameField = null;
            overlay.gameObject.SetActive(true);
        }

        public void HideCard() { overlay.gameObject.SetActive(false); }
        public bool CardOpen { get { return overlay.gameObject.activeSelf; } }

        public Text Kicker(string s) { return Line(s, 15, Gold, FontStyle.Bold, 22); }
        public Text Title(string s, int size = 44) { return Line(s, size, Color.white, FontStyle.Bold, size + 10); }
        public Text Sub(string s) { return Line(s, 19, Muted, FontStyle.Normal, -1); }
        public Text Note(string s) { return Line(s, 15, new Color(0.52f, 0.59f, 0.74f), FontStyle.Normal, -1); }

        Text Line(string s, int size, Color c, FontStyle style, float height)
        {
            var t = Label(card, s, size, c, style);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var le = t.gameObject.AddComponent<LayoutElement>();
            if (height > 0) le.preferredHeight = height;
            return t;
        }

        public RectTransform Btn(string label, Action a, bool primary = false, Transform parent = null)
        {
            var b = Button(parent != null ? parent : card, label, a, primary, primary ? 24 : 20);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = primary ? 62 : 52; le.flexibleWidth = 1;
            return b;
        }

        public RectTransform Row()
        {
            var r = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(card, false);
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 12; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = false;
            r.gameObject.AddComponent<LayoutElement>().preferredHeight = 52;
            return r;
        }

        public void Stats(IList<KeyValuePair<string, string>> rows, string totalLabel, string totalValue)
        {
            foreach (var kv in rows) StatRow(kv.Key, kv.Value, false);
            if (totalLabel != null) StatRow(totalLabel, totalValue, true);
        }

        void StatRow(string k, string v, bool total)
        {
            var r = Row();
            r.GetComponent<LayoutElement>().preferredHeight = total ? 40 : 30;
            var a = Label(r, k, total ? 24 : 19, total ? Gold : new Color(0.85f, 0.89f, 0.97f), total ? FontStyle.Bold : FontStyle.Normal);
            a.alignment = TextAnchor.MiddleLeft;
            var b = Label(r, v, total ? 24 : 19, total ? Gold : Color.white, FontStyle.Bold);
            b.alignment = TextAnchor.MiddleRight;
        }

        public InputField NameInput(string value, string placeholder)
        {
            var bg = Panel("Name", card, new Color(0, 0, 0, 0.35f), rounded);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
            var txt = Label(bg, "", 22, Color.white, FontStyle.Normal);
            Stretch(txt.rectTransform, 16); txt.alignment = TextAnchor.MiddleLeft; txt.supportRichText = false;
            var ph = Label(bg, placeholder, 22, new Color(1, 1, 1, 0.35f), FontStyle.Italic);
            Stretch(ph.rectTransform, 16); ph.alignment = TextAnchor.MiddleLeft;
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = txt; f.placeholder = ph; f.characterLimit = 16; f.text = value ?? "";
            NameField = f;
            return f;
        }

        public void Table(List<ScoreEntry> list, string highlightName, int highlightScore)
        {
            if (list == null || list.Count == 0) { Sub("No scores yet. Be the first!"); return; }
            for (int i = 0; i < list.Count && i < 10; i++)
            {
                var e = list[i];
                bool me = e.name == highlightName && e.score == highlightScore;
                var r = Row();
                r.GetComponent<LayoutElement>().preferredHeight = 34;
                if (me) { var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0.91f, 0.77f, 0.37f, 0.16f); }
                var n = Label(r, (i + 1) + ".", 19, Muted, FontStyle.Bold); n.alignment = TextAnchor.MiddleLeft;
                n.gameObject.AddComponent<LayoutElement>().preferredWidth = 40;
                var nm = Label(r, e.name + "   <size=14><color=#8597BD>Level " + e.level + "</color></size>", 20, Color.white, FontStyle.Normal);
                nm.alignment = TextAnchor.MiddleLeft;
                nm.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                var sc = Label(r, e.score.ToString("N0"), 20, Gold, FontStyle.Bold); sc.alignment = TextAnchor.MiddleRight;
            }
        }

        public void LevelGrid(LevelDef[] levels, bool real, int unlocked, Action<int> pick)
        {
            Line(real ? "REAL LEGON CAMPUS" : "CHRISTMAS VILLAGE", 14, Muted, FontStyle.Bold, 20).alignment = TextAnchor.MiddleLeft;
            var g = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(card, false);
            var grid = g.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150, 100); grid.spacing = new Vector2(10, 10); grid.childAlignment = TextAnchor.UpperCenter;
            int count = 0;
            foreach (var l in levels) if (l.real == real) count++;
            g.gameObject.AddComponent<LayoutElement>().preferredHeight = Mathf.CeilToInt(count / 4f) * 110 - 10;
            foreach (var l in levels)
            {
                if (l.real != real) continue;
                bool locked = l.id > unlocked;
                int id = l.id;
                var b = Panel("Level " + id, g, new Color(1, 1, 1, locked ? 0.03f : 0.07f), rounded);
                var btn = b.gameObject.AddComponent<Button>();
                btn.interactable = !locked;
                btn.onClick.AddListener(() => { GHSfx.Play("click"); pick(id); });
                int best = GHProgress.Best(id);
                var t = Label(b, "<size=13><color=#C9A43A><b>LEVEL " + id + (locked ? "  (locked)" : "") + "</b></color></size>\n<b>" + l.name + "</b>\n<size=13><color=#9FB0D4>" + l.gifts + " gifts · " + l.time + "s" + (best > 0 ? "  ·  best " + best.ToString("N0") : "") + "</color></size>", 16, locked ? new Color(1, 1, 1, 0.45f) : Color.white, FontStyle.Normal);
                Stretch(t.rectTransform, 10); t.alignment = TextAnchor.MiddleLeft;
            }
        }

        public void Spinner(string text) { Line("…  " + text, 19, Muted, FontStyle.Normal, 30); }

        // ------------------------------------------------------------- HUD
        public void SetPlaying(bool playing, bool isTouch)
        {
            hud.SetActive(playing);
            pauseBtn.SetActive(playing);
            radar.gameObject.SetActive(playing);
            nearText.gameObject.SetActive(playing);
            keysHint.SetActive(playing && !isTouch);
            touch.SetActive(playing && isTouch);
            dragArea.SetActive(playing);
            taskText.gameObject.SetActive(playing);
            if (!playing) actMarker.gameObject.SetActive(false);
            mapBtn.SetActive(playing && mapButtons);
            nextBtn.SetActive(playing && mapButtons);
            if (!playing) { big.text = ""; bigSmall.text = ""; }
        }

        public void ShowRadar(bool on)
        {
            radar.gameObject.SetActive(on);
            nearText.gameObject.SetActive(on);
        }

        public void Task(string text, bool throwing)
        {
            taskText.text = text;
            if (throwBtn != null) throwBtn.SetActive(throwing);
        }

        /// Shows the cyan marker over a world point, or pinned to the screen edge pointing at it
        public void ActivityMarker(Camera cam, bool show, Vector3 world, string label, Vector3 player)
        {
            actMarker.gameObject.SetActive(show && cam != null);
            if (!show || cam == null) return;
            float dist = new Vector2(world.x - player.x, world.z - player.z).magnitude;
            actText.text = label + "  " + Mathf.RoundToInt(dist) + " m";
            var sp = cam.WorldToScreenPoint(world + Vector3.up * 4f);
            bool behind = sp.z < 0f;
            if (behind) sp = new Vector3(Screen.width - sp.x, Screen.height - sp.y, 0f);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, sp, null, out local);
            var half = Root.rect.size * 0.5f - new Vector2(130f, 90f);
            if (behind || Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y)
            {
                var dir = local.sqrMagnitude < 1f ? Vector2.down : local.normalized;
                float k = Mathf.Min(Mathf.Abs(dir.x) > 1e-3f ? half.x / Mathf.Abs(dir.x) : float.MaxValue, Mathf.Abs(dir.y) > 1e-3f ? half.y / Mathf.Abs(dir.y) : float.MaxValue);
                local = dir * k;
                actArrow.anchoredPosition = dir * 22f;
                actArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 45f);
            }
            else
            {
                actArrow.anchoredPosition = new Vector2(0, -16);
                actArrow.localRotation = Quaternion.Euler(0, 0, 45);
            }
            actMarker.anchoredPosition = local;
        }

        public void MapButtons(bool on)
        {
            mapButtons = on;
            mapBtn.SetActive(on && hud.activeSelf);
            nextBtn.SetActive(on && hud.activeSelf);
            keysText.text = "WASD / arrows move  ·  Space jump  ·  Shift sprint  ·  drag or Q/E turn the camera  ·  scroll zoom" + (on ? "  ·  M map  ·  N next landmark" : "") + "  ·  F throw  ·  Esc pause";
        }

        public void Hud(int level, int got, int total, float timeLeft, int score, int combo, bool comboOn, float stam, bool low)
        {
            hudLevel.text = "LEVEL " + level;
            hudGifts.text = "Gifts " + got + "/" + total;
            int t = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
            hudTime.text = (t / 60) + ":" + (t % 60).ToString("00");
            hudTime.color = low ? (Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? new Color(1f, 0.42f, 0.42f) : Color.white) : Color.white;
            hudScore.text = score.ToString("N0") + " pts";
            hudCombo.gameObject.SetActive(comboOn);
            hudCombo.text = "x" + combo + " combo";
            stamina.localScale = new Vector3(Mathf.Clamp01(stam), 1f, 1f);
        }

        /// pickups in radar space: x = right, y = forward (metres), relative to the camera's heading.
        public void Radar(List<Vector3> pickups, float range, float playerRelDeg, string near)
        {
            float R = radar.rect.width * 0.5f - 10f;
            for (int i = 0; i < dots.Count; i++)
            {
                if (i >= pickups.Count) { dots[i].gameObject.SetActive(false); continue; }
                var p = pickups[i];
                var v = new Vector2(p.x, p.y) / range * R;
                bool edge = v.magnitude > R;
                if (edge) v = v.normalized * R;
                dots[i].gameObject.SetActive(true);
                dots[i].rectTransform.anchoredPosition = v;
                dots[i].rectTransform.sizeDelta = Vector2.one * (edge ? 9f : 13f);
                int type = (int)p.z;
                var c = type == 2 ? GHPalette.Clock : type == 1 ? GHPalette.Star : new Color(1f, 0.42f, 0.5f);
                c.a = edge ? 0.6f : 1f;
                dots[i].color = c;
            }
            radarArrow.localRotation = Quaternion.Euler(0, 0, -playerRelDeg);
            nearText.text = near;
        }

        public void Flash(string text, string small, float seconds)
        {
            big.text = text; bigSmall.text = small ?? "";
            big.rectTransform.localScale = Vector3.one * 0.6f;
            bigTimer = seconds;
        }

        public void Float(Vector3 world, string text, Color c)
        {
            var t = Label(Root, text, 30, c, FontStyle.Bold);
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.sizeDelta = new Vector2(300, 50);
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
            floats.Add(new FloatText { rt = t.rectTransform, t = t, world = world });
        }

        public void Tick(float dt, Camera cam)
        {
            // big text pops in and fades out
            if (bigTimer > 0f)
            {
                bigTimer -= dt;
                big.rectTransform.localScale = Vector3.Lerp(big.rectTransform.localScale, Vector3.one, 1f - Mathf.Exp(-14f * dt));
                if (bigTimer <= 0f) { big.text = ""; bigSmall.text = ""; }
            }
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.age += dt;
                var w = f.world + Vector3.up * f.age * 1.8f;
                var sp = cam != null ? cam.WorldToScreenPoint(w) : Vector3.zero;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, sp, null, out local);
                f.rt.anchoredPosition = local;
                f.rt.gameObject.SetActive(sp.z > 0f);
                var c = f.t.color; c.a = Mathf.Clamp01(1f - f.age / 1.1f); f.t.color = c;
                if (f.age > 1.1f) { UnityEngine.Object.Destroy(f.rt.gameObject); floats.RemoveAt(i); }
            }
        }

        public void ClearFloats()
        {
            foreach (var f in floats) if (f.rt != null) UnityEngine.Object.Destroy(f.rt.gameObject);
            floats.Clear();
        }

        // ------------------------------------------------------------- primitives
        RectTransform Panel(string name, Transform parent, Color c, Sprite sprite = null)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = g.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = g.GetComponent<Image>();
            img.color = c;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        Text Label(Transform parent, string s, int size, Color c, FontStyle style)
        {
            var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
            g.transform.SetParent(parent, false);
            var t = g.GetComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.fontStyle = style;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        RectTransform Button(Transform parent, string label, Action a, bool primary, int size)
        {
            var rt = Panel("Button", parent, primary ? GoldDeep : new Color(1, 1, 1, 0.08f), rounded);
            var b = rt.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f); colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = colors;
            b.onClick.AddListener(() => { GHSfx.Play("click"); if (a != null) a(); });
            if (primary) { var grad = rt.gameObject.AddComponent<Shadow>(); grad.effectColor = new Color(0, 0, 0, 0.35f); grad.effectDistance = new Vector2(0, -3); }
            var t = Label(rt, label, size, primary ? new Color(0.1f, 0.08f, 0.02f) : Color.white, FontStyle.Bold);
            Stretch(t.rectTransform); t.alignment = TextAnchor.MiddleCenter;
            return rt;
        }

        static RectTransform Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, 0); rt.offsetMax = new Vector2(-pad, 0);
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // Rounded-corner sprite made at runtime (9-sliced so any size keeps crisp corners)
        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            float b = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
    }
}

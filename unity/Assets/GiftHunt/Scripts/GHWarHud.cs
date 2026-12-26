// Legon Ops - the combat HUD: crosshair that opens with spread, hit marker, ammo and weapon, grenades,
// health bar with a red damage vignette and a direction arrow, kill feed, objective and score (game-ui-ux).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHWarHud
    {
        RectTransform root;
        Font font;
        readonly RectTransform[] cross = new RectTransform[4];
        readonly RectTransform[] marker = new RectTransform[4];
        Image vignette, healthFill, hurtArrow;
        RectTransform hurtPivot;
        Text ammo, weapon, grenades, objective, score, hint, health;
        readonly List<Text> feed = new List<Text>();
        readonly List<float> feedAge = new List<float>();
        float markerLeft, hurtLeft, hurtAngle;
        bool markerKill;

        public void Build(GHUI ui)
        {
            font = ui.UIFont;
            root = new GameObject("Combat HUD", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(ui.Root, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsFirstSibling();

            vignette = Img("Damage", root, new Color(0.7f, 0f, 0f, 0f));
            Fill(vignette.rectTransform);

            for (int i = 0; i < 4; i++)
            {
                cross[i] = Img("Cross", root, new Color(1f, 1f, 1f, 0.9f)).rectTransform;
                Place(cross[i], new Vector2(0.5f, 0.5f), Vector2.zero, i % 2 == 0 ? new Vector2(2f, 10f) : new Vector2(10f, 2f));
                cross[i].gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);
                marker[i] = Img("Hit", root, Color.white).rectTransform;
                Place(marker[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2.5f, 11f));
                marker[i].localRotation = Quaternion.Euler(0, 0, 45f + i * 90f);
                marker[i].gameObject.SetActive(false);
            }

            hurtPivot = new GameObject("Hurt dir", typeof(RectTransform)).GetComponent<RectTransform>();
            hurtPivot.SetParent(root, false);
            Place(hurtPivot, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hurtArrow = Img("Arrow", hurtPivot, new Color(1f, 0.15f, 0.1f, 0f));
            Place(hurtArrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 120f), new Vector2(60f, 8f));

            // bottom right: ammo
            ammo = Label("30 / 150", 40, Color.white, TextAnchor.LowerRight);
            Place(ammo.rectTransform, new Vector2(1f, 0f), new Vector2(-150, 70), new Vector2(260, 50));
            weapon = Label("M-16 Rifle", 18, new Color(0.85f, 0.88f, 0.92f), TextAnchor.LowerRight);
            Place(weapon.rectTransform, new Vector2(1f, 0f), new Vector2(-150, 38), new Vector2(260, 26));
            grenades = Label("Grenades 3", 16, new Color(0.75f, 0.85f, 0.7f), TextAnchor.LowerRight);
            Place(grenades.rectTransform, new Vector2(1f, 0f), new Vector2(-150, 112), new Vector2(260, 24));

            // bottom left: health
            var hb = Img("Health back", root, new Color(0f, 0f, 0f, 0.5f));
            Place(hb.rectTransform, new Vector2(0f, 0f), new Vector2(160, 48), new Vector2(240, 14));
            healthFill = Img("Health", hb.rectTransform, new Color(0.85f, 0.9f, 0.85f));
            healthFill.rectTransform.anchorMin = Vector2.zero; healthFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            healthFill.rectTransform.offsetMin = new Vector2(2, 2); healthFill.rectTransform.offsetMax = new Vector2(-2, -2);
            health = Label("100", 18, Color.white, TextAnchor.LowerLeft);
            Place(health.rectTransform, new Vector2(0f, 0f), new Vector2(160, 72), new Vector2(240, 24));

            objective = Label("", 20, new Color(0.95f, 0.82f, 0.48f), TextAnchor.UpperCenter);
            Place(objective.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(900, 30));
            score = Label("", 18, Color.white, TextAnchor.UpperCenter);
            Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -52), new Vector2(900, 26));
            hint = Label("", 20, new Color(1f, 0.9f, 0.6f), TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(900, 30));

            for (int i = 0; i < 5; i++)
            {
                var t = Label("", 15, Color.white, TextAnchor.UpperRight);
                Place(t.rectTransform, new Vector2(1f, 1f), new Vector2(-170, -150 - i * 22), new Vector2(300, 22));
                feed.Add(t); feedAge.Add(99f);
            }
            Show(false);
        }

        public void Show(bool on) { root.gameObject.SetActive(on); }

        public void Feed(string text, Color c)
        {
            for (int i = feed.Count - 1; i > 0; i--) { feed[i].text = feed[i - 1].text; feed[i].color = feed[i - 1].color; feedAge[i] = feedAge[i - 1]; }
            feed[0].text = text; feed[0].color = c; feedAge[0] = 0f;
        }

        public void HitMarker(bool kill) { markerLeft = kill ? 0.3f : 0.15f; markerKill = kill; }

        public void Hurt(float angleDeg) { hurtLeft = 1f; hurtAngle = angleDeg; }

        public void Tick(float dt, GHFpsPlayer p, string obj, string scoreLine, string hintLine)
        {
            var w = GHFpsPlayer.Weapons[p.Current];
            ammo.text = p.InMag[p.Current] + " <size=24><color=#9aa4b2>/ " + p.Reserve[p.Current] + "</color></size>";
            ammo.color = p.InMag[p.Current] <= w.mag / 4 ? new Color(1f, 0.45f, 0.4f) : Color.white;
            weapon.text = w.name;
            grenades.text = "Grenades " + p.Grenades + "  ·  G";
            float hp = p.Health / GHFpsPlayer.MaxHealth;
            healthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hp), 1f);
            healthFill.color = hp < 0.35f ? new Color(1f, 0.35f, 0.3f) : new Color(0.85f, 0.9f, 0.85f);
            health.text = Mathf.CeilToInt(p.Health).ToString();
            vignette.color = new Color(0.6f, 0f, 0f, Mathf.Clamp01((1f - hp) * 0.55f + hurtLeft * 0.12f));
            objective.text = obj; score.text = scoreLine;
            hint.text = p.Reloading ? "Reloading…" : hintLine;

            // crosshair opens with spread; hidden while aiming down sights
            float gap = 6f + p.SpreadNow * 9f;
            bool show = !p.Aiming;
            for (int i = 0; i < 4; i++)
            {
                cross[i].gameObject.SetActive(show);
                var dir = i == 0 ? Vector2.up : i == 1 ? Vector2.right : i == 2 ? Vector2.down : Vector2.left;
                cross[i].anchoredPosition = dir * (gap + 5f);
            }
            markerLeft -= dt;
            for (int i = 0; i < 4; i++)
            {
                marker[i].gameObject.SetActive(markerLeft > 0f);
                marker[i].GetComponent<Image>().color = markerKill ? new Color(1f, 0.25f, 0.2f) : Color.white;
                var d = Quaternion.Euler(0, 0, 45f + i * 90f) * Vector3.up;
                marker[i].anchoredPosition = (Vector2)d * 14f;
            }
            hurtLeft = Mathf.Max(0f, hurtLeft - dt * 0.9f);
            hurtPivot.localRotation = Quaternion.Euler(0, 0, -hurtAngle);
            hurtArrow.color = new Color(1f, 0.15f, 0.1f, hurtLeft * 0.9f);
            for (int i = 0; i < feed.Count; i++)
            {
                feedAge[i] += dt;
                var c = feed[i].color; c.a = Mathf.Clamp01(5f - feedAge[i]); feed[i].color = c;
            }
        }

        // ------------------------------------------------------------- helpers
        Image Img(string name, Transform parent, Color c)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(parent, false);
            var img = g.GetComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        Text Label(string s, int size, Color c, TextAnchor a)
        {
            var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
            g.transform.SetParent(root, false);
            var t = g.GetComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.fontStyle = FontStyle.Bold; t.alignment = a;
            t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            g.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
            return t;
        }

        static void Fill(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}

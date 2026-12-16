using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GoodOmens
{
    /// <summary>All the UI, built in code: HUD, menu screens, floating speech, name labels and objective markers.</summary>
    public class GameUI : MonoBehaviour
    {
        public static readonly Color Gold = new Color(1f, 0.85f, 0.45f);
        public static readonly Color Cream = new Color(0.93f, 0.89f, 0.81f);
        public static readonly Color Red = new Color(1f, 0.42f, 0.36f);
        public static readonly Color Sky = new Color(0.65f, 0.88f, 1f);

        public struct Option
        {
            public string label;
            public Action act;
            public Option(string l, Action a) { label = l; act = a; }
        }

        public Sfx sfx;
        public bool ScreenOpen { get; private set; }

        Font font;
        RectTransform worldLayer, hud, panel, optBox, pipRow, barRow;
        Text tLevel, tClock, tItems, tScore, tHint, tHead, tSub, tBody, tFoot, tBanner;
        Image dim, flash, panelBg, siegeFill;
        RectTransform siegeBox;
        readonly List<Image> pips = new List<Image>();
        readonly List<(Text label, Image fill)> bars = new List<(Text, Image)>();
        readonly List<Text> opts = new List<Text>();
        readonly List<Option> options = new List<Option>();
        Action onBack;
        int sel;
        Vector2 lastMouse;
        float flashA, bannerT, bannerMax, hintT;

        // the story scenes: letterbox bars and a subtitle box with the speaker's name, typed out
        RectTransform barTop, barBottom, dialog;
        Text tSpeaker, tLine, tDialogHint;
        string lineFull = "";
        float lineShown, letterbox, letterboxTarget;
        // the loading screen: a spinner of diamonds and a progress bar
        RectTransform loadRoot, loadFill, spinner;
        Text tLoadTitle, tLoad;
        readonly List<Image> spinnerDots = new List<Image>();

        class Floater { public Text t; public Vector3 w; public float life, max; }
        class Label { public Text t; public Transform target; public float h; }
        readonly List<Floater> floaters = new List<Floater>();
        readonly List<Label> labels = new List<Label>();
        readonly List<Image> markers = new List<Image>();
        readonly List<(Vector3 pos, Color c)> markerWants = new List<(Vector3, Color)>();

        // ------------------------------------------------------------------ construction
        void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman", "Segoe UI Symbol", "Arial" }, 32);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)transform;

            worldLayer = Rect(root, "World", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // HUD bar along the top
            hud = Rect(root, "HUD", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 86));
            Img(hud, new Color(0.08f, 0.06f, 0.05f, 0.82f));
            tLevel = MakeText(Rect(hud, "Level", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(400, 60)), "", 28, Cream, TextAnchor.MiddleLeft);
            tClock = MakeText(Rect(hud, "Clock", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330, 0), new Vector2(420, 70)), "", 36, Cream, TextAnchor.MiddleCenter, true);
            tItems = MakeText(Rect(hud, "Items", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-90, 18), new Vector2(370, 30)), "", 20, Cream, TextAnchor.MiddleLeft);
            pipRow = Rect(hud, "Pips", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-90, -16), new Vector2(370, 26));
            var hl = pipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12; hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleLeft;
            barRow = Rect(hud, "Bars", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-230, 0), new Vector2(440, 70));
            var bl = barRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            bl.spacing = 24; bl.childControlWidth = bl.childControlHeight = false; bl.childForceExpandWidth = bl.childForceExpandHeight = false;
            bl.childAlignment = TextAnchor.MiddleRight;
            tScore = MakeText(Rect(hud, "Score", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(200, 60)), "", 26, Cream, TextAnchor.MiddleRight);
            siegeBox = Rect(hud, "Siege", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-90, -16), new Vector2(300, 16));
            Img(siegeBox, new Color(0.25f, 0.23f, 0.21f, 1f));
            siegeFill = Img(Rect(siegeBox, "Fill", Vector2.zero, new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero), Gold);
            siegeBox.gameObject.SetActive(false);
            tHint = MakeText(Rect(root, "Hint", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(1500, 40)), "", 22, Cream, TextAnchor.MiddleCenter);
            tBanner = MakeText(Rect(root, "Banner", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1400, 70)), "", 44, Sky, TextAnchor.MiddleCenter, true);
            hud.gameObject.SetActive(false);

            // ---- story scenes
            barTop = Rect(root, "LetterboxTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            Img(barTop, Color.black);
            barBottom = Rect(root, "LetterboxBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 0));
            Img(barBottom, Color.black);
            dialog = Rect(root, "Dialogue", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1500, 200));
            tSpeaker = MakeText(Rect(dialog, "Speaker", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 48)), "", 36, Gold, TextAnchor.MiddleLeft, true);
            tLine = MakeText(Rect(dialog, "Line", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(0, -88)), "", 33, Cream, TextAnchor.UpperLeft);
            tLine.lineSpacing = 1.1f;
            tDialogHint = MakeText(Rect(dialog, "Hint", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(0, 30)), "", 19, new Color(0.75f, 0.7f, 0.62f), TextAnchor.MiddleRight);
            dialog.gameObject.SetActive(false);

            flash = Img(Rect(root, "Flash", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), new Color(1, 0, 0, 0));
            dim = Img(Rect(root, "Dim", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), new Color(0.05f, 0.04f, 0.03f, 0.5f));

            panel = Rect(root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 400));
            panelBg = Img(panel, new Color(0.12f, 0.09f, 0.07f, 0.9f));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.78f, 0.66f, 0.39f, 0.9f);
            outline.effectDistance = new Vector2(3, -3);
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(60, 60, 44, 44);
            vl.spacing = 16;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tHead = MakeText(Rect(panel, "Heading", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "", 68, Gold, TextAnchor.MiddleCenter, true);
            tSub = MakeText(Rect(panel, "Sub", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "", 32, Cream, TextAnchor.MiddleCenter);
            tBody = MakeText(Rect(panel, "Body", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "", 25, Cream, TextAnchor.UpperCenter);
            tBody.lineSpacing = 1.15f;
            optBox = Rect(panel, "Options", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var ol = optBox.gameObject.AddComponent<VerticalLayoutGroup>();
            ol.spacing = 4; ol.childControlWidth = ol.childControlHeight = true; ol.childForceExpandWidth = true; ol.childForceExpandHeight = false;
            ol.padding = new RectOffset(0, 0, 10, 0);
            tFoot = MakeText(Rect(panel, "Foot", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "", 19, new Color(0.75f, 0.7f, 0.62f), TextAnchor.MiddleCenter);

            // ---- loading screen, over everything
            loadRoot = Rect(root, "Loading", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Img(loadRoot, new Color(0.06f, 0.05f, 0.045f, 0.96f));
            tLoadTitle = MakeText(Rect(loadRoot, "Title", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 90)), "Here Be Dragons", 64, Gold, TextAnchor.MiddleCenter, true);
            spinner = Rect(loadRoot, "Spinner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(110, 110));
            for (int k = 0; k < 10; k++)
            {
                float a = k / 10f * Mathf.PI * 2f;
                var dot = Img(Rect(spinner, "Dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 44f, new Vector2(16, 16)), Gold);
                dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                spinnerDots.Add(dot);
            }
            tLoad = MakeText(Rect(loadRoot, "Message", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1400, 50)), "", 28, Cream, TextAnchor.MiddleCenter);
            var barBg = Rect(loadRoot, "Bar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(620, 14));
            Img(barBg, new Color(0.25f, 0.23f, 0.21f, 1f));
            loadFill = Img(Rect(barBg, "Fill", Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero), Gold).rectTransform;
            loadRoot.gameObject.SetActive(false);
            HideScreen();
        }

        static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Image Img(RectTransform rt, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(RectTransform rt, string s, int size, Color c, TextAnchor a, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.alignment = a; t.text = s;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.65f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        // ------------------------------------------------------------------ screens
        public void ShowScreen(string head, Color headCol, string sub, string body, List<Option> choices, Action back,
                               float dimAlpha = 0.55f, bool left = false, string foot = "", float panelAlpha = 0.9f, int select = 0)
        {
            ScreenOpen = true;
            dim.gameObject.SetActive(dimAlpha > 0f);
            dim.color = new Color(0.05f, 0.04f, 0.03f, dimAlpha);
            panel.gameObject.SetActive(true);
            panelBg.color = new Color(0.12f, 0.09f, 0.07f, panelAlpha);
            if (left)
            {
                panel.anchorMin = panel.anchorMax = new Vector2(0, 0.5f);
                panel.pivot = new Vector2(0, 0.5f);
                panel.anchoredPosition = new Vector2(90, 0);
                panel.sizeDelta = new Vector2(720, panel.sizeDelta.y);
            }
            else
            {
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
                panel.sizeDelta = new Vector2(1100, panel.sizeDelta.y);
            }
            SetText(tHead, head); tHead.color = headCol;
            SetText(tSub, sub);
            SetText(tBody, body);
            SetText(tFoot, foot);

            options.Clear();
            if (choices != null) options.AddRange(choices);
            onBack = back;
            while (opts.Count < options.Count)
            {
                var t = MakeText(Rect(optBox, "Option", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "", 34, Cream, TextAnchor.MiddleCenter);
                t.gameObject.AddComponent<LayoutElement>().minHeight = 54;
                opts.Add(t);
            }
            for (int i = 0; i < opts.Count; i++) opts[i].gameObject.SetActive(i < options.Count);
            optBox.gameObject.SetActive(options.Count > 0);
            sel = Mathf.Clamp(select, 0, Mathf.Max(0, options.Count - 1));
            RefreshOptions();
            if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        static void SetText(Text t, string s)
        {
            t.text = s ?? "";
            t.gameObject.SetActive(!string.IsNullOrEmpty(s));
        }

        public void HideScreen()
        {
            ScreenOpen = false;
            panel.gameObject.SetActive(false);
            dim.gameObject.SetActive(false);
            options.Clear();
            onBack = null;
        }

        void RefreshOptions()
        {
            for (int i = 0; i < options.Count; i++)
            {
                bool on = i == sel;
                opts[i].text = on ? "»  " + options[i].label + "  «" : options[i].label;
                opts[i].color = on ? Gold : Cream;
                opts[i].fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        /// <summary>Keyboard, gamepad and mouse navigation for the open screen.</summary>
        public void TickMenu()
        {
            if (!ScreenOpen) return;
            int n = options.Count;
            if (n > 0)
            {
                if (GameInput.MenuUp()) { sel = (sel - 1 + n) % n; sfx?.Play("select"); }
                if (GameInput.MenuDown()) { sel = (sel + 1) % n; sfx?.Play("select"); }
                var m = Mouse.current;
                if (m != null)
                {
                    Vector2 mp = m.position.ReadValue();
                    bool moved = (mp - lastMouse).sqrMagnitude > 1f;
                    lastMouse = mp;
                    for (int i = 0; i < n; i++)
                    {
                        if (!RectTransformUtility.RectangleContainsScreenPoint(opts[i].rectTransform, mp, null)) continue;
                        if (moved) sel = i;
                        if (m.leftButton.wasPressedThisFrame) { Choose(i); return; }
                    }
                }
                RefreshOptions();
                if (GameInput.Confirm()) { Choose(sel); return; }
            }
            if (GameInput.Back() && onBack != null) onBack();
        }

        void Choose(int i)
        {
            sfx?.Play("select");
            var a = options[i].act;
            a?.Invoke();
        }

        // ------------------------------------------------------------------ story scenes
        /// <summary>Shows one line of a story scene in the subtitle box, typed out a letter at a time.</summary>
        public void ShowDialogue(string speaker, Color col, string text, string hint)
        {
            letterboxTarget = 1f;
            dialog.gameObject.SetActive(true);
            tSpeaker.text = speaker;
            tSpeaker.color = col;
            tSpeaker.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
            lineFull = text ?? "";
            lineShown = 0f;
            tLine.text = "";
            tLine.fontStyle = string.IsNullOrEmpty(speaker) || lineFull.StartsWith("(") ? FontStyle.Italic : FontStyle.Normal;
            tDialogHint.text = hint;
        }

        /// <summary>True while the current line is still being typed out.</summary>
        public bool DialogueTyping => dialog.gameObject.activeSelf && lineShown < lineFull.Length;
        public void FinishTyping() => lineShown = lineFull.Length;

        public void HideDialogue()
        {
            letterboxTarget = 0f;
            dialog.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ loading
        /// <summary>A loading screen, so a long build never looks like a freeze. progress &lt; 0 hides the bar.</summary>
        public void ShowLoading(string message, float progress = -1f)
        {
            loadRoot.gameObject.SetActive(true);
            loadRoot.SetAsLastSibling();
            tLoad.text = message;
            loadFill.parent.gameObject.SetActive(progress >= 0f);
            loadFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);
            Spin();
        }

        public void HideLoading() => loadRoot.gameObject.SetActive(false);
        public bool Loading => loadRoot.gameObject.activeSelf;

        void Spin()
        {
            float tt = Time.realtimeSinceStartup;
            spinner.localRotation = Quaternion.Euler(0, 0, -tt * 140f);
            for (int k = 0; k < spinnerDots.Count; k++)
            {
                float a = Mathf.Repeat(tt * 1.6f - k / (float)spinnerDots.Count, 1f);
                spinnerDots[k].color = new Color(Gold.r, Gold.g, Gold.b, 0.2f + 0.8f * a * a);
            }
        }

        // ------------------------------------------------------------------ HUD
        public void ShowHud(bool on) => hud.gameObject.SetActive(on);

        /// <summary>siege: the bookshop's health 0..1, or negative when the level isn't a siege.</summary>
        public void SetHud(string level, string clock, bool urgent, string items, IList<bool> got, int score, float siege = -1f)
        {
            tLevel.text = level;
            tClock.text = clock;
            tClock.color = urgent && (int)(Time.unscaledTime * 3f) % 2 == 0 ? Red : Cream;
            tItems.text = items;
            siegeBox.gameObject.SetActive(siege >= 0f);
            if (siege >= 0f)
            {
                siegeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(siege), 1);
                siegeFill.color = siege > 0.3f ? Gold : Red;
            }
            while (pips.Count < got.Count)
            {
                var p = Img(Rect(pipRow, "Pip", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20)), Gold);
                p.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                pips.Add(p);
            }
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < got.Count);
                if (i < got.Count) pips[i].color = got[i] ? Gold : new Color(1f, 1f, 1f, 0.18f);
            }
            tScore.text = $"Score {score}";
        }

        public void SetBars(IList<(string label, float frac, Color col)> list)
        {
            while (bars.Count < list.Count)
            {
                var box = Rect(barRow, "Bar", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 60));
                var label = MakeText(Rect(box, "Label", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 28)), "", 19, Cream, TextAnchor.MiddleLeft);
                var bg = Img(Rect(box, "Back", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(0, 12)), new Color(0.25f, 0.23f, 0.21f, 1f));
                var fill = Img(Rect(bg.rectTransform, "Fill", Vector2.zero, new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero), Gold);
                bars.Add((label, fill));
            }
            for (int i = 0; i < bars.Count; i++)
            {
                bool on = i < list.Count;
                bars[i].label.transform.parent.gameObject.SetActive(on);
                if (!on) continue;
                bars[i].label.text = list[i].label;
                float f = Mathf.Clamp01(list[i].frac);
                bars[i].fill.rectTransform.anchorMax = new Vector2(f, 1);
                bars[i].fill.color = f >= 1f ? list[i].col : new Color(0.5f, 0.49f, 0.47f);
            }
        }

        public void ShowHint(string s, float secs) { tHint.text = s; hintT = secs; }
        public void Flash(Color c, float strength) { flash.color = new Color(c.r, c.g, c.b, 0); flashA = strength; }
        public void Banner(string s, Color c, float secs) { tBanner.text = s; tBanner.color = c; bannerT = bannerMax = secs; }

        // ------------------------------------------------------------------ world-anchored text
        public void Float(Vector3 world, string s, Color c, float life = 1.8f)
        {
            var t = MakeText(Rect(worldLayer, "Float", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 50)), s, 30, c, TextAnchor.MiddleCenter, true);
            floaters.Add(new Floater { t = t, w = world, life = life, max = life });
        }

        public void AddLabel(Transform target, string s, Color c, float height)
        {
            var t = MakeText(Rect(worldLayer, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 30)), s, 21, c, TextAnchor.MiddleCenter);
            labels.Add(new Label { t = t, target = target, h = height });
        }

        public void ClearWorldText()
        {
            foreach (var f in floaters) if (f.t) Destroy(f.t.gameObject);
            foreach (var l in labels) if (l.t) Destroy(l.t.gameObject);
            floaters.Clear();
            labels.Clear();
            markerWants.Clear();
            tBanner.text = "";
            tHint.text = "";
        }

        public void SetMarkers(List<(Vector3 pos, Color c)> list)
        {
            markerWants.Clear();
            if (list != null) markerWants.AddRange(list);
        }

        bool ToScreen(Camera cam, Vector3 w, out Vector3 sp)
        {
            sp = cam.WorldToScreenPoint(w);
            return sp.z > 0.2f && sp.x > -50 && sp.x < Screen.width + 50 && sp.y > -50 && sp.y < Screen.height + 50;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var cam = Camera.main;

            if (loadRoot.gameObject.activeSelf) Spin();
            letterbox = Mathf.MoveTowards(letterbox, letterboxTarget, dt * 2.5f);
            float bar = Mathf.SmoothStep(0f, 1f, letterbox) * 130f;
            barTop.sizeDelta = new Vector2(0, bar);
            barBottom.sizeDelta = new Vector2(0, bar + 120f * Mathf.SmoothStep(0f, 1f, letterbox));
            barTop.gameObject.SetActive(bar > 0.5f);
            barBottom.gameObject.SetActive(bar > 0.5f);
            if (dialog.gameObject.activeSelf && lineShown < lineFull.Length)
            {
                lineShown = Mathf.Min(lineFull.Length, lineShown + dt * 55f);
                tLine.text = lineFull.Substring(0, (int)lineShown);
            }
            else if (dialog.gameObject.activeSelf && tLine.text.Length != lineFull.Length) tLine.text = lineFull;

            flashA = Mathf.Max(0f, flashA - dt * 1.6f);
            var fc = flash.color; fc.a = flashA; flash.color = fc;
            flash.gameObject.SetActive(flashA > 0.001f);
            if (bannerT > 0f)
            {
                bannerT -= dt;
                var bc = tBanner.color; bc.a = Mathf.Clamp01(bannerT / Mathf.Min(0.8f, bannerMax)); tBanner.color = bc;
                if (bannerT <= 0f) tBanner.text = "";
            }
            if (hintT > 0f)
            {
                hintT -= dt;
                var hc = tHint.color; hc.a = Mathf.Clamp01(hintT); tHint.color = hc;
                if (hintT <= 0f) tHint.text = "";
            }
            if (cam == null) return;

            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                if (Time.timeScale > 0f) f.life -= dt;
                if (f.life <= 0f || f.t == null) { if (f.t) Destroy(f.t.gameObject); floaters.RemoveAt(i); continue; }
                float k = 1f - f.life / f.max;
                bool on = ToScreen(cam, f.w + Vector3.up * (k * 1.2f), out var sp);
                f.t.enabled = on;
                if (!on) continue;
                f.t.rectTransform.position = sp;
                var c = f.t.color; c.a = Mathf.Clamp01(f.life / (f.max * 0.35f)); f.t.color = c;
            }
            foreach (var l in labels)
            {
                bool on = l.target && l.target.gameObject.activeInHierarchy && ToScreen(cam, l.target.position + Vector3.up * l.h, out var sp0);
                float d = l.target ? Vector3.Distance(cam.transform.position, l.target.position) : 999f;
                on &= d < 40f && !ScreenOpen;
                l.t.enabled = on;
                if (!on) continue;
                ToScreen(cam, l.target.position + Vector3.up * l.h, out var sp);
                l.t.rectTransform.position = sp;
                var c = l.t.color; c.a = Mathf.Clamp01((40f - d) / 12f); l.t.color = c;
            }

            while (markers.Count < markerWants.Count)
            {
                var m = Img(Rect(worldLayer, "Marker", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22)), Gold);
                m.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                m.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);
                markers.Add(m);
            }
            float scale = transform.lossyScale.x;
            for (int i = 0; i < markers.Count; i++)
            {
                bool on = i < markerWants.Count && !ScreenOpen;
                markers[i].gameObject.SetActive(on);
                if (!on) continue;
                var (pos, col) = markerWants[i];
                Vector3 sp = cam.WorldToScreenPoint(pos);
                float m = 46f * scale;
                bool inside = sp.z > 0f && sp.x > m && sp.x < Screen.width - m && sp.y > m && sp.y < Screen.height - m - 90f * scale;
                if (!inside)
                {
                    if (sp.z < 0f) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
                    var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                    var d = new Vector2(sp.x, sp.y) - c;
                    if (sp.z < 0f && d.sqrMagnitude < 1f) d = Vector2.down;
                    float hx = Screen.width * 0.5f - m, hy = (Screen.height - 90f * scale) * 0.5f - m;
                    float kx = Mathf.Abs(d.x) > 0.01f ? hx / Mathf.Abs(d.x) : float.MaxValue;
                    float ky = Mathf.Abs(d.y) > 0.01f ? hy / Mathf.Abs(d.y) : float.MaxValue;
                    var p = c + d * Mathf.Min(kx, ky);
                    sp = new Vector3(p.x, Mathf.Min(p.y, Screen.height - m - 90f * scale), 0);
                }
                markers[i].rectTransform.position = new Vector3(sp.x, sp.y, 0);
                markers[i].rectTransform.sizeDelta = inside ? new Vector2(18, 18) : new Vector2(28, 28);
                var mc = col; mc.a = inside ? 0.85f : 1f;
                markers[i].color = mc;
            }
        }
    }
}

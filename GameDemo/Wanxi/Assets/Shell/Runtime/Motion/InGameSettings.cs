using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wanxi.Demo;

namespace Wanxi.Game {
    // Esc inside a chapter: a small settings notebook drops onto the page, the chapter pauses
    // underneath, and closing it lifts the notebook away and resumes exactly where play stopped.
    // The scene is never unloaded, so chapter and interaction progress stay intact.
    // Placeholder paper drawn in code; swap Card art for the art team's notebook when it arrives.
    public sealed class InGameSettings : MonoBehaviour {
        public static InGameSettings Current { get; private set; }
        public static bool IsOpen => Current != null && (Current.open || Current.Busy);

        public bool Busy { get; private set; }
        public float Progress { get; private set; }
        public int CompletedOpens { get; private set; }

        static readonly Color Paper = GameArt.Hex("F8EFE3");
        static readonly Color Edge = GameArt.Hex("B49F90");
        static readonly Color Ink = GameArt.Hex("574844");

        // Motion tuning (seconds / canvas px). Reduce-motion collapses durations via GameSettings.Duration.
        const float OpenSeconds = .52f, CloseSeconds = .36f;
        static readonly Vector2 DropFrom = new Vector2(-40, 560);
        const float DropTilt = 6f, DropScale = .64f, Arc = 26f;

        Canvas canvas;
        Image shield;
        RectTransform card;
        CanvasGroup cardOpacity;
        readonly List<RectTransform> rows = new List<RectTransform>();
        readonly List<CanvasGroup> rowOpacity = new List<CanvasGroup>();
        readonly List<Vector2> rowHome = new List<Vector2>();
        Text reduceLabel;
        bool open;
        Action home;
        EscapeRouter.Layer layer;
        ChapterPopSound pop;

        // Chapters call this from their Esc fallback. onHome leaves the chapter (e.g. back to chapter select).
        public static InGameSettings Toggle(Action onHome) {
            if (Current == null) {
                var go = new GameObject("In-game settings notebook");
                Current = go.AddComponent<InGameSettings>();
                Current.Build();
            }
            Current.home = onHome;
            if (Current.open) Current.Close(); else Current.Open();
            return Current;
        }

        public void Open() {
            if (open || Busy) return;
            open = true;
            ChapterPause.Enter();
            canvas.gameObject.SetActive(true);
            StartCoroutine(Animate(true));
        }

        public void Close() {
            if (!open || Busy) return;
            GameSettings.Save();
            StartCoroutine(Animate(false));
        }

        void Build() {
            GameSettings.Load();
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Settings input", typeof(EventSystem), typeof(StandaloneInputModule));
            var root = new GameObject("Settings overlay canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // Blank-area click closes, matching the desk focus "点击空白处收回".
            shield = GameArt.Rect("Dimmed chapter behind settings", root.transform, Vector2.zero, new Vector2(4000, 3000)).gameObject.AddComponent<Image>();
            shield.color = new Color(.25f, .18f, .16f, 0);
            var backdrop = shield.gameObject.AddComponent<Button>();
            backdrop.transition = Selectable.Transition.None;
            backdrop.onClick.AddListener(Close);

            card = GameArt.Rect("Settings notebook card", root.transform, Vector2.zero, new Vector2(560, 650));
            cardOpacity = card.gameObject.AddComponent<CanvasGroup>();
            Paint("Paper shadow", card, new Vector2(6, -9), card.sizeDelta, new Color(.26f, .18f, .15f, .16f));
            Paint("Ink edge", card, Vector2.zero, card.sizeDelta, Edge);
            var paper = Paint("Paper", card, Vector2.zero, card.sizeDelta - Vector2.one * 4, Paper);
            paper.raycastTarget = true; // clicks on the paper must not reach the backdrop
            for (int i = 0; i < 7; i++) {
                var ring = GameArt.Rect("Binding ring", card, new Vector2(-268, 255 - i * 85), new Vector2(26, 26)).gameObject.AddComponent<Image>();
                ring.sprite = StoryArt.Sprite("knob-quiet");
                ring.preserveAspect = true;
                ring.raycastTarget = false;
            }

            var head = Row("Heading", 250);
            GameArt.Text("settings heading", head, "SETTINGS", new Vector2(0, 14), new Vector2(440, 52), 32, Ink, TextAnchor.MiddleCenter, true);
            Label(head, "Chapter paused", new Vector2(0, -26), 19, GameArt.Plum);

            AddSlider(Row("Music", 150), "Music", GameSettings.Data.music, v => {
                GameSettings.Data.music = v;
                if (WanxiMusic.Instance != null) WanxiMusic.Instance.SetLevel(v, !GameSettings.Testing);
            });
            AddSlider(Row("Effects", 80), "Sound effects", GameSettings.Data.effects, v => GameSettings.Data.effects = v);
            AddSlider(Row("Reading", 10), "Reading pace", GameSettings.Data.textSpeed, v => GameSettings.Data.textSpeed = v);

            var motion = Row("Reduce motion", -65);
            Label(motion, "Reduce motion", new Vector2(-110, 0), 21, Ink);
            var toggle = GameArt.Button("ingame-reduce-motion", motion, "", new Vector2(110, 0), new Vector2(190, 50), () => {
                GameSettings.Data.reduceMotion = !GameSettings.Data.reduceMotion;
                RefreshToggle();
                GameSettings.Save();
            }, true, 20);
            reduceLabel = toggle.GetComponentInChildren<Text>();
            reduceLabel.font = GameArt.ChineseHand;
            RefreshToggle();

            var actions = Row("Actions", -175);
            var resume = GameArt.Button("ingame-resume", actions, "Resume  Esc", new Vector2(-105, 0), new Vector2(190, 56), Close, true, 21);
            resume.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
            var leave = GameArt.Button("ingame-home", actions, "Chapters", new Vector2(105, 0), new Vector2(190, 56), Leave, true, 21);
            leave.GetComponentInChildren<Text>().font = GameArt.ChineseHand;

            var hint = Row("Hint", -262);
            Label(hint, "Settings saved", Vector2.zero, 16, GameArt.Plum);

            pop = gameObject.AddComponent<ChapterPopSound>();
            pop.Initialize();
            layer = EscapeRouter.Register(this, EscapeRouter.SettingsPriority, () => open || Busy, Close);
            Pose(0);
            canvas.gameObject.SetActive(false);
        }

        RectTransform Row(string name, float y) {
            var row = GameArt.Rect(name, card, new Vector2(0, y), new Vector2(500, 60));
            rows.Add(row);
            rowHome.Add(row.anchoredPosition);
            rowOpacity.Add(row.gameObject.AddComponent<CanvasGroup>());
            return row;
        }

        void AddSlider(RectTransform row, string name, float value, Action<float> setter) {
            Label(row, name, new Vector2(-170, 0), 21, Ink);
            var rt = GameArt.Rect(name + " slider", row, new Vector2(55, 0), new Vector2(250, 50));
            var track = GameArt.Rect("track", rt, Vector2.zero, new Vector2(250, 5)).gameObject.AddComponent<Image>();
            track.sprite = StoryArt.Sprite("slider-quiet");
            var hit = GameArt.Rect("slider hit area", rt, Vector2.zero, new Vector2(250, 50)).gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var handleArea = GameArt.Rect("thumb position", rt, Vector2.zero, new Vector2(40, 0));
            var handle = GameArt.Rect("thumb", handleArea, Vector2.zero, new Vector2(22, 22)).gameObject.AddComponent<Image>();
            handle.sprite = StoryArt.Sprite("knob-quiet");
            handle.preserveAspect = true;
            var slider = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.handleRect = handleArea;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = value;
            var percent = Label(row, Mathf.RoundToInt(value * 100) + "%", new Vector2(210, 0), 19, Ink);
            slider.onValueChanged.AddListener(v => { setter(v); percent.text = Mathf.RoundToInt(v * 100) + "%"; });
        }

        void RefreshToggle() { reduceLabel.text = GameSettings.Data.reduceMotion ? "On" : "Off"; }

        void Leave() {
            if (Busy) return;
            GameSettings.Save();
            open = false;
            ChapterPause.Exit();
            var go = home;
            home = null;
            go?.Invoke();
        }

        IEnumerator Animate(bool opening) {
            Busy = true;
            float duration = GameSettings.Duration(opening ? OpenSeconds : CloseSeconds);
            pop.Pop(opening ? .32f : .22f);
            float elapsed = 0;
            while (elapsed < duration) {
                elapsed = Mathf.Min(duration, elapsed + Mathf.Min(Time.unscaledDeltaTime, 1f / 30));
                float t = elapsed / duration;
                Pose(opening ? t : 1 - t);
                yield return null;
            }
            Pose(opening ? 1 : 0);
            Busy = false;
            if (opening) { CompletedOpens++; yield break; }
            open = false;
            canvas.gameObject.SetActive(false);
            ChapterPause.Exit();
        }

        // t: 0 = lifted away above the page, 1 = resting open in the middle.
        void Pose(float t) {
            Progress = t;
            float e = Quintic(t);
            var c = shield.color;
            c.a = .42f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .6f, t));
            shield.color = c;
            card.anchoredPosition = Vector2.Lerp(DropFrom, Vector2.zero, e) + new Vector2(0, Mathf.Sin(e * Mathf.PI) * Arc);
            // The page settles a beat after the book lands: width first, height catches up.
            float s = Mathf.Lerp(DropScale, 1, e);
            float settle = Quintic(Mathf.InverseLerp(.15f, 1, t));
            card.localScale = new Vector3(s, s * Mathf.Lerp(.86f, 1, settle), 1);
            card.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(DropTilt, 0, e));
            cardOpacity.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .22f, t));
            cardOpacity.interactable = cardOpacity.blocksRaycasts = t >= 1;
            for (int i = 0; i < rows.Count; i++) {
                float r = Mathf.Clamp01((t - .45f - i * .055f) / .3f);
                rowOpacity[i].alpha = Mathf.SmoothStep(0, 1, r);
                rows[i].anchoredPosition = rowHome[i] + Vector2.down * (16 * Mathf.Pow(1 - r, 3));
            }
        }

        static float Quintic(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }

        static Image Paint(string name, Transform parent, Vector2 position, Vector2 size, Color color) {
            var image = GameArt.Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string value, Vector2 position, int points, Color color) {
            var text = GameArt.Text(value, parent, value, position, new Vector2(220, 40), points, color);
            text.font = GameArt.ChineseHand;
            return text;
        }

        void OnDestroy() {
            if (Current == this) Current = null;
            EscapeRouter.Unregister(layer);
            if (open || Busy) ChapterPause.Exit();
        }
    }
}

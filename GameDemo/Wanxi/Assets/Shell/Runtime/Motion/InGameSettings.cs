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
    public sealed class InGameSettings : MonoBehaviour {
        public static InGameSettings Current { get; private set; }
        public static bool IsOpen => Current != null && (Current.open || Current.Busy);

        public bool Busy { get; private set; }
        public float Progress { get; private set; }
        public int CompletedOpens { get; private set; }

        Canvas canvas;
        Image shield;
        NotebookMovie movie;
        bool open;
        Action home;
        EscapeRouter.Layer layer;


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
            if (!open || Busy || movie.Busy) return;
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

            var book = GameArt.Rect("Pause notebook", root.transform, Vector2.zero, new Vector2(1600,900));
            var paper = GameArt.Rect("Book hit area", book, new Vector2(35,-2), new Vector2(556,735));
            paper.gameObject.AddComponent<Image>().color = Color.clear;
            movie = new SettingsPanel().Build(book, new Dictionary<string,Button>(), new Dictionary<string,Slider>(),
                Close, () => {}, () => !Busy && !movie.Busy, Leave);
            layer = EscapeRouter.Register(this, EscapeRouter.SettingsPriority, () => open || Busy, Close);

            canvas.gameObject.SetActive(false);
        }

        void Leave() {
            if (Busy || movie.Busy) return;
            GameSettings.Save();
            open = false;
            ChapterPause.Exit();
            canvas.gameObject.SetActive(false);
            var go = home;
            home = null;
            go?.Invoke();
        }

        IEnumerator Animate(bool opening) {
            Busy = true;
            var animation = StartCoroutine(opening ? movie.Open() : movie.Close());
            yield return null;
            while(movie.Busy) {
                Progress = opening ? movie.Progress : 1 - movie.Progress;
                var c = shield.color;
                c.a = .34f * Mathf.SmoothStep(0,1,Progress*3);
                shield.color = c;
                yield return null;
            }
            yield return animation;
            Progress = opening ? 1 : 0;
            shield.color = new Color(.25f,.18f,.16f,Progress * .34f);
            Busy = false;
            if (opening) { CompletedOpens++; yield break; }
            open = false;
            canvas.gameObject.SetActive(false);
            ChapterPause.Exit();
        }

        void OnDestroy() {
            if (Current == this) Current = null;
            EscapeRouter.Unregister(layer);
            if (open || Busy) ChapterPause.Exit();
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    public sealed class ChapterOpening : MonoBehaviour {
        public bool Finished { get; private set; }
        public bool ManualPreview { get; set; }
        public float PenProgress { get; private set; }
        public float PaperProgress { get; private set; }
        public int ChapterNumber { get; private set; }
        public OpeningWritingSound WritingSound { get; private set; }

        CanvasGroup group;
        Image backdrop;
        Material ink;
        Action completed;
        float began;
        RectTransform root;
        float WriteDuration => GameSettings.Data.reduceMotion ? .45f : 2.65f;
        float EndTime => WriteDuration + 1.90f;

        public void Build(Transform parent, int number, Action onFinished, bool manualPreview = false) {
            ChapterNumber = number;
            completed = onFinished;
            ManualPreview = manualPreview;
            root = GameArt.Rect($"Chapter {number:00} opening", parent, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            group = root.gameObject.AddComponent<CanvasGroup>();
            backdrop = root.gameObject.AddComponent<Image>();
            var skip = root.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(() => {
                if (Time.unscaledTime - began > .65f) Complete();
            });

            string inkName = number == 1 ? "Team supplied CHAPTER 1 artwork" : "Handwritten chapter title";
            var title = GameArt.Picture(inkName, root, $"chapter_{number}", Vector2.zero, new Vector2(1600, 900));
            title.raycastTarget = false;
            ink = new Material(Shader.Find("Wanxi/ChapterWriting"));
            ink.SetTexture("_Timing", Resources.Load<Texture2D>(
                number == 1 ? "GameConfig/Chapter1StrokeTiming" : "GameConfig/Chapter2StrokeTiming"));
            // The supplied 3–6 cards share the same word, with different handwritten digits.
            ink.SetFloat("_RevealNewDigit", number >= 3 ? 1 : 0);
            title.material = ink;
            WritingSound = gameObject.AddComponent<OpeningWritingSound>();
            WritingSound.Initialize();
            began = Time.unscaledTime;
            if (!ManualPreview) GameSfx.Play("chapter_transition", .24f);
            SetPreview(0);
        }

        public void SetPreview(float elapsed) {
            PaperProgress = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .75f, elapsed));
            backdrop.color = Color.Lerp(Color.black, GameArt.Hex("F9F1E5"), PaperProgress);
            PenProgress = Mathf.Clamp01((elapsed - .78f) / WriteDuration);
            ink.SetFloat("_Progress", PenProgress);
            WritingSound.SetTimeline(elapsed - .60f, WriteDuration, !ManualPreview);
            group.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(EndTime - .60f, EndTime, elapsed));
        }

        public void Complete() {
            if (Finished) return;
            SetPreview(10);
            Finished = true;
            root.gameObject.SetActive(false);
            completed?.Invoke();
        }

        void Update() {
            if (Finished || ManualPreview) return;
            float elapsed = Time.unscaledTime - began;
            if (elapsed >= EndTime) Complete();
            else SetPreview(elapsed);
        }

        void OnDestroy() {
            if (ink != null) Destroy(ink);
        }
    }
}

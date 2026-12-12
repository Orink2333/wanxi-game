using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Chapter 6 comparison: the images share one centred mount and the wheel dissolves
    // from one to the next instead of laying them side by side.
    // Optional insert frames (漫画插帧) flick past like a flip-book between two stages;
    // they come from the art team and are skipped when reduce-motion is on.
    public sealed class CenteredComparison : MonoBehaviour {
        public int Stage { get; private set; }
        public int Count => images.Length;
        public bool Busy { get; private set; }
        public bool Completed => !Busy && Stage >= Count - 1;
        public bool AtStart => !Busy && Stage == 0;
        public int Transitions { get; private set; }

        // Tuning, seconds.
        public float DissolveSeconds = .78f;
        public float InsertHold = .11f;

        RawImage[] images;
        CanvasGroup[] opacity;
        Texture2D[][] inserts;
        RawImage insert;
        CanvasGroup insertOpacity;
        RectTransform mount;
        Image[] dots;
        Vector2 area;

        static readonly Color Edge = GameArt.Hex("B49F90");
        static readonly Color Mount = GameArt.Hex("FFFDF8");
        static readonly Color DotOn = GameArt.Hex("6A4960");
        static readonly Color DotOff = new Color(.42f, .35f, .33f, .22f);

        // inserts[i] (optional) plays between stage i and i + 1.
        public void Build(RectTransform parent, Vector2 size, Texture2D[] stages, Texture2D[][] insertFrames = null) {
            area = size;
            inserts = insertFrames;
            Vector2 largest = Vector2.zero;
            foreach (var t in stages) largest = Vector2.Max(largest, Fit(t, size - Vector2.one * 16));
            mount = GameArt.Rect("Centred comparison mount", parent, new Vector2(0, 18), largest + Vector2.one * 16);
            Paint("Paper shadow", mount, new Vector2(4, -6), mount.sizeDelta, new Color(.26f, .18f, .15f, .10f));
            Paint("Ink frame", mount, Vector2.zero, mount.sizeDelta, Edge);
            Paint("Paper mount", mount, Vector2.zero, mount.sizeDelta - Vector2.one * 3, Mount);
            images = new RawImage[stages.Length];
            opacity = new CanvasGroup[stages.Length];
            for (int i = 0; i < stages.Length; i++) {
                var rt = GameArt.Rect("Comparison image " + i, mount, Vector2.zero, Fit(stages[i], largest));
                images[i] = rt.gameObject.AddComponent<RawImage>();
                images[i].texture = stages[i];
                images[i].raycastTarget = false;
                opacity[i] = rt.gameObject.AddComponent<CanvasGroup>();
            }
            var ins = GameArt.Rect("Comic insert frame", mount, Vector2.zero, largest);
            insert = ins.gameObject.AddComponent<RawImage>();
            insert.raycastTarget = false;
            insertOpacity = ins.gameObject.AddComponent<CanvasGroup>();
            insertOpacity.alpha = 0;

            dots = new Image[stages.Length];
            float y = -mount.sizeDelta.y * .5f - 18;
            for (int i = 0; i < stages.Length; i++) {
                dots[i] = Paint("Stage dot " + i, mount, new Vector2((i - (stages.Length - 1) * .5f) * 22, y), new Vector2(9, 9), DotOff);
                dots[i].rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            }
            Snap(0);
        }

        // Returns true when the wheel step was used here (moved, or ignored mid-dissolve).
        public bool Step(int direction) {
            if (Busy) return true;
            int target = Stage + (direction > 0 ? 1 : -1);
            if (target < 0 || target >= Count) return false;
            StartCoroutine(Dissolve(Stage, target));
            return true;
        }

        public void Snap(int stage) {
            StopAllCoroutines();
            Busy = false;
            Stage = Mathf.Clamp(stage, 0, Count - 1);
            for (int i = 0; i < Count; i++) {
                opacity[i].alpha = i == Stage ? 1 : 0;
                images[i].rectTransform.localScale = Vector3.one;
            }
            insertOpacity.alpha = 0;
            mount.localScale = Vector3.one;
            Dots(Stage, Stage, 1);
        }

        IEnumerator Dissolve(int from, int to) {
            Busy = true;
            bool reduced = GameSettings.Data.reduceMotion;
            var frames = InsertsBetween(from, to);
            // Flip-book cut: the inserts sit on top with hard cuts, the old image fades away under them.
            if (!reduced && frames != null && frames.Length > 0) {
                insertOpacity.alpha = 1;
                for (int f = 0; f < frames.Length; f++) {
                    var source = to > from ? frames[f] : frames[frames.Length - 1 - f];
                    insert.texture = source;
                    insert.rectTransform.sizeDelta = Fit(source, mount.sizeDelta - Vector2.one * 16);
                    opacity[from].alpha = 1 - (f + 1f) / frames.Length;
                    yield return ChapterPause.Wait(InsertHold);
                }
                opacity[from].alpha = 0;
            }
            float duration = GameSettings.Duration(DissolveSeconds);
            float startInsert = insertOpacity.alpha, startFrom = opacity[from].alpha;
            float age = 0;
            while (age < duration) {
                age = Mathf.Min(duration, age + Mathf.Min(ChapterPause.Delta, 1f / 30));
                float t = age / duration;
                // Overlapping dissolve: the new face arrives before the old one has fully left.
                float arrive = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .82f, t));
                float leave = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, 1f, t));
                opacity[to].alpha = arrive;
                opacity[from].alpha = startFrom * (1 - leave);
                insertOpacity.alpha = startInsert * (1 - arrive);
                if (!reduced) {
                    images[to].rectTransform.localScale = Vector3.one * Mathf.Lerp(1.025f, 1, Quintic(t));
                    images[from].rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .992f, Quintic(t));
                    mount.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .012f);
                }
                Dots(from, to, t);
                yield return null;
            }
            Transitions++;
            Snap(to);
        }

        Texture2D[] InsertsBetween(int from, int to) {
            if (inserts == null) return null;
            int slot = Mathf.Min(from, to);
            return slot < inserts.Length ? inserts[slot] : null;
        }

        void Dots(int from, int to, float t) {
            for (int i = 0; i < dots.Length; i++) {
                float on = i == to ? t : i == from ? 1 - t : 0;
                dots[i].color = Color.Lerp(DotOff, DotOn, on);
                dots[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 1.35f, on);
            }
        }

        static Vector2 Fit(Texture t, Vector2 bounds) {
            if (t == null) return bounds;
            float s = Mathf.Min(bounds.x / t.width, bounds.y / t.height);
            return new Vector2(t.width * s, t.height * s);
        }

        static float Quintic(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }

        static Image Paint(string name, Transform parent, Vector2 position, Vector2 size, Color color) {
            var image = GameArt.Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}

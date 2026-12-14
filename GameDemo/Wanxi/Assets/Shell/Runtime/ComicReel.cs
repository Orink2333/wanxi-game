using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using Wanxi.ComicTemplate;

namespace Wanxi.Game {
    // Hand-directed comic reels. Where the comic template gives every memory the same slanted
    // panels, each reel here has its own camera language:
    //   Fish   – a goldfish tank: water rises over the two faces at the glass, bubbles keep rising,
    //            then the camera scrolls down past swimming fish to the full-bleed view of their backs.
    //   Dress  – a fitting room: the curtain opens on the shoes, the camera tilts up to the hem
    //            (which swings as it lands), then both panels slide away for an arched mirror
    //            playing her reply.
    //   Growth – a strip of film: each click moves one frame on, frames already passed fade grey and
    //            the paper cools; the strip creeps on while you read. The last frame (the lily sketch)
    //            fills the screen and dissolves into the same drawing on the gallery wall.
    // Input, pause, Auto and Skip behave like ComicCutscenePlayer, so ComicPreview and the
    // six-chapter test treat both the same way through IComicSequence.
    public sealed class ComicReel : MonoBehaviour, IComicSequence {
        public enum Kind { Fish, Dress, Growth }

        public bool Auto { get; set; }
        public float Speed { get; set; } = 1;
        public bool IsFinished { get; private set; }
        public bool WaitingForInput { get; private set; }
        public int Beat { get; private set; }
        public Kind Reel { get; private set; }

        static readonly Vector2 Page = new Vector2(1600, 900);
        const string Art = "ComicPreview/";
        static readonly Color Backdrop = new Color32(248, 239, 227, 255);
        static readonly Color Ink = new Color32(90, 71, 65, 255);

        Action onFinished;
        RectTransform root, world;
        Image fade, hitArea;
        Text hint, autoLabel;
        bool advance, hurry;
        float clock, shake;
        Action<float> tick;
        readonly List<VideoPlayer> videos = new List<VideoPlayer>();
        readonly List<RenderTexture> movies = new List<RenderTexture>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        public static ComicReel Play(Kind kind, Action onFinished = null) {
            var go = new GameObject("Comic reel " + kind);
            var reel = go.AddComponent<ComicReel>();
            reel.Reel = kind;
            reel.onFinished = onFinished;
            return reel;
        }

        public void Skip() {
            if (IsFinished) return;
            StopAllCoroutines();
            Finish();
        }

        public void RequestAdvance() {
            if (IsFinished || ChapterPause.IsPaused) return;
            if (WaitingForInput) advance = true; else hurry = true;
        }

        // ---------- tiny tween engine: named values, eased towards targets ----------

        readonly Dictionary<string, float> values = new Dictionary<string, float>();
        sealed class Tween { public string Key; public float From, To, Seconds, Delay, Elapsed; public Func<float, float> Ease; public bool Started; }
        readonly List<Tween> tweens = new List<Tween>();

        float this[string key] {
            get => values.TryGetValue(key, out var v) ? v : 0;
            set => values[key] = value;
        }

        void To(string key, float target, float seconds, Func<float, float> ease = null, float delay = 0) {
            tweens.RemoveAll(t => t.Key == key);
            tweens.Add(new Tween { Key = key, To = target, Seconds = Mathf.Max(.001f, seconds), Delay = delay, Ease = ease ?? (Func<float, float>)EaseInOut });
        }

        void StepTweens(float dt) {
            for (int i = tweens.Count - 1; i >= 0; i--) {
                var t = tweens[i];
                t.Elapsed += dt;
                if (t.Elapsed < t.Delay) continue;
                if (!t.Started) { t.Started = true; t.From = this[t.Key]; }
                float k = Mathf.Clamp01((t.Elapsed - t.Delay) / t.Seconds);
                this[t.Key] = Mathf.LerpUnclamped(t.From, t.To, t.Ease(k));
                if (k >= 1) tweens.RemoveAt(i);
            }
        }

        float Rate => Speed * (hurry ? 3.5f : 1);

        IEnumerator Wait(float seconds) {
            float t = 0;
            while (t < seconds) { t += ChapterPause.Delta * Rate; yield return null; }
        }

        IEnumerator Click() {
            hurry = false;
            advance = false;
            WaitingForInput = true;
            float held = 0;
            while (!advance && !(Auto && held >= 2.2f / Mathf.Max(.1f, Speed))) { held += ChapterPause.Delta; yield return null; }
            WaitingForInput = false;
            advance = false;
            Beat++;
        }

        // ---------- lifetime ----------

        IEnumerator Start() {
            BuildStage();
            IEnumerator run;
            switch (Reel) {
                case Kind.Fish: run = Fish(); break;
                case Kind.Dress: run = Dress(); break;
                default: run = Growth(); break;
            }
            yield return run;
            float f = 0;
            while (f < 1) { f = Mathf.Min(1, f + ChapterPause.Delta / .6f); fade.color = WithAlpha(Backdrop, f); yield return null; }
            Finish();
        }

        void Update() {
            if (root == null || world == null || IsFinished) return;
            ReadInput();
            float dt = ChapterPause.Delta;
            clock += dt;
            StepTweens(dt * Rate);
            shake *= Mathf.Exp(-dt * 9);
            tick?.Invoke(dt);
            float z = Mathf.Max(.01f, this["cz"]);
            var jolt = new Vector2(Mathf.PerlinNoise(clock * 41, 1.3f) - .5f, Mathf.PerlinNoise(3.7f, clock * 37) - .5f) * 2 * shake;
            world.localScale = Vector3.one * z;
            world.anchoredPosition = -new Vector2(this["cx"], this["cy"]) * z + jolt;

            hint.enabled = WaitingForInput;
            if (WaitingForInput) {
                var c = hint.color;
                c.a = .45f + .4f * Mathf.Sin(Time.unscaledTime * 4f);
                hint.color = c;
                hint.rectTransform.anchoredPosition = new Vector2(-46 + 5 * Mathf.Sin(Time.unscaledTime * 4f), 40);
            }
        }

        void ReadInput() {
            if (ChapterPause.IsPaused) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow) || Input.mouseScrollDelta.y < -.05f)
                RequestAdvance();
            if (Input.GetKeyDown(KeyCode.A)) { Auto = !Auto; RefreshAuto(); }
        }

        void Finish() {
            if (IsFinished) return;
            IsFinished = true;
            WaitingForInput = false;
            onFinished?.Invoke();
            Destroy(gameObject);
        }

        void OnDestroy() {
            foreach (var v in videos) if (v != null) v.Stop();
            foreach (var rt in movies) if (rt != null) { rt.Release(); Destroy(rt); }
            movies.Clear();
            foreach (var o in owned) if (o != null) Destroy(o);
        }

        void BuildStage() {
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Comic input", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = new GameObject("Comic reel canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Page;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = (RectTransform)canvasGo.transform;
            this["cz"] = 1;
        }

        // Called by each reel once its own backdrop and world are in place, so these sit on top.
        void BuildControls() {
            hitArea = Img("Advance area", root, Vector2.zero, Page, Color.clear);
            Stretch(hitArea.rectTransform);
            var hitButton = hitArea.gameObject.AddComponent<Button>();
            hitButton.transition = Selectable.Transition.None;
            hitButton.onClick.AddListener(RequestAdvance);
            hitArea.raycastTarget = true;

            hint = NewText("Next arrow", root, "▶", 26, new Vector2(-46, 40), new Vector2(1, 0));
            hint.color = new Color(Ink.r, Ink.g, Ink.b, .85f);
            hint.raycastTarget = false;
            autoLabel = CornerButton("Auto", new Vector2(-170, -38), () => { Auto = !Auto; RefreshAuto(); });
            CornerButton("Skip ›", new Vector2(-70, -38), Skip);
            RefreshAuto();

            fade = Img("End fade", root, Vector2.zero, Page, WithAlpha(Backdrop, 0));
            Stretch(fade.rectTransform);
            fade.raycastTarget = false;
        }

        RectTransform NewWorld() {
            world = Box("Camera rig", root, Vector2.zero, Page);
            return world;
        }

        // =====================================================================
        // Chapter 4 · watching the fish — the tank and the long scroll down
        // =====================================================================

        IEnumerator Fish() {
            GameSfx.Bed(this, "aquarium_bubbles", .16f, () => !IsFinished);
            var light = Gradient(GameArt.Hex("D3E2DF"), GameArt.Hex("EEF4F2"));
            owned.Add(light);
            var sky = Raw("Water light", root, Vector2.zero, Page, light);
            Stretch(sky.rectTransform);
            var w = NewWorld();
            var panel = new Vector2(1100, 619);

            var shadow = Img("Tank shadow", w, new Vector2(0, -12), panel + new Vector2(44, 44), new Color(.16f, .27f, .27f, .16f), Rounded, .8f);
            var rim = Img("Tank rim", w, Vector2.zero, panel + new Vector2(54, 54), GameArt.Hex("86ABA6"), Rounded, .75f);
            var glass = Img("Tank glass", w, Vector2.zero, panel + new Vector2(44, 44), new Color(.80f, .89f, .88f, .97f), Rounded, .8f);

            // The water rises over the faces: a soft-edged mask growing up from the bottom of the panel.
            var water = Box("Water", w, new Vector2(0, -panel.y / 2), new Vector2(panel.x, 0));
            water.pivot = new Vector2(.5f, 0);
            var waterMask = water.gameObject.AddComponent<RectMask2D>();
            waterMask.softness = new Vector2Int(0, 26);
            var faces = Raw("12 faces at the glass", water, new Vector2(0, panel.y / 2), panel, Load("12"));
            faces.rectTransform.anchorMin = faces.rectTransform.anchorMax = new Vector2(.5f, 0);
            var caustics = new List<Image>();
            for (int i = 0; i < 6; i++) {
                var c = Img("Caustic " + i, faces.rectTransform, Vector2.zero, new Vector2(360, 360), new Color(1, 1, 1, .15f), Soft);
                caustics.Add(c);
            }
            var surface = Img("Water surface", water, new Vector2(0, -4), new Vector2(panel.x, 6), new Color(1, 1, 1, 0));
            surface.rectTransform.anchorMin = surface.rectTransform.anchorMax = new Vector2(.5f, 1);

            var shine = Box("Glass reflections", w, Vector2.zero, panel);
            shine.gameObject.AddComponent<RectMask2D>();
            foreach (var (offset, width) in new[] { (120f, 70f), (230f, 24f) }) {
                var s = Img("Reflection", shine, new Vector2(-panel.x / 2 + offset + width / 2 - 130, 0), new Vector2(width, 760), new Color(1, 1, 1, .16f));
                s.rectTransform.localEulerAngles = new Vector3(0, 0, -22.8f);
            }

            // Full-bleed view of their backs, one long scroll below the tank.
            var backs = Raw("13 their backs", w, new Vector2(0, -830), Page, Load("13"));

            var fishes = new List<(Image img, float x, float y, float s, float v, float ph)>();
            for (int i = 0; i < 4; i++) {
                var f = Img("Goldfish " + i, w, Vector2.zero, new Vector2(90, 46), Color.white, Fishie);
                fishes.Add((f, -700 + i * 430, -355 + (i % 2 == 1 ? 8 : -10), .8f + (i % 3) * .2f, (i % 2 == 1 ? -1 : 1) * (45 + i * 12), i * 2f));
            }

            var bubbles = new List<(Image img, float x, float y, float r, float v, float ph)>();
            var pool = new Stack<Image>();
            Image Bubble() {
                var b = pool.Count > 0 ? pool.Pop() : Img("Bubble", w, Vector2.zero, Vector2.one * 10, new Color(1, 1, 1, .85f), Ring);
                b.enabled = true;
                return b;
            }
            void Spawn(float y) => bubbles.Add((Bubble(), UnityEngine.Random.Range(-560f, 560f), y, UnityEngine.Random.Range(3f, 12f), UnityEngine.Random.Range(70f, 160f), UnityEngine.Random.Range(0f, 6f)));
            float spawn = 0;

            BuildControls();
            this["cz"] = 1.2f; this["z13"] = 1.12f;

            tick = dt => {
                float wl = this["wl"];
                water.sizeDelta = new Vector2(panel.x, (panel.y + 40) * wl);
                surface.color = new Color(1, 1, 1, .55f * Mathf.Clamp01((1 - wl) * 6));
                Cover(faces, panel, 1.04f + .02f * Mathf.Sin(clock * .7f), new Vector2(.5f, .5f));
                for (int i = 0; i < caustics.Count; i++) {
                    float u = Mathf.Repeat(i * .19f + clock * .025f * (i % 2 == 1 ? 1 : -1.3f), 1);
                    float y = .2f + .6f * Mathf.Repeat(i * .37f, 1);
                    caustics[i].rectTransform.anchoredPosition = new Vector2((u - .5f) * panel.x, (.5f - y) * panel.y + Mathf.Sin(clock * .9f + i) * 30);
                }
                Cover(backs, Page, this["z13"], new Vector2(.5f, .4f));

                for (int i = 0; i < fishes.Count; i++) {
                    var f = fishes[i];
                    f.x += f.v * dt; f.ph += dt * 9;
                    if (f.x > 950) f.x = -950; else if (f.x < -950) f.x = 950;
                    fishes[i] = f;
                    f.img.rectTransform.anchoredPosition = new Vector2(f.x, f.y);
                    f.img.rectTransform.localScale = new Vector3(f.s * Mathf.Sign(f.v), f.s, 1);
                    f.img.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(f.ph) * 5);
                }

                float z = this["cz"], camY = this["cy"];
                spawn += dt;
                float every = camY < -500 ? .45f : .13f;
                while (spawn > every) { spawn -= every; Spawn(camY - 520 / z); }
                for (int i = bubbles.Count - 1; i >= 0; i--) {
                    var b = bubbles[i];
                    b.y += b.v * dt; b.ph += dt * 3;
                    if (b.y > camY + 560 / z) { b.img.enabled = false; pool.Push(b.img); bubbles.RemoveAt(i); continue; }
                    bubbles[i] = b;
                    b.img.rectTransform.anchoredPosition = new Vector2(b.x + Mathf.Sin(b.ph) * 6, b.y);
                    b.img.rectTransform.sizeDelta = Vector2.one * b.r * 2;
                }
            };

            To("wl", 1, 1.6f, EaseOut, .15f);
            for (int i = 0; i < 16; i++) Spawn(-panel.y / 2 - UnityEngine.Random.Range(0f, 120f));
            To("cz", 1.25f, 7, Linear, 1.7f);
            yield return Wait(1.7f);
            yield return Click();
            // Scroll on down the page to the big view of their backs.
            To("cy", -830, 2.0f); To("cz", 1, 2.0f); To("z13", 1, 4.2f, EaseOut, .5f);
            yield return Wait(2.0f);
            To("cz", 1.035f, 8, Linear);
            yield return Click();
        }

        // =====================================================================
        // Chapter 4 · trying on the dress — curtain, tilt up, mirror
        // =====================================================================

        IEnumerator Dress() {
            var paper = Img("Fitting room", root, Vector2.zero, Page, GameArt.Hex("F6E7E3"));
            Stretch(paper.rectTransform);
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 4; i++) {
                    var stripe = Img("Curtain fold", root, Vector2.zero, new Vector2(26, Page.y), i % 2 == 1 ? new Color(.86f, .67f, .65f, .32f) : new Color(.94f, .82f, .80f, .5f));
                    var rt = stripe.rectTransform;
                    rt.anchorMin = new Vector2(side, 0); rt.anchorMax = new Vector2(side, 1); rt.sizeDelta = new Vector2(26, 0);
                    rt.anchoredPosition = new Vector2(side == 0 ? 13 + i * 26 : -13 - (3 - i) * 26, 0);
                }
            var w = NewWorld();
            var size = new Vector2(840, 473);
            var strip = Box("Shoes and hem", w, Vector2.zero, Page);
            var stripGroup = strip.gameObject.AddComponent<CanvasGroup>();

            // Shoes behind the fitting-room curtain.
            var shoesAt = new Vector2(0, -276.5f);
            Img("Shadow", strip, shoesAt + new Vector2(0, -10), size + new Vector2(6, 6), new Color(.31f, .2f, .18f, .2f));
            Img("Ink", strip, shoesAt, size + new Vector2(6, 6), Ink);
            var shoes = Raw("20 shoes", strip, shoesAt, size, Load("20"));
            Cover(shoes, size, 1.05f, new Vector2(.5f, .6f));
            var curtains = new RectTransform[2];
            var folds = new List<(RectTransform rt, int f)>();
            for (int s = 0; s < 2; s++) {
                var c = Img(s == 0 ? "Curtain left" : "Curtain right", shoes.rectTransform, Vector2.zero, new Vector2(size.x / 2, 0), GameArt.Hex("E8C4BE")).rectTransform;
                c.anchorMin = new Vector2(s, 0); c.anchorMax = new Vector2(s, 1); c.pivot = new Vector2(s, .5f);
                curtains[s] = c;
                for (int f = 0; f < 8; f++) {
                    var fold = Img("Fold", c, Vector2.zero, new Vector2(8, 0), new Color(.63f, .39f, .39f, .14f)).rectTransform;
                    fold.anchorMin = new Vector2((f + .5f) / 8, 0); fold.anchorMax = new Vector2((f + .5f) / 8, 1);
                    folds.Add((fold, f));
                }
            }
            var rod = Img("Curtain rod", shoes.rectTransform, new Vector2(0, -5), new Vector2(0, 10), GameArt.Hex("B8936B")).rectTransform;
            rod.anchorMin = new Vector2(0, 1); rod.anchorMax = new Vector2(1, 1);

            // The hem drops in from the top edge and swings on a pin at its top centre.
            var hemPin = Box("Hem pin", strip, new Vector2(0, 253.5f + size.y / 2), Vector2.zero);
            var hemShadow = Img("Shadow", hemPin, new Vector2(0, -7), size, new Color(.31f, .2f, .18f, .2f));
            var hemInk = Img("Ink", hemPin, new Vector2(0, 3), size, Ink);
            var hem = Raw("21 hem", hemPin, Vector2.zero, size, Load("21"));
            foreach (var g in new Graphic[] { hemShadow, hemInk, hem }) g.rectTransform.pivot = new Vector2(.5f, 1);
            var hemUv = CoverUv(hem.texture, size, 1.04f, new Vector2(.5f, .4f));

            // The arched mirror with her reply playing inside.
            var mirror = Box("Mirror", w, new Vector2(0, -30), Page);
            var mirrorGroup = mirror.gameObject.AddComponent<CanvasGroup>();
            Img("Floor shadow", mirror, new Vector2(0, -362), new Vector2(980, 60), new Color(.47f, .31f, .27f, .16f), Soft);
            var glassMask = Raw("Mirror glass", mirror, new Vector2(0, 20), new Vector2(1080, 740), ArchMask);
            glassMask.color = Color.white;
            glassMask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            // Hold the first frame of DressMove until playback starts. Still 22 already shows the reaction bubble.
            var reply = Raw("22 her reply", glassMask.rectTransform, Vector2.zero, new Vector2(1040, 700), Load("DressOpening"));
            Cover(reply, new Vector2(1040, 700), 1, new Vector2(.5f, .5f));
            var glint = Img("Glint", glassMask.rectTransform, Vector2.zero, new Vector2(150, 900), new Color(1, 1, 1, .38f));
            glint.rectTransform.localEulerAngles = new Vector3(0, 0, -21.5f);
            Raw("Mirror frame", mirror, new Vector2(0, 20), new Vector2(1080, 740), ArchFrame).raycastTarget = false;
            var stars = new List<(Image img, float r, float t)>();
            foreach (var (x, y, r, t) in new[] { (-560f, 260f, 26f, 0f), (560f, 170f, 20f, 1.7f), (-575f, -160f, 16f, 3.1f), (585f, -230f, 24f, 4.4f), (-220f, 420f, 18f, 2.2f), (260f, 415f, 14f, 5.3f) })
                stars.Add((Img("Sparkle", mirror, new Vector2(x, y), Vector2.zero, GameArt.Hex("E2B25A"), Star), r, t));

            BuildControls();
            this["cy"] = shoesAt.y; this["cz"] = 1.55f; this["glint"] = -1;

            tick = dt => {
                float cur = this["cur"], cw = Mathf.Lerp(size.x / 2, 38, cur);
                foreach (var c in curtains) c.sizeDelta = new Vector2(cw, 0);
                foreach (var (rt, f) in folds) rt.anchoredPosition = new Vector2(Mathf.Sin(clock * 1.3f + f) * 2 * (1 - cur), 0);

                float e = EaseOut(this["rev21"]);
                hem.enabled = hemInk.enabled = hemShadow.enabled = e > 0;
                hem.rectTransform.sizeDelta = new Vector2(size.x, size.y * e);
                hemInk.rectTransform.sizeDelta = new Vector2(size.x + 6, size.y * e + 6);
                hemShadow.rectTransform.sizeDelta = new Vector2(size.x + 6, size.y * e + 6);
                hem.uvRect = new Rect(hemUv.x, hemUv.y + hemUv.height * (1 - e), hemUv.width, hemUv.height * e);
                float sw = this["swing"] * 1.8f;
                hemPin.localEulerAngles = new Vector3(0, 0, sw > 0 ? 4.5f * Mathf.Exp(-3.2f * sw) * Mathf.Sin(sw * 10) : 0);

                float o = this["out"];
                strip.anchoredPosition = new Vector2(-1700 * o, 0);
                stripGroup.alpha = 1 - o;
                strip.gameObject.SetActive(o < 1);

                float m = this["mirror"];
                mirror.gameObject.SetActive(m > 0);
                mirrorGroup.alpha = Mathf.Clamp01(m * 1.6f);
                mirror.localScale = Vector3.one * Mathf.LerpUnclamped(.86f, 1, BackOut(m));
                float g = this["glint"];
                glint.enabled = g > 0 && g < 1;
                glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-1000, 1000, g) - 75, 0);
                foreach (var (img, r, t) in stars) img.rectTransform.sizeDelta = Vector2.one * 2 * r * this["stars"] * (.6f + .4f * Mathf.Sin(clock * 5 + t));
            };

            yield return Wait(.3f);
            To("cur", 1, 1.4f);
            yield return Wait(1.4f);
            To("cz", 1.61f, 6, Linear);
            yield return Click();
            // Tilt up from the shoes to the hem.
            To("cy", 253.5f, 1.3f); To("cz", 1.58f, 1.3f);
            GameSfx.Play("dress_rustle", .27f);
            To("rev21", 1, .9f, Linear, .35f); To("swing", 1, 1.8f, Linear, .35f);
            yield return Wait(1.3f);
            To("cz", 1.63f, 6, Linear);
            yield return Click();
            // Both panels together, then away for the mirror.
            To("cy", -8, .9f); To("cz", .86f, .9f);
            yield return Wait(1.05f);
            To("out", 1, .7f, EaseIn);
            To("mirror", 1, .85f, EaseOut, .45f);
            To("cx", 0, 1.1f, EaseInOut, .3f); To("cy", 0, 1.1f, EaseInOut, .3f); To("cz", 1, 1.1f, EaseInOut, .3f);
            yield return Wait(1.0f);
            StartVideo(reply, "DressMove");
            this["glint"] = 0;
            To("glint", 1, 1.1f, EaseInOut, .2f);
            To("stars", 1, .5f, BackOut, .3f);
            To("cz", 1.04f, 7, Linear, 1.1f);
            yield return Wait(1.0f);
            yield return Click();
        }

        // =====================================================================
        // Chapter 6 · growing apart — the strip of film
        // =====================================================================

        IEnumerator Growth() {
            var paper = Img("Paper", root, Vector2.zero, Page, GameArt.Hex("EFE6DC"));
            Stretch(paper.rectTransform);
            var w = NewWorld();
            var warm = GameArt.Hex("EFE6DC"); var cool = GameArt.Hex("DFE0E2");
            Color filmWarm = GameArt.Hex("3D3431"), filmCool = GameArt.Hex("34333A"), passed = GameArt.Hex("6A4960"), ahead = GameArt.Hex("CFC6BD");
            var band = Img("Film", w, Vector2.zero, new Vector2(4800, 564), GameArt.Hex("3D3431"));
            var holes = new List<(Image img, int i, float y)>();
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 90; i++)
                    holes.Add((Img("Sprocket", w, Vector2.zero, new Vector2(30, 20), warm, Rounded, 6), i, row == 0 ? 252 : -252));

            var size = new Vector2(760, 428);
            const float spacing = 840;
            string[] ids = { "28", "29", "30", "31", "32" };
            var frames = new List<(RawImage art, Image wash, float age, float lit)>();
            for (int i = 0; i < ids.Length; i++) {
                var art = Raw(ids[i], w, Vector2.zero, size, Load(ids[i]));
                var wash = Img("Faded", art.rectTransform, Vector2.zero, size, new Color(.9f, .89f, .886f, 0));
                frames.Add((art, wash, 0, i == 0 ? 1 : 0));
            }

            Img("Timeline", w, new Vector2(0, -340), new Vector2(1120, 3), new Color(.35f, .28f, .25f, .45f));
            var dots = new List<Image>();
            for (int i = 0; i < 5; i++) dots.Add(Img("Year", w, new Vector2(-560 + i * 280, -340), new Vector2(18, 18), Color.white, Disc));
            var marker = Img("Now", w, new Vector2(-560, -340), new Vector2(32, 32), passed, Ring);

            BuildControls();
            this["off"] = -1500; this["galZ"] = 1;
            int current = 0;
            bool gallery = false;

            tick = dt => {
                if (WaitingForInput && !gallery) this["creep"] += 9 * dt;  // time keeps moving while you read
                float o = this["off"] + this["creep"], c = this["cool"];
                var tone = Color.Lerp(warm, cool, c);
                paper.color = tone;
                band.color = Color.Lerp(filmWarm, filmCool, c);
                float shift = Mathf.Repeat(o, 56);
                foreach (var (img, i, y) in holes) { img.color = tone; img.rectTransform.anchoredPosition = new Vector2(-2400 - shift + i * 56 + 15, y); }
                for (int i = 0; i < frames.Count; i++) {
                    var f = frames[i];
                    bool now = i == current;
                    f.lit = Mathf.MoveTowards(f.lit, now ? 1 : 0, dt / .35f);
                    f.age = now ? f.age + dt : 0;
                    frames[i] = f;
                    f.art.rectTransform.anchoredPosition = new Vector2(i * spacing - o, 0);
                    float grey = Mathf.Lerp(.82f, 1, f.lit);
                    f.art.color = new Color(grey, grey, grey * 1.02f, 1);
                    f.wash.color = new Color(.9f, .89f, .886f, .36f * (1 - f.lit));
                    // Gentle push on the frame you are reading; the sketches themselves stay still.
                    float push = i == 4 && gallery ? this["galZ"] : 1 + .05f * (1 - Mathf.Exp(-f.age / 6));
                    Cover(f.art, size, push, new Vector2(.5f, .5f));
                }
                float progress = Mathf.Clamp01(o / (4 * spacing));
                for (int i = 0; i < dots.Count; i++) dots[i].color = i / 4f <= progress + .001f ? passed : ahead;
                marker.rectTransform.anchoredPosition = new Vector2(-560 + 1120 * progress, -340);
            };

            To("off", 0, 1.5f, EaseOut);
            yield return Wait(1.5f);
            for (int i = 1; i < ids.Length; i++) {
                yield return Click();
                this["off"] += this["creep"]; this["creep"] = 0;
                current = i;
                if (i == 1) GameSfx.Bed(this, "office_keyboard", .23f, () => current == 1, false);
                To("off", i * spacing, 1.15f); To("cool", i / 4f, 1.15f);
                yield return Wait(1.15f);
            }
            yield return Click();
            // The lily sketch fills the screen, then dissolves into the same drawing on the gallery wall.
            this["off"] += this["creep"]; this["creep"] = 0;
            To("off", 4 * spacing, .5f); To("cz", 2.11f, 1.5f);
            yield return Wait(1.5f);
            gallery = true;
            GameSfx.Bed(this, "gallery_ambience", .14f, () => !IsFinished);
            StartVideo(frames[4].art, "GalleryMove");
            To("galZ", 1.06f, 9, Linear, 4.6f);
            yield return Wait(4.6f);
            yield return Click();
        }

        // ---------- video ----------

        void StartVideo(RawImage target, string clipName) {
            var clip = Resources.Load<VideoClip>(Art + clipName);
            if (clip == null) { Debug.LogError("Missing comic video: " + clipName); return; }
            var player = target.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.timeUpdateMode = VideoTimeUpdateMode.GameTime;
            var movie = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Comic reel video" };
            player.targetTexture = movie;
            player.sendFrameReadyEvents = true;
            player.frameReady += (source, frame) => {
                if (target != null) target.texture = movie;
                source.sendFrameReadyEvents = false;
            };
            player.prepareCompleted += source => source.Play();
            player.Prepare();
            videos.Add(player);
            movies.Add(movie);
        }

        // ---------- UI helpers ----------

        static Texture2D Load(string id) {
            var t = Resources.Load<Texture2D>(Art + id);
            if (t == null) Debug.LogError("Missing comic art: " + id);
            return t;
        }

        static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size) => GameArt.Rect(name, parent, position, size);

        static Image Img(string name, Transform parent, Vector2 position, Vector2 size, Color color, Sprite sprite = null, float pixelsPerUnit = 1) {
            var image = Box(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null) {
                image.sprite = sprite;
                if (sprite.border != Vector4.zero) { image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = pixelsPerUnit; }
            }
            return image;
        }

        static RawImage Raw(string name, Transform parent, Vector2 position, Vector2 size, Texture texture) {
            var image = Box(name, parent, position, size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        // Crop a picture to fill a box, like CSS object-fit: cover. focus.y counts from the top.
        static Rect CoverUv(Texture t, Vector2 box, float zoom, Vector2 focus) {
            if (t == null) return new Rect(0, 0, 1, 1);
            float k = Mathf.Max(box.x / t.width, box.y / t.height) * zoom;
            float uw = Mathf.Min(1, box.x / k / t.width), uh = Mathf.Min(1, box.y / k / t.height);
            return new Rect((1 - uw) * focus.x, (1 - uh) * (1 - focus.y), uw, uh);
        }

        static void Cover(RawImage image, Vector2 box, float zoom, Vector2 focus) => image.uvRect = CoverUv(image.texture, box, zoom, focus);

        Text CornerButton(string label, Vector2 position, Action action) {
            var rt = Box(label, root, position, new Vector2(92, 44));
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, .28f);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => action());
            var text = NewText(label + " label", rt, label, 20, Vector2.zero, new Vector2(.5f, .5f));
            text.rectTransform.sizeDelta = rt.sizeDelta;
            text.raycastTarget = false;
            return text;
        }

        void RefreshAuto() {
            if (autoLabel != null) autoLabel.color = Auto ? new Color(1, .86f, .55f) : new Color(1, 1, 1, .78f);
        }

        static Text NewText(string name, Transform parent, string value, int size, Vector2 position, Vector2 anchor) {
            var rt = Box(name, parent, position, new Vector2(120, 44));
            rt.anchorMin = rt.anchorMax = anchor;
            var text = rt.gameObject.AddComponent<Text>();
            text.font = GameArt.ChineseHand != null ? GameArt.ChineseHand : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1, 1, 1, .85f);
            return text;
        }

        static void Stretch(RectTransform rt) {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        static float Linear(float t) => t;
        static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
        static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
        static float EaseIn(float t) => t * t * t;
        static float BackOut(float t) { const float k = 1.7f; t -= 1; return 1 + (k + 1) * t * t * t + k * t * t; }

        // ---------- procedural shapes (built once, kept for the session) ----------

        static Sprite rounded, soft, disc, ring, star, fishie;
        static Texture2D archMask, archFrame;

        static Texture2D Make(int width, int height, Func<float, float, Color> shade, int samples = 2) {
            var t = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Comic reel shape", hideFlags = HideFlags.DontUnloadUnusedAsset };
            var pixels = new Color[width * height];
            float inv = 1f / (samples * samples);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                            sum += shade(x + (sx + .5f) / samples, y + (sy + .5f) / samples);
                    pixels[y * width + x] = sum * inv;
                }
            t.SetPixels(pixels);
            t.Apply(false, true);
            return t;
        }

        static Sprite ToSprite(Texture2D t, float border = 0) {
            var sprite = Sprite.Create(t, new UnityEngine.Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        static Color White(float a) => new Color(1, 1, 1, Mathf.Clamp01(a));

        static Sprite Rounded {
            get {
                if (rounded == null) rounded = ToSprite(Make(64, 64, (x, y) => {
                    float qx = Mathf.Max(Mathf.Abs(x - 32) - 8, 0), qy = Mathf.Max(Mathf.Abs(y - 32) - 8, 0);
                    return White(24 - Mathf.Sqrt(qx * qx + qy * qy));
                }, 1), 28);
                return rounded;
            }
        }

        static Sprite Soft {
            get {
                if (soft == null) soft = ToSprite(Make(64, 64, (x, y) => {
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) / 32);
                    return White((1 - d) * (1 - d));
                }, 1));
                return soft;
            }
        }

        static Sprite Disc {
            get {
                if (disc == null) disc = ToSprite(Make(64, 64, (x, y) => White(31 - Vector2.Distance(new Vector2(x, y), new Vector2(32, 32))), 1));
                return disc;
            }
        }

        static Sprite Ring {
            get {
                if (ring == null) ring = ToSprite(Make(64, 64, (x, y) => White(3.2f - Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) - 27.5f)), 1));
                return ring;
            }
        }

        static Sprite Star {
            get {
                if (star == null) {
                    var poly = new Vector2[8];
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, r = i % 2 == 1 ? 8.4f : 30; poly[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
                    star = ToSprite(Make(64, 64, (x, y) => Inside(poly, new Vector2(x - 32, y - 32)) ? Color.white : Color.clear));
                }
                return star;
            }
        }

        // A small goldfish facing right; orange body, tail and fin, dark eye.
        static Sprite Fishie {
            get {
                if (fishie == null) {
                    Color eye = new Color32(75, 58, 54, 255), skin = new Color32(240, 138, 93, 255);
                    var tailShape = new[] { new Vector2(-24, 0), new Vector2(-50, -15), new Vector2(-44, 0), new Vector2(-50, 15) };
                    var finShape = new[] { new Vector2(-4, -13), new Vector2(6, -24), new Vector2(12, -12) };
                    fishie = ToSprite(Make(128, 64, (px, py) => {
                        float x = -54 + px / 128f * 90, y = 18 - py / 64f * 46;   // fish units, y pointing down
                        var p = new Vector2(x, y);
                        if ((x - 17) * (x - 17) + (y + 3) * (y + 3) <= 2.8f * 2.8f) return eye;
                        bool body = (x / 30) * (x / 30) + (y / 15) * (y / 15) <= 1;
                        return body || Inside(tailShape, p) || Inside(finShape, p) ? skin : Color.clear;
                    }));
                }
                return fishie;
            }
        }

        // Arched mirror, in its own 1080 x 740 box: straight sides from y -330 to 230, elliptical top to 370.
        static bool InArch(float x, float y, float grow) =>
            (Mathf.Abs(x) <= 500 + grow && y >= -330 - grow && y <= 230) ||
            (y >= 230 && Mathf.Pow(x / (500 + grow), 2) + Mathf.Pow((y - 230) / (140 + grow), 2) <= 1);

        static Vector2 ArchPoint(float px, float py) => new Vector2(-540 + px * 2, -350 + py * 2);

        static Texture2D ArchMask {
            get {
                if (archMask == null) archMask = Make(540, 370, (px, py) => {
                    var p = ArchPoint(px, py);
                    return InArch(p.x, p.y, 0) ? Color.white : Color.clear;
                });
                return archMask;
            }
        }

        static Texture2D ArchFrame {
            get {
                if (archFrame == null) {
                    Color line = new Color32(142, 107, 82, 255), gold = new Color32(201, 164, 126, 255);
                    archFrame = Make(540, 370, (px, py) => {
                        var p = ArchPoint(px, py);
                        if (InArch(p.x, p.y, 1.5f) && !InArch(p.x, p.y, -1.5f)) return line;
                        if (InArch(p.x, p.y, 9) && !InArch(p.x, p.y, -9)) return gold;
                        return Color.clear;
                    });
                }
                return archFrame;
            }
        }

        static Texture2D Gradient(Color bottom, Color top) => Make(1, 64, (x, y) => Color.Lerp(bottom, top, y / 64f), 1);

        static bool Inside(Vector2[] poly, Vector2 p) {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}

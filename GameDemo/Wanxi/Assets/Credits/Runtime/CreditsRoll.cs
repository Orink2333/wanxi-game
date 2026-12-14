using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wanxi.Game;

namespace Wanxi.Credits {
    // Classic end-credits roll, in Chinese and English, timed to the ending song.
    //
    //   CreditsRoll.Play();                                  // reads Resources/Credits/credits.json
    //   CreditsRoll.Play(CreditsData.Load(), () => SceneManager.LoadScene("MainMenu"));
    //
    // The list scrolls up at a steady speed chosen so the closing card arrives centred exactly
    // `holdSeconds` before the song ends; game pictures drift up more slowly beside the names.
    // Fast-forward: the ▶▶ button (or F) toggles 4x speed; holding the mouse, Space, Enter or → speeds
    // up while held. Music plays independently at its normal pace.
    // Once the closing card is centred, a click returns.
    // The game's continuous score is faded out for the credits and restored afterwards.
    // Honours Wanxi.Game.ChapterPause (the settings notebook pauses scroll and song).
    public sealed class CreditsRoll : MonoBehaviour {
        public static CreditsRoll Play(CreditsData data = null, Action onFinished = null) {
            var go = new GameObject("End credits");
            var roll = go.AddComponent<CreditsRoll>();
            roll.data = data ?? CreditsData.Load();
            roll.onFinished = onFinished;
            return roll;
        }

        public event Action Finished;
        public float Speed { get; set; } = 1;          // tests run the roll faster
        public bool Muted { get; set; }
        public bool AtEnd { get; private set; }
        public bool SongOver { get; private set; }
        public bool IsFinished { get; private set; }
        public float ScrollSeconds { get; private set; }
        public float Elapsed { get; private set; }
        public float SongSeconds { get; private set; }
        public AudioClip Music { get; private set; }
        public CreditsData Data => data;
        public readonly List<RectTransform> Headings = new List<RectTransform>();
        // Screen-space height of the closing card's centre (0 = middle of the screen).
        public float ClosingY => roll == null ? float.NaN : roll.anchoredPosition.y + closingCentre;
        public float Top => halfHeight;
        public const float FastRate = 4f;
        // Toggled by the ▶▶ button or F; holding the mouse / Space / Enter / → also fast-forwards.
        public bool FastForward { get; set; }
        public bool IsFastForwarding => boost > 1.05f;
        // The music clock advances at normal speed and stops while the game is paused.
        public float SongClock { get; private set; }
        internal float MusicVolume => source != null ? source.volume : 0;
        public float SongTime => source != null && Music != null ? source.time : SongClock;

        static readonly Color Paper = new Color32(248, 239, 227, 255);
        static readonly Color Ink = new Color32(90, 71, 65, 255);
        static readonly Color Soft = new Color32(150, 130, 120, 255);
        static readonly Color Plum = new Color32(106, 73, 96, 255);
        static readonly Color[] AvatarTints = {
            new Color32(214, 169, 160, 255), new Color32(160, 190, 180, 255), new Color32(222, 196, 140, 255),
            new Color32(176, 160, 200, 255), new Color32(200, 170, 150, 255)
        };
        const float ArtDepth = .82f;   // pictures move at this fraction of the list's speed

        CreditsData data;
        Action onFinished;
        RectTransform canvasRect, roll, art;
        CanvasGroup artGroup, hintGroup, fastGroup;
        Image fastBack;
        Text fastLabel;
        Image fade;
        AudioSource source;
        float halfHeight, start, distance, closingCentre, boost = 1, scrollClock;
        bool finishRequested;

        public void RequestFinish() { if (AtEnd || SongOver) finishRequested = true; }

        // ---------- lifetime ----------

        IEnumerator Start() {
            GameSettings.Load();
            Build();
            StartMusic();
            ChapterPause.Changed += OnPause;
            yield return Run();
        }

        void OnDestroy() {
            ChapterPause.Changed -= OnPause;
            Wanxi.Demo.WanxiMusic.Duck = 1;
        }

        void OnPause(bool paused) {
            if (source == null) return;
            if (paused) source.Pause(); else source.UnPause();
        }

        void StartMusic() {
            Music = string.IsNullOrEmpty(data.music) ? null : Resources.Load<AudioClip>(data.music);
            if (Music == null && !string.IsNullOrEmpty(data.music)) Debug.LogWarning("Credits music not found: Resources/" + data.music);
            SongSeconds = Music != null ? Music.length : 90;
            ScrollSeconds = Mathf.Max(20, SongSeconds - data.startDelay - data.holdSeconds);
            Wanxi.Demo.WanxiMusic.Duck = 0;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            source.clip = Music;
            source.volume = GameSettings.Data.music * .72f;
            source.mute = Muted || GameSettings.Testing;
            if (Music != null) source.Play();
        }

        IEnumerator Run() {
            Place();
            // Only the visual scroll clock is multiplied during fast-forward.
            while (!AtEnd) {
                bool live = !ChapterPause.IsPaused;
                if (live && Input.GetKeyDown(KeyCode.F)) FastForward = !FastForward;
                bool fast = live && (FastForward || Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space) ||
                                     Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.RightArrow));
                boost = Mathf.MoveTowards(boost, fast ? FastRate : 1, ChapterPause.Delta * 12);
                scrollClock += ChapterPause.Delta * Speed * boost;
                Elapsed = Mathf.Clamp(scrollClock - data.startDelay, 0, ScrollSeconds);
                AtEnd = Elapsed >= ScrollSeconds;
                UpdateMusic();
                RefreshFastButton();
                Place();
                yield return null;
            }
            FastForward = false;
            boost = 1;
            fastGroup.alpha = 0;
            fastGroup.interactable = fastGroup.blocksRaycasts = false;
            // The closing card waits for the end of the song, or for a click.
            while (!finishRequested) {
                UpdateMusic();
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, 1, ChapterPause.Delta * 1.5f);
                if (!ChapterPause.IsPaused && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                    finishRequested = true;
                yield return null;
            }
            // Fade to the room colour while the song fades.
            float v0 = source.volume;
            for (float f = 0; f < 1; f += Time.unscaledDeltaTime / 1.2f) {
                fade.color = new Color(.118f, .098f, .094f, f);
                source.volume = v0 * (1 - f);
                yield return null;
            }
            source.Stop();
            Wanxi.Demo.WanxiMusic.Duck = 1;
            IsFinished = true;
            Finished?.Invoke();
            onFinished?.Invoke();
            Destroy(gameObject);
        }

        void UpdateMusic() {
            SongClock += ChapterPause.Delta;
            if (!ChapterPause.IsPaused)
                SongOver = Music != null ? !source.isPlaying : SongClock >= SongSeconds;
            source.volume = Mathf.MoveTowards(source.volume, GameSettings.Data.music * .72f, Time.unscaledDeltaTime * 1.2f);
        }

        void RefreshFastButton() {
            fastGroup.alpha = Mathf.MoveTowards(fastGroup.alpha, 1, Time.unscaledDeltaTime);
            bool on = FastForward || IsFastForwarding;
            fastBack.color = on ? new Color(Plum.r, Plum.g, Plum.b, .9f) : new Color(Ink.r, Ink.g, Ink.b, .12f);
            fastLabel.color = on ? Color.white : Ink;
            fastLabel.text = on ? "▶▶  快进中 ×4" : "▶▶  快进 · Fast-forward";
        }

        // Steady scroll with a short ease-in and a gentle stop on the closing card.
        static float Travel(float p) {
            const float a = .03f, b = .06f;
            float peak = 1 / (1 - a / 2 - b / 2);
            if (p < a) return peak * p * p / (2 * a);
            if (p < 1 - b) return peak * (a / 2 + (p - a));
            float q = 1 - p;
            return 1 - peak * q * q / (2 * b);
        }

        void Place() {
            float s = Travel(ScrollSeconds > 0 ? Mathf.Clamp01(Elapsed / ScrollSeconds) : 1);
            roll.anchoredPosition = new Vector2(0, start + distance * s);
            art.anchoredPosition = new Vector2(0, start + distance * s * ArtDepth);
            artGroup.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.955f, 1f, s));
        }

        // ---------- layout ----------

        void Build() {
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Credits input", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = new GameObject("Credits canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRect = (RectTransform)canvasGo.transform;
            // Expand keeps the whole 1600 x 900 visible, so taller screens show more height.
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            halfHeight = Screen.height / Mathf.Max(.01f, scale) / 2;

            var paper = Img("Paper", canvasRect, Vector2.zero, Vector2.zero, Paper);
            Stretch(paper.rectTransform);

            art = Box("Pictures", canvasRect, Vector2.zero, new Vector2(1600, 0));
            art.pivot = new Vector2(.5f, 1);
            artGroup = art.gameObject.AddComponent<CanvasGroup>();
            artGroup.blocksRaycasts = false;

            roll = Box("Names", canvasRect, Vector2.zero, new Vector2(1000, 0));
            roll.pivot = new Vector2(.5f, 1);
            Layout();

            // Names and pictures fade into the paper at the top and bottom edges.
            foreach (var top in new[] { true, false }) {
                var edge = Raw(top ? "Top fade" : "Bottom fade", canvasRect, Vector2.zero, Vector2.zero, EdgeFade);
                edge.color = Paper;
                var rt = edge.rectTransform;
                rt.anchorMin = new Vector2(0, top ? 1 : 0); rt.anchorMax = new Vector2(1, top ? 1 : 0);
                rt.sizeDelta = new Vector2(0, 150);
                rt.anchoredPosition = new Vector2(0, top ? -75 : 75);
                if (!top) rt.localScale = new Vector3(1, -1, 1);   // flipped about its centre: opaque at the bottom
            }

            start = -(halfHeight + 30);
            distance = -closingCentre - start;
            BuildArtwork();

            var hint = Label(canvasRect, "点击返回 · Click to return", 20, Soft, new Vector2(0, 50), 600);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 0);
            hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0;
            // ▶▶ fast-forward toggle, bottom right.
            var fastBox = Box("Fast-forward", canvasRect, new Vector2(-140, 48), new Vector2(236, 50));
            fastBox.anchorMin = fastBox.anchorMax = new Vector2(1, 0);
            fastBack = fastBox.gameObject.AddComponent<Image>();
            fastBack.color = new Color(Ink.r, Ink.g, Ink.b, .12f);
            var fastButton = fastBox.gameObject.AddComponent<Button>();
            fastButton.targetGraphic = fastBack;
            fastButton.transition = Selectable.Transition.None;
            fastButton.onClick.AddListener(() => FastForward = !FastForward);
            fastLabel = Label(fastBox, "▶▶  快进 · Fast-forward", 19, Ink, Vector2.zero, 236);
            fastGroup = fastBox.gameObject.AddComponent<CanvasGroup>();
            fastGroup.alpha = 0;

            fade = Img("Fade", canvasRect, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            Stretch(fade.rectTransform);
        }

        // Stacks everything top-down in the roll; returns the total height used.
        float Layout() {
            float y = 0;
            // Title
            var logo = string.IsNullOrEmpty(data.logo) ? null : Resources.Load<Texture2D>(data.logo);
            if (logo != null) {
                var size = Fit(logo.width, logo.height, new Vector2(560, 260));
                Raw("Logo", roll, new Vector2(0, y - size.y / 2), size, logo);
                y -= size.y + 30;
            } else {
                Label(roll, data.title.zh, 104, Ink, new Vector2(0, y - 60));
                Label(roll, data.title.en, 34, Soft, new Vector2(0, y - 140));
                y -= 180;
            }
            if (!string.IsNullOrEmpty(data.subtitle.zh) || !string.IsNullOrEmpty(data.subtitle.en)) {
                Label(roll, data.subtitle.zh, 24, Soft, new Vector2(0, y - 16));
                Label(roll, data.subtitle.en, 18, Soft, new Vector2(0, y - 46));
                y -= 64;
            }
            y -= 220;

            int tint = 0;
            foreach (var section in data.sections) {
                var heading = Label(roll, section.zh, 36, Plum, new Vector2(0, y - 22)).rectTransform;
                Headings.Add(heading);
                Label(roll, (section.en ?? "").ToUpperInvariant(), 19, Soft, new Vector2(0, y - 64));
                Img("Rule", roll, new Vector2(0, y - 92), new Vector2(46, 2), new Color(Soft.r, Soft.g, Soft.b, .6f));
                y -= 132;
                var people = section.people ?? new CreditPerson[0];
                if (section.avatars) {
                    // Up to three people side by side: picture, name, English name, role.
                    for (int i = 0; i < people.Length; i += 3) {
                        int n = Mathf.Min(3, people.Length - i);
                        bool roles = false;
                        for (int k = 0; k < n; k++) roles |= !string.IsNullOrEmpty(people[i + k].roleZh) || !string.IsNullOrEmpty(people[i + k].roleEn);
                        for (int k = 0; k < n; k++) {
                            float x = (k - (n - 1) / 2f) * 290;
                            Person(people[i + k], new Vector2(x, y), AvatarTints[tint++ % AvatarTints.Length]);
                        }
                        y -= roles ? 236 : 206;
                    }
                } else {
                    foreach (var p in people) {
                        Label(roll, p.zh, 26, Ink, new Vector2(0, y - 16));
                        if (!string.IsNullOrEmpty(p.en) && p.en != p.zh) { Label(roll, p.en, 18, Soft, new Vector2(0, y - 46)); y -= 72; }
                        else y -= 48;
                    }
                }
                y -= 120;
            }

            // Closing card: the title again and the closing line, stopping in the middle of the screen.
            y -= 260;
            float cardTop = y;
            if (logo != null) {
                var size = Fit(logo.width, logo.height, new Vector2(380, 180));
                Raw("Logo again", roll, new Vector2(0, y - size.y / 2), size, logo);
                y -= size.y + 40;
            } else {
                Label(roll, data.title.zh, 72, Ink, new Vector2(0, y - 42));
                Label(roll, data.title.en, 26, Soft, new Vector2(0, y - 100));
                y -= 150;
            }
            Label(roll, data.closing.zh, 34, Plum, new Vector2(0, y - 22));
            Label(roll, data.closing.en, 21, Soft, new Vector2(0, y - 62));
            y -= 84;
            var closingLogo = Resources.Load<Texture2D>("GameArt/logo");
            if (closingLogo != null) {
                // The hand-drawn mark occupies the centre of the original title artwork.
                var logoImage = Raw("Closing logo", roll, new Vector2(0, y - 110), new Vector2(320, 200), closingLogo);
                logoImage.uvRect = new Rect(.335f, .32f, .31f, .335f);
                y -= 235;
            }
            closingCentre = (cardTop + y) / 2;
            // The roll keeps zero height, so its centre (where children are anchored) is its top edge.
            return y;
        }

        void Person(CreditPerson p, Vector2 at, Color tint) {
            bool member = true;
            switch (p.zh) {
                case "孙瑞阳": tint = new Color32(111, 155, 201, 255); break;
                case "程子漠": tint = new Color32(232, 172, 121, 255); break;
                case "江婉孜": tint = new Color32(184, 159, 213, 255); break;
                default: member = false; break;
            }
            // Darken the member colours for legible text on the paper background.
            Color nameInk = member ? Color.Lerp(tint, Ink, .48f) : Ink;
            // Round picture, or the first character of the name on a coloured disc.
            var ring = Img("Ring", roll, at + new Vector2(0, -52), new Vector2(104, 104), new Color(Plum.r, Plum.g, Plum.b, .45f), Ring);
            var disc = Img("Picture", roll, at + new Vector2(0, -52), new Vector2(92, 92), tint, Disc);
            var picture = string.IsNullOrEmpty(p.avatar) ? null : Resources.Load<Texture2D>(p.avatar);
            if (picture != null) {
                disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var face = Raw("Face", disc.rectTransform, Vector2.zero, new Vector2(92, 92), picture);
                float a = (float)picture.width / picture.height;
                face.uvRect = a > 1 ? new Rect((1 - 1 / a) / 2, 0, 1 / a, 1) : new Rect(0, (1 - a) / 2, 1, a);
            } else {
                string initial = string.IsNullOrEmpty(p.zh) ? (string.IsNullOrEmpty(p.en) ? "?" : p.en.Substring(0, 1)) : p.zh.Substring(0, 1);
                Label(disc.rectTransform, initial, 40, Color.white, Vector2.zero, 92);
            }
            Label(roll, p.zh, 28, nameInk, at + new Vector2(0, -126), 280);
            Label(roll, p.en, 18, member ? nameInk : Soft, at + new Vector2(0, -158), 280);
            string role = string.IsNullOrEmpty(p.roleZh) ? p.roleEn : string.IsNullOrEmpty(p.roleEn) ? p.roleZh : p.roleZh + " · " + p.roleEn;
            if (!string.IsNullOrEmpty(role)) Label(roll, role, 16, Plum, at + new Vector2(0, -188), 280);
        }

        // Pictures from the game drift up beside the names, alternating sides, as small polaroids.
        void BuildArtwork() {
            var list = new List<Texture2D>();
            foreach (var path in data.artwork ?? new string[0]) {
                var t = Resources.Load<Texture2D>(path);
                if (t != null) list.Add(t); else Debug.LogWarning("Credits picture not found: Resources/" + path);
            }
            int n = list.Count;
            for (int i = 0; i < n; i++) {
                // Keep every image on the same scroll clock, including the last one.
                float y = -Mathf.Lerp(620, distance * ArtDepth - halfHeight - 235, (i + .5f) / n);
                float x = (i % 2 == 0 ? -1 : 1) * (580 + (i * 37 % 20) - 10);
                var size = Fit(list[i].width, list[i].height, new Vector2(330, 308));
                var card = size + new Vector2(24, 52);
                var frame = Box("Polaroid", art, new Vector2(x, y), card);
                frame.localEulerAngles = new Vector3(0, 0, (i % 2 == 0 ? 1 : -1) * (2.5f + i % 3));
                Img("Shadow", frame, new Vector2(5, -8), card, new Color(.3f, .2f, .17f, .16f));
                Img("Card", frame, Vector2.zero, card, new Color32(255, 253, 248, 255));
                Raw("Picture", frame, new Vector2(0, 14), size, list[i]);
            }
        }

        // ---------- small UI helpers ----------

        static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size) => GameArt.Rect(name, parent, position, size);

        static Image Img(string name, Transform parent, Vector2 position, Vector2 size, Color color, Sprite sprite = null) {
            var image = Box(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static RawImage Raw(string name, Transform parent, Vector2 position, Vector2 size, Texture texture) {
            var image = Box(name, parent, position, size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string value, int size, Color color, Vector2 position, float width = 900) {
            var text = Box("Text " + value, parent, position, new Vector2(width, size * 1.7f)).gameObject.AddComponent<Text>();
            text.font = GameArt.ChineseHand != null ? GameArt.ChineseHand : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value ?? "";
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rt) {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Vector2 Fit(float w, float h, Vector2 box) {
            float k = Mathf.Min(box.x / w, box.y / h);
            return new Vector2(w * k, h * k);
        }

        // ---------- procedural shapes ----------

        static Sprite disc, ring;
        static Texture2D edgeFade;

        static Texture2D Make(int w, int h, Func<float, float, Color> shade) {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontUnloadUnusedAsset, name = "Credits shape"
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = shade(x + .5f, y + .5f);
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        static Sprite ToSprite(Texture2D t) {
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100);
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return s;
        }

        static float Dist(float x, float y, float c) => Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));

        static Sprite Disc {
            get {
                if (disc == null) disc = ToSprite(Make(128, 128, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(63 - Dist(x, y, 64)))));
                return disc;
            }
        }

        static Sprite Ring {
            get {
                if (ring == null) ring = ToSprite(Make(128, 128, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(2.5f - Mathf.Abs(Dist(x, y, 64) - 60.5f)))));
                return ring;
            }
        }

        // Opaque at the top, clear at the bottom (flipped for the lower edge).
        static Texture2D EdgeFade {
            get {
                if (edgeFade == null) edgeFade = Make(1, 64, (x, y) => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, y / 64f)));
                return edgeFade;
            }
        }
    }
}

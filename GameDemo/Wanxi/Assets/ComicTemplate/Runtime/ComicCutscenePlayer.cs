using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using Wanxi.Game;

namespace Wanxi.ComicTemplate {
    // Plays a ComicCutscene in the style of an animated comic cutscene:
    // panels wipe in along their slanted edges, the camera travels across the page to each panel,
    // cut-out layers drift in parallax, and impact panels shake / flash / throw focus lines.
    // After the last panel of a page the camera pulls back to show the whole page, then the page
    // is thrown aside for the next one.
    //
    //   ComicCutscenePlayer.Play("Demo", () => Debug.Log("done"));   // Resources/ComicCutscenes/Demo
    //   ComicCutscenePlayer.Play(myCutsceneAsset, onFinished);
    //
    // Input: click / Space / Enter / → / wheel down advances (and hurries a running animation),
    // A toggles auto-play, the 跳过 button skips. Honours Wanxi.Game.ChapterPause.
    public sealed class ComicCutscenePlayer : MonoBehaviour, IComicSequence {
        public const string ResourceFolder = "ComicCutscenes/";

        public event Action Finished;
        public bool Auto { get; set; }
        public float Speed { get; set; } = 1;
        public bool DestroyOnFinish { get; set; } = true;
        // Optional: called once per panel that has an id, with an invisible RawImage laid exactly over
        // the panel's picture. Children added to it (translated captions, patches) move, scale and
        // parallax with the picture and fade in once the panel has landed.
        public Action<RawImage, ComicPanel> Decorate;
        public Action<ComicPanel> OnReveal;

        // State, readable by tests and by the chapter that started the cutscene.
        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; }
        public bool WaitingForInput { get; private set; }
        public bool InOverview { get; private set; }
        public int PageIndex { get; private set; } = -1;
        public int PanelIndex { get; private set; } = -1;
        public int PanelsShown { get; private set; }
        public int OverviewsShown { get; private set; }
        public int ImpactsPlayed { get; private set; }
        public float CameraZoom => zoom;
        public Vector2 CameraCentre => centre;
        public ComicCutscene Cutscene => data;

        static readonly Vector2 Page = ComicLayouts.PageSize;

        ComicCutscene data;
        ComicTiming timing;
        Action onFinished;
        bool handleEscape;

        RectTransform rig;
        Image flash, fade, hitArea;
        ComicSpeedLines lines;
        Text hint, autoLabel;
        PageView current, leaving;

        // Camera: base pose from the last move, plus a slow drift while a panel is held.
        Vector2 camCentre, centre, driftDir;
        float camZoom = 1, zoom = 1, driftZoom, driftPan;
        Vector2 pageSlide;
        float pageTilt;
        float shakeAge = 99, shakeAmp;
        float flashAlpha, linesAlpha;
        bool advance, hurry;
        Color hintInk = Color.white;

        sealed class Layer {
            public ComicQuad Quad;
            public float Depth;
            public bool Breakout;
        }

        sealed class PanelView {
            public ComicPanel Data;
            public RectTransform Holder, Overlay;
            public CanvasGroup OverlayGroup;
            public bool FadeAsUnit;
            public VideoPlayer Video;
            public RenderTexture Movie;
            public Vector2[] Final, FinalBorder;
            public Vector2 Centre;
            public Rect Bounds, Cover;
            public ComicEnter Enter;
            public ComicQuad Shadow, Border, Backing, Picture;
            public readonly List<Layer> Layers = new List<Layer>();
            public float Reveal, Brightness = 1, BrightTarget = 1, Pop;
            public bool Visible;
        }

        sealed class PageView {
            public ComicPage Data;
            public RectTransform Root;
            public CanvasGroup Group;
            public readonly List<PanelView> Panels = new List<PanelView>();
        }

        // ---------- entry points ----------

        public static ComicCutscenePlayer Play(string name, Action onFinished = null, bool handleEscape = false) {
            var asset = Resources.Load<ComicCutscene>(ResourceFolder + name);
            if (asset == null) Debug.LogError("Comic cutscene not found: Resources/" + ResourceFolder + name);
            return Play(asset, onFinished, handleEscape);
        }

        public static ComicCutscenePlayer Play(ComicCutscene cutscene, Action onFinished = null, bool handleEscape = false) {
            var go = new GameObject("Comic cutscene " + (cutscene != null ? cutscene.name : "(missing)"));
            var player = go.AddComponent<ComicCutscenePlayer>();
            player.data = cutscene;
            player.onFinished = onFinished;
            player.handleEscape = handleEscape;
            return player;
        }

        public void Skip() {
            if (IsFinished) return;
            StopAllCoroutines();
            Finish();
        }

        // Click / key / wheel. While an animation runs, the press hurries it instead of skipping it.
        public void RequestAdvance() {
            if (IsFinished || ChapterPause.IsPaused) return;
            if (WaitingForInput) advance = true; else hurry = true;
        }

        // ---------- build ----------

        IEnumerator Start() {
            if (data == null || data.PanelCount == 0) {
                Debug.LogError("Comic cutscene has no panels.");
                yield return null;
                Finish();
                yield break;
            }
            timing = data.timing ?? new ComicTiming();
            BuildStage();
            if (handleEscape) EscapeRouter.SetFallback(this, () => InGameSettings.Toggle(Skip));
            yield return Run();
        }

        void BuildStage() {
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Comic input", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = new GameObject("Comic cutscene canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Page;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = canvasGo.transform;

            Stretch(NewImage("Backdrop", root, data.backdrop));
            rig = NewRect("Camera rig", root, Vector2.zero, Page);
            lines = ComicSpeedLines.Create(root);
            flash = NewImage("Impact flash", root, new Color(1, 1, 1, 0));
            Stretch(flash);
            flash.raycastTarget = false;

            // Whole screen advances; the two corner buttons sit above it.
            hitArea = NewImage("Advance area", root, Color.clear);
            Stretch(hitArea);
            var hitButton = hitArea.gameObject.AddComponent<Button>();
            hitButton.transition = Selectable.Transition.None;
            hitButton.onClick.AddListener(RequestAdvance);

            hint = NewText("Next arrow", root, "▶", 26, new Vector2(-46, 40), new Vector2(1, 0));
            hint.raycastTarget = false;
            // Dark ink on a light paper backdrop, white on a dark one.
            Color.RGBToHSV(data.backdrop, out _, out _, out float value);
            hintInk = value > .6f ? new Color(data.ink.r, data.ink.g, data.ink.b, .85f) : new Color(1, 1, 1, .85f);
            hint.color = hintInk;
            autoLabel = CornerButton(root, "Auto", new Vector2(-170, -38), () => { Auto = !Auto; RefreshAuto(); });
            CornerButton(root, "Skip ›", new Vector2(-70, -38), Skip);
            RefreshAuto();

            fade = NewImage("End fade", root, new Color(data.backdrop.r, data.backdrop.g, data.backdrop.b, 0));
            Stretch(fade);
            fade.raycastTarget = false;
        }

        PageView BuildPage(ComicPage page) {
            var view = new PageView { Data = page };
            view.Root = NewRect("Page " + (PageIndex + 1), rig, Vector2.zero, Page);
            view.Group = view.Root.gameObject.AddComponent<CanvasGroup>();
            view.Group.blocksRaycasts = false;
            var paper = ComicQuad.Create("Paper", view.Root, data.paper);
            SetRect(paper.Corners, new Rect(-Page * .5f, Page));
            paper.Refresh();

            var layout = ComicLayouts.Resolve(page.layout, page.panels.Count);
            var slots = ComicLayouts.Build(layout, page.slant, timing.gutter);
            if (page.panels.Count > slots.Count)
                Debug.LogWarning($"Comic page {PageIndex + 1}: layout {layout} holds {slots.Count} panels, {page.panels.Count - slots.Count} extra ignored.");
            int n = Mathf.Min(slots.Count, page.panels.Count);
            for (int i = 0; i < n; i++) view.Panels.Add(BuildPanel(view.Root, page.panels[i], slots[i], n, i));
            // Break-frame layers draw above every panel and border on the page.
            foreach (var pv in view.Panels)
                foreach (var l in pv.Layers)
                    if (l.Breakout) l.Quad.transform.SetAsLastSibling();
            return view;
        }

        PanelView BuildPanel(Transform parent, ComicPanel panel, Vector2[] slot, int slotCount, int index) {
            var pv = new PanelView { Data = panel, Final = slot };
            pv.FinalBorder = ComicLayouts.Inset(slot, -timing.border);
            pv.Bounds = ComicLayouts.Bounds(slot);
            pv.Centre = ComicLayouts.Centre(slot);
            pv.Cover = ComicLayouts.Cover(pv.Bounds, panel.image, panel.focus, timing.parallax * 1.6f + 6);
            pv.Enter = panel.enter == ComicEnter.Auto ? ComicLayouts.AutoEnter(slot, slotCount) : panel.enter;
            if (panel.image == null) Debug.LogWarning($"Comic panel {index + 1} on page {PageIndex + 1} has no image.");

            var holder = NewRect("Panel " + (index + 1), parent, Vector2.zero, Vector2.zero);
            pv.Holder = holder;
            pv.Shadow = ComicQuad.Create("Shadow", holder, new Color(0, 0, 0, .2f));
            pv.Border = ComicQuad.Create("Ink border", holder, data.ink);
            // Paper inside the border, so a faded picture shows paper rather than ink.
            pv.Backing = ComicQuad.Create("Panel paper", holder, data.paper);
            pv.Picture = ComicQuad.Create("Picture", holder, Color.white, panel.image);
            if (panel.image == null) pv.Picture.color = new Color(.82f, .8f, .78f);
            if (panel.layers != null)
                foreach (var l in panel.layers) {
                    if (l == null || l.texture == null) continue;
                    var q = ComicQuad.Create(l.breakFrame ? "Break-frame layer" : "Parallax layer", holder, Color.white, l.texture);
                    pv.Layers.Add(new Layer { Quad = q, Depth = l.depth, Breakout = l.breakFrame });
                }
            foreach (var l in pv.Layers) if (l.Breakout) l.Quad.transform.SetParent(parent, false);
            if (Decorate != null && !string.IsNullOrEmpty(panel.id)) {
                var host = NewRect("Panel artwork " + panel.id, holder, pv.Cover.center, pv.Cover.size);
                var raw = host.gameObject.AddComponent<RawImage>();
                raw.texture = panel.image;
                raw.raycastTarget = false;
                Decorate(raw, panel);
                raw.enabled = false; // the quad draws the picture; the host only carries what was added
                if (host.childCount == 0) Destroy(host.gameObject);
                else {
                    pv.Overlay = host;
                    pv.OverlayGroup = host.gameObject.AddComponent<CanvasGroup>();
                    pv.OverlayGroup.blocksRaycasts = false;
                    // On a full-page pop, the translation must mask the printed text even mid-fade.
                    // Fade the panel paper off the assembled image instead of fading its layers separately.
                    pv.FadeAsUnit = slotCount == 1 && pv.Enter == ComicEnter.Pop;
                    if (pv.FadeAsUnit) pv.Backing.transform.SetAsLastSibling();
                    pv.OverlayGroup.alpha = pv.FadeAsUnit ? 1 : 0;
                }
            }
            UpdatePanel(pv);
            return pv;
        }

        // ---------- sequence ----------

        IEnumerator Run() {
            IsPlaying = true;
            for (int p = 0; p < data.pages.Count; p++) {
                var page = data.pages[p];
                if (page == null || page.panels == null || page.panels.Count == 0) continue;
                PageIndex = p;
                var previous = current;
                current = BuildPage(page);
                var first = current.Panels[0];
                Focus(first, out var fc, out var fz);
                if (previous == null) {
                    camCentre = fc; camZoom = fz; ResetDrift();
                    current.Group.alpha = 0;
                    yield return Tween(.35f, t => current.Group.alpha = t);
                } else {
                    yield return TurnPage(previous, fc, fz);
                }

                for (int i = 0; i < current.Panels.Count; i++) {
                    PanelIndex = i;
                    var pv = current.Panels[i];
                    foreach (var other in current.Panels) if (other.Visible) other.BrightTarget = timing.dimTo;
                    pv.BrightTarget = 1;
                    yield return ShowPanel(pv, i > 0);
                    yield return Hold(pv);
                }

                if (page.showOverview && current.Panels.Count > 1) {
                    foreach (var pv in current.Panels) pv.BrightTarget = 1;
                    InOverview = true;
                    OverviewsShown++;
                    yield return MoveCamera(Vector2.zero, 1, timing.cameraSeconds);
                    yield return Hold(null);
                    InOverview = false;
                }
            }
            hint.enabled = false;
            yield return Tween(.6f, t => fade.color = WithAlpha(fade.color, t));
            Finish();
        }

        // Camera travels to the panel while the panel wipes in; the wipe starts a beat into the move.
        IEnumerator ShowPanel(PanelView pv, bool moveCamera) {
            Focus(pv, out var tc, out var tz);
            BakeDrift();
            Vector2 c0 = camCentre; float z0 = camZoom;
            float camSeconds = moveCamera ? timing.cameraSeconds : 0;
            float delay = camSeconds * .38f;
            float enterSeconds = Mathf.Max(.05f, timing.enterSeconds);
            bool impactDone = false;
            pv.Visible = true;
            if (pv.Data.video != null) StartVideo(pv);
            float elapsed = 0, total = delay + enterSeconds;
            if (camSeconds > total) total = camSeconds;
            while (elapsed < total) {
                elapsed += Step();
                if (camSeconds > 0) {
                    float e = EaseInOut(Mathf.Clamp01(elapsed / camSeconds));
                    camCentre = Vector2.LerpUnclamped(c0, tc, e);
                    camZoom = Mathf.LerpUnclamped(z0, tz, e);
                } else { camCentre = tc; camZoom = tz; }
                pv.Reveal = Mathf.Clamp01((elapsed - delay) / enterSeconds);
                if (!impactDone && pv.Reveal >= .78f) { impactDone = true; OnReveal?.Invoke(pv.Data); Impact(pv); }
                yield return null;
            }
            pv.Reveal = 1;
            if (!impactDone) { OnReveal?.Invoke(pv.Data); Impact(pv); }
            camCentre = tc; camZoom = tz;
            PanelsShown++;
            hurry = false;
        }

        IEnumerator Hold(PanelView pv) {
            advance = false;
            hurry = false;
            WaitingForInput = true;
            float held = 0;
            float autoHold = pv != null && pv.Data.hold > 0 ? pv.Data.hold : timing.autoHold;
            float drift = pv != null ? pv.Data.drift : .015f;
            driftDir = pv != null ? EnterVector(pv.Enter) : Vector2.zero;  // keep travelling the way the panel came in
            while (!advance && !(Auto && held >= autoHold / Mathf.Max(.1f, Speed))) {
                float dt = ChapterPause.Delta;
                held += dt;
                // Slow push-in that eases out, so a long hold never keeps accelerating.
                float k = 1 - Mathf.Exp(-held / 2.4f);
                driftZoom = drift * k;
                driftPan = (pv != null ? pv.Bounds.width * .35f : 0) * drift * k;
                yield return null;
            }
            WaitingForInput = false;
            advance = false;
        }

        IEnumerator MoveCamera(Vector2 target, float targetZoom, float seconds) {
            BakeDrift();
            Vector2 c0 = camCentre; float z0 = camZoom;
            yield return Tween(seconds, t => {
                float e = EaseInOut(t);
                camCentre = Vector2.LerpUnclamped(c0, target, e);
                camZoom = Mathf.LerpUnclamped(z0, targetZoom, e);
            });
            hurry = false;
        }

        // The old page is flung off to the left and tilts away; the new paper slides in from the right.
        IEnumerator TurnPage(PageView previous, Vector2 firstCentre, float firstZoom) {
            BakeDrift();
            leaving = previous;
            leaving.Root.SetAsLastSibling();
            var startPos = leaving.Root.anchoredPosition;
            var startScale = leaving.Root.localScale;
            camCentre = firstCentre; camZoom = firstZoom; ResetDrift();
            bool up = data.turn == ComicTurn.Up;
            // Left: flung aside and tilted. Up: scrolled off the top, the next page rising from below.
            var outward = up ? new Vector2(40, 1150) : new Vector2(-1900, 140);
            var inward = up ? new Vector2(-30, -1150) : new Vector2(1900, -90);
            float outTilt = up ? 2 : 6, inTilt = up ? -1.5f : -4;
            yield return Tween(timing.pageSeconds, t => {
                float outE = t * t * t;
                leaving.Root.anchoredPosition = startPos + outward * outE;
                leaving.Root.localScale = startScale;
                leaving.Root.localEulerAngles = new Vector3(0, 0, outTilt * outE);
                leaving.Group.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1, t));
                float inE = 1 - Mathf.Pow(1 - Mathf.Clamp01((t - .2f) / .8f), 3);
                pageSlide = inward * (1 - inE);
                pageTilt = inTilt * (1 - inE);
            });
            pageSlide = Vector2.zero;
            pageTilt = 0;
            ReleaseVideos(leaving);
            Destroy(leaving.Root.gameObject);
            leaving = null;
            hurry = false;
        }

        IEnumerator Tween(float seconds, Action<float> step) {
            seconds = Mathf.Max(.01f, seconds);
            float t = 0;
            while (t < 1) {
                t = Mathf.Min(1, t + Step() / seconds);
                step(t);
                yield return null;
            }
        }

        float Step() => ChapterPause.Delta * Speed * (hurry ? 3.5f : 1);

        // ---------- per-frame ----------

        void Update() {
            if (rig == null || IsFinished) return;
            ReadInput();
            float dt = ChapterPause.Delta;

            // Camera with drift and shake.
            zoom = camZoom * (1 + driftZoom);
            centre = ClampCentre(camCentre + driftDir * driftPan, zoom);
            Vector2 shake = Vector2.zero;
            shakeAge += dt;
            if (shakeAge < .5f) {
                float amp = shakeAmp * Mathf.Exp(-shakeAge * 8);
                shake = new Vector2(Mathf.PerlinNoise(shakeAge * 38, 1.3f) - .5f, Mathf.PerlinNoise(3.7f, shakeAge * 38) - .5f) * 2 * amp;
            }
            if (current != null) {
                current.Root.localScale = Vector3.one * zoom;
                current.Root.anchoredPosition = -centre * zoom + shake + pageSlide;
                current.Root.localEulerAngles = new Vector3(0, 0, pageTilt);
                foreach (var pv in current.Panels) {
                    pv.Brightness = Mathf.MoveTowards(pv.Brightness, pv.BrightTarget, dt / .35f);
                    pv.Pop = Mathf.MoveTowards(pv.Pop, 0, dt / .3f);
                    UpdatePanel(pv);
                }
            }

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0, dt / .28f);
            flash.color = WithAlpha(flash.color, flashAlpha);
            if (linesAlpha > 0) {
                linesAlpha = Mathf.MoveTowards(linesAlpha, 0, dt / .5f);
                lines.color = WithAlpha(lines.color, linesAlpha);
                if (Time.frameCount % 2 == 0) lines.Reseed();
            }
            hint.enabled = WaitingForInput;
            if (WaitingForInput) {
                var c = hintInk;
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

        void UpdatePanel(PanelView pv) {
            float e = pv.Reveal;
            float wipe = 1 - Mathf.Pow(1 - e, 3);               // ease-out cubic
            bool pop = pv.Enter == ComicEnter.Pop;
            float alpha = pop ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .45f, e)) : (e > 0 ? 1 : 0);
            float scale = (pop ? Mathf.LerpUnclamped(.84f, 1, BackOut(e)) : 1) * (1 + .05f * pv.Pop);
            var offset = pop ? Vector2.zero : -EnterVector(pv.Enter) * 110 * (1 - wipe);

            var picture = Animate(pv.Final, pv.Enter, wipe, pv.Centre, scale, offset);
            var border = Animate(pv.FinalBorder, pv.Enter, wipe, pv.Centre, scale, offset);
            Copy(border, pv.Border.Corners);
            Copy(border, pv.Shadow.Corners, new Vector2(7, -9));
            Copy(picture, pv.Picture.Corners);
            Copy(picture, pv.Backing.Corners);
            var cover = ScaleRect(pv.Cover, pv.Centre, scale);
            cover.position += offset;

            float b = pv.Brightness;
            // Earlier panels either darken, or (white-ground line art) fade back into the paper.
            var tint = timing.dimToPaper ? new Color(1, 1, 1, alpha * b) : new Color(b, b, b * (.94f + .06f * b), alpha);
            float paperAlpha = alpha;
            if (pv.FadeAsUnit) {
                paperAlpha = 1 - tint.a;
                tint.a = 1;
            }
            pv.Picture.color = pv.Data.image != null ? tint : new Color(.82f, .8f, .78f, alpha);
            pv.Border.color = WithAlpha(data.ink, alpha);
            pv.Backing.color = WithAlpha(data.paper, paperAlpha);
            pv.Shadow.color = new Color(0, 0, 0, .2f * alpha);

            // Parallax from where the camera is relative to the panel (incl. the hold drift).
            var span = new Vector2(Mathf.Max(1, pv.Bounds.width * .5f), Mathf.Max(1, pv.Bounds.height * .5f));
            var rel = new Vector2(Mathf.Clamp((centre.x - pv.Centre.x) / span.x, -1, 1), Mathf.Clamp((centre.y - pv.Centre.y) / span.y, -1, 1));
            pv.Picture.ImageRect = cover;
            pv.Picture.UvShift = rel * timing.parallax * -.35f;
            foreach (var l in pv.Layers) {
                l.Quad.ImageRect = cover;
                l.Quad.UvShift = rel * timing.parallax * l.Depth;
                if (l.Breakout) {
                    // Unclipped: fills the whole image rect, fades in once the panel has landed.
                    SetRect(l.Quad.Corners, new Rect(cover.position - l.Quad.UvShift, cover.size));
                    l.Quad.UvShift = Vector2.zero;
                    l.Quad.color = new Color(tint.r, tint.g, tint.b, tint.a * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.7f, 1, e)));
                } else {
                    Copy(picture, l.Quad.Corners);
                    l.Quad.color = tint;
                }
                l.Quad.Refresh();
            }
            if (pv.Overlay != null) {
                // Same transform as the picture: scale about the panel centre, entry offset, parallax.
                pv.Overlay.anchoredPosition = pv.Centre + (pv.Cover.center - pv.Centre) * scale + offset - pv.Picture.UvShift;
                pv.Overlay.localScale = Vector3.one * scale;
                if (!pv.FadeAsUnit) pv.OverlayGroup.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.85f, 1, e));
            }
            pv.Shadow.Refresh();
            pv.Border.Refresh();
            pv.Backing.Refresh();
            pv.Picture.Refresh();
        }

        // Plays the panel's clip into a texture of its own; the still image stays up until the first frame.
        // Game-time playback, so the settings notebook (timeScale 0) pauses it too.
        void StartVideo(PanelView pv) {
            var clip = pv.Data.video;
            var player = pv.Holder.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.timeUpdateMode = VideoTimeUpdateMode.GameTime;
            pv.Movie = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Comic panel video" };
            player.targetTexture = pv.Movie;
            player.sendFrameReadyEvents = true;
            player.frameReady += (source, frame) => {
                if (pv.Picture != null) pv.Picture.Texture = pv.Movie;
                source.sendFrameReadyEvents = false;
            };
            player.prepareCompleted += source => source.Play();
            player.Prepare();
            pv.Video = player;
        }

        static void ReleaseVideos(PageView page) {
            if (page == null) return;
            foreach (var pv in page.Panels) {
                if (pv.Video != null) pv.Video.Stop();
                if (pv.Movie != null) { pv.Movie.Release(); Destroy(pv.Movie); pv.Movie = null; }
            }
        }

        // Collapses the far side of the quad onto its entry edge, so the panel wipes in along slanted edges.
        static Vector2[] Animate(Vector2[] f, ComicEnter enter, float t, Vector2 centre, float scale, Vector2 offset) {
            var c = new Vector2[4];
            Array.Copy(f, c, 4);
            const int BL = 0, TL = 1, TR = 2, BR = 3;
            switch (enter) {
                case ComicEnter.Left: c[TR] = Vector2.Lerp(f[TL], f[TR], t); c[BR] = Vector2.Lerp(f[BL], f[BR], t); break;
                case ComicEnter.Right: c[TL] = Vector2.Lerp(f[TR], f[TL], t); c[BL] = Vector2.Lerp(f[BR], f[BL], t); break;
                case ComicEnter.Top: c[BL] = Vector2.Lerp(f[TL], f[BL], t); c[BR] = Vector2.Lerp(f[TR], f[BR], t); break;
                case ComicEnter.Bottom: c[TL] = Vector2.Lerp(f[BL], f[TL], t); c[TR] = Vector2.Lerp(f[BR], f[TR], t); break;
            }
            for (int i = 0; i < 4; i++) c[i] = centre + (c[i] - centre) * scale + offset;
            return c;
        }

        void Impact(PanelView pv) {
            var impact = pv.Data.impact;
            if (impact == ComicImpact.None) return;
            ImpactsPlayed++;
            bool reduced = GameSettings.Data != null && GameSettings.Data.reduceMotion;
            if ((impact & ComicImpact.Shake) != 0 && !reduced) { shakeAge = 0; shakeAmp = 18; }
            if ((impact & ComicImpact.Flash) != 0) flashAlpha = reduced ? .35f : .8f;
            if ((impact & ComicImpact.SpeedLines) != 0) {
                Focus(pv, out var tc, out var tz);
                lines.Centre = (pv.Centre - tc) * tz;
                lines.InnerRadius = Mathf.Max(pv.Bounds.width, pv.Bounds.height) * tz * .42f;
                lines.OuterRadius = 1500;
                linesAlpha = .55f;
                lines.Reseed();
            }
            if (impact == ComicImpact.Hit) pv.Pop = 1;
        }

        // ---------- camera helpers ----------

        void Focus(PanelView pv, out Vector2 c, out float z) {
            var b = pv.Bounds;
            b.xMin -= timing.border; b.xMax += timing.border; b.yMin -= timing.border; b.yMax += timing.border;
            z = Mathf.Min(Page.x * .9f / b.width, Page.y * .88f / b.height) * Mathf.Max(.5f, pv.Data.zoom);
            z = Mathf.Clamp(z, 1, 3.2f);
            c = ClampCentre(b.center, z);
        }

        static Vector2 ClampCentre(Vector2 c, float z) {
            var half = Page * .5f;
            var room = half - half / Mathf.Max(1, z);
            return new Vector2(Mathf.Clamp(c.x, -room.x, room.x), Mathf.Clamp(c.y, -room.y, room.y));
        }

        void BakeDrift() {
            camCentre = ClampCentre(camCentre + driftDir * driftPan, camZoom * (1 + driftZoom));
            camZoom *= 1 + driftZoom;
            ResetDrift();
        }

        void ResetDrift() { driftZoom = 0; driftPan = 0; }

        static Vector2 EnterVector(ComicEnter e) {
            switch (e) {
                case ComicEnter.Left: return Vector2.right;   // travels rightwards from the left
                case ComicEnter.Right: return Vector2.left;
                case ComicEnter.Top: return Vector2.down;
                case ComicEnter.Bottom: return Vector2.up;
                default: return Vector2.zero;
            }
        }

        // ---------- finish ----------

        void Finish() {
            if (IsFinished) return;
            IsFinished = true;
            IsPlaying = false;
            WaitingForInput = false;
            EscapeRouter.ClearFallback(this);
            Finished?.Invoke();
            onFinished?.Invoke();
            if (DestroyOnFinish) Destroy(gameObject);
        }

        void OnDestroy() {
            EscapeRouter.ClearFallback(this);
            ReleaseVideos(current);
            ReleaseVideos(leaving);
        }

        // ---------- small UI helpers ----------

        void RefreshAuto() {
            if (autoLabel != null) autoLabel.color = Auto ? new Color(1, .86f, .55f) : new Color(1, 1, 1, .78f);
        }

        Text CornerButton(Transform parent, string label, Vector2 position, Action action) {
            var rt = NewRect(label, parent, position, new Vector2(92, 44));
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

        static RectTransform NewRect(string name, Transform parent, Vector2 position, Vector2 size) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        static Image NewImage(string name, Transform parent, Color color) {
            var image = NewRect(name, parent, Vector2.zero, Page).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static Text NewText(string name, Transform parent, string value, int size, Vector2 position, Vector2 anchor) {
            var rt = NewRect(name, parent, position, new Vector2(120, 44));
            rt.anchorMin = rt.anchorMax = anchor;
            var text = rt.gameObject.AddComponent<Text>();
            text.font = GameArt.ChineseHand != null ? GameArt.ChineseHand : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1, 1, 1, .85f);
            return text;
        }

        static void Stretch(Graphic g) {
            var rt = g.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void SetRect(Vector2[] corners, Rect r) {
            corners[0] = new Vector2(r.xMin, r.yMin);
            corners[1] = new Vector2(r.xMin, r.yMax);
            corners[2] = new Vector2(r.xMax, r.yMax);
            corners[3] = new Vector2(r.xMax, r.yMin);
        }

        static void Copy(Vector2[] from, Vector2[] to, Vector2 offset = default) {
            for (int i = 0; i < 4; i++) to[i] = from[i] + offset;
        }

        static Rect ScaleRect(Rect r, Vector2 pivot, float s) {
            var min = pivot + (r.min - pivot) * s;
            return new Rect(min, r.size * s);
        }

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
        static float BackOut(float t) { const float k = 1.7f; t -= 1; return 1 + (k + 1) * t * t * t + k * t * t; }
    }
}

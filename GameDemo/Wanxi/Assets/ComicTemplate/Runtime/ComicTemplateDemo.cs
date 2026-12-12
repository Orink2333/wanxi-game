using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wanxi.Game;

namespace Wanxi.ComicTemplate {
    // Entry of the ComicTemplateDemo scene. Plays Resources/ComicCutscenes/Demo if the team has made
    // one, otherwise a built-in sample from the chapter comic art, then offers replay / main menu.
    // With -wanxi-cutscene-test the game jumps here, auto-plays fast and checks the whole run.
    public sealed class ComicTemplateDemo : MonoBehaviour {
        public const string SceneName = "ComicTemplateDemo";
        public const string DemoName = "Demo";

        public static bool IsValidation => Array.Exists(Environment.GetCommandLineArgs(), a => a == "-wanxi-cutscene-test");

        ComicCutscenePlayer player;
        GameObject endCard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Route() {
            if (IsValidation && SceneManager.GetActiveScene().name != SceneName) SceneManager.LoadScene(SceneName);
        }

        void Start() {
            GameSettings.Load();
            Application.targetFrameRate = 60;
            Begin();
        }

        void Begin() {
            if (endCard != null) Destroy(endCard);
            if (player != null) Destroy(player.gameObject);
            var asset = Resources.Load<ComicCutscene>(ComicCutscenePlayer.ResourceFolder + DemoName);
            if (asset == null) asset = BuildDemo(id => Resources.Load<Texture2D>("ComicPreview/" + id));
            player = ComicCutscenePlayer.Play(asset, null, handleEscape: !IsValidation);
            player.DestroyOnFinish = false;
            player.Finished += ShowEndCard;
            if (IsValidation) StartCoroutine(Validate(player));
        }

        // Sample built from the chapter comic art: one page of each kind of layout and impact.
        public static ComicCutscene BuildDemo(Func<string, Texture2D> load) {
            var cutscene = ScriptableObject.CreateInstance<ComicCutscene>();
            cutscene.name = "Demo (built-in sample)";
            ComicPanel P(string id, ComicEnter enter = ComicEnter.Auto, ComicImpact impact = ComicImpact.None, float drift = .035f) =>
                new ComicPanel { image = load(id), enter = enter, impact = impact, drift = drift };
            cutscene.pages = new List<ComicPage> {
                new ComicPage { layout = ComicLayout.ThreeHero, panels = new List<ComicPanel> { P("01"), P("02"), P("04") } },
                new ComicPage { layout = ComicLayout.Four, slant = 7, panels = new List<ComicPanel> { P("30"), P("31"), P("32"), P("33", impact: ComicImpact.SpeedLines) } },
                new ComicPage { layout = ComicLayout.TwoSide, slant = 9, panels = new List<ComicPanel> {
                    P("33C", ComicEnter.Left), P("33D", ComicEnter.Right, ComicImpact.Flash) } },
                new ComicPage { layout = ComicLayout.Single, panels = new List<ComicPanel> { P("27", ComicEnter.Pop, ComicImpact.Hit, .07f) } }
            };
            return cutscene;
        }

        void ShowEndCard() {
            if (IsValidation) return;
            var canvasGo = new GameObject("Demo end card", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            endCard = canvasGo;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ComicLayouts.PageSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var replay = GameArt.Button("cutscene-replay", canvasGo.transform, "Replay", new Vector2(-120, 0), new Vector2(200, 60), Begin, true, 24);
            replay.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
            var home = GameArt.Button("cutscene-home", canvasGo.transform, "Main menu", new Vector2(120, 0), new Vector2(200, 60), () => SceneManager.LoadScene("MainMenu"), true, 24);
            home.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
        }

        // ---------- automated check (-wanxi-cutscene-test) ----------

        IEnumerator Validate(ComicCutscenePlayer p) {
            Application.runInBackground = true;
            Directory.CreateDirectory(Path.GetFullPath("GameDemo/QA-StudioLife"));
            yield return null;
            p.Auto = true;
            p.Speed = 3;
            var data = p.Cutscene;
            int expectedOverviews = 0;
            foreach (var page in data.pages) if (page.showOverview && page.panels.Count > 1) expectedOverviews++;
            var stops = new List<Vector3>();
            bool hurried = false, wasWaiting = false;
            int lastShot = -1;
            float deadline = Time.realtimeSinceStartup + 90;
            while (!p.IsFinished && Time.realtimeSinceStartup < deadline) {
                // Press once mid-animation: it must hurry the animation, never skip a panel.
                if (!hurried && p.PanelsShown == 1 && !p.WaitingForInput) {
                    int before = p.PanelsShown;
                    p.RequestAdvance();
                    hurried = true;
                    while (!p.WaitingForInput && !p.IsFinished) yield return null;
                    if (p.PanelsShown != before + 1) { Fail(3, "A press during an animation skipped a panel."); yield break; }
                }
                // Camera pose at the moment each hold begins (before the slow drift moves it).
                if (p.WaitingForInput && !wasWaiting) {
                    var stop = new Vector3(p.CameraCentre.x, p.CameraCentre.y, p.CameraZoom);
                    if (stops.Count == 0 || stops[stops.Count - 1] != stop) stops.Add(stop);
                }
                wasWaiting = p.WaitingForInput;
                if (p.WaitingForInput) {
                    int key = p.PageIndex * 10 + (p.InOverview ? 9 : p.PanelIndex);
                    bool lastOfPage = p.InOverview || p.PanelIndex == data.pages[p.PageIndex].panels.Count - 1;
                    if (lastOfPage && key != lastShot) {
                        lastShot = key;
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath($"GameDemo/QA-StudioLife/cutscene-p{p.PageIndex + 1}-{(p.InOverview ? "overview" : "panel" + (p.PanelIndex + 1))}.png"));
                    }
                }
                yield return null;
            }
            if (!p.IsFinished) { Fail(2, "Cutscene did not finish in time."); yield break; }
            if (p.PanelsShown != data.PanelCount) { Fail(4, $"Panels shown {p.PanelsShown}, expected {data.PanelCount}."); yield break; }
            if (p.OverviewsShown != expectedOverviews) { Fail(5, $"Page overviews {p.OverviewsShown}, expected {expectedOverviews}."); yield break; }
            if (p.ImpactsPlayed < 3) { Fail(6, $"Impacts played {p.ImpactsPlayed}, expected at least 3."); yield break; }
            if (stops.Count < data.PanelCount) { Fail(7, $"Camera stopped at {stops.Count} distinct poses, expected one per panel or more."); yield break; }
            Debug.Log($"WANXI_CUTSCENE_QA_PASS {data.pages.Count} pages, {p.PanelsShown} panels, {p.OverviewsShown} overviews, {p.ImpactsPlayed} impacts, {stops.Count} camera stops");
            yield return new WaitForSecondsRealtime(.3f);
            Application.Quit(0);
        }

        static void Fail(int code, string message) {
            Debug.LogError("WANXI_CUTSCENE_QA_FAIL " + message);
            Application.Quit(code);
        }
    }
}

using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wanxi.Game;

namespace Wanxi.Credits {
    // Entry of the CreditsDemo scene: plays the end credits, then offers replay / main menu.
    // With -wanxi-credits-test the game jumps here, runs the roll fast and checks it.
    public sealed class CreditsDemo : MonoBehaviour {
        public const string SceneName = "CreditsDemo";
        public static bool IsValidation => Array.Exists(Environment.GetCommandLineArgs(), a => a == "-wanxi-credits-test");

        CreditsRoll roll;
        GameObject endCard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Route() {
            if (IsValidation && SceneManager.GetActiveScene().name != SceneName) SceneManager.LoadScene(SceneName);
        }

        void Start() {
            GameSettings.Load();
            Application.targetFrameRate = 60;
            EscapeRouter.SetFallback(this, () => InGameSettings.Toggle(() => {
                GameShell.ReturnToChapters = true;
                SceneManager.LoadScene("MainMenu");
            }));
            Begin();
        }

        void Begin() {
            if (endCard != null) Destroy(endCard);
            roll = CreditsRoll.Play(CreditsData.Load(), IsValidation ? (Action)null : ShowEndCard);
            if (IsValidation) StartCoroutine(Validate(roll));
        }

        void ShowEndCard() {
            var canvasGo = new GameObject("Credits end card", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            endCard = canvasGo;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 860;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var replay = GameArt.Button("credits-replay", canvasGo.transform, "Replay", new Vector2(-120, 0), new Vector2(200, 60), Begin, true, 24);
            replay.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
            var home = GameArt.Button("credits-home", canvasGo.transform, "Main menu", new Vector2(120, 0), new Vector2(200, 60), () => SceneManager.LoadScene("MainMenu"), true, 24);
            home.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
        }

        // ---------- automated check (-wanxi-credits-test) ----------

        IEnumerator ObserveHeadings(CreditsRoll r, bool[] seen) {
            while (r != null && !r.AtEnd) {
                for (int i = 0; i < r.Headings.Count; i++) {
                    var h = r.Headings[i];
                    float y = h.parent is RectTransform p ? p.anchoredPosition.y + h.anchoredPosition.y : 0;
                    if (Mathf.Abs(y) < r.Top - 40) seen[i] = true;
                }
                yield return null;
            }
        }

        IEnumerator Validate(CreditsRoll r) {
            Application.runInBackground = true;
            Directory.CreateDirectory(Path.GetFullPath("GameDemo/QA-StudioLife"));
            r.Muted = true;
            r.Speed = 1;
            yield return null;
            yield return null;
            var data = r.Data;
            var seen = new bool[r.Headings.Count];
            StartCoroutine(ObserveHeadings(r, seen));
            if (r.Music == null) { Fail(2, "Ending song not found: Resources/" + data.music); yield break; }
            float expected = Mathf.Max(20, r.Music.length - data.startDelay - data.holdSeconds);
            if (Mathf.Abs(r.ScrollSeconds - expected) > .05f) { Fail(3, $"Scroll lasts {r.ScrollSeconds:0.00}s, expected {expected:0.00}s from the song."); yield break; }
            if (Wanxi.Demo.WanxiMusic.Duck > .001f) { Fail(4, "The game score was not faded out for the credits."); yield break; }

            yield return new WaitForSecondsRealtime(3f);
            float before = r.Elapsed, audioStart = r.SongTime, volume = r.MusicVolume;
            float t0 = Time.realtimeSinceStartup;
            r.FastForward = true;
            yield return new WaitForSecondsRealtime(1.5f);
            float dt = Time.realtimeSinceStartup - t0;
            float rate = (r.Elapsed - before) / dt;
            if (rate < 2.8f || Mathf.Abs(r.SongTime - audioStart - dt) > .5f ||
                Mathf.Abs(r.MusicVolume - volume) > .001f) {
                Fail(13, "Fast-forward changed the music or did not speed up the roll.");
                yield break;
            }
            r.FastForward = false;
            audioStart = r.SongTime;
            t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(.8f);
            if (Mathf.Abs(r.SongTime - audioStart - (Time.realtimeSinceStartup - t0)) > .5f ||
                Mathf.Abs(r.MusicVolume - volume) > .001f) {
                Fail(14, "Music jumped or changed volume when fast-forward ended.");
                yield break;
            }
            r.Speed = 16;

            
            int shot = 0;
            float[] marks = { .02f, .25f, .5f, .75f };
            float deadline = Time.realtimeSinceStartup + 60;
            while (!r.AtEnd && Time.realtimeSinceStartup < deadline) {
                if (shot < marks.Length && r.Elapsed >= marks[shot] * r.ScrollSeconds)
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath($"GameDemo/QA-StudioLife/credits-{shot++}.png"));
                yield return null;
            }
            if (!r.AtEnd) { Fail(5, "The roll did not reach the closing card in time."); yield break; }
            for (int i = 0; i < seen.Length; i++)
                if (!seen[i]) { Fail(6, "A section heading never crossed the screen: " + data.sections[i].zh); yield break; }
            yield return null;
            if (Mathf.Abs(r.ClosingY) > 1.5f) { Fail(7, $"Closing card stopped at {r.ClosingY:0.0}, not the centre."); yield break; }
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("GameDemo/QA-StudioLife/credits-closing.png"));
            if (r.SongOver) { Fail(8, "Music ended when the accelerated roll finished."); yield break; }
            r.RequestFinish();
            float wait = Time.realtimeSinceStartup + 5;
            while (!r.IsFinished && Time.realtimeSinceStartup < wait) yield return null;
            if (!r.IsFinished) { Fail(9, "Credits did not finish after the click."); yield break; }
            if (Mathf.Abs(Wanxi.Demo.WanxiMusic.Duck - 1) > .001f) { Fail(10, "The game score was not restored after the credits."); yield break; }
            Debug.Log($"WANXI_CREDITS_QA_PASS song {r.Music.length:0.0}s, scroll {r.ScrollSeconds:0.0}s, {r.Headings.Count} sections, fast-forward {rate:0.0}x");
            yield return new WaitForSecondsRealtime(.3f);
            Application.Quit(0);
        }

        static void Fail(int code, string message) {
            Debug.LogError("WANXI_CREDITS_QA_FAIL " + message);
            Application.Quit(code);
        }
    }
}

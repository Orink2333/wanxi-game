using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal sealed class SixChapterSmoke : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartOnRequest() {
            if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-wanxi-six-test")) return;
            var probe = new GameObject("Six chapter smoke check");
            DontDestroyOnLoad(probe);
            probe.AddComponent<SixChapterSmoke>();
        }

        IEnumerator Start() {
            Application.runInBackground = true;
            StartCoroutine(Timeout());
            yield return SelectChapter("meeting");
            var chapterKeys = GameShell.Instance == null ? Array.Empty<string>() :
                GameShell.Instance.Buttons.Keys.Where(key => key.StartsWith("chapter-")).ToArray();
            if (!Require(chapterKeys.Length == 6, "Expected six chapter cards")) yield break;
            yield return CheckMeeting();
            if (!passed) yield break;

            DemoChapterFlow.EnterComic("romance");
            yield return WaitForComic("romance");
            yield return WaitForComic("daily");
            Debug.Log("WANXI_SIX_ROOFTOP_PASS");

            yield return PlayComics("daily", "conflict", "argument", "growth", "reunion");
            if (!passed) yield break;
            if (!Require(GameObject.Find("Ending") != null, "Finale did not show ending")) yield break;
            Debug.Log($"WANXI_SIX_SMOKE_PASS {Screen.width}x{Screen.height}");
            Application.Quit(0);
        }

        bool passed = true;
        bool Require(bool condition, string message) {
            if (!condition) {
                passed = false;
                Debug.LogError("WANXI_SIX_SMOKE_FAIL " + message);
                Application.Quit(3);
            }
            return condition;
        }

        IEnumerator SelectChapter(string id) {
            while (GameShell.Instance == null || !GameShell.Instance.Ready) yield return null;
            GameShell.Instance.Buttons["start"].onClick.Invoke();
            while (GameShell.Instance.ActivePage != "chapters" || !GameShell.Instance.Ready) yield return null;
            GameShell.Instance.Buttons["chapter-" + id].onClick.Invoke();
        }

        IEnumerator CheckMeeting() {
            yield return WaitForComic("meeting");
            var comic = FindObjectOfType<ComicPreview>();
            GameObject.Find("comic-settings").GetComponent<Button>().onClick.Invoke();
            if (!Require(comic.EffectsPaused, "Chapter settings did not pause")) yield break;
            int page = comic.PageIndex;
            GameObject.Find("comic-next").GetComponent<Button>().onClick.Invoke();
            if (!Require(comic.PageIndex == page, "A paused chapter accepted next")) yield break;
            GameObject.Find("resume").GetComponent<Button>().onClick.Invoke();
            if (!Require(!comic.EffectsPaused && comic.PageIndex == page, "Continue did not restore the chapter page")) yield break;
            Debug.Log("WANXI_SIX_SETTINGS_PASS");

            yield return PlayComics("meeting");
            while (SceneManager.GetActiveScene().name != "FlowerShop") yield return null;
        }

        IEnumerator PlayComics(params string[] ids) {
            int fridgeRound = 0;
            foreach (var id in ids) {
                yield return WaitForComic(id);
                var comic = FindObjectOfType<ComicPreview>();
                while (comic != null && comic.isActiveAndEnabled && GameObject.Find("Ending") == null) {
                    var fridge = FindObjectOfType<FridgeMemory>();
                    if (fridge != null && fridgeRound < 3) {
                        if (!Require(comic.PageIndex == fridgeRound * 3, "Unexpected fridge return")) yield break;
                        var order = new[] { 2, 0, 1 };
                        var item = GameObject.Find("Fridge drag " + order[fridgeRound]).GetComponent<FridgeDrag>();
                        var origin = RectTransformUtility.WorldToScreenPoint(null, item.Root.position);
                        var pointer = new PointerEventData(EventSystem.current) { position = origin };
                        item.OnBeginDrag(pointer);
                        item.OnEndDrag(pointer);
                        if (!Require(!fridge.IsPlaced(item.Index), "Dropped item outside the target")) yield break;
                        item.OnBeginDrag(pointer);
                        pointer.position = fridge.TargetScreen(item.Index);
                        item.OnDrag(pointer);
                        item.OnEndDrag(pointer);
                        if (!Require(fridge.IsPlaced(item.Index), "Correct drop did not attach")) yield break;
                        yield return new WaitForSecondsRealtime(.85f);
                        string[] titles = { "一起看鱼", "一起备料", "试裙" };
                        var beat = GameObject.Find("Story beat").GetComponent<Text>();
                        if (!Require(beat.text == titles[fridgeRound], "Flashbacks did not play in order")) yield break;
                        Debug.Log("WANXI_FRIDGE_PASS " + titles[fridgeRound]);
                        fridgeRound++;
                        continue;
                    }
                    var next = GameObject.Find("comic-next").GetComponent<Button>();
                    if (next.interactable) next.onClick.Invoke();
                    else {
                        var action = FindObjectsOfType<Button>().FirstOrDefault(button =>
                            button.interactable && button.name.StartsWith("Story action "));
                        if (!Require(action != null, "Missing valid action in " + id)) yield break;
                        action.onClick.Invoke();
                    }
                    yield return new WaitForSecondsRealtime(.55f);
                }
            }
        }

        static IEnumerator WaitForComic(string id) {
            while (FindObjectOfType<ComicPreview>()?.CurrentAct != id) yield return null;
        }

        IEnumerator Timeout() {
            yield return new WaitForSecondsRealtime(100f);
            Require(false, "Timed out in " + SceneManager.GetActiveScene().name);
        }
    }
}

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
            if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-wanxi-six-test" || arg == "-wanxi-story-test")) return;
            var probe = new GameObject("Six chapter smoke check");
            DontDestroyOnLoad(probe);
            probe.AddComponent<SixChapterSmoke>();
        }

        IEnumerator Start() {
            Application.runInBackground = true;
            StartCoroutine(Timeout());
            var impulse = new PageImpulse();
            impulse.Offer(-1,.93f,1,true);
            if(!Require(!impulse.Take(true,false)&&impulse.Take(true,true)&&!impulse.Take(true,true),"Wheel buffer did not consume exactly one step"))yield break;
            impulse.Offer(-1,.94f,1,true);
            impulse.Offer(1,.96f,1,true);
            if(!Require(!impulse.Take(true,true),"Reverse wheel did not cancel pending cut"))yield break;
            yield return CheckHomeArtwork();
            if (!passed) yield break;
            yield return SelectChapter("meeting");
            var chapterKeys = GameShell.Instance == null ? Array.Empty<string>() :
                GameShell.Instance.Buttons.Keys.Where(key => key.StartsWith("chapter-")).ToArray();
            if (!Require(chapterKeys.Length == 6 && !chapterKeys.Contains("chapter-romance") && chapterKeys.Contains("chapter-daily"), "Expected six cards with rooftop as transition")) yield break;
            yield return CheckMeeting();
            if (!passed) yield break;

            DemoChapterFlow.ContinueFrom("flower");
            yield return WaitForComic("romance");
            yield return WaitForComic("daily");
            Debug.Log("WANXI_SIX_ROOFTOP_PASS");

            yield return PlayComics("daily", "conflict", "growth", "reunion");
            if (!passed) yield break;
            if (!Require(SceneManager.GetActiveScene().name == Wanxi.Credits.CreditsDemo.SceneName,
                "Reunion did not open the end credits")) yield break;
            var credits = FindObjectOfType<Wanxi.Credits.CreditsRoll>();
            if (!Require(credits != null, "Credits roll missing after reunion")) yield break;
            float deadline = Time.realtimeSinceStartup + 8;
            while (credits.Elapsed <= 0 && Time.realtimeSinceStartup < deadline) yield return null;
            if (!Require(credits.Elapsed > 0 && credits.Headings.Count > 0,
                "Credits did not start scrolling after reunion")) yield break;
            Debug.Log($"WANXI_SIX_CREDITS_PASS {credits.Headings.Count} sections, song {credits.Music?.length:0.0}s");
            if(!Require(TitleDesk.Current==TitleDesk.Before,"Opening desk missing after ending"))yield break;
            Debug.Log("WANXI_TITLE_FLOW_PASS");
            if (!Require(EscapeRouter.Dispatch() && InGameSettings.IsOpen && ChapterPause.IsPaused, "Credits notebook did not open")) yield break;
            float clock = credits.SongClock;
            while (InGameSettings.Current.Busy) yield return null;
            if (!Require(Mathf.Abs(credits.SongClock-clock)<.05f, "Credits moved under settings")) yield break;
            EscapeRouter.Dispatch();
            while (InGameSettings.IsOpen) yield return null;
            yield return new WaitForSecondsRealtime(.45f);
            if (!Require(!ChapterPause.IsPaused && credits.SongClock>clock, "Credits did not resume")) yield break;
            Debug.Log("WANXI_CREDITS_NOTEBOOK_PASS");
            credits.Speed=80;
            while (!credits.AtEnd) yield return null;
            credits.RequestFinish();
            while (GameObject.Find("credits-home")==null) yield return null;
            GameObject.Find("credits-home").GetComponent<Button>().onClick.Invoke();
            while (GameShell.Instance==null || !GameShell.Instance.Ready) yield return null;
            if (!Require(GameShell.Instance.ActivePage=="home" && TitleDesk.Current==TitleDesk.Before, "Credits home failed")) yield break;
            Debug.Log("WANXI_CREDITS_HOME_PASS");
            Debug.Log("WANXI_SIX_CHAPTERS_PASS");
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
            Capture("cards");
            yield return new WaitForSecondsRealtime(.22f);
            var card = GameShell.Instance.Buttons["chapter-" + id];
            card.GetComponent<PinnedPhoto>().OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.34f);
            Capture("pin");
            yield return null;
            card.onClick.Invoke();
        }

        IEnumerator CheckHomeArtwork() {
            while (GameShell.Instance == null || !GameShell.Instance.Ready) yield return null;
            var shell = GameShell.Instance;
            var pointer = new PointerEventData(EventSystem.current);
            foreach (var id in new[] { "notebook", "watch", "lily-paper", "xia-photo" }) {
                var hotspot = shell.Buttons["home-" + id].GetComponent<DeskHotspot>();
                hotspot.OnPointerEnter(pointer);
                yield return new WaitForSecondsRealtime(.30f);
                var lifted = hotspot.transform.Find("Lifted original artwork");
                if (!Require(lifted != null && lifted.gameObject.activeInHierarchy, "No hover art for " + id)) yield break;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wanxi-desk-" + id + ".png"));
                yield return new WaitForSecondsRealtime(.25f);
                hotspot.OnPointerExit(pointer);
                yield return new WaitForSecondsRealtime(.25f);
            }
            shell.Buttons["home-lily-paper"].onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);
            if (!Require(shell.Photos.LilyPaper.mainTexture.name == "lily-paper" && shell.Photos.Progress >= .99f,
                "Lily focus was not rendered from the source PNG")) yield break;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wanxi-desk-lily-focus.png"));
            yield return new WaitForSecondsRealtime(.25f);
            shell.Photos.Close();
            while (shell.Photos.IsOpen) yield return null;
            Debug.Log("WANXI_DESK_ART_PASS");
        }

        IEnumerator CheckMeeting() {
            yield return WaitForComic("meeting");
            var comic = FindObjectOfType<ComicPreview>();
            GameObject.Find("comic-settings").GetComponent<Button>().onClick.Invoke();
            if (!Require(comic.EffectsPaused, "Chapter settings did not pause")) yield break;
            int page = comic.PageIndex;
            GameObject.Find("comic-next").GetComponent<Button>().onClick.Invoke();
            if (!Require(comic.PageIndex == page, "A paused chapter accepted next")) yield break;
            var pause = InGameSettings.Current;
            if (!Require(pause != null, "Settings button did not open the notebook")) yield break;
            while (pause.Busy) yield return null;
            Capture("pause-book");
            yield return new WaitForSecondsRealtime(.2f);
            var film = pause.GetComponentInChildren<NotebookMovie>();
            foreach(var tab in new[]{"reading","display"}) {
                var control = pause.GetComponentsInChildren<Button>().Single(b=>b.name=="tab-"+tab);
                control.onClick.Invoke();
                if(!Require(film.Busy,"Pause tab did not begin turn")) yield break;
                yield return new WaitForSecondsRealtime(.42f);
                Capture("pause-turn-"+tab);
                while(film.Busy) yield return null;
                Capture("pause-"+tab);
                yield return new WaitForSecondsRealtime(.2f);
            }
            GameObject.Find("ingame-resume").GetComponent<Button>().onClick.Invoke();
            while (pause.Busy) yield return null;
            if(!Require(!ChapterPause.IsPaused && comic.PageIndex==page,"Notebook resume"))yield break;
            Debug.Log("WANXI_SIX_SETTINGS_PASS");

            yield return PlayComics("meeting");
            while (SceneManager.GetActiveScene().name != "FlowerShop") yield return null;
        }

        static bool ClickPaperAt(Vector2 point) {
            var e = new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=point};
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(e,hits);
            if (hits.Count==0) return false;
            var target=hits[0].gameObject;
            var press=ExecuteEvents.ExecuteHierarchy(target,e,ExecuteEvents.pointerDownHandler);
            if(press==null || press.GetComponent<ReadingSurface>()==null) return false;
            ExecuteEvents.Execute(press,e,ExecuteEvents.pointerClickHandler);
            return true;
        }

        static void Capture(string name) {
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"wanxi-story-"+name+".png"));
        }
        IEnumerator PlayComics(params string[] ids) {
            int fridgeRound = 0, comicShots = 0;
            bool reunionComicDone = false;
            foreach (var id in ids) {
                yield return WaitForComic(id);
                int expectedDesk = id=="daily" || id=="conflict" ? TitleDesk.Together :
                    id=="growth" || id=="reunion" ? TitleDesk.Solo : TitleDesk.Before;
                if(!Require(TitleDesk.Current==expectedDesk,"Wrong title desk during "+id))yield break;
                var comic = FindObjectOfType<ComicPreview>();
                while (comic != null && comic.isActiveAndEnabled) {
                    // Comic sequences (chapter 4 memories, chapter 6): auto-play fast, shoot each held panel.
                    var pages = comic.Cutscene;
                    if (pages != null) {
                        pages.Auto = true;
                        pages.Speed = 6;
                        bool held = false;
                        float comicBy = Time.realtimeSinceStartup + 90;
                        while (pages != null && !pages.IsFinished && Time.realtimeSinceStartup < comicBy) {
                            if (pages.WaitingForInput && !held && comicShots < 40)
                                Capture(id + "-comic-" + (comicShots++).ToString("00"));
                            held = pages.WaitingForInput;
                            yield return null;
                        }
                        if (!Require(pages == null || pages.IsFinished, "Comic sequence did not finish in " + id)) yield break;
                        if (id == "reunion") reunionComicDone = true;
                        yield return new WaitForSecondsRealtime(.55f);
                        continue;
                    }
                    if (comic.CurrentArt=="26") {
                        if (!Require(id=="conflict" && comic.PageIndex==0, "Chat not at chapter start")) yield break;
                        yield return new WaitForSecondsRealtime(.35f);
                        for (int i=1;i<=14;i++){
                            if(!Require(ClickPaperAt(new Vector2(Screen.width*.5f, Screen.height*.5f)), "Message input blocked"))yield break;
                            if(!Require(comic.Sent==i, "A click did not produce exactly one bubble"))yield break;
                            yield return new WaitForSecondsRealtime(.35f);
                            if(i==4||i==14){ Capture("chat-"+i); yield return null; }
                        }
                        yield return new WaitForSecondsRealtime(.25f);
                        if(!Require(GameObject.Find("Question")!=null,"Missing final question mark"))yield break;
                        comic.TapPaper();
                        yield return null;
                        continue;
                    }
                    if (comic.CurrentArt=="27") {
                        ArgumentTiming timing;
                        while ((timing = FindObjectOfType<ArgumentTiming>()) == null) yield return null;
                        if (!Require(GameObject.Find("Lin's message") == null, "Lin replied automatically")) yield break;
                        while (!timing.IsInWindow && !timing.IsOverheated) yield return null;
                        if (!Require(timing.IsInWindow, "Early timing window could not be hit")) yield break;
                        if(!Require(ClickPaperAt(new Vector2(6,45)), "Margin input blocked"))yield break;
                        var message = GameObject.Find("Lin's message");
                        if (!Require(message != null && message.GetComponentInChildren<Text>().text == "……",
                            "A corner click with the cursor inside did not hit")) yield break;
                        while (timing.IsInWindow) yield return null;
                        var point=RectTransformUtility.WorldToScreenPoint(null,GameObject.Find("Careful reply window").transform.position);
                        if(!Require(ClickPaperAt(point),"Track blocked input"))yield break;
                        if(!Require(FindObjectsOfType<Text>().Any(t=>t.text=="Every single time."),"Pointer location overrode a miss"))yield break;
                        Debug.Log("WANXI_ANYWHERE_CLICK_PASS");
                        float changeBy = Time.realtimeSinceStartup + 15;
                        while (comic.CurrentArt=="27" && Time.realtimeSinceStartup < changeBy) yield return null;
                        if (!Require(comic.CurrentArt=="Diary5", "The final timing window did not start the diary")) yield break;
                        Debug.Log("WANXI_ARGUMENT_TIMING_PASS");
                        yield return new WaitForSecondsRealtime(2.9f);
                        if(!Require(GameObject.Find("Original artwork").GetComponent<RawImage>().texture.name=="Diary1","Diary sequence incomplete"))yield break;
                        continue;
                    }
                    var tape = FindObjectOfType<BoxTapeGesture>();
                    if (tape != null) {
                        var area = (RectTransform)tape.transform;
                        Vector2 ScreenPoint(float t) => RectTransformUtility.WorldToScreenPoint(null,
                            area.TransformPoint(area.rect.min + area.rect.size *
                                Vector2.Lerp(new Vector2(.217f, .948f), new Vector2(.716f, .194f), t)));
                        var pointer = new PointerEventData(EventSystem.current) {
                            button = PointerEventData.InputButton.Left, position = ScreenPoint(0)
                        };
                        int sealedPage = comic.PageIndex;
                        tape.OnPointerDown(pointer);
                        tape.OnPointerUp(pointer);
                        if (!Require(comic.PageIndex == sealedPage, "A tap opened the box")) yield break;
                        tape.OnPointerDown(pointer);
                        for (int step = 1; step <= 10 && comic.PageIndex == sealedPage; step++) {
                            pointer.position = ScreenPoint(step / 10f);
                            tape.OnDrag(pointer);
                            if (step == 5) {
                                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wanxi-tape-mid.png"));
                                yield return new WaitForSecondsRealtime(.25f);
                            }
                        }
                        if (!Require(comic.PageIndex == sealedPage + 1 &&
                            GameObject.Find("Story beat") == null && comic.CurrentBeat == "Knight Opens the Box",
                            "Tearing the tape did not reveal the inside-box shot")) yield break;
                        Debug.Log("WANXI_BOX_TAPE_PASS");
                        yield return new WaitForSecondsRealtime(.55f);
                        continue;
                    }
                    if (id == "daily" && comic.PageIndex == 0) {
                        yield return new WaitForSecondsRealtime(.3f);
                        continue;
                    }
                    var fridge = FindObjectOfType<FridgeMemory>();
                    if (fridge != null && fridgeRound < 3) {
                        if (!Require(comic.PageIndex == 1 + fridgeRound * 2, "Unexpected fridge return")) yield break;
                        // The intro advances automatically, so the new page may still be sliding in.
                        while (!fridge.ReadyForDrag) yield return null;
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
                        string[] titles = { "Watching the Fish", "Getting Ready", "Trying On a Dress" };
                        var beat = comic.CurrentBeat;
                        if (!Require(beat == titles[fridgeRound], "Flashbacks did not play in order")) yield break;
                        Debug.Log("WANXI_FRIDGE_PASS " + titles[fridgeRound]);
                        fridgeRound++;
                        continue;
                    }
                    if(id=="meeting" && comic.PageIndex==0) {
                        Capture("opening");
                        yield return null;
                    }
                    if(id=="meeting" && comic.PageIndex==6) {
                        Capture("meeting-"+GameObject.Find("Comic panel 11").GetComponent<CanvasGroup>().alpha);
                        yield return null;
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
            if(ids.Contains("reunion"))Require(reunionComicDone,"Chapter 6 comic sequence did not play");
        }

        IEnumerator WaitForComic(string id) {
            ComicPreview comic;
            do {
                yield return null;
                comic = FindObjectOfType<ComicPreview>();
            } while (comic == null || comic.CurrentAct != id);

            int number = id == "meeting" ? 2 : id == "daily" ? 4 :
                id == "conflict" ? 5 : id == "growth" ? 6 : 0;
            if (!Require(number == (comic.Intro?.ChapterNumber ?? 0), "Wrong opening card for " + id)) yield break;
            if (comic.Intro == null || comic.Intro.Finished) yield break;
            while (!comic.Intro.Finished && comic.Intro.PenProgress < 1) yield return null;
            if (!comic.Intro.Finished) Capture("chapter-" + number);
            while (!comic.Intro.Finished) yield return null;
        }

        IEnumerator Timeout() {
            yield return new WaitForSecondsRealtime(155f);
            Require(false, "Timed out in " + SceneManager.GetActiveScene().name);
        }
    }
}

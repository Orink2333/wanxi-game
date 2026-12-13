using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Wanxi.Demo;

namespace Wanxi.Game {
    public sealed partial class ComicPreview : MonoBehaviour {
        const string Root = "ComicPreview/";
        static readonly Color Paper = GameArt.Hex("F8EFE3");
        static readonly Color Edge = GameArt.Hex("B49F90");

        internal sealed class Spread {
            public readonly string Title;
            public readonly string[] Art;
            public readonly string Clip;
            public readonly int VideoPanel;
            public readonly bool Comparison;
            public readonly ActionBeat[] Actions;
            public readonly bool Choice;
            public readonly string Cutscene;   // played full-screen with the comic cutscene template
            public Spread(string title, string[] art, string clip = null, int videoPanel = 0,
                bool comparison = false, ActionBeat[] actions = null, bool choice = false, string cutscene = null) {
                Title = title;
                Art = art;
                Clip = clip;
                VideoPanel = videoPanel;
                Comparison = comparison;
                Actions = actions;
                Choice = choice;
                Cutscene = cutscene;
            }
        }

        internal sealed class ActionBeat {
            public readonly string Label, Result, Art;
            public ActionBeat(string label, string result, string art = null) {
                Label = label; Result = result; Art = art;
            }
        }

        internal sealed class Act {
            public readonly int Number;
            public readonly string Id, Title, Cover;
            public readonly ChapterEntry Entry;
            internal readonly Spread[] Pages;
            internal Act(int number, string id, string title, string cover, Spread[] pages) {
                Number = number; Id = id; Title = title; Cover = Root + cover;
                Entry = new ChapterEntry { id = id, title = title, scene = "ComicPreview" };
                Pages = pages;
            }
        }

        static Spread Still(string title, params string[] art) => new Spread(title, art);
        static Spread Film(string title, string clip, params string[] art) => new Spread(title, art, clip);
        static Spread Compare(string title, params string[] art) => new Spread(title, art, comparison: true);
        // A comic page sequence (see ChapterComics); the poster stays underneath as the page's art.
        static Spread Comic(string title, string cutscene, string poster) => new Spread(title, new[] { poster }, cutscene: cutscene);
        static Spread Do(string title, string art, bool choice, params ActionBeat[] actions) =>
            new Spread(title, new[] { art }, actions: actions, choice: choice);

        internal static readonly Act[] Acts = {
            new Act(2, "meeting", "First Meeting", "08", new[] {
                Still("On Either Side", "01", "02"),
                Still("A Cat at the Door", "03"),
                Still("The Two of Them", "04", "05"),
                Do("A Parcel of Art Supplies", "06", false,
                    new ActionBeat("Peel the left strip", "The left strip comes off."),
                    new ActionBeat("Peel the middle strip", "The lid loosens a little."),
                    new ActionBeat("Peel the right strip", "All three strips are off."),
                    new ActionBeat("Lift the lid", "Footsteps approach the door.", "07")),
                Still("At the Door", "07", "08"),
                Do("A Brush at the Wrong Door", "09", false,
                    new ActionBeat("Take the brush", "Xia Xi hands Lin Wan the brush that went to the wrong address.", "10"),
                    new ActionBeat("Introduce yourself", "I'm Lin Wan. I live here.", "11"),
                    new ActionBeat("Shake hands", "They shake hands at the door. Lin Wan puts the brush away.", "08"))
            }),
            new Act(4, "romance", "Falling in Love", "23", new[] {
                Still("Dusk on the Rooftop", "23"),
                Do("Their Postcard", "24", false,
                    new ActionBeat("Turn it over", "There's an empty chair on the postcard."),
                    new ActionBeat("Answer Xia Xi", "Lin Wan says she'd like to give dating a try, too."),
                    new ActionBeat("Take her hand", "Now they both know how the other feels.", "25"))
            }),
            new Act(5, "daily", "Everyday Joys", "13", new[] {
                Still("Watching the Fish", "12", "13"),
                Film("A School of Fish", "FishMove", "Aquarium", "Fish"),
                Still("The First Fridge Note", "14", "15"),
                Do("A Life in Little Notes", "16", false,
                    new ActionBeat("Leave a note", "A little reminder for her.", "14"),
                    new ActionBeat("Add a photo", "Little by little, the fridge tells the story of their life together.", "17")),
                Do("Cooking Together", "18", false,
                    new ActionBeat("Prepare a treat", "The ingredients are ready."),
                    new ActionBeat("Set the table", "The cake is ready to share.", "19")),
                Still("Trying On a Dress", "20", "21"),
                Film("The Hem", "DressMove", "22"),
                Still("Lin Wan's Reply", "22A")
            }),
            new Act(6, "conflict", "Crossed Wires", "26", new[] {
                Do("Clashing Plans", "26", false,
                    new ActionBeat("Check your plans", "They were going to meet this evening."),
                    new ActionBeat("Check the deadline", "The illustration is due just when they're supposed to meet.")),
                Do("Ask to reschedule", "26", true,
                    new ActionBeat("After the deadline", "Lin Wan texts, “Can we meet after I turn in my work?” No reply yet."),
                    new ActionBeat("Tomorrow evening", "Lin Wan texts, “How about tomorrow evening?” No reply yet."))
            }),
            new Act(7, "argument", "The Argument", "27", new[] {
                Still("At Odds", "27"),
                Do("A Moment of Silence", "27", false,
                    new ActionBeat("Hear her out", "At last, they both say what's been weighing on them."),
                    new ActionBeat("Ask for a break", "They agree to take some time apart."),
                    new ActionBeat("Put things away", "The room falls quiet. Only the diary is left on the desk.", "Diary1")),
                Still("Diary", "Diary1", "Diary2", "Diary3", "Diary4", "Diary5")
            }),
            new Act(8, "growth", "Growing Apart", "28", new[] {
                Still("Separate Days", "28", "29"),
                Film("Back at the Desk", "DrawMove", "28"),
                Film("A Busy Office", "OfficeMove", "29"),
                Still("Finding a Rhythm", "30", "31"),
                Film("A Cup of Coffee", "CoffeeMove", "30"),
                Film("The Presentation", "ReportMove", "31"),
                Do("Preparing for the Show", "32", false,
                    new ActionBeat("Choose the lily", "Lin Wan picks up the lily drawing."),
                    new ActionBeat("Hang the drawing", "The lily has a place of its own.", "33")),
                Film("At the Gallery", "GalleryMove", "32"),
                Compare("The Same Lily", "32", "33")
            }),
            new Act(9, "reunion", "Meeting Again", "33", new[] {
                Compare("An Invitation", "33A", "33B"),
                Compare("Lin Wan's Expression", "33C", "33D"),
                Compare("Alone in a Crowd", "33E", "33F"),
                Do("Together Again", "33", true,
                    new ActionBeat("Keep talking", "They agree to meet again and catch up on each other's lives."),
                    new ActionBeat("Start as friends", "They decide to start as friends and give each other space.")),
                Do("Guest Book", "Diary1", false,
                    new ActionBeat("Close the book", "The show is over for the day."))
            })
        };

        internal static Act SelectedAct { get; set; }
        static int validationAct;
        internal static string ValidationChapter => Acts[validationAct].Id;

        sealed class Panel {
            public RectTransform Frame;
            public CanvasGroup Opacity;
            public RawImage Art;
            public RectTransform ImageArea;
            public Vector2 Home;
        }

        RectTransform panels;
        Text title, number;
        Button previous, next, replay;
        RectTransform strip;
        CanvasGroup stripOpacity;
        RectTransform outgoing;
        Coroutine sequence;
        VideoPlayer player;
        RawImage movieImage;
        RenderTexture movieTarget;
        ChapterPopSound pop;
        NotebookFoley pageSound;
        internal ChapterOpening Intro { get; private set; }
        int index = -1;
        float pageChange;
        ChapterSettings chapterSettings;
        CanvasGroup chapterInput;
        bool paused, resumeVideo;
        bool ending;
        FridgeMemory fridge;
        readonly bool[] fridgePlaced = new bool[3];
        bool fridgeReadyToAdvance;
        bool DailyFridge => act.Id == "daily" && !DemoChapterFlow.UseLegacyValidation;
        bool noteIntroFinished;
        bool IsNoteIntro => DailyFridge && Pages[index].Art[0] == "14";
        bool IsFridge => DailyFridge && Pages[index].Art[0] == "FridgeClean";
        bool CenterComparisons => !DemoChapterFlow.UseLegacyValidation &&
            (act.Id == "growth" || act.Id == "reunion");
        Act act;
        Spread[] Pages { get; set; }
        readonly Dictionary<int, int> actionStage = new Dictionary<int, int>();
        readonly Dictionary<int, int> chosenAction = new Dictionary<int, int>();
        readonly List<Button> actionButtons = new List<Button>();
        Text actionResult, nextLabel;
        bool tapeOpened;
        ArgumentTiming argument;
        bool IsArgumentTiming => !DemoChapterFlow.UseLegacyValidation &&
            Pages[index].Art[0] == "27" && Pages[index].Actions == null;
        static bool IsDiary(Spread spread) => spread.Art[0].StartsWith("Diary", StringComparison.Ordinal);
        bool IsTape => Pages[index].Art[0] == "SealedBox";
        bool IsCutscene => Pages[index].Cutscene != null;
        Wanxi.ComicTemplate.IComicSequence cutscene;
        bool cutsceneDone;
        bool CanAdvance => IsCutscene ? cutsceneDone : IsDiary(Pages[index]) && !DemoChapterFlow.UseLegacyValidation ? diaryFinished :
            IsNoteIntro ? noteIntroFinished : IsArgumentTiming ? argument != null && argument.Finished : IsTape ? tapeOpened : IsFridge ? fridgeReadyToAdvance :
            Pages[index].Actions == null || actionStage[index] == Pages[index].Actions.Length;
        internal string CurrentAct => act.Id;
        internal int PageIndex => index;
        internal bool EffectsPaused => paused;
        internal int VisibleMessageCount { get; private set; }

        void Awake() {
            act = SelectedAct ?? Acts[0];
            GameSettings.Load();
            bool rooftop = act.Id == "romance" && !DemoChapterFlow.UseLegacyValidation;
            Pages = rooftop
                ? new[] { Still("Dusk on the Rooftop", "23"), Still("Their Postcard", "24"), Still("Take her hand", "25") }
                : act.Pages;
            if (act.Id == "meeting" && !DemoChapterFlow.UseLegacyValidation) {
                Pages = (Spread[])Pages.Clone();
                int box = Array.FindIndex(Pages, page => page.Art[0] == "06");
                var meeting = new List<Spread>(Pages);
                meeting[box] = Still("A Parcel of Art Supplies", "SealedBox");
                meeting.Insert(box + 1, Still("Lin Wan Opens the Box", "06"));
                Pages = meeting.ToArray();
                Pages[Pages.Length - 1] = Still("A Brush at the Wrong Door", "09", "10", "11");
            }
            if (!DemoChapterFlow.UseLegacyValidation) {
                var diary = Still("Diary", "Diary5", "Diary4", "Diary3", "Diary2", "Diary1");
                if (act.Id == "conflict")
                    Pages = new[] { Still("Unread Messages", "26"), Still("At Odds", "27"), diary };
                if (act.Id == "argument") Pages = new[] { Still("At Odds", "27"), diary };
                // Chapter 6 reads as two comic sequences instead of mixed stills, films and buttons.
                if (act.Id == "growth") Pages = new[] { Comic("Growing Apart", ChapterComics.Growth, "28") };
                if (act.Id == "reunion") Pages = new[] { Comic("Meeting Again", ChapterComics.Reunion, "33A") };
            }
            // Each note on the fridge opens one memory as a comic sequence (fish → cake → dress).
            if (DailyFridge) Pages = new[] {
                Still("The First Note", "14", "15"),
                Still("The Fridge", "FridgeClean"),
                Comic("Watching the Fish", ChapterComics.DailyFish, "13"),
                Still("The Fridge", "FridgeClean"),
                Comic("Getting Ready", ChapterComics.DailyCake, "18"),
                Still("The Fridge", "FridgeClean"),
                Comic("Trying On a Dress", ChapterComics.DailyDress, "20")
            };
            LeanTween.init(2000);
            if (Camera.main != null) Camera.main.backgroundColor = Paper;
            var canvas = new GameObject("Chapter play", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1600, 900);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Comic input", typeof(EventSystem), typeof(StandaloneInputModule));

            var paper = canvas.GetComponent<RectTransform>().gameObject.AddComponent<Image>();
            paper.color = Paper;
            if (!DemoChapterFlow.UseLegacyValidation) canvas.AddComponent<ReadingSurface>().Chapter = this;
            var page = GameArt.Rect("Paper layout", canvas.transform, Vector2.zero, new Vector2(1600, 900));
            chapterInput = page.gameObject.AddComponent<CanvasGroup>();
            panels = GameArt.Rect("Page viewport", page, new Vector2(0, -4), new Vector2(1272, 694));
            panels.gameObject.AddComponent<RectMask2D>();
            title = HandText("Story beat", page, "", new Vector2(0, 383), new Vector2(620, 55), 36);
            number = HandText("Page number", page, "", new Vector2(0, -388), new Vector2(430, 40), 22);
            actionResult = HandText("Action result", page, "", new Vector2(0, -341), new Vector2(1050, 40), 20);
            GameArt.Button("comic-home", page, "Chapters", new Vector2(-590, 383), new Vector2(150, 48), Home, false, 22);
            previous = GameArt.Button("comic-previous", page, "↑ Back", new Vector2(-558, -388), new Vector2(150, 48), () => Move(-1), false, 22);
            next = GameArt.Button("comic-next", page, "Next ↓", new Vector2(558, -388), new Vector2(190, 48), Advance, false, 22);
            nextLabel = next.GetComponentInChildren<Text>();
            replay = GameArt.Button("comic-replay", page, "Replay", new Vector2(570, 383), new Vector2(120, 48), () => Show(index, 0), false, 22);
            GameArt.Button("comic-settings", page, "Settings", new Vector2(425, 383),
                new Vector2(110, 48), () => SetPaused(true), false, 22);
            var sound = gameObject.AddComponent<WanxiSound>();
            sound.Initialize(!DemoChapterFlow.UseLegacyValidation);
            void ApplyAudio() {
                sound.MusicVolume = GameSettings.Data.music;
                sound.EffectsVolume = GameSettings.Data.effects;
            }
            ApplyAudio();
            chapterSettings = ChapterSettings.Build(canvas.transform, () => SetPaused(false),
                () => DemoChapterFlow.EnterComic(act.Id), Home, ApplyAudio);
            foreach (var label in page.GetComponentsInChildren<Text>()) label.font = GameArt.ChineseHand;

            pop = gameObject.AddComponent<ChapterPopSound>();
            pop.Initialize();
            pageSound = gameObject.AddComponent<NotebookFoley>();
            pageSound.Initialize();
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.skipOnDrop = true;
            if (!DemoChapterFlow.UseLegacyValidation) {
                EscapeRouter.Register(this, EscapeRouter.PopupPriority, () => paused && !ChapterPause.IsPaused,
                    () => SetPaused(false));
                EscapeRouter.SetFallback(this, () => {
                    if (!ending && index >= 0 && (Intro == null || Intro.Finished))
                        InGameSettings.Toggle(Home);
                });
                ChapterPause.Changed += PausePlayback;
            }
            int chapterNumber = 0;
            if (!DemoChapterFlow.UseLegacyValidation) {
                switch (act.Id) {
                    case "meeting": chapterNumber = 2; break;
                    case "daily": chapterNumber = 4; break;
                    case "conflict": chapterNumber = 5; break;
                    case "growth": chapterNumber = 6; break;
                }
            }
            if (chapterNumber == 0) {
                Show(0, 0);
            } else {
                Intro = gameObject.AddComponent<ChapterOpening>();
                Intro.Build(canvas.transform, chapterNumber, () => Show(0, 0));
            }
        }

        IEnumerator Start() {
            if (!IsValidation) yield break;
            Application.runInBackground = true;
            for (int i = 0; i < Pages.Length; i++) {
                var spread = Pages[i];
                if (index != i || strip.childCount < 1) {
                    Application.Quit(2);
                    yield break;
                }
                if (spread.Clip != null) {
                    float deadline = Time.realtimeSinceStartup + 12f;
                    while ((movieImage == null || !movieImage.enabled) && Time.realtimeSinceStartup < deadline) yield return null;
                    if (movieImage == null || !movieImage.enabled) {
                        Debug.LogError("Chapter video failed: " + spread.Clip);
                        Application.Quit(3);
                        yield break;
                    }
                }
                if (spread.Art[0] == "27" && spread.Actions == null) {
                    float deadline = Time.realtimeSinceStartup + 6f;
                    while (VisibleMessageCount < 3 && Time.realtimeSinceStartup < deadline) yield return null;
                    if (VisibleMessageCount < 3) {
                        Debug.LogError("Chapter dialogue bubbles did not appear.");
                        Application.Quit(4);
                        yield break;
                    }
                }
                if (spread.Actions != null) {
                    if (next.interactable || actionButtons.Count == 0) { Application.Quit(5); yield break; }
                    Move(1);
                    if (index != i) { Application.Quit(5); yield break; }
                    while (!CanAdvance) {
                        var drag = strip.GetComponentInChildren<GalleryDrawingDrag>();
                        if (drag != null) {
                            var wall = actionButtons[1].transform;
                            var pointer = new PointerEventData(EventSystem.current) {
                                position = RectTransformUtility.WorldToScreenPoint(null, wall.position)
                            };
                            drag.OnBeginDrag(pointer);
                            drag.OnEndDrag(pointer);
                            if (!CanAdvance) {
                                Debug.LogError("Gallery drawing could not be dropped on the wall.");
                                Application.Quit(8);
                                yield break;
                            }
                        } else actionButtons[spread.Choice ? 1 : 0].onClick.Invoke();
                        yield return null;
                    }
                    if (!next.interactable || string.IsNullOrEmpty(actionResult.text)) {
                        Application.Quit(6);
                        yield break;
                    }
                }
                if (spread.Comparison) {
                    var left = strip.Find("Comic panel " + spread.Art[0]) as RectTransform;
                    var right = strip.Find("Comic panel " + spread.Art[1]) as RectTransform;
                    if (left == null || right == null || left.anchoredPosition.x >= right.anchoredPosition.x) {
                        Application.Quit(7);
                        yield break;
                    }
                }
                yield return new WaitForSecondsRealtime(.65f);
                while (Time.unscaledTime < pageChange) yield return null;
                if (i == Pages.Length - 1 || spread.Comparison) {
                    ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(
                        $"GameDemo/QA-StudioLife/chapter-{act.Id}-{i + 1}.png"));
                    yield return new WaitForSecondsRealtime(.25f);
                }
                if (i + 1 < Pages.Length) next.onClick.Invoke();
            }
            Debug.Log($"WANXI_CHAPTER_QA_PASS {act.Id}: {Pages.Length} scenes");
            if (++validationAct == Acts.Length) {
                Debug.Log("WANXI_COMIC_QA_PASS seven chapter cards, interactions, videos and ordered comparisons");
                Application.Quit(0);
            } else next.onClick.Invoke();
        }

        internal static bool IsValidation => Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-wanxi-comic-test");

        void Update() {
            if (DemoChapterFlow.UseLegacyValidation) return;
            if (Intro != null && !Intro.Finished) return;
            if (EscapeRouter.ConsumedThisFrame) return;
            if (paused || ending || index < 0) return;
            if (cutscene != null) return; // the comic sequence reads its own clicks, keys and wheel
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow)) Advance();
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) Move(-1);
            else Scroll(Input.mouseScrollDelta.y);
        }

        internal void Scroll(float delta) {
            int wheel = readingWheel.Read(delta);
            if (wheel < 0) Advance();
            else if (wheel > 0) Move(-1);
        }

        void SetPaused(bool value) {
            if (ending || paused == value || ChapterPause.IsPaused) return;
            PausePlayback(value);
            chapterSettings.Show(value);
        }

        void PausePlayback(bool value) {
            if (player == null || chapterInput == null) return;
            paused = value;
            if (value && fridge != null) fridge.CancelDrag();
            chapterInput.interactable = chapterInput.blocksRaycasts = !value;
            if (value) {
                resumeVideo = player.isPlaying;
                if (resumeVideo) player.Pause();
            } else if (resumeVideo) {
                resumeVideo = false;
                player.Play();
            }
        }

        IEnumerator WaitInChapter(float seconds) {
            while (paused || seconds > 0) {
                yield return null;
                if (!paused) seconds -= Time.unscaledDeltaTime;
            }
        }

        void Move(int direction) {
            if (paused || ending || Time.unscaledTime < pageChange || IsArgumentTiming && !CanAdvance || (direction < 0 && act.Id == "romance" && !DemoChapterFlow.UseLegacyValidation)) return;
            if (direction < 0 && readingPanels != null && revealed > 1) { Reveal(revealed - 1); return; }
            if ((DailyFridge && direction < 0) || index + direction < 0 || index + direction >= Pages.Length ||
                (direction > 0 && !CanAdvance)) return;
            pageSound.Play(.45f);
            Show(index + direction, direction);
        }

        void Advance() {
            if (paused || ending || !CanAdvance || Time.unscaledTime < pageChange) return;
            if (IsChat && sent < ChatWidths.Length) { SendMessageBeat(); return; }
            if (readingPanels != null && revealed < readingPanels.Count) { Reveal(revealed + 1); return; }
            if (index < Pages.Length - 1) { Move(1); return; }
            if (DemoChapterFlow.ContinueFrom(act.Id)) return;
            if (act.Id == "reunion" && !DemoChapterFlow.UseLegacyValidation) ShowEnding();
            else Home();
        }

        void ShowEnding() {
            TitleDesk.FinishStory();
            ending = true;
            StopVideo();
            if (sequence != null) StopCoroutine(sequence);
            chapterInput.gameObject.SetActive(false);
            var sheet = GameArt.Rect("Ending", chapterInput.transform.parent, Vector2.zero, new Vector2(800, 330));
            HandText("Ending title", sheet, "Dusk & Night", new Vector2(0, 80), new Vector2(660, 120), 55);
            var button = GameArt.Button("return", sheet, "Chapters", new Vector2(0, -74),
                new Vector2(240, 62), Home, true, 27);
            button.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
        }

        void Home() {
            StopCutscene();
            GameShell.ReturnToChapters = true;
            SceneManager.LoadScene("MainMenu");
        }

        void Show(int pageIndex, int direction) {
            if (sequence != null) StopCoroutine(sequence);
            StopVideo();
            StopCutscene();
            cutsceneDone = false;
            if (outgoing != null) {
                outgoing.gameObject.SetActive(false);
                Destroy(outgoing.gameObject);
                outgoing = null;
            }
            if (strip != null) {
                if (!DemoChapterFlow.UseLegacyValidation && direction != 0 && !GameSettings.Data.reduceMotion &&
                    !IsChat && !IsFridge && !IsArgumentTiming && !IsTape && Pages[pageIndex].Art[0] != "FridgeClean") {
                    outgoing = strip;
                    stripOpacity.interactable = stripOpacity.blocksRaycasts = false;
                } else {
                    strip.gameObject.SetActive(false);
                    Destroy(strip.gameObject);
                }
            }
            ResetReading();
            index = pageIndex;
            fridge = null;
            argument = null;
            noteIntroFinished = false;
            fridgeReadyToAdvance = false;
            VisibleMessageCount = 0;
            pageChange = Time.unscaledTime + (direction == 0 ? 0 : GameSettings.Duration(.29f));
            var spread = Pages[index];
            title.text = spread.Title;
            number.text = $"{act.Title}  ·  {index + 1}/{Pages.Length}";
            bool transition = act.Id == "romance" && !DemoChapterFlow.UseLegacyValidation;
            title.enabled = number.enabled = !transition;
            previous.gameObject.SetActive(!transition && !DailyFridge && !IsArgumentTiming);
            previous.interactable = index > 0;
            next.gameObject.SetActive(!transition && !IsFridge && !IsArgumentTiming);
            nextLabel.text = index == Pages.Length - 1 && (act.Id == "reunion" || DemoChapterFlow.UseLegacyValidation)
                ? "Finish" : "Next ↓";
            if (DailyFridge && index + 1 < Pages.Length && Pages[index + 1].Art[0] == "FridgeClean")
                nextLabel.text = "Back to the fridge";
            if (!actionStage.ContainsKey(index)) actionStage[index] = 0;
            next.interactable = CanAdvance;
            actionResult.text = "";
            replay.gameObject.SetActive(IsChat || spread.Clip != null || spread.Art[0] == "27" || IsDiary(spread));

            strip = GameArt.Rect("Page contents", panels, Vector2.zero, panels.sizeDelta);
            stripOpacity = strip.gameObject.AddComponent<CanvasGroup>();
            var frames = new List<Panel>();
            var art = spread.Art;
            if (IsChat) {
                BuildChat();
                return;
            } else if (IsCutscene) {
                frames.Add(AddPanel(art[0], Vector2.zero, new Vector2(1172, 654)));
                StartCutscene(spread);
            } else if (IsNoteIntro) {
                frames.Add(AddPanel("14", Vector2.zero, new Vector2(1172, 654)));
            } else if (IsTape) {
                var frame = AddPanel("SealedBox", new Vector2(0, 20), new Vector2(1120, 625), false);
                frames.Add(frame);
                var tear = frame.Art.gameObject.AddComponent<BoxTapeGesture>();
                tear.Build(frame.Art, tapeOpened,
                    () => !paused && !ending && Time.unscaledTime >= pageChange,
                    () => {
                        tapeOpened = true;
                        next.interactable = true;
                        pop.Pop(.42f);
                        Advance();
                    });
                if (!tapeOpened) actionResult.text = "Hold one end of the tape and slide along it to peel it off.";
                else actionResult.text = "Tape removed";
            } else if (IsFridge) {
                var frame = AddPanel("FridgeClean", new Vector2(0, 46), new Vector2(1080, 575), false);
                frames.Add(frame);
                fridge = strip.gameObject.AddComponent<FridgeMemory>();
                fridge.Build(frame.Art, fridgePlaced,
                    () => !paused && !ending && IsFridge && Time.unscaledTime >= pageChange,
                    () => paused, () => pop.Pop(.46f), () => {
                        fridgeReadyToAdvance = true;
                        Advance();
                    });
                actionResult.text = "Drag the items below onto the fridge.";
            } else if (spread.Actions != null) {
                var frame = AddPanel(art[0], new Vector2(0, 39), new Vector2(1040, 535), false);
                frames.Add(frame);
                BuildActions(spread, frame);
            } else if (!DemoChapterFlow.UseLegacyValidation && spread.Clip == null && art.Length > 1 && !IsDiary(spread)) {
                BuildReadingPanels(art, direction);
                return;
            } else if (art.Length == 1 || IsDiary(spread)) {
                frames.Add(AddPanel(art[0], Vector2.zero, new Vector2(1172, 654)));
            } else if (spread.Comparison) {
                frames.Add(AddPanel(art[0], new Vector2(-307, 0), new Vector2(590, 346)));
                frames.Add(AddPanel(art[1], new Vector2(307, 0), new Vector2(590, 346)));
            } else if (art.Length == 2) {
                frames.Add(AddPanel(art[0], new Vector2(-307, 24), new Vector2(590, 540)));
                frames.Add(AddPanel(art[1], new Vector2(307, -24), new Vector2(590, 540)));
            } else {
                frames.Add(AddPanel(art[0], new Vector2(-312, 0), new Vector2(580, 610)));
                frames.Add(AddPanel(art[1], new Vector2(304, 158), new Vector2(600, 292)));
                frames.Add(AddPanel(art[2], new Vector2(304, -158), new Vector2(600, 292)));
            }
            if (IsArgumentTiming) {
                argument = frames[0].ImageArea.gameObject.AddComponent<ArgumentTiming>();
                argument.Build(frames[0].ImageArea, () => paused || ending,
                    hint => actionResult.text = hint, () => Advance(), pop);
            }
            sequence = StartCoroutine(Perform(spread, frames, direction));
        }

        void BuildActions(Spread spread, Panel panel) {
            foreach (var button in actionButtons) {
                if (button == null) continue;
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            actionButtons.Clear();
            int stage = actionStage[index];
            int selected = spread.Choice && chosenAction.TryGetValue(index, out var choice) ? choice : stage - 1;
            if (selected >= 0) actionResult.text = spread.Actions[selected].Result;
            for (int n = Math.Min(selected, spread.Actions.Length - 1); n >= 0; n--) {
                if (spread.Actions[n].Art == null) continue;
                SetArt(panel.Art, spread.Actions[n].Art, panel.ImageArea.sizeDelta);
                break;
            }
            if (CanAdvance) return;
            if (spread.Choice) {
                for (int n = 0; n < spread.Actions.Length; n++)
                    AddAction(spread, panel, n, (n - (spread.Actions.Length - 1) * .5f) * 300);
            } else AddAction(spread, panel, stage, 0);
        }

        void AddAction(Spread spread, Panel panel, int action, float x) {
            bool hanging = spread.Art[0] == "32" && action == 1;
            void Apply() {
                if (paused || ending || CanAdvance || (!spread.Choice && action != actionStage[index])) return;
                pop.Pop(.42f);
                if (spread.Choice) chosenAction[index] = action;
                actionStage[index] = spread.Choice ? spread.Actions.Length : action + 1;
                next.interactable = CanAdvance;
                BuildActions(spread, panel);
            }
            var button = GameArt.Button("Story action " + action, strip, spread.Actions[action].Label,
                new Vector2(x, -270), new Vector2(270, 55), Apply, true, 22);
            button.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
            actionButtons.Add(button);
            if (spread.Art[0] == "06" && action < 3) {
                var position = new Vector2((action - 1) * 310, action == 1 ? -150 : -70);
                var tape = GameArt.Button("Box tape", panel.Frame, "Peel", position,
                    new Vector2(70, 57), Apply, true, 22);
                tape.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
                actionButtons.Add(tape);
            }
            if (!hanging) return;
            actionResult.text = "Drag the lily to the wall or click Hang the drawing.";
            var mount = GameArt.Button("Gallery wall", strip, "Hang here", new Vector2(480, 182),
                new Vector2(160, 75), Apply, true, 19);
            mount.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
            actionButtons.Add(mount);
            var drag = panel.Art.gameObject.AddComponent<GalleryDrawingDrag>();
            panel.Art.raycastTarget = true;
            drag.Setup(panel.Art, mount.transform as RectTransform, Apply);
        }

        Panel AddPanel(string id, Vector2 place, Vector2 size, bool framed = true) {
            var frame = GameArt.Rect("Comic panel " + id, strip, place, size);
            if (framed) {
                Paint("Paper shadow", frame, new Vector2(3, -5), size, new Color(.26f, .18f, .15f, .10f));
                Paint("Ink frame", frame, Vector2.zero, size, Edge);
                Paint("Paper mount", frame, Vector2.zero, size - Vector2.one * 3, GameArt.Hex("FFFDF8"));
            }
            var area = GameArt.Rect("Picture opening", frame, Vector2.zero, framed ? size - Vector2.one * 16 : size);
            var raw = GameArt.Rect("Original artwork", area, Vector2.zero, area.sizeDelta).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            SetArt(raw, id, area.sizeDelta);
            return new Panel { Frame = frame, Art = raw, ImageArea = area,
                Opacity = frame.gameObject.AddComponent<CanvasGroup>(), Home = place };
        }

        static void SetArt(RawImage target, string id, Vector2 bounds) {
            var texture = Resources.Load<Texture2D>(Root + id);
            if (texture == null) throw new InvalidOperationException("Missing comic art: " + id);
            target.texture = texture;
            target.rectTransform.sizeDelta = Fit(texture.width, texture.height, bounds);
            LocalizeArtwork(target, id);
        }

        // Keep the caption in the illustrated panel's own coordinates as the camera moves.
        static void LocalizeArtwork(RawImage target, string id) {
            var old = target.transform.Find("English caption");
            if (old != null) {
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
            }
            var size = target.rectTransform.sizeDelta;
            if (id == "03") {
                // Cover only the pencil production note below the cat with blank paper from the panel.
                var note = GameArt.Rect("English caption", target.transform,
                    new Vector2(0, -.17f * size.y), new Vector2(.40f * size.x, .22f * size.y));
                var paper = note.gameObject.AddComponent<RawImage>();
                paper.texture = target.texture;
                paper.uvRect = new Rect(.3f, .76f, .40f, .22f);
                paper.raycastTarget = false;
                return;
            }
            if (id == "ExpoLin") {
                // Turn the first I of DISIGN into an E, keeping the hand-drawn top and bottom strokes.
                // Positions are in the 1840 x 1035 illustration, measured from the top left.
                var sign = GameArt.Rect("English caption", target.transform, Vector2.zero, new Vector2(1840, 1035));
                sign.localScale = Vector3.one * (size.x / 1840f);
                void Stroke(string name, float x, float y, float width, float height, float angle, Color color) {
                    var rect = GameArt.Rect(name, sign, new Vector2(x - 920, 517.5f - y), new Vector2(width, height));
                    rect.localEulerAngles = new Vector3(0, 0, angle);
                    var line = rect.gameObject.AddComponent<Image>();
                    line.color = color;
                    line.raycastTarget = false;
                }
                Stroke("Wall", 1327, 326, 21, 87, 0, GameArt.Hex("F5C2A7"));
                var ink = GameArt.Hex("CFA38D");
                Stroke("Stem", 1312, 329, 12, 101, 10, ink);
                Stroke("Middle arm", 1330, 323, 43, 12, 15, ink);
                return;
            }
            bool phone = id == "PhoneMessage";
            if (!phone && !id.StartsWith("Diary", StringComparison.Ordinal)) return;
            var center = phone ? new Vector2(535, 118) : new Vector2(180, 70);
            var offset = new Vector2((center.x / 804 - .5f) * size.x, (.5f - center.y / 452) * size.y);
            var layer = GameArt.Rect("English caption", target.transform, offset,
                phone ? new Vector2(262, 58) : new Vector2(120, 30));
            layer.localScale = Vector3.one * (size.x / 804);
            if (phone) {
                layer.localEulerAngles = new Vector3(0, 0, 24.2f);
                // Cover the tallest printed strokes while keeping the English baseline unchanged.
                var paper = GameArt.Rect("Message background", layer, Vector2.up, new Vector2(262, 64))
                    .gameObject.AddComponent<Image>();
                paper.color = GameArt.Hex("FFE7DA");
                paper.raycastTarget = false;
            } else {
                // Borrow the adjacent blank portion of the same ruled line.
                var paper = layer.gameObject.AddComponent<RawImage>();
                paper.texture = target.texture;
                paper.uvRect = new Rect(242f / 804, 1 - 85f / 452, 120f / 804, 30f / 452);
                paper.raycastTarget = false;
            }
            var label = HandText("Ink", layer, phone ? "Xia Xi: Amazing!" : "MM / DD",
                Vector2.zero, layer.sizeDelta, phone ? 26 : 20);
            if (phone) label.color = GameArt.Hex("B48672");
            label.raycastTarget = false;
        }

        static Vector2 Fit(float width, float height, Vector2 bounds) {
            float scale = Mathf.Min(bounds.x / width, bounds.y / height);
            return new Vector2(width * scale, height * scale);
        }

        IEnumerator Perform(Spread spread, List<Panel> frames, int direction) {
            bool reduced = GameSettings.Data.reduceMotion;
            if (spread.Art[0] == "PhoneMessage") {
                // The backlight and notification share the exact camera framing of the sleeping phone.
                stripOpacity.alpha = 1;
                if (outgoing != null) { Destroy(outgoing.gameObject); outgoing = null; }
                yield return NotifyPhone();
                yield break;
            }
            if (!reduced) {
                float age = 0;
                float duration = .4f + (frames.Count - 1) * .105f;
                do {
                    float turn = Mathf.Clamp01(age / .33f);
                    bool centered = spread.Comparison && CenterComparisons || spread.Art[0].StartsWith("Phone");
                    strip.anchoredPosition = centered || outgoing != null ? Vector2.zero :
                        new Vector2(direction * 100 * Mathf.Pow(1 - turn, 3), 0);
                    if (outgoing != null) outgoing.GetComponent<CanvasGroup>().alpha = 1 - turn * turn;
                    stripOpacity.alpha = Mathf.SmoothStep(0, 1, turn);
                    for (int i = 0; i < frames.Count; i++) {
                        var panel = frames[i];
                        float reveal = Mathf.Clamp01((age - i * .105f) / .38f);
                        panel.Opacity.alpha = Mathf.SmoothStep(0, 1, reveal);
                        panel.Frame.anchoredPosition = centered ? panel.Home : panel.Home + Vector2.down * (28 * Mathf.Pow(1 - reveal, 3));
                    }
                    yield return null;
                    while (paused) yield return null;
                    age += Time.unscaledDeltaTime;
                } while (age < duration);
            }
            strip.anchoredPosition = Vector2.zero;
            stripOpacity.alpha = 1;
            foreach (var panel in frames) {
                panel.Opacity.alpha = 1;
                panel.Frame.anchoredPosition = panel.Home;
            }

            if (outgoing != null) {
                outgoing.gameObject.SetActive(false);
                Destroy(outgoing.gameObject);
                outgoing = null;
            }
            if (spread.Actions != null) yield break;
            if (act.Id == "romance" && !DemoChapterFlow.UseLegacyValidation) {
                yield return WaitInChapter(GameSettings.Data.reduceMotion ? .30f : 1.55f);
                while (paused || Time.unscaledTime < pageChange) yield return null;
                sequence = null;
                Advance();
                yield break;
            }
            if (IsNoteIntro) {
                yield return WaitInChapter(.85f);
                SetArt(frames[0].Art, "15", frames[0].ImageArea.sizeDelta);
                yield return WaitInChapter(.95f);
                noteIntroFinished = true;
                sequence = null;
                Advance();
            } else if (spread.Art[0] == "27" && !IsArgumentTiming) yield return Messages(frames[0]);
            else if (IsDiary(spread)) {
                for (int i = 1; i < spread.Art.Length; i++) {
                    yield return WaitInChapter(.48f);
                    SetArt(frames[0].Art, spread.Art[i], frames[0].ImageArea.sizeDelta);
                }
                diaryFinished = true;
                next.interactable = true;
            }
            else if (spread.Clip != null && !reduced) yield return PlayClip(spread.Clip, frames[spread.VideoPanel]);
        }

        IEnumerator PlayClip(string id, Panel panel) {
            var clip = Resources.Load<VideoClip>(Root + id);
            if (clip == null) yield break;
            int width = (int)clip.width, height = (int)clip.height;
            if (width < 1 || height < 1) yield break;
            var area = Fit(width, height, panel.ImageArea.sizeDelta);
            movieTarget = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            player.clip = clip;
            player.targetTexture = movieTarget;
            player.Prepare();
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!player.isPrepared && Time.realtimeSinceStartup < deadline) yield return null;
            if (!player.isPrepared) { StopVideo(); yield break; }
            movieImage = GameArt.Rect("Team animation", panel.ImageArea, Vector2.zero, area).gameObject.AddComponent<RawImage>();
            movieImage.texture = movieTarget;
            movieImage.raycastTarget = false;
            movieImage.enabled = false;
            while (paused) yield return null;
            deadline = Time.realtimeSinceStartup + 4f;
            player.Play();
            while (player.frame < 0 && Time.realtimeSinceStartup < deadline) yield return null;
            if (player.frame < 0) { StopVideo(); yield break; }
            movieImage.enabled = true;
            yield return null;
            // Keep the final frame in the panel so readers control when the story moves on.
        }

        void StopVideo() {
            if (player == null) return;
            player.Stop();
            player.targetTexture = null;
            player.clip = null;
            if (movieImage != null) {
                movieImage.enabled = false;
                Destroy(movieImage.gameObject);
                movieImage = null;
            }
            if (movieTarget != null) {
                movieTarget.Release();
                Destroy(movieTarget);
                movieTarget = null;
            }
        }

        IEnumerator Messages(Panel panel) {
            string[] glyphs = { "…", "？", "……", "？！", "！", "……", "……", "…" };
            float[] beats = { .48f, .62f, .48f, .37f, .29f, .30f, .45f, .54f };
            var bubbles = new Queue<RectTransform>();
            bool reduced = GameSettings.Data.reduceMotion;
            for (;;) {
                for (int i = 0; i < glyphs.Length; i++) {
                    yield return WaitInChapter(beats[i]);
                    bool left = i % 2 == 0;
                    int slot = (i / 2) % 3;
                    var position = new Vector2(left ? -122 - slot * 22 : 122 + slot * 22, 194 - slot * 67);
                    var bubble = GameArt.Rect("Message " + (left ? "left" : "right"), panel.ImageArea, position, new Vector2(142, 53));
                    Paint("Shadow", bubble, new Vector2(3, -4), bubble.sizeDelta, new Color(.28f, .19f, .16f, .14f));
                    Paint("Bubble outline", bubble, Vector2.zero, bubble.sizeDelta, GameArt.Hex("896B62"));
                    Paint("Paper inside", bubble, Vector2.zero, bubble.sizeDelta - Vector2.one * 3,
                        left ? GameArt.Hex("F8F0E4") : GameArt.Hex("F1DED8"));
                    var tail = Paint("Message tail", bubble, new Vector2(left ? -69 : 69, -11), new Vector2(13, 13), GameArt.Hex("896B62"));
                    tail.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
                    tail.transform.SetSiblingIndex(1);
                    HandText("Unread punctuation", bubble, glyphs[i], Vector2.zero, bubble.sizeDelta, 31);
                    bubbles.Enqueue(bubble);
                    if (bubbles.Count > 5) Retire(bubbles.Dequeue(), reduced);
                    VisibleMessageCount = bubbles.Count;
                    if (!reduced) {
                        bubble.localScale = Vector3.one * .6f;
                        LeanTween.scale(bubble.gameObject, Vector3.one, .29f).setEaseOutBack().setIgnoreTimeScale(true);
                    }
                    pop.Pop(.30f + i * .025f);
                }
                yield return WaitInChapter(1.45f);
                while (bubbles.Count > 0) Retire(bubbles.Dequeue(), reduced);
                VisibleMessageCount = 0;
                if (reduced) yield break;
                yield return WaitInChapter(.9f);
            }
        }

        static void Retire(RectTransform bubble, bool reduced) {
            LeanTween.cancel(bubble.gameObject);
            if (reduced) { Destroy(bubble.gameObject); return; }
            var opacity = bubble.gameObject.AddComponent<CanvasGroup>();
            LeanTween.alphaCanvas(opacity, 0, .22f).setIgnoreTimeScale(true).setOnComplete(() => {
                if (bubble != null) Destroy(bubble.gameObject);
            });
        }

        static Text HandText(string name, Transform parent, string value, Vector2 position, Vector2 size, int points) {
            var text = GameArt.Text(name, parent, value, position, size, points, GameArt.Hex("574844"));
            text.font = GameArt.ChineseHand;
            return text;
        }

        static Image Paint(string name, Transform parent, Vector2 position, Vector2 size, Color color) {
            var image = GameArt.Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        void OnDestroy() {
            ChapterPause.Changed -= PausePlayback;
            StopVideo();
            StopCutscene();
        }

        // Comic sequence over the whole screen; when it ends the chapter moves straight on.
        void StartCutscene(Spread spread) {
            int page = index;
            Action done = () => {
                cutscene = null;
                if (this == null || index != page) return;
                cutsceneDone = true;
                next.interactable = CanAdvance;
                Advance();
            };
            if (ChapterComics.Reel(spread.Cutscene, out var reel)) {
                cutscene = ComicReel.Play(reel, done);
                return;
            }
            var player = Wanxi.ComicTemplate.ComicCutscenePlayer.Play(ChapterComics.Load(spread.Cutscene), done);
            player.Decorate = (host, panel) => LocalizeArtwork(host, panel.id);
            cutscene = player;
        }

        void StopCutscene() {
            if (cutscene == null) return;
            var running = cutscene as Component;
            cutscene = null;
            if (running != null) Destroy(running.gameObject);
        }

        internal Wanxi.ComicTemplate.IComicSequence Cutscene => cutscene;
    }

    sealed class GalleryDrawingDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler {
        RawImage picture;
        RectTransform target;
        Action mount;
        RawImage preview;

        public void Setup(RawImage source, RectTransform wall, Action finish) {
            picture = source;
            target = wall;
            mount = finish;
        }

        public void OnBeginDrag(PointerEventData eventData) {
            if (target == null) return;
            preview = GameArt.Rect("Drawing in hand", target.parent, Vector2.zero, new Vector2(200, 112))
                .gameObject.AddComponent<RawImage>();
            preview.texture = picture.texture;
            preview.uvRect = new Rect(.31f, .28f, .34f, .43f);
            preview.raycastTarget = false;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData) {
            if (preview != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)preview.transform.parent, eventData.position, eventData.pressEventCamera, out var point))
                preview.rectTransform.anchoredPosition = point;
        }

        public void OnEndDrag(PointerEventData eventData) {
            if (preview != null) Destroy(preview.gameObject);
            if (target != null && RectTransformUtility.RectangleContainsScreenPoint(
                target, eventData.position, eventData.pressEventCamera)) mount();
        }
    }
}

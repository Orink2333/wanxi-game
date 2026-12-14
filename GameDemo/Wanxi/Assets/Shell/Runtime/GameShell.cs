using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityScreenNavigator.Runtime.Core.Page;
using UnityScreenNavigator.Runtime.Core.Shared;
using Wanxi.Demo;

namespace Wanxi.Game {
    public sealed class GameShell : MonoBehaviour {
        public static GameShell Instance {get;private set;}
        internal static bool ReturnToChapters { get; set; }
        public string ActivePage {get;private set;}="loading";
        public PageContainer Navigator {get;private set;}
        public ChapterCatalog Chapters {get;private set;}
        public WatchFocus Watch {get;private set;}
        public PhotoFocus Photos {get;private set;}
        internal TitleDesk Layout {get; private set;}
        public bool Ready=>(Layout==null||!Layout.Focused)&&(Photos==null||!Photos.IsOpen)&&(Watch==null||!Watch.IsOpen)&&Navigator!=null&&!Navigator.IsInTransition&&ActivePage!="loading"&&(opening==null||opening.Finished)&&(settingsMovie==null||!settingsMovie.Busy)&&!closingSettings;
        public string SettingsCategory => panel?.SettingsCategory ?? "audio";
        public bool SettingsTransition {get;private set;}
        public readonly Dictionary<string,Button> Buttons=new Dictionary<string,Button>();
        public readonly Dictionary<string,Slider> Sliders=new Dictionary<string,Slider>();
        Canvas canvas;
        RectTransform book;
        WanxiSound sound;
        bool launching;
        OpeningSequence opening;
        SettingsPanel panel;
        NotebookMovie settingsMovie;
        bool closingSettings;
        // Unity remembers the last player size, including low-resolution QA runs.
        // Keep the test sizes intact and resolve the actual monitor for normal play.
        internal static void ApplyDisplayMode() {
            if (GameSettings.Testing || TitleDesk.Testing || ComicPreview.IsValidation) return;
            var display = Screen.mainWindowDisplayInfo;
            if (GameSettings.Data.fullscreen) {
                int width = display.width > 0 ? display.width : Display.main.systemWidth;
                int height = display.height > 0 ? display.height : Display.main.systemHeight;
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            } else {
                // Leave space for the window frame on smaller desktops.
                var work = display.workArea;
                float scale = work.width > 0 && work.height > 0
                    ? Mathf.Min(1f, (work.width - 32f) / 1600f, (work.height - 80f) / 900f)
                    : 1f;
                Screen.SetResolution(Mathf.RoundToInt(1600 * scale), Mathf.RoundToInt(900 * scale), FullScreenMode.Windowed);
            }
        }
        void Awake() {
            Instance=this;GameSettings.Load();EscapeRouter.SetFallback(this,Back);Application.targetFrameRate=60;Application.runInBackground=GameSettings.Testing||TitleDesk.Testing;
            ApplyDisplayMode();
            LeanTween.init(2000);Camera.main.backgroundColor=GameArt.Hex("FCE9E2");
            sound=gameObject.AddComponent<WanxiSound>();sound.Initialize(!GameSettings.Testing);sound.Mood("roof","stay");ApplyAudio();
            Chapters=Resources.Load<ChapterCatalog>("GameConfig/Chapters");
            var c=new GameObject("Wanxi Game UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=c.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
            var s=c.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1600,900);s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            book=GameArt.Rect("Game pages",c.transform,Vector2.zero,new Vector2(1600,900));book.gameObject.SetActive(false);Navigator=book.gameObject.AddComponent<PageContainer>();JsonUtility.FromJsonOverwrite("{\"_name\":\"WanxiMainNavigation\"}",Navigator);book.gameObject.SetActive(true);
            if(FindObjectOfType<EventSystem>()==null)new GameObject("UI input",typeof(EventSystem),typeof(StandaloneInputModule));
            if(GameSettings.Testing&&FindObjectOfType<StoryboardRuntimeQA>()==null) {var qa=new GameObject("Storyboard validation");DontDestroyOnLoad(qa);qa.AddComponent<StoryboardRuntimeQA>();}
        }
        IEnumerator Start() {
            yield return Navigator.Push("Pages/Home", false, pageId: "home");
            yield return null;
            Debug.Log($"WANXI_DISPLAY {Screen.fullScreenMode} render={Screen.width}x{Screen.height} display={Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height} hoverLabels={HomeHover.ShowLabels}");
            SettingsDeskCache.Prepare();
            Navigator.Preload("Pages/Settings");
            if (ReturnToChapters) {
                ReturnToChapters = false;
                GameSfx.Play("return_to_chapters", .24f);
                opening.Complete();
                yield return Navigator.Push("Pages/Chapters", false);
            }
            if (ComicPreview.IsValidation) yield return TestComicEntry();
            if (TitleDesk.Testing) yield return TitleDeskSmoke.Run(this);
        }
        IEnumerator TestComicEntry() {
            while (!Ready) yield return null;
            if (ActivePage != "chapters") Buttons["start"].onClick.Invoke();
            while (ActivePage != "chapters" || !Ready) yield return null;
            if (ComicPreview.ValidationChapter == "meeting") {
                yield return new WaitForSecondsRealtime(.45f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("GameDemo/QA-StudioLife/chapter-grid.png"));
                yield return new WaitForSecondsRealtime(.25f);
            }
            Buttons["chapter-" + ComicPreview.ValidationChapter].onClick.Invoke();
        }
        void RefreshMotion(){foreach(var page in book.GetComponentsInChildren<NarrativePage>(true))page.RefreshMotion();}
        public void Push(string name){if(!Ready||launching)return;if (name == "Chapters") { GameSfx.Play("ui_click", .25f); GameSfx.Play("chapter_board_open", .22f); }
            SettingsTransition=name=="Settings";RefreshMotion();Navigator.Push("Pages/"+name,true);}
        public void Back(){if(!Ready||launching)return;if(ActivePage=="settings"&&settingsMovie!=null){StartCoroutine(CloseSettings());return;}RefreshMotion();if(Navigator.OrderedPagesIds.Count>1){GameSfx.Play("ui_click", .25f);Navigator.Pop(true);}}
        IEnumerator CloseSettings(){closingSettings=true;yield return settingsMovie.Close();SettingsTransition=true;RefreshMotion();yield return Navigator.Pop(true);SettingsTransition=false;closingSettings=false;}
        public void PageEntered(string kind){ActivePage=kind;SettingsTransition=false;}
        public void BuildPage(NarrativePage page) {
            var rt=(RectTransform)page.transform;
            if(page.kind=="home")BuildHome(rt);
            else if(page.kind=="settings")BuildSettings(rt);
            else BuildChapters(rt);
        }
        Button B(string key,Transform parent,string label,Vector2 p,Vector2 size,Action action,bool art=true,int fs=26) {var b=GameArt.Button(key,parent,label,p,size,action,art,fs);Buttons[key]=b;return b;}
        void BuildHome(Transform page) {
            var desk=page.gameObject.AddComponent<HomeDesk>();desk.Build(page);
            var controls=GameArt.Rect("Home controls",page,Vector2.zero,new Vector2(1600,900));var menu=controls.gameObject.AddComponent<CanvasGroup>();
            var start=B("start",controls,"START",new Vector2(-20,-165),new Vector2(360,85),()=>Push("Chapters"),false,32);start.GetComponentInChildren<Text>().font=GameArt.Hand;
            var settings=B("settings",controls,"SETTINGS",new Vector2(-20,-275),new Vector2(360,85),()=>Push("Settings"),false,29);settings.GetComponentInChildren<Text>().font=GameArt.Hand;
            B("quit",controls,"Quit",new Vector2(650,-406),new Vector2(160,35),()=>Application.Quit(),false,17);
            if (TitleDesk.UseLayers) {
                Layout=page.gameObject.AddComponent<TitleDesk>();
                Layout.Build(desk, controls);
            } else {
                HomeHotspot("home-notebook",page,desk,0,()=>Push("Settings"));
                HomeHotspot("home-watch",page,desk,9,()=>Watch.Open());
                HomeHotspot("home-lin-photo",page,desk,1,()=>Photos.Open(0));
                HomeHotspot("home-xia-photo",page,desk,8,()=>Photos.Open(1));
                HomeHotspot("home-lily-paper",page,desk,HomeLayout.LilyPaperIndex,()=>Photos.OpenLily());
            }
            opening=controls.gameObject.AddComponent<OpeningSequence>();opening.Build(page,menu,desk);
            if(Layout!=null)return;
            Watch=page.gameObject.AddComponent<WatchFocus>();Watch.Build(desk);
            Photos=page.gameObject.AddComponent<PhotoFocus>();Photos.Build(desk);
        }
        void HomeHotspot(string key,Transform page,HomeDesk desk,int index,Action action){
            var region=HomeLayout.Regions[index];Vector2 lo=region.points[0],hi=lo;foreach(var v in region.points){lo=Vector2.Min(lo,v);hi=Vector2.Max(hi,v);}var center=(lo+hi)*.5f;
            var rt=GameArt.Rect(key,page,new Vector2((center.x-920)*1600/1840,(517.5f-center.y)*1600/1840),(hi-lo)*1600/1840);
            var hit=rt.gameObject.AddComponent<Image>();hit.color=Color.clear;var filter=rt.gameObject.AddComponent<DeskHotspot>();filter.Desk=desk.Background.rectTransform;filter.Home=desk;filter.Region=region;
            var button=rt.gameObject.AddComponent<Button>();button.transition=Selectable.Transition.None;button.onClick.AddListener(()=>action());Buttons[key]=button;
        }
        void BuildChapters(Transform page) {
            PinnedPhoto.Board(page);
            var back=B("chapters-back",page,"Back",new Vector2(-607,359),new Vector2(160,52),Back,false,24);
            SuppliedIcons.Draw(DeskIcon.Left,back.transform,new Vector2(-64,0),20);
            back.GetComponentInChildren<Text>().gameObject.AddComponent<CenterPlaqueText>();
            B("chapters-settings",page,"Settings",new Vector2(607,359),new Vector2(170,52),()=>Push("Settings"),false,24).GetComponentInChildren<Text>().gameObject.AddComponent<CenterPlaqueText>();
            foreach (var entry in Chapters.chapters) {
                if (!entry.playable) continue;
                if (entry.id == "studio")
                    BuildChapterCard(page, 1, entry, "Swift", "StudioLife/seated");
                else if (entry.id == "flower")
                    BuildChapterCard(page, 3, entry, "Freesia", "ChapterCovers/flower-chapter");
            }
            foreach (var act in ComicPreview.Acts) {
                if (ComicPreview.IsValidation || act.Id == "meeting") {
                    BuildChapterCard(page, act.Number, act.Entry, act.Title, act.Cover, act);
                } else if (act.Id == "daily") {
                    BuildChapterCard(page, 4, act.Entry, "Romance", act.Cover, act);
                } else if (act.Id == "conflict") {
                    BuildChapterCard(page, 5, act.Entry, "Tide", act.Cover, act);
                } else if (act.Id == "growth") {
                    BuildChapterCard(page, 6, act.Entry, "Echo", "ComicPreview/ExpoLin", act);
                }
            }
        }
        void BuildChapterCard(Transform page, int number, ChapterEntry entry, string title, string cover,
            ComicPreview.Act act = null) {
            string key = "chapter-" + entry.id;
            var photo = PinnedPhoto.Create(page, key, number, title);
            var card = photo.GetComponent<Button>();
            Buttons[key] = card;
            card.onClick.AddListener(() => {
                if (launching || !Ready) return;
                ComicPreview.SelectedAct = act;
                StartChapter(entry, photo);
            });

            string imageName = entry.id == "flower" ? "Current storyboard chapter cover" : title + " · Cover";
            var preview = GameArt.Rect(imageName, photo.Print, new Vector2(0, 13), new Vector2(360, 202.5f))
                .gameObject.AddComponent<RawImage>();
            preview.texture = Resources.Load<Texture2D>(cover);
            preview.raycastTarget = false;
            if (entry.id == "flower") preview.uvRect = new Rect(250f / 1600, 1 - 775f / 900, 1100f / 1600, 625f / 900);
            photo.FinishPrint();

        }
        void BuildSettings(Transform page) {
            panel = new SettingsPanel();
            settingsMovie = panel.Build(page, Buttons, Sliders, Back, ApplyAudio, () => Ready);
        }
        void ApplyAudio(){sound.MusicVolume=GameSettings.Data.music;sound.EffectsVolume=GameSettings.Data.effects;}
        public void StartChapter(ChapterEntry entry, PinnedPhoto photo=null){if(launching||!Ready)return;launching=true;TitleDesk.Visit(entry.id);StartCoroutine(LoadChapter(entry.scene,photo));}
        IEnumerator LoadChapter(string scene,PinnedPhoto photo){if(photo!=null){GameSfx.Play("photo_pin_lift", .32f);yield return photo.Release();GameSfx.Play("photo_confirm", .27f);}var cg=book.GetComponent<CanvasGroup>();LeanTween.alphaCanvas(cg,0,GameSettings.Duration(.45f));yield return new WaitForSecondsRealtime(GameSettings.Duration(.48f));SceneManager.LoadScene(scene);}
        public Vector2 ControlScreen(string key){var t=Buttons[key].transform;return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,t.position);}
        public Vector2 SliderScreen(string key,float fraction){var r=(RectTransform)Sliders[key].transform;return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,r.TransformPoint(new Vector2(Mathf.Lerp(-r.rect.width*.5f,r.rect.width*.5f,fraction),0)));}
        void Update(){if(Input.GetKeyDown(KeyCode.F11)){GameSettings.Data.fullscreen=!Screen.fullScreen;ApplyDisplayMode();GameSettings.Save();}}
    }
}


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
        public string SettingsCategory {get;private set;}="audio";
        public bool SettingsTransition {get;private set;}
        public readonly Dictionary<string,Button> Buttons=new Dictionary<string,Button>();
        public readonly Dictionary<string,Slider> Sliders=new Dictionary<string,Slider>();
        Canvas canvas;
        RectTransform book;
        WanxiSound sound;
        bool launching;
        OpeningSequence opening;
        NotebookCategoryTurn categoryTurn;
        NotebookMovie settingsMovie;bool closingSettings;
        readonly Dictionary<string,GameObject> settingsGroups=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Text> settingTabs=new Dictionary<string,Text>();
        // Unity remembers the last player size, including low-resolution QA runs.
        // Keep the test sizes intact and resolve the actual monitor for normal play.
        void ApplyDisplayMode() {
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
        public void Push(string name){if(!Ready||launching)return;SettingsTransition=name=="Settings";RefreshMotion();Navigator.Push("Pages/"+name,true);}
        public void Back(){if(!Ready||launching)return;if(ActivePage=="settings"&&settingsMovie!=null){StartCoroutine(CloseSettings());return;}RefreshMotion();if(Navigator.OrderedPagesIds.Count>1)Navigator.Pop(true);}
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
                var hover=page.gameObject.AddComponent<HomeHover>();hover.Build(desk, glowOnly: true);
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
            if(HomeHover.Instance!=null)HomeHover.Instance.Track(rt.gameObject,index);
        }
        void BuildChapters(Transform page) {
            StoryArt.Image("settings-quiet",page,Vector2.zero,new Vector2(1600,900),"Quiet chapter notebook");
            GameArt.Text("chapter heading",page,"Choose a Chapter",new Vector2(0,320),new Vector2(800,65),40);
            var back=B("chapters-back",page,"Back",new Vector2(-485,312),new Vector2(180,50),Back,false,21);SuppliedIcons.Draw(DeskIcon.Left,back.transform,new Vector2(-61,0),30);
            B("chapters-settings",page,"Settings",new Vector2(480,312),new Vector2(150,50),()=>Push("Settings"),false,21);
            foreach (var entry in Chapters.chapters) {
                if (!entry.playable) continue;
                if (entry.id == "studio")
                    BuildChapterCard(page, 1, entry, "Lin Wan Lives Alone", "StudioLife/01-room-background");
                else if (entry.id == "flower")
                    BuildChapterCard(page, 3, entry, "Growing Closer", "ChapterCovers/flower-chapter");
            }
            foreach (var act in ComicPreview.Acts) {
                if (ComicPreview.IsValidation || act.Id == "meeting") {
                    BuildChapterCard(page, act.Number, act.Entry, act.Title, act.Cover, act);
                } else if (act.Id == "daily") {
                    BuildChapterCard(page, 4, act.Entry, "Everyday Joys", act.Cover, act);
                } else if (act.Id == "conflict") {
                    BuildChapterCard(page, 5, act.Entry, "The Argument", act.Cover, act);
                } else if (act.Id == "growth") {
                    BuildChapterCard(page, 6, act.Entry, "Apart, Then Together", "ComicPreview/ExpoLin", act);
                }
            }
        }
        void BuildChapterCard(Transform page, int number, ChapterEntry entry, string title, string cover,
            ComicPreview.Act act = null) {
            int slot = number - 1;
            var center = new Vector2((slot % 3 - 1) * 358, ComicPreview.IsValidation ? 191-slot/3*196 : 135-slot/3*224);
            var card = B("chapter-" + entry.id, page, "", center, new Vector2(324, 181), () => {
                ComicPreview.SelectedAct = act;
                StartChapter(entry);
            }, false);
            card.GetComponent<Image>().color = new Color(.99f, .965f, .935f, .94f);
            bool studio = entry.id == "studio";
            string imageName = entry.id == "flower" ? "Current storyboard chapter cover" : title + " · Cover";
            var preview = GameArt.Rect(imageName, card.transform, new Vector2(0, 16), new Vector2(246, 138))
                .gameObject.AddComponent<RawImage>();
            preview.texture = Resources.Load<Texture2D>(cover);
            preview.raycastTarget = false;
            if (entry.id == "flower") preview.uvRect = new Rect(250f / 1600, 1 - 775f / 900, 1100f / 1600, 625f / 900);
            if (studio) BuildStudioCover(preview.rectTransform);
            var label = GameArt.Text("chapter title", card.transform, $"{number:00}  {title}",
                new Vector2(0, -68), new Vector2(310, 35), 22);
            label.font = GameArt.ChineseHand;
            label.raycastTarget = false;
        }
        static void BuildStudioCover(RectTransform preview){
            preview.gameObject.AddComponent<RectMask2D>();
            var scene=GameArt.Rect("Lin in her studio cover",preview,Vector2.zero,new Vector2(1440,810));scene.localScale=Vector3.one*(preview.sizeDelta.x/1440);
            StudioArt.Draw("chair",scene,new Vector2(70,-170),200);
            StudioArt.Draw("lin-work",scene,new Vector2(70,100),315,"In-game Lin chapter portrait");
            StudioArt.Draw("desk",scene,new Vector2(-40,-205),760);
            StudioArt.Draw("lamp-on",scene,new Vector2(-320,-12),150);
            StudioArt.Draw("book-open",scene,new Vector2(40,-65),175);
            StudioArt.Draw("cup",scene,new Vector2(255,-40),58);
            StudioArt.Draw("note",scene,new Vector2(290,230),102).transform.SetAsFirstSibling();
        }
        void BuildSettings(Transform page) {
            var backdrop=page;
            var content=GameArt.Rect("Notebook controls",page,Vector2.zero,new Vector2(1600,900));var ink=content.gameObject.AddComponent<CanvasGroup>();page=content;
            GameArt.Text("settings heading",page,"SETTINGS",new Vector2(0,300),new Vector2(800,65),40,null,TextAnchor.MiddleCenter,true);
            var back=B("settings-back",page,"Back",new Vector2(-478,300),new Vector2(180,50),()=>{GameSettings.Save();Back();},false,21);SuppliedIcons.Draw(DeskIcon.Left,back.transform,new Vector2(-61,0),30);
            Buttons["settings-close"]=SuppliedIcons.Button("settings-close",DeskIcon.Close,page,new Vector2(525,300),36,()=>{GameSettings.Save();Back();});
            settingsGroups.Clear();settingTabs.Clear();
            string[] ids={"display","audio","reading"},labels={"Display","Audio","Reading"};
            for(int i=0;i<ids.Length;i++){string id=ids[i];var group=GameArt.Rect(id+" settings",page,Vector2.zero,new Vector2(1100,600));settingsGroups[id]=group.gameObject;var tab=B("tab-"+id,page,labels[i],new Vector2(-198+i*218,408),new Vector2(175,44),()=>TurnSettingsCategory(id),false,23);settingTabs[id]=tab.GetComponentInChildren<Text>();}
            var audio=settingsGroups["audio"].transform;var display=settingsGroups["display"].transform;var reading=settingsGroups["reading"].transform;
            AddSlider(audio,"music","Music",100,GameSettings.Data.music,v=>{GameSettings.Data.music=v;ApplyAudio();});
            AddSlider(audio,"effects","Sound effects",0,GameSettings.Data.effects,v=>{GameSettings.Data.effects=v;ApplyAudio();});
            SuppliedIcons.Draw(DeskIcon.Music,audio,new Vector2(-507,100),30);
            GameArt.Text("audio hint",audio,"Set the mood for the flower shop.",new Vector2(0,-160),new Vector2(850,50),20,GameArt.Plum);
            AddSlider(reading,"textSpeed","Page speed",100,GameSettings.Data.textSpeed,v=>GameSettings.Data.textSpeed=v);
            GameArt.Text("reading hint",reading,"Scroll down to continue or up to go back.\nFinish each activity before moving on.\nDrag stems to arrange them. Press R to rotate.",new Vector2(0,-60),new Vector2(900,150),22,GameArt.Plum);
            Text fullscreen=null,reduce=null;
            GameArt.Text("fullscreen label",display,"Display mode",new Vector2(-355,100),new Vector2(230,45),24,null,TextAnchor.MiddleLeft);
            var fb=B("fullscreen",display,"",new Vector2(155,100),new Vector2(360,65),()=>{
                GameSettings.Data.fullscreen=!GameSettings.Data.fullscreen;ApplyDisplayMode();fullscreen.text=GameSettings.Data.fullscreen?"Full screen":"Windowed";GameSettings.Save();
            },true,23);fullscreen=fb.GetComponentInChildren<Text>();fullscreen.text=GameSettings.Data.fullscreen?"Full screen":"Windowed";
            GameArt.Text("reduce label",display,"Reduce motion",new Vector2(-355,0),new Vector2(260,45),24,null,TextAnchor.MiddleLeft);
            var rb=B("reduce-motion",display,"",new Vector2(155,0),new Vector2(360,65),()=>{GameSettings.Data.reduceMotion=!GameSettings.Data.reduceMotion;reduce.text=GameSettings.Data.reduceMotion?"On":"Off";GameSettings.Save();},true,23);
            reduce=rb.GetComponentInChildren<Text>();reduce.text=GameSettings.Data.reduceMotion?"On":"Off";
            GameArt.Text("settings save notice",page,"Settings save automatically",new Vector2(0,-330),new Vector2(900,35),17,GameArt.Plum);
            ShowSettingsCategory("audio");
            foreach(var text in content.GetComponentsInChildren<Text>(true))text.font=GameArt.ChineseHand;
            settingsMovie=backdrop.gameObject.AddComponent<NotebookMovie>();settingsMovie.Build(ink);
            categoryTurn=backdrop.gameObject.AddComponent<NotebookCategoryTurn>();categoryTurn.Build(settingsMovie);
        }
        void TurnSettingsCategory(string category){if(!Ready||category==SettingsCategory)return;var order=new[]{"display","audio","reading"};bool reverse=Array.IndexOf(order,category)<Array.IndexOf(order,SettingsCategory);var from=SettingsCategory;categoryTurn.Turn(()=>ShowSettingsCategory(category),reverse,()=>ShowSettingsCategory(from));}
        void ShowSettingsCategory(string category){SettingsCategory=category;foreach(var pair in settingsGroups)pair.Value.SetActive(pair.Key==category);foreach(var pair in settingTabs){pair.Value.fontStyle=pair.Key==category?FontStyle.Bold:FontStyle.Normal;pair.Value.color=pair.Key==category?GameArt.Blue:GameArt.Plum;} }
        void AddSlider(Transform page,string key,string name,float y,float value,Action<float> setter) {
            GameArt.Text(key+" label",page,name,new Vector2(-355,y),new Vector2(230,45),24,null,TextAnchor.MiddleLeft);
            var rt=GameArt.Rect(key+" slider",page,new Vector2(130,y),new Vector2(470,58));
            var track=GameArt.Rect("track",rt,Vector2.zero,new Vector2(470,5)).gameObject.AddComponent<Image>();track.sprite=StoryArt.Sprite("slider-quiet");track.raycastTarget=true;
            var hit=GameArt.Rect("slider hit area",rt,Vector2.zero,new Vector2(470,58)).gameObject.AddComponent<Image>();hit.color=Color.clear;
            var handleArea=GameArt.Rect("flower thumb position",rt,Vector2.zero,new Vector2(55,0));
            var handle=GameArt.Rect("quiet thumb",handleArea,Vector2.zero,new Vector2(23,23)).gameObject.AddComponent<Image>();handle.sprite=StoryArt.Sprite("knob-quiet");handle.preserveAspect=true;
            var slider=rt.gameObject.AddComponent<Slider>();slider.direction=Slider.Direction.LeftToRight;slider.handleRect=handleArea;slider.targetGraphic=handle;slider.transition=Selectable.Transition.None;slider.minValue=0;slider.maxValue=1;slider.value=value;
            var percent=GameArt.Text(key+" percent",page,Mathf.RoundToInt(value*100)+"%",new Vector2(445,y),new Vector2(120,45),22);
            slider.onValueChanged.AddListener(v=>{setter(v);percent.text=Mathf.RoundToInt(v*100)+"%";GameSettings.Save();});Sliders[key]=slider;
        }
        void ApplyAudio(){sound.MusicVolume=GameSettings.Data.music;sound.EffectsVolume=GameSettings.Data.effects;}
        public void StartChapter(ChapterEntry entry){if(launching||!Ready)return;launching=true;TitleDesk.Visit(entry.id);StartCoroutine(LoadChapter(entry.scene));}
        IEnumerator LoadChapter(string scene){var cg=book.GetComponent<CanvasGroup>();LeanTween.alphaCanvas(cg,0,GameSettings.Duration(.45f));yield return new WaitForSecondsRealtime(GameSettings.Duration(.48f));SceneManager.LoadScene(scene);}
        public Vector2 ControlScreen(string key){var t=Buttons[key].transform;return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,t.position);}
        public Vector2 SliderScreen(string key,float fraction){var r=(RectTransform)Sliders[key].transform;return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,r.TransformPoint(new Vector2(Mathf.Lerp(-r.rect.width*.5f,r.rect.width*.5f,fraction),0)));}
        void Update(){if(Input.GetKeyDown(KeyCode.F11)){GameSettings.Data.fullscreen=!Screen.fullScreen;ApplyDisplayMode();GameSettings.Save();}}
    }
}


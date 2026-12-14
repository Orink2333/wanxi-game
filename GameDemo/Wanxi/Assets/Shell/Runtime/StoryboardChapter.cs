using System;
using System.Collections.Generic;
using FancyScrollView;
using EasingCore;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wanxi.Demo;

namespace Wanxi.Game {
 public sealed partial class StoryboardChapter:MonoBehaviour {
    public static StoryboardChapter Instance {get;private set;}
    public static readonly string[] FlowerIds={"campanula","freesia","orange-rose","red-rose","lisianthus","alstroemeria","ranunculus","red-tulip"};
    public static readonly string[] FlowerNames={"White Bellflower","Freesia","Orange Rose","Red Rose","Lisianthus","Peruvian Lily","Ranunculus","Red Tulip"};
    public static readonly string[] FlowerMeanings={"Gratitude · Warm wishes","Trust · Time together","A spark · Growing closer","Passionate love","Grateful we met","Lasting friendship","A flutter of attraction","A declaration of love"};
    public BouquetState State {get;private set;}
    public int PanelIndex {get;private set;}
    public int ShotNumber=>new[]{1,2,3,4,5,6,7,6,7,10,11,11,12}[PanelIndex];
    public LayeredPrologue Prologue {get;private set;}
    public LayeredAftermath Aftermath {get;private set;}
    public float WheelProgress=>PanelIndex<LayeredPrologue.Count?Prologue.Progress:Aftermath.Progress;
    public float WheelTarget=>PanelIndex<LayeredPrologue.Count?Prologue.TargetProgress:Aftermath.TargetProgress;
    public bool WheelSettled=>PanelIndex<LayeredPrologue.Count?Prologue.IsSettled:Aftermath.IsSettled;
    public int PanelCount=>frames.Count;
    public string InspectionArtId {get;private set;}
    public bool Moving {get;private set;}
    public bool Paused {get;private set;}
    public bool Ready=>!Moving&&!Paused&&!ChapterPause.IsPaused&&(Intro==null||Intro.Finished);
    public ChapterOpening Intro {get;private set;}
    public const float PanelScale=.76f,PanelSpacing=940;
    public float PanelWidth=>1440*PanelScale;
    public Scroller Pager {get;private set;}
    public readonly Dictionary<string,Button> Buttons=new Dictionary<string,Button>();
    public IReadOnlyList<BouquetView> BouquetViews=>bouquets;
    public int SelectedStem {get;private set;}
    public int CompletedInteractions {get;private set;}
    public string LockedXiaFlower=>State.xiaFlower;
    public bool Completed=>PanelIndex==12&&CanAdvance;
    Canvas canvas;RectTransform book;readonly List<RectTransform> frames=new List<RectTransform>();
    readonly List<BouquetView> bouquets=new List<BouquetView>();
    readonly List<RectTransform> photos=new List<RectTransform>();
    RectTransform overlay,meaningRoot,mainStem;
    ChapterSettings chapterSettings;RawImage wrappingHand;
    BouquetView arrangement,checkout,leaving,home;
    StoryboardConfig config;WanxiSound sound;
    Image navDot;Button forward,finish;
    readonly List<RawImage> dots=new List<RawImage>();
    readonly List<RectTransform> stemHandles=new List<RectTransform>();
    Text shelfMeaning,inspectionMeaning,packingSummary;readonly List<Text> paperLabels=new List<Text>(),decorationLabels=new List<Text>();
    public string MeaningText=>inspectionMeaning==null?"":inspectionMeaning.text;
    public string ShelfMeaningText=>shelfMeaning==null?"":shelfMeaning.text;
    Vector2 downAt,dragStart;bool draggingStem;
    PageImpulse pending;
    bool Released=>PanelIndex<LayeredPrologue.Count?Prologue.Released:Aftermath.Released;
    public bool CanAdvance=>Ready&&Released&&InteractionComplete;
    bool InteractionComplete {
        get {
            switch(PanelIndex){
                case 7:return State.mainIndex>=0;
                case 8:return State.confirmed;
                case 9:return State.arranged&&!LeanTween.isTweening(arrangement.gameObject);
                default:return true;
            }
        }
    }
    void Awake(){
        Instance=this;GameSettings.Load();Application.targetFrameRate=60;LeanTween.init(4000);
        config=Resources.Load<StoryboardConfig>("GameConfig/Storyboard");
        State=new BouquetState(BouquetState.TestPriorAffection??(config!=null&&config.previousAffection));
        sound=gameObject.AddComponent<WanxiSound>();sound.Initialize(!GameSettings.Testing);sound.MusicVolume=GameSettings.Data.music;sound.EffectsVolume=GameSettings.Data.effects;sound.Mood("roof","stay");
        EscapeRouter.Register(this, EscapeRouter.PopupPriority, () => Paused, () => SetPaused(false));
        EscapeRouter.SetFallback(this, OpenSettings);
        Build();PanelIndex=0;UpdateNavigation();
    }
    void Build(){
        Camera.main.backgroundColor=GameArt.Hex("F9F1E5");
        var c=new GameObject("Watercolor storyboard",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=c.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
        var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        book=GameArt.Rect("Storyboard viewport",c.transform,Vector2.zero,new Vector2(1600,900));book.gameObject.AddComponent<RectMask2D>();
        book.gameObject.AddComponent<StoryWheelSurface>().chapter=this;
        var surface=StoryArt.Hit("Wheel surface",book,Vector2.zero,new Vector2(1600,900));surface.gameObject.AddComponent<StoryWheelSurface>().chapter=this;
        string[] backgrounds={null,null,null,null,null,null,null,"shelf-final","inspection","tabletop","checkout","leaving-front","home-sofa"};
        var paperEdge=new Material(Shader.Find("Wanxi/PaperArtwork"));paperEdge.SetFloat("_Feather",.065f);
        for(int i=0;i<backgrounds.Length;i++){
            var f=GameArt.Rect("Shot "+(i+1),book,new Vector2(0,-i*PanelSpacing),new Vector2(1440,810));f.localScale=Vector3.one*PanelScale;frames.Add(f);
            if(i<LayeredPrologue.Count){photos.Add(GameArt.Rect("Independent team-painted layers",f,Vector2.zero,new Vector2(1440,810)));}
            else {var image=StoryArt.Image(backgrounds[i],f,Vector2.zero,new Vector2(1440,810));image.material=paperEdge;photos.Add(image.rectTransform);image.raycastTarget=true;image.gameObject.AddComponent<StoryWheelSurface>().chapter=this;}
        }
        Prologue=gameObject.AddComponent<LayeredPrologue>();Prologue.Build(this,frames.GetRange(0,LayeredPrologue.Count).ToArray());
        BuildShelf();BuildInspection();BuildArrangement();BuildCheckout();BuildEpilogue();
        Aftermath=gameObject.AddComponent<LayeredAftermath>();Aftermath.Build(this,frames.GetRange(LayeredPrologue.Count,6).ToArray(),checkout,meaningRoot);
        var scroller=GameArt.Rect("FancyScrollView runtime pager",c.transform,Vector2.zero,new Vector2(1600,900));Pager=scroller.gameObject.AddComponent<Scroller>();
        JsonUtility.FromJsonOverwrite("{\"viewport\":null,\"scrollSensitivity\":1}",Pager);
        // Scroller only supplies animation and position. Input passes through the chapter gate.
        Pager.Draggable=false;Pager.Inertia=false;Pager.MovementType=MovementType.Clamped;Pager.SetTotalCount(frames.Count);Pager.OnValueChanged(RenderScroll);Pager.JumpTo(0);
        overlay=GameArt.Rect("Navigation overlay",c.transform,Vector2.zero,new Vector2(1600,900));
        Icon("previous",overlay,0,new Vector2(-755,-390),Previous,54);forward=Icon("next",overlay,4,new Vector2(755,-390),Next,60);
        Icon("pause",overlay,3,new Vector2(755,390),OpenSettings,52);
        for(int i=0;i<frames.Count;i++){var dot=StoryArt.Image("knob-quiet",overlay,new Vector2((i-(frames.Count-1)/2f)*18,-428),new Vector2(8,8));dots.Add(dot);}
        BuildPause(c.transform);
        Intro=gameObject.AddComponent<ChapterOpening>();Intro.Build(c.transform, 3, null, GameSettings.Testing);
        if(FindObjectOfType<EventSystem>()==null)new GameObject("Storyboard Input",typeof(EventSystem),typeof(StandaloneInputModule));
    }
    Button Icon(string key,Transform parent,int cell,Vector2 p,Action action,float size=68){var b=StoryArt.Icon(key,parent,cell,p,action,size);Buttons[key]=b;return b;}
    void BuildInspection(){
        mainStem=GameArt.Rect("Main flower in hand",frames[8],new Vector2(-300,70),new Vector2(500,620));
        StoryArt.Image("hand",frames[8],new Vector2(-410,-240),new Vector2(560,280));
        meaningRoot=GameArt.Rect("Imagined meaning",frames[8],new Vector2(330,60),new Vector2(460,460));
        inspectionMeaning=GameArt.Text("Flower name and meaning",frames[8],"",new Vector2(330,-205),new Vector2(500,90),24);
        Icon("return-flower",frames[8],0,new Vector2(225,-290),ReturnFlower,90);
        Icon("confirm-flower",frames[8],1,new Vector2(435,-290),ConfirmFlower,90);
    }
    BouquetView NewBouquet(Transform parent,Vector2 p,float scale,bool wrapping){var go=new GameObject("Bouquet renderer");var v=go.AddComponent<BouquetView>();v.Build(parent,p,scale,wrapping);bouquets.Add(v);return v;}
    void Caption(int frame,string line,bool onJoke=false){var p=GameArt.Rect("Story dialogue",frames[frame],new Vector2(0,-350),new Vector2(850,64));var bg=p.gameObject.AddComponent<Image>();bg.color=new Color(1,.97f,.92f,.84f);bg.raycastTarget=false;GameArt.Text("Dialogue",p,line,Vector2.zero,new Vector2(820,54),25);}
    void BuildCheckout(){checkout=NewBouquet(frames[10],new Vector2(40,-110),.8f,true);leaving=NewBouquet(frames[11],new Vector2(-56,-210),.34f,true);leaving.SingleCone();var grip=new Vector2(-56,-298);var patchSize=new Vector2(146,86);var hands=StoryArt.Image("leaving-front",frames[11],grip,patchSize,"Matching painted hands in front of chosen bouquet",new Rect(.5f+(grip.x-patchSize.x/2)/1440,.5f+(grip.y-patchSize.y/2)/810,patchSize.x/1440,patchSize.y/810));hands.material=new Material(Shader.Find("Wanxi/HandsForeground"));}
    void BuildEpilogue(){home=NewBouquet(frames[12],new Vector2(427,20),.38f,true);
        home.FitVase();
        var glass=StoryArt.Image("home-sofa",frames[12],new Vector2(427,-79),new Vector2(112,124),"Glass in front of stems",
            new Rect(.5f+371f/1440,.5f-141f/810,112f/1440,124f/810));
        glass.color=new Color(1,1,1,.52f);
        finish=GameArt.Button("finish",frames[12],DemoChapterFlow.UseLegacyValidation?"Title screen":"Continue",new Vector2(560,-455),new Vector2(250,62),CompleteChapter,true,22);Buttons["finish"]=finish;}
    void OpenSettings() {
        if (!Ready || draggingStem) return;
        if (DemoChapterFlow.UseLegacyValidation) {
            SetPaused(true);
            return;
        }
        InGameSettings.Toggle(() => { GameShell.ReturnToChapters = true; GoHome(); });
    }
    void BuildPause(Transform parent) {
        chapterSettings = ChapterSettings.Build(parent, () => SetPaused(false), () => {
            Time.timeScale = 1f;
            SceneManager.LoadScene("FlowerShop");
        }, () => {
            GameShell.ReturnToChapters = true;
            GoHome();
        }, () => {
            sound.MusicVolume = GameSettings.Data.music;
            sound.EffectsVolume = GameSettings.Data.effects;
        }, Buttons);
    }
    public void SetPaused(bool value) {
        if (value && (!Ready || draggingStem)) return;
        Paused = value;
        Time.timeScale = value ? 0f : 1f;
        chapterSettings.Show(value);
    }
    void CompleteChapter() {
        if (Completed && !DemoChapterFlow.ContinueFrom("flower")) GoHome();
    }
    public void GoHome(){Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
    public void Wheel(float delta){
        if(Mathf.Abs(delta)<.001f||!Ready||draggingStem)return;
        pending.Offer(delta,WheelProgress,WheelTarget,!Released&&InteractionComplete);
        if(PanelIndex<LayeredPrologue.Count){
            if(delta<0&&Prologue.Released){Navigate(PanelIndex+1);return;}
            if(delta>0&&Prologue.AtStart&&PanelIndex>0){Navigate(PanelIndex-1);return;}
            Prologue.Scroll(delta);return;
        }
        if(delta<0&&Aftermath.Released){Next();return;}
        if(delta>0&&Aftermath.AtStart){if(PanelIndex>0)Navigate(PanelIndex-1);return;}
        Aftermath.Scroll(delta);
    }
    public void Next(){
        if(!Ready)return;
        if(PanelIndex<LayeredPrologue.Count){if(Prologue.Released)Navigate(PanelIndex+1);else Prologue.Scroll(-1);return;}
        if(!Aftermath.Released){Aftermath.Scroll(-1);return;}
        if(!CanAdvance){Pulse(forward.gameObject);return;}if(PanelIndex==12){CompleteChapter();return;}Navigate(PanelIndex+1);
    }
    public void Previous(){
        if(!Ready)return;
        if(PanelIndex<LayeredPrologue.Count&&!Prologue.AtStart){Prologue.Scroll(1);return;}
        if(PanelIndex>=LayeredPrologue.Count&&!Aftermath.AtStart){Aftermath.Scroll(1);return;}
        if(PanelIndex>0)Navigate(PanelIndex-1);
    }

    void Navigate(int index){if(Moving||Paused||index<0||index>=frames.Count)return;GameSfx.PageTurn(index > PanelIndex);Moving=true;int target=index;Pager.ScrollTo(target,GameSettings.Duration(config==null?.62f:config.transitionSeconds*.73f),Ease.InOutCubic,()=>{PanelIndex=target;Moving=false;OnEntered();UpdateNavigation();});}
    void RenderScroll(float position){for(int i=0;i<frames.Count;i++){float d=position-i;frames[i].anchoredPosition=new Vector2(0,d*PanelSpacing);frames[i].gameObject.SetActive(Mathf.Abs(d)<1.2f);photos[i].anchoredPosition=Vector2.zero;}}
    void OnEntered(){
        if(PanelIndex<LayeredPrologue.Count)Prologue.Enter(PanelIndex);else Aftermath.Enter(PanelIndex);
        if(PanelIndex==9){State.PrepareArrangement();RefreshBouquets();BuildStemHandles();}
    }
    public void SelectFlower(int index){if(!Ready||PanelIndex!=7||index<0||index>=8)return;State.Select(index);State.PrepareArrangement();RebuildInspection();RefreshBouquets();State.confirmed=false;Buttons["confirm-flower"].gameObject.SetActive(true);sound.Paper();Aftermath.RestartInspection();RefreshShelfChoice();}
    void RebuildInspection(){for(int i=0;i<mainStem.childCount;i++)Destroy(mainStem.GetChild(i).gameObject);StoryArt.Stem(FlowerIds[State.mainIndex],mainStem,Vector2.zero,490);for(int i=0;i<meaningRoot.childCount;i++)Destroy(meaningRoot.GetChild(i).gameObject);InspectionArtId="card-"+FlowerIds[State.mainIndex];var picture=StoryArt.Image(InspectionArtId,meaningRoot,Vector2.zero,new Vector2(450,450),"Selected flower and two-character reaction");picture.material=FloristCardEdge;inspectionMeaning.font=GameArt.ChineseHand;inspectionMeaning.text=FlowerNames[State.mainIndex]+"\n"+FlowerMeanings[State.mainIndex];}
    public void ReturnFlower(){if(!Ready||PanelIndex!=8)return;State.confirmed=false;Navigate(7);}
    public void ConfirmFlower(){if(!Ready||PanelIndex!=8||State.mainIndex<0)return;State.confirmed=true;CompletedInteractions++;Pulse(meaningRoot.gameObject);sound.Paper(true);}
    void RefreshBouquets(){
        LeanTween.cancel(arrangement.gameObject);
        foreach(var view in bouquets)view.Render(State);
        if(State.arranged)arrangement.SetWrapping(1);else arrangement.PreviewPaper();
        UpdateOptions();
    }
    void UpdateOptions(){if(wrappingHand!=null)wrappingHand.gameObject.SetActive(!State.arranged);for(int i=0;i<paperLabels.Count;i++){paperLabels[i].fontStyle=FontStyle.Normal;paperLabels[i].color=i==State.paperIndex?FloristInk:FloristQuiet;}for(int i=0;i<decorationLabels.Count;i++){bool selected=(State.decorations&(1<<i))!=0;decorationLabels[i].fontStyle=FontStyle.Normal;decorationLabels[i].color=selected?FloristInk:FloristQuiet;}RefreshPackingChoices();}
    public void ChoosePaper(int index){if(!Ready||PanelIndex!=9||index<0||index>2)return;State.paperIndex=index;State.arranged=false;RefreshBouquets();BuildStemHandles();sound.Paper();}
    void BuildStemHandles(){foreach(var h in stemHandles)Destroy(h.gameObject);stemHandles.Clear();if(State.stems==null)return;for(int i=0;i<State.stems.Length;i++){int index=i;var im=StoryArt.Hit("stem-handle-"+i,arrangement.Root,State.stems[i].position,new Vector2(145,360));var ptr=im.gameObject.AddComponent<StoryPointer>();ptr.down=e=>BeginStemDrag(index,e);ptr.drag=e=>DragStem(index,e);ptr.up=e=>EndStemDrag(index,e);stemHandles.Add(im.rectTransform);}}
    void BeginStemDrag(int i,PointerEventData e){if(!Ready||PanelIndex!=9||State.arranged)return;SelectedStem=i;draggingStem=true;downAt=e.position;RectTransformUtility.ScreenPointToLocalPointInRectangle(arrangement.Root,e.position,canvas.worldCamera,out dragStart);State.arranged=false;arrangement.PreviewPaper();UpdateOptions();}
    void DragStem(int i,PointerEventData e){if(!draggingStem||!Ready)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(arrangement.Root,e.position,canvas.worldCamera,out var p);var placement=State.stems[i];placement.position=new Vector2(Mathf.Clamp(p.x,-95,95),Mathf.Clamp(p.y,-40,45));arrangement.Stems[i].anchoredPosition=placement.position;stemHandles[i].anchoredPosition=placement.position;}
    void EndStemDrag(int i,PointerEventData e){if(!draggingStem)return;draggingStem=false;RefreshOtherBouquets();sound.Paper();}
    void RefreshOtherBouquets(){foreach(var v in bouquets)if(v!=arrangement)v.Render(State);}
    public void RotateSelected(float degrees){if(!Ready||PanelIndex!=9||State.stems==null)return;LeanTween.cancel(arrangement.gameObject);State.arranged=false;var p=State.stems[SelectedStem];p.angle=Mathf.Clamp(p.angle+degrees,-65,65);arrangement.Stems[SelectedStem].localEulerAngles=new Vector3(0,0,p.angle);arrangement.PreviewPaper();UpdateOptions();RefreshOtherBouquets();sound.Paper();}
    public void Decorate(int option){if(!Ready||PanelIndex!=9)return;State.decorations^=1<<(option-1);State.arranged=false;RefreshBouquets();BuildStemHandles();sound.Paper();}
    public void ClearDecorations(){if(!Ready||PanelIndex!=9)return;State.decorations=0;State.arranged=false;RefreshBouquets();BuildStemHandles();sound.Paper();}
    public void ResetArrangement(){if(!Ready||PanelIndex!=9)return;State.stems=null;State.decorations=0;State.paperIndex=0;State.arranged=false;State.PrepareArrangement();RefreshBouquets();BuildStemHandles();}
    public void ConfirmArrangement(){if(!Ready||PanelIndex!=9||State.arranged)return;GameSfx.Play("flower_wrap", .29f);State.arranged=true;CompletedInteractions++;RefreshOtherBouquets();UpdateOptions();LeanTween.value(arrangement.gameObject,0,1,GameSettings.Duration(.58f)).setEaseInOutSine().setOnUpdate(arrangement.SetWrapping);Pulse(Buttons["confirm-arrangement"].gameObject);sound.Paper(true);}
    void UpdateNavigation(){for(int i=0;i<dots.Count;i++)dots[i].color=i==PanelIndex?new Color(.4f,.42f,.43f,1):new Color(.6f,.6f,.6f,.22f);}
    void Pulse(GameObject go){if(go==null||GameSettings.Data.reduceMotion)return;LeanTween.cancel(go);LeanTween.scale(go,Vector3.one*1.02f,.18f).setEaseOutCubic().setLoopPingPong(1);}
    public Vector2 ControlScreen(string key)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,Buttons[key].transform.position);
    public Vector2 StemScreen(int i)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,stemHandles[i].position);
    public Vector2 FramePoint(int index,Vector2 p)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,frames[index].TransformPoint(p));
    void Update(){
        if(ChapterPause.IsPaused||EscapeRouter.ConsumedThisFrame)return;
        if(pending.Take(Ready&&!draggingStem&&InteractionComplete,Released)){Next();return;}
        if(forward!=null)forward.GetComponent<Image>().color=((PanelIndex<LayeredPrologue.Count?!Prologue.Released:!Aftermath.Released)||CanAdvance)?Color.white:new Color(1,1,1,.38f);if(GameSettings.Testing||Intro!=null&&!Intro.Finished)return;if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.PageDown))Next();if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.PageUp))Previous();if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))Next();if(PanelIndex==9&&Input.GetKeyDown(KeyCode.R))RotateSelected(Input.GetKey(KeyCode.LeftShift)?-15:15);}
    void OnDestroy(){Time.timeScale=1;LeanTween.cancelAll();if(floristCardEdge!=null)Destroy(floristCardEdge);}
 }
}

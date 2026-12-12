using System;
using System.Collections;
using System.Collections.Generic;
using FancyScrollView;
using EasingCore;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wanxi.Demo;

namespace Wanxi.Game {
 public sealed class StudioWheelSurface:MonoBehaviour,IScrollHandler,IPointerClickHandler {
  public StudioChapter chapter;
  public void OnScroll(PointerEventData e){chapter.Wheel(e.scrollDelta.y);}
        public void OnPointerClick(PointerEventData e){
            if(e.button==PointerEventData.InputButton.Left&&!e.dragging&&e.pointerPressRaycast.gameObject==gameObject)
                chapter.Wheel(-2);
        }
 }
 public sealed partial class StudioChapter:MonoBehaviour {
  public static StudioChapter Instance {get;private set;}
  public StudioState State {get;private set;}
  public int PageIndex {get;private set;}
  public int PageCount=>pages.Count;
  public bool Moving {get;private set;}
  public bool Paused {get;private set;}
  public bool IntroFinished {get;private set;}
  public bool NoteOpen=>noteModal!=null&&noteModal.gameObject.activeSelf;
  public bool Ready=>IntroFinished&&!Moving&&!Paused&&!NoteOpen;
  public bool Settled=>Mathf.Abs(progress-target)<.001f;
  public bool InteractiveReady=>Ready&&Settled&&progress>=.619f;
  public bool Released=>Settled&&progress>.999f&&Time.unscaledTime-completedAt[PageIndex]>.10f;
  public float Progress=>progress;
  public int PlacedCount=>Array.FindAll(State.tools,x=>x).Length;
  public bool CanAdvance=>Ready&&Released&&Requirements;
  public bool Requirements=>PageIndex==0?(State.lampOn&&State.noteSeen):PageIndex==1?PlacedCount==3:PageIndex==2?State.strokes==2:PageIndex==4?State.sketchStored:true;
  public readonly Dictionary<string,Button> Buttons=new Dictionary<string,Button>();
  public Scroller Pager {get;private set;}
  const float Scale=.76f,Spacing=940;
  Canvas canvas;RectTransform viewport,overlay,noteModal,introRoot;
  ChapterSettings chapterSettings;
  CanvasGroup introGroup;OpeningWritingSound pencil;ChapterPopSound pop;WanxiSound sound;AudioSource foley;
  Text pageLabel,hint,noteText;Button next,finish;
  readonly List<RectTransform> pages=new List<RectTransform>();
  readonly List<CanvasGroup> pageGroups=new List<CanvasGroup>();
  readonly List<RawImage> lampsOff=new List<RawImage>(),lampsOn=new List<RawImage>(),lightLayers=new List<RawImage>();
  readonly List<RectTransform> chairs=new List<RectTransform>(),characters=new List<RectTransform>();
  RawImage windowPose,workPose,doorPose,doorWorkPose,openBook,closedBook,closingHands;
  readonly List<RectTransform> toolViews=new List<RectTransform>(),toolSlots=new List<RectTransform>();
  readonly Vector2[] origins={new Vector2(-193,218),new Vector2(19,222),new Vector2(205,233)};
  readonly Vector2[] destinations={new Vector2(-387,-13),new Vector2(0,-4),new Vector2(394,4)};
  readonly string[] toolIds={"brush","tape","cup"},toolNames={"画笔","胶带","笔筒"};
  int selected=-1,dragging=-1;Vector2 dragDown;float entered,progress,target,writingUntil,clickBlocked;bool knockPlayed;
  readonly string[] titles={"晨光与今日安排","整理工作区","留下第一张小画","看一会儿窗外","收好画稿"};

  void Awake(){Instance=this;GameSettings.Load();State=new StudioState();State.Save();Application.targetFrameRate=60;LeanTween.init(4000);Camera.main.backgroundColor=StudioArt.Paper;
   sound=gameObject.AddComponent<WanxiSound>();sound.Initialize(!GameSettings.Testing);sound.MusicVolume=GameSettings.Data.music;sound.EffectsVolume=GameSettings.Data.effects;sound.Mood("roof","stay");
   pop=gameObject.AddComponent<ChapterPopSound>();pop.Initialize();foley=gameObject.AddComponent<AudioSource>();foley.playOnAwake=false;foley.clip=MakeKnock();
   pencil=gameObject.AddComponent<OpeningWritingSound>();pencil.Initialize();Build();PageIndex=State.lastPage;Pager.JumpTo(PageIndex);Enter();StartCoroutine(Opening());
  }
  void Build(){
   var go=new GameObject("Studio paper canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
   var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   viewport=GameArt.Rect("Studio scrolling viewport",go.transform,Vector2.zero,new Vector2(1600,900));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<StudioWheelSurface>().chapter=this;
   var surface=GameArt.Rect("Studio wheel surface",viewport,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<Image>();surface.color=Color.clear;surface.gameObject.AddComponent<StudioWheelSurface>().chapter=this;
   for(int i=0;i<5;i++){var frame=GameArt.Rect("Studio shot "+(i+1),viewport,new Vector2(0,-i*Spacing),new Vector2(1440,810));frame.localScale=Vector3.one*Scale;pages.Add(frame);pageGroups.Add(frame.gameObject.AddComponent<CanvasGroup>());}
   BuildRoom(0,true);BuildTools();BuildDrawing();BuildRoom(3,true);BuildRoom(4,true);
   workPose=StudioArt.Draw("lin-work",pages[3],new Vector2(70,100),315,"Window shot initial posture");workPose.transform.SetSiblingIndex(3);
   windowPose=pages[3].Find("Lin character").GetComponent<RawImage>();windowPose.color=new Color(1,1,1,0);
   doorWorkPose=StudioArt.Draw("lin-work",pages[4],new Vector2(70,100),315,"Door shot initial posture");doorWorkPose.transform.SetSiblingIndex(3);
   doorPose=pages[4].Find("Lin character").GetComponent<RawImage>();doorPose.color=new Color(1,1,1,0);
   openBook=StudioArt.Draw("book-open",pages[4],new Vector2(40,-65),175,"Last open sketchbook");
   closedBook=StudioArt.Draw("book-closed",pages[4],new Vector2(40,-65),150,"Stored sketchbook");
   closingHands=StudioArt.Draw("hands-close",pages[4],new Vector2(45,-65),205,"Close book hands");closingHands.color=new Color(1,1,1,0);
   ButtonAt("store-sketch",pages[4],new Vector2(40,-65),new Vector2(245,160),StoreSketch);
   var scroll=GameArt.Rect("Studio FancyScrollView pager",go.transform,Vector2.zero,new Vector2(1600,900));Pager=scroll.gameObject.AddComponent<Scroller>();JsonUtility.FromJsonOverwrite("{\"viewport\":null,\"scrollSensitivity\":1}",Pager);Pager.Draggable=false;Pager.Inertia=false;Pager.MovementType=MovementType.Clamped;Pager.SetTotalCount(5);Pager.OnValueChanged(RenderScroll);
   overlay=GameArt.Rect("Studio reading controls",go.transform,Vector2.zero,new Vector2(1600,900));
   Buttons["previous"]=StudioArt.Icon("previous",2,overlay,new Vector2(-750,-390),Previous,48);next=StudioArt.Icon("next",3,overlay,new Vector2(750,-390),Next,48);Buttons["next"]=next;
   var menu=GameArt.Button("studio-menu",overlay,"菜单",new Vector2(710,380),new Vector2(120,45),()=>{if(NoteOpen)CloseNote();else SetPaused(true);},false,20);menu.GetComponentInChildren<Text>().font=GameArt.ChineseHand;Buttons["menu"]=menu;
   pageLabel=StudioArt.Label("Studio page heading",overlay,"",new Vector2(0,365),new Vector2(950,50),23);
   hint=StudioArt.Label("Studio interaction hint",overlay,"",new Vector2(0,-355),new Vector2(1150,48),20);hint.gameObject.SetActive(false);
   StudioArt.Label("Studio page count",overlay,"",new Vector2(0,-425),new Vector2(1000,30),15);
   finish=GameArt.Button("studio-finish",overlay,DemoChapterFlow.UseLegacyValidation?"完成本幕":"继续 · 相遇",new Vector2(0,-290),new Vector2(230,52),Complete,false,24);finish.GetComponentInChildren<Text>().font=GameArt.ChineseHand;Buttons["finish"]=finish;
   BuildNote();BuildPause();BuildObjectFeedback();BuildPerformance();if(FindObjectOfType<EventSystem>()==null)new GameObject("Studio input",typeof(EventSystem),typeof(StandaloneInputModule));
  }
  void BuildRoom(int index,bool actor){var p=pages[index];StudioArt.Draw("room",p,Vector2.zero,1440,"Studio room background");
   var light=StudioArt.Draw("room",p,Vector2.zero,1440,"Soft daylight response");light.color=new Color(1,1,1,0);lightLayers.Add(light);
   chairs.Add(StudioArt.Draw("chair",p,new Vector2(70,-170),200).rectTransform);
   if(actor){var ch=StudioArt.Draw(index==3?"lin-window":index==4?"lin-door":"lin-work",p,new Vector2(70,100),315,"Lin character");characters.Add(ch.rectTransform);}
   StudioArt.Draw("desk",p,new Vector2(-40,-205),760,"Foreground desk");
   var off=StudioArt.Draw("lamp-off",p,new Vector2(-320,-12),150);var on=StudioArt.Draw("lamp-on",p,new Vector2(-320,-12),150);lampsOff.Add(off);lampsOn.Add(on);
   if(index!=4)StudioArt.Draw("book-open",p,new Vector2(40,-65),175);
   StudioArt.Draw("cup",p,new Vector2(255,-40),58);
   StudioArt.Draw("note",p,new Vector2(290,230),102,"Pinned schedule note").transform.SetSiblingIndex(2);
   if(index==0)ButtonAt("lamp",p,new Vector2(-320,-12),new Vector2(200,210),ToggleLamp);
   if(index==0)ButtonAt("note",p,new Vector2(290,230),new Vector2(165,195),OpenNote);
  }
  Button ButtonAt(string key,Transform parent,Vector2 pos,Vector2 size,Action action){var b=GameArt.Button(key,parent,"",pos,size,action,false);Buttons[key]=b;return b;}
  void BuildTools() {
   var page = pages[1];
   var background = GameArt.Rect("Stationery cabinet background", page, Vector2.zero, new Vector2(1440, 810))
       .gameObject.AddComponent<RawImage>();
   background.texture = Resources.Load<Texture2D>("StudioLife/09-stationery-cabinet");
   background.material = StudioArt.PaperEdge;
   background.raycastTarget = false;

   float[] widths = { 184, 105, 112 };
   var targetAreas = new[] { new Vector2(350, 76), new Vector2(168, 102), new Vector2(246, 138) };
   var grips = new[] { new Vector2(200, 106), new Vector2(114, 90), new Vector2(120, 142) };
   for (int i = 0; i < toolIds.Length; i++) {
    int index = i;
    var ghost = StudioArt.Draw(toolIds[i], page, destinations[i], widths[i], "Tool destination " + i);
    ghost.color = new Color(1, 1, 1, .24f);
    SetToolAngle(ghost.rectTransform, i);
    toolSlots.Add(ghost.rectTransform);
    ButtonAt("slot-" + i, page, destinations[i], targetAreas[i], () => PlaceSelected(index));
   }
   for (int i = 0; i < toolIds.Length; i++) {
    int index = i;
    var root = GameArt.Rect("Movable " + toolIds[i], page, origins[i], grips[i]);
    toolViews.Add(root);
    SetToolAngle(StudioArt.Draw(toolIds[i], root, Vector2.zero, widths[i]).rectTransform, i);
    var hit = ButtonAt("tool-" + i, root, Vector2.zero, grips[i], () => SelectTool(index));
    var pointer = hit.gameObject.AddComponent<StoryPointer>();
    pointer.down = e => BeginDrag(index, e);
    pointer.drag = e => DragTool(index, e);
    pointer.up = e => EndDrag(index, e);
   }
   Buttons["reset-tools"] = StudioArt.Icon("reset-tools", 0, page, new Vector2(600, 275), ResetTools, 50);
  }

  static void SetToolAngle(RectTransform prop, int tool) {
   if (tool == 0) prop.localEulerAngles = new Vector3(0, 0, 162);
  }

  void BuildDrawing() {
   var page = pages[2];
   var art = Resources.Load<Texture2D>("StudioLife/lily-drawing-board");
   var board = GameArt.Rect("Lily drawing board", page, Vector2.zero, new Vector2(1172, 660)).gameObject.AddComponent<RawImage>();
   board.texture = art;
   board.raycastTarget = false;
   var crop = new Rect(.215f, .14f, .51f, .71f);
   var area = GameArt.Rect("Responsive pencil paper", page,
       (crop.center - Vector2.one * .5f) * board.rectTransform.sizeDelta, crop.size * board.rectTransform.sizeDelta);
   area.gameObject.AddComponent<RawImage>();
   Drawing = area.gameObject.AddComponent<StudioDrawing>();
   Drawing.Build(this, board, crop);
  }
  void BuildNote(){noteModal=GameArt.Rect("Schedule close-up",overlay,Vector2.zero,new Vector2(1600,900));noteModal.gameObject.AddComponent<StudioWheelSurface>().chapter=this;noteShade=noteModal.gameObject.AddComponent<Image>();noteShade.color=Color.clear;notePaper=GameArt.Rect("Held schedule paper",noteModal,Vector2.zero,new Vector2(500,600));StudioArt.Draw("note",notePaper,Vector2.zero,470);
   noteText=StudioArt.Label("Today schedule",notePaper,"今日安排\n\n整理画具\n画一会儿",Vector2.zero,new Vector2(340,350),30);
   Buttons["note-close"]=StudioArt.Icon("note-close",8,notePaper,new Vector2(210,240),CloseNote,46);noteModal.gameObject.SetActive(false);
  }
  void BuildPause() {
   chapterSettings = ChapterSettings.Build(canvas.transform, () => SetPaused(false), Restart, () => {
    GameShell.ReturnToChapters = true;
    Home();
   }, () => {
    sound.MusicVolume = GameSettings.Data.music;
    sound.EffectsVolume = GameSettings.Data.effects;
   }, Buttons);
  }
  IEnumerator Opening(){introRoot=GameArt.Rect("Chapter 01 handwritten introduction",canvas.transform,Vector2.zero,new Vector2(1600,900));introGroup=introRoot.gameObject.AddComponent<CanvasGroup>();var bg=introRoot.gameObject.AddComponent<Image>();bg.color=StudioArt.Paper;
   var title=GameArt.Picture("Team supplied CHAPTER 1 artwork",introRoot,"chapter_1",Vector2.zero,new Vector2(1600,900));chapterInk=new Material(Shader.Find("Wanxi/ChapterWriting"));chapterInk.SetTexture("_Timing",Resources.Load<Texture2D>("GameConfig/Chapter1StrokeTiming"));title.material=chapterInk;
   ButtonAt("intro-skip",introRoot,Vector2.zero,new Vector2(1600,900),SkipIntro);
   float start=Time.unscaledTime;while(!IntroFinished){float t=Time.unscaledTime-start;bg.color=Color.Lerp(Color.black,GameArt.Hex("F9F1E5"),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.75f,t)));chapterInk.SetFloat("_Progress",Mathf.Clamp01((t-.78f)/2.65f));pencil.SetTimeline(t-.6f,2.65f,true);introGroup.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.95f,4.55f,t));if(t>4.55f)SkipIntro();yield return null;}
  }
  public void SkipIntro(){IntroFinished=true;if(introRoot!=null)introRoot.gameObject.SetActive(false);pencil.SetTimeline(10,1,false);entered=Time.unscaledTime;Refresh();}
  void RenderScroll(float value){for(int i=0;i<pages.Count;i++){float d=value-i;pages[i].anchoredPosition=new Vector2(0,d*Spacing);pages[i].gameObject.SetActive(Mathf.Abs(d)<1.2f);}}
  void Enter(){progress=shotProgress[PageIndex];target=shotTargets[PageIndex];motionVelocity=0;entered=Time.unscaledTime;knockPlayed=progress>.85f;ApplyPerformance(progress,progress,false);State.lastPage=PageIndex;State.Save();selected=-1;dragging=-1;Refresh();}
  void Navigate(int index){if(!Ready||index<0||index>4)return;Moving=true;int n=index;Pager.ScrollTo(n,GameSettings.Duration(.62f),Ease.InOutCubic,()=>{PageIndex=n;Moving=false;Enter();});}
  PageImpulse pending;
  public void Wheel(float delta){
   if(NoteOpen)return;
   if(!Ready||dragging>=0||Drawing.Pressed||Mathf.Abs(delta)<.001f)return;
   pending.Offer(delta,progress,target,Requirements&&!Released);
   if(delta<0&&Released&&Requirements){if(PageIndex<4)Navigate(PageIndex+1);else Complete();return;}
   if(delta>0&&Settled&&target<.001f){if(PageIndex>0)Navigate(PageIndex-1);return;}
   target=Mathf.Clamp(target-delta*.22f,0,Requirements?1:.62f);shotTargets[PageIndex]=target;
   if(delta<0&&!Requirements&&InteractiveReady)PulseHint();
  }
  public void Next(){Wheel(-1);}public void Previous(){Wheel(1);}
  public void ToggleLamp(){if(!InteractiveReady||PageIndex!=0)return;State.lampOn=!State.lampOn;State.habitObject="lamp";State.Save();Refresh();pop.Pop(.2f);}
  public void OpenNote(){if(!InteractiveReady||PageIndex!=0||!State.lampOn)return;StartCoroutine(MoveNote(true));}
  public void CloseNote(){if(!NoteOpen||noteAnimating)return;StartCoroutine(MoveNote(false));}
  public void SelectTool(int i){if(!InteractiveReady||PageIndex!=1||State.tools[i]||Time.unscaledTime<clickBlocked)return;selected=i;Refresh();pop.Pop(.15f);}
  public void PlaceSelected(int slot){if(!InteractiveReady||PageIndex!=1||selected<0)return;if(selected!=slot){PulseHint();return;}Place(slot);}
  void Place(int i){State.tools[i]=true;State.habitObject=toolIds[i];State.Save();LeanTween.move(toolViews[i],destinations[i],GameSettings.Duration(.32f)).setEaseOutBack();selected=-1;pop.Pop(.3f);Refresh();}
  void BeginDrag(int i,PointerEventData e){if(!InteractiveReady||PageIndex!=1||State.tools[i])return;dragging=i;dragDown=e.position;toolViews[i].SetAsLastSibling();}
  void DragTool(int i,PointerEventData e){if(dragging!=i||!Ready)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(pages[1],e.position,canvas.worldCamera,out var p);toolViews[i].anchoredPosition=new Vector2(Mathf.Clamp(p.x,-610,610),Mathf.Clamp(p.y,-260,260));}
  void EndDrag(int i,PointerEventData e){if(dragging!=i)return;dragging=-1;if(Vector2.Distance(e.position,dragDown)<12)return;clickBlocked=Time.unscaledTime+.18f;if(Vector2.Distance(toolViews[i].anchoredPosition,destinations[i])<155)Place(i);else{LeanTween.move(toolViews[i],origins[i],GameSettings.Duration(.3f)).setEaseOutCubic();}}
  public void ResetTools(){if(!InteractiveReady||PageIndex!=1)return;State.tools=new bool[3];selected=-1;State.Save();for(int i=0;i<3;i++)toolViews[i].anchoredPosition=origins[i];Refresh();}
  public void StoreSketch(){if(!InteractiveReady||PageIndex!=4||State.sketchStored)return;State.sketchStored=true;State.Save();pop.Pop(.2f);LeanTween.value(gameObject,0,1,GameSettings.Duration(.55f)).setOnUpdate((float v)=>{closingHands.color=new Color(1,1,1,Mathf.Sin(v*Mathf.PI));}).setOnComplete(()=>Refresh());Refresh();}
  public void SetPaused(bool value) {
   if (value && (!IntroFinished || Moving || NoteOpen || dragging >= 0 || Drawing.Pressed)) return;
   Paused = value;
   chapterSettings.Show(value);
   if (value) {
    pencil.SetTimeline(10, 1, false);
    State.Save();
   }
  }
  public void Restart(){State=new StudioState();State.Save();SceneManager.LoadScene("StudioLife");}
  public void Complete(){if(PageIndex!=4||!CanAdvance)return;State.completed=true;State.Save();if(!DemoChapterFlow.ContinueFrom("studio"))Home();}
  public void Home(){State.Save();Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
  void Refresh(){
   if(pageLabel==null)return;pageLabel.text="0"+(PageIndex+1)+"  /  "+titles[PageIndex];overlay.Find("Studio page count").GetComponent<Text>().text=new string('·',PageIndex)+"●"+new string('·',4-PageIndex);
   for(int i=0;i<lampsOff.Count;i++){lampsOff[i].color=new Color(1,1,1,State.lampOn?0:1);lampsOn[i].color=new Color(1,1,1,State.lampOn?1:0);lightLayers[i].color=new Color(1,1,.94f,State.lampOn?.10f:0);}
   for(int i=0;i<3;i++){if(State.tools[i]&&!LeanTween.isTweening(toolViews[i].gameObject))toolViews[i].anchoredPosition=destinations[i];Buttons["tool-"+i].interactable=!State.tools[i];}
   for(int i=0;i<toolSlots.Count;i++)toolSlots[i].GetComponent<RawImage>().color=new Color(1,1,1,State.tools[i]?0:selected==i?.62f:.24f);
   openBook.color=new Color(1,1,1,State.sketchStored?0:1);closedBook.color=new Color(1,1,1,State.sketchStored?1:0);
   Buttons["store-sketch"].interactable=!State.sketchStored;
   hint.text="";
  }
  void PulseHint(){NudgeActiveObject();}
  void Update(){if(!IntroFinished)return;
   if(pending.Take(Ready&&dragging<0&&!Drawing.Pressed&&Requirements,Released)){Next();return;}
   if(!Paused&&!Moving&&!NoteOpen){float before=progress;progress=GameSettings.Data.reduceMotion?target:Mathf.SmoothDamp(progress,target,ref motionVelocity,Mathf.Lerp(.16f,.085f,GameSettings.Data.textSpeed),4.8f,Mathf.Min(.05f,Time.unscaledDeltaTime));if(Mathf.Abs(progress-target)<.001f){progress=target;motionVelocity=0;}shotProgress[PageIndex]=progress;if(progress==1&&before<1)completedAt[PageIndex]=Time.unscaledTime;ApplyPerformance(progress,before,true);}
   if(writingUntil>Time.unscaledTime&&!Paused)pencil.SetTimeline(.25f,.8f,true);else pencil.SetTimeline(10,1,false);
   next.GetComponent<RawImage>().color=Requirements?Color.white:new Color(1,1,1,.35f);finish.gameObject.SetActive(PageIndex==4&&CanAdvance);
   if(!GameSettings.Testing){if(Input.GetKeyDown(KeyCode.Escape)){if(NoteOpen)CloseNote();else SetPaused(!Paused);return;}if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.PageDown)||Input.GetKeyDown(KeyCode.Space))Next();if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.PageUp))Previous();}
  }
  static void TurnPose(RawImage before,RawImage after,float t){float eased=t*t*(3-2*t),width=Mathf.Max(.002f,Mathf.Abs(Mathf.Cos(eased*Mathf.PI)));before.color=new Color(1,1,1,t<.5f?1:0);after.color=new Color(1,1,1,t>=.5f?1:0);var scale=new Vector3(width,1+Mathf.Sin(t*Mathf.PI)*.025f,1);before.rectTransform.localScale=after.rectTransform.localScale=scale;}
  public Vector2 ControlScreen(string key)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,Buttons[key].transform.position);
  public Vector2 SlotScreen(int i)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,pages[1].TransformPoint(destinations[i]));
  public Vector2 FrameScreen(int i,Vector2 point)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,pages[i].TransformPoint(point));
  static AudioClip MakeKnock(){const int rate=44100;var data=new float[(int)(rate*.65f)];var rng=new System.Random(17);for(int i=0;i<data.Length;i++){float t=i/(float)rate;foreach(float start in new[]{.02f,.23f,.42f}){float p=t-start;if(p>=0&&p<.11f)data[i]+=(Mathf.Sin(p*2*Mathf.PI*180)*.3f+((float)rng.NextDouble()*2-1)*.25f)*Mathf.Exp(-65*p)*Mathf.Clamp01(p*1600);}}var clip=AudioClip.Create("Studio door knock original",data.Length,1,rate,false);clip.SetData(data,0);return clip;}
  void OnDestroy(){LeanTween.cancelAll();if(chapterInk!=null)Destroy(chapterInk);if(foley!=null&&foley.clip!=null)Destroy(foley.clip);}
 }
}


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
  public bool Paused => ChapterPause.IsPaused;
  public bool IntroFinished {get;private set;}
  public bool NoteOpen=>noteModal!=null&&noteModal.gameObject.activeSelf;
  public bool Ready=>IntroFinished&&!Moving&&!Paused&&!NoteOpen&&!ChapterPause.IsPaused;
  public bool Settled=>Mathf.Abs(progress-target)<.001f;
  public bool InteractiveReady=>Ready&&Settled&&(PageIndex==0||progress>=.619f);
  public bool Released=>Settled&&progress>.999f&&Time.unscaledTime-completedAt[PageIndex]>.10f;
  public float Progress=>progress;
  public int PlacedCount=>Array.FindAll(State.tools,x=>x).Length;
  public bool CanAdvance=>Ready&&Released&&Requirements;
  public bool Requirements=>PageIndex==1&&PlacedCount==3;
  public readonly Dictionary<string,Button> Buttons=new Dictionary<string,Button>();
  public Scroller Pager {get;private set;}
  const float Scale=.76f,Spacing=940;
  Canvas canvas;RectTransform viewport,overlay,noteModal;

  ChapterOpening intro;ChapterPopSound pop;WanxiSound sound;
  Text pageLabel,hint,noteText;Button next;
  readonly List<RectTransform> pages=new List<RectTransform>();
  readonly List<CanvasGroup> pageGroups=new List<CanvasGroup>();
  RawImage room,arrival,seated;
  RectTransform note;
  bool sitting, finishing;
  Material toolCutout;
  readonly List<RectTransform> toolViews=new List<RectTransform>(),toolSlots=new List<RectTransform>();
  static readonly Rect[] ToolCrops={new Rect(55,184,434,232),new Rect(1734,166,180,151),new Rect(1868,350,260,785)};
  static Vector2 At(Rect r)=>new Vector2((r.center.x/2276-.5f)*1440,(.5f-r.center.y/1280)*810);
  static Vector2 Size(Rect r)=>r.size*new Vector2(1440f/2276,810f/1280);
  static Rect UV(Rect r)=>new Rect(r.x/2276,1-r.yMax/1280,r.width/2276,r.height/1280);
  readonly Vector2[] origins={new Vector2(-193,35),new Vector2(-295,-189),new Vector2(223,-32)};
  readonly Vector2[] destinations=System.Array.ConvertAll(ToolCrops,At);
  readonly string[] toolIds={"scissors","tape","pencil-case"},toolNames={"Scissors","Tape","Pencil case"};
  static readonly Vector2 NoteAt=new Vector2(-345,220);
  int selected=-1,dragging=-1;Vector2 dragDown;float entered,progress,target,clickBlocked;
  readonly string[] titles={"Morning Plans","Tidying Up","A First Sketch","A Knock at the Door"};

  void Awake(){Instance=this;GameSettings.Load();
   EscapeRouter.Register(this, EscapeRouter.PopupPriority, () => NoteOpen, CloseNote);
   EscapeRouter.SetFallback(this, OpenSettings);
   State=new StudioState();State.Save();Application.targetFrameRate=60;LeanTween.init(4000);Camera.main.backgroundColor=StudioArt.Paper;
   sound=gameObject.AddComponent<WanxiSound>();sound.Initialize(!GameSettings.Testing);sound.MusicVolume=GameSettings.Data.music;sound.EffectsVolume=GameSettings.Data.effects;sound.Mood("roof","stay");
   pop=gameObject.AddComponent<ChapterPopSound>();pop.Initialize();
   Build();PageIndex=State.lastPage;Pager.JumpTo(PageIndex);Enter();intro=gameObject.AddComponent<ChapterOpening>();intro.Build(canvas.transform, 1, FinishIntro);
  }
  void Build(){
   var go=new GameObject("Studio paper canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
   var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   viewport=GameArt.Rect("Studio scrolling viewport",go.transform,Vector2.zero,new Vector2(1600,900));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<StudioWheelSurface>().chapter=this;
   var surface=GameArt.Rect("Studio wheel surface",viewport,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<Image>();surface.color=Color.clear;surface.gameObject.AddComponent<StudioWheelSurface>().chapter=this;
   for(int i=0;i<4;i++){var frame=GameArt.Rect("Studio shot "+(i+1),viewport,new Vector2(0,-i*Spacing),new Vector2(1440,810));frame.localScale=Vector3.one*Scale;pages.Add(frame);pageGroups.Add(frame.gameObject.AddComponent<CanvasGroup>());}
   room=Plate(pages[0],"morning");
   note=StudioArt.Draw("note",pages[0],NoteAt,140,"Pinned schedule note").rectTransform;
   ButtonAt("note",pages[0],NoteAt,new Vector2(170,190),OpenNote);
   arrival=Plate(pages[0],"arrival");
   seated=Plate(pages[0],"seated");
   BuildTools();
   BuildDrawing();
   Plate(pages[3],"morning");
   var scroll=GameArt.Rect("Studio FancyScrollView pager",go.transform,Vector2.zero,new Vector2(1600,900));Pager=scroll.gameObject.AddComponent<Scroller>();JsonUtility.FromJsonOverwrite("{\"viewport\":null,\"scrollSensitivity\":1}",Pager);Pager.Draggable=false;Pager.Inertia=false;Pager.MovementType=MovementType.Clamped;Pager.SetTotalCount(pages.Count);Pager.OnValueChanged(RenderScroll);
   overlay=GameArt.Rect("Studio reading controls",go.transform,Vector2.zero,new Vector2(1600,900));
   ButtonAt("room-click",overlay,Vector2.zero,new Vector2(4000,3000),ClickRoom).gameObject.AddComponent<StudioWheelSurface>().chapter=this;
   Buttons["previous"]=StudioArt.Icon("previous",2,overlay,new Vector2(-750,-390),Previous,48);next=StudioArt.Icon("next",3,overlay,new Vector2(750,-390),Next,48);Buttons["next"]=next;
   var menu=GameArt.Button("studio-menu",overlay,"Menu",new Vector2(710,380),new Vector2(120,45),OpenSettings,false,20);menu.GetComponentInChildren<Text>().font=GameArt.ChineseHand;Buttons["menu"]=menu;
   pageLabel=StudioArt.Label("Studio page heading",overlay,"",new Vector2(0,365),new Vector2(950,50),23);
   hint=StudioArt.Label("Studio interaction hint",overlay,"",new Vector2(0,-355),new Vector2(1150,48),20);hint.gameObject.SetActive(false);
   StudioArt.Label("Studio page count",overlay,"",new Vector2(0,-425),new Vector2(1000,30),15);
   BuildNote();BuildObjectFeedback();BuildPerformance();if(FindObjectOfType<EventSystem>()==null)new GameObject("Studio input",typeof(EventSystem),typeof(StandaloneInputModule));
  }
  static RawImage Crop(Transform parent,Texture source,Rect crop,string name){
   var image=GameArt.Rect(name,parent,At(crop),Size(crop)).gameObject.AddComponent<RawImage>();
   image.texture=source;
   image.uvRect=UV(crop);
   image.raycastTarget=false;
   return image;
  }
  static RawImage Plate(Transform parent,string id){
   return Crop(parent,Resources.Load<Texture2D>("StudioLife/"+id),new Rect(0,0,2276,1280),id+" background");
  }
  Button ButtonAt(string key,Transform parent,Vector2 pos,Vector2 size,Action action){var b=GameArt.Button(key,parent,"",pos,size,action,false);Buttons[key]=b;return b;}
  void BuildTools() {
   var page = pages[1];
   var background=Plate(page,"desktop");
   toolCutout=new Material(Resources.Load<Shader>("StudioLife/DeskInk"));
   for(int i=0;i<toolIds.Length;i++){
    int index=i;
    var r=ToolCrops[i];
    // Use the blank desk from the same plate underneath the movable cutouts.
    var patch=Crop(background.transform,background.texture,r,"Bare desk");
    patch.uvRect=UV(new Rect(588,205,48,42));
    if(i==0)Crop(background.transform,background.texture,new Rect(430,330,64,90),"Notebook corner");
    var ghost=Crop(page,background.texture,r,"Tool destination "+i);
    ghost.material=toolCutout;
    toolSlots.Add(ghost.rectTransform);
    ButtonAt("slot-"+i,page,destinations[i],Size(r),()=>PlaceSelected(index));
   }
   var grips=System.Array.ConvertAll(ToolCrops,Size);
   for(int i=0;i<toolIds.Length;i++){
    int index=i;
    var root=GameArt.Rect("Movable "+toolIds[i],page,origins[i],grips[i]);
    toolViews.Add(root);
    var prop=Crop(root,background.texture,ToolCrops[i],toolIds[i]);
    prop.rectTransform.anchoredPosition=Vector2.zero;
    prop.material=toolCutout;
    var hit = ButtonAt("tool-" + i, root, Vector2.zero, grips[i], () => SelectTool(index));
    var pointer = hit.gameObject.AddComponent<StoryPointer>();
    pointer.down = e => BeginDrag(index, e);
    pointer.drag = e => DragTool(index, e);
    pointer.up = e => EndDrag(index, e);
   }
   Buttons["reset-tools"] = StudioArt.Icon("reset-tools", 0, page, new Vector2(641, 335), ResetTools, 50);
  }

  void BuildDrawing(){
   var board=Plate(pages[2],"desktop");
   var r=new Rect(494,450,711,645);
   var area=GameArt.Rect("Responsive pencil paper",board.transform,At(r),Size(r));
   area.gameObject.AddComponent<RawImage>();
   Drawing=area.gameObject.AddComponent<StudioDrawing>();
   Drawing.Build(this,board,new Rect(.246f,.202f,.441f,.632f));
  }
  void BuildNote(){noteModal=GameArt.Rect("Schedule close-up",overlay,Vector2.zero,new Vector2(1600,900));noteModal.gameObject.AddComponent<StudioWheelSurface>().chapter=this;noteShade=noteModal.gameObject.AddComponent<Image>();noteShade.color=Color.clear;notePaper=GameArt.Rect("Held schedule paper",noteModal,Vector2.zero,new Vector2(500,600));StudioArt.Draw("note",notePaper,Vector2.zero,470);
   noteText=StudioArt.Label("Today schedule",notePaper,"Today's Plan\n\nTidy up\nDraw for a while",Vector2.zero,new Vector2(340,350),30);
   Buttons["note-close"]=StudioArt.Icon("note-close",8,notePaper,new Vector2(210,240),CloseNote,46);noteModal.gameObject.SetActive(false);
  }
  void OpenSettings() {
   if (NoteOpen) { CloseNote(); return; }
   if (!Ready || dragging >= 0 || Drawing.Pressed) return;
   InGameSettings.Toggle(() => { GameShell.ReturnToChapters = true; Home(); });
  }
  void ClickRoom() {
   if (!Ready || PageIndex != 0 || sitting) return;
   if (!State.lampOn) {
    State.lampOn=true;
    State.habitObject="lamp";
    State.Save();
    GameSfx.Play("light_switch_on", .38f);
    Refresh();
   } else if (State.noteSeen) {
    StartCoroutine(SitDown());
   }
  }
  IEnumerator SitDown() {
   sitting=true;
   GameSfx.Play("cloth_sit", .32f);
   Refresh();
   yield return ChapterPause.Wait(GameSettings.Duration(.75f));
   arrival.color=Color.clear;
   seated.color=Color.white;
   yield return ChapterPause.Wait(GameSettings.Duration(.85f));
   sitting=false;
   Navigate(1);
  }
  IEnumerator EndChapter() {
   finishing = true;
   yield return ChapterPause.Wait(.55f);
   var veil = GameArt.Rect("Drawing transition", viewport, Vector2.zero, new Vector2(1600, 900))
       .gameObject.AddComponent<Image>();
   veil.color = new Color(StudioArt.Paper.r, StudioArt.Paper.g, StudioArt.Paper.b, 0);
   veil.raycastTarget = false;
   yield return FadeTransition(veil, 0, 1, GameSettings.Duration(.85f));
   PageIndex = 3;
   Pager.JumpTo(PageIndex);
   Enter();
   veil.transform.SetAsLastSibling();
   yield return ChapterPause.Wait(.20f);
   yield return FadeTransition(veil, 1, 0, GameSettings.Duration(1.05f));
   Destroy(veil.gameObject);
   yield return ChapterPause.Wait(1.65f);
   GameSfx.Play("door_knock", .46f);
   yield return ChapterPause.Wait(1.15f);
   Complete();
  }
  IEnumerator FadeTransition(Image veil, float from, float to, float duration) {
   float elapsed = 0;
   while (elapsed < duration) {
    yield return null;
    elapsed += ChapterPause.Delta;
    float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
    var color = veil.color;
    color.a = Mathf.Lerp(from, to, t);
    veil.color = color;
   }
   var final = veil.color;
   final.a = to;
   veil.color = final;
  }
  public void SkipIntro(){intro.Complete();}
  void FinishIntro(){IntroFinished=true;entered=Time.unscaledTime;Refresh();}
  void RenderScroll(float value){for(int i=0;i<pages.Count;i++){float d=value-i;pages[i].anchoredPosition=new Vector2(0,d*Spacing);pages[i].gameObject.SetActive(Mathf.Abs(d)<1.2f);}}
  void Enter(){
   if(PageIndex!=1){shotProgress[PageIndex]=shotTargets[PageIndex]=1;}
   progress=shotProgress[PageIndex];target=shotTargets[PageIndex];motionVelocity=0;entered=Time.unscaledTime;ApplyPerformance(progress,progress,false);State.lastPage=PageIndex;State.Save();selected=-1;dragging=-1;Refresh();}
  void Navigate(int index){if(!Ready||index<0||index>=pages.Count)return;GameSfx.PageTurn(index > PageIndex);Moving=true;int n=index;Pager.ScrollTo(n,GameSettings.Duration(.62f),Ease.InOutCubic,()=>{PageIndex=n;Moving=false;Enter();});}
  PageImpulse pending;
  public void Wheel(float delta){
   if (Mathf.Abs(delta)<.001f || finishing || ChapterPause.IsPaused) return;
   if (NoteOpen) {
    if (delta < 0 && !noteAnimating) CloseNote();
    return;
   }
   if (PageIndex == 0) {
    if (delta >= 0 || !Ready || sitting) return;
    if (!State.lampOn || State.noteSeen) ClickRoom();
    else OpenNote();
    return;
   }
   if (PageIndex != 1) return;
   if(!Ready||dragging>=0||Drawing.Pressed||Mathf.Abs(delta)<.001f)return;
   pending.Offer(delta,progress,target,Requirements&&!Released);
   if(delta<0&&Released&&Requirements){Navigate(PageIndex+1);return;}
   if(delta>0&&Settled&&target<.001f){if(PageIndex>0)Navigate(PageIndex-1);return;}
   target=Mathf.Clamp(target-delta*.22f,0,Requirements?1:.62f);shotTargets[PageIndex]=target;
   if(delta<0&&!Requirements&&InteractiveReady)PulseHint();
  }
  public void Next(){Wheel(-1);}public void Previous(){Wheel(1);}
  public void OpenNote(){if(!InteractiveReady||PageIndex!=0||!State.lampOn)return;GameSfx.Play("sticky_note_touch", .39f);StartCoroutine(MoveNote(true));}
  public void CloseNote(){if(!NoteOpen||noteAnimating)return;StartCoroutine(MoveNote(false));}
  public void SelectTool(int i){if(!InteractiveReady||PageIndex!=1||State.tools[i]||Time.unscaledTime<clickBlocked)return;selected=i;Refresh();PlayToolPickup(i);}
  public void PlaceSelected(int slot){if(!InteractiveReady||PageIndex!=1||selected<0)return;if(selected!=slot){PulseHint();return;}Place(slot);}
  void Place(int i){State.tools[i]=true;State.habitObject=toolIds[i];State.Save();LeanTween.move(toolViews[i],destinations[i],GameSettings.Duration(.32f)).setEaseOutBack();selected=-1;pop.Pop(.3f);Refresh();}
  void BeginDrag(int i,PointerEventData e){if(!InteractiveReady||PageIndex!=1||State.tools[i])return;dragging=i;if(selected!=i)PlayToolPickup(i);dragDown=e.position;toolViews[i].parent.SetAsLastSibling();}
  void PlayToolPickup(int i) {
   if (i == 0) GameSfx.Play("scissors_pickup", .31f);
   else if (i == 1) GameSfx.Play("tape_peel", .26f);
   else GameSfx.Play("pencil_case_rustle", .29f);
  }
  void DragTool(int i,PointerEventData e){if(dragging!=i||!Ready)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(pages[1],e.position,canvas.worldCamera,out var p);toolViews[i].anchoredPosition=new Vector2(Mathf.Clamp(p.x,-610,610),Mathf.Clamp(p.y,-260,260));}
  void EndDrag(int i,PointerEventData e){if(dragging!=i)return;dragging=-1;if(Vector2.Distance(e.position,dragDown)<12)return;clickBlocked=Time.unscaledTime+.18f;if(Vector2.Distance(toolViews[i].anchoredPosition,destinations[i])<155)Place(i);else{LeanTween.move(toolViews[i],origins[i],GameSettings.Duration(.3f)).setEaseOutCubic();}}
  public void ResetTools(){if(!InteractiveReady||PageIndex!=1)return;State.tools=new bool[3];selected=-1;State.Save();for(int i=0;i<3;i++)toolViews[i].anchoredPosition=origins[i];Refresh();}
  public void Complete(){if(PageIndex!=3||!finishing)return;State.completed=true;State.Save();if(!DemoChapterFlow.ContinueFrom("studio"))Home();}
  public void Home(){State.Save();Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
  void Refresh(){
   if(pageLabel==null)return;pageLabel.text="0"+(PageIndex+1)+"  /  "+titles[PageIndex];overlay.Find("Studio page count").GetComponent<Text>().text=new string('·',PageIndex)+"●"+new string('·',pages.Count-1-PageIndex);
   room.color=State.lampOn?Color.white:GameArt.Hex("373239");
   note.GetComponent<RawImage>().color=room.color;
   arrival.color=sitting ? Color.white : Color.clear;
   if(!sitting)seated.color=Color.clear;
   Buttons["room-click"].gameObject.SetActive(PageIndex==0&&!sitting&&(!State.lampOn||State.noteSeen));
   Buttons["previous"].gameObject.SetActive(PageIndex==1);
   next.gameObject.SetActive(PageIndex==1);
   for(int i=0;i<3;i++){if(State.tools[i]&&!LeanTween.isTweening(toolViews[i].gameObject))toolViews[i].anchoredPosition=destinations[i];Buttons["tool-"+i].interactable=!State.tools[i];}
   for(int i=0;i<toolSlots.Count;i++)toolSlots[i].GetComponent<RawImage>().color=new Color(1,1,1,State.tools[i]?0:selected==i?.62f:.24f);
   hint.text="";
  }
  void PulseHint(){NudgeActiveObject();}
  void Update(){if(!IntroFinished||ChapterPause.IsPaused||EscapeRouter.ConsumedThisFrame)return;
   if(PageIndex==2 && State.strokes==2 && !Drawing.Pressed && Ready && !finishing){StartCoroutine(EndChapter());return;}
   if(pending.Take(Ready&&dragging<0&&!Drawing.Pressed&&Requirements,Released)){Next();return;}
   if(!Paused&&!Moving&&!NoteOpen){float before=progress;progress=GameSettings.Data.reduceMotion?target:Mathf.SmoothDamp(progress,target,ref motionVelocity,Mathf.Lerp(.16f,.085f,GameSettings.Data.textSpeed),4.8f,Mathf.Min(.05f,Time.unscaledDeltaTime));if(Mathf.Abs(progress-target)<.001f){progress=target;motionVelocity=0;}shotProgress[PageIndex]=progress;if(progress==1&&before<1)completedAt[PageIndex]=Time.unscaledTime;ApplyPerformance(progress,before,true);}
   next.GetComponent<RawImage>().color=Requirements?Color.white:new Color(1,1,1,.35f);
   if(!GameSettings.Testing){if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.PageDown)||Input.GetKeyDown(KeyCode.Space))Next();if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.PageUp))Previous();}
  }
  public Vector2 ControlScreen(string key)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,Buttons[key].transform.position);
  public Vector2 SlotScreen(int i)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,pages[1].TransformPoint(destinations[i]));
  public Vector2 FrameScreen(int i,Vector2 point)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,pages[i].TransformPoint(point));
  void OnDestroy(){Destroy(toolCutout);LeanTween.cancelAll();}
 }
}


using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Wanxi.NotebookCurl;
namespace Wanxi.Game {
 // Shell compatibility name. Motion is a ring-bound notebook, with separate book flight and leaf rotation.
 public sealed class NotebookMovie:MonoBehaviour {
  public bool Busy {get;private set;}
  public bool Playing=>Busy&&AnimatedFrames>0;
  public string Kind {get;private set;}="open";
  public string Phase {get;private set;}="waiting";
  public float Progress {get;private set;}
  public int AnimatedFrames {get;private set;}
  public int CompletedFilms {get;private set;}
  public string Failure=>null;
  public bool Realtime=>Book!=null;
  public BoundNotebookLeaf Surface=>Book.Front;
  public SettingsBook Book {get;private set;}
  public DeskMotionSound DeskSound {get;private set;}
  public NotebookFoley Sound {get;private set;}
  CanvasGroup controls;Image blocker;Texture2D snapshot;Rect uv;
  public void Build(CanvasGroup content,bool chapter=false){
   controls=content;DeskSound=gameObject.AddComponent<DeskMotionSound>();DeskSound.Build();Sound=gameObject.AddComponent<NotebookFoley>();Sound.Initialize();
   Book=gameObject.AddComponent<SettingsBook>();Book.Build(content,chapter);
   blocker=GameArt.Rect("Notebook animation input shield",transform,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<Image>();blocker.color=Color.clear;
   Busy=!chapter;controls.alpha=0;controls.interactable=controls.blocksRaycasts=false;if(!chapter)StartCoroutine(OpenWhenActive());
  }
  IEnumerator OpenWhenActive(){while(GameShell.Instance.ActivePage!="settings"||GameShell.Instance.Navigator.IsInTransition)yield return null;yield return Animate("open",null);}
  public IEnumerator Open(){yield return Animate("open",null);}
  public IEnumerator Close(){yield return Animate("close",null);}
  public void Turn(Action change,bool backwards,Action restore){if(!Busy)StartCoroutine(Animate(backwards?"turn-back":"turn",change,restore));}
  IEnumerator Animate(string kind,Action change,Action restore=null){
   Busy=true;Kind=kind;Progress=0;AnimatedFrames=0;controls.interactable=controls.blocksRaycasts=false;blocker.gameObject.SetActive(true);bool closing=kind=="close";
   if(GameSettings.Data.reduceMotion){
    if(kind=="open")GameSfx.Play("notebook_open", .29f);
    else if(closing)GameSfx.Play("notebook_close", .34f);
    else GameSfx.PageTurn(kind!="turn-back");
    change?.Invoke();Book.SetOpen();if(closing)Book.SetFlight(0);controls.alpha=closing?0:1;yield return new WaitForSecondsRealtime(.05f);Finish(closing);yield break;
   }
   if(kind=="open"){
    DeskSound.Play();
    controls.alpha=1;Book.SetCover(0);Phase="fly-out";bool cue=false;
    yield return Motion(1.36f,t=>{float seconds=t*1.36f;Book.SetFlight(Mathf.Clamp01(seconds/.72f));float opening=Mathf.InverseLerp(.68f,1.36f,seconds);Book.SetCover(360*Smooth(opening));Phase=seconds<.68f?"fly-out":"cover-open";if(!cue&&seconds>=.68f){cue=true;Sound.Play(.68f,"notebook_open");}Progress=t;});
    Book.SetFlight(1);Book.SetCover(360);
   }else if(closing){
    DeskSound.Play(true);
    Phase="cover-close";Sound.Play(.68f,"notebook_close");
    yield return Motion(1.36f,t=>{float seconds=t*1.36f;Book.SetCover(360*(1-Smooth(Mathf.Clamp01(seconds/.68f))));Book.SetFlight(seconds<=.68f?1:1-Mathf.InverseLerp(.68f,1.36f,seconds));Phase=seconds<=.68f?"cover-close":"fly-back";Progress=t;});
    controls.alpha=0;Book.SetFlight(0);
   }else{
    Phase="page-turn";
    Book.EndTurn();
    bool backwards=kind=="turn-back";
    // On a return turn the destination leaf travels from behind the binding.
    if(backwards)change();
    Capture();
    if(backwards)restore();else change();
    Sound.Play(.91f);
    yield return Motion(.91f,t=>{
     float p=Mathf.SmoothStep(0,1,t);
     Book.SetTurn(snapshot,uv,(backwards?1-p:p)*360);
     Progress=t;
    });
    if(backwards)change();
    Book.EndTurn();
   }
   Finish(closing);
  }
  IEnumerator Motion(float duration,Action<float> draw){float elapsed=0;draw(0);while(elapsed<duration){elapsed=Mathf.Min(duration,elapsed+Mathf.Min(Time.unscaledDeltaTime,1f/30));draw(elapsed/duration);AnimatedFrames++;yield return null;}draw(1);}
  static float Smooth(float t)=>t*t*t*(t*(t*6-15)+10);
  // Screen-space overlays are excluded from Camera.Render. Bind the notebook
  // to a temporary camera only while capturing the leaf, before presenting the frame.
  void Capture(){
   var canvas=GetComponentInParent<Canvas>();
   if(canvas.renderMode!=RenderMode.ScreenSpaceOverlay){CapturePage();return;}
   var cam=new GameObject("Notebook capture").AddComponent<Camera>();
   cam.enabled=false;
   cam.orthographic=true;
   cam.transform.position=new Vector3(0,0,-100);
   cam.clearFlags=CameraClearFlags.SolidColor;
   cam.cullingMask=1<<canvas.gameObject.layer;
   try{
    canvas.worldCamera=cam;
    canvas.renderMode=RenderMode.ScreenSpaceCamera;
    CapturePage();
   }finally{
    canvas.renderMode=RenderMode.ScreenSpaceOverlay;
    canvas.worldCamera=null;
    Destroy(cam.gameObject);
    Canvas.ForceUpdateCanvases();
   }
  }
  void CapturePage(){
   Book.CaptureMode(true);Canvas.ForceUpdateCanvases();var cam=GetComponentInParent<Canvas>().worldCamera;var old=cam.targetTexture;var active=RenderTexture.active;
   var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   if(snapshot==null||snapshot.width!=Screen.width||snapshot.height!=Screen.height){if(snapshot!=null)Destroy(snapshot);snapshot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);}
   snapshot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);snapshot.Apply(false);cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
   var corners=new Vector3[4];Book.Front.rectTransform.GetWorldCorners(corners);var a=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);var b=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);uv=new Rect(a.x/Screen.width,a.y/Screen.height,(b.x-a.x)/Screen.width,(b.y-a.y)/Screen.height);Book.CaptureMode(false);
  }
  void Finish(bool closing){Progress=1;Phase="settled";if(AnimatedFrames>0)CompletedFilms++;Sound.Stop();Book.EndTurn();if(!closing)Book.SetOpen();blocker.gameObject.SetActive(false);controls.alpha=closing?0:1;controls.interactable=controls.blocksRaycasts=!closing;Busy=false;}
  void OnDestroy(){if(Sound!=null)Sound.Stop();if(snapshot!=null)Destroy(snapshot);}
 }
}

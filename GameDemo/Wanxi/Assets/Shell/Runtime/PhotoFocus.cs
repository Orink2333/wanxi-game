using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class PhotoFocus:MonoBehaviour {
  const int Lily = 2;
  const float LilyLiftStart = .23f;
  public bool IsOpen {get;private set;}
  public bool Busy {get;private set;}
  public float Progress {get;private set;}
  public int Selected {get;private set;}
  public DeskPhotoSurface Surface {get;private set;}
  public LilyPaperSurface LilyPaper {get;private set;}
  public DeskMotionSound Sound {get;private set;}
  HomeDesk desk;RectTransform overlay,clock;Vector2 clockHome;DeskScatter clearing;CanvasGroup labels,caption;Text nameLabel;
  Image lilyBackdrop;
  public void Build(HomeDesk owner){
   desk=owner;Sound=gameObject.AddComponent<DeskMotionSound>();Sound.Build();
   overlay=GameArt.Rect("Polaroid focus overlay",transform,Vector2.zero,new Vector2(1600,900));var hit=overlay.gameObject.AddComponent<Image>();hit.color=Color.clear;var close=overlay.gameObject.AddComponent<Button>();close.transition=Selectable.Transition.None;close.onClick.AddListener(Close);
   clearing=overlay.gameObject.AddComponent<DeskScatter>();clearing.Build(overlay,2);
   var ghost=GameArt.Rect("Home labels during photo flight",overlay,Vector2.zero,new Vector2(1600,900));labels=ghost.gameObject.AddComponent<CanvasGroup>();labels.blocksRaycasts=false;
   foreach(string key in new[]{"start","settings","quit"}){var button=GameShell.Instance.Buttons[key];var copy=Instantiate(button.GetComponentInChildren<Text>(),ghost);copy.rectTransform.anchoredPosition=((RectTransform)button.transform).anchoredPosition;copy.raycastTarget=false;}
   var liveClock=Instantiate(desk.ClockGroup,overlay);clock=liveClock.GetComponent<RectTransform>();clockHome=clock.anchoredPosition;liveClock.alpha=1;liveClock.blocksRaycasts=false;
   Surface=GameArt.Rect("Original protagonist Polaroid in flight",overlay,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<DeskPhotoSurface>();Surface.Initialize();Surface.raycastTarget=false;
   lilyBackdrop = GameArt.Rect("Paper wash behind the lily drawing", overlay, Vector2.zero, new Vector2(1600,900)).gameObject.AddComponent<Image>();
   lilyBackdrop.raycastTarget = false;
   lilyBackdrop.gameObject.SetActive(false);
   LilyPaper = GameArt.Rect("Lily drawing in flight", overlay, Vector2.zero, new Vector2(1600,900)).gameObject.AddComponent<LilyPaperSurface>();
   LilyPaper.Initialize();
   LilyPaper.gameObject.SetActive(false);
   var info=GameArt.Rect("Photo caption",overlay,new Vector2(0,-335),new Vector2(650,85));caption=info.gameObject.AddComponent<CanvasGroup>();caption.blocksRaycasts=false;nameLabel=GameArt.Text("Photo owner",info,"Lin Wan",new Vector2(0,15),new Vector2(500,40),25,GameArt.Hex("6A4960"));nameLabel.font=GameArt.ChineseHand;GameArt.Text("Photo return hint",info,"Click outside to close",new Vector2(0,-25),new Vector2(500,32),17,GameArt.Plum);
   SetPose(0);overlay.gameObject.SetActive(false);
   EscapeRouter.Register(this,EscapeRouter.FocusPriority,()=>IsOpen,Close);
  }
  public void Open(int index){
   if (index < 0 || index > 1) return;
   OpenArtwork(index);
  }
  public void OpenLily() => OpenArtwork(Lily);

  void OpenArtwork(int index){
   if (IsOpen || !GameShell.Instance.Ready || GameShell.Instance.ActivePage != "home") return;

   Selected = index;
   bool showLily = index == Lily;
   Surface.gameObject.SetActive(!showLily);
   clearing.SetVisible(!showLily);
   LilyPaper.gameObject.SetActive(showLily);
   lilyBackdrop.gameObject.SetActive(showLily);
   nameLabel.gameObject.SetActive(!showLily);
   if (!showLily) {
    Surface.Select(index);
    clearing.SetLifted(index == 0 ? 2 : 9);
    nameLabel.text = index == 0 ? "Lin Wan" : "Xia Xi";
   }

   IsOpen = true;
   SetPose(0);
   overlay.gameObject.SetActive(true);
   overlay.SetAsLastSibling();
   desk.ClockGroup.alpha = 0;
   StartCoroutine(Animate(false));
  }
  public void Close(){if(IsOpen&&!Busy)StartCoroutine(Animate(true));}
  IEnumerator Animate(bool returning){
   Busy=true;Sound.Play(returning);float duration=GameSettings.Data.reduceMotion?.12f:.76f,elapsed=0;
   while(elapsed<duration){elapsed=Mathf.Min(duration,elapsed+Mathf.Min(Time.unscaledDeltaTime,1f/30));float t=elapsed/duration;t=t*t*t*(t*(t*6-15)+10);SetPose(returning?1-t:t);yield return null;}
   SetPose(returning?0:1);Busy=false;if(returning){IsOpen=false;overlay.gameObject.SetActive(false);desk.ClockGroup.alpha=1;}
  }
  void SetPose(float t){
   Progress = t;
   desk.FocusLily(Selected == Lily ? Mathf.SmoothStep(0, 1, t / LilyLiftStart) : 0);
   if (Selected == Lily) {
    // Fade the desk while the drawing is still in place, then lift it cleanly off the tablet.
    var wash = GameArt.Hex("FCE9E2");
    wash.a = Mathf.SmoothStep(0, 1, t / LilyLiftStart);
    lilyBackdrop.color = wash;
    LilyPaper.SetProgress(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LilyLiftStart, 1, t)));
    clearing.SetProgress(0);
   } else {
    Surface.SetProgress(t);
    clearing.SetProgress(t);
   }
   clock.anchoredPosition = clockHome + clearing.Offset(9);
   labels.alpha = 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.38f,t));
   caption.alpha = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,t));
  }

 }
}

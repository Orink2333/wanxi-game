using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class WatchFocus:MonoBehaviour {
  public bool IsOpen {get;private set;}
  public bool Busy {get;private set;}
  public float Progress {get;private set;}
  public DeskClock Clock {get;private set;}
  public DeskMotionSound Sound {get;private set;}
  public DeskWatchSurface Surface {get;private set;}
  HomeDesk desk;RectTransform overlay,digits;CanvasGroup live,caption;DeskScatter clearing;CanvasGroup labels;Material watch;bool closing;
  public void Build(HomeDesk owner){
   desk=owner;Sound=gameObject.AddComponent<DeskMotionSound>();Sound.Build();GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
   overlay=GameArt.Rect("Watch focus overlay",transform,Vector2.zero,new Vector2(1600,900));
   var hit=overlay.gameObject.AddComponent<Image>();hit.color=Color.clear;
   clearing=overlay.gameObject.AddComponent<DeskScatter>();clearing.Build(overlay,10);
   var ghost=GameArt.Rect("Home labels during watch focus",overlay,Vector2.zero,new Vector2(1600,900));labels=ghost.gameObject.AddComponent<CanvasGroup>();labels.blocksRaycasts=false;
   foreach(string key in new[]{"start","settings","quit"}){var button=GameShell.Instance.Buttons[key];var source=button.GetComponentInChildren<Text>();var copy=Instantiate(source,ghost);copy.rectTransform.anchoredPosition=((RectTransform)button.transform).anchoredPosition;copy.raycastTarget=false;}
   var close=overlay.gameObject.AddComponent<Button>();close.transition=Selectable.Transition.None;close.onClick.AddListener(Close);
   Surface=GameArt.Rect("Watch flying from exact team desk pixels",overlay,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<DeskWatchSurface>();Surface.raycastTarget=false;Surface.Source=Resources.Load<Texture2D>("HomeLayout/desk-layout");watch=new Material(Shader.Find("Wanxi/DeskWatch"));watch.SetTexture("_Watch",Resources.Load<Texture2D>("HomeObjects/watch-transparent"));watch.SetTexture("_Owners",Resources.Load<Texture2D>("GameConfig/DeskObjectOwners"));Surface.material=watch;
   digits=GameArt.Rect("Live time follows flying watch face",overlay,Vector2.zero,new Vector2(88,35));live=digits.gameObject.AddComponent<CanvasGroup>();live.blocksRaycasts=false;
   var patch=digits.gameObject.AddComponent<Image>();patch.color=GameArt.Hex("6A4960");patch.raycastTarget=false;var label=GameArt.Text("Live local time",digits,"",Vector2.zero,new Vector2(90,38),27,GameArt.Hex("F9E0D8"));label.fontStyle=FontStyle.Bold;Clock=digits.gameObject.AddComponent<DeskClock>();Clock.label=label;Clock.Refresh();
   var info=GameArt.Rect("Watch calendar and return",overlay,new Vector2(0,-380),new Vector2(650,70));caption=info.gameObject.AddComponent<CanvasGroup>();caption.blocksRaycasts=false;GameArt.Text("Local date",info,System.DateTime.Now.ToString("yyyy.MM.dd"),new Vector2(0,16),new Vector2(500,32),22,GameArt.Hex("6A4960"));GameArt.Text("Watch return hint",info,"Click outside to close",new Vector2(0,-20),new Vector2(500,30),17,GameArt.Plum);
   SetPose(0);overlay.gameObject.SetActive(false);
   EscapeRouter.Register(this,EscapeRouter.FocusPriority,()=>IsOpen,Close);
  }
  public void Open(){if(IsOpen||!GameShell.Instance.Ready||GameShell.Instance.ActivePage!="home")return;IsOpen=true;overlay.gameObject.SetActive(true);overlay.SetAsLastSibling();desk.ClockGroup.alpha=0;Clock.Refresh();StartCoroutine(Animate(false));}
  public void Close(){if(!IsOpen||Busy||closing)return;StartCoroutine(Animate(true));}
  IEnumerator Animate(bool returning){Busy=true;closing=returning;Sound.Play(returning);float duration=GameSettings.Data.reduceMotion?.12f:.76f;float elapsed=0;
   while(elapsed<duration){elapsed=Mathf.Min(duration,elapsed+Mathf.Min(Time.unscaledDeltaTime,1f/30));float t=elapsed/duration;t=t*t*t*(t*(t*6-15)+10);SetPose(returning?1-t:t);yield return null;}
   SetPose(returning?0:1);Busy=false;closing=false;if(returning){IsOpen=false;overlay.gameObject.SetActive(false);desk.ClockGroup.alpha=1;}
  }
  void SetPose(float t){Progress=t;Surface.SetProgress(t);clearing.SetProgress(t);labels.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.38f,t));digits.anchoredPosition=DeskWatchSurface.Position(new Vector2(920,424),t);digits.localEulerAngles=new Vector3(0,0,Mathf.Lerp(-20,0,t));float size=Mathf.Lerp(.65f,1,t);digits.localScale=Vector3.one*size;caption.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,t));}

  void OnDestroy(){if(watch!=null)Destroy(watch);}
 }
}

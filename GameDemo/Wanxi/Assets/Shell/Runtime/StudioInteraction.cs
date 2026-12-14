using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed partial class StudioChapter {
  public StudioDrawing Drawing {get;private set;}
  public bool NoteAnimating=>noteAnimating;
  public bool WrittenInstructionsVisible=>hint.gameObject.activeInHierarchy;
  public Texture SuppliedTitle=>GameArt.Texture("chapter_1");
  RectTransform notePaper;Image noteShade;bool noteAnimating;
  StudioObjectFeedback noteFeedback;
  public StudioAttentionCue NoteCue {get;private set;}
  void BuildObjectFeedback(){
   noteFeedback=Feedback(Buttons["note"],pages[0].Find("Pinned schedule note") as RectTransform,()=>InteractiveReady&&PageIndex==0&&State.lampOn&&!State.noteSeen);
   for(int i=0;i<3;i++){int n=i;Feedback(Buttons["tool-"+i],toolViews[i].GetChild(0) as RectTransform,()=>InteractiveReady&&PageIndex==1&&!State.tools[n]);}
   NoteCue=Attention(pages[0],"Schedule paper invitation",NoteAt,new Vector2(190,215),noteFeedback.Art.GetSiblingIndex(),()=>InteractiveReady&&PageIndex==0&&State.lampOn&&!State.noteSeen);
  }
  StudioAttentionCue Attention(RectTransform parent,string name,Vector2 position,Vector2 size,int order,System.Func<bool> available){var root=GameArt.Rect(name,parent,position,size);root.SetSiblingIndex(order);var cue=root.gameObject.AddComponent<StudioAttentionCue>();cue.Available=available;return cue;}
  StudioObjectFeedback Feedback(Button button,RectTransform art,System.Func<bool> available){var f=button.gameObject.AddComponent<StudioObjectFeedback>();f.Art=art;f.Available=available;return f;}
  void NudgeActiveObject(){if(PageIndex==0){if(State.lampOn&&!State.noteSeen)noteFeedback.Nudge();}else if(PageIndex==1)for(int i=0;i<3;i++)if(!State.tools[i]){var f=Buttons["tool-"+i].GetComponent<StudioObjectFeedback>();f.Nudge();break;}}
  IEnumerator MoveNote(bool opening){
   noteAnimating=true;var point=overlay.InverseTransformPoint(Buttons["note"].transform.position);noteModal.gameObject.SetActive(true);sound.Paper();
   float duration=GameSettings.Duration(opening?.48f:.34f),start=Time.unscaledTime;
   while(Time.unscaledTime-start<duration){float t=Mathf.Clamp01((Time.unscaledTime-start)/duration);float amount=Mathf.SmoothStep(0,1,opening?t:1-t);notePaper.anchoredPosition=Vector2.Lerp(point,Vector2.zero,amount);notePaper.localScale=Vector3.one*Mathf.Lerp(.165f,1,amount);notePaper.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-4,0,amount));noteShade.color=new Color(.25f,.19f,.14f,.14f*amount);yield return null;}
   notePaper.anchoredPosition=opening?Vector2.zero:(Vector2)point;notePaper.localScale=Vector3.one*(opening?1:.165f);notePaper.localRotation=Quaternion.identity;noteAnimating=false;
   if(!opening){noteModal.gameObject.SetActive(false);State.noteSeen=true;State.Save();Refresh();}
  }
  public void PencilMoved(){GameSfx.DrawingMotion();}
  public void DrawingProgress(float coverage){State.sketchCoverage=coverage;if(coverage>=.50f&&State.strokes!=2){State.strokes=2;State.firstSketch="window-study";Refresh();}}
  public void SaveDrawing(Vector2[] points,float coverage){State.sketchPoints=points;State.sketchCoverage=coverage;DrawingProgress(coverage);State.Save();}
  public Vector2 DrawingScreen(Vector2 uv)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,Drawing.transform.TransformPoint((uv-new Vector2(.5f,.5f))*((RectTransform)Drawing.transform).sizeDelta));
 }
 // Existing LeanTween (MIT/BSD) provides interruption-safe motion for the painted object itself.
 public sealed class StudioObjectFeedback:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler {
  public RectTransform Art;public System.Func<bool> Available;Vector2 rest;Vector3 scale;float amount,nudgeUntil;bool over,pressed,initialized,wasAvailable;RawImage painted;
  void Start(){if(Art==null)return;rest=Art.anchoredPosition;scale=Art.localScale;painted=Art.GetComponent<RawImage>();initialized=true;}
  public void Nudge(){nudgeUntil=Time.unscaledTime+.7f;}
  public void OnPointerEnter(PointerEventData e){over=true;}
  public void OnPointerExit(PointerEventData e){over=pressed=false;}
  public void OnPointerDown(PointerEventData e){pressed=true;}
  public void OnPointerUp(PointerEventData e){pressed=false;}
  void Update(){if(!initialized||Art==null)return;bool active=Available?.Invoke()??false;float goal=active?(pressed?-.25f:over?1:Time.unscaledTime<nudgeUntil?.65f:0):0;amount=Mathf.Lerp(amount,goal,1-Mathf.Exp(-15*Time.unscaledDeltaTime));Art.anchoredPosition=rest+new Vector2(0,4*amount);Art.localScale=scale*(1+.035f*amount);Art.localRotation=Quaternion.Euler(0,0,-1.4f*amount);
   if(painted!=null&&!Art.parent.name.StartsWith("Movable ")&&(active||wasAvailable)&&painted.color.a>.01f){var c=painted.color;c.a=active&&!over&&!pressed&&!GameSettings.Data.reduceMotion?.77f+.23f*(.5f+.5f*Mathf.Cos(Time.unscaledTime*3.1f)):1;painted.color=c;}wasAvailable=active;
  }
  void OnDisable(){over=pressed=false;if(initialized&&Art!=null){Art.anchoredPosition=rest;Art.localScale=scale;Art.localRotation=Quaternion.identity;amount=0;}}
 }
}

// Adapted from arcweave/unity-visual-novel-example, VisualNovelUI.cs (MIT).
// Copyright (c) 2026 leocity. Full original and license are included in Research/.
// Backend events and TMP replaced with the existing Ink stage feed and uGUI Text.
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class TemplateStoryView:MonoBehaviour {
  Text dialogueText;string content;Coroutine typewriter;
  public bool Done {get;private set;}=true;
  public void Show(Text target,string text){if(typewriter!=null)StopCoroutine(typewriter);dialogueText=target;content=text;Done=false;typewriter=StartCoroutine(TypewriterRoutine());}
  public void FinishTypewriter(){if(typewriter!=null){StopCoroutine(typewriter);typewriter=null;}if(dialogueText!=null)dialogueText.text=content;Done=true;}
  IEnumerator TypewriterRoutine(){dialogueText.text="";int total=content.Length;float cps=Mathf.Lerp(18,90,GameSettings.Data.textSpeed);float delay=cps>0?1f/cps:0f;for(int i=0;i<total;i++){dialogueText.text=content.Substring(0,i+1);if(delay>0)yield return new WaitForSeconds(delay);}typewriter=null;Done=true;}
  public IEnumerator OverlayTransition(CanvasGroup overlay,System.Action swapContent,float duration){float half=duration*.5f;yield return FadeGroup(overlay,0,1,half);swapContent();yield return FadeGroup(overlay,1,0,half);}
  public IEnumerator FadeGroup(CanvasGroup cg,float from,float to,float duration){cg.alpha=from;if(duration<=0){cg.alpha=to;yield break;}float elapsed=0;while(elapsed<duration){elapsed+=Time.deltaTime;cg.alpha=Mathf.Lerp(from,to,Mathf.Clamp01(elapsed/duration));yield return null;}cg.alpha=to;}
 }
}

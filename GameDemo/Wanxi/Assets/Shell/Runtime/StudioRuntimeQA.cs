using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed partial class StoryboardRuntimeQA {
  IEnumerator StudioLifeChecks(){
   MenuTap("start");yield return MenuReady();MenuTap("chapter-studio");yield return Until(()=>SceneManager.GetActiveScene().name=="StudioLife"&&StudioChapter.Instance!=null);var s=StudioChapter.Instance;
   Check(!s.Ready&&!s.IntroFinished,"Studio introduction blocks interaction before its title ends");yield return new WaitForSecondsRealtime(1.8f);yield return Shot("studio-00-chapter-title");
   Check(s.SuppliedTitle==Resources.Load<Texture2D>("GameArt/chapter_1")&&FindObjectsOfType<RawImage>().Any(im=>im.name=="Team supplied CHAPTER 1 artwork"&&im.texture==s.SuppliedTitle),"First act uses the exact team-drawn CHAPTER 1 artwork");
   yield return new WaitForSecondsRealtime(1.65f);yield return Shot("studio-00b-supplied-chapter-title-complete");s.SkipIntro();yield return StudioReady();
   Check(!s.WrittenInstructionsVisible,"Studio removes persistent written action instructions");
   Check(s.PageIndex==0&&s.PageCount==4&&!s.State.lampOn,"First act opens on the dark room");
   yield return Shot("studio-01-lamp-off");
   StudioWheel(-1);
   Check(s.State.lampOn&&!s.NoteOpen,"Clicking away from the lamp lights the room");
   yield return Shot("studio-01b-lamp-on");
   yield return Until(()=>s.NoteCue.Visibility>.95f);
   StudioWheel(-1);
   yield return Until(()=>s.NoteOpen&&!s.NoteAnimating);
   yield return Shot("studio-02-note-open");
   StudioWheel(-1);
   yield return Until(()=>s.State.noteSeen&&!s.NoteOpen);
   Check(s.PageIndex==0,"Closing the note waits for the sit-down click");
   yield return null;
   Canvas.ForceUpdateCanvases();
   StudioWheel(-1);
   yield return new WaitForSecondsRealtime(1.0f);
   yield return Shot("studio-02d-seated");
   yield return Until(()=>s.PageIndex==1&&s.Ready);
   yield return StudioReveal();yield return Shot("studio-03-tools-before");StudioWheel(-10);Check(s.PageIndex==1&&s.PlacedCount==0,"Tool arrangement remains gated while items are loose");
   var start=s.ControlScreen("tool-0");Drag(start,s.FrameScreen(1,new Vector2(0,-240)));yield return new WaitForSecondsRealtime(.35f);Check(s.PlacedCount==0,"Misplaced tool returns without advancing or failure penalty");
   Drag(s.ControlScreen("tool-0"),s.SlotScreen(0));yield return new WaitForSecondsRealtime(.4f);Check(s.State.tools[0],"Dragging the scissors to its matching silhouette places it");
   yield return new WaitForSecondsRealtime(.2f);StudioTap("tool-1");StudioTap("slot-2");Check(!s.State.tools[1],"Click alternative rejects a mismatched destination");StudioTap("slot-1");yield return new WaitForSecondsRealtime(.35f);Check(s.State.tools[1],"Clicking a tool and its matching slot is an accessible drag alternative");
   StudioTap("tool-2");StudioTap("slot-2");yield return new WaitForSecondsRealtime(.35f);Check(s.PlacedCount==3,"All three independent art tools reach their destinations");yield return Shot("studio-03b-tools-placed");
   StudioTap("reset-tools");Check(s.PlacedCount==0&&!s.CanAdvance,"Reset reopens all three arrangement choices");for(int i=0;i<3;i++){StudioTap("tool-"+i);StudioTap("slot-"+i);}yield return new WaitForSecondsRealtime(.4f);
   yield return StudioAdvance(2);StudioWheel(-8);Check(s.PageIndex==2&&s.State.strokes==0,"Blank drawing cannot be skipped with the wheel");yield return Shot("studio-04-blank-sketch");
   var drawing=s.Drawing;var d=Data(s.DrawingScreen(new Vector2(.12f,.2f)));var go=drawing.gameObject;
   UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);d.position=s.DrawingScreen(new Vector2(.86f,.2f));UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.dragHandler);yield return null;
   Check(drawing.Pressed&&MaskValue(drawing,new Vector2(.5f,.2f))>.9f,"Held pointer reveals ink continuously along a fast mouse segment");
   Check(MaskValue(drawing,new Vector2(.5f,.8f))<.01f,"Drawing leaves untouched paper completely unrevealed");
   StudioWheel(-8);Check(s.PageIndex==2,"Wheel cannot leave the page while the pencil is held");yield return Shot("studio-04a-local-pencil-stroke");
   UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);int segments=drawing.SegmentCount;d.position=s.DrawingScreen(new Vector2(.5f,.8f));UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.dragHandler);Check(drawing.SegmentCount==segments,"Released pointer stops drawing immediately");
   for(int row=0;row<6;row++){float y=.1f+row*.15f;d=Data(s.DrawingScreen(new Vector2(.10f,y)));UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);for(int x=1;x<=12;x++){d.position=s.DrawingScreen(new Vector2(.1f+x*.065f,y));UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.dragHandler);yield return null;}UnityEngine.EventSystems.ExecuteEvents.Execute(go,d,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);}
   Check(s.State.strokes==2&&s.State.firstSketch=="window-study"&&s.State.sketchPoints.Length>40,"Continuous brush coverage completes and stores the drawn path");
   Check(MaskValue(drawing,new Vector2(.99f,.99f))<.01f,"Completion does not fill unpainted corners automatically");yield return Shot("studio-04b-finished-sketch");
   yield return Until(()=>s.PageIndex==3);
   Check(!s.Buttons.ContainsKey("store-sketch"),"The completed sketch cuts directly to the quiet room");
   yield return Shot("studio-06-door-knock");
   yield return MenuReady();
   Check(GameShell.Instance.ActivePage=="home","Door knock ends the first act without extra input");
   MenuTap("start");yield return MenuReady();Check(GameShell.Instance.Buttons.ContainsKey("chapter-studio")&&GameShell.Instance.Buttons.ContainsKey("chapter-flower"),"Both chapter entries remain accessible after the studio ends");
   MenuTap("chapter-studio");yield return Until(()=>SceneManager.GetActiveScene().name=="StudioLife"&&StudioChapter.Instance!=null);s=StudioChapter.Instance;
   Check(s.PageIndex==0&&!s.State.lampOn&&!s.State.noteSeen&&s.PlacedCount==0&&s.State.strokes==0&&!s.State.sketchStored,"Re-entering the first act always starts from page one with fresh interactions");
  }
  IEnumerator StudioReveal(){StudioWheel(-3);yield return Until(()=>StudioChapter.Instance.InteractiveReady);}
  IEnumerator StudioReady(){yield return Until(()=>StudioChapter.Instance.Ready&&StudioChapter.Instance.Settled);}
  IEnumerator StudioAdvance(int index){var s=StudioChapter.Instance;StudioWheel(-8);yield return Until(()=>s.CanAdvance);StudioWheel(-1);yield return StudioReady();Check(s.PageIndex==index,"Studio wheel enters shot "+(index+1));}
  void StudioTap(string key){Click(StudioChapter.Instance.ControlScreen(key));}
  static float MaskValue(StudioDrawing drawing,Vector2 uv){var old=RenderTexture.active;RenderTexture.active=(RenderTexture)drawing.RevealTexture;var t=new Texture2D(1,1,TextureFormat.RGB24,false);t.ReadPixels(new Rect(Mathf.Clamp((int)(uv.x*512),0,511),Mathf.Clamp((int)(uv.y*512),0,511),1,1),0,0);t.Apply();float value=t.GetPixel(0,0).r;Destroy(t);RenderTexture.active=old;return value;}
  void StudioWheel(float delta){var d=Data(new Vector2(Screen.width*.5f,Screen.height*.5f));d.scrollDelta=new Vector2(0,delta);UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(d.pointerCurrentRaycast.gameObject,d,UnityEngine.EventSystems.ExecuteEvents.scrollHandler);}
 }
}

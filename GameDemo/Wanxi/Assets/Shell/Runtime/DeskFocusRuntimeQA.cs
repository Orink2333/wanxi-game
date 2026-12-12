using System;
using System.Collections;
using UnityEngine;
namespace Wanxi.Game {
 public sealed partial class StoryboardRuntimeQA {
  Color DeskPixel(Vector2 reference){
   var cam=Camera.main;var desk=UnityEngine.Object.FindObjectOfType<HomeDesk>().Background.rectTransform;var position=RectTransformUtility.WorldToScreenPoint(cam,desk.TransformPoint(reference));
   var previous=cam.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);pixel.ReadPixels(new Rect((int)position.x,(int)position.y,1,1),0,0);pixel.Apply();var color=pixel.GetPixel(0,0);cam.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(pixel);return color;
  }
  IEnumerator PhotoFocusChecks(){
   var shell=GameShell.Instance;var photos=shell.Photos;
   Check(shell.Buttons.ContainsKey("home-lin-photo")&&shell.Buttons.ContainsKey("home-xia-photo"),"Both protagonist Polaroids have their own home click targets");
   for(int i=0;i<2;i++){
    string id=i==0?"lin":"xia";int cues=photos.Sound.CueCount;
    MenuTap("home-"+id+"-photo");yield return Until(()=>photos.Busy&&photos.Progress>.12f);
    Check(photos.IsOpen&&!shell.Ready&&photos.Selected==i&&photos.Progress<1,"Polaroid lift blocks home navigation "+id);
    Check(photos.Surface.Source==Resources.Load<Texture2D>(i==0?"HomePhotos/black-photo":"HomePhotos/red-photo")&&photos.Surface.PhotoIndex==i,"Focused Polaroid loads the matching independent original PNG "+id);
    shell.Watch.Open();photos.Open(1-i);Check(!shell.Watch.IsOpen&&photos.Selected==i,"Photo focus rejects simultaneous watch or other portrait openings "+id);
    yield return Shot("01-photo-"+id+"-flight");yield return Until(()=>!photos.Busy);
    Check(photos.Progress==1&&photos.Sound.CueCount==cues+1,"Polaroid reaches focus with one quiet lift sound "+id);
    var p=i==0?new Vector2(565,188):new Vector2(1390,460);var c=DeskPixel(new Vector2((p.x-920)*1600/1840,(517.5f-p.y)*1600/1840));
    Check(c.r>.8f&&c.g>.7f&&c.b>.7f,"Photo original position clears without a duplicate portrait "+id);
    Check(photos.Surface.UsesFullImage&&photos.Surface.Source.width==(i==0?563:749)&&photos.Surface.Source.height==(i==0?711:934),"Complete high-resolution Polaroid retains original dimensions and full UV bounds "+id);
    Check(Mathf.Abs(photos.Surface.OriginalAspect-(i==0?563f/711:749f/934))<.0001f,"Focused Polaroid preserves the independent original image aspect "+id);
    yield return Shot("01-photo-"+id+"-focused");Click(new Vector2(Screen.width*.2f,Screen.height*.5f));yield return Until(()=>photos.Busy&&photos.Progress<.85f);yield return Shot("01-photo-"+id+"-returning");yield return MenuReady();
    Check(!photos.IsOpen&&photos.Progress==0&&photos.Sound.CueCount==cues+2,"Blank-space click returns the selected Polaroid to its own position "+id);
    Check(UnityEngine.Object.FindObjectOfType<HomeDesk>().ClockGroup.alpha==1,"Photo return restores the original live watch overlay "+id);
   }
   GameSettings.Data.reduceMotion=true;MenuTap("home-lin-photo");yield return Until(()=>!photos.Busy);Check(photos.IsOpen&&photos.Progress==1,"Reduced motion preserves Polaroid focus");photos.Close();yield return MenuReady();GameSettings.Data.reduceMotion=false;
   Check(!photos.IsOpen&&photos.Progress==0,"Repeated Polaroid focus restores home input");
  }
  IEnumerator DeskFocusChecks(){
   var shell=GameShell.Instance;var watch=shell.Watch;
   Check(shell.Buttons.ContainsKey("home-notebook")&&shell.Buttons.ContainsKey("home-watch"),"Original notebook and watch artwork each have a polygon click target");
   MenuTap("home-watch");yield return Until(()=>watch.Busy&&watch.Progress>.12f);
   Check(watch.IsOpen&&!shell.Ready&&watch.Progress<1,"Clicking the desk watch starts a focused flight and blocks other home actions");
   Check(watch.Surface.Source==Resources.Load<Texture2D>("HomeLayout/desk-layout"),"Watch flight starts with pixels from the current team desk artwork");
   shell.Push("Settings");Check(shell.ActivePage=="home","Watch focus prevents a simultaneous notebook transition");
   yield return Shot("01a-watch-flying");yield return Until(()=>!watch.Busy);
   Check(watch.Progress==1&&watch.Clock.Displayed==DeskClock.Format(DateTime.Now),"Enlarged watch keeps displaying live local system time");
   Check(watch.Sound.CueCount==1&&watch.Sound.LastGain<=GameSettings.Data.effects*.201f,"Watch lift plays a quiet preference-controlled swish");yield return Shot("01b-watch-focused");
   var clearPixel=DeskPixel(new Vector2((1184-920)*1600f/1840,(517.5f-777)*1600/1840));
   Check(clearPixel.r>.8f&&clearPixel.g>.7f&&clearPixel.b>.7f,"Lifted watch leaves clear desk colour in its original position");
   // Dismiss through the actual fullscreen click target, outside the watch.
   Click(new Vector2(Screen.width*.25f,Screen.height*.5f));yield return Until(()=>watch.Busy&&watch.Progress<.85f);yield return Shot("01c-watch-returning");yield return MenuReady();
   Check(!watch.IsOpen&&watch.Progress==0&&watch.Sound.CueCount==2,"Clicking outside the watch returns it and restores home input");
   Check(UnityEngine.Object.FindObjectOfType<HomeDesk>().ClockGroup.alpha==1,"Returning watch restores the desk live clock without a duplicate overlay");
   // A second round-trip exercises the reduced-motion branch and reusable state.
   GameSettings.Data.reduceMotion=true;MenuTap("home-watch");yield return Until(()=>!watch.Busy);Check(watch.IsOpen&&watch.Progress==1,"Reduced motion still opens the live watch");watch.Close();yield return MenuReady();GameSettings.Data.reduceMotion=false;
   Check(watch.Progress==0&&!watch.IsOpen,"Repeated watch use returns to the exact home pose");
   yield return PhotoFocusChecks();
   yield return LilyFocusChecks();
  }

  IEnumerator LilyFocusChecks() {
   var shell = GameShell.Instance;
   var focus = shell.Photos;
   MenuTap("home-lily-paper");
   yield return Until(() => focus.Busy && focus.Progress > .12f);
   Check(focus.IsOpen && !shell.Ready && focus.Progress < 1 && focus.LilyPaper.gameObject.activeInHierarchy,
    "Clicking the lily drawing lifts it from the desk and blocks home navigation");
   shell.Watch.Open();
   focus.Open(0);
   Check(!shell.Watch.IsOpen && !focus.Surface.gameObject.activeInHierarchy,
    "Lily focus blocks watch and Polaroid actions");
   yield return Until(() => focus.Progress > .46f);
   yield return Shot("01-lily-flight");
   yield return Until(() => !focus.Busy);
   var original = Resources.Load<Texture2D>("HomeObjects/lily-paper");
   Check(focus.Progress == 1 && original != null && focus.LilyPaper.mainTexture == original,
    "Lily focus uses the independent transparent original with the homepage linework and handwriting");
   yield return Shot("01-lily-focused");
   Click(new Vector2(Screen.width * .2f, Screen.height * .5f));
   yield return MenuReady();
   Check(!focus.IsOpen && focus.Progress == 0 && !focus.LilyPaper.gameObject.activeInHierarchy,
    "Clicking blank space returns the lily drawing and restores home input");
   GameSettings.Data.reduceMotion = true;
   MenuTap("home-lily-paper");
   yield return Until(() => !focus.Busy);
   Check(focus.IsOpen && focus.Progress == 1, "Reduced motion preserves lily focus");
   focus.Close();
   yield return MenuReady();
   GameSettings.Data.reduceMotion = false;
  }
 }
}

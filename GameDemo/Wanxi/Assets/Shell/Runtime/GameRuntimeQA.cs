using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wanxi.Flowers;

namespace Wanxi.Game {
 public sealed class GameRuntimeQA:MonoBehaviour {
  [Serializable]public sealed class Report{public bool passed;public string engine;public int width,height;public List<string> checks=new List<string>(),failures=new List<string>();}
  readonly Report report=new Report();string output;float began;bool done;
  void Awake(){began=Time.realtimeSinceStartup;output=Argument("-wanxi-output")??"D:/WanxiGameQA";Directory.CreateDirectory(output);Application.logMessageReceived+=OnLog;}
  void OnDestroy(){Application.logMessageReceived-=OnLog;}
  void OnLog(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){report.failures.Add(text+"\n"+stack);Finish();}}
  void Update(){if(!done&&Time.realtimeSinceStartup-began>145){report.failures.Add("Runtime QA timeout");Finish();}}
  IEnumerator Start(){
   report.engine=Application.unityVersion;report.width=Screen.width;report.height=Screen.height;
   yield return MenuReady();Check(GameShell.Instance.ActivePage=="home","Starts on cover home page");Check(GameShell.Instance.Navigator!=null,"Imported UnityScreenNavigator manages actual page stack");yield return Shot("01-home");
   MenuTap("settings");yield return MenuReady();Check(GameShell.Instance.ActivePage=="settings","Settings opens through navigator");yield return Shot("02-settings");
   SetSlider("music",.22f);SetSlider("effects",.81f);SetSlider("textSpeed",.93f);yield return null;
   Check(Mathf.Abs(GameSettings.Data.music-.22f)<.06f,"Music slider changes actual mix preference");Check(Mathf.Abs(GameSettings.Data.effects-.81f)<.06f,"Effects slider changes actual mix preference");Check(Mathf.Abs(GameSettings.Data.textSpeed-.93f)<.06f,"Text speed slider updates dialogue preference");
   MenuTap("fullscreen");Check(GameSettings.Data.fullscreen,"Window mode control toggles preference");MenuTap("fullscreen");
   MenuTap("reduce-motion");Check(GameSettings.Data.reduceMotion,"Reduced motion can be enabled");MenuTap("reduce-motion");
   MenuTap("settings-back");yield return MenuReady();Check(GameShell.Instance.ActivePage=="home"&&GameShell.Instance.Navigator.OrderedPagesIds.Count==1,"Back restores home and pops settings");
   MenuTap("settings");yield return MenuReady();Check(Mathf.Abs(GameShell.Instance.Sliders["music"].value-.22f)<.06f,"Reopening settings preserves previous values");MenuTap("settings-back");yield return MenuReady();
   MenuTap("start");yield return MenuReady();Check(GameShell.Instance.ActivePage=="chapters","Start opens chapter selection rather than jumping into a scene");
   int playable=0;foreach(var e in GameShell.Instance.Chapters.chapters)if(e.playable)playable++;Check(playable==1,"Exactly one playable chapter in chapter catalog");yield return Shot("03-chapters");
   MenuTap("chapter-flower");float until=Time.realtimeSinceStartup+12;while(SceneManager.GetActiveScene().name!="FlowerShop"&&Time.realtimeSinceStartup<until)yield return null;
   yield return FlowerReady();var a=FlowerShop.Instance;Check(a!=null&&a.Stage=="arrival","Selecting chapter loads playable flower scene");Check(FindObjectsOfType<FlowerShape>().Length==0,"Chapter no longer renders procedural character or scenery shapes");
   ChapterTap("next");yield return FlowerReady();ChapterTap("next");yield return FlowerReady();Check(a.Stage=="pick","Intro reaches flower selection");yield return Shot("04-painted-flower-shop");
   for(int i=0;i<6;i++){a.ScreenMove(a.FlowerScreen(i));yield return new WaitForSecondsRealtime(.06f);Check(a.Hovered==i&&a.VisibleMeaning.Contains(a.Catalog[i].meaning),"Flower hover meaning: "+a.Catalog[i].id);}
   a.ScreenMove(a.FlowerScreen(0));yield return new WaitForSecondsRealtime(.2f);yield return Shot("05-flower-meaning");
   FlowerClick(a.FlowerScreen(0));yield return FlowerReady();FlowerDrag(a.FlowerScreen(1),a.DropScreen);yield return FlowerReady();FlowerClick(a.FlowerScreen(3));yield return FlowerReady();Check(a.Selection.Count==3,"Click and drag compose a mixed bouquet");
   FlowerDrag(a.FlowerScreen(5),a.ToScreen(new Vector2(0,305)));yield return new WaitForSecondsRealtime(.5f);Check(a.Selection.Count==3,"Rejected drop returns without adding a stem");
   ChapterTap("remove1");yield return FlowerReady();Check(a.Selection.Count==2,"A chosen stem can be removed");FlowerClick(a.FlowerScreen(5));yield return FlowerReady();yield return Shot("06-bouquet");
   ChapterTap("confirm");yield return FlowerReady();Check(a.Stage=="dialogue","Mixed bouquet advances into relationship scene");ChapterTap("next");yield return FlowerReady();ChapterTap("next");yield return FlowerReady();Check(a.Stage=="joke"&&a.Caption.Contains("We're a couple"),"User's flower-shop joke remains intact");yield return Shot("07-illustrated-couple");
   ChapterTap("next");yield return FlowerReady();ChapterTap("next");yield return FlowerReady();Check(a.Stage=="wrap","Wrapping sequence remains interactive");
   a.ScreenDown(a.RibbonStartScreen);a.ScreenMove(Vector2.Lerp(a.RibbonStartScreen,a.RibbonEndScreen,.45f));yield return Shot("08-wrapping-linked");a.ScreenUp(Vector2.Lerp(a.RibbonStartScreen,a.RibbonEndScreen,.45f));yield return new WaitForSecondsRealtime(.6f);Check(a.WrapProgress<.02f,"Incomplete wrapping gesture returns and allows retry");
   FlowerDrag(a.RibbonStartScreen,a.RibbonEndScreen);yield return new WaitForSecondsRealtime(1.2f);yield return FlowerReady();Check(a.Stage=="end"&&a.Selection.Count==3&&a.CompletedWraps==1,"Wrapped ending retains actual selected flowers");yield return Shot("09-ending");
   ChapterTap("endhome");yield return MenuReady();Check(GameShell.Instance.ActivePage=="home","Chapter returns to full home screen");Check(Mathf.Abs(GameSettings.Data.music-.22f)<.06f,"Preferences survive chapter scene round trip");
   Finish();
  }
  IEnumerator MenuReady(){yield return null;float until=Time.realtimeSinceStartup+10;while((GameShell.Instance==null||!GameShell.Instance.Ready)&&Time.realtimeSinceStartup<until)yield return null;yield return new WaitForSecondsRealtime(.1f);}
  IEnumerator FlowerReady(){yield return null;float until=Time.realtimeSinceStartup+10;while((FlowerShop.Instance==null||FlowerShop.Instance.Busy||!FlowerShop.Instance.TextReady)&&Time.realtimeSinceStartup<until)yield return null;yield return null;}
  void MenuTap(string key){PointerClick(GameShell.Instance.ControlScreen(key));}
  void SetSlider(string key,float value){var p=GameShell.Instance.SliderScreen(key,value);var d=new PointerEventData(EventSystem.current){position=p,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(d,hits);if(hits.Count==0)throw new Exception("No slider hit at "+p);d.pointerPressRaycast=hits[0];d.pointerCurrentRaycast=hits[0];ExecuteEvents.Execute(GameShell.Instance.Sliders[key].gameObject,d,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(GameShell.Instance.Sliders[key].gameObject,d,ExecuteEvents.dragHandler);ExecuteEvents.Execute(GameShell.Instance.Sliders[key].gameObject,d,ExecuteEvents.pointerUpHandler);}
  static void PointerClick(Vector2 p){var d=new PointerEventData(EventSystem.current){position=p,button=PointerEventData.InputButton.Left};var list=new List<RaycastResult>();EventSystem.current.RaycastAll(d,list);if(list.Count==0)throw new Exception("No UI hit at "+p);var target=ExecuteEvents.GetEventHandler<IPointerClickHandler>(list[0].gameObject);if(target==null)throw new Exception("No clickable target at "+p);ExecuteEvents.Execute(target,d,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(target,d,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(target,d,ExecuteEvents.pointerClickHandler);}
  void ChapterTap(string key){FlowerClick(FlowerShop.Instance.ButtonScreen(key));}
  void FlowerClick(Vector2 p){var a=FlowerShop.Instance;a.ScreenMove(p);a.ScreenDown(p);a.ScreenUp(p);}
  void FlowerDrag(Vector2 from,Vector2 to){var a=FlowerShop.Instance;a.ScreenMove(from);a.ScreenDown(from);for(int i=1;i<=20;i++)a.ScreenMove(Vector2.Lerp(from,to,i/20f));a.ScreenUp(to);}
  IEnumerator Shot(string name){yield return null;Canvas.ForceUpdateCanvases();var cam=Camera.main;var old=cam.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tx=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tx.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),tx.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=active;Destroy(rt);Destroy(tx);}
  void Check(bool ok,string message){if(ok)report.checks.Add(message);else report.failures.Add(message);}
  void Finish(){if(done)return;done=true;report.passed=report.failures.Count==0;File.WriteAllText(Path.Combine(output,"runtime-report.json"),JsonUtility.ToJson(report,true));Debug.Log("WANXI_GAME_QA "+report.passed+" checks="+report.checks.Count+" failures="+report.failures.Count);Application.Quit(report.passed?0:2);}
  static string Argument(string key){var a=Environment.GetCommandLineArgs();for(int i=0;i<a.Length-1;i++)if(a[i]==key)return a[i+1];return null;}
 }
}

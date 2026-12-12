using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wanxi.Flowers {
    // Opt-in runtime checks use the exact screen-coordinate + GraphicRaycaster path used by a mouse.
    public sealed class FlowerRuntimeQA : MonoBehaviour {
        [Serializable] public sealed class Report {
            public bool passed;
            public string engine,platform;
            public int width,height;
            public List<string> checks=new List<string>(), failures=new List<string>();
        }
        readonly Report report=new Report();
        FlowerShop app;
        string output;
        float began;
        bool done;
        void Awake() {began=Time.realtimeSinceStartup; Application.logMessageReceived+=OnLog;}
        void OnDestroy() {Application.logMessageReceived-=OnLog;}
        void OnLog(string m,string stack,LogType type) {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) report.failures.Add(m+"\n"+stack);}
        void Update() {if(!done&&Time.realtimeSinceStartup-began>110) {report.failures.Add("Runtime test timeout"); Finish();}}
        IEnumerator Start() {
            app=GetComponent<FlowerShop>(); output=Argument("-flower-output")??Path.Combine(Application.dataPath,"..","QA"); Directory.CreateDirectory(output);
            report.engine=Application.unityVersion; report.platform=Application.platform.ToString(); report.width=Screen.width;report.height=Screen.height;
            yield return new WaitForSecondsRealtime(.7f);
            Check(app.Stage=="title","Starts on cover"); yield return Shot("01-cover");
            for(int i=0;i<app.Catalog.Length;i++) {
                var t=app.FlowerTexture(i); Check(t!=null&&t.width>=512&&t.height>=512,"Generated sprite loaded: "+app.Catalog[i].id);
                Check(t.GetPixel(0,0).a<.05f,"Sprite has transparent corner: "+app.Catalog[i].id);
            }
            Tap("begin");yield return Ready(); Check(app.Stage=="arrival","Cover button opens Ink chapter");
            Tap("next");yield return Ready();Tap("next");yield return Ready();Check(app.Stage=="pick","Intro opens shelf");
            yield return Shot("02-shelf");
            for(int i=0;i<6;i++) {
                app.ScreenMove(app.FlowerScreen(i));yield return new WaitForSecondsRealtime(.12f);
                Check(app.Hovered==i&&app.VisibleMeaning.Contains(app.Catalog[i].meaning),"Real shelf raycast shows flower meaning: "+app.Catalog[i].id);
            }
            app.ScreenMove(app.FlowerScreen(0));yield return new WaitForSecondsRealtime(.4f);yield return Shot("03-hover-meaning");
            app.ScreenMove(app.ToScreen(new Vector2(0,305)));Check(app.Hovered==-1,"Leaving flowers clears hover state");
            Tap("confirm");yield return Ready();Check(app.Stage=="pick"&&app.Selection.Count==0,"Empty bouquet cannot advance");
            Click(app.FlowerScreen(0));yield return Ready();Check(app.Selection.Count==1&&app.Selection[0]==0,"Click picks a flower");
            Drag(app.FlowerScreen(1),app.ToScreen(new Vector2(0,305)));yield return Ready();Check(app.Selection.Count==1,"Drop outside bouquet returns flower");
            Drag(app.FlowerScreen(5),app.DropScreen);yield return Ready();Check(app.Selection.Count==2&&app.Selection[1]==5,"Dragging into bouquet preserves selected species");
            Click(app.FlowerScreen(0));yield return Ready();Check(app.Selection.Count==3&&app.Selection[2]==0,"Repeated species are allowed");
            Tap("remove1");yield return Ready();Check(app.Selection.Count==2&&app.Selection[1]==0,"Remove chip deletes only selected stem");
            Tap("clear");yield return Ready();Check(app.Selection.Count==0,"Clear resets bouquet without restarting chapter");
            for(int i=0;i<5;i++) {Click(app.FlowerScreen(i));yield return Ready();}
            Check(app.Selection.Count==5,"Five flower mixed bouquet is supported");
            Click(app.FlowerScreen(5));yield return Ready();Check(app.Selection.Count==5,"Capacity limit does not duplicate or corrupt selection");
            app.ScreenMove(app.ToScreen(new Vector2(0,305)));yield return Shot("04-your-bouquet");
            Tap("pause");yield return new WaitForSecondsRealtime(.2f);Check(app.Paused,"Mouse pause works");
            Click(app.FlowerScreen(0));Check(app.Selection.Count==5,"Pause blocks shelf input");
            Tap("resume");yield return Ready();Check(!app.Paused,"Mouse resumes chapter");
            Tap("confirm");yield return Ready();Check(app.Stage=="dialogue"&&app.Selection.Count==5,"Confirm carries bouquet into relationship scene");
            var face=GameObject.Find("Lin Wan whitebox").transform.Find("head/face").GetComponent<UnityEngine.UI.Image>().sprite.texture;
            Check(face.GetPixel(48,48).a>.95f&&face.GetPixel(0,0).a<.01f,"Whitebox face geometry has opaque center and transparent corners");
            yield return Shot("05-counter");
            var before=GameObject.Find("Lin Wan whitebox").transform.localPosition;
            Tap("next");yield return Ready();yield return new WaitForSecondsRealtime(.35f);
            Check(app.Stage=="closer"&&GameObject.Find("Lin Wan whitebox").transform.localPosition.x>before.x,"Linked actor animation moves Wan toward Xi");
            Tap("next");yield return Ready();Check(app.Stage=="joke"&&app.Caption.Contains("We're a couple"),"User-authored florist joke is present");yield return Shot("06-couple-joke");
            Tap("next");yield return Ready();Check(app.Stage=="blush","Reaction follows joke");
            Tap("next");yield return Ready();Check(app.Stage=="wrap","Chapter opens ribbon gesture");
            app.ScreenDown(app.RibbonStartScreen);app.ScreenMove(Vector2.Lerp(app.RibbonStartScreen,app.RibbonEndScreen,.4f));
            Check(app.WrapProgress>.3f&&app.WrapProgress<.5f,"Ribbon follows actual pointer distance");
            Check(GameObject.Find("Lin Wan whitebox").transform.localPosition.x>-299,"Ribbon simultaneously drives character reach and paper folds");
            yield return Shot("07-linked-wrap-midpoint");
            app.ScreenUp(Vector2.Lerp(app.RibbonStartScreen,app.RibbonEndScreen,.4f));yield return new WaitForSecondsRealtime(.6f);
            Check(app.Stage=="wrap"&&app.WrapProgress<.02f&&app.CompletedWraps==0,"Short ribbon drag springs back and allows retry");
            Drag(app.RibbonStartScreen,app.RibbonEndScreen);yield return new WaitForSecondsRealtime(1.2f);yield return Ready();
            Check(app.Stage=="end"&&app.CompletedWraps==1,"Full gesture wraps exactly once and finishes chapter");
            Check(app.Selection.Count==5,"Final bouquet keeps the player's actual choices");yield return Shot("08-take-flowers-home");
            Tap("again");yield return Ready();Check(app.Stage=="arrival"&&app.Selection.Count==0&&app.CompletedWraps==0,"Replay clears previous flowers and wrapping state");
            app.ShowTitle();Check(app.Stage=="title"&&!app.Paused,"Returning home leaves no paused state");
            Finish();
        }
        void Click(Vector2 p) {app.ScreenMove(p);app.ScreenDown(p);app.ScreenUp(p);}
        void Tap(string key) {Click(app.ButtonScreen(key));}
        void Drag(Vector2 from,Vector2 to) {app.ScreenMove(from);app.ScreenDown(from);for(int j=1;j<=20;j++)app.ScreenMove(Vector2.Lerp(from,to,j/20f));app.ScreenUp(to);}
        IEnumerator Ready() {yield return null;float until=Time.realtimeSinceStartup+4;while(app.Busy&&Time.realtimeSinceStartup<until)yield return null;yield return null;}
        IEnumerator Shot(string name) {
            yield return null;Canvas.ForceUpdateCanvases();
            var cam=Camera.main;var old=cam.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var tx=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tx.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),tx.EncodeToPNG());
            float total=0;for(int y=Screen.height/8;y<Screen.height;y+=Screen.height/4)for(int x=Screen.width/8;x<Screen.width;x+=Screen.width/4)total+=tx.GetPixel(x,y).grayscale;
            Check(total>3,"Camera renders non-black UI: "+name);
            cam.targetTexture=old;RenderTexture.active=active;Destroy(rt);Destroy(tx);
        }
        void Check(bool condition,string message) {if(condition)report.checks.Add(message);else report.failures.Add(message);}
        void Finish() {if(done)return;done=true;Time.timeScale=1;report.passed=report.failures.Count==0;File.WriteAllText(Path.Combine(output,"runtime-report.json"),JsonUtility.ToJson(report,true));Debug.Log("FLOWER_QA "+report.passed+" checks="+report.checks.Count+" failures="+report.failures.Count);Application.Quit(report.passed?0:2);}
        static string Argument(string key) {var args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]==key)return args[i+1];return null;}
    }
}

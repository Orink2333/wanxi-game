using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal static class TitleDeskSmoke {
        static void Capture(string name){
            // Explicit offscreen render also works when the window has no visible swap chain.
            var camera=Camera.main;
            var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            var previous=RenderTexture.active;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Path.GetTempPath(),"wanxi-title-"+name+".png"),image.EncodeToPNG());
            camera.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
        static IEnumerator CheckFlight(string phase){
            float start=Time.unscaledTime;
            bool captured=false;
            while(Time.unscaledTime-start<2.6f){
                if(TitleDesk.Current==TitleDesk.Solo){
                    if(GameObject.Find("Continuous local watch during flight")!=null)
                        Debug.LogError("WANXI_TITLE_FAIL orphan digits "+phase);
                    var book=Object.FindObjectOfType<SettingsBook>();
                    if(!captured&&book!=null&&book.Flight>.25f&&book.Flight<.8f){
                        Capture("solo-"+phase);
                        captured=true;
                    }
                }
                yield return null;
            }
        }
        public static IEnumerator Run(GameShell shell){
            yield return new WaitForSecondsRealtime(4.8f);
            OpeningSequence.Instance.Complete();
            yield return new WaitForSecondsRealtime(.65f);
            var stage=TitleDesk.Current;
            bool startup = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wanxi-title-test=startup") >= 0;
            if (startup && (stage != TitleDesk.Before || shell.Layout != null)) {
                Debug.LogError("WANXI_TITLE_FAIL fresh launch did not show the original desk");
                Application.Quit(3);
                yield break;
            }
            Capture(startup ? "startup" : stage.ToString());
            yield return new WaitForSecondsRealtime(.35f);
            var layout=shell.Layout;
            if(layout!=null) {
                var photo=layout.transform.Find(stage==TitleDesk.Together?"Title pair-photo":"Title black-photo");
                if(photo!=null) {
                    photo.GetComponentInChildren<TitleLift>().Activate();
                    yield return new WaitForSecondsRealtime(.8f);
                    if(!layout.Focused)Debug.LogError("WANXI_TITLE_FAIL focus");
                    layout.transform.Find("Return from title close-up").GetComponent<Button>().onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.8f);
                }
            }else if(stage!=TitleDesk.Before) Debug.LogError("WANXI_TITLE_FAIL no layers");
            shell.Push("Settings");
            yield return CheckFlight("open");
            if(shell.ActivePage!="settings") Debug.LogError("WANXI_TITLE_FAIL settings");
            shell.Back();
            yield return CheckFlight("close");
            Debug.Log(shell.Ready&&shell.ActivePage=="home"?"WANXI_TITLE_PASS":"WANXI_TITLE_FAIL return");
            Application.Quit();
        }
    }
}

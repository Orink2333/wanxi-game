using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal static class TitleDeskSmoke {
        public static IEnumerator Run(GameShell shell){
            yield return new WaitForSecondsRealtime(4.8f);
            OpeningSequence.Instance.Complete();
            yield return new WaitForSecondsRealtime(.65f);
            var stage=TitleDesk.Current;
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
            File.WriteAllBytes(Path.Combine(Path.GetTempPath(),"wanxi-title-"+stage+".png"),image.EncodeToPNG());
            camera.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
            yield return new WaitForSecondsRealtime(.35f);
            var layout=shell.Layout;
            if(layout!=null) {
                var photo=layout.transform.Find(stage==2?"Title pair-photo":"Title black-photo");
                if(photo!=null) {
                    photo.GetComponentInChildren<TitleLift>().Activate();
                    yield return new WaitForSecondsRealtime(.8f);
                    if(!layout.Focused)Debug.LogError("WANXI_TITLE_FAIL focus");
                    layout.transform.Find("Return from title close-up").GetComponent<Button>().onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.8f);
                }
            }else if(stage!=1) Debug.LogError("WANXI_TITLE_FAIL no layers");
            shell.Push("Settings");
            yield return new WaitForSecondsRealtime(2.6f);
            if(shell.ActivePage!="settings") Debug.LogError("WANXI_TITLE_FAIL settings");
            shell.Back();
            yield return new WaitForSecondsRealtime(2.6f);
            Debug.Log(shell.Ready&&shell.ActivePage=="home"?"WANXI_TITLE_PASS":"WANXI_TITLE_FAIL return");
            Application.Quit();
        }
    }
}

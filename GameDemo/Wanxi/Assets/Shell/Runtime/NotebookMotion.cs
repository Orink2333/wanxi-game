using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public sealed class NotebookMotion:MonoBehaviour {
        public float OpenProgress {get;private set;}=1;
        CanvasGroup content;NotebookLeaf leaf;Image shadow;Text coverTitle;Texture paper;
        public void Build(CanvasGroup controls,Texture texture){
            content=controls;paper=texture;
            shadow=GameArt.Rect("Turning cover shadow",transform,new Vector2(10,-8),new Vector2(1180,720)).gameObject.AddComponent<Image>();shadow.raycastTarget=false;
            var rt=GameArt.Rect("Bending notebook cover",transform,new Vector2(6,-2),new Vector2(1160,708));leaf=rt.gameObject.AddComponent<NotebookLeaf>();leaf.raycastTarget=false;
            coverTitle=GameArt.Text("Notebook cover lettering",transform,"Dusk & Night\n\nNotes",new Vector2(0,30),new Vector2(600,230),38,GameArt.Hex("777080"));coverTitle.font=GameArt.ChineseHand;
            SetOpenProgress(1);
        }
        public void SetOpenProgress(float value){
            OpenProgress=Mathf.Clamp01(value);float p=OpenProgress;
            content.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.88f,p));
            content.interactable=content.blocksRaycasts=p>.999f;
            bool turning=p<.999f;leaf.gameObject.SetActive(turning);shadow.gameObject.SetActive(turning);coverTitle.gameObject.SetActive(turning);
            if(turning){leaf.SetPaper(paper,p);float width=1160*Mathf.Max(.01f,Mathf.Cos(p*Mathf.PI*.5f));shadow.color=new Color(.30f,.24f,.33f,Mathf.Sin(p*Mathf.PI)*.10f);shadow.rectTransform.sizeDelta=new Vector2(width+18,710);shadow.rectTransform.anchoredPosition=new Vector2(-574+width*.5f,-8);coverTitle.color=new Color(.43f,.39f,.48f,1-Mathf.SmoothStep(0,1,p*2.3f));coverTitle.rectTransform.localScale=new Vector3(Mathf.Cos(p*Mathf.PI*.5f),1,1);coverTitle.rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(0,-560,p),30);}
        }
    }
}

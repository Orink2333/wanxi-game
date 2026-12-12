using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    // The same wheel contract as the prologue, with interaction gates owned by the chapter.
    public sealed class LayeredAftermath:MonoBehaviour {
        const int First=LayeredPrologue.Count,Count=6;
        sealed class Shot {public RectTransform root;public CanvasGroup ink;}
        readonly Shot[] shots=new Shot[Count];
        readonly float[] progress=new float[Count],target=new float[Count],velocity=new float[Count],completedAt=new float[Count];
        StoryboardChapter chapter;BouquetView packed;RectTransform reaction;CanvasGroup reactionInk;
        public int ActivePanel {get;private set;}
        public float Progress=>progress[ActivePanel-First];
        public float TargetProgress=>target[ActivePanel-First];
        public bool IsSettled=>Mathf.Abs(Progress-TargetProgress)<.001f;
        public bool AtStart=>IsSettled&&TargetProgress<.001f;
        public bool Released=>IsSettled&&TargetProgress>.999f&&Time.unscaledTime-completedAt[ActivePanel-First]>.10f;
        public void Build(StoryboardChapter owner,RectTransform[] frames,BouquetView checkout,RectTransform meaning){
            chapter=owner;packed=checkout;reaction=meaning;reactionInk=reaction.gameObject.AddComponent<CanvasGroup>();ActivePanel=First;
            for(int i=0;i<Count;i++){
                completedAt[i]=-100;var frame=frames[i];var children=new RectTransform[frame.childCount];for(int n=0;n<children.Length;n++)children[n]=frame.GetChild(n) as RectTransform;
                var root=GameArt.Rect("Wheel staged composition",frame,Vector2.zero,new Vector2(1440,810));
                foreach(var child in children)if(child!=null)child.SetParent(root,false);
                shots[i]=new Shot{root=root,ink=root.gameObject.AddComponent<CanvasGroup>()};Apply(i,0);
            }
        }
        public void Enter(int panel){ActivePanel=panel;Apply(panel-First,Progress);}
        public void RestartInspection(){int i=1;progress[i]=target[i]=velocity[i]=0;completedAt[i]=-100;Apply(i,0);}
        public void Scroll(float wheel){int i=ActivePanel-First;float p=Mathf.Clamp01(target[i]-wheel*.22f);target[i]=p>.9999f?1:p<.0001f?0:p;}
        void Update(){
            if(chapter==null||chapter.PanelIndex<First||!chapter.Ready)return;int i=ActivePanel-First;float before=progress[i];
            float p=GameSettings.Data.reduceMotion?target[i]:Mathf.SmoothDamp(before,target[i],ref velocity[i],Mathf.Lerp(.16f,.085f,GameSettings.Data.textSpeed),4.8f,Mathf.Min(.05f,Time.unscaledDeltaTime));
            if(Mathf.Abs(p-target[i])<.001f){p=target[i];velocity[i]=0;}progress[i]=p;
            if(p==1&&before<1)completedAt[i]=Time.unscaledTime;Apply(i,p);
        }
        static float Spring(float t){if(GameSettings.Data.reduceMotion)return t;float q=t-1;return t<=0?0:t>=1?1:1+2.35f*q*q*q+1.35f*q*q;}
        void Apply(int i,float p){
            var shot=shots[i];float t=Mathf.InverseLerp(0,.82f,p),ease=Spring(t);
            shot.root.anchoredPosition=new Vector2(0,Mathf.LerpUnclamped(-95,0,ease));
            shot.root.localScale=Vector3.one*Mathf.LerpUnclamped(.965f,1,ease);
            shot.ink.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.22f,p));
            shot.ink.interactable=shot.ink.blocksRaycasts=p>.82f;
            if(i==1){float r=Mathf.InverseLerp(.18f,.92f,p);reaction.localScale=Vector3.one*Mathf.LerpUnclamped(.88f,1,Spring(r));reactionInk.alpha=Mathf.SmoothStep(0,1,r);}
            if(i==3){
                // Carry the already-wrapped bouquet across the cut; settle it on the counter.
                float settle=Spring(Mathf.InverseLerp(.10f,.92f,p));
                packed.Root.anchoredPosition=new Vector2(40,Mathf.LerpUnclamped(-38,-110,settle));
                packed.Root.localEulerAngles=Vector3.forward*Mathf.LerpUnclamped(6,0,settle);
            }
        }
    }
}

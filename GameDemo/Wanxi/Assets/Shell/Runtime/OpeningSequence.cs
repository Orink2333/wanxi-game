using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public sealed class OpeningSequence:MonoBehaviour {
        public static bool Shown {get;private set;}
        public static OpeningSequence Instance {get;private set;}
        public bool Finished {get;private set;}
        public float Elapsed {get;private set;}
        public float LogoProgress=>desk.GetFloat("_PenProgress");
        public float ObjectProgress=>desk.GetFloat("_TimeIn");
        public bool ManualPreview {get;set;}
        HomeDesk homeDesk;
        Material desk;CanvasGroup menu;Image blocker;float began;Text skip;
        public OpeningWritingSound WritingSound {get;private set;}
        public void Build(Transform parent,CanvasGroup controls,HomeDesk art){
            Instance=this;menu=controls;homeDesk=art;desk=art.Painting;
            WritingSound=gameObject.AddComponent<OpeningWritingSound>();WritingSound.Initialize();
            blocker=StoryArt.Hit("Opening skip surface",parent,Vector2.zero,new Vector2(1600,900));
            var click=blocker.gameObject.AddComponent<Button>();click.transition=Selectable.Transition.None;click.onClick.AddListener(Complete);
            skip=GameArt.Text("Skip opening",blocker.transform,"Click to skip",new Vector2(0,-410),new Vector2(300,32),15,GameArt.Plum);
            began=Time.unscaledTime;SetPreview(0);
            EscapeRouter.Register(this,EscapeRouter.OpeningPriority,()=>!Finished&&!ManualPreview&&!GameSettings.Testing,Complete);
            if(Shown)Complete();
        }
        public void SetPreview(float elapsed){ApplyPreview(elapsed,!ManualPreview);}
        void ApplyPreview(float elapsed,bool playback){Elapsed=elapsed;float write=GameSettings.Data.reduceMotion?.35f:3.35f;desk.SetFloat("_PenProgress",Mathf.Clamp01((elapsed-.18f)/write));WritingSound.SetTimeline(elapsed,write,playback);float objects=elapsed-(write+.42f);homeDesk.SetArrival(objects,playback);menu.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01((objects-.55f)/.35f));skip.color=new Color(GameArt.Plum.r,GameArt.Plum.g,GameArt.Plum.b,elapsed>1.3f?.6f:0);}
        public void Complete(){if(Finished)return;ApplyPreview(10,false);Finished=true;Shown=true;blocker.gameObject.SetActive(false);}
        void Update(){if(Finished||ManualPreview)return;SetPreview(Time.unscaledTime-began);if(ObjectProgress>=.95f)Complete();}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}

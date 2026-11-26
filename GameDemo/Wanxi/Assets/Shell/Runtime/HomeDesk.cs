using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    // Animate source pixels through separate timing data; preserve the team's whole composition.
    public sealed class HomeDesk : MonoBehaviour {
        public RawImage Background {get;private set;}
        public CanvasGroup ClockGroup {get;private set;}
        public DeskClock Clock {get;private set;}
        public Material Painting {get;private set;}
        public HomeArrivalSound ArrivalSound {get;private set;}
        public void Build(Transform parent){
            Background=GameArt.Rect("Team supplied homepage composition",parent,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<RawImage>();
            Background.texture=Resources.Load<Texture2D>("HomeLayout/desk-layout");Background.raycastTarget=false;
            Painting=new Material(Shader.Find("Wanxi/DesktopArrival"));
            Painting.SetTexture("_Timing",Resources.Load<Texture2D>("GameConfig/HomeLayoutTiming"));
            Painting.SetColor("_Paper",GameArt.Hex("FCE9E2"));Background.material=Painting;
            // Only hide the printed digits on the new, tilted watch face.
            const float scale=1600f/1840f;
            var digits=GameArt.Rect("Live digits on the new angled watch",parent,new Vector2((1184-920)*scale,(517.5f-777)*scale),new Vector2(68,24)*scale);
            digits.localEulerAngles=new Vector3(0,0,-20);
            var patch=digits.gameObject.AddComponent<Image>();patch.color=GameArt.Hex("6A4960");patch.raycastTarget=false;
            var label=GameArt.Text("Local time",digits,"",Vector2.zero,new Vector2(68,27)*scale,21,GameArt.Hex("F9E0D8"));
            label.fontStyle=FontStyle.Bold;
            Clock=digits.gameObject.AddComponent<DeskClock>();Clock.label=label;Clock.Refresh();
            ClockGroup=digits.gameObject.AddComponent<CanvasGroup>();
            ArrivalSound=gameObject.AddComponent<HomeArrivalSound>();ArrivalSound.Initialize();
        }
        public void SetArrival(float seconds,bool playback){Painting.SetFloat("_TimeIn",seconds);ClockGroup.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-.34f)/.38f));ArrivalSound.SetTimeline(seconds,playback);}
        void OnDestroy(){if(Painting!=null)Destroy(Painting);}
    }
}

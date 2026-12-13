using UnityEngine;
namespace Wanxi.Demo {
    // One persistent source keeps the supplied score playing through settings and chapter loads.
    public sealed class WanxiMusic:MonoBehaviour {
        public static WanxiMusic Instance {get;private set;}
        // 0..1 multiplier, e.g. 0 while the end credits play their own song.
        public static float Duck=1;
        AudioSource source;float target;
        public AudioClip Clip=>source.clip;
        public float TimeSeconds=>source.time;
        public bool Playing=>source.isPlaying;
        public int StartCount {get;private set;}
        public float Preference {get;private set;}
        public static WanxiMusic Acquire(){
            if(Instance!=null)return Instance;
            var go=new GameObject("Wanxi original score / continuous playback");DontDestroyOnLoad(go);
            var music=go.AddComponent<WanxiMusic>();Instance=music;
            music.source=go.AddComponent<AudioSource>();music.source.playOnAwake=false;music.source.loop=true;music.source.spatialBlend=0;
            music.source.mute=Wanxi.Game.GameSettings.Testing;music.source.volume=0;
            music.source.clip=Resources.Load<AudioClip>("Music/WanxiOriginalV2");
            if(music.source.clip!=null){music.source.Play();music.StartCount++;}
            return music;
        }
        public void SetLevel(float preference,bool enabled){Preference=Mathf.Clamp01(preference);target=enabled?Preference*.72f:0;}
        void Update(){source.volume=Mathf.Lerp(source.volume,target*Duck,1-Mathf.Exp(-Time.unscaledDeltaTime*2.8f));}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}

using UnityEngine;
namespace Wanxi.Game {
    public sealed class NotebookFoley:MonoBehaviour {
        public AudioClip Clip {get;private set;}
        public int CueCount {get;private set;}
        public bool Playing=>source!=null&&source.isPlaying;
        AudioSource source;
        public void Initialize(){Clip=Resources.Load<AudioClip>("Sounds/PageTurn");source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=Clip;source.mute=GameSettings.Testing;}
        public void Play(float filmSeconds){
            if(Clip==null)return;CueCount++;source.Stop();source.pitch=Mathf.Clamp(Clip.length/Mathf.Max(.1f,filmSeconds*.82f),.7f,1.4f);source.volume=GameSettings.Data.effects*.60f;source.Play();
        }
        public void Stop(){if(source!=null)source.Stop();}
    }
}

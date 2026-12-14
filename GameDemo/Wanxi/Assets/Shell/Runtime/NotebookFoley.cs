using UnityEngine;
namespace Wanxi.Game {
    public sealed class NotebookFoley:MonoBehaviour {
        public AudioClip Clip {get;private set;}
        public int CueCount {get;private set;}
        public bool Playing=>source!=null&&source.isPlaying;
        AudioSource source;
        public void Initialize(){Clip=Resources.Load<AudioClip>("Sounds/PageTurn");source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=Clip;source.mute=GameSettings.Testing;}
        public void Play(float filmSeconds, string selectedCue = null){
            var clip = selectedCue == null ? Clip : Resources.Load<AudioClip>("Sounds/Selected/" + selectedCue);
            if (clip == null) return;
            CueCount++;
            source.Stop();
            source.clip = clip;
            source.pitch = selectedCue == null ? Mathf.Clamp(clip.length / Mathf.Max(.1f, filmSeconds * .82f), .7f, 1.4f) : 1;
            source.volume = GameSettings.Data.effects * (selectedCue == null ? .60f : .32f);
            source.Play();
        }
        public void Stop(){if(source!=null)source.Stop();}
    }
}

using UnityEngine;
namespace Wanxi.Game {
    public sealed class OpeningWritingSound:MonoBehaviour {
        AudioSource source;
        public AudioClip Clip=>source==null?null:source.clip;
        public float Envelope {get;private set;}
        public void Initialize(){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.clip=Resources.Load<AudioClip>("Sounds/PencilWriting");}
        public void SetTimeline(float elapsed,float writingDuration,bool playback){
            float pen=elapsed-.18f;
            Envelope=pen>0&&pen<writingDuration?Mathf.Clamp01(pen/.055f)*Mathf.Clamp01((writingDuration-pen)/.075f):0;
            source.volume=GameSettings.Testing?0:GameSettings.Data.effects*.85f*Envelope;
            if(!playback||Envelope<=0){if(source.isPlaying)source.Stop();return;}
            if(!source.isPlaying&&source.clip!=null){source.time=Mathf.Clamp(pen,0,source.clip.length-.02f);source.Play();}
        }
    }
}

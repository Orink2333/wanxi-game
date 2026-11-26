using UnityEngine;
namespace Wanxi.Game {
    // An original short, soft rubber pop. No sound from a reference game is used.
    public sealed class ChapterPopSound:MonoBehaviour {
        public AudioClip Clip {get;private set;}
        public int CueCount {get;private set;}
        AudioSource source;
        public void Initialize(){
            source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;
            const int rate=44100;var samples=new float[(int)(rate*.23f)];
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate;float phase=2*Mathf.PI*(230*t+58*(1-Mathf.Exp(-27*t))/27);
                float envelope=(1-Mathf.Exp(-900*t))*Mathf.Exp(-24*t)*Mathf.Clamp01((.23f-t)/.035f);
                samples[i]=(Mathf.Sin(phase)+.22f*Mathf.Sin(phase*1.98f))*envelope*.32f;
            }
            Clip=AudioClip.Create("Wanxi soft spring pop (original)",samples.Length,1,rate,false);Clip.SetData(samples,0);
        }
        public void Pop(float strength=1){CueCount++;if(!GameSettings.Testing)source.PlayOneShot(Clip,GameSettings.Data.effects*.52f*strength);}
        void OnDestroy(){if(Clip!=null)Destroy(Clip);}
    }
}

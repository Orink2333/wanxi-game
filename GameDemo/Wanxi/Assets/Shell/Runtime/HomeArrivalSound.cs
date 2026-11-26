using UnityEngine;
namespace Wanxi.Game {
    // Original, deliberately quiet felt-like taps for object entrances.
    public sealed class HomeArrivalSound:MonoBehaviour {
        AudioSource source;float previous=-10;
        public AudioClip Clip {get;private set;}
        public int TimelineCueCount {get;private set;}
        public int PlayedCount {get;private set;}
        public float LastGain {get;private set;}
        public void Initialize(){
            source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.mute=GameSettings.Testing;
            const int rate=44100;var samples=new float[5292];uint seed=37;float filtered=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate;seed=seed*1664525+1013904223;
                filtered=Mathf.Lerp(filtered,(seed>>8)/8388608f-1,.055f);
                float env=(1-Mathf.Exp(-750*t))*Mathf.Exp(-49*t)*Mathf.Clamp01((.12f-t)/.025f);
                samples[i]=(Mathf.Sin(2*Mathf.PI*(380*t-680*t*t))*.22f+filtered*.17f)*env;
            }
            Clip=AudioClip.Create("Wanxi quiet object arrival (original)",samples.Length,1,rate,false);Clip.SetData(samples,0);
        }
        public void SetTimeline(float seconds,bool playback){
            if(seconds<previous)TimelineCueCount=0;
            foreach(var region in HomeLayout.Regions)if(previous<region.delay&&seconds>=region.delay){
                TimelineCueCount++;
                // Skipping or returning home must not release a burst of delayed taps.
                if(playback&&seconds-previous<.25f&&seconds<1&&!GameSettings.Data.reduceMotion){
                    source.pitch=1.03f+(TimelineCueCount%5-2)*.045f;
                    LastGain=GameSettings.Data.effects*.12f;source.PlayOneShot(Clip,LastGain);PlayedCount++;
                }
            }
            previous=seconds;
        }
        void OnDestroy(){if(Clip!=null)Destroy(Clip);}
    }
}

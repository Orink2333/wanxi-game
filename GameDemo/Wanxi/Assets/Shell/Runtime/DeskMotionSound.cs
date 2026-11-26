using UnityEngine;
namespace Wanxi.Game {
 // Quiet original paper/felt swishes; respect the same effects preference as the notebook.
 public sealed class DeskMotionSound:MonoBehaviour {
  AudioSource source;AudioClip clip;
  public int CueCount {get;private set;}
  public float LastGain {get;private set;}
  public void Build(){
   source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.mute=GameSettings.Testing;
   const int rate=44100;var data=new float[22050];uint seed=139;float low=0;
   for(int i=0;i<data.Length;i++){float t=i/(float)rate;seed=seed*1664525+1013904223;low=Mathf.Lerp(low,(seed>>8)/8388608f-1,.12f);float envelope=Mathf.Sin(Mathf.PI*t/.5f);data[i]=low*envelope*envelope*.65f;}
   clip=AudioClip.Create("Original soft desk clearing swish",data.Length,1,rate,false);clip.SetData(data,0);
  }
  public void Play(bool returning=false){CueCount++;LastGain=GameSettings.Data.effects*.2f;source.pitch=returning?.86f:1.04f;source.PlayOneShot(clip,LastGain);}
  void OnDestroy(){if(clip!=null)Destroy(clip);}
 }
}

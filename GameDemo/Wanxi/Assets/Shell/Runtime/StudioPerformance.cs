using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed partial class StudioChapter {
  // Match LayeredPrologue: wheel distance, SmoothDamp, spring, release dwell and reversible shots.
  readonly float[] shotProgress=new float[5],shotTargets=new float[5],completedAt={-100,-100,-100,-100,-100};
  float motionVelocity;
  sealed class Entrance {public RectTransform root;public CanvasGroup group;public Vector2 offset;public float start,end;}
  readonly List<Entrance>[] entrances=new List<Entrance>[5];
  public float LayerArrival=>entrances[PageIndex][entrances[PageIndex].Count-1].group.alpha;
  void BuildPerformance(){
   for(int i=0;i<5;i++){
    entrances[i]=new List<Entrance>();var original=new List<RectTransform>();
    foreach(Transform child in pages[i])if(child.GetComponent<Button>()==null)original.Add((RectTransform)child);
    int order=0;
    foreach(var child in original){
     string name=child.name;bool background=name.Contains("background")||name.Contains("daylight")||name=="surface";
     bool actor=name.Contains("character")||name.Contains("posture");
     // Wrappers avoid fighting pointer feedback, drawing hand positions and movable tool transforms.
     var root=GameArt.Rect("Wheel layer: "+name,pages[i],Vector2.zero,new Vector2(1440,810));root.SetSiblingIndex(child.GetSiblingIndex());child.SetParent(root,false);
     var e=new Entrance{root=root,group=root.gameObject.AddComponent<CanvasGroup>(),offset=background?Vector2.zero:actor?new Vector2(-150,-18):new Vector2(0,-85),start=background?0:.04f+Mathf.Min(order,6)*.035f,end=background?.22f:.32f+Mathf.Min(order,6)*.045f};
     entrances[i].Add(e);if(!background)order++;
    }
    ApplyEntrances(i,0);
   }
   pageLabel.gameObject.SetActive(false); // Same quiet margins and unobtrusive progress dots as the flower chapter.
   overlay.Find("Studio page count").GetComponent<Text>().text="";
  }
  static float Part(float p,float a,float b)=>Mathf.InverseLerp(a,b,p);
  static float Soft(float t)=>t*t*(3-2*t);
  static float Spring(float t){if(GameSettings.Data.reduceMotion||t<=0||t>=1)return t;float q=t-1;return 1+2.35f*q*q*q+1.35f*q*q;}
  void ApplyEntrances(int index,float p){foreach(var e in entrances[index]){float t=Part(p,e.start,e.end);e.group.alpha=Mathf.Clamp01(t*5);e.root.anchoredPosition=e.offset*(1-Spring(t));float squash=GameSettings.Data.reduceMotion?0:Mathf.Sin(t*Mathf.PI*2)*.025f*(1-t);e.root.localScale=new Vector3(1+squash,1-squash,1);e.group.blocksRaycasts=t>=.999f;}}
  void ApplyPerformance(float p,float before,bool emit){
   ApplyEntrances(PageIndex,p);
   if(emit)foreach(float cue in new[]{.08f,.27f,.46f})if(before<cue&&p>=cue)pop.Pop(.16f);
   if(PageIndex==3)TurnPose(workPose,windowPose,Soft(Part(p,.65f,1)));
   if(PageIndex==4){float turn=State.sketchStored?Soft(Part(p,.68f,1)):0;TurnPose(doorWorkPose,doorPose,turn);if(p>.82f&&State.sketchStored&&!knockPlayed){knockPlayed=true;if(!GameSettings.Testing)foley.PlayOneShot(foley.clip,GameSettings.Data.effects*.23f);}}
  }
 }
}

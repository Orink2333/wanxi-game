using System;
using UnityEngine;
namespace Wanxi.Game {
    [Serializable] public sealed class StemPlacement {
        public string id;
        public Vector2 position;
        public float angle;
    }
    // Story outcome depends only on the explicit prior flag and the selected flower tier.
    // Drag speed, retries and time spent are deliberately excluded.
    public sealed class BouquetState {
        public static bool? TestPriorAffection;
        public readonly bool priorAffection;
        public readonly string xiaFlower;
        public int mainIndex=-1;
        public bool confirmed,placed,arranged,inserted;
        public int decorations,paperIndex;
        public StemPlacement[] stems;
        public BouquetState(bool prior) {priorAffection=prior;xiaFlower=prior?"red-tulip":"freesia";}
        public int Tier=>mainIndex<0?0:mainIndex%4;
        public string Reaction=>priorAffection?(Tier>=2?"mutual":"distance"):(Tier>=2?"surprised":"natural");
        public float Strength=>new[]{.22f,.45f,.66f,1f}[Tier];
        public void Select(int index) {if(mainIndex==index)return;mainIndex=index;confirmed=placed=arranged=inserted=false;decorations=0;paperIndex=0;stems=null;}
        public void PrepareArrangement(){if(stems!=null)return;stems=new[]{new StemPlacement{id=StoryboardChapter.FlowerIds[mainIndex],position=new Vector2(-42,8),angle=14},new StemPlacement{id=xiaFlower,position=new Vector2(44,-2),angle=-14}};}
        public string Signature(){if(stems==null)return "";string result="";foreach(var s in stems)result+=s.id+":"+s.position.x.ToString("F1")+","+s.position.y.ToString("F1")+","+s.angle.ToString("F1")+";";return result+"d="+decorations+";paper="+paperIndex;}
    }
}

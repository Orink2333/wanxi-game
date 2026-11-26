using System;
using System.Collections.Generic;
using UnityEngine;
namespace Wanxi.Game {
    public static class TeamArt {
        [Serializable]public sealed class Entry {public string id;public int width,height,x,y,w,h;public bool crop;}
        [Serializable]sealed class Catalog {public Entry[] entries;}
        static Dictionary<string,Entry> entries;
        public static Entry Get(string id){
            if(entries==null){entries=new Dictionary<string,Entry>();foreach(var folder in new[]{"StoryboardTeam","FloristPolish","CartoonFlowers"}){var catalog=Resources.Load<TextAsset>(folder+"/catalog");if(catalog!=null)foreach(var e in JsonUtility.FromJson<Catalog>(catalog.text).entries)entries[e.id]=e;}}
            entries.TryGetValue(id,out var entry);return entry;
        }
        public static Rect UV(Entry e)=>new Rect(e.x/(float)e.width,1-(e.y+e.h)/(float)e.height,e.w/(float)e.width,e.h/(float)e.height);
        public static float Aspect(string id,Texture2D texture){var e=Get(id);return e!=null&&e.crop?e.w/(float)e.h:texture.width/(float)texture.height;}
        public static Rect PaperUV(int index,bool front){var e=Get((front?"paper-front-":"paper-back-")+index);return e==null?new Rect(index/3f,front?0:.5f,1f/3,.5f):UV(e);}
    }
}

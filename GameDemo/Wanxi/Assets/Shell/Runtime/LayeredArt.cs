using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public static class LayeredArt {
        [Serializable]public sealed class Entry {public string id,texture;public int sourceWidth,sourceHeight,x,y,w,h;}
        [Serializable]sealed class Catalog {public Entry[] entries;}
        static Dictionary<string,Entry> entries;static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        static void Load(){if(entries!=null)return;entries=new Dictionary<string,Entry>();foreach(var e in JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Chapter02Layers/catalog").text).entries)entries[e.id]=e;}
        public static Entry Get(string id){Load();return entries[id];}
        public static Texture2D Texture(string id){var e=Get(id);if(!textures.TryGetValue(e.texture,out var t)){t=Resources.Load<Texture2D>("Chapter02Layers/"+e.texture);if(t==null)throw new InvalidOperationException("Missing team painting: "+e.texture);textures[e.texture]=t;}return t;}
        public static RawImage Image(string id,Transform parent,Vector2 position,float height,string name=null){
            var e=Get(id);var image=GameArt.Rect(name??("Team painting / "+id),parent,position,new Vector2(height*e.w/e.h,height)).gameObject.AddComponent<RawImage>();
            image.texture=Texture(id);image.uvRect=new Rect(e.x/(float)e.sourceWidth,1-(e.y+e.h)/(float)e.sourceHeight,e.w/(float)e.sourceWidth,e.h/(float)e.sourceHeight);image.raycastTarget=false;return image;
        }
    }
}

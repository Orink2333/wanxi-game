using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public static class StoryArt {
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static readonly HashSet<string> polished=new HashSet<string>();static Material cleanEdges;
        public static Material FloristEdges {get{if(cleanEdges==null)cleanEdges=new Material(Shader.Find("Wanxi/FloristSprite"));return cleanEdges;}}
        public static Texture2D Texture(string id){if(!textures.TryGetValue(id,out var t)){t=Resources.Load<Texture2D>("CartoonFlowers/"+id)??Resources.Load<Texture2D>("FloristPolish/"+id);if(t!=null)polished.Add(id);t=t??Resources.Load<Texture2D>("StoryboardTeam/"+id)??Resources.Load<Texture2D>("StoryboardPolish/"+id)??Resources.Load<Texture2D>("StoryboardRevision/"+id)??Resources.Load<Texture2D>("StoryboardWatercolor/"+id)??Resources.Load<Texture2D>("StoryboardQuiet/"+id);if(t==null)throw new InvalidOperationException("Missing story art: "+id);textures[id]=t;}return t;}
        public static RawImage Image(string id,Transform parent,Vector2 position,Vector2 size,string name=null,Rect? uv=null){var im=GameArt.Rect(name??id,parent,position,size).gameObject.AddComponent<RawImage>();im.texture=Texture(id);im.raycastTarget=false;var entry=TeamArt.Get(id);if(uv.HasValue)im.uvRect=uv.Value;else if(entry!=null&&entry.crop)im.uvRect=TeamArt.UV(entry);if(polished.Contains(id))im.material=FloristEdges;return im;}
        public static RawImage Stem(string id,Transform parent,Vector2 p,float h){var t=Texture("flower-"+id);return Image("flower-"+id,parent,p,new Vector2(h*TeamArt.Aspect("flower-"+id,t),h));}
        public static Sprite Sprite(string id,Rect? uv=null){var r=uv??new Rect(0,0,1,1);string key=id+r.ToString();if(sprites.TryGetValue(key,out var s))return s;var t=Texture(id);var pixels=new Rect(r.x*t.width,r.y*t.height,r.width*t.width,r.height*t.height);if(!uv.HasValue&&(id=="ui-button"||id=="slider-quiet"||id=="knob-quiet")){var colors=t.GetPixels32();int x0=t.width,y0=t.height,x1=0,y1=0;for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)if(colors[y*t.width+x].a>35){x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x);y1=Mathf.Max(y1,y);}if(x1>x0&&y1>y0)pixels=new Rect(Mathf.Max(0,x0-3),Mathf.Max(0,y0-3),Mathf.Min(t.width-x0,x1-x0+6),Mathf.Min(t.height-y0,y1-y0+6));}s=UnityEngine.Sprite.Create(t,pixels,new Vector2(.5f,.5f),100);sprites[key]=s;return s;}
        public static Button Icon(string key,Transform parent,int cell,Vector2 p,Action action,float size=68){if(SuppliedIcons.ForControl(key,out var supplied))return SuppliedIcons.Button(key,supplied,parent,p,size,action);var rt=GameArt.Rect(key,parent,p,new Vector2(size,size));var im=rt.gameObject.AddComponent<Image>();im.sprite=Sprite("ui-icons",new Rect((cell%4)/4f,(1-cell/4)/2f,.25f,.5f));var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>action?.Invoke());rt.gameObject.AddComponent<PaperHover>();return b;}
        public static Image Hit(string key,Transform parent,Vector2 p,Vector2 size){var im=GameArt.Rect(key,parent,p,size).gameObject.AddComponent<Image>();im.color=Color.clear;return im;}
    }
}

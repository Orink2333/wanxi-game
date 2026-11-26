using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public enum DeskIcon {Reset,Left,Up,Down,Music,Right,Delete,Check,Close}
 public static class SuppliedIcons {
    static readonly Dictionary<DeskIcon,Sprite> sprites=new Dictionary<DeskIcon,Sprite>();
    static Material keyed;
    public static Material Material {get{if(keyed==null){keyed=new Material(Shader.Find("Wanxi/PaperArtwork"));keyed.SetFloat("_KeyWhite",1);}return keyed;}}
    public static Sprite Sprite(DeskIcon icon){
        if(sprites.TryGetValue(icon,out var s))return s;
        // Pixel bounds refer to the supplied 1024 x 765 sheet, top-left origin.
        Rect[] cells={new Rect(67,190,167,167),new Rect(260,207,178,134),new Rect(490,183,116,173),new Rect(643,182,116,171),new Rect(792,180,158,174),new Rect(69,409,168,133),new Rect(282,382,148,171),new Rect(466,410,145,130),new Rect(632,407,129,137)};
        var r=cells[(int)icon];var t=GameArt.Texture("icons");
        s=UnityEngine.Sprite.Create(t,new Rect(r.x,t.height-r.y-r.height,r.width,r.height),new Vector2(.5f,.5f),100);sprites[icon]=s;return s;
    }
    public static Image Draw(DeskIcon icon,Transform parent,Vector2 p,float size=40){var im=GameArt.Rect("Supplied "+icon,parent,p,new Vector2(size,size)).gameObject.AddComponent<Image>();im.sprite=Sprite(icon);im.material=Material;im.preserveAspect=true;im.raycastTarget=false;return im;}
    public static Button Button(string key,DeskIcon icon,Transform parent,Vector2 p,float size,Action action){var im=Draw(icon,parent,p,size);im.name=key;im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>action?.Invoke());im.gameObject.AddComponent<PaperHover>();return b;}
    public static bool ForControl(string key,out DeskIcon icon){
        switch(key){
            case "previous":icon=DeskIcon.Up;return true;
            case "next":icon=DeskIcon.Down;return true;
            case "return-flower":icon=DeskIcon.Left;return true;
            case "confirm-flower":case "confirm-arrangement":icon=DeskIcon.Check;return true;
            case "rotate-stem":case "reset-arrangement":icon=DeskIcon.Reset;return true;
            default:icon=DeskIcon.Left;return false;
        }
    }
 }
}

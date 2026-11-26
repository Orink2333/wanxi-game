using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public static class StudioArt {
  [Serializable] public sealed class Entry {public string id,file;public float x,y,w,h,aspect;public bool cut;}
  [Serializable] sealed class Catalog {public Entry[] entries;}
  static Dictionary<string,Entry> entries;static Material cut,paper,icons;
  public static readonly Color Ink=GameArt.Hex("785B46"),Quiet=GameArt.Hex("A18C76"),Paper=GameArt.Hex("FAEDDC");
  public static Entry Get(string id){if(entries==null){entries=new Dictionary<string,Entry>();foreach(var e in JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("StudioLife/catalog").text).entries)entries[e.id]=e;}return entries[id];}
  public static Material Cut {get{if(cut==null){cut=new Material(Shader.Find("Wanxi/StudioInk"));cut.SetFloat("_Cut",1);}return cut;}}
  public static Material PaperEdge {get{if(paper==null){paper=new Material(Shader.Find("Wanxi/StudioInk"));paper.SetFloat("_Feather",.08f);}return paper;}}
  public static Material IconInk {get{if(icons==null){icons=new Material(Shader.Find("Wanxi/StudioInk"));icons.SetFloat("_Key",1);}return icons;}}
  public static RawImage Draw(string id,Transform parent,Vector2 pos,float width,string name=null){var e=Get(id);var im=GameArt.Rect(name??id,parent,pos,new Vector2(width,width/e.aspect)).gameObject.AddComponent<RawImage>();im.texture=Resources.Load<Texture2D>("StudioLife/"+e.file);im.uvRect=new Rect(e.x,e.y,e.w,e.h);im.material=e.cut?Cut:PaperEdge;im.raycastTarget=false;return im;}
  public static Text Label(string name,Transform parent,string value,Vector2 pos,Vector2 size,int font=23){var t=GameArt.Text(name,parent,value,pos,size,font,Ink);t.font=GameArt.ChineseHand;return t;}
  public static Button Icon(string key,int cell,Transform parent,Vector2 pos,Action action,float size=48){
   Rect[] cells={new Rect(67,190,167,167),new Rect(260,207,178,134),new Rect(490,183,116,173),new Rect(643,182,116,171),new Rect(792,180,158,174),new Rect(69,409,168,133),new Rect(282,382,148,171),new Rect(466,410,145,130),new Rect(632,407,129,137)};
   var r=cells[cell];var tx=Resources.Load<Texture2D>("StudioLife/phase1-icons");var im=GameArt.Rect(key,parent,pos,new Vector2(size,size)).gameObject.AddComponent<RawImage>();im.texture=tx;im.uvRect=new Rect(r.x/tx.width,1-(r.y+r.height)/tx.height,r.width/tx.width,r.height/tx.height);im.material=IconInk;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>action());im.gameObject.AddComponent<PaperHover>();return b;
  }
 }
}

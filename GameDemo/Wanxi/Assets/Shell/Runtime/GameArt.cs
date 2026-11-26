using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    public static class GameArt {
        static Font font,hand,chineseHand;
        static Material whiteKey;
        public static readonly Color Blue=Hex("555A61"),Plum=Hex("928C88"),Rose=Hex("A48D88");
        public static Font Body=>font??(font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimSun","Arial"},32));
        public static Font Hand=>hand??(hand=Font.CreateDynamicFontFromOSFont(new[]{"Segoe Print","Comic Sans MS","Microsoft YaHei"},48));
        public static Font ChineseHand=>chineseHand??(chineseHand=Resources.Load<Font>("Fonts/LXGWWenKaiLite-Regular")??Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","楷体"},32));
        public static Texture2D Texture(string id)=>Resources.Load<Texture2D>("GameArt/"+id);
        public static RectTransform Rect(string name,Transform parent,Vector2 p,Vector2 size) {var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.anchoredPosition=p;rt.sizeDelta=size;return rt;}
        public static RawImage Picture(string name,Transform parent,string id,Vector2 p,Vector2 size,Rect? uv=null,bool keyed=false) {
            var im=Rect(name,parent,p,size).gameObject.AddComponent<RawImage>();im.texture=Texture(id);im.raycastTarget=false;if(uv.HasValue)im.uvRect=uv.Value;
            if(keyed) {if(whiteKey==null){whiteKey=new Material(Shader.Find("Wanxi/SketchCutout"));whiteKey.SetColor("_Paper",Color.white);} im.material=whiteKey;} return im;
        }
        public static Text Text(string name,Transform parent,string value,Vector2 p,Vector2 size,int fs,Color? c=null,TextAnchor align=TextAnchor.MiddleCenter,bool handwritten=false) {
            var t=Rect(name,parent,p,size).gameObject.AddComponent<Text>();t.text=value;t.font=handwritten?Hand:Body;t.fontSize=fs;t.color=c??Blue;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        // Tight atlas bounds retain the painted edges without stretching transparent tile padding.
        public static Rect Cell(int col,int row) {
            if(row==0) return col==0?new Rect(.008f,.637f,.322f,.21f):col==1?new Rect(.352f,.625f,.295f,.22f):new Rect(.675f,.701f,.316f,.08f);
            return col==0?new Rect(.08f,.11f,.17f,.27f):col==1?new Rect(.35f,.075f,.295f,.35f):new Rect(.668f,.19f,.326f,.14f);
        }
        public static Sprite Sprite(int col,int row) {var t=Texture("ui-kit");var r=Cell(col,row);return UnityEngine.Sprite.Create(t,new Rect(r.x*t.width,r.y*t.height,r.width*t.width,r.height*t.height),new Vector2(.5f,.5f),100);}
        public static Button Button(string key,Transform parent,string text,Vector2 p,Vector2 size,Action action,bool art=true,int fs=26) {
            var go=Rect(key,parent,p,size);var image=go.gameObject.AddComponent<Image>();image.color=art?Color.white:new Color(1,1,1,0);if(art)image.sprite=StoryArt.Sprite("ui-button");
            var b=go.gameObject.AddComponent<Button>();b.targetGraphic=image;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>action?.Invoke());
            Text("label",go,text,Vector2.zero,size,fs,Blue,TextAnchor.MiddleCenter,!art);
            go.gameObject.AddComponent<PaperHover>();return b;
        }
        public static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
    }
    public sealed class PaperHover:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler {
        bool over;
        public void OnPointerEnter(PointerEventData e){over=true;Animate(1.018f,0);}
        public void OnPointerExit(PointerEventData e){over=false;Animate(1,0);}
        public void OnPointerDown(PointerEventData e){Animate(.99f,0);}
        public void OnPointerUp(PointerEventData e){Animate(over?1.018f:1,0);}
        void Animate(float scale,float angle){LeanTween.cancel(gameObject);LeanTween.scale(gameObject,Vector3.one*scale,GameSettings.Duration(.18f)).setEaseOutCubic().setIgnoreTimeScale(true);}
        void OnDisable(){LeanTween.cancel(gameObject);transform.localScale=Vector3.one;transform.localRotation=Quaternion.identity;}
    }
}

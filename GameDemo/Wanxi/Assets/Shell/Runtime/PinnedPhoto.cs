using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    public sealed class PinnedPhoto : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        static Texture2D cork, shade, bead, plaque, smallPlaque, film, sheen;
        RawImage gloss;
        static readonly Color Ink = GameArt.Hex("304E74");
        static readonly string[] Pins = {"D96157","6295A4","859E61","D79B40","AE7F9B","D76159"};
        static readonly float[] Angles = {3.4f,-2.1f,2,-2.3f,2.6f,-3};
        public RectTransform Print {get; private set;}
        RectTransform mount, pin, needle;
        RawImage shadow;
        float angle, lift, release;
        bool hover, chosen;

        static RawImage Layer(Transform parent,string name,Vector2 at,Vector2 size,Texture texture,Color tint) {
            var image = GameArt.Rect(name,parent,at,size).gameObject.AddComponent<RawImage>();
            image.texture=texture;
            image.color=tint;
            image.raycastTarget=false;
            return image;
        }

        static Texture2D Grain() {
            const int w=1600,h=900;
            var pixels=new Color32[w*h];
            var random=new System.Random(91);
            var clumps=new int[w/4*h/4];
            for(int i=0;i<clumps.Length;i++) clumps[i]=random.Next(-10,10);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                int dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y,h-1-y),d=Mathf.Min(dx,dy);
                int v=random.Next(-13,14)+clumps[(y/4)*(w/4)+x/4];
                if(d<27) {
                    int along=dx<dy?y:x;
                    v=v/3+(int)(Mathf.PerlinNoise(along*.009f,d*.54f)*46)-22;
                    v+=d<3?22:d<6?-13:d<21?0:d<24?19:-32;
                    pixels[y*w+x]=new Color32((byte)(185+v),(byte)(125+v),(byte)(78+v),255);
                } else {
                    v-=Mathf.Max(0,46-d)*2;
                    pixels[y*w+x]=new Color32((byte)(222+v),(byte)(177+v),(byte)(128+v),255);
                }
            }
            // Short irregular chips of pressed cork, with a few pale fibres.
            for(int i=0;i<135000;i++){
                int x=random.Next(28,w-34),y=random.Next(32,h-33);
                int delta=random.Next(-34,23), length=random.Next(1,7), slope=random.Next(-2,3);
                for(int j=0;j<length;j++) {
                    int k=(y+j*slope/3)*w+x+j;
                    var c=pixels[k];
                    c.r=(byte)Mathf.Clamp(c.r+delta,0,255);
                    c.g=(byte)Mathf.Clamp(c.g+delta,0,255);
                    c.b=(byte)Mathf.Clamp(c.b+delta,0,255);
                    pixels[k]=c;
                    if(length>4 && j>0 && j<length-1)pixels[k+w]=c;
                }
            }
            var t=new Texture2D(w,h,TextureFormat.RGB24,false);
            t.SetPixels32(pixels);
            t.Apply(false,true);
            return t;
        }

        static Texture2D Detail(bool round) {
            var t=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<128;y++) for(int x=0;x<128;x++){
                float u=(x-63.5f)/63,v=(y-63.5f)/63;
                float r=Mathf.Sqrt(u*u+v*v);
                float edge=Mathf.Max(Mathf.Abs(u),Mathf.Abs(v));
                float value=round?(r>.88f?.57f:.92f+.17f*v-.12f*u):1;
                float alpha=round?Mathf.Clamp01((1-r)*35):Mathf.SmoothStep(1,0,Mathf.InverseLerp(.83f,1,edge));
                t.SetPixel(x,y,new Color(value,value,value,alpha));
            }
            t.Apply(false,true);
            return t;
        }

        static Texture2D Finish(int w,int h,bool wood,bool emulsion=false){
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var rng=new System.Random(w);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++){
                float dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y,h-1-y);
                float radius=wood?10:3;
                float d=radius-new Vector2(Mathf.Max(radius-dx,0),Mathf.Max(radius-dy,0)).magnitude;
                float u=(float)x/w,v=(float)y/h;
                float grain=(float)rng.NextDouble()-.5f;
                Color color;
                if(wood){
                    float phase=y*.58f+3*Mathf.Sin(u*6+v*4)+Mathf.PerlinNoise(u*5,v*6)*4;
                    float stripe=Mathf.Pow(.5f+.5f*Mathf.Sin(phase),6);
                    float light=.055f*v+.029f*grain-.059f*stripe+.045f*(Mathf.PerlinNoise(u*6,y*.45f)-.5f);
                    if(d<4)light+=y<h/2?-.19f:.08f;
                    else if(d<6)light-=.07f;
                    color=new Color(.955f+light,.844f+light,.687f+light);
                } else if(emulsion){
                    float reflection=Mathf.Clamp01(1-Mathf.Abs(u-.52f*v-.14f)*3.2f);
                    color=new Color(1,1,1,.05f+.78f*reflection*reflection+.06f*grain);
                } else {
                    float light=.026f*grain-.042f*(1-v)-.035f*Mathf.Sin(u*5+v)*Mathf.Sin(u*5+v);
                    if(d<2)light+=y<h/2?-.1f:.05f;
                    color=new Color(1.015f+light,1+light,.967f+light);
                }
                color.a*=Mathf.Clamp01(d);
                t.SetPixel(x,y,color);
            }
            t.Apply(false,true);
            return t;
        }

        public void FinishPrint(){
            gloss=Layer(Print,"Gloss on film",new Vector2(0,13),new Vector2(360,202.5f),sheen,new Color(1,1,1,.12f));
        }

        public static void Board(Transform page) {
            if(!cork)cork=Grain();
            if(!plaque)plaque=Finish(521,84,true);
            if(!smallPlaque)smallPlaque=Finish(192,57,true);
            if(!film)film=Finish(388,278,false);
            if(!sheen)sheen=Finish(360,203,false,true);
            if(!shade)shade=Detail(false);
            if(!bead)bead=Detail(true);
            Layer(page,"Oak and cork",Vector2.zero,new Vector2(1600,900),cork,Color.white);
            foreach(int x in new[]{-607,0,607}){
                var size=x==0?new Vector2(521,84):new Vector2(192,57);
                var note=GameArt.Rect("Maple sign",page,new Vector2(x,359),size);
                note.localRotation=Quaternion.Euler(0,0,x==0?.6f:x>0?-1.5f:1.5f);
                var wood=x==0?plaque:smallPlaque;
                Layer(note,"Wood shadow",new Vector2(2,-7),size*1.14f,shade,new Color(.25f,.1f,.06f,.42f));
                Layer(note,"End grain",new Vector2(0,-4),size,wood,GameArt.Hex("BB8C68"));
                Layer(note,"Maple",Vector2.zero,size,wood,Color.white);
                foreach(int side in new[]{-1,1}){
                    var pos=Vector2.right*side*(size.x/2-14);
                    Layer(note,"Brass nail",pos,new Vector2(9,9),bead,GameArt.Hex("B18A60"));
                    Layer(note,"Nail glint",pos+new Vector2(-1,1),new Vector2(3,3),bead,Color.white);
                }
                if(x==0){
                    var title=GameArt.Text("chapter heading",note,"Choose a Chapter",Vector2.zero,size,41,Ink,TextAnchor.MiddleCenter,true);
                    title.fontStyle=FontStyle.Bold;
                    title.gameObject.AddComponent<CenterPlaqueText>();
                }
            }
        }

        public static PinnedPhoto Create(Transform page,string key,int number,string title) {
            int slot=number-1;
            bool compact=ComicPreview.IsValidation;
            var center=new Vector2((slot%3-1)*(compact?396:466),compact?187-slot/3*226:112-slot/3*330);
            var size=new Vector2(388,278);
            var hit=GameArt.Rect(key,page,center,size);
            if(compact)hit.localScale=Vector3.one*.72f;
            var input=hit.gameObject.AddComponent<Image>();
            input.color=Color.clear;
            var button=hit.gameObject.AddComponent<Button>();
            button.targetGraphic=input;
            button.transition=Selectable.Transition.None;
            var photo=hit.gameObject.AddComponent<PinnedPhoto>();
            photo.Build(hit,size,slot,title);
            return photo;
        }

        void Build(RectTransform hit,Vector2 size,int slot,string title) {
            int i=slot%6;
            angle=Angles[i];
            mount=GameArt.Rect("Pinned print",hit,Vector2.zero,size);
            mount.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            shadow=Layer(mount,"Cast shadow",Vector2.zero,size*1.12f,shade,Color.black);
            Layer(mount,"Paper edge",new Vector2(0,-2),size,film,GameArt.Hex("D9CABA"));
            Print=Layer(mount,"Instant film",Vector2.zero,size,film,Color.white).rectTransform;
            Layer(Print,"Recessed emulsion",new Vector2(0,13),new Vector2(363,206),null,GameArt.Hex("B7AA99"));
            Layer(Print,"Inner bevel",new Vector2(0,12),new Vector2(362,204),null,GameArt.Hex("F5E9D9"));
            var label=GameArt.Text("chapter title",Print,$"<color=#BC5147>{slot+1:00}</color>  {title}",
                new Vector2(0,-112),new Vector2(368,47),23,Ink,TextAnchor.MiddleCenter,true);
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=16;
            label.resizeTextMaxSize=23;
            pin=GameArt.Rect("Pushpin",mount,Vector2.zero,new Vector2(32,40));
            needle=Layer(pin,"Steel point",Vector2.zero,new Vector2(3,23),null,GameArt.Hex("615859")).rectTransform;
            needle.pivot=new Vector2(.5f,1);
            Layer(pin,"Pin shadow",new Vector2(3,-6),new Vector2(33,25),bead,new Color(.3f,.1f,.04f,.25f));
            Layer(pin,"Pin collar",new Vector2(0,-4),new Vector2(31,24),bead,GameArt.Hex(Pins[i]));
            Layer(pin,"Enamel",new Vector2(-2,4),new Vector2(27,26),bead,GameArt.Hex(Pins[i]));
            Layer(pin,"Glint",new Vector2(-7,9),new Vector2(7,6),bead,new Color(1,1,1,.8f));
            Pose();
        }

        public void OnPointerEnter(PointerEventData e){hover=true;}
        public void OnPointerExit(PointerEventData e){hover=false;}
        void Update(){
            if(chosen)return;
            float target=hover?1:0;
            if(target==lift)return;
            lift=Mathf.MoveTowards(lift,target,GameSettings.Data.reduceMotion?1:Time.unscaledDeltaTime*3.7f);
            Pose();
        }
        void Pose(){
            bool still=GameSettings.Data.reduceMotion;
            float pull=Mathf.SmoothStep(0,1,Mathf.Clamp01(lift*1.8f));
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,1,lift));
            float height=still?0:rise+release;
            if(gloss)gloss.color=new Color(1,1,1,.115f+.18f*height);
            mount.anchoredPosition=Vector2.up*(14*height);
            mount.localScale=Vector3.one*(1+.062f*height);
            mount.localRotation=Quaternion.Euler(0,0,angle*(still?1:1-rise));
            shadow.rectTransform.anchoredPosition=new Vector2(4+height*3,-7-height*9);
            shadow.color=new Color(.24f,.105f,.04f,.38f+.13f*rise);
            pin.anchoredPosition=new Vector2(-6*pull-24*release,127+22*pull+74*release);
            pin.localRotation=Quaternion.Euler(0,0,-16*pull-22*release);
            pin.localScale=Vector3.one*(1+.18f*pull)*(1-release);
            needle.localScale=new Vector3(1,pull,1);
        }
        public IEnumerator Release(){
            chosen=true;
            transform.SetAsLastSibling();
            if(GameSettings.Data.reduceMotion)yield break;
            float start=lift;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.42f){
                lift=Mathf.Lerp(start,1,t*1.65f);
                release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,1,t));
                Pose();
                yield return null;
            }
            lift=release=1;
            Pose();
        }
    }
    // Align visible handwriting to the sign rather than its font's line box.
    internal sealed class CenterPlaqueText : BaseMeshEffect {
        public override void ModifyMesh(VertexHelper mesh) {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var vertex = default(UIVertex);
            for (int index = 0; index < mesh.currentVertCount; index++) {
                mesh.PopulateUIVertex(ref vertex, index);
                min = Vector2.Min(min, vertex.position);
                max = Vector2.Max(max, vertex.position);
            }
            var offset = (Vector3)((min + max) * .5f - graphic.rectTransform.rect.center);
            for (int index = 0; index < mesh.currentVertCount; index++) {
                mesh.PopulateUIVertex(ref vertex, index);
                vertex.position -= offset;
                mesh.SetUIVertex(vertex, index);
            }
        }
    }
}

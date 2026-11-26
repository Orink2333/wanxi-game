using UnityEditor;
using UnityEngine;
namespace Wanxi.Game.Editor {
    public static class HomeLayoutBuilder {
        // Reposition the existing pen paths to the corresponding letters in the team's new layout.
        // This asset contains timing data only, never painted colour pixels.
        static readonly Rect[] OldGlyphs={
            new Rect(650,340,103,101),new Rect(750,365,52,68),new Rect(798,365,43,65),new Rect(840,329,84,137),
            new Rect(712,476,106,93),new Rect(817,477,29,80),new Rect(847,477,82,79),new Rect(928,477,56,81),new Rect(984,474,65,148),
            new Rect(931,320,118,133),new Rect(575,432,125,137)
        };
        static readonly Rect[] NewGlyphs={
            new Rect(710,305,112,107),new Rect(818,332,79,70),new Rect(889,329,54,73),new Rect(929,296,85,144),
            new Rect(782,450,123,105),new Rect(909,450,39,100),new Rect(945,451,96,95),new Rect(1034,449,66,103),new Rect(1090,449,60,161),
            new Rect(1019,282,129,139),new Rect(631,401,130,150)
        };
        public static void GenerateOwners(){
            const int w=1840,h=1035;var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                byte owner=0;var p=new Vector2(x+.5f,h-y-.5f);
                for(int i=0;i<HomeLayout.Regions.Length;i++)if(HomeLayout.Regions[i].Contains(p))owner=(byte)(i+1);
                pixels[y*w+x]=new Color32(0,0,0,owner);
            }
            const string path="Assets/Resources/GameConfig/DeskObjectOwners.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture==null){texture=new Texture2D(w,h,TextureFormat.RGBA32,false,true);AssetDatabase.CreateAsset(texture,path);}
            texture.SetPixels32(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Point;EditorUtility.SetDirty(texture);
        }
        public static void Generate(){
            var old=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/GameConfig/LogoStrokeTiming.asset");
            const int w=920,h=518;var data=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var p=new Vector2((x+.5f)/w*1840,(1-(y+.5f)/h)*1035);
                float delay=.22f,duration=.48f,time=0,logo=0;
                foreach(var region in HomeLayout.Regions)if(region.Contains(p)){delay=region.delay;duration=region.duration;}
                for(int g=0;g<NewGlyphs.Length;g++){
                    var n=NewGlyphs[g];if(p.x<n.x-2||p.x>n.xMax+2||p.y<n.y-2||p.y>n.yMax+2)continue;
                    var o=OldGlyphs[g];var q=new Vector2(o.x+(p.x-n.x)/n.width*o.width,o.y+(p.y-n.y)/n.height*o.height);
                    time=old.GetPixelBilinear((q.x/1672-.33f)/.31f,((1-q.y/941)-.31f)/.36f).r;logo=1;
                    break;
                }
                data[y*w+x]=new Color(delay,duration,time,logo);
            }
            const string path="Assets/Resources/GameConfig/HomeLayoutTiming.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture==null){texture=new Texture2D(w,h,TextureFormat.RGBA32,false,true);AssetDatabase.CreateAsset(texture,path);}
            texture.SetPixels32(data);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;EditorUtility.SetDirty(texture);
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wanxi.Game.Editor {
    // Timing data follows the pen centre lines in the supplied raster logo.
    // Original colour pixels are never redrawn; the shader reveals that artwork.
    public static class OpeningMaskBuilder {
        sealed class Glyph {
            public Rect bounds; public readonly List<Vector2[]> strokes=new List<Vector2[]>();
            public float start,length;
            public Glyph(float x,float y,float w,float h,params float[][] lines){bounds=new Rect(x,y,w,h);foreach(var line in lines){var p=new Vector2[line.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector2(line[i*2],line[i*2+1]);strokes.Add(p);}}
        }
        public static void GenerateChapter(bool first=false){
            // Follow the actual seven hand-lettered glyphs and number in chapter_2.jpg.
            var glyphs=new[]{
                new Glyph(692,402,53,71,new float[]{738,414,728,410,712,415,703,431,700,449,706,461,721,464,739,456}),
                new Glyph(751,402,57,79,new float[]{768,410,763,438,758,470},new float[]{798,411,795,441,793,472},new float[]{763,441,779,438,796,439}),
                new Glyph(809,397,52,72,new float[]{817,460,831,424,842,406,848,406,850,431,852,461},new float[]{824,444,840,441,852,441}),
                new Glyph(865,399,52,82,new float[]{879,410,876,441,872,471},new float[]{879,409,895,407,907,415,906,428,894,437,876,438}),
                new Glyph(914,400,58,77,new float[]{922,411,945,412,963,407},new float[]{944,411,939,439,935,469}),
                new Glyph(968,398,51,72,new float[]{1010,407,985,410,979,438,976,461,1006,461},new float[]{981,438,1006,435}),
                new Glyph(1019,396,67,75,new float[]{1035,408,1030,437,1026,462},new float[]{1035,407,1057,404,1075,412,1076,423,1059,435,1030,437},new float[]{1050,437,1063,451,1073,463}),
                first?new Glyph(853,521,71,70,new float[]{865,547,880,533,882,533,880,568},new float[]{862,575,883,573,908,573}):new Glyph(853,521,71,70,new float[]{870,546,874,535,886,531,899,536,902,546,896,559,882,572,864,583,890,582,909,582})
            };
            float total=0;foreach(var g in glyphs){g.start=total;foreach(var p in g.strokes)for(int n=1;n<p.Length;n++)g.length+=Vector2.Distance(p[n-1],p[n]);total+=g.length+18;}
            const int w=736,h=414;var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var p=new Vector2((x+.5f)/w*1840,(1-(y+.5f)/h)*1035);Glyph glyph=null;float near=float.MaxValue;
                foreach(var g in glyphs){float dx=Mathf.Max(g.bounds.xMin-p.x,0,p.x-g.bounds.xMax),dy=Mathf.Max(g.bounds.yMin-p.y,0,p.y-g.bounds.yMax);float d=dx*dx+dy*dy;if(d<near){near=d;glyph=g;}}
                float best=float.MaxValue,along=0,offset=0;
                foreach(var path in glyph.strokes)for(int n=1;n<path.Length;n++){var a=path[n-1];var v=path[n]-a;float len=v.magnitude;float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);float d=(p-a-v*t).sqrMagnitude;if(d<best){best=d;along=offset+t*len;}offset+=len;}
                byte value=(byte)Mathf.Clamp(Mathf.RoundToInt((glyph.start+along)/total*249)+2,2,251);pixels[y*w+x]=new Color32(value,0,0,255);
            }
            string name="Assets/Resources/GameConfig/Chapter"+(first?"1":"2")+"StrokeTiming.asset";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(name);if(texture==null){texture=new Texture2D(w,h,TextureFormat.RGBA32,false,true);AssetDatabase.CreateAsset(texture,name);}texture.SetPixels32(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;EditorUtility.SetDirty(texture);
        }
        public static void Generate(){
            var glyphs=new[]{
                new Glyph(650,340,103,101,new float[]{699,352,695,376,692,404,687,430},new float[]{665,375,660,370,680,360,709,361,734,372,745,385,737,398,712,410,683,414,661,408}),
                new Glyph(750,365,52,68,new float[]{767,378,761,394,758,410,764,417,777,412,790,394,796,380}),
                new Glyph(798,365,43,65,new float[]{835,376,823,376,814,384,817,392,833,400,828,409,804,418}),
                new Glyph(840,329,84,137,new float[]{874,344,866,373,859,404,854,433,855,456},new float[]{900,369,880,378,862,396,855,409,875,402,896,403,904,412}),
                new Glyph(712,476,106,93,new float[]{727,496,747,516,768,537,785,547,799,539,808,516,805,491},new float[]{728,555,745,528,762,507,776,486}),
                new Glyph(817,477,29,80,new float[]{831,510,834,537},new float[]{829,491,836,487,840,489,833,494,826,493}),
                new Glyph(847,477,82,79,new float[]{905,498,899,491,883,495,869,504,860,520,859,533,872,540,891,540,909,532,919,521,912,516,896,517,879,524}),
                new Glyph(928,477,56,81,new float[]{937,493,938,516,941,536},new float[]{974,486,976,513,977,541},new float[]{940,519,957,518,975,515}),
                new Glyph(984,474,65,148,new float[]{987,488,1012,490,1041,485},new float[]{1015,492,1010,530,1008,571,1000,608}),
                new Glyph(931,320,118,133,new float[]{945,396,955,382,968,347,981,335,992,336,999,347,995,359,1008,348,1020,346,1030,353,1031,365,1020,386,1036,400,1040,416,1032,430,1014,439,993,442,970,437,951,428,941,414,945,396},new float[]{963,409,975,411},new float[]{990,418,1001,421}),
                new Glyph(575,432,125,137,new float[]{591,496,589,477,592,461,600,459,614,469,630,484,626,464,627,444,640,454,656,477,670,505,685,510,682,523,665,538,642,548,619,554,603,552,591,541,591,521,595,509,591,496},new float[]{621,536,633,532},new float[]{654,526,662,518})
            };
            float total=0;foreach(var g in glyphs){g.start=total;foreach(var p in g.strokes)for(int i=1;i<p.Length;i++)g.length+=Vector2.Distance(p[i-1],p[i]);total+=g.length+25;}
            const int w=520,h=340;var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var p=new Vector2((.33f+(x+.5f)/w*.31f)*1672,(1-(.31f+(y+.5f)/h*.36f))*941);
                Glyph glyph=null;float near=float.MaxValue;
                foreach(var g in glyphs){float dx=Mathf.Max(g.bounds.xMin-p.x,0,p.x-g.bounds.xMax),dy=Mathf.Max(g.bounds.yMin-p.y,0,p.y-g.bounds.yMax);float d=dx*dx+dy*dy;if(d<near){near=d;glyph=g;}}
                float best=float.MaxValue,along=0,offset=0;
                foreach(var path in glyph.strokes)for(int i=1;i<path.Length;i++){var a=path[i-1];var v=path[i]-a;float len=v.magnitude;float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);float d=(p-a-v*t).sqrMagnitude;if(d<best){best=d;along=offset+t*len;}offset+=len;}
                byte value=(byte)Mathf.Clamp(Mathf.RoundToInt((glyph.start+along)/total*249)+2,2,251);pixels[y*w+x]=new Color32(value,0,0,255);
            }
            const string pathName="Assets/Resources/GameConfig/LogoStrokeTiming.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(pathName);
            if(texture==null){texture=new Texture2D(w,h,TextureFormat.RGBA32,false,true);AssetDatabase.CreateAsset(texture,pathName);}
            texture.SetPixels32(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;EditorUtility.SetDirty(texture);
        }
    }
}

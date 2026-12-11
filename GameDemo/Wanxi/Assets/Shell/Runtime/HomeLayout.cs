using UnityEngine;
namespace Wanxi.Game {
    // Polygons use the supplied 1840 x 1035 painting, with a top-left origin.
    public static class HomeLayout {
        public const int LilyPaperIndex = 7;
        public sealed class Region {
            public readonly string id;public readonly float delay,duration;public readonly Vector2[] points;
            public Region(string id,float delay,float duration,params float[] xy){this.id=id;this.delay=delay;this.duration=duration;points=new Vector2[xy.Length/2];for(int i=0;i<points.Length;i++)points[i]=new Vector2(xy[i*2],xy[i*2+1]);}
            public bool Contains(Vector2 p){bool inside=false;for(int i=0,j=points.Length-1;i<points.Length;j=i++)if((points[i].y>p.y)!=(points[j].y>p.y)&&p.x<(points[j].x-points[i].x)*(p.y-points[i].y)/(points[j].y-points[i].y)+points[i].x)inside=!inside;return inside;}
        }
        // Same fast, slightly staggered .3-.48 second fades as the former opening.
        public static readonly Region[] Regions={
            new Region("notebook",0,.38f, 0,0,505,0,412,358,0,350),
            new Region("lin-photo",.05f,.48f, 498,23,708,64,640,353,423,308),
            new Region("pencil-case",.08f,.40f, 830,0,1490,0,1466,201,1020,265,911,198,836,127),
            new Region("headphones",.18f,.38f, 1490,0,1840,0,1840,493,1715,537,1558,480,1374,357,1377,224),
            new Region("sweet-top",.28f,.34f, 1158,318,1314,189,1377,253,1210,368),
            new Region("tablet",.20f,.36f, 0,410,544,320,661,703,15,820,0,790),
            new Region("stylus",.13f,.32f, 613,352,657,341,766,669,718,691),
            new Region("lily-paper",.14f,.44f, 324,649,696,731,601,1035,207,1035),
            new Region("xia-photo",.22f,.48f, 1253,325,1476,292,1530,594,1305,628),
            new Region("watch",.34f,.38f, 1225,535,1319,567,1142,1035,1042,1035),
            new Region("camera",.10f,.48f, 1248,643,1580,586,1648,690,1702,983,1371,1035,1261,896),
            new Region("sweet-right",.30f,.34f, 1714,534,1775,484,1840,518,1840,620),
            new Region("rabbit",.31f,.33f, 98,1025,15,989,61,862,32,819,77,742,107,662,91,606,162,423,230,416,259,461,210,554,314,485,360,485,371,511,302,586,248,636,274,690,255,739,255,871,234,893,216,870,165,998),
            new Region("fox",.25f,.40f, 1622,660,1630,588,1657,552,1693,587,1757,545,1792,569,1803,607,1840,649,1840,1035,1760,985,1728,909,1707,980,1630,992,1646,901,1657,813,1614,851,1604,827,1628,748)
        };
    }
}

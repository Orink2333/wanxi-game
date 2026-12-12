using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Use the pouch drawn on the team's original desk, without the adjacent sweets or headset.
    internal sealed class TitlePouch : RawImage {
        static readonly int[][] Outline = {
            new[] {78,0,646,0,623,102,617,124,608,141,594,151,579,158,385,202,246,231,217,236,192,232,171,221,150,196,131,166,116,137,100,103,95,84,93,53},
            new[] {87,13,107,19,100,38,74,77,50,106,34,125,27,126,14,116,10,107,13,95},
        };
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();
            var rect=rectTransform.rect;
            foreach(var ring in Outline){
                int first=mesh.currentVertCount;
                for(int i=0;i<ring.Length;i+=2){
                    float x=ring[i],y=ring[i+1];
                    mesh.AddVert(new Vector2(rect.xMin+rect.width*x/660,rect.yMax-rect.height*y/265),
                        color,new Vector2((830+x)/1840,1-y/1035));
                    int last=mesh.currentVertCount-1;
                    if(last>=first+2)mesh.AddTriangle(first,last-1,last);
                }
            }
        }
    }
}

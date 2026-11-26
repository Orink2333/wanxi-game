using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Flowers {
    // Geometry is reserved for the whitebox shop and articulated character proxies.
    // Every flower is a generated RGBA sprite, never a geometry replacement.
    public sealed class FlowerShape : MaskableGraphic {
        public Vector2[] points;
        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear(); if (points == null || points.Length < 3) return;
            var rect = rectTransform.rect;
            for (int i=0;i<points.Length;i++) {
                Vector2 p = new Vector2(rect.xMin + points[i].x*rect.width, rect.yMin + points[i].y*rect.height);
                vh.AddVert(p,color,Vector2.zero);
            }
            for(int i=1;i<points.Length-1;i++) vh.AddTriangle(0,i,i+1);
        }
    }

    public sealed class FlowerHotspot : MonoBehaviour {
        public string key;
        public int flower = -1;
        public System.Action action;
    }
}

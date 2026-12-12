using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.ComicTemplate {
    // Radial focus lines (集中线) drawn as thin wedges from outside the screen toward a clear
    // centre. Re-seeded every couple of frames so they flicker like hand-drawn lines.
    public sealed class ComicSpeedLines : MaskableGraphic {
        public int Count = 54;
        public float InnerRadius = 300;
        public float OuterRadius = 1400;
        public float Thickness = 10;
        public Vector2 Centre;
        int seed = 1;

        public void Reseed() { seed = Random.Range(1, 100000); SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
            var state = Random.state;
            Random.InitState(seed);
            var c = (Color32)color;
            for (int i = 0; i < Count; i++) {
                float a = (i + Random.Range(-.35f, .35f)) / Count * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var side = new Vector2(-dir.y, dir.x);
                float inner = InnerRadius * Random.Range(.85f, 1.35f);
                float half = Thickness * Random.Range(.35f, 1f);
                int v = vh.currentVertCount;
                vh.AddVert(Centre + dir * inner, c, Vector2.zero);
                vh.AddVert(Centre + dir * OuterRadius + side * half, c, Vector2.zero);
                vh.AddVert(Centre + dir * OuterRadius - side * half, c, Vector2.zero);
                vh.AddTriangle(v, v + 1, v + 2);
            }
            Random.state = state;
        }

        public static ComicSpeedLines Create(Transform parent) {
            var go = new GameObject("Speed lines", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = Vector2.zero;
            var lines = go.AddComponent<ComicSpeedLines>();
            lines.raycastTarget = false;
            lines.color = new Color(.12f, .1f, .1f, 0);
            return lines;
        }
    }
}

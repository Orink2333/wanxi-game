using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.ComicTemplate {
    // A UI quad with four free corners. The texture is mapped through ImageRect (page pixels),
    // not through the quad, so animating the corners reveals or hides the picture like a wipe
    // instead of stretching it, and UvShift slides the picture for parallax.
    public sealed class ComicQuad : MaskableGraphic {
        public readonly Vector2[] Corners = new Vector2[4];
        public Rect ImageRect = new Rect(-1, -1, 2, 2);
        public Vector2 UvShift;
        Texture texture;

        public Texture Texture {
            get => texture;
            set { if (texture == value) return; texture = value; SetMaterialDirty(); }
        }

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        public void Refresh() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
            var c = (Color32)color;
            var size = new Vector2(Mathf.Max(1, ImageRect.width), Mathf.Max(1, ImageRect.height));
            for (int i = 0; i < 4; i++) {
                var p = Corners[i];
                var uv = texture != null ? new Vector2((p.x - ImageRect.x + UvShift.x) / size.x, (p.y - ImageRect.y + UvShift.y) / size.y) : Vector2.zero;
                vh.AddVert(p, c, uv);
            }
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        public static ComicQuad Create(string name, Transform parent, Color color, Texture texture = null) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = Vector2.zero;
            var quad = go.AddComponent<ComicQuad>();
            quad.raycastTarget = false;
            quad.color = color;
            quad.Texture = texture;
            return quad;
        }
    }
}

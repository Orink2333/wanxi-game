using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    public sealed class LilyPaperSurface : MaskableGraphic {
        const float DeskScale = 1600f / 1840f;
        static readonly Vector2 TopLeft = new Vector2(338, 658);
        static readonly Vector2 RightEdge = new Vector2(345, 77);
        static readonly Vector2 DownEdge = new Vector2(-104, 328);
        static readonly Vector2[] Corners = {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
        };

        Texture source;
        Material paperMaterial;
        float progress;

        public override Texture mainTexture => source;

        public void Initialize(Texture deskPainting) {
            source = deskPainting;
            raycastTarget = false;
            paperMaterial = new Material(Resources.Load<Shader>("HomeLayout/LilyPaper"));
            paperMaterial.SetVector("_PaperOrigin", TopLeft);
            paperMaterial.SetVector("_PaperRight", RightEdge);
            paperMaterial.SetVector("_PaperDown", DownEdge);
            material = paperMaterial;
        }

        public void SetProgress(float value) {
            progress = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            if (source == null) return;

            float lift = Mathf.Sin(progress * Mathf.PI) * 32;
            foreach (var corner in Corners) {
                var pixel = TopLeft + corner.x * RightEdge + corner.y * DownEdge;
                var home = new Vector2(pixel.x - 920, 517.5f - pixel.y) * DeskScale;
                var focus = new Vector2((corner.x - .5f) * 570, (.5f - corner.y) * 552 + 12);
                var vertex = UIVertex.simpleVert;
                vertex.position = Vector2.Lerp(home, focus, progress) + Vector2.up * lift;
                vertex.uv0 = corner;
                vertex.color = color;
                mesh.AddVert(vertex);
            }
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }

        protected override void OnDestroy() {
            if (paperMaterial != null) Destroy(paperMaterial);
            base.OnDestroy();
        }
    }
}

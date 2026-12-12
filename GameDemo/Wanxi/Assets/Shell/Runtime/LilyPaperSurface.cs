using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    public sealed class LilyPaperSurface : MaskableGraphic {
        const float DeskScale = 1600f / 1840f;
        internal static readonly Vector2 HomeCenter = new Vector2(459 - 920, 517.5f - 865) * DeskScale;
        internal static readonly Vector2 HomeSize = new Vector2(455, 423) * DeskScale;
        static readonly Vector2[] Corners = {
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0)
        };

        Texture source;
        Material paperMaterial;
        float progress;

        public override Texture mainTexture => source;

        public void Initialize() {
            source = Resources.Load<Texture2D>("HomeObjects/lily-paper");
            raycastTarget = false;
            paperMaterial = new Material(Resources.Load<Shader>("HomeLayout/PaperEdge"));
            material = paperMaterial;
        }

        public void SetProgress(float value) {
            progress = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            if (source == null) return;

            var center = Vector2.Lerp(HomeCenter, new Vector2(0, 20), progress)
                + Vector2.up * (Mathf.Sin(progress * Mathf.PI) * 32);
            var size = Vector2.Lerp(HomeSize, new Vector2(628, 628 * source.height / source.width), progress);
            var rotation = Quaternion.Euler(0, 0, 13 * progress);
            foreach (var corner in Corners) {
                var vertex = UIVertex.simpleVert;
                vertex.position = (Vector3)center + rotation * (Vector3)((corner - Vector2.one * .5f) * size);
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

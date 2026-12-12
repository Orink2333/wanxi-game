using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Phone chat uses the supplied icons. The argument keeps the home portraits,
    // with the same speaker-coloured rings in both views.
    internal static class ChatAvatar {
        internal static readonly Color LinColour = GameArt.Hex("3E8A6C");
        internal static readonly Color XiaColour = GameArt.Hex("BE5650");

        // Square face crops in uv space (origin bottom-left), measured on the polaroid art.
        static readonly Rect LinFace = new Rect(.28f, .532f, .44f, .348f);
        static readonly Rect XiaFace = new Rect(.30f, .523f, .42f, .337f);

        static Sprite circle;

        internal static RectTransform Create(Transform parent, bool lin, Vector2 position, float size, bool phone = false) {
            var root = GameArt.Rect(lin ? "Lin avatar" : "Xia avatar", parent, position, Vector2.one * size);
            var ring = root.gameObject.AddComponent<Image>();
            ring.sprite = Circle();
            ring.color = lin ? LinColour : XiaColour;
            ring.raycastTarget = false;

            var hole = GameArt.Rect("Avatar mask", root, Vector2.zero, Vector2.one * (size - 5));
            var shape = hole.gameObject.AddComponent<Image>();
            shape.sprite = Circle();
            shape.raycastTarget = false;
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var face = GameArt.Rect("Face", hole, Vector2.zero, hole.sizeDelta).gameObject.AddComponent<RawImage>();
            if (phone) {
                face.texture = Resources.Load<Texture2D>(lin ? "ChatAvatars/Lin" : "ChatAvatars/Xia");
            } else {
                face.texture = Resources.Load<Texture2D>(lin ? "HomePhotos/black-photo" : "HomePhotos/red-photo");
                face.uvRect = lin ? LinFace : XiaFace;
            }
            face.raycastTarget = false;
            if (face.texture == null) face.color = GameArt.Hex("F3E4D6");
            return root;
        }

        // Anti-aliased white disc, built once and shared by every avatar.
        static Sprite Circle() {
            if (circle != null) return circle;
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) {
                name = "Chat avatar circle", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[n * n];
            float radius = n * .5f - 1;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n * .5f, n * .5f));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius - d + .5f) * 255);
                    pixels[y * n + x] = new Color32(255, 255, 255, a);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            circle = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
            return circle;
        }
    }
}

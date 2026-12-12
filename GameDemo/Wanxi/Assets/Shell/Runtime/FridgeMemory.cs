using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal sealed class FridgeMemory : MonoBehaviour {
        const float ArtWidth = 1672f, ArtHeight = 941f;
        static readonly Rect[][] Main = {
            new[] { new Rect(266, 48, 159, 346), new Rect(452, 83, 170, 163) },
            new[] { new Rect(855, 82, 210, 211) },
            new[] { new Rect(361, 486, 323, 381) }
        };
        static readonly Rect[][] Companions = {
            new[] { new Rect(401, 366, 90, 98), new Rect(487, 307, 103, 122) },
            new[] { new Rect(1137, 498, 178, 165) },
            new[] { new Rect(1021, 711, 82, 93), new Rect(1107, 684, 101, 110) }
        };
        static readonly Vector2[] Tray = { new Vector2(-224, -295), new Vector2(0, -295), new Vector2(224, -295) };
        static readonly Rect FixedNote = new Rect(955, 380, 171, 172);

        RawImage board;
        Texture2D painting;
        Material cutout, dotted;
        RectTransform content;
        bool[] attached;
        Func<bool> canDrag, paused;
        Action onPlaced, onComplete;
        RectTransform guide;
        FridgeDrag current;
        bool placing, overTarget;
        internal bool IsPlaced(int index) => attached[index];

        internal void Build(RawImage image, bool[] placed, Func<bool> canDrag, Func<bool> paused,
            Action onPlaced, Action onComplete) {
            board = image;
            attached = placed;
            this.canDrag = canDrag;
            this.paused = paused;
            this.onPlaced = onPlaced;
            this.onComplete = onComplete;
            painting = Resources.Load<Texture2D>("ComicPreview/17");
            cutout = new Material(Resources.Load<Shader>("ComicPreview/FridgePiece"));
            dotted = new Material(cutout);
            dotted.SetFloat("_Outline", 1f);
            content = GameArt.Rect("Fridge objects", transform, Vector2.zero, Vector2.zero);
            DrawPiece(FixedNote, content, BoardPoint(FixedNote.center), 1f);

            for (int i = 0; i < attached.Length; i++) {
                if (attached[i]) DrawAttached(i);
                else BuildTrayPiece(i);
            }
        }

        void BuildTrayPiece(int index) {
            const float scale = .32f;
            var bounds = BoundsOf(Main[index]);
            var item = GameArt.Rect("Fridge drag " + index, content, Tray[index], bounds.size * BoardScale * scale + Vector2.one * 20);
            item.gameObject.AddComponent<Image>().color = Color.clear;
            var drag = item.gameObject.AddComponent<FridgeDrag>();
            drag.Memory = this;
            drag.Index = index;
            drag.Root = item;
            drag.Origin = Tray[index];
            foreach (var piece in Main[index])
                DrawPiece(piece, item, Offsets(piece.center - bounds.center) * scale, scale);
        }

        void DrawAttached(int index) {
            foreach (var piece in Main[index])
                DrawPiece(piece, content, BoardPoint(piece.center), 1f);
            foreach (var piece in Companions[index])
                DrawPiece(piece, content, BoardPoint(piece.center), 1f);
        }

        float BoardScale => board.rectTransform.sizeDelta.x / ArtWidth;
        Vector2 BoardPoint(Vector2 p) => content.InverseTransformPoint(board.rectTransform.TransformPoint(
            Offsets(p - new Vector2(ArtWidth * .5f, ArtHeight * .5f))));
        Vector2 Offsets(Vector2 p) => new Vector2(p.x, -p.y) * BoardScale;

        static Rect BoundsOf(Rect[] parts) {
            var bounds = parts[0];
            foreach (var part in parts) {
                bounds.min = Vector2.Min(bounds.min, part.min);
                bounds.max = Vector2.Max(bounds.max, part.max);
            }
            return bounds;
        }

        RawImage DrawPiece(Rect crop, Transform parent, Vector2 position, float scale) {
            var art = GameArt.Rect("Original fridge art", parent, position, crop.size * BoardScale * scale)
                .gameObject.AddComponent<RawImage>();
            art.texture = painting;
            art.uvRect = new Rect(crop.x / ArtWidth, 1 - crop.yMax / ArtHeight,
                crop.width / ArtWidth, crop.height / ArtHeight);
            art.material = cutout;
            art.raycastTarget = false;
            return art;
        }

        internal bool ReadyForDrag => !placing && current == null && canDrag();

        internal void Begin(FridgeDrag item, PointerEventData e) {
            if (!ReadyForDrag || attached[item.Index]) return;
            current = item;
            item.Root.SetAsLastSibling();
            item.Root.localScale = Vector3.one * 1.23f;
            var bounds = BoundsOf(Main[item.Index]);
            guide = GameArt.Rect("Dotted placement guide", content, BoardPoint(bounds.center),
                bounds.size * BoardScale);
            guide.SetSiblingIndex(item.Root.GetSiblingIndex());
            item.Root.SetAsLastSibling();
            foreach (var piece in Main[item.Index]) {
                var outline = DrawPiece(piece, guide, Offsets(piece.center - bounds.center), 1f);
                outline.material = dotted;
                outline.color = GameArt.Hex("A18B81");
            }
            Drag(item, e);
        }

        internal void Drag(FridgeDrag item, PointerEventData e) {
            if (current != item || paused()) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, e.position, e.pressEventCamera, out var point)) return;
            item.Root.anchoredPosition = point;
            var delta = point - guide.anchoredPosition;
            var area = guide.sizeDelta;
            bool inside = Mathf.Abs(delta.x) <= Mathf.Max(46, area.x * .5f) &&
                          Mathf.Abs(delta.y) <= Mathf.Max(46, area.y * .5f);
            if (inside != overTarget) {
                overTarget = inside;
                var ink = inside ? GameArt.Hex("9B5C53") : GameArt.Hex("A18B81");
                foreach (var dash in guide.GetComponentsInChildren<RawImage>()) dash.color = ink;
            }
        }

        internal void End(FridgeDrag item, PointerEventData e) {
            if (current != item) return;
            Drag(item, e);
            if (!overTarget || !canDrag()) { CancelDrag(); return; }

            attached[item.Index] = true;
            placing = true;
            RemoveGuide();
            current = null;
            StartCoroutine(Settle(item));
        }

        IEnumerator Settle(FridgeDrag item) {
            int index = item.Index;
            var target = BoardPoint(BoundsOf(Main[index]).center);
            var start = item.Root.anchoredPosition;
            var scale = item.Root.localScale;
            float duration = GameSettings.Duration(.29f);
            float elapsed = 0;
            while (elapsed < duration) {
                yield return null;
                if (paused()) continue;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
                item.Root.anchoredPosition = Vector2.Lerp(start, target, t);
                item.Root.localScale = Vector3.Lerp(scale, Vector3.one / .32f, t);
            }
            item.Root.anchoredPosition = target;
            item.Root.localScale = Vector3.one / .32f;
            onPlaced();

            var companions = GameArt.Rect("New fridge objects", content, Vector2.zero, Vector2.zero);
            var opacity = companions.gameObject.AddComponent<CanvasGroup>();
            opacity.alpha = 0;
            foreach (var piece in Companions[index])
                DrawPiece(piece, companions, BoardPoint(piece.center), 1f);
            float hold = GameSettings.Duration(.36f);
            elapsed = 0;
            while (elapsed < hold || paused()) {
                yield return null;
                if (paused()) continue;
                elapsed += Time.unscaledDeltaTime;
                opacity.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / hold));
            }
            opacity.alpha = 1;
            onComplete();
        }

        internal void CancelDrag() {
            if (current == null) return;
            current.Root.anchoredPosition = current.Origin;
            current.Root.localScale = Vector3.one;
            current = null;
            RemoveGuide();
        }

        void RemoveGuide() {
            if (guide != null) { guide.gameObject.SetActive(false); Destroy(guide.gameObject); }
            guide = null;
            overTarget = false;
        }

        internal Vector2 TargetScreen(int index) =>
            RectTransformUtility.WorldToScreenPoint(null, content.TransformPoint(BoardPoint(BoundsOf(Main[index]).center)));

        void OnDestroy() { if (cutout != null) Destroy(cutout); if (dotted != null) Destroy(dotted); }
    }

    internal sealed class FridgeDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler {
        internal FridgeMemory Memory;
        internal int Index;
        internal RectTransform Root;
        internal Vector2 Origin;

        public void OnBeginDrag(PointerEventData e) => Memory.Begin(this, e);
        public void OnDrag(PointerEventData e) => Memory.Drag(this, e);
        public void OnEndDrag(PointerEventData e) => Memory.End(this, e);
    }
}

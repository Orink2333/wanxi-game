using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal sealed class BoxTapeGesture : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
        static readonly Vector2 Start = new Vector2(.217f, .948f);
        static readonly Vector2 Finish = new Vector2(.716f, .194f);
        static readonly Vector2 Axis = Finish - Start;
        Material ink;
        RectTransform area;
        Func<bool> canDrag;
        Action opened;
        int? pointer;
        float progress;
        bool reverse;

        internal void Build(RawImage image, bool complete, Func<bool> enabled, Action onOpen) {
            area = image.rectTransform;
            canDrag = enabled;
            opened = onOpen;
            progress = complete ? 1f : 0f;
            ink = new Material(Resources.Load<Shader>("ComicPreview/BoxTape"));
            ink.SetFloat("_Progress", progress);
            image.material = ink;
            image.raycastTarget = true;
        }

        bool Read(PointerEventData e, out float along) {
            along = 0;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local))
                return false;
            var point = (local - area.rect.min) / area.rect.size;
            along = Vector2.Dot(point - Start, Axis) / Axis.sqrMagnitude;
            return ((point - Start) - Axis * along).sqrMagnitude < .07f * .07f;
        }

        public void OnPointerDown(PointerEventData e) {
            if (pointer != null || progress >= 1 || e.button != PointerEventData.InputButton.Left ||
                !canDrag() || !Read(e, out float along)) return;
            if (progress <= 0) {
                if (along > .16f && along < .84f) return;
                reverse = along >= .84f;
                ink.SetFloat("_Reverse", reverse ? 1f : 0f);
            }
            if (Mathf.Abs((reverse ? 1f - along : along) - progress) <= .16f) {
                pointer = e.pointerId;
                e.useDragThreshold = false;
            }
        }

        public void OnDrag(PointerEventData e) {
            if (pointer != e.pointerId || !canDrag() || !Read(e, out float along)) return;
            float travel = reverse ? 1f - along : along;
            if (travel > progress + .28f) return;
            if (progress == 0 && travel > 0) GameSfx.Play("parcel_tape", .24f);
            progress = Mathf.Max(progress, Mathf.Clamp01(travel));
            ink.SetFloat("_Progress", progress);
            if (progress < .93f) return;
            pointer = null;
            progress = 1f;
            ink.SetFloat("_Progress", 1f);
            opened();
        }

        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) pointer = null; }
        void OnDisable() => pointer = null;
        void OnDestroy() { if (ink != null) Destroy(ink); }
    }
}

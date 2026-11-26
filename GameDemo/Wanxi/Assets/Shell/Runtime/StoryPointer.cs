using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Wanxi.Game {
    public sealed class StoryPointer:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler {
        public Action<PointerEventData> down,drag,up;
        public Action<bool> hover;
        public void OnPointerDown(PointerEventData e){down?.Invoke(e);}
        public void OnDrag(PointerEventData e){drag?.Invoke(e);}
        public void OnPointerUp(PointerEventData e){up?.Invoke(e);}
        public void OnPointerEnter(PointerEventData e){hover?.Invoke(true);}
        public void OnPointerExit(PointerEventData e){hover?.Invoke(false);}
    }
    public sealed class StoryWheelSurface:MonoBehaviour,IScrollHandler {
        public StoryboardChapter chapter;
        public void OnScroll(PointerEventData e){chapter.Wheel(e.scrollDelta.y);}
    }
}

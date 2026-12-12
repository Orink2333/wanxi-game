using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Wanxi.Game {
    // Save only one deliberate forward notch near the end of the current
    // motion. Reversing direction, interacting or leaving the page discards it.
    internal struct PageImpulse {
        float expires;
        public void Offer(float delta,float progress,float target,bool allowed){
            if(delta>0||!allowed){expires=0;return;}
            if(delta<=-.45f&&target>=.999f&&progress>=.88f)expires=Time.unscaledTime+.48f;
        }
        public bool Take(bool available,bool ready){
            if(!available||Time.unscaledTime>=expires){expires=0;return false;}
            if(!ready)return false;
            expires=0;
            return true;
        }
    }
    public sealed class StoryPointer:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler {
        public Action<PointerEventData> down,drag,up;
        public Action<bool> hover;
        public void OnPointerDown(PointerEventData e){down?.Invoke(e);}
        public void OnDrag(PointerEventData e){drag?.Invoke(e);}
        public void OnPointerUp(PointerEventData e){up?.Invoke(e);}
        public void OnPointerEnter(PointerEventData e){hover?.Invoke(true);}
        public void OnPointerExit(PointerEventData e){hover?.Invoke(false);}
    }
    public sealed class StoryWheelSurface:MonoBehaviour,IScrollHandler,IPointerClickHandler {
        public StoryboardChapter chapter;
        public void OnScroll(PointerEventData e){chapter.Wheel(e.scrollDelta.y);}
        public void OnPointerClick(PointerEventData e){
            if(e.button==PointerEventData.InputButton.Left&&!e.dragging&&e.pointerPressRaycast.gameObject==gameObject)
                chapter.Wheel(-2);
        }
    }
}

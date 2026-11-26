using UnityEngine;
using UnityScreenNavigator.Runtime.Core.Shared;
namespace Wanxi.Game {
    public sealed class NotebookTransitionAnimation:TransitionAnimationObject {
        [SerializeField] bool opening;NotebookMotion notebook;CanvasGroup opacity;
        public override float Duration=>GameSettings.Duration(.88f);
        public static NotebookTransitionAnimation Create(bool enter){var a=CreateInstance<NotebookTransitionAnimation>();a.opening=enter;return a;}
        public override void Setup(){notebook=RectTransform.GetComponent<NotebookMotion>();opacity=RectTransform.GetComponent<CanvasGroup>();if(opacity==null)opacity=RectTransform.gameObject.AddComponent<CanvasGroup>();}
        public override void SetTime(float time){float progress=Mathf.Clamp01(time/Duration);float p=opening?progress:1-progress;notebook.SetOpenProgress(Mathf.SmoothStep(0,1,p));opacity.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.15f,p));RectTransform.localScale=Vector3.one*Mathf.Lerp(.96f,1,Mathf.SmoothStep(0,1,p));}
    }
}

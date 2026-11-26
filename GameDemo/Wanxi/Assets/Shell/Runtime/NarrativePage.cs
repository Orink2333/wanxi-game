using System.Collections;
using UnityEngine;
using UnityScreenNavigator.Runtime.Core.Page;
using UnityScreenNavigator.Runtime.Core.Shared;
namespace Wanxi.Game {
    public sealed class NarrativePage:Page {
        public string kind;
        public override IEnumerator Initialize() {
            GameShell.Instance.BuildPage(this);
            float duration=GameSettings.Duration(kind=="settings"?.16f:.55f);
            AnimationContainer.PushEnterAnimations.Add(Transition(SimpleTransitionAnimationObject.CreateInstance(duration:duration,beforeAlpha:0,beforeScale:kind=="settings"?Vector3.one:Vector3.one*.975f,afterAlpha:1)));
            AnimationContainer.PushExitAnimations.Add(Transition(SimpleTransitionAnimationObject.CreateInstance(duration:duration,afterAlpha:0,afterScale:Vector3.one*1.02f)));
            AnimationContainer.PopEnterAnimations.Add(Transition(SimpleTransitionAnimationObject.CreateInstance(duration:duration,beforeAlpha:0,beforeScale:Vector3.one*1.02f)));
            AnimationContainer.PopExitAnimations.Add(Transition(SimpleTransitionAnimationObject.CreateInstance(duration:duration,afterAlpha:0,afterScale:kind=="settings"?Vector3.one:Vector3.one*.975f)));
            RefreshMotion();
            yield break;
        }
        static PageTransitionAnimationContainer.TransitionAnimation Transition(TransitionAnimationObject animation)=>new PageTransitionAnimationContainer.TransitionAnimation{AssetType=AnimationAssetType.ScriptableObject,AnimationObject=animation};
        public override void DidPushEnter(){GameShell.Instance.PageEntered(kind);}
        public override void DidPopEnter(){GameShell.Instance.PageEntered(kind);}
        public void RefreshMotion(){
            bool seamless=kind=="settings"||GameShell.Instance.SettingsTransition;
            var lists=new[]{AnimationContainer.PushEnterAnimations,AnimationContainer.PushExitAnimations,AnimationContainer.PopEnterAnimations,AnimationContainer.PopExitAnimations};
            for(int i=0;i<lists.Length;i++)foreach(var entry in lists[i])if(entry.AnimationObject is SimpleTransitionAnimationObject animation)
                animation.SetParams(duration:seamless?0:GameSettings.Duration(.55f),beforeScale:seamless?Vector3.one:i==0?Vector3.one*.975f:i==2?Vector3.one*1.02f:Vector3.one,afterScale:seamless?Vector3.one:i==1?Vector3.one*1.02f:i==3?Vector3.one*.975f:Vector3.one,beforeAlpha:seamless?1:(i==0||i==2?0:1),afterAlpha:seamless?1:(i==1||i==3?0:1));
        }
    }
}

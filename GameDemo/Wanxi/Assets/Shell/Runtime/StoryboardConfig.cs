using UnityEngine;
namespace Wanxi.Game {
    [CreateAssetMenu(menuName="Wanxi/Storyboard chapter")]
    public sealed class StoryboardConfig:ScriptableObject {
        [Tooltip("Set by the previous chapter's explicit affection event; locked on entering this chapter.")]
        public bool previousAffection;
        public float transitionSeconds=.85f;
        public float quietBeatSeconds=1.4f;
    }
}

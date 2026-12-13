using UnityEngine;

namespace Wanxi.ComicTemplate {
    // What a chapter and its tests need from anything that plays a full-screen comic sequence:
    // the page template (ComicCutscenePlayer) and the hand-directed reels (Wanxi.Game.ComicReel).
    public interface IComicSequence {
        bool Auto { get; set; }
        float Speed { get; set; }
        bool IsFinished { get; }
        bool WaitingForInput { get; }
        GameObject gameObject { get; }
    }
}

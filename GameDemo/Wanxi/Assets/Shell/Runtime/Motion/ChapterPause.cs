using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wanxi.Game {
    // Shared pause for chapter interactions. Most chapter motion runs on unscaled time,
    // so Time.timeScale alone does not stop it: components wait with ChapterPause.Wait /
    // ChapterPause.Delta and listen to Changed (e.g. to pause a VideoPlayer).
    public static class ChapterPause {
        static int depth;
        static float savedScale = 1;

        public static bool IsPaused => depth > 0;
        public static event Action<bool> Changed;

        public static float Delta => IsPaused ? 0 : Time.unscaledDeltaTime;

        public static void Enter() {
            if (depth++ > 0) return;
            savedScale = Time.timeScale > 0 ? Time.timeScale : 1;
            Time.timeScale = 0;
            Raise(true);
        }

        public static void Exit() {
            if (depth == 0) return;
            if (--depth > 0) return;
            Time.timeScale = savedScale;
            Raise(false);
        }

        // Realtime wait that stands still while the settings book is open.
        public static IEnumerator Wait(float seconds) {
            float waited = 0;
            while (waited < seconds) {
                yield return null;
                waited += Delta;
            }
        }

        static void Raise(bool paused) {
            var handlers = Changed;
            if (handlers == null) return;
            foreach (Action<bool> handler in handlers.GetInvocationList()) {
                // Skip listeners whose component was destroyed with the previous scene.
                if (handler.Target is UnityEngine.Object o && o == null) { Changed -= handler; continue; }
                try { handler(paused); } catch (Exception e) { Debug.LogException(e); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Install() {
            depth = 0;
            Changed = null;
            SceneManager.sceneLoaded -= Reset;
            SceneManager.sceneLoaded += Reset;
        }

        static void Reset(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            if (depth > 0) Time.timeScale = savedScale;
            depth = 0;
        }
    }
}

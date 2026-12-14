using System.Collections.Generic;
using UnityEngine;

namespace Wanxi.Game {
    internal sealed class GameSfx : MonoBehaviour {
        static GameSfx instance;
        static readonly bool trace = System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-wanxi-six-test");
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastCue = new Dictionary<string, float>();
        AudioSource oneShots;
        AudioSource pencil;
        float drawingUntil = float.NegativeInfinity;

        static GameSfx GetOrCreate() {
            if (instance != null) return instance;
            var root = new GameObject("Demo sound effects");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<GameSfx>();
            instance.oneShots = instance.CreateSource();
            instance.pencil = instance.CreateSource();
            instance.pencil.loop = true;
            instance.pencil.volume = 0;
            return instance;
        }

        AudioSource CreateSource() {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        AudioClip FindClip(string key) {
            if (!clips.TryGetValue(key, out var clip)) {
                clip = Resources.Load<AudioClip>("Sounds/Selected/" + key);
                clips[key] = clip;
                if (clip == null) Debug.LogWarning("Missing sound effect: " + key);
            }
            if (trace && clip != null) Debug.Log("WANXI_SFX " + key);
            return clip;
        }

        public static void Play(string key, float gain, float minimumInterval = 0) {
            if (GameSettings.Testing || GameSettings.Data.effects <= 0) return;
            var sfx = GetOrCreate();
            float now = Time.unscaledTime;
            if (sfx.lastCue.TryGetValue(key, out float previous) && now - previous < minimumInterval) return;
            var clip = sfx.FindClip(key);
            if (clip == null) return;
            sfx.lastCue[key] = now;
            sfx.oneShots.PlayOneShot(clip, gain * GameSettings.Data.effects);
        }

        public static void PageTurn(bool forward) {
            Play(forward ? "story_page_turn" : "story_page_back", .26f);
        }

        public static void DrawingMotion() {
            if (GameSettings.Testing) return;
            GetOrCreate().drawingUntil = Time.unscaledTime + .14f;
        }

        public static void EndDrawing() {
            if (instance != null) instance.drawingUntil = float.NegativeInfinity;
        }

        // A bed follows its shot, including pauses and early exits.
        public static void Bed(MonoBehaviour owner, string key, float gain, System.Func<bool> active, bool loop = true) {
            if (GameSettings.Testing) return;
            var sfx = GetOrCreate();
            var clip = sfx.FindClip(key);
            if (clip != null) sfx.StartCoroutine(sfx.RunBed(owner, clip, gain, active, loop));
        }

        System.Collections.IEnumerator RunBed(MonoBehaviour owner, AudioClip clip, float gain, System.Func<bool> active, bool loop) {
            var source = CreateSource();
            source.clip = clip;
            source.volume = 0;
            source.loop = loop;
            source.Play();
            bool paused = false;
            while (owner != null && owner.isActiveAndEnabled && active()) {
                if (paused != ChapterPause.IsPaused) {
                    paused = ChapterPause.IsPaused;
                    if (paused) source.Pause(); else source.UnPause();
                }
                if (!paused && !source.isPlaying) break;
                source.volume = Mathf.MoveTowards(source.volume, gain * GameSettings.Data.effects, Time.unscaledDeltaTime * 1.5f);
                yield return null;
            }
            while (source.volume > 0 && source.isPlaying) {
                source.volume = Mathf.MoveTowards(source.volume, 0, Time.unscaledDeltaTime);
                yield return null;
            }
            Destroy(source);
        }

        void Update() {
            bool drawing = Time.unscaledTime < drawingUntil && !ChapterPause.IsPaused;
            float target = drawing ? .24f * GameSettings.Data.effects : 0;
            if (target > 0 && !pencil.isPlaying) {
                pencil.clip = FindClip("drawing_loop");
                if (pencil.clip != null) pencil.Play();
            }
            float fade = target > pencil.volume ? .09f : .22f;
            pencil.volume = Mathf.MoveTowards(pencil.volume, target, .24f * Time.unscaledDeltaTime / fade);
            if (target == 0 && pencil.volume == 0 && pencil.isPlaying) pencil.Stop();
        }
    }
}

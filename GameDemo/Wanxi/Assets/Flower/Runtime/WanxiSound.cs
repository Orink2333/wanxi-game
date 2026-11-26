using UnityEngine;

namespace Wanxi.Demo
{
    // Team-supplied score plus the existing original procedural interaction sounds.
    public sealed class WanxiSound : MonoBehaviour
    {
        AudioSource foley;
        WanxiMusic music;
        public bool Enabled { get; private set; }
        public float MusicVolume = .65f, EffectsVolume = .75f;

        public void Initialize(bool enabled)
        {
            foley = gameObject.AddComponent<AudioSource>();
            foley.playOnAwake=false;music=WanxiMusic.Acquire();
            SetEnabled(enabled);
        }

        public void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            PlayerPrefs.SetInt("wanxi.demo.sound", enabled ? 1 : 0);
        }

        public void Mood(string page, string weight)
        {
            // Retain chapter call sites while the supplied composition plays without extra layers.
        }

        public void Nearness(float value)
        {
        }

        void Update()
        {
            if(music!=null)music.SetLevel(MusicVolume,Enabled);
        }

        public void Paper(bool tear = false)
        {
            if (!Enabled) return;
            const int rate = 24000;
            int count = tear ? 9000 : 2600;
            var samples = new float[count];
            uint seed = 173;
            float previous = 0;
            for (int i = 0; i < count; i++)
            {
                seed = seed * 1664525 + 1013904223;
                float noise = ((seed >> 8) / 16777216f * 2 - 1);
                float envelope = Mathf.Sin(Mathf.PI * i / count) * Mathf.Exp(-4f * i / count);
                samples[i] = (noise - previous * .65f) * envelope * (tear ? .20f : .11f);
                previous = noise;
            }
            var clip = AudioClip.Create("paper", count, 1, rate, false);
            clip.SetData(samples, 0); foley.PlayOneShot(clip, EffectsVolume);
            Destroy(clip, 2f);
        }

    }
}

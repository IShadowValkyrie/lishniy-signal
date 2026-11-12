using Signal.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Signal.Audio
{
    public sealed class StationAudio : MonoBehaviour
    {
        private AudioSource ambience;
        private AudioSource effects;
        private AudioSource receiver, wind;
        private readonly List<AudioClip> ownedClips = new List<AudioClip>();
        private float windTarget, interferenceTarget, windLevel, interferenceLevel;
        private AudioClip click, confirm, power, retune;
        private UserPreferences preferences;
        private float receiverLevel;
        private bool tuningNoise;
        public bool TuningNoise => tuningNoise;

        public void Initialize(UserPreferences userPreferences)
        {
            preferences = userPreferences;
            ambience = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            receiver = gameObject.AddComponent<AudioSource>();
            wind = gameObject.AddComponent<AudioSource>();
            ambience.loop = receiver.loop = wind.loop = true;
            ambience.playOnAwake = receiver.playOnAwake = effects.playOnAwake = wind.playOnAwake = false;
            ambience.clip = Own(CreateAmbience()); receiver.clip = Own(CreateRadio()); wind.clip = Own(CreateWind());
            click = Own(Tone("Relay", .065f, 800, .16f));
            confirm = Own(Tone("Confirm", .23f, 370, .11f));
            power = Own(Tone("Power", .6f, 110, .13f));
            retune = Own(Tone("Band relay", .13f, 145, .18f));
            ambience.Play(); receiver.Play(); wind.Play();
        }

        private void Update()
        {
            if (preferences == null) return;
            var app = StationDirector.Instance;
            float pause = app != null && app.IsPaused ? .3f : 1f;
            if (app == null || !app.IsPaused)
            {
                windLevel = Mathf.MoveTowards(windLevel, windTarget, Time.unscaledDeltaTime * .65f);
                interferenceLevel = Mathf.MoveTowards(interferenceLevel, interferenceTarget, Time.unscaledDeltaTime * 2);
            }
            wind.volume = preferences.Volume * windLevel * .22f * pause;
            ambience.volume = preferences.Volume * .4f * pause;
            receiver.volume = preferences.Volume * Mathf.Max(receiverLevel*(tuningNoise?2.2f:1), interferenceLevel * .18f) * pause;
            effects.volume = preferences.Volume;
        }

        private void OnDestroy()
        {
            foreach (var clip in ownedClips) if (clip != null) Destroy(clip);
            ownedClips.Clear();
        }
        private AudioClip Own(AudioClip clip) { ownedClips.Add(clip); return clip; }
        public void SetNarrativeMix(float weather, float interference)
        {
            windTarget = Mathf.Clamp01(weather); interferenceTarget = Mathf.Clamp01(interference);
        }

        public void SetTuningNoise(bool enabled) { tuningNoise=enabled; }
        public void SetReceiver(bool enabled) { receiverLevel = enabled ? .055f : 0; }
        public void PlayClick() { effects.PlayOneShot(click); }
        public void PlayRetune() { effects.PlayOneShot(retune); }
        public void PlayConfirm() { effects.PlayOneShot(confirm); }
        public void PlayPower() { effects.PlayOneShot(power); }

        private static AudioClip Tone(string name, float seconds, float frequency, float volume)
        {
            const int rate = 22050; var data = new float[(int)(rate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Exp(-t * 15) * Mathf.Min(1, t * 150);
                data[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * envelope * volume;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        private static AudioClip CreateAmbience()
        {
            const int rate = 22050; const int seconds = 8;
            var random = new System.Random(410); var data = new float[rate * seconds]; float filter = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                filter = filter * .994f + ((float)random.NextDouble() * 2 - 1) * .006f;
                data[i] = Mathf.Sin(2 * Mathf.PI * 50 * t) * .026f + Mathf.Sin(2 * Mathf.PI * 100 * t) * .01f + filter * .5f;
            }
            var clip = AudioClip.Create("Station ventilation", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        private static AudioClip CreateWind()
        {
            const int rate = 22050, length = rate * 6;
            var data = new float[length]; var random = new System.Random(107); float low = 0, slow = 0;
            for (int i = 0; i < length; i++)
            {
                float noise = (float)random.NextDouble() * 2 - 1;
                low = low * .92f + noise * .08f; slow = slow * .998f + noise * .002f;
                float envelope = .65f + .35f * Mathf.Sin(i / (float)length * Mathf.PI * 4);
                float seam = Mathf.Min(1, Mathf.Min(i, length - 1 - i) / 1000f);
                data[i] = (low * 1.3f + slow * 3) * envelope * seam;
            }
            var clip = AudioClip.Create("Wind outside station", length, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        private static AudioClip CreateRadio()
        {
            const int rate = 22050; var data = new float[rate * 4]; var random = new System.Random(701); float previous = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float next = (float)random.NextDouble() * 2 - 1;
                data[i] = (next - previous) * .2f; previous = next;
            }
            var clip = AudioClip.Create("Receiver static", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
    }
}

using Signal.Core;
using UnityEngine;

namespace Signal.Audio
{
    public sealed class StationAudio : MonoBehaviour
    {
        private AudioSource ambience;
        private AudioSource effects;
        private AudioSource receiver;
        private AudioClip click, confirm, power;
        private UserPreferences preferences;
        private float receiverLevel;

        public void Initialize(UserPreferences userPreferences)
        {
            preferences = userPreferences;
            ambience = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            receiver = gameObject.AddComponent<AudioSource>();
            ambience.loop = receiver.loop = true;
            ambience.playOnAwake = receiver.playOnAwake = effects.playOnAwake = false;
            ambience.clip = CreateAmbience(); receiver.clip = CreateRadio();
            click = Tone("Relay", .065f, 800, .16f);
            confirm = Tone("Confirm", .23f, 370, .11f);
            power = Tone("Power", .6f, 110, .13f);
            ambience.Play(); receiver.Play();
        }

        private void Update()
        {
            if (preferences == null) return;
            var app = StationDirector.Instance;
            float pause = app != null && app.IsPaused ? .3f : 1f;
            ambience.volume = preferences.Volume * .4f * pause;
            receiver.volume = preferences.Volume * receiverLevel * pause;
            effects.volume = preferences.Volume;
        }

        private void OnDestroy()
        {
            // These clips are created at runtime; imported audio assets are never owned here.
            if (ambience != null && ambience.clip != null) Destroy(ambience.clip);
            if (receiver != null && receiver.clip != null) Destroy(receiver.clip);
            if (click != null) Destroy(click);
            if (confirm != null) Destroy(confirm);
            if (power != null) Destroy(power);
        }

        public void SetReceiver(bool enabled) { receiverLevel = enabled ? .055f : 0; }
        public void PlayClick() { effects.PlayOneShot(click); }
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

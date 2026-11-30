using UnityEngine;

namespace Signal.Core
{
    public sealed class UserPreferences
    {
        private bool dirty;
        private bool? pendingFullscreen;
        private float nextDisplayPoll;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        private LinuxWindowFullscreen linuxWindow;
#endif
        public float Volume { get; private set; }
        public float Sensitivity { get; private set; }
        public bool ReducedMotion { get; private set; }
        public bool ManualDialogue { get; private set; }
        public bool Fullscreen { get; private set; }
        public GameLanguage Language { get; private set; }

        public UserPreferences()
        {
            Language=PlayerPrefs.GetInt("signal.language",0)==1?GameLanguage.English:GameLanguage.Russian;
            Localization.SetLanguage(Language);
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat("signal.volume", .65f));
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("signal.sensitivity", .8f), .2f, 2f);
            ReducedMotion = PlayerPrefs.GetInt("signal.reducedMotion", 0) == 1;
            ManualDialogue = PlayerPrefs.GetInt("signal.manualDialogue", 0) == 1;
            Fullscreen = Screen.fullScreen;
            pendingFullscreen = PlayerPrefs.GetInt("signal.fullscreen", 1) == 1;
        }

        public void SetLanguage(GameLanguage language)
        {
            Language=language==GameLanguage.English?GameLanguage.English:GameLanguage.Russian;
            Save();Flush();Localization.SetLanguage(Language);
        }
        public void SetVolume(float value) { Volume = Mathf.Clamp01(value); Save(); }
        public void SetSensitivity(float value) { Sensitivity = Mathf.Clamp(value, .2f, 2f); Save(); }
        public void SetReducedMotion(bool value) { ReducedMotion = value; Save(); }
        public void SetManualDialogue(bool value) { ManualDialogue = value; Save(); Flush(); }
        public void SetFullscreen(bool value)
        {
            if (Application.isEditor) return;
            pendingFullscreen = value;
            PollDisplay();
        }

        public void ApplyDisplay()
        {
            if (Application.isEditor) return;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            linuxWindow = LinuxWindowFullscreen.Open();
#endif
            PollDisplay();
        }

        public void UpdateDisplay()
        {
            if (Application.isEditor || Time.unscaledTime < nextDisplayPoll) return;
            PollDisplay();
        }

        private void PollDisplay()
        {
            nextDisplayPoll = Time.unscaledTime + .2f;
            bool actual = Screen.fullScreen;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            if (linuxWindow != null && !linuxWindow.TryRead(out actual)) return;
#endif
            if (Fullscreen != actual)
            {
                Fullscreen = actual;
                Save();
            }

            if (!pendingFullscreen.HasValue) return;
            bool requested = pendingFullscreen.Value;
            pendingFullscreen = null;
            if (actual == requested) return;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            if (linuxWindow != null)
            {
                linuxWindow.Set(requested);
                return;
            }
#endif
            Screen.fullScreenMode = requested ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        public void CloseDisplay()
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            linuxWindow?.Dispose();
            linuxWindow = null;
#endif
        }

        public void Flush()
        {
            if(!dirty)return;
            PlayerPrefs.Save();dirty=false;
        }

        private void Save()
        {
            PlayerPrefs.SetInt("signal.language",(int)Language);
            PlayerPrefs.SetFloat("signal.volume", Volume);
            PlayerPrefs.SetFloat("signal.sensitivity", Sensitivity);
            PlayerPrefs.SetInt("signal.reducedMotion", ReducedMotion ? 1 : 0);
            PlayerPrefs.SetInt("signal.manualDialogue", ManualDialogue ? 1 : 0);
            PlayerPrefs.SetInt("signal.fullscreen", Fullscreen ? 1 : 0);
            dirty=true;
        }
    }
}

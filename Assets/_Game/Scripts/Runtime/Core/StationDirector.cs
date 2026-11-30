using System;
using System.Collections;
using Signal.Audio;
using Signal.Persistence;
using Signal.Presentation;
using Signal.Room;
using Signal.Narrative;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Signal.Core
{
    public enum AppStage { Loading, Splash, Title, Arrival, Intro, Room }
    public enum PauseMode { None, Quiet, Menu }

    public sealed class StationDirector : MonoBehaviour
    {
        public static StationDirector Instance { get; private set; }
        public static void ResetSingleton() { Instance = null; }
        public AppStage Stage { get; private set; }
        public PauseMode PauseState { get; private set; }
        public bool IsPaused => PauseState!=PauseMode.None;
        public bool IsQuietPaused => PauseState==PauseMode.Quiet;
        public bool IsTransitioning => busy;
        public bool IsOverlayOpen { get; private set; }
        public StationSettings Settings { get; private set; }
        public UserPreferences Preferences { get; private set; }
        public StationRoom CurrentRoom { get; private set; }
        public StationAudio Sound { get; private set; }
        public StationUI UI { get; private set; }
        public DiscoveryCollection Discoveries { get; private set; }
        public MimicInvestigation Investigation {get;private set;}
        public IntroSequence Intro { get; private set; }
        public ShiftPersistence Saves { get; private set; }
        public bool IntroCompleted { get; private set; }
        public bool InvestigationOpen {get;private set;}
        public event Action StateChanged;
        private bool busy;
        private PauseMode notebookPreviousPause;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Settings = Resources.Load<StationSettings>("Settings/Station");
            if (Settings == null) Settings = ScriptableObject.CreateInstance<StationSettings>();
            Preferences = new UserPreferences();
            Preferences.ApplyDisplay();
            Sound = gameObject.AddComponent<StationAudio>();
            Sound.Initialize(Preferences);
            UI = gameObject.AddComponent<StationUI>();
            UI.Initialize(this);
            Intro = gameObject.AddComponent<IntroSequence>(); Intro.Initialize(this);
            Saves=gameObject.AddComponent<ShiftPersistence>();Saves.Initialize(this);
            Discoveries=new DiscoveryCollection();
            Discoveries.Found+=UI.ShowDiscoveryToast;
            Discoveries.CipherFound+=UI.ShowCipherDiscoveryToast;
        }

        private IEnumerator Start()
        {
            if (SceneManager.GetActiveScene().name == "Dispatch")
            {
                BindRoom(); InitializeInvestigation(); IntroCompleted=true; CurrentRoom.SnapToDesk();
                Stage = AppStage.Room; UI.ShowRoom(); UI.SetFade(0);
                CurrentRoom.PowerOn(); Notify(); yield break;
            }
            yield return LoadRoomScene("Title");
            Stage = AppStage.Splash; UI.ShowSplash(); UI.SetFade(0);
            yield return new WaitForSecondsRealtime(Settings.splashSeconds);
            yield return Fade(1, .7f);
            Stage = AppStage.Title; UI.ShowTitle(); CurrentRoom.SetTitleView();
            yield return Fade(0, 1.1f);
            Notify();
        }

        private IEnumerator LoadRoomScene(string sceneName)
        {
            Sound.SetReceiver(false);
            if (SceneManager.GetActiveScene().name != sceneName)
            {
                var operation = SceneManager.LoadSceneAsync(sceneName);
                if (operation == null) throw new InvalidOperationException("Scene missing from build: " + sceneName);
                while (!operation.isDone) yield return null;
            }
            BindRoom();
        }

        private void BindRoom()
        {
            CurrentRoom = FindAnyObjectByType<StationRoom>();
            if (CurrentRoom == null) CurrentRoom = new GameObject("Station Room").AddComponent<StationRoom>();
            CurrentRoom.Initialize(this);
        }

        public void RequestStartShift()
        {
            if(busy||Stage!=AppStage.Title)return;
            if(Saves.Repository.HasSave)UI.ShowNewShiftConfirmation();else StartShift();
        }
        public void ContinueShift()
        {
            if(busy||Stage!=AppStage.Title)return;
            Saves.Repository.Reload();
            if(Saves.Repository.HasSave)StartCoroutine(RestoreShift(Saves.Repository.Latest));else UI.ShowTitle();
        }
        private IEnumerator RestoreShift(ShiftSnapshot save)
        {
            InvestigationOpen=false;busy=true;Saves.Restoring=true;Stage=AppStage.Loading;IsOverlayOpen=false;UI.HideScreens();
            yield return Fade(1,.5f);yield return LoadRoomScene("Dispatch");
            PauseState=PauseMode.Quiet;Time.timeScale=0;IntroCompleted=save.introCompleted;
            Stage=save.introCompleted?AppStage.Room:AppStage.Intro;
            Intro.Restore(save);CurrentRoom.Restore(save);InitializeInvestigation(save.mimic);
            if(Investigation.State.outcome>0){InvestigationOpen=true;IsOverlayOpen=true;}
            ShowActiveView();Notify();
            yield return Fade(0,.7f);Saves.Restoring=false;busy=false;
        }
        public void StartShift()
        {
            if (busy || Stage != AppStage.Title) return;
            IntroCompleted = false;InvestigationOpen=false;IsOverlayOpen=false;
            StartCoroutine(EnterRoom());
        }

        private IEnumerator EnterRoom()
        {
            busy = true; Stage = AppStage.Arrival; UI.HideScreens(); Sound.PlayConfirm();
            yield return Fade(1, .65f);
            yield return LoadRoomScene("Dispatch");
            InitializeInvestigation();
            CurrentRoom.SetArrivalView();
            UI.ShowArrival();
            yield return Fade(0, .85f);
            yield return CurrentRoom.PlayArrival(Preferences.ReducedMotion ? .8f : Settings.arrivalSeconds);
            Stage = AppStage.Intro; busy = false;
            Intro.Begin(); UI.ShowIntro(); Notify();Saves.Save();
        }

        public void OpenInvestigation()
        {if(busy||Stage!=AppStage.Room||IsOverlayOpen||Investigation==null)return;UI.ShowRoom();}
        public void CloseInvestigation()
        {InvestigationOpen=false;IsOverlayOpen=false;UI.ShowRoom();Saves.Save();}
        private void InitializeInvestigation(MimicState save=null)
        {
            int seed=Guid.NewGuid().GetHashCode();
            Investigation=save==null
                ?new MimicInvestigation(CurrentRoom.Communications,seed,SelectUnknown(seed))
                :new MimicInvestigation(CurrentRoom.Communications,save);
            Investigation.Changed+=InvestigationChanged;
            CurrentRoom.AttachCheckpoint(Investigation);
        }
        private static UnknownIdentity SelectUnknown(int seed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args=Environment.GetCommandLineArgs();
            int flag=Array.IndexOf(args,"-signal-scenario");
            if(flag>=0&&flag+1<args.Length&&Enum.TryParse(args[flag+1],true,out UnknownIdentity requested)&&Enum.IsDefined(typeof(UnknownIdentity),requested))
                return requested;
            // Existing capture and smoke workflows exercise known Mimic routes.
            if(Array.Exists(args,arg=>arg.StartsWith("-signal-",StringComparison.Ordinal)&&arg.EndsWith("-output",StringComparison.Ordinal)))
                return UnknownIdentity.Mimic;
#endif
            return (UnknownIdentity)new System.Random(seed^0x2e4134b).Next(3);
        }
        private void InvestigationChanged()
        {
            if(Stage==AppStage.Room)
            {
                if(Investigation.State.outcome>0&&!InvestigationOpen){InvestigationOpen=true;IsOverlayOpen=true;}
                UI.RefreshInvestigation();Saves.Save();
            }
        }
        public void CompleteIntro(bool keepQuietPause=false)
        {
            if (Stage != AppStage.Intro) return;
            // Give the player time to inspect the station before starting the investigation.
            CurrentRoom.SetReceiverPower(false);
            IntroCompleted = true;
            PauseState = keepQuietPause && IsQuietPaused ? PauseMode.Quiet : PauseMode.None;
            Time.timeScale = IsQuietPaused ? 0 : 1;
            IsOverlayOpen = false;
            Stage = AppStage.Room; CurrentRoom.SnapToDesk(); UI.ShowRoom(); Notify();Saves.Save();
        }
        public void TickInvestigation(float delta)
        {
            if(busy||Stage!=AppStage.Room||!IntroCompleted||IsPaused||Investigation==null||UI.IsAuditOpen)return;
            if(IsOverlayOpen&&!UI.IsEndingVisible)return;
            // Dossier reading and the log hold the current line without changing the room's pause mode.
            if(CurrentRoom.CurrentFocus=="journal"&&!UI.IsEndingVisible)return;
            if(!UI.IsEndingVisible&&!CurrentRoom.DialogueReceiving)return;
            if(!Investigation.State.started)
            {var choices=Investigation.Choices();if(choices.Count>0)choices[0].Select();return;}
            if(!Preferences.ManualDialogue)Investigation.AdvanceSpeech(delta);
        }
        private bool CanPause => !busy && (Stage == AppStage.Room || Stage == AppStage.Intro);
        private void ShowActiveView() { if (Stage == AppStage.Intro) UI.ShowIntro(); else if(InvestigationOpen)UI.ShowInvestigation();else UI.ShowRoom(); }

        public void TogglePause()
        {
            if(!CanPause)return;
            SetPause(IsPaused?PauseMode.None:PauseMode.Menu);
        }
        public void ToggleQuietPause()
        {
            // Middle mouse never dismisses a modal or interrupts scene loading/arrival.
            if(!CanPause || PauseState==PauseMode.Menu || (IsOverlayOpen&&!UI.IsEndingVisible))return;
            SetPause(IsQuietPaused?PauseMode.None:PauseMode.Quiet);
        }
        private void SetPause(PauseMode mode)
        {
            PauseState=mode;Time.timeScale=IsPaused?0:1;IsOverlayOpen=mode==PauseMode.Menu||InvestigationOpen;
            if(mode==PauseMode.Menu)UI.ShowPause();else ShowActiveView();
            Notify();if(IsPaused)Saves.Save();
        }
        public void ShowSettings()
        {
            if(busy || (Stage!=AppStage.Title&&!IsPaused))return;
            IsOverlayOpen=true;UI.ShowSettings();
        }
        public void CloseSettings()
        {
            Preferences.Flush();
            if(Stage==AppStage.Title){IsOverlayOpen=false;UI.ShowTitle();}
            else if(IsQuietPaused){IsOverlayOpen=false;ShowActiveView();}
            else {IsOverlayOpen=true;UI.ShowPause();}
        }

        public void OpenCipherNotebook(bool fifth=false)
        {
            if(busy||Stage!=AppStage.Room||IsOverlayOpen)return;
            if(fifth&&!CurrentRoom.CanInspectCipherNote)return;
            notebookPreviousPause=PauseState;PauseState=PauseMode.Quiet;Time.timeScale=0;IsOverlayOpen=true;
            if(fifth)Discoveries.RevealFifthNote();UI.ShowCipherNotebook(fifth);Notify();
        }
        public void CloseCipherNotebook()
        {
            IsOverlayOpen=false;PauseState=notebookPreviousPause;Time.timeScale=IsPaused?0:1;UI.ShowRoom();Notify();
        }

        public void ShowDiscoveries()
        {
            if(busy || Stage!=AppStage.Title)return;
            IsOverlayOpen=true;UI.ShowDiscoveries();
        }
        public void CloseDiscoveries()
        {
            IsOverlayOpen=false;UI.ShowTitle();
        }

        public void ReturnToTitle()
        {
            if (busy) return;
            StartCoroutine(ReturnRoutine());
        }

        private IEnumerator ReturnRoutine()
        {
            Saves.Save();
            InvestigationOpen=false;Intro.Cancel(); IntroCompleted = false;
            busy = true; PauseState=PauseMode.None; IsOverlayOpen = false; Time.timeScale = 1;
            Stage = AppStage.Loading; yield return Fade(1, .6f);
            yield return LoadRoomScene("Title");
            Stage = AppStage.Title; CurrentRoom.SetTitleView(); UI.ShowTitle();
            yield return Fade(0, .8f); busy = false;Notify();
        }

        public void Quit()
        {
            Saves.Save();
            Time.timeScale = 1;
            Preferences.Flush();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private IEnumerator Fade(float target, float duration)
        {
            float start = UI.Fade, elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                UI.SetFade(Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, elapsed / duration)));
                yield return null;
            }
            UI.SetFade(target);
        }

        private void OnApplicationFocus(bool focused) { if(!focused)Preferences?.Flush(); }
        private void OnApplicationQuit() { Preferences?.Flush(); }

        private void Notify() { StateChanged?.Invoke(); }
        private void OnDestroy()
        {
            if (Instance != this) return;
            Preferences?.CloseDisplay();
            Preferences?.Flush();
            if(Intro!=null)Intro.Cancel();
            if(Discoveries!=null){Discoveries.Found-=UI.ShowDiscoveryToast;Discoveries.CipherFound-=UI.ShowCipherDiscoveryToast;Discoveries.Dispose();}
            Time.timeScale = 1; Instance = null;
        }
    }
}

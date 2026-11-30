#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Signal.Room;
using Signal.Narrative;

namespace Signal.Core
{
    /// <summary>Opt-in command-line verification of the actual player, never enabled during normal play.</summary>
    public sealed partial class DevelopmentSmokeTest : MonoBehaviour
    {
        private string output;
        private float started;
        private bool finished;
        private bool detailsOnly;
        private bool ambientOnly;
        private bool drawersOnly;
        private bool navigationOnly;
        private bool powerOnly;
        private bool berestaOnly;
        private GameLanguage originalLanguage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-signal-smoke-output");
            bool detailsOnly=flag<0;
            if(detailsOnly)flag=Array.IndexOf(args,"-signal-room-details-output");
            bool ambientOnly=false;
            if(flag<0){flag=Array.IndexOf(args,"-signal-ambient-output");ambientOnly=flag>=0;}
            bool drawersOnly=false;
            if(flag<0){flag=Array.IndexOf(args,"-signal-drawers-output");drawersOnly=flag>=0;}
            bool navigationOnly=false;
            if(flag<0){flag=Array.IndexOf(args,"-signal-navigation-output");navigationOnly=flag>=0;}
            bool powerOnly=false;
            if(flag<0){flag=Array.IndexOf(args,"-signal-power-output");powerOnly=flag>=0;}
            bool berestaOnly=false;
            if(flag<0){flag=Array.IndexOf(args,"-signal-beresta-output");berestaOnly=flag>=0;}
            if (flag < 0 || flag + 1 >= args.Length) return;
            var runner = new GameObject("[Development smoke test]").AddComponent<DevelopmentSmokeTest>();
            DontDestroyOnLoad(runner.gameObject);
            runner.detailsOnly=detailsOnly;runner.ambientOnly=ambientOnly;runner.drawersOnly=drawersOnly;runner.navigationOnly=navigationOnly;
            runner.powerOnly=powerOnly;runner.berestaOnly=berestaOnly;
            runner.output = Path.GetFullPath(args[flag + 1]);
            Directory.CreateDirectory(runner.output);
        }

        private IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            yield return WaitFor(() => StationDirector.Instance != null);
            var app = StationDirector.Instance;
            app.UI.AcceptPhysicalInput=false;originalLanguage=app.Preferences.Language;app.Preferences.SetLanguage(GameLanguage.Russian);
            if(berestaOnly){yield return CheckBerestaPlayer(app);yield break;}
            if(powerOnly){yield return CheckPowerPlayer(app);yield break;}
            if(ambientOnly){yield return CheckAmbientPlayer(app);yield break;}
            if(detailsOnly)
            {
                yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
                app.StartShift();
                while(app.Stage!=AppStage.Room){if(app.Stage==AppStage.Intro)app.Intro.Skip();yield return null;}
                yield return new WaitForSecondsRealtime(1);
                if(navigationOnly){yield return CheckNavigation(app);yield break;}
                if(drawersOnly){yield return DrawerChecks.Run(app,Require,Capture,CaptureRoomView);Finish(true,"Drawer labels and interactions passed in RU and EN");yield break;}
                yield return CheckRestrictedRecords(app);
                yield return CheckDeskCdPlayer(app);
                yield return CheckMonitorOrder(app);
                yield return Capture("window-three-sections");
                yield return CaptureRoomView("artist-writing-mat",new Vector3(.34f,2.35f,.25f),new Vector3(.34f,1.115f,.65f));
                yield return CaptureRoomView("artist-writing-mat-detail",new Vector3(-.18f,1.49f,.13f),new Vector3(-.18f,1.115f,.48f));
                yield return CaptureRoomView("pedestal-floor-clearance",new Vector3(-2.6f,.35f,-.1f),new Vector3(-1.8f,.065f,.8f));
                yield return CaptureRoomView("folder-side-profile",new Vector3(2.02f,1.21f,-.03f),new Vector3(1.65f,1.114f,.66f));
                yield return CaptureRoomView("mug-smooth-handle",new Vector3(-.90f,1.60f,.40f),new Vector3(-.52f,1.19f,1.0f));
                yield return CaptureRoomView("drawer-text-depth",new Vector3(-1.8f,.70f,-.10f),new Vector3(-1.8f,1.05f,1.1f));
                yield return CaptureRoomView("cabinet-text-depth",new Vector3(.55f,1.62f,.5f),new Vector3(2.69f,1.58f,2.23f));
                Finish(true,"Environmental clues, both locales, quiet pause, text depth and mug inspection passed");yield break;
            }
            yield return WaitFor(() => app.Stage == AppStage.Splash);
            yield return new WaitForSecondsRealtime(1.9f);
            yield return Capture("00-splash");
            yield return WaitFor(() => app.Stage == AppStage.Title && app.UI.Fade < .01f);
            yield return LocalizationChecks.Title(app,Require,Click,Capture);
            yield return Capture("01-title");
            app.ToggleQuietPause();Require(!app.IsPaused,"Middle mouse must not pause title");
            yield return Click("Достижения");Require(app.IsOverlayOpen,"Collection did not open on first click");
            Require(!app.Discoveries.ConsultantFound,"Smoke profile must start locked");yield return Capture("01a-collection-locked");
            yield return Click("НАЗАД  →");
            yield return Click("НАЧАТЬ СМЕНУ     →");
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Capture("01b-arrival");
            if(app.Stage==AppStage.Arrival){app.ToggleQuietPause();Require(!app.IsPaused,"Middle mouse must not interrupt arrival");}
            yield return WaitFor(() => app.Stage == AppStage.Intro);
            yield return CheckIntro(app);
            yield return WaitFor(() => app.Stage == AppStage.Room);
            yield return new WaitForSecondsRealtime(1);
            Require(app.CurrentRoom.Powered, "Room power missing");CheckWorkstation(app);
            yield return Capture("02-room");
            yield return CaptureRoomView("desktop-patina",new Vector3(-.5f,1.72f,-.17f),new Vector3(-.38f,1.11f,.77f));
            yield return CaptureRoomView("pencil-sharpened",new Vector3(.88f,1.43f,.24f),new Vector3(.745f,1.1255f,.49f));
            yield return CaptureRoomView("bookshelf-grounded",new Vector3(-2.65f,1.1f,-1.1f),new Vector3(-2.775f,1.1f,1.45f));
            var lamp=app.CurrentRoom.transform.Find("Instruments/Desk lamp");
            Require(lamp.GetComponent<DynamicRoomGeometry>()!=null,"Runtime-replaced lamp was allowed into build-time static clusters");
            foreach(Transform child in lamp)if(child.name.StartsWith("Legacy ",StringComparison.Ordinal))Require(!child.gameObject.activeSelf,"Old desk lamp remains active in player");
            yield return CaptureRoomView("lamp-player-full-side",new Vector3(-3.10f,2.0f,-.15f),new Vector3(-1.70f,1.62f,1.02f));
            yield return CaptureRoomView("lamp-player-mount",new Vector3(-2.0f,2.00f,.50f),new Vector3(-1.78f,1.88f,1.02f));
            CheckTranscript(app);
            yield return CheckRestrictedRecords(app);
            yield return CheckCommunications(app);
            yield return CaptureRoomView("power-lamp-feed",new Vector3(-2.54f,1.90f,.15f),new Vector3(-1.87f,1.22f,1.52f));
            yield return CaptureRoomView("power-rear-connections",new Vector3(-.8f,2.8f,3.12f),new Vector3(-.8f,1.35f,1.66f));
            yield return CaptureRoomView("power-wall-strip",new Vector3(-1.30f,.95f,2.52f),new Vector3(-1.25f,.90f,3.4f));
            yield return DrawerChecks.Run(app,Require,Capture,CaptureRoomView);
            yield return CheckPowerVisuals(app);
            yield return Capture("lighting-restored");
            yield return CheckQuietPause(app);
            yield return Click("Ⅱ   Пауза");
            Require(app.IsPaused && Time.timeScale==0,"Pause failed on first click");app.ToggleQuietPause();Require(app.PauseState==PauseMode.Menu&&app.IsOverlayOpen,"Middle mouse dismissed modal pause");yield return Capture("02b-pause");
            yield return Click("Настройки");
            app.ToggleQuietPause();Require(app.PauseState==PauseMode.Menu&&app.IsOverlayOpen,"Middle mouse resumed settings");
            var volume=app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Slider>();
            Require(volume!=null,"Settings missing");float oldVolume=volume.value;volume.value=.37f;
            Require(Mathf.Abs(app.Preferences.Volume-.37f)<.001f,"Settings slider did not update preferences");volume.value=oldVolume;
            yield return Capture("03-settings");
            yield return Click("ГОТОВО  →");yield return Click("ПРОДОЛЖИТЬ СМЕНУ  →");
            foreach(string focus in new[]{"Досье","Карта","Радио","Досье"})
            {
                yield return Click(focus);yield return new WaitForSecondsRealtime(.3f);
                int pageBefore=app.CurrentRoom.Journal.CurrentPage;
                yield return Click("Общий вид");yield return new WaitForSecondsRealtime(.85f);
                Require(app.CurrentRoom.WorldCamera.transform.position.z<0,"Return to desk failed on first click from "+focus);
                Require(app.CurrentRoom.Journal.CurrentPage==pageBefore,"UI click leaked to the journal");
            }
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            yield return Click("Ⅱ   Пауза");yield return Click("Настройки");Debug.Log("SIGNAL UI WINDOW CHECK "+Screen.width+"x"+Screen.height);yield return Capture("03b-settings-small");
            yield return Click("ГОТОВО  →");yield return Click("ПРОДОЛЖИТЬ СМЕНУ  →");
            app.Preferences.ApplyDisplay();yield return new WaitForSecondsRealtime(.5f);
            yield return Click("Карта");yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("SIGNAL MAP TRANSITION: focus="+app.CurrentRoom.CurrentFocus+" position="+app.CurrentRoom.WorldCamera.transform.position+" stage="+app.Stage+" overlay="+app.IsOverlayOpen+" settled="+app.CurrentRoom.WorldCamera.GetComponent<StationCameraRig>().IsSettled);
            yield return WaitForCamera(app);
            Require(app.CurrentRoom.CurrentFocus=="map"&&app.CurrentRoom.WorldCamera.GetComponent<StationCameraRig>().IsSettled&&app.CurrentRoom.WorldCamera.transform.position.z>0,"Map focus failed: focus="+app.CurrentRoom.CurrentFocus+" position="+app.CurrentRoom.WorldCamera.transform.position+" overlay="+app.IsOverlayOpen);yield return Capture("04-map");
            yield return Click("Досье");yield return new WaitForSecondsRealtime(1.5f);yield return Capture("05-journal");
            yield return JournalDrawingChecks.Run(app,Require,Capture);
            yield return LocalizationChecks.Notebook(app,Require,Click,Capture,CaptureRoomView);
            var journal=app.CurrentRoom.Journal;Require(journal.PageCount==24,"Journal must have 24 spreads");
            foreach(var page in new[]{journal.leftPage,journal.rightPage})
            {
                var ray=app.CurrentRoom.WorldCamera.ScreenPointToRay(app.CurrentRoom.WorldCamera.WorldToScreenPoint(page.position));
                Require(Physics.Raycast(ray,out var pageHit,8)&&pageHit.collider.GetComponent<StationInteractable>()!=null,"Journal page cannot be clicked");
            }
            journal.Turn(1);Require(journal.CurrentPage==1,"Next dossier failed");yield return Capture("05b-dossier-two");
            journal.Turn(1);yield return Capture("05c-dossier-three");journal.Turn(1);
            Require(!journal.leftPage.Find("Dossier left content/Personnel photograph").gameObject.activeInHierarchy,"Blank spread still displays a portrait");yield return Capture("05d-blank");
            journal.Turn(-100);Require(journal.CurrentPage==-12,"Left journal boundary failed");yield return Capture("05e-left-boundary");
            journal.Turn(-1);Require(journal.CurrentPage==-12,"Journal turned past left boundary");journal.Turn(12);Require(journal.CurrentPage==0,"Initial dossier position failed");
            int notifications=0;app.Discoveries.Found+=()=>notifications++;
            for(int i=0;i<11;i++)journal.Turn(1);
            Require(journal.CurrentPage==11&&app.Discoveries.ConsultantFound&&notifications==1,"Achievement must be awarded immediately during play");
            Require(!app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Exists(b=>b.text=="Достижения"||b.text=="Пасхалки"),"Achievement menu button leaked into active play");
            yield return new WaitForSecondsRealtime(.5f);
            var achievementToast=app.UI.GetComponent<UIDocument>().rootVisualElement.Q("discovery-toast");
            Require(achievementToast.resolvedStyle.display==DisplayStyle.Flex&&achievementToast.resolvedStyle.opacity>.8f,"In-session achievement toast did not appear");
            yield return Capture("05f-achievement-unlocked");
            journal.Turn(1);Require(journal.CurrentPage==11,"Journal turned past right boundary");
            journal.Turn(-1);journal.Turn(1);Require(notifications==1,"Reopening secret duplicated achievement notification");
            string key="Signal.Test.Reload."+Guid.NewGuid().ToString("N");
            using(var first=new DiscoveryCollection(key))
            {
                int savedNotifications=0;first.Found+=()=>savedNotifications++;
                Require(first.ObserveConsultant()&&first.ConsultantFound,"Achievement must unlock immediately");
                Require(!first.ObserveConsultant()&&savedNotifications==1,"Repeated discovery must not notify again");
                using(var reloaded=new DiscoveryCollection(key))
                {
                    Require(reloaded.ConsultantFound,"Achievement did not persist immediately");
                    Require(!reloaded.ObserveConsultant(),"Reloaded achievement must not unlock again");
                }
            }
            var camera=app.CurrentRoom.WorldCamera;
            var rig=camera.GetComponent<StationCameraRig>();rig.enabled=false;
            camera.transform.position=new Vector3(1.60f,1.05f,-.65f);
            camera.transform.LookAt(new Vector3(2.34f,.29f,.15f));
            yield return Capture("06-wastebasket");
            camera.transform.position=new Vector3(.70f,1.47f,.35f);
            camera.transform.LookAt(new Vector3(.90f,1.21f,1.10f));
            yield return Capture("07-console");
            rig.enabled=true;
            app.CurrentRoom.ReturnToDesk();
            app.ToggleQuietPause();Require(app.IsQuietPaused,"Quiet pause missing before return to menu");yield return Click("В меню");
            yield return WaitFor(() => app.Stage == AppStage.Title && !app.IsTransitioning);
            Require(!app.IsPaused && Time.timeScale == 1, "Return to menu left time paused");
            Require(app.Discoveries.ConsultantFound&&notifications==1,"Return to menu must preserve achievement without a second notification");
            yield return new WaitForSecondsRealtime(.5f);yield return Capture("08-title-after-achievement");
            yield return Click("Достижения");yield return Capture("09-achievements");yield return Click("НАЗАД  →");
            yield return Click("НАЧАТЬ СМЕНУ     →");
            yield return WaitFor(() => app.Stage == AppStage.Intro);
            Require(app.Intro.BeatIndex == 0 && !app.CurrentRoom.Radio.IsEmergency, "Second shift inherited previous intro state");
            yield return Click("В меню");
            yield return WaitFor(() => app.Stage == AppStage.Title && !app.IsTransitioning);
            int cancelledIndex = app.Intro.BeatIndex;
            yield return new WaitForSecondsRealtime(.5f);
            Require(!app.Intro.Running && cancelledIndex == -1 && app.Intro.BeatIndex == -1, "Intro continued after return to menu");
            yield return Click("НАЧАТЬ СМЕНУ     →");
            yield return WaitFor(() => app.Stage == AppStage.Intro);
            yield return Click("Пропустить вступление");
            yield return WaitFor(() => app.Stage == AppStage.Room);
            Require(app.CurrentRoom.Powered && app.IntroCompleted && app.CurrentRoom.Radio.IsEmergency, "Restart/skip failed");
            CheckTranscript(app);
            yield return CheckIndependentSignals(app);
            Finish(true, "Intro timeline/quiet pause/modal restore and pause at next-line boundary, analogue band number changes, relay tuning, no system subtitles, working/emergency physical frequency, Dual Watch, handover, skip, cancellation and restart; build-time geometry clusters, dynamic exclusions, all power switches/indicators and monitor power animations; quiet pause/resume, camera transitions with frozen world, journal inspection, modal/settings safeguards, return-to-menu reset, and first-click UI routing at full-screen and resized window, journal-to-desk, pause/menu/settings, 24 journal spreads, blank pages, both boundaries, animated drawers with reversal and pause safety; notebook pencil/closed-contour eraser, per-leaf notes and drawing input isolation; immediate achievement with in-session toast, duplicate suppression, immediate persistence, collection and restart passed.");
        }

        private IEnumerator CheckAmbientPlayer(StationDirector app)
        {
            yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
            app.StartShift();while(app.Stage!=AppStage.Room){if(app.Stage==AppStage.Intro)app.Intro.Skip();yield return null;}
            yield return new WaitForSecondsRealtime(1);
            var model=app.Investigation;Require(model.State.started&&model.Current!=null,"Player did not automatically start radio dialogue");
            Require(!app.IsOverlayOpen,"Ambient dialogue blocks room interaction");
            foreach(string name in new[]{"Map terminal","Security terminal","Radio terminal"})
            {
                var monitor=app.CurrentRoom.transform.Find("Instruments/"+name);
                var old=monitor.Find("CRT housing");
                Require(old.GetComponent<DynamicRoomGeometry>()!=null&&!old.GetComponent<Renderer>().enabled,"Old monitor shell was baked or remains visible");
                Require(monitor.Find("Tapered monitor housing/Tapered CRT shell")!=null,"New monitor shell missing from player");
                var size=monitor.Find("Stand base").GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Require((size-new Vector3(.52f,.07f,.40f)).sqrMagnitude<.000001f,"Monitor stand footprint changed");
            }
            yield return CaptureRoomView("monitor-player-side",new Vector3(-2.45f,1.62f,1.67f),new Vector3(-.55f,1.48f,1.67f));
            yield return Capture("ambient-room");
            var uiRoot=app.UI.GetComponent<UIDocument>().rootVisualElement;
            var dock=uiRoot.Q("room-dock");var subtitle=uiRoot.Q<Label>("investigation-speech");
            Require(dock!=null&&subtitle!=null,"Dialogue HUD missing");
            string first=model.Current.id;app.TickInvestigation(model.SpeechDuration);Require(model.Current.id!=first,"Player automatic line change failed");
            Require(ReferenceEquals(dock,uiRoot.Q("room-dock"))&&ReferenceEquals(subtitle,uiRoot.Q<Label>("investigation-speech")),"Changing a speech line rebuilt the HUD");
            Require(subtitle.text==model.Render(model.Current.text),"Reused subtitle shows the previous line");
            first=model.Current.id;yield return Click("Далее →");
            Require(model.Current!=null&&model.Current.id!=first,"Next button did not skip the current speech");
            Require(subtitle.text==model.Render(model.Current.text),"Next button left stale speech text");
            app.UI.ToggleAudit();float elapsed=model.State.speechElapsed;yield return new WaitForSecondsRealtime(.5f);Require(model.State.speechElapsed==elapsed,"Journal did not hold speech");app.UI.ToggleAudit();
            while(model.Current!=null)model.Next();yield return null;
            Require(uiRoot.Q("radio-speech-row").resolvedStyle.display==DisplayStyle.None,"Next button remained visible during answer selection");
            yield return Capture("ambient-player-choices");
            yield return Click("Восстановить события до бури");Require(model.Current!=null,"Mouse choice did not start speech");
            Require(uiRoot.Q<Button>("investigation-history")==null,"An old dialogue choice remained after speech started");
            app.CurrentRoom.Focus("map");yield return new WaitForSecondsRealtime(1.5f);Require(!app.IsOverlayOpen,"Map inspection blocked");yield return Capture("ambient-player-map");
            app.CurrentRoom.Focus("journal");elapsed=model.State.speechElapsed;yield return new WaitForSecondsRealtime(1.5f);Require(model.State.speechElapsed==elapsed,"Dossier did not hold speech");yield return Capture("ambient-player-dossier");
            app.CurrentRoom.ReturnToDesk();app.ToggleQuietPause();
            foreach(var drawer in app.CurrentRoom.GetComponentsInChildren<StationDrawer>())if(drawer.focusId=="drawer-right")drawer.Restore(true);
            Transform reminder=null;foreach(var t in app.CurrentRoom.GetComponentsInChildren<Transform>())if(t.name=="Used protocol reminder")reminder=t;
            Require(reminder!=null,"Reminder missing");
            var paper=reminder.Find("Protocol reminder").GetComponent<MeshFilter>();Require(paper.sharedMesh.bounds.size.y<.002f,"Authored reminder upgrade was not applied");
            yield return CaptureRoomView("reminder-readable",reminder.TransformPoint(new Vector3(0,.37f,-.12f)),reminder.position);
            Finish(true,"Standalone ambient dialogue, automatic speech, real mouse response, journal/dossier holds, map inspection, and authored reminder surface passed.");
        }

        private void CheckTranscript(StationDirector app)
        {
            var beats=JsonUtility.FromJson<IntroScript>(Resources.Load<TextAsset>("Settings/IntroScript").text).beats;
            var entries=app.CurrentRoom.Communications.Entries;int expected=0;
            foreach(var beat in beats)if(beat.kind=="line" && !string.IsNullOrWhiteSpace(beat.text))
            {
                Require(expected<entries.Count && entries[expected].Text==beat.text,"Skip omitted or duplicated a transcript line");expected++;
            }
            Require(entries.Count>=expected,"Transcript length differs after skip/completion");
            int beforeSkip=entries.Count;app.Intro.Skip();Require(entries.Count==beforeSkip,"Repeated skip duplicated transcript");
            for(int slot=0;slot<4;slot++)
            {
                bool found=false;foreach(var entry in entries)if(entry.Slot==slot)found=true;
                Require(found,"Skipped intro left an empty signal filter "+slot);
            }
            Require(entries[expected-1].Time.StartsWith("00:"),"Skipped transcript lost two-hour time jump");
        }

        private IEnumerator CheckIntro(StationDirector app)
        {
            app.UI.SetTooltip("Проверка предмета","Подсказка");
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q("tooltip").style.display.value==DisplayStyle.None,"World tooltip overlaps intro subtitles");
            Require(app.CurrentRoom.NightSky.ElapsedHours==0,"New shift inherited the later moon position");
            yield return CheckMoonLayers(app);
            Require(app.Intro.Running && app.Intro.SignalCount == 3, "Intro did not start with three staff signals");
            Require(app.CurrentRoom.Radio.Frequency == StationRadioDisplay.WorkingFrequency, "Working frequency missing");
            var needle = app.CurrentRoom.transform.Find("Instruments/Shortwave receiver/Tuning needle");
            Require(needle != null && !needle.GetComponent<Renderer>().isPartOfStaticBatch, "Tuning needle was merged");
            float workingNeedle = needle.localPosition.x;
            Require(needle.parent.Find("Analogue tuning scale/Dial label 0").GetComponent<TextMesh>().text=="162", "Working band scale numbers missing");
            var dial=needle.parent.Find("Analogue tuning scale");
            Require(dial!=null && dial.GetComponentsInChildren<TextMesh>().Length==6,"Analogue scale labels are missing");
            foreach(var label in dial.GetComponentsInChildren<TextMesh>())Require(!label.text.Contains("164.250")&&!label.text.Contains("156.800"),"Exact frequency replaced the analogue scale");
            yield return Capture("intro-01-departure");
            yield return CaptureRadio("intro-radio-working");
            app.ToggleQuietPause();
            int index = app.Intro.BeatIndex; float elapsed = app.Intro.BeatElapsed;
            yield return new WaitForSecondsRealtime(.7f);
            Require(app.IsQuietPaused && app.Intro.BeatIndex == index && Mathf.Abs(app.Intro.BeatElapsed - elapsed) < .001f, "Quiet pause did not freeze subtitle timeline");
            yield return Capture("intro-02-quiet-pause");
            var introRoot=app.UI.GetComponent<UIDocument>().rootVisualElement;
            foreach(var button in introRoot.Query<Button>().ToList())Require(button.text!="Связь" && button.text!="Журнал аудита" && button.text!="Общий вид","Inspection controls appeared during cutscene");
            app.UI.ToggleAudit();Require(!app.UI.IsAuditOpen,"Audit opened during cutscene");
            bool beforeEmergency=app.CurrentRoom.Radio.IsEmergency;
            app.CurrentRoom.SendMessage("Execute",RoomAction.TuneFrequency);
            Require(app.CurrentRoom.Radio.IsEmergency==beforeEmergency,"World item was usable during cutscene");

            yield return Click("▶   Продолжить");
            yield return Click("Ⅱ   Пауза");
            index = app.Intro.BeatIndex; elapsed = app.Intro.BeatElapsed;
            yield return Click("Настройки");yield return new WaitForSecondsRealtime(.5f);
            Require(app.Intro.BeatIndex == index && Mathf.Abs(app.Intro.BeatElapsed - elapsed) < .001f, "Intro advanced under settings");
            yield return Click("ГОТОВО  →");yield return Click("ПРОДОЛЖИТЬ СМЕНУ  →");
            Require(app.Stage == AppStage.Intro && app.Intro.BeatIndex == index, "Resume restarted dialogue");
            app.Intro.Next(); app.ToggleQuietPause();
            yield return new WaitForSecondsRealtime(.25f);
            Require(app.Intro.BeatIndex == index, "Pending next line advanced on a pause boundary");
            yield return Click("Далее  →");
            Require(app.IsQuietPaused && app.Intro.BeatIndex == index+1, "Next did not advance one beat while paused");
            yield return new WaitForSecondsRealtime(.7f);
            Require(app.Intro.BeatIndex == index+1 && app.Intro.BeatElapsed == 0, "Manual advance restarted the paused timeline");
            yield return Click("▶   Продолжить");
            yield return WaitFor(() => app.Intro.Beat?.kind == "line");
            bool full = Array.IndexOf(Environment.GetCommandLineArgs(), "-signal-full-intro") >= 0;
            if (!full)
            {
                index=app.Intro.BeatIndex;
                yield return Click("Далее  →");yield return null;
                Require(app.Intro.BeatIndex > index, "Next dialogue button failed");
                app.ToggleQuietPause();
                yield return Click("Пропустить вступление");
                Require(!app.IsPaused && Time.timeScale == 1, "Skip from quiet pause left frozen world");
            }
            else
            {
                var captures = new System.Collections.Generic.HashSet<string>();
                var slots = new System.Collections.Generic.HashSet<int>();
                while (app.Stage == AppStage.Intro)
                {
                    var beat = app.Intro.Beat;
                    if(app.Intro.BeatElapsed>.4f)
                    {
                        var weights=app.Intro.RoomPresentation.SpeakingWeights;
                        for(int slot=0;slot<4;slot++)Require(Mathf.Abs(weights[slot]-(app.Intro.CurrentSpeakerSlot==slot?1:0))<.03f,"Speaking indicator does not match the actual source");
                    }

                    if((beat.phase=="emergency"||beat.phase=="lost") && app.Intro.BeatElapsed>1)
                        Require(app.Intro.RoomPresentation.VisibleSignalCount==beat.signals,"Received signals did not appear one by one / disappear after loss");
                    if(beat.phase=="storm" && app.Intro.BeatElapsed>1)
                        Require(app.CurrentRoom.GetComponent<WindowBlizzard>().Intensity>.6f,"Visible blizzard did not strengthen outside the window");
                    if(beat.kind=="hold"||beat.kind=="scan")
                    {
                        var subtitle=app.UI.GetComponent<UIDocument>().rootVisualElement.Q("intro-subtitle");
                        Require(subtitle!=null && subtitle.style.display.value==DisplayStyle.None,"A system message appeared in the dialogue");
                    }
                    if(beat.phase=="lost" && app.Intro.BeatElapsed>1 && captures.Add("stable-display"))
                        yield return CheckStableDisplay(app);
                    if (beat.phase == "emergency")
                    {
                        Require(app.CurrentRoom.Radio.IsEmergency && app.CurrentRoom.Radio.Frequency == StationRadioDisplay.EmergencyFrequency, "Dual Watch did not retune physical radio");
                        Require(Mathf.Abs(needle.localPosition.x-workingNeedle)>.02f, "Physical tuning needle did not change");
                        Require(needle.parent.Find("Analogue tuning scale/Dial label 0").GetComponent<TextMesh>().text=="152", "Emergency band scale numbers did not change");
                        if (beat.speaker == "ГОЛОС")
                        {
                            Require(app.Intro.CurrentSignalSlot==beat.signals-1,"Received rows must fill top to bottom");
                            slots.Add(app.Intro.CurrentSignalSlot);
                        }
                    }
                    if (app.Intro.BeatElapsed > 1 && captures.Add(beat.phase))
                    {
                        yield return Capture("intro-phase-"+beat.phase);
                    }
                    if(beat.speaker=="ГОЛОС" && app.Intro.BeatElapsed>.5f && captures.Add("speaking"))yield return Capture("comms-first-speaker");
                    if (beat.signals == 4 && beat.speaker == "ГОЛОС" && !captures.Contains("four") && app.Intro.BeatElapsed > .7f)
                    { captures.Add("four"); yield return Capture("intro-06-four-signals"); }
                    yield return null;
                }
                Require(slots.Count == 4, "Emergency voices did not use four distinct top-to-bottom slots");
                Require(captures.Contains("jump")&&captures.Contains("storm")&&captures.Contains("lost")&&captures.Contains("emergency")&&captures.Contains("calm"), "Full intro skipped a narrative phase");
            }
            Require(app.Stage == AppStage.Room && app.IntroCompleted && !app.Intro.Running, "Intro did not hand over control exactly once");
            Require(app.CurrentRoom.NightSky.ElapsedHours==2 && (!app.CurrentRoom.NightSky.HasIndependentMoon || Vector2.Distance(app.CurrentRoom.NightSky.MoonUv,StationNightSky.InitialMoonUv)>.3f),"Moon did not move after the two-hour jump / skip");
            Require(app.Intro.RoomPresentation.SignalCount == 4 && app.Intro.RoomPresentation.TimeAdvanced, "Final room state did not match full intro");
            var steam = app.CurrentRoom.GetComponentsInChildren<ParticleSystem>();
            foreach (var system in steam) if (system.name == "Tea steam") Require(!system.isEmitting, "Tea still steaming two hours later");
            yield return Capture("intro-07-handover");
            yield return CaptureRadio("intro-radio-emergency");
        }

        private IEnumerator CheckNavigation(StationDirector app)
        {
            var room=app.CurrentRoom;
            room.Radio.Tune(false);
            foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
            {
                app.Preferences.SetLanguage(language);
                foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720)})
                {
                    Screen.SetResolution(size.x,size.y,size.x==1920?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
                    yield return new WaitForSecondsRealtime(1);
                    Debug.Log("SIGNAL NAVIGATION VIEWPORT: "+Screen.width+"x"+Screen.height+" "+Screen.fullScreenMode+" "+language);
                    foreach(var focus in new[]{"desk","map","camera","radio","journal"})
                    {
                        var root=app.UI.GetComponent<UIDocument>().rootVisualElement;
                        var button=root.Q<Button>("room-nav-"+focus);Require(button!=null,"Missing navigation icon: "+focus);
                        yield return Click(button.tooltip);yield return WaitForCamera(app);
                        root=app.UI.GetComponent<UIDocument>().rootVisualElement;
                        Require(room.CurrentFocus==focus,"Navigation selected wrong focus: "+focus);
                        var rail=root.Q("room-dock");var buttons=rail.Query<Button>().ToList();
                        Require(buttons.Count==5,"Expected exactly five artist navigation icons");
                        int selected=0;float center=buttons[0].worldBound.center.x;
                        foreach(var item in buttons)
                        {
                            if(item.ClassListContains("room-nav-selected"))selected++;
                            Require(Mathf.Abs(item.worldBound.center.x-center)<.1f,"Navigation icons are not centered on one axis");
                            Require(item.worldBound.yMin>=0&&item.worldBound.yMax<=root.worldBound.height,"Navigation icon outside viewport");
                            Require(item.Q<Image>().sprite!=null,"Navigation image missing");
                        }
                        Require(selected==1&&root.Q<Button>("room-nav-"+focus).ClassListContains("room-nav-selected"),"Current view highlight incorrect");
                        var menu=root.Q<Button>("room-menu");var pause=root.Q<Button>("room-pause");
                        Require(menu.worldBound.center.x<root.worldBound.width*.25f&&pause.worldBound.center.x>root.worldBound.width*.75f,"Menu and pause must occupy opposite corners");
                        Require(root.Q(className:"room-location")==null&&root.Q(className:"dock-hint")==null,"Old heading or bottom hint remains");
                        if(focus=="desk"||focus=="journal")yield return Capture("navigation-"+language+"-"+size.x+"-"+focus);
                    }
                }
            }
            app.Preferences.SetLanguage(GameLanguage.Russian);app.Preferences.ApplyDisplay();yield return new WaitForSecondsRealtime(1);
            yield return Click("Ⅱ   Пауза");Require(app.IsPaused&&app.IsOverlayOpen,"Pause icon did not open pause menu");
            yield return Click("ПРОДОЛЖИТЬ СМЕНУ  →");Require(!app.IsPaused,"Pause menu did not resume");
            yield return Click("Связь");yield return WaitForCamera(app);yield return Click("Журнал аудита");
            Require(app.UI.IsAuditOpen,"Physical terminal no longer opens transcript");yield return Capture("navigation-audit");
            yield return Click("Закрыть  ×");yield return Click("В меню");
            yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
            Finish(true,"Five artist icons, focus highlight, centered rail, opposite corner actions, RU/EN, fullscreen/windowed, pause/menu and physical transcript route passed");
        }

        private IEnumerator CheckCommunications(StationDirector app)
        {
            Require(app.CurrentRoom.Communications.SpeakingSlot==-1,"Last speaker stayed highlighted after prologue");
            yield return Click("Связь");yield return new WaitForSecondsRealtime(1.2f);
            Require(app.CurrentRoom.WorldCamera.transform.position.x>.5f,"Right communications focus failed");
            var shortcut=app.CurrentRoom.transform.Find("Instruments/Radio terminal/Audit shortcut");
            var point=app.CurrentRoom.WorldCamera.WorldToScreenPoint(shortcut.position);
            Require(Physics.Raycast(app.CurrentRoom.WorldCamera.ScreenPointToRay(point),out var hit,8) && hit.collider.GetComponentInParent<StationInteractable>().action==RoomAction.OpenAudit,"Monitor audit shortcut is occluded");
            var heading=shortcut.parent.Find("Screen heading").GetComponent<TextMesh>();var shortcutText=shortcut.GetComponent<TextMesh>();
            Require(heading.font==shortcutText.font && heading.fontSize==shortcutText.fontSize && heading.characterSize==shortcutText.characterSize && Mathf.Abs(heading.transform.localPosition.y-shortcut.localPosition.y)<.0001f,"Monitor headings have mismatched typography/baselines");
            yield return Capture("comms-terminal");
            yield return Click("Журнал аудита");Require(app.UI.IsAuditOpen && !app.IsPaused,"Audit must not automatically stop time");
            yield return Capture("comms-audit");
            yield return Click("01");
            var root=app.UI.GetComponent<UIDocument>().rootVisualElement;
            foreach(var label in root.Query<Label>(className:"audit-source").ToList())
                Require(label.text=="ИСТОЧНИК"||label.text.StartsWith("01"),"Audit source filter leaked another signal");
            yield return Click("Все");
            var auditRow=root.Query<VisualElement>(className:"audit-row").First();
            var auditBounds=root.Q("audit-panel").worldBound;
            var scrollPoint=new Vector2(auditBounds.center.x/root.panel.visualTree.worldBound.width*Screen.width,Screen.height-auditBounds.center.y/root.panel.visualTree.worldBound.height*Screen.height);
            Require(app.UI.ProcessAuditScroll(scrollPoint,1),"Audit wheel did not consume scrolling over panel");
            Require(root.Query<Label>(className:"audit-counter").First().text.StartsWith("1 /"),"Wheel up did not reach first audit page");
            Require(app.UI.ProcessAuditScroll(scrollPoint,-1),"Audit wheel down failed");
            Require(ReferenceEquals(auditRow,root.Query<VisualElement>(className:"audit-row").First()),"Paging the audit rebuilt its visible rows");
            Require(root.Query<Label>(className:"audit-counter").First().text.StartsWith(app.CurrentRoom.Communications.Entries.Count>6?"2 /":"1 /"),"Wheel down did not advance audit page");
            var earlier=root.Query<Button>().ToList().Find(b=>b.text=="← Раньше");
            if(earlier.enabledInHierarchy){yield return Click("← Раньше");yield return Click("Позже →");}
            yield return Click("Закрыть  ×");
            Require(!app.UI.IsAuditOpen && !app.IsPaused,"Closing audit changed pause state");
            yield return Click("Радио");yield return new WaitForSecondsRealtime(1.2f);
            Require(app.CurrentRoom.WorldCamera.transform.position.x<-.5f,"Radio focus was replaced by monitor focus");
            var knob=app.CurrentRoom.transform.Find("Instruments/Shortwave receiver/Frequency tuning knob");
            point=app.CurrentRoom.WorldCamera.WorldToScreenPoint(knob.position);
            Require(Physics.Raycast(app.CurrentRoom.WorldCamera.ScreenPointToRay(point),out hit,8)&&hit.collider.GetComponentInParent<StationInteractable>().action==RoomAction.TuneFrequency,"Frequency tuning knob is not clickable");
            var terminal=app.CurrentRoom.transform.Find("Instruments/Radio terminal");
            var receptionMaterial=terminal.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            var receptionFooter=terminal.Find("Screen footer").GetComponent<TextMesh>();
            int transcriptCount=app.CurrentRoom.Communications.Entries.Count;
            float before=app.CurrentRoom.Radio.FrequencyMhz;
            Require(app.CurrentRoom.Radio.StepFrequency(1)&&app.CurrentRoom.Radio.FrequencyMhz>before,"Manual frequency adjustment failed");
            Require(receptionMaterial.GetFloat("_Reception")==0 && app.Sound.TuningNoise,"Off-frequency noise/reception did not change");
            app.ToggleQuietPause();app.CurrentRoom.Radio.Tune(false);
            Require(receptionFooter.text.StartsWith("РАБОЧИЙ") && receptionMaterial.GetFloat("_Reception")==0,"Working-band footer did not follow tuning on quiet pause");
            app.CurrentRoom.Radio.Tune(true);
            Require(receptionFooter.text.StartsWith("АВАРИЙНЫЙ") && receptionMaterial.GetFloat("_Reception")==1 && !app.Sound.TuningNoise,"Emergency reception did not recover");
            Require(app.CurrentRoom.Communications.Entries.Count==transcriptCount,"Tuning altered transcript history");app.ToggleQuietPause();
            app.CurrentRoom.Radio.Tune(false);Require(app.CurrentRoom.Radio.Frequency==StationRadioDisplay.WorkingFrequency,"Working band preset failed");
            app.CurrentRoom.Radio.Tune(true);Require(app.CurrentRoom.Radio.Frequency==StationRadioDisplay.EmergencyFrequency,"Emergency band preset failed");
            yield return Capture("radio-two-controls");
            app.CurrentRoom.Radio.Tune(false);yield return Click("Связь");yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("comms-working-noise");app.CurrentRoom.Radio.Tune(true);
            yield return Click("Карта");yield return new WaitForSecondsRealtime(1.2f);
            var map=app.CurrentRoom.transform.Find("Instruments/Map terminal");
            Require(map.localPosition.x<0&&app.CurrentRoom.WorldCamera.transform.position.x<-.5f,"Map focus did not reach the left monitor");
            Require(map.Find("Base annotation")==null&&!map.Find("Screen footer").gameObject.activeSelf,"Old map labels overlay the artist map");
            var mapMaterial=map.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            var artistMap=Resources.Load<Texture2D>(MonitorTextureFactory.ArtistMapResource);
            Require(artistMap!=null&&mapMaterial.mainTexture==artistMap,"Artist map is not bound to the left monitor");
            Require(artistMap.width*3==artistMap.height*4,"Artist map aspect differs from the screen");
            Require(mapMaterial.GetFloat("_SignalMode")==0 && !mapMaterial.HasProperty("_Contact0"),"Map must not expose received people or position uniforms");
            yield return Capture("map-base");
            yield return Click("Общий вид");yield return new WaitForSecondsRealtime(.8f);
            // Shader compilation or a slow screenshot frame can outlast a fixed delay.
            float settleDeadline=Time.realtimeSinceStartup+4;
            var cameraRig=app.CurrentRoom.WorldCamera.GetComponent<StationCameraRig>();
            while(!cameraRig.IsSettled&&Time.realtimeSinceStartup<settleDeadline)yield return null;
            Require(app.CurrentRoom.CurrentFocus=="desk"&&cameraRig.IsSettled,"Desk camera did not settle before checklist pointer test");
            var note=app.CurrentRoom.transform.Find("Room props/Cabinet door/Routine checklist");
            point=app.CurrentRoom.WorldCamera.WorldToScreenPoint(note.position);
            bool noteClickable=Physics.Raycast(app.CurrentRoom.WorldCamera.ScreenPointToRay(point),out hit,8) && hit.collider.GetComponentInParent<StationInteractable>()?.action==RoomAction.FocusChecklist;
            string noteHit=hit.collider==null?"none":hit.collider.name+" at "+hit.point;
            Debug.Log("SIGNAL CHECKLIST: note="+note.position+" hit="+noteHit+" camera="+app.CurrentRoom.WorldCamera.transform.position+" focus="+app.CurrentRoom.CurrentFocus+" screen="+point);
            app.CurrentRoom.SendMessage("Execute",RoomAction.FocusChecklist);yield return new WaitForSecondsRealtime(1.6f);
            Require(app.CurrentRoom.CurrentFocus=="checklist" && app.CurrentRoom.WorldCamera.transform.position.x>2,"Checklist inspection focus failed");
            yield return Capture("cabinet-checklist");Require(noteClickable,"Checklist cannot be clicked from desk: "+noteHit);
            yield return Click("Общий вид");yield return new WaitForSecondsRealtime(.8f);
        }

        private IEnumerator CheckIndependentSignals(StationDirector app)
        {
            var room=app.CurrentRoom;
            Require(room.GetComponents<StationSignalDisplay>().Length==1,"Repeated session duplicated signal presenters");
            Require(room.GetComponents<WindowBlizzard>().Length==1,"Repeated session duplicated blizzard presenters");
            var log=new Signal.Communications.TransmissionLog();
            int entriesChanged=0, speechChanged=0;
            log.EntriesChanged+=()=>entriesChanged++;log.Changed+=()=>speechChanged++;
            log.Record(2,"ГОЛОС","Проверка");log.EndSpeech();
            Require(entriesChanged==1 && speechChanged==2,"Ending speech rebuilt the unchanged transcript");
            var map=room.transform.Find("Instruments/Map terminal").GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            Require(map.GetFloat("_SignalMode")==0 && !map.HasProperty("_Contact0"),"Map still has live personnel tracking");
            room.Communications.Record(2,"ГОЛОС","Проверка независимого индикатора");
            yield return new WaitForSecondsRealtime(.3f);
            Require(room.Signals.SpeakingWeights.z>.98f && room.Signals.SpeakingWeights.x<.02f,"New speech after prologue did not highlight its received channel");
            app.ToggleQuietPause();room.Communications.EndSpeech();
            yield return new WaitForSecondsRealtime(.3f);
            Require(room.Signals.SpeakingWeights.z>.98f,"Quiet pause advanced speech animation");
            room.Radio.Tune(false);
            foreach(var label in room.GetComponentsInChildren<TextMesh>(true))
                if(label.name=="Channel index")Require(!label.gameObject.activeSelf,"Off-frequency channel index remained visible on pause");
            room.Radio.Tune(true);app.ToggleQuietPause();
            yield return new WaitForSecondsRealtime(.3f);
            Require(room.Signals.SpeakingWeights==Vector4.zero,"Speech did not return to idle after resume");
            Debug.Log("SIGNAL AUDIT: independent post-prologue speech, idle, quiet pause, tuning, transcript event isolation and one presenter per session passed");
        }

        private IEnumerator CheckRestrictedRecords(StationDirector app)
        {
            Debug.Log("SIGNAL TEXT SHADER: "+app.CurrentRoom.transform.Find("Restricted records/Restricted folder/Folder cover print/Restricted area").GetComponent<Renderer>().sharedMaterial.shader.name);
            WorldTextDepthChecks.Run(app.CurrentRoom.transform.Find("Restricted records/Restricted folder/Folder cover print/Restricted area").GetComponent<TextMesh>(),Require);
            foreach(var part in app.CurrentRoom.GetComponentsInChildren<Renderer>())
                if(part.name=="Carcass base")Require(part.bounds.min.y>=.0399f&&part.bounds.max.y>.06f,"Pedestal base overlaps the floor top plane");
            app.ToggleQuietPause();
            foreach(string id in new[]{"Restricted folder","Incident board","Zone control plan"})
            {
                var prop=app.CurrentRoom.transform.Find("Restricted records/"+id);
                Require(prop!=null,"Environmental clue missing: "+id);
                var control=prop.GetComponent<StationInteractable>();
                app.CurrentRoom.Activate(control);
                yield return new WaitForSecondsRealtime(2.5f);
                Require(app.CurrentRoom.CurrentFocus==(id=="Restricted folder"?"restricted-file":id=="Incident board"?"incident-board":"zone-plan"),"Environmental focus failed");
                var collider=prop.GetComponent<BoxCollider>();
                var ray=new Ray(app.CurrentRoom.WorldCamera.transform.position,collider.bounds.center-app.CurrentRoom.WorldCamera.transform.position);
                Require(Physics.Raycast(ray,out var hit,8)&&hit.collider.GetComponentInParent<StationInteractable>()==control,"Environmental clue is occluded");
                yield return Capture(id=="Restricted folder"?"restricted-folder":id=="Incident board"?"incident-board":"zone-plan");
                app.Preferences.SetLanguage(GameLanguage.English);
                yield return Capture(id=="Restricted folder"?"restricted-folder-en":id=="Incident board"?"incident-board-en":"zone-plan-en");
                app.Preferences.SetLanguage(GameLanguage.Russian);
                Require(app.IsPaused,"Reading a room clue cancelled quiet pause");
            }
            app.CurrentRoom.ReturnToDesk();yield return new WaitForSecondsRealtime(1.5f);
            app.ToggleQuietPause();
        }

        private IEnumerator CheckMoonLayers(StationDirector app)
        {
            var renderer=app.CurrentRoom.transform.Find("Exterior silhouettes/Mountain night panorama").GetComponent<Renderer>();
            Require(renderer.sharedMaterial.shader.name=="Signal/NightSky","Dynamic sky material missing");
            bool artistPlate=!app.CurrentRoom.NightSky.HasIndependentMoon;
            Require(renderer.sharedMaterial.mainTexture.name==(artistPlate?"background_2":"MountainNightRelay"),"Unexpected panorama is bound");
            var mat=app.CurrentRoom.transform.Find("Signs of the operator/Desk writing mat").GetComponent<Renderer>().sharedMaterial;
            Require(mat.mainTexture!=null&&mat.mainTexture.name=="covrik","Artist dossier mat missing");
            if(artistPlate)Require(renderer.sharedMaterial.GetTexture("_LaterTex")?.name=="background_1","Later artist panorama missing");
            var material=new Material(renderer.sharedMaterial);
            var target=RenderTexture.GetTemporary(1024,512,0,RenderTextureFormat.ARGB32);
            var image=new Texture2D(1024,512,TextureFormat.RGB24,false);
            RenderTexture previous=RenderTexture.active;
            float[] oldCenter=new float[2],newCenter=new float[2];
            Color32[] relayBefore=null;int changedSkyPixels=0;
            try
            {
                for(int state=0;state<2;state++)
                {
                    material.SetFloat("_TimeAdvance",state);
                    Graphics.Blit(renderer.sharedMaterial.mainTexture,target,material);RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,1024,512),0,0);image.Apply();
                    if(state==0)relayBefore=image.GetPixels32();
                    else
                    {
                        var after=image.GetPixels32();
                        // The two painted plates differ only in the upper quarter of the source.
                        // Convert that boundary to render-target rows after panorama reframing.
                        int skyStart=artistPlate?Mathf.Clamp(Mathf.FloorToInt((.73f-material.mainTextureOffset.y)/material.mainTextureScale.y*512f),101,511):360;
                        if(artistPlate)for(int y=skyStart;y<512;y+=2)for(int x=0;x<1024;x+=2)
                        {var a=relayBefore[y*1024+x];var b=after[y*1024+x];if(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>12)changedSkyPixels++;}
                        for(int y=100;y<skyStart;y+=4)for(int x=0;x<1024;x+=4)
                        {
                            var before=relayBefore[y*1024+x];var current=after[y*1024+x];
                            Require(Mathf.Abs(before.r-current.r)<=1&&Mathf.Abs(before.g-current.g)<=1&&Mathf.Abs(before.b-current.b)<=1,"Time advance changed the relay tower or terrain");
                        }
                    }
                    oldCenter[state]=image.GetPixel(256,445).grayscale;
                    newCenter[state]=image.GetPixel(635,420).grayscale;
                    File.WriteAllBytes(Path.Combine(output,state==0?"moon-before.png":"moon-after.png"),image.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Destroy(image);Destroy(material);
            }
            if(artistPlate)Require(changedSkyPixels>20,"Artist moon position did not change after two hours");
            if(!artistPlate)Require(oldCenter[0]-oldCenter[1]>.15f,"Old baked moon was not removed from sky");
            if(!artistPlate)Require(newCenter[1]-newCenter[0]>.15f,"Later moon was not rendered at its new position");
            Require(renderer.sharedMaterial.GetFloat("_TimeAdvance")==0,"Diagnostic sky capture changed game time");
            Debug.Log(artistPlate?"SIGNAL ARTIST PLATE: mat and panorama bound; artist backgrounds switch at two-hour jump without a second disc; terrain unchanged.":"SIGNAL MOON LAYERS: old position cleared, later moon visible; emergency relay and terrain stable; gameplay state unchanged");
            yield break;
        }

        private IEnumerator CheckStableDisplay(StationDirector app)
        {
            MonitorSurface map=null;
            foreach(var screen in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())
                if(screen.transform.parent.name=="Map terminal")map=screen;
            Require(map!=null,"Map display missing during silence");
            Vector3 point=app.CurrentRoom.WorldCamera.WorldToScreenPoint(map.GetComponent<Renderer>().bounds.center);
            var patch=new Texture2D(128,96,TextureFormat.RGB24,false);
            var rect=new Rect(Mathf.RoundToInt(point.x)-64,Mathf.RoundToInt(point.y)-48,128,96);
            yield return new WaitForEndOfFrame();patch.ReadPixels(rect,0,0);patch.Apply();var before=patch.GetPixels32();
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();patch.ReadPixels(rect,0,0);patch.Apply();var after=patch.GetPixels32();
            int changed=0;
            for(int i=0;i<before.Length;i++)if(Mathf.Abs(before[i].r-after[i].r)>2||Mathf.Abs(before[i].g-after[i].g)>2||Mathf.Abs(before[i].b-after[i].b)>2)changed++;
            Destroy(patch);
            Require(changed<before.Length*.002f,"Station monitor flickered during radio silence: "+changed+" pixels");
            Debug.Log("SIGNAL STABLE DISPLAY: "+changed+" changed pixels / "+before.Length);
        }

        private IEnumerator CheckMonitorOrder(StationDirector app)
        {
            var room=app.CurrentRoom;
            var map=room.transform.Find("Instruments/Map terminal");
            var audit=room.transform.Find("Instruments/Radio terminal");
            Require(map.localPosition.x<0&&audit.localPosition.x>0,"Map/audit order does not match PU-01 and PU-03");
            var artwork=map.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial.mainTexture;
            Require(artwork==Resources.Load<Texture2D>(MonitorTextureFactory.ArtistMapResource),"PU-01 lost its artist map");
            foreach(var screen in new[]{map,audit})
            {
                room.SnapToDesk();
                Physics.SyncTransforms();
                var center=screen.GetComponentInChildren<MonitorSurface>().transform.position;
                var ray=new Ray(room.WorldCamera.transform.position,center-room.WorldCamera.transform.position);
                Require(Physics.Raycast(ray,out var hit,8,RoomInteractionGeometry.RaycastMask),"Monitor cannot be pointed at");
                var control=hit.collider.GetComponentInParent<StationInteractable>();
                Require(control!=null&&control.action==(screen==map?RoomAction.FocusMap:RoomAction.FocusCommunications),
                    "Monitor picking reached a different instrument");
                room.Activate(control);
                var rig=room.WorldCamera.GetComponent<StationCameraRig>();
                yield return WaitFor(()=>rig.IsSettled);
                Require(room.WorldCamera.transform.position.x*(screen==map?-1f:1f)>.5f,
                    "Monitor inspection moved to the other display");
            }
            room.ReturnToDesk();
            yield return WaitFor(()=>room.WorldCamera.GetComponent<StationCameraRig>().IsSettled);
        }

        private IEnumerator CheckDeskCdPlayer(StationDirector app)
        {
            var room=app.CurrentRoom;
            var device=room.transform.Find("Instruments/Desk CD player");
            Require(device!=null&&device.GetComponentsInChildren<MeshFilter>().Length>=8,"Baked CD player missing");
            var hit=device.GetComponent<StationInteractable>();
            Require(device.Find("CD insert title").GetComponent<Renderer>().localBounds.size.x<.119f,
                "CD booklet title overflows its case");
            Require(device.Find("Compact disc marking").GetComponent<Renderer>().localBounds.size.x<.108f,
                "CD player face lettering overflows its fascia");
            room.SnapToDesk();
            var camera=room.WorldCamera;
            yield return CaptureRoomView("cd-player-desk",camera.transform.position,camera.transform.position+camera.transform.forward);
            Physics.SyncTransforms();
            Vector3 front=device.TransformPoint(new Vector3(.04f,.092f,-.10f));
            var ray=new Ray(camera.transform.position,front-camera.transform.position);
            Require(Physics.Raycast(ray,out var contact,8,RoomInteractionGeometry.RaycastMask)&&
                contact.collider.GetComponentInParent<StationInteractable>()==hit,"CD player is blocked by desk clutter");
            room.Activate(hit);
            Require(room.CurrentFocus=="cd-player","CD player click did not open its inspection view");
            var rig=camera.GetComponent<StationCameraRig>();
            yield return WaitFor(()=>rig.IsSettled);
            yield return CaptureRoomView("cd-player-close",camera.transform.position,camera.transform.position+camera.transform.forward);
            yield return CaptureRoomView("cd-player-rear",device.TransformPoint(new Vector3(.38f,.27f,.49f)),
                device.TransformPoint(new Vector3(.025f,.06f,.055f)));

            var music=room.MusicPlayer;
            var speaker=device.GetComponentInChildren<AudioSource>();
            Require(music.TrackCount==10&&!music.Playing&&speaker.spatialBlend==1,"CD must start silent with ten spatial tracks");
            var play=device.Find("CD play and stop").GetComponent<StationInteractable>();
            var next=device.Find("CD next track").GetComponent<StationInteractable>();
            foreach(var control in new[]{play,next,device.Find("CD volume control").GetComponent<StationInteractable>()})
            {
                var buttonRay=new Ray(camera.transform.position,control.transform.position-camera.transform.position);
                Require(Physics.Raycast(buttonRay,out var buttonHit,8,RoomInteractionGeometry.RaycastMask)&&
                    buttonHit.collider.GetComponentInParent<StationInteractable>()==control,"A CD control cannot be clicked");
            }
            float tuning=room.Radio.FrequencyMhz;
            room.Activate(play);
            yield return WaitFor(()=>speaker.isPlaying);
            for(int track=1;track<=10;track++)
            {
                Require(music.TrackNumber==track&&speaker.clip.channels==1&&speaker.clip.loadType==AudioClipLoadType.Streaming&&
                    speaker.clip.length>30,"Missing or incorrectly imported CD clip "+track);
                if(track<10)room.Activate(next);
            }
            yield return WaitFor(()=>speaker.isPlaying);
            speaker.timeSamples=speaker.clip.samples-speaker.clip.frequency/3;
            yield return WaitFor(()=>music.TrackNumber==1);
            Require(room.Radio.FrequencyMhz==tuning,"CD player retuned emergency communications");
            app.ToggleQuietPause();
            yield return null;
            yield return null;
            Require(!speaker.isPlaying&&music.Playing,"Quiet pause stopped the CD selection");
            app.ToggleQuietPause();
            yield return WaitFor(()=>speaker.isPlaying);
            Require(music.StepVolume(1)&&Mathf.Approximately(music.Volume,.5f),"CD volume failed to change");
            room.Activate(next);
            yield return CaptureRoomView("cd-player-playing",camera.transform.position,camera.transform.position+camera.transform.forward);
            Require(app.Saves.Save(),"Could not save CD player inspection");
            app.Saves.Repository.Reload();
            var save=app.Saves.Repository.Latest;
            Require(save?.focus=="cd-player"&&save.cdPlaying&&save.cdTrack==1&&Mathf.Approximately(save.cdVolume,.5f),
                "Saved CD player state was rejected");
            room.Activate(play);
            Require(!music.Playing&&!speaker.isPlaying,"CD stop did not mute output");
            music.Restore(save);
            yield return WaitFor(()=>speaker.isPlaying);
            Require(music.TrackNumber==2&&Mathf.Approximately(music.Volume,.5f),"CD settings did not restore");
            room.Activate(play);
            room.ReturnToDesk();
            yield return WaitFor(()=>rig.IsSettled);
        }

        private IEnumerator CaptureRadio(string name) => CaptureRoomView(name,new Vector3(-.95f,1.4f,.46f),new Vector3(-.95f,1.23f,.95f));
        private IEnumerator CaptureRoomView(string name,Vector3 viewPosition,Vector3 look)
        {
            // Diagnostics must never move the player's camera, even for one presented frame.
            var source=StationDirector.Instance.CurrentRoom.WorldCamera;
            Vector3 position=source.transform.position;Quaternion rotation=source.transform.rotation;
            var viewObject=new GameObject("[Offscreen radio capture]");var view=viewObject.AddComponent<Camera>();
            view.CopyFrom(source);view.enabled=false;
            view.transform.position=viewPosition;
            view.transform.LookAt(look);
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;view.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
            }
            finally
            {
                view.targetTexture=null;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);Destroy(image);Destroy(viewObject);
            }
            Require(source.transform.position==position && source.transform.rotation==rotation,"Diagnostic capture moved the gameplay camera");
            Debug.Log("SIGNAL OFFSCREEN CAPTURE: gameplay camera unchanged");
            yield break;
        }

        private IEnumerator CheckPowerVisuals(StationDirector app)
        {
            var clusterRoot = GameObject.Find("[Build-only static geometry]");
            Require(clusterRoot != null && clusterRoot.transform.childCount > 0, "Build-time geometry optimization was not applied");
            foreach (var toggle in app.CurrentRoom.GetComponentsInChildren<StationToggleVisual>())
            {
                var renderer = toggle.lever.GetComponent<Renderer>();
                Require(!renderer.isPartOfStaticBatch && !toggle.indicator.isPartOfStaticBatch, "A movable switch was statically batched");
                var rotation = toggle.lever.localRotation;
                var properties = new MaterialPropertyBlock(); toggle.indicator.GetPropertyBlock(properties);
                Color initial = properties.GetColor("_Color");
                app.CurrentRoom.SendMessage("Execute", toggle.action, SendMessageOptions.RequireReceiver);
                if(toggle.action==RoomAction.ToggleMonitors)
                {
                    yield return new WaitForSecondsRealtime(.18f);
                    CheckScreenTextPower(app);
                    yield return CaptureRoomView("crt-collapse-early",new Vector3(0,1.7f,-.3f),new Vector3(0,1.69f,1.35f));
                    yield return new WaitForSecondsRealtime(.17f);
                    CheckScreenTextPower(app);
                    yield return CaptureRoomView("crt-collapse-middle",new Vector3(0,1.7f,-.3f),new Vector3(0,1.69f,1.35f));
                    yield return new WaitForSecondsRealtime(.65f);
                }
                else yield return new WaitForSecondsRealtime(1);
                toggle.indicator.GetPropertyBlock(properties);
                Require(Quaternion.Angle(rotation, toggle.lever.localRotation) > 10, "Switch lever did not respond after visual caching");
                Require(properties.GetColor("_Color") != initial, "Switch indicator did not change");
                if (toggle.action == RoomAction.ToggleMonitors)
                {
                    foreach(string name in new[]{"Map screen spill","CRT bounce","Audit screen spill"})
                        Require(app.CurrentRoom.transform.Find("Lighting/"+name).GetComponent<Light>().intensity<.01f,"Screen still lights the desk when powered off");
                    foreach (var display in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())
                    {
                        var screen = display.GetComponent<Renderer>();
                        Require(!screen.isPartOfStaticBatch && screen.sharedMaterial.GetFloat("_Power") < .01f, "Monitor did not power off independently");
                    }
                }
                if (toggle.action == RoomAction.ToggleLamp)
                {
                    Require(app.CurrentRoom.transform.Find("Lighting/Desk lamp light").GetComponent<Light>().intensity == 0, "Desk lamp remained lit");
                    Require(!app.CurrentRoom.transform.Find("Lighting/Desk lamp haze").GetComponent<Renderer>().enabled,"Lamp haze stayed visible when the lamp was off");
                    yield return Capture("lighting-lamp-off");
                }
                if (toggle.action == RoomAction.ToggleExterior)
                    Require(app.CurrentRoom.transform.Find("Lighting/Exterior lamp light").GetComponent<Light>().intensity == 0, "Exterior lamp remained lit");
                app.CurrentRoom.SendMessage("Execute", toggle.action, SendMessageOptions.RequireReceiver);
                yield return new WaitForSecondsRealtime(1);
                Require(Quaternion.Angle(rotation, toggle.lever.localRotation) < .01f, "Switch did not return to its initial state");
            }
            foreach (var display in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())
                Require(display.GetComponent<Renderer>().sharedMaterial.GetFloat("_Power") > .99f, "Monitor power animation failed to restore");
            Require(!app.CurrentRoom.Journal.leftPage.GetComponent<Renderer>().isPartOfStaticBatch, "Journal pages were statically batched");
        }

        private void CheckScreenTextPower(StationDirector app)
        {
            foreach(var display in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())
            {
                float power=display.GetComponent<Renderer>().sharedMaterial.GetFloat("_Power");
                foreach(var label in display.transform.parent.GetComponentsInChildren<TextMesh>())
                {
                    var material=label.GetComponent<Renderer>().sharedMaterial;
                    if(label.name!="Screen heading"&&label.name!="Screen footer"&&label.name!="Audit shortcut"&&label.name!="Channel index"&&label.name!="Map node number"&&label.name!="Base annotation")continue;
                    Require(material.shader.name=="Signal/CRTText"&&Mathf.Abs(material.GetFloat("_Power")-power)<.001f,"Screen text power differs from its glass");
                }
            }
        }

        private IEnumerator CheckQuietPause(StationDirector app)
        {
            app.ToggleQuietPause();
            Require(app.IsQuietPaused&&app.IsPaused&&!app.IsOverlayOpen&&Time.timeScale==0,"Quiet pause state is inconsistent");
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q("modal-veil")==null,"Quiet pause opened a modal");
            var snow=app.CurrentRoom.transform.Find("Snow outside the window").GetComponent<ParticleSystem>();
            yield return null;float snowTime=snow.time,worldTime=Time.time;
            var weather=app.CurrentRoom.GetComponent<WindowBlizzard>();float weatherTime=weather.AnimationTime;
            yield return Click("Досье");yield return new WaitForSecondsRealtime(1.2f);
            Require(app.CurrentRoom.WorldCamera.transform.position.z>.3f,"Journal camera animation stalled on quiet pause");
            Require(Mathf.Abs(snow.time-snowTime)<.001f&&Mathf.Abs(Time.time-worldTime)<.001f,"Quiet pause allowed world time to advance");
            Require(Mathf.Abs(weather.AnimationTime-weatherTime)<.001f,"Window blizzard moved during quiet pause");
            var journal=app.CurrentRoom.Journal;journal.Turn(1);Require(journal.CurrentPage==1,"Quiet pause blocked reading next dossier");journal.Turn(-1);
            yield return Capture("02a-quiet-journal");
            yield return Click("Общий вид");yield return new WaitForSecondsRealtime(.9f);
            yield return WaitForCamera(app);
            Require(app.CurrentRoom.CurrentFocus=="desk"&&app.CurrentRoom.WorldCamera.transform.position.z<0&&app.IsQuietPaused,"Inspecting desk changed pause state: focus="+app.CurrentRoom.CurrentFocus+" camera="+app.CurrentRoom.WorldCamera.transform.position+" pause="+app.PauseState+" overlay="+app.IsOverlayOpen+" audit="+app.UI.IsAuditOpen);
            yield return Click("▶   Продолжить");
            Require(!app.IsPaused&&!app.IsOverlayOpen&&Time.timeScale==1,"GUI pause did not simply resume quiet pause");
            yield return Click("Карта");yield return new WaitForSecondsRealtime(.1f);
            app.ToggleQuietPause();yield return Click("Досье");yield return new WaitForSecondsRealtime(.2f);
            yield return Click("Общий вид");app.ToggleQuietPause();yield return new WaitForSecondsRealtime(.9f);
            yield return WaitForCamera(app);
            Require(!app.IsPaused&&app.CurrentRoom.WorldCamera.transform.position.z<0,"Mid-animation quiet pause left a stuck camera");
            bool reduced=app.Preferences.ReducedMotion;app.Preferences.SetReducedMotion(true);
            app.ToggleQuietPause();yield return Click("Досье");yield return null;
            Require(app.IsQuietPaused&&app.CurrentRoom.WorldCamera.transform.position.z>.3f,"Reduced-motion quiet inspection failed");
            app.ShowSettings();app.ToggleQuietPause();Require(app.IsQuietPaused&&app.IsOverlayOpen,"Middle mouse changed quiet pause under settings");
            app.CloseSettings();Require(app.IsQuietPaused&&!app.IsOverlayOpen&&Time.timeScale==0,"Closing settings lost prior quiet pause");
            app.ToggleQuietPause();Require(!app.IsPaused&&Time.timeScale==1,"Second middle click did not resume");
            app.Preferences.SetReducedMotion(reduced);yield return Click("Общий вид");yield return new WaitForSecondsRealtime(.9f);
        }

        private static IEnumerator WaitForCamera(StationDirector app)
        {
            float deadline=Time.realtimeSinceStartup+4;
            var rig=app.CurrentRoom.WorldCamera.GetComponent<StationCameraRig>();
            while(!rig.IsSettled&&Time.realtimeSinceStartup<deadline)yield return null;
        }

        private IEnumerator Click(string caption)
        {
            if(caption=="Связь")
            {
                var room=StationDirector.Instance.CurrentRoom;StationInteractable terminal=null;
                foreach(var target in room.GetComponentsInChildren<StationInteractable>())if(target.action==RoomAction.FocusCommunications){terminal=target;break;}
                Require(terminal!=null,"Physical communications terminal missing");room.Activate(terminal);yield return null;yield break;
            }
            yield return new WaitForEndOfFrame();
            var root=StationDirector.Instance.UI.GetComponent<UIDocument>().rootVisualElement;
            var button=root.Query<Button>().ToList().Find(b=>b.resolvedStyle.display!=DisplayStyle.None&&(b.text==Localization.Text(caption)||b.tooltip==Localization.Text(caption)));
            Require(button!=null,"Button missing: "+caption);
            var origin=RuntimePanelUtils.ScreenToPanel(root.panel,Vector2.zero);
            var edge=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(Screen.width,Screen.height));
            Vector2 point=button.worldBound.center;
            var screen=new Vector2((point.x-origin.x)/(edge.x-origin.x)*Screen.width,(1-(point.y-origin.y)/(edge.y-origin.y))*Screen.height);
            Require(screen.x>0&&screen.x<Screen.width&&screen.y>0&&screen.y<Screen.height,"Button is outside the viewport: "+caption);
            Require(StationDirector.Instance.UI.IsPointerOverControl(screen),"Button hit test failed: "+caption);
            StationDirector.Instance.UI.ProcessPointer(screen,true,false);
            Require(StationDirector.Instance.UI.InputConsumedThisFrame,"UI did not reserve the pointer: "+caption);
            StationDirector.Instance.UI.ProcessPointer(screen,false,true);
            yield return null;
            if(caption=="НАЧАТЬ СМЕНУ     →"&&root.Q("new-shift-confirm")!=null)yield return Click("НАЧАТЬ ЗАНОВО  →");
        }

        private void CheckWorkstation(StationDirector app)
        {
            RoomPowerWiring.ValidateDeskClearance(app.CurrentRoom.transform);
            var wires=app.CurrentRoom.transform.Find("Power wiring");
            Require(wires!=null && wires.Find("Lamp feed")!=null,"Lamp mains lead missing");
            Require(wires.Find("Radio feed")!=null && app.CurrentRoom.transform.Find("Instruments/Receiver mains connection")==null,"Radio still uses a separate scattered socket");
            var stripBounds=wires.Find("Power strip and outlet").GetComponent<MeshFilter>().sharedMesh.bounds.size;
            Require(stripBounds.x>stripBounds.y*4,"Mains sockets are not aligned horizontally");
            for(int i=0;i<3;i++)Require(wires.Find("Monitor feed "+i)!=null,"Monitor mains lead missing");
            Require(wires.GetComponentsInChildren<MeshFilter>().Length==2,"Wiring must use two meshes rather than per-segment renderers");
            var instruments=app.CurrentRoom.transform.Find("Instruments");
            var center=instruments.Find("Security terminal");
            var left=instruments.Find("Map terminal");var right=instruments.Find("Radio terminal");
            Require(Vector3.Distance(center.TransformPoint(new Vector3(-.47f,0,-.295f)),left.TransformPoint(new Vector3(.47f,0,-.295f)))<.002f,"Left front corner is not joined to center monitor");
            Require(Vector3.Distance(center.TransformPoint(new Vector3(.47f,0,-.295f)),right.TransformPoint(new Vector3(-.47f,0,-.295f)))<.002f,"Right front corner is not joined to center monitor");
            var screen=center.Find("Display").GetComponent<MeshFilter>().sharedMesh.bounds.size;
            Require(Mathf.Abs(screen.x/screen.y-4f/3f)<.002f,"Screen image is stretched beyond 4:3");
            Physics.SyncTransforms();
            foreach(var toggle in app.CurrentRoom.GetComponentsInChildren<StationToggleVisual>())
            {
                var point=app.CurrentRoom.WorldCamera.WorldToScreenPoint(toggle.lever.position);
                Require(point.x>0 && point.x<Screen.width && point.y>0 && point.y<Screen.height,"A power switch is outside the desk view");
                var ray=app.CurrentRoom.WorldCamera.ScreenPointToRay(point);
                Require(Physics.Raycast(ray,out var hit,8),"Power switch has no mouse collider");
                var control=hit.collider.GetComponentInParent<StationInteractable>();
                Require(control!=null && control.action==toggle.action,"Power switch is occluded by another collider");
            }
        }

        private IEnumerator WaitFor(Func<bool> predicate)
        {
            while (!predicate()) yield return null;
        }
        private IEnumerator Capture(string name)
        {
            StationDirector.Instance.UI.SetTooltip(null,null);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
            yield return null;
        }
        private void Require(bool condition, string message)
        {
            if (condition) return;
            Finish(false, message);
            throw new InvalidOperationException(message);
        }
        private void Update()
        {
            if(Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)||Input.GetMouseButtonDown(2))Debug.Log("SIGNAL AUTOMATION: ignored physical mouse gesture during injected-input run");
            if (!finished && Time.realtimeSinceStartup - started > 420) Finish(false, "Player smoke test timed out");
        }
        private void Finish(bool passed, string message)
        {
            if (finished) return;
            finished = true;
            StationDirector.Instance?.Preferences.SetLanguage(originalLanguage);
            File.WriteAllText(Path.Combine(output, "result.txt"), (passed ? "PASS\n" : "FAIL\n") + message + "\nUnity " + Application.unityVersion + "\n");
            Debug.Log("SIGNAL PLAYER SMOKE " + (passed ? "PASS: " : "FAIL: ") + message);
            Application.Quit(passed ? 0 : 1);
        }
    }
}

#endif

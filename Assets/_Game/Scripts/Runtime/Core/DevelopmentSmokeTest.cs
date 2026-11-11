using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Signal.Room;

namespace Signal.Core
{
    /// <summary>Opt-in command-line verification of the actual player, never enabled during normal play.</summary>
    public sealed class DevelopmentSmokeTest : MonoBehaviour
    {
        private string output;
        private float started;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-signal-smoke-output");
            if (flag < 0 || flag + 1 >= args.Length) return;
            var runner = new GameObject("[Development smoke test]").AddComponent<DevelopmentSmokeTest>();
            DontDestroyOnLoad(runner.gameObject);
            runner.output = Path.GetFullPath(args[flag + 1]);
            Directory.CreateDirectory(runner.output);
        }

        private IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            yield return WaitFor(() => StationDirector.Instance != null);
            var app = StationDirector.Instance;
            yield return WaitFor(() => app.Stage == AppStage.Splash);
            yield return new WaitForSecondsRealtime(1.9f);
            yield return Capture("00-splash");
            yield return WaitFor(() => app.Stage == AppStage.Title && app.UI.Fade < .01f);
            yield return Capture("01-title");
            app.ToggleQuietPause();Require(!app.IsPaused,"Middle mouse must not pause title");
            yield return Click("Достижения");Require(app.IsOverlayOpen,"Collection did not open on first click");
            Require(!app.Discoveries.ConsultantFound,"Smoke profile must start locked");yield return Capture("01a-collection-locked");
            yield return Click("НАЗАД  →");
            yield return Click("НАЧАТЬ СМЕНУ     →");
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Capture("01b-arrival");
            app.ToggleQuietPause();Require(!app.IsPaused,"Middle mouse must not interrupt arrival");
            yield return WaitFor(() => app.Stage == AppStage.Room);
            yield return new WaitForSecondsRealtime(1);
            Require(app.CurrentRoom.Powered, "Room power missing");CheckWorkstation(app);
            yield return Capture("02-room");
            yield return CheckPowerVisuals(app);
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
                yield return Click("К пульту");yield return new WaitForSecondsRealtime(.85f);
                Require(app.CurrentRoom.WorldCamera.transform.position.z<0,"Return to desk failed on first click from "+focus);
                Require(app.CurrentRoom.Journal.CurrentPage==pageBefore,"UI click leaked to the journal");
            }
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            yield return Click("Ⅱ   Пауза");yield return Click("Настройки");Debug.Log("SIGNAL UI WINDOW CHECK "+Screen.width+"x"+Screen.height);yield return Capture("03b-settings-small");
            yield return Click("ГОТОВО  →");yield return Click("ПРОДОЛЖИТЬ СМЕНУ  →");
            app.Preferences.ApplyDisplay();yield return new WaitForSecondsRealtime(.5f);
            yield return Click("Карта");yield return new WaitForSecondsRealtime(1.5f);
            Require(app.CurrentRoom.WorldCamera.transform.position.z>0,"Map focus failed");yield return Capture("04-map");
            yield return Click("Досье");yield return new WaitForSecondsRealtime(1.5f);yield return Capture("05-journal");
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
            Require(journal.CurrentPage==11&&app.Discoveries.ConsultantPending&&!app.Discoveries.ConsultantFound,"Secret must be pending, not awarded during play");
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q("discovery-toast").resolvedStyle.display==DisplayStyle.None,"In-session achievement toast is visible");
            Require(!app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Exists(b=>b.text=="Достижения"||b.text=="Пасхалки"),"Achievement menu button leaked into active play");
            yield return new WaitForSecondsRealtime(.5f);yield return Capture("05f-secret-no-notification");
            journal.Turn(1);Require(journal.CurrentPage==11,"Journal turned past right boundary");
            journal.Turn(-1);journal.Turn(1);Require(notifications==0,"Achievement was announced during play");
            string key="Signal.Test.Reload."+Guid.NewGuid().ToString("N");
            using(var first=new DiscoveryCollection(key))
            {
                Require(first.ObserveConsultant(),"First discovery should be recorded");Require(!first.ConsultantFound,"Achievement awarded before session end");
                Require(first.CompleteSession(),"Completion should award achievement");
                using(var reloaded=new DiscoveryCollection(key))Require(reloaded.ConsultantFound,"Achievement did not persist");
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
            Require(app.Discoveries.ConsultantFound&&notifications==1,"Achievement must be awarded once on session completion");
            yield return new WaitForSecondsRealtime(.5f);yield return Capture("08-achievement-after-session");
            yield return Click("Достижения");yield return Capture("09-achievements");yield return Click("НАЗАД  →");
            yield return Click("НАЧАТЬ СМЕНУ     →");
            yield return WaitFor(() => app.Stage == AppStage.Room);
            Require(app.CurrentRoom.Powered, "Second start failed");
            Finish(true, "Build-time geometry clusters, dynamic exclusions, all power switches/indicators and monitor power animations; quiet pause/resume, camera transitions with frozen world, journal inspection, modal/settings safeguards, return-to-menu reset, and first-click UI routing at full-screen and resized window, journal-to-desk, pause/menu/settings, 24 journal spreads, blank pages, both boundaries, pending discovery with no in-session notification, achievement at session end, persistence, collection and restart passed.");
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
                yield return new WaitForSecondsRealtime(1);
                toggle.indicator.GetPropertyBlock(properties);
                Require(Quaternion.Angle(rotation, toggle.lever.localRotation) > 10, "Switch lever did not respond after visual caching");
                Require(properties.GetColor("_Color") != initial, "Switch indicator did not change");
                if (toggle.action == RoomAction.ToggleMonitors)
                    foreach (var display in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())
                    {
                        var screen = display.GetComponent<Renderer>();
                        Require(!screen.isPartOfStaticBatch && screen.sharedMaterial.GetFloat("_Power") < .01f, "Monitor did not power off independently");
                    }
                if (toggle.action == RoomAction.ToggleLamp)
                    Require(app.CurrentRoom.transform.Find("Lighting/Desk lamp light").GetComponent<Light>().intensity == 0, "Desk lamp remained lit");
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

        private IEnumerator CheckQuietPause(StationDirector app)
        {
            app.ToggleQuietPause();
            Require(app.IsQuietPaused&&app.IsPaused&&!app.IsOverlayOpen&&Time.timeScale==0,"Quiet pause state is inconsistent");
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q("modal-veil")==null,"Quiet pause opened a modal");
            var snow=app.CurrentRoom.transform.Find("Snow outside the window").GetComponent<ParticleSystem>();
            yield return null;float snowTime=snow.time,worldTime=Time.time;
            yield return Click("Досье");yield return new WaitForSecondsRealtime(1.2f);
            Require(app.CurrentRoom.WorldCamera.transform.position.z>.3f,"Journal camera animation stalled on quiet pause");
            Require(Mathf.Abs(snow.time-snowTime)<.001f&&Mathf.Abs(Time.time-worldTime)<.001f,"Quiet pause allowed world time to advance");
            var journal=app.CurrentRoom.Journal;journal.Turn(1);Require(journal.CurrentPage==1,"Quiet pause blocked reading next dossier");journal.Turn(-1);
            yield return Capture("02a-quiet-journal");
            yield return Click("К пульту");yield return new WaitForSecondsRealtime(.9f);
            Require(app.CurrentRoom.WorldCamera.transform.position.z<0&&app.IsQuietPaused,"Inspecting desk changed pause state");
            yield return Click("▶   Продолжить");
            Require(!app.IsPaused&&!app.IsOverlayOpen&&Time.timeScale==1,"GUI pause did not simply resume quiet pause");
            yield return Click("Карта");yield return new WaitForSecondsRealtime(.1f);
            app.ToggleQuietPause();yield return Click("Досье");yield return new WaitForSecondsRealtime(.2f);
            yield return Click("К пульту");app.ToggleQuietPause();yield return new WaitForSecondsRealtime(.9f);
            Require(!app.IsPaused&&app.CurrentRoom.WorldCamera.transform.position.z<0,"Mid-animation quiet pause left a stuck camera");
            bool reduced=app.Preferences.ReducedMotion;app.Preferences.SetReducedMotion(true);
            app.ToggleQuietPause();yield return Click("Досье");yield return null;
            Require(app.IsQuietPaused&&app.CurrentRoom.WorldCamera.transform.position.z>.3f,"Reduced-motion quiet inspection failed");
            app.ShowSettings();app.ToggleQuietPause();Require(app.IsQuietPaused&&app.IsOverlayOpen,"Middle mouse changed quiet pause under settings");
            app.CloseSettings();Require(app.IsQuietPaused&&!app.IsOverlayOpen&&Time.timeScale==0,"Closing settings lost prior quiet pause");
            app.ToggleQuietPause();Require(!app.IsPaused&&Time.timeScale==1,"Second middle click did not resume");
            app.Preferences.SetReducedMotion(reduced);yield return Click("К пульту");yield return new WaitForSecondsRealtime(.9f);
        }

        private IEnumerator Click(string caption)
        {
            yield return new WaitForEndOfFrame();
            var root=StationDirector.Instance.UI.GetComponent<UIDocument>().rootVisualElement;
            var button=root.Query<Button>().ToList().Find(b=>b.text==caption);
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
        }

        private void CheckWorkstation(StationDirector app)
        {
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
            if (!finished && Time.realtimeSinceStartup - started > 110) Finish(false, "Player smoke test timed out");
        }
        private void Finish(bool passed, string message)
        {
            if (finished) return;
            finished = true;
            File.WriteAllText(Path.Combine(output, "result.txt"), (passed ? "PASS\n" : "FAIL\n") + message + "\nUnity " + Application.unityVersion + "\n");
            Debug.Log("SIGNAL PLAYER SMOKE " + (passed ? "PASS: " : "FAIL: ") + message);
            Application.Quit(passed ? 0 : 1);
        }
    }
}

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
            app.StartShift();
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Capture("01b-arrival");
            yield return WaitFor(() => app.Stage == AppStage.Room);
            yield return new WaitForSecondsRealtime(1);
            Require(app.CurrentRoom.Powered, "Room power missing");
            CheckWorkstation(app);
            yield return Capture("02-room");
            app.TogglePause();
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Exists(b=>b.text=="В ГЛАВНОЕ МЕНЮ"),"Pause menu return button missing");
            Require(app.IsPaused && Time.timeScale == 0, "Pause failed");
            app.ShowSettings();
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Slider>() != null, "Settings missing");
            yield return Capture("03-settings");
            app.CloseSettings(); app.TogglePause();
            app.CurrentRoom.Focus("map");
            yield return new WaitForSecondsRealtime(1.5f);
            Require(app.CurrentRoom.WorldCamera.transform.position.z > 0, "Map focus failed");
            yield return Capture("04-map");
            app.CurrentRoom.Focus("journal");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("05-journal");
            var journal=app.CurrentRoom.Journal;
            Require(journal.PageCount==4,"Journal must contain three dossiers and the secret spread");
            foreach(var page in new[]{journal.leftPage,journal.rightPage})
            {
                var ray=app.CurrentRoom.WorldCamera.ScreenPointToRay(app.CurrentRoom.WorldCamera.WorldToScreenPoint(page.position));
                Require(Physics.Raycast(ray,out var pageHit,8)&&pageHit.collider.GetComponent<StationInteractable>()!=null,"Journal page cannot be clicked");
            }
            journal.Turn(1);Require(journal.CurrentPage==1,"Next dossier failed");yield return Capture("05b-dossier-two");
            journal.Turn(1);yield return Capture("05c-dossier-three");
            journal.Turn(1);Require(journal.CurrentPage==3,"Secret spread missing");yield return Capture("05d-secret");
            journal.Turn(1);Require(journal.CurrentPage==3,"Journal turned beyond last spread");
            journal.Turn(-1);Require(journal.CurrentPage==2,"Previous dossier failed");
            journal.Turn(-10);Require(journal.CurrentPage==0,"Journal turned before first spread");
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
            app.TogglePause(); app.ReturnToTitle();
            yield return WaitFor(() => app.Stage == AppStage.Title && !app.IsTransitioning);
            Require(!app.IsPaused && Time.timeScale == 1, "Return to menu left time paused");
            app.StartShift();
            yield return WaitFor(() => app.Stage == AppStage.Room);
            Require(app.CurrentRoom.Powered, "Second start failed");
            Finish(true, "Player startup, title, room, settings, pause, camera, second start, monitor corner joints, 4:3 screens, switch mouse colliders, journal page clicks, three dossiers and secret spread passed.");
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
            if (!finished && Time.realtimeSinceStartup - started > 70) Finish(false, "Player smoke test timed out");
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

using System;
using System.IO;
using Signal.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Editor
{
    /// <summary>Real Play Mode lifecycle test. Requires an activated editor and a graphics session.</summary>
    [InitializeOnLoad]
    public static class SmokeTest
    {
        private const string Key = "Signal.SmokeTest.";
        private static double nextCheck;

        static SmokeTest()
        {
            if (SessionState.GetBool(Key + "Running", false)) EditorApplication.update += Update;
        }

        [MenuItem("Лишний сигнал/Проверить запуск в Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before running the smoke test.");
            ProjectTools.ValidateProject();
            if (!Application.isBatchMode) EditorApplication.ExecuteMenuItem("Window/General/Game");
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Bootstrap.unity");
            Directory.CreateDirectory("Builds/SmokeTest");
            SessionState.SetBool(Key + "Running", true);
            SessionState.SetInt(Key + "Stage", 0);
            SessionState.SetString(Key + "Start", EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture));
            EditorApplication.update -= Update; EditorApplication.update += Update;
            EditorApplication.EnterPlaymode();
        }

        private static void Update()
        {
            if (!SessionState.GetBool(Key + "Running", false)) { EditorApplication.update -= Update; return; }
            if (EditorApplication.isCompiling || EditorApplication.timeSinceStartup < nextCheck) return;
            double start = double.Parse(SessionState.GetString(Key + "Start", "0"), System.Globalization.CultureInfo.InvariantCulture);
            if (EditorApplication.timeSinceStartup - start > 100) { Finish(false, "Play Mode test timed out."); return; }
            if (!EditorApplication.isPlaying) return;
            var app = StationDirector.Instance;
            if (app == null) return;
            try
            {
                switch (SessionState.GetInt(Key + "Stage", 0))
                {
                    case 0:
                        if (app.Stage != AppStage.Title || app.UI.Fade > .01f) return;
                        Require(app.CurrentRoom != null && app.CurrentRoom.WorldCamera != null, "Room camera missing on title screen");
                        Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Button>() != null, "Title buttons missing");
                        Capture("01-title"); Advance(1, 1); break;
                    case 1:
                        app.StartShift(); Advance(2, .5); break;
                    case 2:
                        if (app.Stage == AppStage.Intro) { app.Intro.Skip(); return; }
                        if (app.Stage != AppStage.Room) return;
                        Require(app.CurrentRoom.Powered, "Room did not power on during arrival");
                        Require(Vector3.Distance(app.CurrentRoom.WorldCamera.transform.position, new Vector3(0, 1.63f, -.83f)) < .1f, "Arrival camera missed desk pose");
                        Capture("02-room");
                        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-signal-art-review")>=0)CaptureArtReview(app);
                        Advance(3, 1); break;
                    case 3:
                        app.TogglePause(); Require(app.IsPaused && Time.timeScale == 0, "Pause failed");
                        app.ShowSettings(); Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Slider>() != null, "Settings slider missing");
                        app.CloseSettings(); app.TogglePause(); Require(!app.IsPaused && Time.timeScale == 1, "Resume failed");
                        app.CurrentRoom.Focus("map"); Advance(4, 1.5); break;
                    case 4:
                        Require(app.CurrentRoom.WorldCamera.transform.position.z > 0, "Map focus did not move camera");
                        Capture("03-map-focus"); app.CurrentRoom.ReturnToDesk(); Advance(5, 1.5); break;
                    case 5:
                        app.TogglePause(); app.ReturnToTitle(); Advance(6, .5); break;
                    case 6:
                        if (app.Stage != AppStage.Title || app.IsTransitioning) return;
                        Require(!app.IsPaused && Time.timeScale == 1, "Return to menu left paused state");
                        app.StartShift(); Advance(7, .5); break;
                    case 7:
                        if (app.Stage == AppStage.Intro) { app.Intro.Skip(); return; }
                        if (app.Stage != AppStage.Room) return;
                        Require(app.CurrentRoom.Powered, "Second start failed");
                        Finish(true, "Title, arrival, settings, pause, camera focus, return to menu and second start passed."); break;
                }
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }

        private static void CaptureArtReview(StationDirector app)
        {
            var go=new GameObject("Art review camera");var view=go.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                for(int i=0;i<2;i++)
                {
                    view.transform.position=i==0?new Vector3(-2.03f,2.13f,-.32f):new Vector3(0,1.63f,-.83f);
                    view.transform.LookAt(i==0?new Vector3(-3.39f,2.13f,-.32f):new Vector3(0,1.53f,1.55f));
                    view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                    File.WriteAllBytes("Builds/SmokeTest/"+(i==0?"plan-art-review.png":"window-art-review.png"),image.EncodeToPNG());
                }
            }
            finally{RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
        }

        private static void Advance(int stage, double delay)
        {
            SessionState.SetInt(Key + "Stage", stage); nextCheck = EditorApplication.timeSinceStartup + delay;
        }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        private static void Capture(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Builds/SmokeTest/" + name + ".png"));
        }
        private static void Finish(bool passed, string message)
        {
            SessionState.SetBool(Key + "Running", false); EditorApplication.update -= Update;
            Directory.CreateDirectory("Builds/SmokeTest");
            File.WriteAllText("Builds/SmokeTest/result.txt", (passed ? "PASS\n" : "FAIL\n") + message + "\nUnity " + Application.unityVersion + "\n");
            if (passed) Debug.Log("SIGNAL SMOKE TEST PASS: " + message); else Debug.LogError("SIGNAL SMOKE TEST FAIL: " + message);
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            else EditorApplication.ExitPlaymode();
        }
    }
}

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
        private static RenderTexture uiTarget;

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
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-shadow-review")>=0)CaptureShadowReview(app);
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
                        if(CipherNotebookChecks.ProofPath!=null){CipherNotebookChecks.Run(app);CipherNotebookChecks.CaptureNoteInRoom(app);Advance(8,1);break;}
                        Finish(true, "Title, arrival, settings, pause, camera focus, return to menu and second start passed."); break;
                    case 8:
                        SessionState.SetInt(Key+"CipherCapture",0);CipherNotebookChecks.ShowPageForCapture(app,0);BeginUICapture(app);Advance(9,1);break;
                    case 9:
                        int page=SessionState.GetInt(Key+"CipherCapture",0);
                        EndUICapture(app,"cipher-K"+(page+1));
                        if(page<4){page++;SessionState.SetInt(Key+"CipherCapture",page);CipherNotebookChecks.ShowPageForCapture(app,page);BeginUICapture(app);Advance(9,1);break;}
                        app.CloseCipherNotebook();app.ReturnToTitle();Advance(10,1);break;
                    case 10:
                        if(app.Stage!=AppStage.Title||app.IsTransitioning)return;
                        app.ShowDiscoveries();BeginUICapture(app);Advance(11,1);break;
                    case 11:
                        EndUICapture(app,"05-cipher-achievements");app.CloseDiscoveries();Finish(true,"Room lifecycle and five cipher achievements passed.");break;
                }
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }

        private static void CaptureShadowReview(StationDirector app)
        {
            var lamp=app.CurrentRoom.transform.Find("Lighting/Desk lamp light").GetComponent<Light>();float authored=lamp.shadowNearPlane;
            Require(Mathf.Approximately(authored,.48f),"Dispatch shadow near plane was overwritten at runtime");
            Debug.Log("SIGNAL SHADOW REVIEW: authored near="+authored+"; quality="+QualitySettings.GetQualityLevel()+"; shadows="+QualitySettings.shadows+"; pixel lights="+QualitySettings.pixelLightCount);
            var go=new GameObject("Desk shadow review camera");var view=go.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                for(int pose=0;pose<2;pose++)
                {
                    view.transform.position=pose==0?new Vector3(0,1.63f,-.83f):new Vector3(0,2.25f,-.3f);
                    view.transform.LookAt(pose==0?new Vector3(0,1.35f,1f):new Vector3(0,1.11f,.9f));
                    for(int variant=0;variant<2;variant++)
                    {
                        lamp.shadowNearPlane=variant==0?.04f:authored;view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                        File.WriteAllBytes("Builds/SmokeTest/desk-shadows-"+(pose==0?"room-":"detail-")+(variant==0?"before":"after")+".png",image.EncodeToPNG());
                    }
                }
            }
            finally{lamp.shadowNearPlane=authored;RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
        }

        private static void CaptureArtReview(StationDirector app)
        {
            var go=new GameObject("Art review camera");var view=go.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                var positions=new[]{new Vector3(-2.03f,2.13f,-.32f),new Vector3(0,1.63f,-.83f),new Vector3(-3.20f,1.48f,-1.48f),new Vector3(1.88f,1.48f,.51f),new Vector3(-2.77f,2.28f,.43f),new Vector3(-2.40f,2.18f,-1.85f),new Vector3(-1.45f,1.90f,-2.5f),new Vector3(-2.92f,1.14f,-.82f),new Vector3(0,2.25f,-.3f),new Vector3(0,1.63f,-.83f)};
                var looks=new[]{new Vector3(-3.39f,2.13f,-.32f),new Vector3(0,1.53f,1.55f),new Vector3(-2.85f,.84f,-.82f),new Vector3(1.88f,1.24f,1.12f),new Vector3(-2.77f,2.20f,1.27f),new Vector3(-3.37f,2.18f,-1.85f),new Vector3(-2.82f,.70f,-.82f),new Vector3(-2.505f,.855f,-.82f),new Vector3(0,1.11f,.9f),new Vector3(0,1.35f,1.0f)};
                string[] names={"plan","window","chess","family-photo","fishing-photo","party-photo","chess-corner","chess-clock","desktop-detail","desktop-room"};
                string[] objects={"Chess side table/Unfinished chess game"};
                string[] focus={"chess"};
                for(int i=0;i<objects.Length;i++)
                {
                    var prop=app.CurrentRoom.transform.Find("Personal memories/"+objects[i]);
                    Require(prop!=null && prop.GetComponent<Collider>()!=null,"Memory prop missing: "+objects[i]);
                    app.CurrentRoom.Activate(prop.GetComponent<Signal.Room.StationInteractable>());
                    Require(app.CurrentRoom.CurrentFocus==focus[i],"Memory inspection failed: "+focus[i]);
                }
                app.CurrentRoom.SnapToDesk();
                for(int i=0;i<positions.Length;i++)
                {
                    view.transform.position=positions[i];
                    view.transform.LookAt(looks[i]);
                    view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                    File.WriteAllBytes("Builds/SmokeTest/"+names[i]+"-art-review.png",image.EncodeToPNG());
                }
            }
            finally{RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
        }

        private static void BeginUICapture(StationDirector app)
        {
            uiTarget=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32);uiTarget.Create();
            app.UI.GetComponent<UIDocument>().panelSettings.targetTexture=uiTarget;
        }
        private static void EndUICapture(StationDirector app,string name)
        {
            Require(uiTarget!=null,"UI capture target missing");
            var previous=RenderTexture.active;var pixels=new Texture2D(uiTarget.width,uiTarget.height,TextureFormat.RGBA32,false);
            try {RenderTexture.active=uiTarget;pixels.ReadPixels(new Rect(0,0,uiTarget.width,uiTarget.height),0,0);pixels.Apply();File.WriteAllBytes("Builds/SmokeTest/"+name+".png",pixels.EncodeToPNG());}
            finally {app.UI.GetComponent<UIDocument>().panelSettings.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.Destroy(pixels);uiTarget.Release();UnityEngine.Object.Destroy(uiTarget);uiTarget=null;}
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

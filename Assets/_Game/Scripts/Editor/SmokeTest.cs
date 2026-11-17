using System;
using System.IO;
using System.Linq;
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
            if (EditorApplication.timeSinceStartup - start > 300) { Finish(false, "Play Mode test timed out."); return; }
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
                        if(LocalizedCipherChecks.ProofPath!=null){LocalizedCipherChecks.Run(app);app.OpenCipherNotebook();BeginUICapture(app);Advance(50,1);break;}
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-ambient-review")>=0){CheckAmbientDialogue(app);BeginUICapture(app);Advance(40,1);break;}
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-mimic-review")>=0){MimicChecks.Run();app.UI.AcceptPhysicalInput=false;app.OpenInvestigation();BeginUICapture(app);Advance(12,1);break;}
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-monitor-review")>=0)MonitorHousingPreview.Capture(app);
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-lamp-review")>=0)CaptureLampReview(app);
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-shadow-review")>=0)CaptureShadowReview(app);
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-shelf-review")>=0)CaptureShelves(app);
                        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-signal-art-review")>=0)CaptureArtReview(app);
                        Advance(3, 1); break;
                    case 50:
                        EndUICapture(app,"cipher-english-K1");app.UI.ShowCipherNotebook(true);BeginUICapture(app);Advance(51,1);break;
                    case 51:
                        EndUICapture(app,"cipher-english-K5");Localization.SetLanguage(GameLanguage.Russian);BeginUICapture(app);Advance(52,1);break;
                    case 52:
                        EndUICapture(app,"cipher-russian-K5");app.CloseCipherNotebook();Finish(true,"Localized RU/EN notebook: independent records and K5 envelopes, external proof verification, cross-locale rejection, separate persisted permits, five shared achievements, fonts and language switching.");break;
                    case 40:
                        EndUICapture(app,"ambient-speech");MimicChecks.Drain(app.Investigation);app.UI.ShowRoom();BeginUICapture(app);Advance(41,1);break;
                    case 41:
                        EndUICapture(app,"ambient-choices");MimicChecks.Click(app,"investigation-history");Require(app.Investigation.Current!=null,"Response click did not start the answer");
                        app.CurrentRoom.Focus("map");Require(!app.IsOverlayOpen,"Dialogue blocks room inspection");BeginUICapture(app);Advance(42,1.2);break;
                    case 42:
                        EndUICapture(app,"ambient-map");app.CurrentRoom.Focus("journal");SessionState.SetFloat(Key+"SpeechHold",app.Investigation.State.speechElapsed);BeginUICapture(app);Advance(43,1.2);break;
                    case 43:
                        Require(Mathf.Approximately(app.Investigation.State.speechElapsed,SessionState.GetFloat(Key+"SpeechHold",-1)),"Reading dossiers advanced the dialogue");EndUICapture(app,"ambient-dossier");
                        app.CurrentRoom.ReturnToDesk();Localization.SetLanguage(GameLanguage.English);BeginUICapture(app);Advance(44,1);break;
                    case 44:
                        EndUICapture(app,"ambient-english");Localization.SetLanguage(GameLanguage.Russian);app.ToggleQuietPause();
                        SessionState.SetString(Key+"AmbientSave",JsonUtility.ToJson(app.Investigation.State));SessionState.SetInt(Key+"AmbientLog",app.CurrentRoom.Communications.Entries.Count);app.ReturnToTitle();Advance(45,1);break;
                    case 45:
                        if(app.Stage!=AppStage.Title||app.IsTransitioning)return;app.ContinueShift();Advance(46,1);break;
                    case 46:
                        if(app.Stage!=AppStage.Room||app.IsTransitioning)return;
                        Require(JsonUtility.ToJson(app.Investigation.State)==SessionState.GetString(Key+"AmbientSave",""),"Saved speech timer or narrative state changed on continue");
                        Require(app.CurrentRoom.Communications.Entries.Count==SessionState.GetInt(Key+"AmbientLog",-1),"Continue duplicated dialogue log");
                        Require(app.IsQuietPaused,"Continue must remain paused");app.ToggleQuietPause();MimicChecks.Drain(app.Investigation);
                        MimicChecks.Choose(app.Investigation,"meet0");MimicChecks.Choose(app.Investigation,"return");MimicChecks.RestorePower(app.Investigation);
                        app.UI.ShowRoom();BeginUICapture(app);Advance(47,1);break;
                    case 47:
                        EndUICapture(app,"ambient-gate-choices");
                        var choiceRoot=app.UI.GetComponent<UIDocument>().rootVisualElement;
                        choiceRoot.Q<ScrollView>("radio-choices").ScrollTo(choiceRoot.Q<Button>("investigation-admit"+app.Investigation.Slot(0)));Advance(49,.6);break;
                    case 49:
                        MimicChecks.Click(app,"investigation-admit"+app.Investigation.Slot(0));Require(!app.IsOverlayOpen,"Admission should apply immediately without confirmation");Advance(48,.6);break;
                    case 48:
                        MimicChecks.Choose(app.Investigation,"isolate01");MimicChecks.Choose(app.Investigation,"heat");MimicChecks.Choose(app.Investigation,"admit"+app.Investigation.Slot(2));MimicChecks.Choose(app.Investigation,"admit"+app.Investigation.Slot(3));
                        app.Investigation.Admit(0);Require(app.UI.IsEndingVisible,"Ending did not open automatically");
                        while(app.Investigation.Current!=null)app.TickInvestigation(60);
                        Require(app.Investigation.Finished,"Ending did not advance automatically");
                        CaptureReminder(app);Finish(true,"Ambient dialogue: automatic speech, waiting choices, pause/audit/dossier/radio holds, real mouse choice, free room inspection, save/resume without duplicate log, direct admission choice and automatic illustrated ending; 576 mimic configurations.");break;
                    case 12:
                        if(!app.Investigation.State.started)app.Investigation.Choices()[0].Select();MimicChecks.Require(app.Investigation.Current!=null,"Mouse roll call did not start");Advance(13,1);break;
                    case 13:
                        EndUICapture(app,"mimic-roll-call");MimicChecks.Drain(app.Investigation);MimicChecks.Choose(app.Investigation,"history");MimicChecks.Choose(app.Investigation,"meet0");MimicChecks.Choose(app.Investigation,"objects");MimicChecks.Choose(app.Investigation,"return");MimicChecks.RestorePower(app.Investigation);
                        app.CloseInvestigation();app.CurrentRoom.Focus("camera");Advance(14,2);break;
                    case 14:
                        MimicChecks.CaptureCheckpoint(app);app.OpenInvestigation();BeginUICapture(app);Advance(15,1);break;
                    case 15:
                        EndUICapture(app,"mimic-gate-choices");
                        MimicChecks.Choose(app.Investigation,"isolate01");MimicChecks.Choose(app.Investigation,"heat");
                        MimicChecks.Require(app.Saves.Save(),"Mimic save failed");app.Saves.Repository.Reload();MimicChecks.Require(app.Saves.Repository.HasSave&&app.Saves.Repository.Latest.mimic.heated,"Mimic save did not reload");
                        MimicChecks.Choose(app.Investigation,"admit"+app.Investigation.Slot(2));MimicChecks.Choose(app.Investigation,"admit"+app.Investigation.Slot(3));
                        BeginUICapture(app);Advance(16,1);break;
                    case 16:
                        EndUICapture(app,"mimic-safe-admission");
                        MimicChecks.Click(app,"investigation-admit"+app.Investigation.Slot(0));BeginUICapture(app);Advance(17,1);break;
                    case 17:
                        EndUICapture(app,"mimic-admission");MimicChecks.Require(app.Investigation.State.outcome==1,"Immediate mouse admission did not resolve good ending");
                        Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Image>("ending-art")?.image!=null,"Illustrated epilogue is missing");BeginUICapture(app);Advance(22,1);break;
                    case 22:
                        EndUICapture(app,"mimic-good-frame-01");app.Investigation.Next();
                        while(app.Investigation.Current!=null&&Signal.Presentation.StationUI.EndingFrame(app.Investigation.State)=="MimicGoodArrival")app.Investigation.Next();BeginUICapture(app);Advance(23,1);break;
                    case 23:
                        EndUICapture(app,"mimic-good-frame-02");MimicChecks.Drain(app.Investigation);BeginUICapture(app);Advance(18,1);break;
                    case 18:
                        EndUICapture(app,"mimic-good-ending");Localization.SetLanguage(GameLanguage.English);BeginUICapture(app);Advance(19,1);break;
                    case 19:
                        EndUICapture(app,"mimic-good-ending-en");Localization.SetLanguage(GameLanguage.Russian);app.CloseInvestigation();
                        SessionState.SetString(Key+"Mimic",JsonUtility.ToJson(app.Investigation.State));SessionState.SetInt(Key+"MimicLog",app.CurrentRoom.Communications.Entries.Count);
                        app.ReturnToTitle();Advance(20,1);break;
                    case 20:
                        if(app.Stage!=AppStage.Title||app.IsTransitioning)return;
                        app.ContinueShift();Advance(21,1);break;
                    case 21:
                        if(app.Stage!=AppStage.Room||app.IsTransitioning)return;
                        Require(app.IsQuietPaused,"Continued investigation must start quietly paused");
                        Require(JsonUtility.ToJson(app.Investigation.State)==SessionState.GetString(Key+"Mimic",""),"Continue changed contact mapping or story state");
                        Require(app.CurrentRoom.Communications.Entries.Count==SessionState.GetInt(Key+"MimicLog",-1),"Continue duplicated or lost transmissions");
                        app.ToggleQuietPause();Debug.Log("SIGNAL MIMIC RESUME PASS: scene reload preserves identities, positions, doors, outcome and transcript without replay.");Advance(3,1);break;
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
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-mimic-review")>=0)
                        {
                            var narrative=app.Investigation;Require(narrative.State.inside==0&&narrative.State.outcome==0,"New shift reused completed investigation");
                            if(!narrative.State.started)MimicChecks.Choose(narrative,"begin");else MimicChecks.Drain(narrative);MimicChecks.Choose(narrative,"meet1");MimicChecks.Choose(narrative,"return");MimicChecks.RestorePower(narrative);MimicChecks.Choose(narrative,"isolate01");MimicChecks.Choose(narrative,"heat");MimicChecks.Choose(narrative,"admit"+narrative.Slot(2));MimicChecks.Choose(narrative,"admit"+narrative.Slot(3));
                            var defer=narrative.Choices().First(c=>c.Id=="defer");defer.Select();app.OpenInvestigation();BeginUICapture(app);Advance(24,1);break;
                        }
                        if(CipherNotebookChecks.ProofPath!=null){CipherNotebookChecks.Run(app);CipherNotebookChecks.CaptureNoteInRoom(app);Advance(8,1);break;}
                        Finish(true, "Title, arrival, settings, pause, camera focus, return to menu and second start passed."); break;
                    case 24:
                        EndUICapture(app,"mimic-neutral-frame-01");MimicChecks.Drain(app.Investigation);BeginUICapture(app);Advance(25,1);break;
                    case 25:
                        EndUICapture(app,"mimic-neutral-frame-02");app.CloseInvestigation();app.ReturnToTitle();Advance(26,1);break;
                    case 26:
                        if(app.Stage!=AppStage.Title||app.IsTransitioning)return;app.StartShift();Advance(27,1);break;
                    case 27:
                        if(app.Stage==AppStage.Intro){app.Intro.Skip();return;}if(app.Stage!=AppStage.Room)return;
                        if(!app.Investigation.State.started)MimicChecks.Choose(app.Investigation,"begin");else MimicChecks.Drain(app.Investigation);MimicChecks.Choose(app.Investigation,"meet0");MimicChecks.Choose(app.Investigation,"return");MimicChecks.RestorePower(app.Investigation);
                        app.Investigation.Admit(1);app.OpenInvestigation();BeginUICapture(app);Advance(28,1);break;
                    case 28:
                        EndUICapture(app,"mimic-bad-entry-frame-01");MimicChecks.Drain(app.Investigation);BeginUICapture(app);Advance(29,1);break;
                    case 29:
                        EndUICapture(app,"mimic-bad-entry-frame-02");Require(app.Investigation.State.outcome==3,"Bad ending missing");
                        Finish(true,"Mimic investigation, 576 configurations, real mouse commands, scene-reload persistence, three illustrated epilogues, localization, pause and new shifts passed.");break;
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

        private static void CheckAmbientDialogue(StationDirector app)
        {
            MimicChecks.Run();app.UI.AcceptPhysicalInput=false;
            if(!app.Investigation.State.started)app.TickInvestigation(.01f);
            var model=app.Investigation;Require(model.Current!=null,"Radio did not start automatically");
            var ui=app.UI.GetComponent<UIDocument>().rootVisualElement;
            Require(ui.Q("radio-dialogue")!=null&&ui.Q("investigation-next")==null,"Expected ambient subtitle without Next");
            Require(!ui.Query<Button>().ToList().Any(b=>b.text=="ПЕРЕГОВОРЫ"),"Old negotiations button remains");
            model.State.speechElapsed=0;string id=model.Current.id;app.TickInvestigation(.5f);float elapsed=model.State.speechElapsed;Require(elapsed>.4f,"Speech clock did not run");
            app.TogglePause();app.TickInvestigation(100);Require(model.Current.id==id&&model.State.speechElapsed==elapsed,"Menu pause advanced speech");app.TogglePause();
            app.ToggleQuietPause();app.TickInvestigation(100);Require(model.State.speechElapsed==elapsed,"Quiet pause advanced speech");app.ToggleQuietPause();
            app.UI.ToggleAudit();app.TickInvestigation(100);Require(model.State.speechElapsed==elapsed,"Audit reading advanced speech");app.UI.ToggleAudit();
            app.CurrentRoom.Focus("journal");app.TickInvestigation(100);Require(model.State.speechElapsed==elapsed,"Dossier reading advanced speech");app.CurrentRoom.ReturnToDesk();
            app.CurrentRoom.Radio.Tune(false);app.TickInvestigation(100);Require(model.State.speechElapsed==elapsed,"Missing reception advanced speech");app.CurrentRoom.Radio.Tune(true);
            app.TickInvestigation(model.SpeechDuration);Require(model.Current!=null&&model.Current.id!=id&&model.State.speechElapsed==0,"Automatic line change failed");
            var restored=new Signal.Narrative.MimicInvestigation(new Signal.Communications.TransmissionLog(),JsonUtility.FromJson<Signal.Narrative.MimicState>(JsonUtility.ToJson(model.State)));
            Require(restored.Current.id==model.Current.id,"Speech clone failed");
            var state=JsonUtility.ToJson(model.State);MimicChecks.Drain(model);app.TickInvestigation(1000);Require(model.Current==null&&model.State.phase==1,"Choices must wait indefinitely");
            // Restore the current speaking line for the first screenshot without republishing it.
            var original=JsonUtility.FromJson<Signal.Narrative.MimicState>(state);model.State.queue=original.queue;model.State.index=original.index;model.State.phase=original.phase;model.State.afterPhase=original.afterPhase;model.State.speechElapsed=0;
            app.UI.ShowRoom();
        }
        private static void CaptureReminder(StationDirector app)
        {
            foreach(var drawer in app.CurrentRoom.GetComponentsInChildren<Signal.Room.StationDrawer>())if(drawer.focusId=="drawer-right")drawer.Restore(true);
            var reminder=app.CurrentRoom.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Used protocol reminder");
            // Isolate a review camera above the note: the actual printed face is planar and fully readable.
            var paper=reminder.Find("Protocol reminder").GetComponent<MeshFilter>();var text=reminder.GetComponentInChildren<TextMesh>();
            Require(paper.sharedMesh==null||paper.GetComponent<Renderer>().bounds.size.y<.02f,"Reminder sheet is excessively thick");
            Require(text.transform.localPosition.y>.0035f,"Reminder text intersects its paper");
            var cam=new GameObject("Reminder review camera").AddComponent<Camera>();cam.CopyFrom(app.CurrentRoom.WorldCamera);cam.enabled=false;
            var target=RenderTexture.GetTemporary(1280,1080,24);var previous=RenderTexture.active;var image=new Texture2D(1280,1080,TextureFormat.RGB24,false);
            try
            {
                cam.transform.position=reminder.TransformPoint(new Vector3(0,.38f,-.10f));cam.transform.LookAt(reminder.position,reminder.forward);cam.fieldOfView=45;cam.targetTexture=target;cam.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,1080),0,0);image.Apply();File.WriteAllBytes("Builds/SmokeTest/reminder-readable.png",image.EncodeToPNG());
            }
            finally{cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(cam.gameObject);}
        }

        private static void CaptureLampReview(StationDirector app)
        {
            var root=app.CurrentRoom.transform.Find("Instruments/Desk lamp");
            Require(root.Find("Articulated mechanism")!=null,"Articulated desk lamp missing");
            var renderers=root.GetComponentsInChildren<Renderer>();
            Require(renderers.Count(r=>r.name=="Tension spring with hooked ends")==4,"Expected four wound tension springs");
            Require(renderers.Count(r=>r.name=="Lamp bulb")==1,"Expected one visible solid bulb");
            Require(renderers.Any(r=>r.name=="E27 helical thread")&&renderers.Any(r=>r.name=="Continuous flexible power cord"),"Lamp thread or cable missing");
            Require(root.Find("Lamp base").GetComponent<Signal.Room.StationInteractable>()!=null,"Lamp switch collider missing");
            var source=app.CurrentRoom.transform.Find("Lighting/Desk lamp light").GetComponent<Light>();
            Require(Mathf.Approximately(source.shadowNearPlane,.48f),"Lamp shadow tuning lost");
            var shell=root.Find("Lamp shade");Require(Vector3.Angle(-shell.up,source.transform.forward)<.1f,"Shade does not follow lighting cone");
            var mechanism=root.Find("Articulated mechanism");
            var hinge=mechanism.Find("Shade hinge centre");var terminal=mechanism.Find("Upper arm terminal");
            Require(hinge!=null&&terminal!=null,"Physical shade hinge missing");
            var hingeLocal=shell.InverseTransformPoint(hinge.position);
            Require(Mathf.Abs(hingeLocal.y-.220f)<.001f&&Mathf.Abs(new Vector2(hingeLocal.x,hingeLocal.z).magnitude-.082f)<.001f,"Shade hinge must sit outside the socket housing");
            Require(renderers.Count(r=>r.name=="Shade support fork")==2&&renderers.Count(r=>r.name=="Collar hinge lug")==2,"Shade needs two connected fork cheeks and two collar lugs");
            var go=new GameObject("Articulated lamp review camera");var view=go.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                var positions=new[]{new Vector3(0,1.63f,-.83f),new Vector3(-1.35f,1.88f,-.28f),new Vector3(-3.10f,2.0f,-.15f),new Vector3(-.95f,1.47f,.55f),new Vector3(-1.60f,1.61f,.35f),hinge.position+new Vector3(-.12f,.15f,-.50f),hinge.position+new Vector3(-.40f,.17f,.35f)};
                var looks=new[]{new Vector3(0,1.35f,1f),new Vector3(-1.65f,1.66f,1.02f),new Vector3(-1.70f,1.62f,1.02f),shell.position+shell.up*.07f,new Vector3(-1.84f,1.48f,1.02f),hinge.position,hinge.position};
                string[] names={"lamp-desk","lamp-front","lamp-side","lamp-bulb","lamp-springs","lamp-mount-front","lamp-mount-back"};
                for(int i=0;i<positions.Length;i++){view.fieldOfView=i==0?app.Settings.fieldOfView:i==4?38:45;view.transform.position=positions[i];view.transform.LookAt(looks[i]);view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes("Builds/SmokeTest/"+names[i]+".png",image.EncodeToPNG());}
                float intensity=source.intensity;var interact=root.Find("Lamp base").GetComponent<Signal.Room.StationInteractable>();app.CurrentRoom.Activate(interact);app.CurrentRoom.Activate(interact);
                Require(source.intensity==intensity,"Lamp toggle did not restore light");
            }
            finally{RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
            Debug.Log("SIGNAL LAMP PASS: four helical springs, socket, threaded bulb, continuous cable, aligned shade, functional switch and authored shadows.");
        }

        private static void CaptureShelves(StationDirector app)
        {
            var root=app.CurrentRoom.transform.Find("Station wall shelves");Require(root!=null,"Wall shelves missing");
            var legacy=app.CurrentRoom.transform.Find("Room props/Bookshelf");Require(legacy==null||!legacy.gameObject.activeInHierarchy,"Old bookcase remains visible");
            Require(root.GetComponent<Collider>()!=null,"Shelf inspection collider missing");
            var wall=app.CurrentRoom.transform.Find("Architecture/Left wall").GetComponent<Renderer>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())if(filter.name=="Solid walnut shelf")
            {
                float back=filter.transform.TransformPoint(new Vector3(0,0,filter.sharedMesh.bounds.max.z)).x;
                Require(Mathf.Abs(back-wall.bounds.max.x)<.001f,"Shelf rear does not meet wall surface");
            }
            var headphones=root.Find("Hanging station headphones");var hook=root.Find("Headphone wall hook");
            var restingBand=headphones.TransformPoint(new Vector3(0,.133f,0));
            var sleeve=hook.Find("Rounded headband support sleeve").GetComponent<Renderer>();
            float compression=sleeve.bounds.max.y-restingBand.y;
            Require(compression>=0&&compression<=.003f,"Headband must rest on the sleeve with slight pad compression");
            Require(Mathf.Abs(sleeve.bounds.center.x-restingBand.x)<.001f&&Mathf.Abs(sleeve.bounds.center.z-restingBand.z)<.001f,"Headband misses the supporting sleeve");
            Require(Mathf.Abs(hook.TransformPoint(new Vector3(0,0,.006f)).x-wall.bounds.max.x)<.001f,"Headphone mounting plate floats off wall");
            app.CurrentRoom.Activate(root.GetComponent<Signal.Room.StationInteractable>());Require(app.CurrentRoom.CurrentFocus=="station-shelves","Shelf focus failed");
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_Game/Scenes/Title.unity");
            try{foreach(var go in scene.GetRootGameObjects()){var shelf=go.transform.Find("Room props/Bookshelf");Require(shelf==null||!shelf.gameObject.activeSelf,"Title old bookcase still enabled");}}finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
            foreach(string item in new[]{"Line test instrument","Spare handheld radio","Metal vacuum flask","Pair of work gloves","Spare flashlight","Hanging station headphones"})Require(root.Find(item)!=null,"Shelf detail missing: "+item);
            var sketchNames=new[]{"Pinned mountain survey","Pinned ridge study","Pinned antenna study"};
            var sketchFoci=new[]{"mountain-sketch","ridge-sketch","antenna-sketch"};
            Physics.SyncTransforms();
            for(int i=0;i<sketchNames.Length;i++)
            {
                var sheet=root.Find(sketchNames[i]);Require(sheet!=null,"Field sketch missing");
                app.CurrentRoom.Activate(sheet.GetComponent<Signal.Room.StationInteractable>());
                Require(app.CurrentRoom.CurrentFocus==sketchFoci[i],"Sketch click did not select its close-up");
                app.CurrentRoom.WorldCamera.GetComponent<Signal.Room.StationCameraRig>().RestoreFocus(sketchFoci[i]);
                var origin=app.CurrentRoom.WorldCamera.transform.position;
                Require(Physics.Raycast(origin,(sheet.position-origin).normalized,out var hit,1f)&&hit.collider.transform==sheet,"Sketch close-up is obstructed or its collider cannot be clicked");
            }
            var goCamera=new GameObject("Wall shelf review camera");var view=goCamera.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                var positions=new[]{new Vector3(-.65f,1.85f,-1.45f),root.TransformPoint(new Vector3(0,2.13f,-2.2f)),root.TransformPoint(new Vector3(-.42f,2.38f,-.98f)),root.TransformPoint(new Vector3(0,1.93f,-1.05f)),root.TransformPoint(new Vector3(-.34f,2.95f,-.93f)),root.TransformPoint(new Vector3(-1.22f,2.42f,-.77f)),root.TransformPoint(new Vector3(.59f,1.49f,-.52f)),root.TransformPoint(new Vector3(.25f,1.37f,-.72f)),root.TransformPoint(new Vector3(.53f,1.46f,-.19f)),root.TransformPoint(new Vector3(-.27f,1.68f,-1.08f)),root.TransformPoint(new Vector3(-.21f,1.84f,-.5612f)),root.TransformPoint(new Vector3(-.43f,1.32f,-.4312f)),root.TransformPoint(new Vector3(-.10f,1.32f,-.4312f))};
                var looks=new[]{new Vector3(-3.25f,2.04f,1.65f),root.TransformPoint(new Vector3(0,2.12f,-.15f)),root.TransformPoint(new Vector3(-.40f,2.30f,-.18f)),root.TransformPoint(new Vector3(0,1.62f,-.18f)),root.TransformPoint(new Vector3(-.32f,2.90f,-.15f)),root.TransformPoint(new Vector3(-.64f,2.13f,-.025f)),root.TransformPoint(new Vector3(.25f,1.35f,-.12f)),root.TransformPoint(new Vector3(.25f,1.35f,-.13f)),root.TransformPoint(new Vector3(.25f,1.44f,-.10f)),root.TransformPoint(new Vector3(-.20f,1.65f,0)),root.TransformPoint(new Vector3(-.21f,1.84f,-.0012f)),root.TransformPoint(new Vector3(-.43f,1.32f,-.0012f)),root.TransformPoint(new Vector3(-.10f,1.32f,-.0012f))};
                string[] names={"shelves-room","shelves-front","shelves-instrument","shelves-everyday","shelves-archive","shelves-wall-contact","headphone-hook","headphones-front","headphones-support-side","shelves-field-sketches","mountain-sketch-close","ridge-sketch-close","antenna-sketch-close"};
                for(int i=0;i<positions.Length;i++){view.transform.position=positions[i];view.transform.LookAt(looks[i]);view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes("Builds/SmokeTest/"+names[i]+".png",image.EncodeToPNG());}
            }
            finally{RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(goCamera);}
            app.CurrentRoom.SnapToDesk();Debug.Log("SIGNAL SHELVES PASS: old bookcases disabled in both scenes, new shelf props and inspection available.");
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

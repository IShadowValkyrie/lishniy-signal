#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Signal.Persistence;
using Signal.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Core
{
    /// <summary>Opt-in, separate-process save/load verification against an explicitly isolated profile.</summary>
    public sealed class DevelopmentSaveChecks : MonoBehaviour
    {
        private string mode,result;
        private float started;
        private bool finished,captureScreens;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Application.isEditor)return;
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-signal-save-check");
            if(flag<0||flag+1>=args.Length)return;
            if(Array.IndexOf(args,"-signal-save-profile")<0)throw new InvalidOperationException("Save checks require an isolated profile");
            var runner=new GameObject("[Separate-process save checks]").AddComponent<DevelopmentSaveChecks>();DontDestroyOnLoad(runner);
            runner.mode=args[flag+1];runner.captureScreens=Array.IndexOf(args,"-signal-save-capture")>=0;int output=Array.IndexOf(args,"-signal-save-result");
            runner.result=output>=0?args[output+1]:Path.Combine(Application.temporaryCachePath,"save-check.txt");
        }
        private IEnumerator Start()
        {
            started=Time.realtimeSinceStartup;Application.logMessageReceived+=OnLog;
            while(StationDirector.Instance==null||StationDirector.Instance.Stage!=AppStage.Title||StationDirector.Instance.IsTransitioning||StationDirector.Instance.UI.Fade>.01f)yield return null;
            var app=StationDirector.Instance;app.UI.AcceptPhysicalInput=false;
            if(mode=="ciphers")
            {
                CheckCipherProofs();Finish(true,"Both external proof sets, sealed K5 and persistent locale caches passed");yield break;
            }
            if(mode=="invalid")
            {
                Check(!app.Saves.Repository.HasSave,"Invalid slot was accepted");
                Check(!app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Exists(b=>b.text==Localization.Text("ПРОДОЛЖИТЬ     →")),"Continue shown for invalid slot");
                app.ContinueShift();Check(app.Stage==AppStage.Title,"Invalid save left the title");Finish(true);yield break;
            }
            if(mode.StartsWith("write",StringComparison.Ordinal))
            {
                app.StartShift();while(app.Stage!=AppStage.Intro)yield return null;
                if(mode=="write-intro")
                {
                    while(app.Intro.BeatIndex<13){app.Intro.Next();yield return null;}
                    yield return new WaitForSecondsRealtime(.6f);app.ToggleQuietPause();
                    Check(app.Intro.BeatIndex==13,"Unexpected intro checkpoint");
                }
                else
                {
                    app.Intro.Skip();app.CurrentRoom.Focus("journal");yield return new WaitForSecondsRealtime(1.7f);
                    Draw(app.CurrentRoom,0);app.CurrentRoom.Journal.Turn(1);Draw(app.CurrentRoom,1);
                    foreach(var action in new[]{RoomAction.ToggleLamp,RoomAction.ToggleMonitors,RoomAction.ToggleExterior,RoomAction.ToggleReceiver})app.CurrentRoom.SendMessage("Execute",action);
                    app.CurrentRoom.Radio.Tune(true);app.CurrentRoom.Radio.StepFrequency(1);
                    app.CurrentRoom.GetComponentsInChildren<StationDrawer>().First(d=>d.focusId=="drawer-right").Restore(true);
                    app.TogglePause();yield return Click("Сохранить смену");
                    Check(app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Label>().ToList().Exists(l=>l.text==Localization.Text("Смена сохранена")),"Manual save feedback missing");
                    yield return Capture("pause");
                }
                Check(app.Saves.Save()&&app.Saves.Save(),"Could not create save and backup");
                Check(new ShiftSaveRepository(app.Saves.Repository.Path).HasSave,"Written save did not validate");
                // Unwritable locations must fail without throwing or reporting success.
                string blocker=app.Saves.Repository.Path+".blocker";File.WriteAllText(blocker,"file");
                Check(!new ShiftSaveRepository(Path.Combine(blocker,"slot.json")).Write(app.Saves.Repository.Latest),"Failed write reported success");
                Finish(true);yield break;
            }
            Check(app.Saves.Repository.HasSave,"No valid save after process restart");
            if(mode=="read-backup")Check(app.Saves.Repository.RecoveredBackup,"Backup was not recovered");
            var saved=app.Saves.Repository.Latest;yield return Capture("title");yield return Click("ПРОДОЛЖИТЬ     →");
            while(app.IsTransitioning)yield return null;
            Check(app.IsQuietPaused&&Time.timeScale==0&&!app.IsOverlayOpen,"Load did not enter quiet pause");
            Check(app.CurrentRoom.Communications.Entries.Count==saved.transmissions.Length,"Transcript duplicated or disappeared");
            for(int i=0;i<saved.transmissions.Length;i++)
            {
                var actual=app.CurrentRoom.Communications.Entries[i];var expected=saved.transmissions[i];
                Check(actual.Slot==expected.slot&&actual.Text==expected.text&&actual.Source==expected.source&&actual.Time==expected.time,"Stored transmission changed");
            }
            Check(app.CurrentRoom.NightSky.ElapsedHours==2,"Moon did not restore time advance");
            if(mode=="read-intro")
            {
                Check(app.Stage==AppStage.Intro&&app.Intro.BeatIndex==saved.beat&&Mathf.Abs(app.Intro.BeatElapsed-saved.beatElapsed)<.001f,"Intro position was not restored exactly");
                int count=app.CurrentRoom.Communications.Entries.Count;yield return new WaitForSecondsRealtime(.4f);
                Check(app.CurrentRoom.Communications.Entries.Count==count,"Paused load recorded the current line twice");
                Check(app.Intro.SignalCount==3&&app.Intro.RoomPresentation.VisibleSignalCount==3,"Restored signals are invisible while paused");
                app.ToggleQuietPause();app.Intro.Next();yield return new WaitForSecondsRealtime(.1f);
                Check(app.Intro.BeatIndex==saved.beat+1&&app.CurrentRoom.Communications.Entries.Count==count+1,"Resumed intro skipped or duplicated a line");
            }
            else
            {
                Check(app.Stage==AppStage.Room&&app.IntroCompleted,"Completed intro restarted");
                Check(app.CurrentRoom.CurrentFocus=="journal"&&app.CurrentRoom.Journal.CurrentPage==1,"Notebook focus/spread not restored");
                Check(app.CurrentRoom.Radio.IsEmergency&&Mathf.Abs(app.CurrentRoom.Radio.FrequencyMhz-156.825f)<.001f&&app.CurrentRoom.Radio.IsManual,"Manual frequency was not restored");
                Check(!app.CurrentRoom.ReceiverOn,"Receiver power not restored");
                foreach(string name in new[]{"Lighting/Desk lamp light","Lighting/Exterior lamp light"})Check(app.CurrentRoom.transform.Find(name).GetComponent<Light>().intensity==0,"Lamp power not restored");
                foreach(var display in app.CurrentRoom.GetComponentsInChildren<MonitorSurface>())Check(display.GetComponent<Renderer>().sharedMaterial.GetFloat("_Power")==0,"Monitor power not restored");
                Check(app.CurrentRoom.GetComponentsInChildren<StationDrawer>().First(d=>d.focusId=="drawer-right").IsOpen,"Drawer not restored");
                foreach(var leaf in saved.ink)
                {
                    int spread=leaf.leaf/2+ExpeditionJournal.FirstSpread;
                    Check(app.CurrentRoom.Drawing.GetInk(spread,leaf.leaf%2).Pixels.SequenceEqual(leaf.pixels),"Ink pixels changed across process restart");
                }
                Check(saved.ink.Length==2,"Two leaves were not saved");
                if(mode=="autosave")
                {
                    app.CurrentRoom.Radio.StepFrequency(1);float expected=app.CurrentRoom.Radio.FrequencyMhz;
                    yield return new WaitForSecondsRealtime(16);
                    Check(Mathf.Abs(new ShiftSaveRepository(app.Saves.Repository.Path).Latest.frequency-expected)<.001f,"Timed autosave did not persist changed tuning");
                }
                if(mode=="read-room")
                {
                    app.ReturnToTitle();while(app.Stage!=AppStage.Title||app.IsTransitioning)yield return null;
                    app.RequestStartShift();yield return null;yield return Capture("replace-warning");
                    Check(app.UI.GetComponent<UIDocument>().rootVisualElement.Q("new-shift-confirm")!=null,"Replacing save had no warning");
                    yield return Click("НАЗАД  →");Check(app.Saves.Repository.HasSave,"Cancelling new shift lost the slot");
                }
                if(mode=="new-shift")
                {
                    app.ReturnToTitle();while(app.Stage!=AppStage.Title||app.IsTransitioning)yield return null;
                    app.StartShift();while(app.Stage!=AppStage.Intro)yield return null;
                    Check(app.Intro.BeatIndex==0&&app.CurrentRoom.Communications.Entries.Count==1&&app.CurrentRoom.Drawing.StoredLeafCount==0&&app.CurrentRoom.Journal.CurrentPage==0,"New shift inherited saved progress");
                }
            }
            Finish(true);
        }
        [Serializable] private sealed class CipherProof { public string id="",code=""; }
        [Serializable] private sealed class CipherProofPack { public CipherProof[] ru=Array.Empty<CipherProof>(),en=Array.Empty<CipherProof>(); }
        private void CheckCipherProofs()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-signal-localized-cipher-proofs");
            Check(flag>=0&&flag+1<args.Length,"External author proof file required");
            // Only opaque author proofs are read, outside the project. Never log their values.
            var pack=JsonUtility.FromJson<CipherProofPack>(File.ReadAllText(args[flag+1]));
            Check(pack.ru.Length==5&&pack.en.Length==5,"Expected two complete proof sets");
            string key="Signal.Test.Stripping."+Guid.NewGuid().ToString("N");
            var progress=new DiscoveryCollection(key);
            var language=Localization.Language;
            try
            {
                foreach(var locale in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    Localization.SetLanguage(locale);
                    var proofs=locale==GameLanguage.English?pack.en:pack.ru;
                    var foreign=locale==GameLanguage.English?pack.ru:pack.en;
                    for(int i=0;i<4;i++)
                    {
                        string id="K"+(i+1);
                        Check(!progress.SubmitCipherCode(id,foreign[i].code,out _),"Cross-locale proof accepted");
                        Check(progress.SubmitCipherCode(id,proofs[i].code,out _),"Valid proof rejected after stripping");
                    }
                    Check(progress.FifthRecord!=null&&!progress.FifthNoteFound,"Sealed K5 did not require discovery");
                    progress.RevealFifthNote();
                    Check(progress.SubmitCipherCode("K5",proofs[4].code,out _),"K5 proof rejected after stripping");
                }
                Check(progress.CipherCount==5,"Expected five shared achievements");
                var restored=new DiscoveryCollection(key);
                try
                {
                    foreach(var locale in new[]{GameLanguage.Russian,GameLanguage.English})
                    {
                        Localization.SetLanguage(locale);
                        Check(restored.FifthRecord!=null&&restored.FifthNoteFound&&restored.CipherCount==5,"Cipher cache did not deserialize");
                    }
                }
                finally{restored.Dispose();}
            }
            finally{progress.ClearIsolatedProgress();progress.Dispose();Localization.SetLanguage(language);}
        }
        private IEnumerator Capture(string name)
        {
            if(!captureScreens)yield break;
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(result+"-"+name+".png");yield return null;
        }
        private static void Draw(StationRoom room,int leaf)
        {
            var page=leaf==0?room.Journal.leftPage:room.Journal.rightPage;
            for(int i=0;i<12;i++)
            {
                Vector2 point=room.WorldCamera.WorldToScreenPoint(page.TransformPoint(new Vector3(-.10f+i*.018f,.0088f,.06f)));
                room.Drawing.ProcessPointer(point,i==0,true,false,false,false,false);
                if(i==11)room.Drawing.ProcessPointer(point,false,false,true,false,false,false);
            }
            if(room.Drawing.GetInk(room.Journal.CurrentPage,leaf)==null)throw new InvalidOperationException("Save test pencil stroke failed");
        }
        private IEnumerator Click(string caption)
        {
            yield return new WaitForEndOfFrame();var app=StationDirector.Instance;
            var root=app.UI.GetComponent<UIDocument>().rootVisualElement;
            var button=root.Query<Button>().ToList().Find(b=>b.text==Localization.Text(caption)||b.tooltip==Localization.Text(caption));Check(button!=null,"Button missing: "+caption);
            var origin=RuntimePanelUtils.ScreenToPanel(root.panel,Vector2.zero);
            var edge=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(Screen.width,Screen.height));
            var point=button.worldBound.center;var screen=new Vector2((point.x-origin.x)/(edge.x-origin.x)*Screen.width,(1-(point.y-origin.y)/(edge.y-origin.y))*Screen.height);
            Check(screen.x>0&&screen.y>0&&screen.x<Screen.width&&screen.y<Screen.height,"Save button outside viewport");
            app.UI.ProcessPointer(screen,true,false);app.UI.ProcessPointer(screen,false,true);yield return null;
        }
        private void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Exception&&!finished)Finish(false,text);}
        private void Update(){if(!finished&&Time.realtimeSinceStartup-started>120)Finish(false,"Save test timeout");}
        private void Finish(bool passed,string message="")
        {
            if(finished)return;finished=true;Application.logMessageReceived-=OnLog;
            File.WriteAllText(result,(passed?"PASS":"FAIL")+" "+mode+" "+message);
            Debug.Log("SIGNAL SAVE "+(passed?"PASS":"FAIL")+": "+mode+" "+message);
            if(passed)StationDirector.Instance.Quit();else Application.Quit(1);
        }
    }
}

#endif

using System;
using System.IO;
using Signal.Core;
using UnityEngine;

namespace Signal.Persistence
{
    /// <summary>Save scheduling and snapshot assembly, separate from scene/application transitions.</summary>
    public sealed class ShiftPersistence : MonoBehaviour
    {
        public ShiftSaveRepository Repository { get; private set; }
        public bool Restoring { get; set; }
        private StationDirector app;
        private float nextSave;
        public void Initialize(StationDirector director)
        {
            app=director;
            string folder=Application.persistentDataPath;
            if(Application.isEditor)folder=Path.Combine(folder,"Editor");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-signal-save-profile");
            int smoke=Array.IndexOf(args,"-signal-smoke-output");
            if(smoke<0)smoke=Array.IndexOf(args,"-signal-ambient-output");
            if(smoke<0)smoke=Array.IndexOf(args,"-signal-power-output");
            if(smoke<0)smoke=Array.IndexOf(args,"-signal-beresta-output");
            if(smoke>=0&&smoke+1<args.Length)folder=Path.Combine(Path.GetFullPath(args[smoke+1]),"SaveProfile");
            if(flag>=0&&flag+1<args.Length)folder=Path.GetFullPath(args[flag+1]);
#endif
            Repository=new ShiftSaveRepository(Path.Combine(folder,"shift-v1.json"));
            nextSave=Time.unscaledTime+15;
        }
        public bool Save()
        {
            if(Restoring||app==null||app.CurrentRoom==null||(app.Stage!=AppStage.Intro&&app.Stage!=AppStage.Room))return false;
            var save=new ShiftSnapshot {introCompleted=app.Stage==AppStage.Room,beat=Mathf.Max(0,app.Intro.BeatIndex),beatElapsed=app.Stage==AppStage.Room?0:Mathf.Min(app.Intro.BeatElapsed,app.Intro.Beat?.seconds??0),curtain=app.Intro.Curtain};
            app.CurrentRoom.Capture(save);
            if(app.Investigation!=null)save.mimic=JsonUtility.FromJson<Signal.Narrative.MimicState>(JsonUtility.ToJson(app.Investigation.State));
            bool result=Repository.Write(save);nextSave=Time.unscaledTime+15;return result;
        }
        private void Update(){if(Time.unscaledTime>=nextSave){nextSave=Time.unscaledTime+15;if(!app.IsTransitioning)Save();}}
        private void OnApplicationFocus(bool focused){if(!focused)Save();}
        private void OnApplicationQuit(){Save();}
    }
}

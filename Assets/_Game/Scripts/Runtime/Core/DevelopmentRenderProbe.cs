using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace Signal.Core
{
    /// <summary>Opt-in player benchmark. Does not run or alter settings in normal play.</summary>
    public sealed class DevelopmentRenderProbe : MonoBehaviour
    {
        private string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-signal-render-probe");
            if (index < 0 || index + 1 >= args.Length) return;
            var probe = new GameObject("[Render probe]").AddComponent<DevelopmentRenderProbe>();
            DontDestroyOnLoad(probe.gameObject);
            probe.output = Path.GetFullPath(args[index + 1]);
        }
        private IEnumerator Start()
        {
            float deadline = Time.realtimeSinceStartup + 60;
            while (StationDirector.Instance == null || StationDirector.Instance.Stage != AppStage.Title || StationDirector.Instance.IsTransitioning)
            {
                if (Time.realtimeSinceStartup > deadline) { Application.Quit(1); yield break; }
                yield return null;
            }
            var app = StationDirector.Instance;
            app.StartShift();
            while (app.Stage != AppStage.Room)
            {
                if (app.Stage == AppStage.Intro) app.Intro.Skip();
                if (Time.realtimeSinceStartup > deadline) { Application.Quit(1); yield break; }
                yield return null;
            }
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            app.CurrentRoom.SnapToDesk();
            yield return new WaitForSecondsRealtime(3);
            var names = new[] { "Batches Count", "SetPass Calls Count", "Draw Calls Count", "Triangles Count", "GC Allocated In Frame" };
            var recorders = new ProfilerRecorder[names.Length];
            var totals = new double[names.Length];
            var frames = new List<float>(240);
            try
            {
                for (int i = 0; i < names.Length; i++) recorders[i] = ProfilerRecorder.StartNew(i == 4 ? ProfilerCategory.Memory : ProfilerCategory.Render, names[i], 1);
                for (int frame = 0; frame < 240; frame++)
                {
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime * 1000);
                    for (int i = 0; i < names.Length; i++) if (recorders[i].Valid) totals[i] += recorders[i].LastValue;
                }
                frames.Sort();
                var report = new System.Text.StringBuilder();
                report.AppendLine("Unity " + Application.unityVersion + " | " + SystemInfo.graphicsDeviceName);
                report.AppendLine(Screen.width + "x" + Screen.height + "; uncapped; 240 frames; fixed desk camera; player development build");
                report.AppendLine("Frame time median ms: " + frames[120].ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                report.AppendLine("Frame time p95 ms: " + frames[228].ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                for (int i = 0; i < names.Length; i++) report.AppendLine(names[i] + ": " + (recorders[i].Valid ? (totals[i] / 240).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "unavailable"));
                Directory.CreateDirectory(Path.GetDirectoryName(output)); File.WriteAllText(output, report.ToString());
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(output, ".png"));
                yield return new WaitForEndOfFrame(); yield return null;
            }
            finally { foreach (var recorder in recorders) recorder.Dispose(); }
            Application.Quit();
        }
    }
}

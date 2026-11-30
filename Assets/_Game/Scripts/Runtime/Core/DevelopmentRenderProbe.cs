#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
            double titleSeconds=Time.realtimeSinceStartupAsDouble;
            Debug.Log("SIGNAL BENCH TITLE READY");
            var app = StationDirector.Instance;
            app.StartShift();
            while (app.Stage != AppStage.Room)
            {
                if (app.Stage == AppStage.Intro) app.Intro.Skip();
                if (Time.realtimeSinceStartup > deadline) { Application.Quit(1); yield break; }
                yield return null;
            }
            double roomSeconds=Time.realtimeSinceStartupAsDouble;
            Debug.Log("SIGNAL BENCH ROOM READY");
            Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            app.CurrentRoom.SnapToDesk();
            app.CurrentRoom.Radio.Tune(false);
            yield return new WaitForSecondsRealtime(5);
            Debug.Log("SIGNAL BENCH MEASURE BEGIN");
            long allocatedBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            long reservedBytes=UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
            long managedBytes=GC.GetTotalMemory(false);
            var names = new[] { "Batches Count", "SetPass Calls Count", "Draw Calls Count", "Triangles Count", "GC Allocated In Frame" };
            var recorders = new ProfilerRecorder[names.Length];
            var totals = new double[names.Length];
            var frames = new List<float>(16000);
            try
            {
                for (int i = 0; i < names.Length; i++) recorders[i] = ProfilerRecorder.StartNew(i == 4 ? ProfilerCategory.Memory : ProfilerCategory.Render, names[i], 1);
                float finish = Time.realtimeSinceStartup + 30;
                do
                {
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime * 1000);
                    for (int i = 0; i < names.Length; i++) if (recorders[i].Valid) totals[i] += recorders[i].LastValue;
                } while (Time.realtimeSinceStartup < finish);
                Debug.Log("SIGNAL BENCH MEASURE END");
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                var samples = new System.Text.StringBuilder("frame,ms\n");
                double total = 0;
                for (int i = 0; i < frames.Count; i++) { total += frames[i]; samples.Append(i).Append(',').Append(frames[i].ToString("F6",culture)).AppendLine(); }
                frames.Sort();
                int tailCount = Mathf.Max(1, Mathf.CeilToInt(frames.Count * .005f));
                double tailTotal = 0;
                for(int i=frames.Count-tailCount;i<frames.Count;i++)tailTotal+=frames[i];
                var report = new System.Text.StringBuilder();
                report.AppendLine("Unity " + Application.unityVersion + " | " + SystemInfo.graphicsDeviceName);
                report.AppendLine(SystemInfo.graphicsDeviceType + " | " + SystemInfo.graphicsDeviceVersion);
                report.AppendLine(Screen.width + "x" + Screen.height + "; uncapped; " + frames.Count + " frames; 30 seconds; fixed desk camera; " + (Debug.isDebugBuild ? "development" : "release") + " player build");
                report.AppendLine("Title ready seconds (Unity clock): "+titleSeconds.ToString("F4",culture));
                report.AppendLine("Room ready seconds (Unity clock): "+roomSeconds.ToString("F4",culture));
                report.AppendLine("Unity allocated bytes: "+allocatedBytes+"; reserved bytes: "+reservedBytes+"; managed bytes: "+managedBytes);
                report.AppendLine("Average FPS: " + (1000 * frames.Count / total).ToString("F3",culture));
                report.AppendLine("Frame time median ms: " + frames[frames.Count/2].ToString("F3",culture));
                report.AppendLine("Frame time p95 ms: " + frames[Mathf.CeilToInt(frames.Count*.95f)-1].ToString("F3",culture));
                report.AppendLine("Frame time p99.5 ms: " + frames[Mathf.CeilToInt(frames.Count*.995f)-1].ToString("F3",culture));
                report.AppendLine("0.5% low FPS (slowest frame mean): " + (1000 * tailCount / tailTotal).ToString("F3",culture));
                int activeColliders=0,triangleColliders=0;
                foreach(var collider in app.CurrentRoom.GetComponentsInChildren<Collider>())
                    if(collider.enabled){activeColliders++;if(collider is MeshCollider)triangleColliders++;}
                report.AppendLine("Active room colliders: "+activeColliders+"; MeshCollider: "+triangleColliders+"; rigidbodies: "+app.CurrentRoom.GetComponentsInChildren<Rigidbody>().Length);
                report.AppendLine("Baked lightmaps: "+LightmapSettings.lightmaps.Length);
                for (int i = 0; i < names.Length; i++) report.AppendLine(names[i] + ": " + (recorders[i].Valid ? (totals[i] / frames.Count).ToString("F1", culture) : "unavailable"));
                Directory.CreateDirectory(Path.GetDirectoryName(output)); File.WriteAllText(output, report.ToString());
                File.WriteAllText(Path.ChangeExtension(output, ".csv"),samples.ToString());
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(output, ".png"));
                yield return new WaitForEndOfFrame(); yield return null;
            }
            finally { foreach (var recorder in recorders) recorder.Dispose(); }
            Application.Quit();
        }
    }
}

#endif

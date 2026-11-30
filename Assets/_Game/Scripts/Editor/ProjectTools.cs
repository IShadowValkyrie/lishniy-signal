using System;
using System.Collections.Generic;
using System.IO;
using Signal.Core;
using Signal.Room;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Signal.Editor
{
    [InitializeOnLoad]
    public static class ProjectTools
    {
        private const string SceneDirectory = "Assets/_Game/Scenes";
        private const string GeneratedDirectory = "Assets/_Game/Art/Generated";

        static ProjectTools()
        {
            EditorApplication.delayCall += PrepareWhenReady;
        }

        private static void PrepareWhenReady()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += PrepareWhenReady;
                return;
            }
            if (!File.Exists(GeneratedDirectory + "/FoundationReady.txt")) RebuildFoundation();
        }

        [MenuItem("Лишний сигнал/Подготовить сцены и настройки")]
        public static void RebuildFoundation()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneDirectory);
            Directory.CreateDirectory(GeneratedDirectory);
            AssetDatabase.Refresh();
            if (Resources.Load<Texture2D>("Art/GateCamera") == null || Resources.Load<Texture2D>(MonitorTextureFactory.ArtistMapResource) == null) throw new InvalidOperationException("Screen art did not import");
            if (Resources.Load<Texture2D>("Art/MountainNight") == null) throw new InvalidOperationException("Mountain panorama did not import as a texture");
            var config = AssetDatabase.LoadAssetAtPath<StationSettings>("Assets/_Game/Resources/Settings/Station.asset");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<StationSettings>();
                AssetDatabase.CreateAsset(config, "Assets/_Game/Resources/Settings/Station.asset");
            }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Game/Resources/UI/StationPanel.asset");
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/RuntimeTheme");
                AssetDatabase.CreateAsset(panel, "Assets/_Game/Resources/UI/StationPanel.asset");
            }
            ConfigurePlayer();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), SceneDirectory + "/Bootstrap.unity");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Station Room"); root.AddComponent<StationRoom>();
            var generated = new List<Object>();
            StationRoomFactory.Build(root.transform, config, generated);
            RoomRenderingOptimizer.MarkScene(SceneManager.GetActiveScene());
            var generatedPaths = new HashSet<string>();
            // Persist dependencies before materials so texture references survive serialization.
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < generated.Count; i++)
            {
                var asset = generated[i]; if (asset == null || (asset is Material ? 1 : 0) != pass) continue;
                string name = System.Text.RegularExpressions.Regex.Replace(asset.name, "[^a-zA-Z0-9_-]", "_");
                string extension = asset is Material ? ".mat" : ".asset";
                string file = GeneratedDirectory + "/" + i.ToString("D3") + "_" + name + extension;
                generatedPaths.Add(file);
                if (File.Exists(file)) AssetDatabase.DeleteAsset(file);
                AssetDatabase.CreateAsset(asset, file);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), SceneDirectory + "/Title.unity");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), SceneDirectory + "/Dispatch.unity", true);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneDirectory + "/Bootstrap.unity", true),
                new EditorBuildSettingsScene(SceneDirectory + "/Title.unity", true),
                new EditorBuildSettingsScene(SceneDirectory + "/Dispatch.unity", true)
            };
            foreach (var path in Directory.GetFiles(GeneratedDirectory))
                if ((path.EndsWith(".asset") || path.EndsWith(".mat")) && !generatedPaths.Contains(path.Replace('\\', '/'))) AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();
            File.WriteAllText(GeneratedDirectory + "/FoundationReady.txt", "Generated with Unity " + Application.unityVersion + "\n");
            AssetDatabase.Refresh();
            Debug.Log("SIGNAL: foundation generated. Three scenes, room geometry, materials and settings are ready.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "ЯкудзаGames";
            PlayerSettings.productName = "Лишний сигнал";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneLinux64, true);
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, true);
            QualitySettings.pixelLightCount = 8;
            QualitySettings.antiAliasing = 4; QualitySettings.shadowDistance = 28;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = playerSettings.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 0; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
        }

        public static void PrepareAndBuild() { RebuildFoundation(); BuildLinux(); BuildWindows(); }
        public static void PrepareAndBuildPreviews() { RebuildFoundation(); BuildPreviews(); }
        public static void OptimizeAndBuildPreviews() { RoomRenderingOptimizer.OptimizeExistingScenes(); BuildPreviews(); }

        [MenuItem("Лишний сигнал/Собрать чистые версии для просмотра")]
        public static void BuildPreviews()
        {
            Build(BuildTarget.StandaloneLinux64, "Builds/Preview/Linux/LishniySignal.x86_64", BuildOptions.None);
            Build(BuildTarget.StandaloneWindows64, "Builds/Preview/Windows/LishniySignal.exe", BuildOptions.None);
        }


        [MenuItem("Лишний сигнал/Открыть диспетчерскую")]
        public static void OpenRoom()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneDirectory + "/Dispatch.unity");
        }

        [MenuItem("Лишний сигнал/Собрать Linux-прототип")]
        public static void BuildLinux() { Build(BuildTarget.StandaloneLinux64, "Builds/Linux/LishniySignal.x86_64"); }
        [MenuItem("Лишний сигнал/Собрать Linux для игры")]
        public static void BuildLinuxRelease()
        {
            BuildPublicRelease(BuildTarget.StandaloneLinux64, "Builds/Release/Linux", "LishniySignal.x86_64");
        }
        // Isolated experiments restore settings even when a build fails.
        public static void BuildLeanBaseline() { BuildLeanExperiment(ManagedStrippingLevel.Disabled,"Baseline"); }
        public static void BuildLeanMedium() { BuildLeanExperiment(ManagedStrippingLevel.Medium,"Medium"); }
        private static void BuildLeanExperiment(ManagedStrippingLevel level,string name)
        {
            var target=NamedBuildTarget.Standalone;
            var previous=PlayerSettings.GetManagedStrippingLevel(target);
            try
            {
                PlayerSettings.SetManagedStrippingLevel(target,level);
                Build(BuildTarget.StandaloneLinux64,"Builds/Experiments/"+name+"/Linux/LishniySignal.x86_64",BuildOptions.CleanBuildCache);
            }
            finally { PlayerSettings.SetManagedStrippingLevel(target,previous);AssetDatabase.SaveAssets(); }
        }
        public static void BuildOptimizationProbe() { Build(BuildTarget.StandaloneLinux64, "Builds/Linux/LishniySignal.x86_64", BuildOptions.Development | BuildOptions.CleanBuildCache); }
        [MenuItem("Лишний сигнал/Собрать Windows-прототип")]
        public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/LishniySignal.exe"); }
        [MenuItem("Лишний сигнал/Собрать Windows для игры")]
        public static void BuildWindowsRelease()
        {
            BuildPublicRelease(BuildTarget.StandaloneWindows64, "Builds/Release/Windows", "LishniySignal.exe");
        }
        private static void BuildPublicRelease(BuildTarget target, string directory, string executable)
        {
            ValidateProject();
            var standalone = NamedBuildTarget.Standalone;
            var previousBackend = PlayerSettings.GetScriptingBackend(standalone);
            var previousStripping = PlayerSettings.GetManagedStrippingLevel(standalone);
            string staging = directory + ".staging-" + Guid.NewGuid().ToString("N");
            try
            {
                PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.IL2CPP);
                ConfigureLeanRelease();
                ReleaseStoryAssets.WithPackedAssets(() =>
                    Build(target, Path.Combine(staging, executable), BuildOptions.None));
                foreach (string folder in Directory.GetDirectories(staging, "*_BackUpThisFolder_ButDontShipItWithYourGame", SearchOption.AllDirectories))
                    Directory.Delete(folder, true);
                foreach (string folder in Directory.GetDirectories(staging, "*_BurstDebugInformation_DoNotShip", SearchOption.AllDirectories))
                    Directory.Delete(folder, true);
                foreach (string file in Directory.GetFiles(staging, "*", SearchOption.AllDirectories))
                    if (Path.GetExtension(file) is ".pdb" or ".debug") File.Delete(file);
                string previous = staging + ".previous";
                if (Directory.Exists(directory)) Directory.Move(directory, previous);
                try { Directory.Move(staging, directory); }
                catch
                {
                    if (Directory.Exists(previous)) Directory.Move(previous, directory);
                    throw;
                }
                if (Directory.Exists(previous)) Directory.Delete(previous, true);
                Debug.Log("SIGNAL: IL2CPP release ready: " + Path.Combine(directory, executable));
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(standalone, previousBackend);
                PlayerSettings.SetManagedStrippingLevel(standalone, previousStripping);
                AssetDatabase.SaveAssets();
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
        }
        public static void ConfigureLeanRelease()
        {
            // Medium passed player, bilingual cipher and cross-version save checks.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Medium);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Лишний сигнал/Настроить Vulkan для Linux и Windows")]
        public static void ConfigureVulkan()
        {
            foreach (var target in new[] { BuildTarget.StandaloneLinux64, BuildTarget.StandaloneWindows64 })
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Vulkan });
            }
            AssetDatabase.SaveAssets();
        }
        private static void Build(BuildTarget target, string output, BuildOptions options = BuildOptions.Development)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) throw new InvalidOperationException("Install build support for " + target);
            ConfigureVulkan();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            // Keep the public executable name; its native launcher selects the window
            // backend before Unity initializes Vulkan, which C# startup cannot do.
            string playerOutput = target == BuildTarget.StandaloneLinux64
                ? Path.Combine(Path.GetDirectoryName(output), "Player", Path.GetFileName(output)) : output;
            Directory.CreateDirectory(Path.GetDirectoryName(playerOutput));
            var scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var report = BuildPipeline.BuildPlayer(scenes, playerOutput, target, options);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Build failed: " + report.summary.result);
            if (target == BuildTarget.StandaloneLinux64)
            {
                var compiler = new System.Diagnostics.ProcessStartInfo("cc")
                {
                    UseShellExecute = false,
                    Arguments = "-std=c11 -O2 -Wall -Wextra -Werror Tools/linux_launcher.c -o \"" + output + ".new\""
                };
                using (var process = System.Diagnostics.Process.Start(compiler))
                {
                    process.WaitForExit();
                    if (process.ExitCode != 0) throw new InvalidOperationException("Linux launcher compilation failed");
                }
                if (File.Exists(output)) File.Delete(output);
                File.Move(output + ".new", output);
                string directory = Path.GetDirectoryName(output);
                string legacyData = Path.Combine(directory, Path.GetFileNameWithoutExtension(output) + "_Data");
                if (Directory.Exists(legacyData)) Directory.Delete(legacyData, true);
                foreach (string legacy in new[] { "UnityPlayer.so", "libdecor-0.so.0", "libdecor-cairo.so", "Запуск-Vulkan.sh" })
                {
                    string path = Path.Combine(directory, legacy);
                    if (File.Exists(path)) File.Delete(path);
                }
                File.WriteAllText(Path.Combine(directory, "ПРОЧИТАЙ.txt"),
                    "ЛИШНИЙ СИГНАЛ — Linux x86_64 / Vulkan\n\n" +
                    "Запуск: LishniySignal.x86_64. Параметры запуска и Unity не нужны.\n" +
                    "Храните исполняемый файл и папку Player вместе.\n" +
                    "Нужен драйвер видеокарты с поддержкой Vulkan.\n" +
                    "В Wayland-сеансе автоматически используется XWayland; графика остаётся Vulkan.\n" +
                    "OpenGL/Direct3D автоматически не включаются. Игровой лимит — 60 FPS.\n");
            }
            Debug.Log("SIGNAL: build succeeded: " + output);
        }

        public static void ValidateProject()
        {
            if (EditorBuildSettings.scenes.Length != 3) throw new InvalidOperationException("Expected Bootstrap, Title, Dispatch scenes");
            foreach (var scene in EditorBuildSettings.scenes) if (!File.Exists(scene.path)) throw new FileNotFoundException(scene.path);
            if (Resources.Load<StationSettings>("Settings/Station") == null) throw new InvalidOperationException("Station configuration missing");
            foreach (string shader in new[] { "Standard", "Signal/CRT", "Signal/Atmosphere" }) if (Shader.Find(shader) == null) throw new InvalidOperationException("Missing shader: " + shader);
            Debug.Log("SIGNAL: project validation passed.");
        }
    }
}

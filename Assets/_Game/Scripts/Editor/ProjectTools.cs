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
            var config = AssetDatabase.LoadAssetAtPath<StationSettings>("Assets/_Game/Resources/Settings/Station.asset");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<StationSettings>();
                AssetDatabase.CreateAsset(config, "Assets/_Game/Resources/Settings/Station.asset");
            }
            ConfigurePlayer();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), SceneDirectory + "/Bootstrap.unity");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Station Room"); root.AddComponent<StationRoom>();
            var generated = new List<Object>();
            StationRoomFactory.Build(root.transform, config, generated);
            for (int i = 0; i < generated.Count; i++)
            {
                var asset = generated[i]; if (asset == null) continue;
                string name = System.Text.RegularExpressions.Regex.Replace(asset.name, "[^a-zA-Z0-9_-]", "_");
                string extension = asset is Material ? ".mat" : ".asset";
                string file = GeneratedDirectory + "/" + i.ToString("D3") + "_" + name + extension;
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
            QualitySettings.antiAliasing = 4; QualitySettings.shadowDistance = 28;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = playerSettings.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 0; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
        }

        [MenuItem("Лишний сигнал/Открыть диспетчерскую")]
        public static void OpenRoom()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneDirectory + "/Dispatch.unity");
        }

        [MenuItem("Лишний сигнал/Собрать Linux-прототип")]
        public static void BuildLinux() { Build(BuildTarget.StandaloneLinux64, "Builds/Linux/LishniySignal.x86_64"); }
        [MenuItem("Лишний сигнал/Собрать Windows-прототип")]
        public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/LishniySignal.exe"); }
        private static void Build(BuildTarget target, string output)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) throw new InvalidOperationException("Install build support for " + target);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var report = BuildPipeline.BuildPlayer(scenes, output, target, BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Build failed: " + report.summary.result);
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

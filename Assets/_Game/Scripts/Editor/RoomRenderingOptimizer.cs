using System;
using System.Collections.Generic;
using UnityEngine.Rendering;
using Signal.Room;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Signal.Editor
{
    /// <summary>Only immutable geometry participates in build-time static batching.</summary>
    public sealed class RoomRenderingOptimizer : IProcessSceneWithReport
    {
        public int callbackOrder => 0;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            int prepared = MarkScene(scene);
            if (prepared > 0) Debug.Log("SIGNAL RENDER: preparing " + prepared + " renderers in " + scene.name);
            CombineSmallGeometry(scene);
        }

        public static int MarkScene(Scene scene)
        {
            int count = 0;
            // The authored desk lamp is replaced at runtime. Never bake its old arms into
            // scene-wide clusters, which survive disabling the original lamp hierarchy.
            foreach(var root in scene.GetRootGameObjects())
            foreach(var room in root.GetComponentsInChildren<StationRoom>(true))
            {
                var lamp=room.transform.Find("Instruments/Desk lamp");
                if(lamp!=null&&lamp.GetComponent<DynamicRoomGeometry>()==null)lamp.gameObject.AddComponent<DynamicRoomGeometry>();
                // Replaced shells must not survive inside build-time static clusters.
                foreach(string name in new[]{"Map terminal","Security terminal","Radio terminal"})
                {
                    var shell=room.transform.Find("Instruments/"+name+"/CRT housing");
                    if(shell!=null&&shell.GetComponent<DynamicRoomGeometry>()==null)shell.gameObject.AddComponent<DynamicRoomGeometry>();
                }
            }
            var dynamicRenderers = new HashSet<Renderer>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var toggle in root.GetComponentsInChildren<StationToggleVisual>(true))
            {
                // Lever and indicator can be siblings of the component, not children.
                if (toggle.lever != null)
                    foreach (var renderer in toggle.lever.GetComponentsInChildren<Renderer>(true)) dynamicRenderers.Add(renderer);
                if (toggle.indicator != null) dynamicRenderers.Add(toggle.indicator);
            }
            foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool immutable = !dynamicRenderers.Contains(renderer)
                    && renderer.GetComponentInParent<DynamicRoomGeometry>() == null
                    && renderer.GetComponent<TextMesh>() == null
                    && renderer.GetComponentInParent<ExpeditionJournal>() == null
                    && renderer.GetComponentInParent<StationToggleVisual>() == null
                    && renderer.GetComponent<MonitorSurface>() == null
                    && (renderer.transform.parent == null || renderer.transform.parent.name != "Power wiring")
                    && renderer.name != "Tuning needle" && renderer.name != "Power and volume" && renderer.name != "Volume dial face" && renderer.name != "Volume dial mark"
                    && renderer.name != "Clock hour hand" && renderer.name != "Clock minute hand"
                    && renderer.name != "Power LED" && renderer.name != "Lamp bulb" && renderer.name != "Warm lamp reflector";
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                flags = immutable ? flags | StaticEditorFlags.BatchingStatic : flags & ~StaticEditorFlags.BatchingStatic;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                if (immutable) count++;
            }
            return count;
        }

        private static void CombineSmallGeometry(Scene scene)
        {
            // Cluster by space and complete render state. Large surfaces retain their own culling bounds.
            var groups = new Dictionary<(Material, Vector3Int, ShadowCastingMode, bool, int, uint, LightProbeUsage, ReflectionProbeUsage, MotionVectorGenerationMode, int, int), List<MeshRenderer>>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy
                    || !GameObjectUtility.AreStaticEditorFlagsSet(renderer.gameObject, StaticEditorFlags.BatchingStatic)
                    || renderer.sharedMaterials.Length != 1 || renderer.sharedMaterial == null
                    || renderer.sharedMaterial.renderQueue >= 2500 || renderer.probeAnchor != null
                    || renderer.localToWorldMatrix.determinant < 0
                    || renderer.lightmapIndex >= 0 || renderer.bounds.size.sqrMagnitude > 16) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || filter.sharedMesh.subMeshCount != 1 || !filter.sharedMesh.isReadable) continue;
                Vector3 center = renderer.bounds.center;
                var cell = new Vector3Int(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y), Mathf.FloorToInt(center.z));
                var key = (renderer.sharedMaterial, cell, renderer.shadowCastingMode, renderer.receiveShadows, renderer.gameObject.layer, renderer.renderingLayerMask, renderer.lightProbeUsage, renderer.reflectionProbeUsage, renderer.motionVectorGenerationMode, renderer.sortingLayerID, renderer.sortingOrder);
                if (!groups.TryGetValue(key, out var group)) groups.Add(key, group = new List<MeshRenderer>());
                group.Add(renderer);
            }
            int sources = 0, clusters = 0;
            GameObject container = null;
            foreach (var group in groups.Values)
            {
                if (group.Count < 2) continue;
                if (container == null)
                {
                    container = new GameObject("[Build-only static geometry]");
                    SceneManager.MoveGameObjectToScene(container, scene);
                }
                var combined = new GameObject("Static cluster " + clusters);
                combined.transform.SetParent(container.transform, false);
                combined.layer = group[0].gameObject.layer;
                var instances = new CombineInstance[group.Count];
                int vertices = 0;
                for (int i = 0; i < group.Count; i++)
                {
                    var mesh = group[i].GetComponent<MeshFilter>().sharedMesh;
                    vertices += mesh.vertexCount;
                    instances[i] = new CombineInstance { mesh = mesh, transform = group[i].localToWorldMatrix };
                }
                var merged = new Mesh { name = "Static cluster mesh " + clusters, indexFormat = vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                merged.CombineMeshes(instances, true, true, false);
                combined.AddComponent<MeshFilter>().sharedMesh = merged;
                var target = combined.AddComponent<MeshRenderer>();
                var reference = group[0];
                target.sharedMaterial = reference.sharedMaterial;
                target.shadowCastingMode = reference.shadowCastingMode; target.receiveShadows = reference.receiveShadows;
                target.renderingLayerMask = reference.renderingLayerMask;
                target.lightProbeUsage = reference.lightProbeUsage; target.reflectionProbeUsage = reference.reflectionProbeUsage;
                target.motionVectorGenerationMode = reference.motionVectorGenerationMode;
                target.sortingLayerID = reference.sortingLayerID; target.sortingOrder = reference.sortingOrder;
                GameObjectUtility.SetStaticEditorFlags(combined, StaticEditorFlags.BatchingStatic);
                foreach (var renderer in group) renderer.enabled = false;
                sources += group.Count; clusters++;
            }
            if (sources > 0) Debug.Log("SIGNAL RENDER: " + scene.name + ": " + sources + " small renderers combined into " + clusters + " spatial/material clusters for this build only.");
        }

        private static void UpgradePowerWiring(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
            {
                var room=root.GetComponent<StationRoom>();if(room==null)continue;
                var owned=new List<UnityEngine.Object>();RoomPowerWiring.Prepare(room.transform,owned);
                RoomPowerWiring.ValidateDeskClearance(room.transform);
                foreach(var asset in owned)
                {
                    var mesh=(Mesh)asset;string path="Assets/_Game/Art/Generated/"+mesh.name.Replace(" ","")+".asset";
                    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(existing==null)AssetDatabase.CreateAsset(mesh,path);
                    else
                    {
                        EditorUtility.CopySerialized(mesh,existing);EditorUtility.SetDirty(existing);
                        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh==mesh)filter.sharedMesh=existing;
                        UnityEngine.Object.DestroyImmediate(mesh);
                    }
                }
            }
        }

        private static void UpgradeRadioScale(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
            foreach(var receiver in root.GetComponentsInChildren<Transform>(true))
            {
                if(receiver==null || receiver.name!="Shortwave receiver")continue;
                var dial=receiver.Find("Analogue tuning scale");
                if(dial!=null)
                {
                    var current=dial.GetComponent<MeshFilter>().sharedMesh;
                    if(current.vertexCount!=164)
                    {
                        var updated=StationRadioDisplay.CreateDialMesh();EditorUtility.CopySerialized(updated,current);EditorUtility.SetDirty(current);UnityEngine.Object.DestroyImmediate(updated);
                    }
                    for(int i=0;i<5;i++)
                    {
                        var label=dial.Find("Dial label "+i)??dial.Find("Frequency scale "+(152+i*4));
                        if(label!=null){label.name="Dial label "+i;label.GetComponent<TextMesh>().text=(162+i*2).ToString();}
                    }
                    continue;
                }
                Material ink=null;Font font=Resources.Load<Font>("Fonts/DejaVuSansMono");
                var remove=new List<GameObject>();
                foreach(Transform child in receiver)
                {
                    if(child.name=="Tuning scale"){ink=child.GetComponent<Renderer>().sharedMaterial;remove.Add(child.gameObject);}
                    if(child.name=="Frequency scale")remove.Add(child.gameObject);
                }
                if(ink==null)throw new InvalidOperationException("Radio scale ink material missing");
                foreach(var item in remove)UnityEngine.Object.DestroyImmediate(item);
                var mesh=StationRadioDisplay.BuildAnalogueScale(receiver,ink,font);
                const string path="Assets/_Game/Art/Generated/RadioAnalogueScale.asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing==null)AssetDatabase.CreateAsset(mesh,path);
                else
                {
                    EditorUtility.CopySerialized(mesh,existing);
                    receiver.Find("Analogue tuning scale").GetComponent<MeshFilter>().sharedMesh=existing;
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            }
        }

        private static void UpgradeMonitorTextures(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
            foreach(var screen in root.GetComponentsInChildren<MonitorSurface>())
            {
                if(screen.transform.parent.name!="Radio terminal" && screen.transform.parent.name!="Map terminal")continue;
                var current=screen.GetComponent<Renderer>().sharedMaterial.mainTexture;
                var updated=MonitorTextureFactory.Create(screen.transform.parent.name=="Map terminal"?0:2);updated.name=current.name;
                EditorUtility.CopySerialized(updated,current);EditorUtility.SetDirty(current);UnityEngine.Object.DestroyImmediate(updated);
            }
        }

        [MenuItem("Лишний сигнал/Оптимизировать отрисовку существующих сцен")]
        public static void OptimizeExistingScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneLinux64, true);
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, true);
            try
            {
                foreach (string name in new[] { "Title", "Dispatch" })
                {
                    var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/" + name + ".unity");
                    UpgradePowerWiring(scene);
                    UpgradeRadioScale(scene);
                    UpgradeMonitorTextures(scene);
                    int count = MarkScene(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("SIGNAL: " + name + ": " + count + " immutable renderers prepared for static batching; dynamic props excluded.");
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                // A fresh batch-mode editor can start without a restorable loaded scene.
                if (Array.Exists(setup, entry => entry.isLoaded && !string.IsNullOrEmpty(entry.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Signal.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Signal.Editor
{
    public static class ResourceOptimizationTools
    {
        private const string PrefabDirectory = "Assets/_Game/Prefabs/Instruments";
        private static readonly string[] Names = { "Desk lamp", "Map terminal", "Security terminal", "Radio terminal" };

        [MenuItem("Лишний сигнал/Оптимизировать ресурсы комнаты")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first");
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            CompressDesktopTextures();
            PrepareInstrumentPrefabs();
            ConfigureInteractionLayer();
            AssetDatabase.SaveAssets();
            Audit();
        }

        private static void ConfigureInteractionLayer()
        {
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            if(LayerMask.NameToLayer("RoomInteraction")>=0)return;
            for(int index=8;index<layers.arraySize;index++)
            {
                var item=layers.GetArrayElementAtIndex(index);
                if(!string.IsNullOrEmpty(item.stringValue))continue;
                item.stringValue="RoomInteraction";tags.ApplyModifiedPropertiesWithoutUndo();return;
            }
            throw new InvalidOperationException("No free user layer for room pointer queries");
        }

        private static void CompressDesktopTextures()
        {
            int count=0;
            foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/_Game/Resources"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                // These two source images are sampled on the CPU to construct CRT maps.
                // Retain readable uncompressed data until that separate path is changed.
                if(importer==null||importer.isReadable)continue;
                // Fullscreen Image elements use the original image aspect ratio.
                // Keep these NPOT images unchanged until they have an atlas/UV layout.
                if(path.Contains("/Endings/"))
                {
                    if(importer.GetPlatformTextureSettings("Standalone").overridden)
                    {importer.ClearPlatformTextureSettings("Standalone");importer.SaveAndReimport();}
                    continue;
                }
                var settings=importer.GetPlatformTextureSettings("Standalone");
                if(settings.overridden&&settings.format==TextureImporterFormat.BC7&&settings.compressionQuality==100&&importer.npotScale==TextureImporterNPOTScale.ToLarger)continue;
                // Unity's importer leaves NPOT textures uncompressed. These textures
                // are sampled with normalized UVs on fixed-size world geometry.
                importer.npotScale=TextureImporterNPOTScale.ToLarger;
                settings.name="Standalone";settings.overridden=true;
                settings.maxTextureSize=importer.maxTextureSize;
                settings.format=TextureImporterFormat.BC7;
                settings.textureCompression=TextureImporterCompression.CompressedHQ;
                settings.compressionQuality=100;settings.crunchedCompression=false;
                importer.SetPlatformTextureSettings(settings);importer.SaveAndReimport();count++;
            }
            Debug.Log("SIGNAL RESOURCE: desktop BC7 overrides applied: "+count+"; NPOT world textures resampled upward for actual GPU compression; alpha, mipmaps and filtering preserved. Fullscreen endings unchanged.");
        }

        private static void PrepareInstrumentPrefabs()
        {
            Directory.CreateDirectory(PrefabDirectory);AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Dispatch.unity");
            var room=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StationRoom>(true)).Single();
            if(Names.All(name=>File.Exists(PrefabDirectory+"/"+name.Replace(" ","")+".prefab"))
                &&room.transform.Find("Instruments/Desk lamp/Articulated mechanism")!=null
                &&Names.Skip(1).All(name=>room.transform.Find("Instruments/"+name+"/Tapered monitor housing")!=null))return;
            var owned=new List<Object>();
            ArticulatedDeskLamp.Prepare(room.transform,owned);
            StationMonitorHousing.Prepare(room.transform,owned);
            if(owned.Count>0)
            {
                string path=AssetDatabase.GenerateUniqueAssetPath(PrefabDirectory+"/PreparedInstrumentGeometry.asset");
                AssetDatabase.CreateAsset(owned[0],path);
                foreach(var item in owned.Skip(1))AssetDatabase.AddObjectToAsset(item,path);
            }
            foreach(string name in Names)
            {
                var instrument=room.transform.Find("Instruments/"+name);
                PrefabUtility.SaveAsPrefabAssetAndConnect(instrument.gameObject,PrefabDirectory+"/"+name.Replace(" ","")+".prefab",InteractionMode.AutomatedAction);
            }
            EditorSceneManager.SaveScene(scene);
            scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Title.unity");
            room=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StationRoom>(true)).Single();
            foreach(string name in Names)
            {
                var old=room.transform.Find("Instruments/"+name);
                var position=old.localPosition;var rotation=old.localRotation;var scale=old.localScale;var parent=old.parent;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDirectory+"/"+name.Replace(" ","")+".prefab");
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
                instance.name=name;instance.transform.localPosition=position;instance.transform.localRotation=rotation;instance.transform.localScale=scale;
                Object.DestroyImmediate(old.gameObject);
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log("SIGNAL RESOURCE: four instrument prefabs shared by Title and Dispatch; runtime generators remain as guarded fallback.");
        }

        public static void Audit()
        {
            Debug.Log("SIGNAL RESOURCE: texture compression build override="+EditorUserBuildSettings.overrideTextureCompression);
            foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/_Game/Resources/Art","Assets/_Game/Resources/Textures"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Debug.Log("SIGNAL RESOURCE texture: "+path+" "+texture.width+"x"+texture.height+" "+texture.format);
            }
            var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Dispatch.unity");
            var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StationRoom>(true)).Single();
            var colliders=root.GetComponentsInChildren<Collider>(true);
            Debug.Log("SIGNAL RESOURCE: authored colliders "+colliders.Length+"; "+string.Join(", ",colliders.GroupBy(c=>c.GetType().Name).Select(g=>g.Key+"="+g.Count()))+"; rigidbodies="+root.GetComponentsInChildren<Rigidbody>(true).Length);
            foreach(var mesh in root.GetComponentsInChildren<MeshCollider>(true))Debug.Log("SIGNAL RESOURCE mesh collider: "+mesh.name+" triangles="+(mesh.sharedMesh==null?0:mesh.sharedMesh.triangles.Length/3));
            foreach(var camera in root.GetComponentsInChildren<Camera>(true))Debug.Log("SIGNAL RESOURCE camera: "+camera.name+" occlusion="+camera.useOcclusionCulling+" mask="+camera.cullingMask);
        }

        [MenuItem("Лишний сигнал/Запечь постоянный заполняющий свет")]
        public static void BakeConstantFill()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Dispatch.unity");
            var room=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StationRoom>(true)).Single();
            StationLighting.Configure(room.transform,Resources.Load<Signal.Core.StationSettings>("Settings/Station"));
            var architecture=room.transform.Find("Architecture");var desk=room.transform.Find("Desk");
            var meshes=new Dictionary<Mesh,Mesh>();
            string meshPath=AssetDatabase.GenerateUniqueAssetPath(PrefabDirectory+"/BakedFillGeometry.asset");
            int receivers=0;
            foreach(var renderer in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                var flags=GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)&~StaticEditorFlags.ContributeGI;
                bool stable=renderer.transform.IsChildOf(architecture)
                    ||(renderer.transform.parent==desk&&renderer.name!="Steel pedestal"&&renderer.name!="Drawer front"&&renderer.name!="Drawer handle")
                    ||renderer.transform.parent?.name=="Tapered monitor housing";
                var filter=renderer.GetComponent<MeshFilter>();
                if(stable&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&filter!=null&&filter.sharedMesh!=null
                    &&renderer.sharedMaterial!=null&&renderer.sharedMaterial.renderQueue<2500
                    &&renderer.sharedMaterial.shader.name=="Signal/Surface")
                {
                    var source=filter.sharedMesh;
                    if(!source.name.EndsWith(" Baked fill UV2",StringComparison.Ordinal))
                    {
                        if(!meshes.TryGetValue(source,out var mesh))
                        {
                            mesh=Object.Instantiate(source);mesh.name=source.name+" Baked fill UV2";
                            if(!Unwrapping.GenerateSecondaryUVSet(mesh))throw new InvalidOperationException("UV2 unwrap failed: "+source.name);
                            if(meshes.Count==0)AssetDatabase.CreateAsset(mesh,meshPath);else AssetDatabase.AddObjectToAsset(mesh,meshPath);
                            meshes.Add(source,mesh);
                        }
                        filter.sharedMesh=meshes[source];
                    }
                    flags|=StaticEditorFlags.ContributeGI;renderer.receiveGI=ReceiveGI.Lightmaps;receivers++;
                }
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,flags);
            }
            foreach(var light in room.GetComponentsInChildren<Light>(true))
            {
                bool constant=light.name=="Window fill"||light.name=="Ceiling fill";
                light.lightmapBakeType=constant?LightmapBakeType.Baked:LightmapBakeType.Realtime;
                if(constant){light.shadows=LightShadows.Soft;light.bounceIntensity=0;}
            }
            var probe=room.GetComponentInChildren<LightProbeGroup>();
            if(probe==null){var go=new GameObject("Constant fill probes");go.transform.SetParent(room.transform,false);probe=go.AddComponent<LightProbeGroup>();}
            var positions=new List<Vector3>();
            foreach(float x in new[]{-2.8f,-1.4f,0,1.4f,2.8f})foreach(float y in new[]{.45f,1.25f,2,2.9f})foreach(float z in new[]{-2f,-.5f,1,2.7f})positions.Add(new Vector3(x,y,z));
            probe.probePositions=positions.ToArray();
            const string settingsPath="Assets/_Game/Scenes/ConstantFillLighting.asset";
            var settings=AssetDatabase.LoadAssetAtPath<LightingSettings>(settingsPath);
            if(settings==null){settings=new LightingSettings();AssetDatabase.CreateAsset(settings,settingsPath);}
            settings.bakedGI=true;settings.realtimeGI=false;settings.lightmapper=LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution=20;settings.lightmapMaxSize=1024;
            settings.directSampleCount=64;settings.indirectSampleCount=32;settings.environmentSampleCount=64;settings.minBounces=0;settings.maxBounces=0;
            Lightmapping.lightingSettings=settings;
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("SIGNAL BAKE: "+receivers+" immutable receivers, "+positions.Count+" probes; only Window fill and Ceiling fill are baked.");
            if(!Lightmapping.Bake()||LightmapSettings.lightmaps.Length==0)throw new InvalidOperationException("Constant-fill light bake failed or produced no lightmaps");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("SIGNAL BAKE: completed; lightmaps="+LightmapSettings.lightmaps.Length);
        }

    }
}

using System.Collections.Generic;
using Signal.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Signal.Room
{
    /// <summary>Shared authored lighting for existing scenes and the fallback room builder.</summary>
    public static class StationLighting
    {
        public static void Build(Transform room, StationSettings settings)
        {
            var group=new GameObject("Lighting").transform;group.SetParent(room,false);
            foreach(string name in new[]{"Moon","Desk lamp light","Window fill","Ceiling fill","Warm desk bounce","CRT bounce","Exterior lamp light"})
            {
                var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(group,false);
                // Match the Dispatch scene default without overwriting scene-authored shadow tuning on load.
                if(name=="Desk lamp light")light.shadowNearPlane=.48f;
            }
            Configure(room,settings);
        }

        public static void Configure(Transform room, StationSettings settings)
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.076f,.100f,.154f);
            RenderSettings.ambientEquatorColor=new Color(.041f,.050f,.064f);
            RenderSettings.ambientGroundColor=new Color(.027f,.028f,.030f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.045f,.07f,.11f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;
            var group=room.Find("Lighting");
            var moon=Set(group,"Moon",new Vector3(0,6,0),new Color(.39f,.52f,.70f),.20f,100,LightType.Directional);
            moon.transform.localRotation=Quaternion.Euler(35,-145,0);moon.shadows=LightShadows.Soft;moon.shadowStrength=.7f;
            var direction=new Vector3(.72f,-.66f,-.22f).normalized;
            var lamp=Set(group,"Desk lamp light",new Vector3(-1.42f,1.766f,.983f),settings.warmLight,settings.deskLampIntensity*1.35f,3.4f,LightType.Spot);
            lamp.transform.localRotation=Quaternion.LookRotation(direction);
            lamp.spotAngle=72;lamp.innerSpotAngle=25;lamp.shadows=LightShadows.Soft;
            lamp.shadowStrength=.82f;lamp.shadowBias=.018f;lamp.shadowNormalBias=.08f;
            // Shadow near plane is authored per scene: it excludes the shade close to the bulb.
            // Resetting it here cancels the scene fix and changes the spot shadow projection.
            lamp.renderMode=LightRenderMode.ForcePixel;
            lamp.shadowResolution=LightShadowResolution.High;
            // Keep the visible shade, diffuser and reflector aligned with the real light cone.
            var shade=room.Find("Instruments/Desk lamp/Lamp shade");
            var reflector=room.Find("Instruments/Desk lamp/Warm lamp reflector");
            if(shade!=null)shade.localRotation=Quaternion.FromToRotation(Vector3.down,direction);
            if(reflector!=null)reflector.localRotation=Quaternion.FromToRotation(Vector3.down,direction);
            // Keep the cold window light on the desk and monitor backs.
            var window=Set(group,"Window fill",new Vector3(0,2.68f,3.05f),new Color(.27f,.49f,1f),
                settings.windowFillIntensity*1.9f,5.2f,LightType.Spot);
            window.transform.localRotation=Quaternion.LookRotation(new Vector3(0,-.44f,-1));
            window.spotAngle=100;window.innerSpotAngle=54;
            Set(group,"Ceiling fill",new Vector3(0,3.15f,-.72f),new Color(.73f,.79f,.83f),
                settings.ceilingFillIntensity*.62f,4f);
            Set(group,"Warm desk bounce",new Vector3(-.2f,1.8f,-.15f),new Color(1,.66f,.4f),settings.deskBounceIntensity*1.25f,2.8f);
            Set(group,"CRT bounce",new Vector3(0,1.42f,1.04f),new Color(.31f,.58f,1),settings.screenBounceIntensity*3.3f,1.6f);
            Set(group,"Map screen spill",new Vector3(.94f,1.42f,1.02f),new Color(.29f,.55f,1),settings.screenBounceIntensity*3.4f,1.6f);
            var auditSpill=Color.Lerp(settings.screenLight,new Color(.23f,.55f,1),.65f);
            Set(group,"Audit screen spill",new Vector3(-.94f,1.42f,1.02f),auditSpill,settings.screenBounceIntensity*3.1f,1.6f);
            var exterior=Set(group,"Exterior lamp light",new Vector3(2.3f,2.7f,5.0f),new Color(.5f,.62f,.75f),2,12);
            exterior.shadows=LightShadows.Soft;
        }

        public static Renderer AddHaze(Transform room,Light lamp,Camera camera,List<Object> owned)
        {
            var shader=Resources.Load<Shader>("Shaders/LightHaze");
            if(shader==null)return null;

            var windowCenter=new Vector3(0,2.49f,3.29f);
            var horizontal=Vector3.right*2.85f;
            var vertical=Vector3.up*1.01f;
            HazeCard(room,owned,shader,"Window haze",new Color(.19f,.43f,1f,.135f),
                windowCenter-horizontal-vertical,windowCenter+horizontal-vertical,
                windowCenter-horizontal+vertical,windowCenter+horizontal+vertical);

            var beamShader=Resources.Load<Shader>("Shaders/LampBeam");
            if(beamShader==null||!beamShader.isSupported)return null;
            camera.depthTextureMode|=DepthTextureMode.Depth;
            var direction=room.InverseTransformDirection(lamp.transform.forward);
            // The glass is recessed 4.5 cm behind the opening used by the desk spotlight.
            var bulb=room.InverseTransformPoint(lamp.transform.position)-direction*.045f;
            const float length=.83f, radius=.59f;
            var mesh=new Mesh { name="Lamp beam bounds",
                vertices=new[]{
                    new Vector3(-radius,-radius,0),new Vector3(radius,-radius,0),
                    new Vector3(radius,radius,0),new Vector3(-radius,radius,0),
                    new Vector3(-radius,-radius,length),new Vector3(radius,-radius,length),
                    new Vector3(radius,radius,length),new Vector3(-radius,radius,length)
                },
                triangles=new[]{0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5}
            };
            mesh.RecalculateBounds();
            var material=new Material(beamShader);
            material.SetVector("_BeamBounds",new Vector4(radius,radius,length,0));
            material.SetColor("_Tint",new Color(1,.58f,.25f,.20f));
            var beam=HazeRenderer(room,owned,"Desk lamp haze",mesh,material);
            beam.transform.localPosition=bulb;
            beam.transform.localRotation=Quaternion.LookRotation(direction);
            return beam;
        }

        private static void HazeCard(Transform room,List<Object> owned,
            Shader shader,string name,Color color,params Vector3[] corners)
        {
            var mesh=new Mesh { name=name,vertices=corners,
                uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},
                triangles=new[]{0,2,1,1,2,3} };
            mesh.RecalculateBounds();
            var material=new Material(shader);
            material.SetColor("_Tint",color);
            HazeRenderer(room,owned,name,mesh,material);
        }

        private static Renderer HazeRenderer(Transform room,List<Object> owned,string name,Mesh mesh,Material material)
        {
            owned.Add(mesh);owned.Add(material);
            var volume=new GameObject(name);
            volume.transform.SetParent(room.Find("Lighting"),false);
            volume.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=volume.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return renderer;
        }

        private static Light Set(Transform group,string name,Vector3 position,Color color,float intensity,float range,LightType type=LightType.Point)
        {
            var existing=group.Find(name);
            var light=existing!=null?existing.GetComponent<Light>():new GameObject(name).AddComponent<Light>();
            if(existing==null)light.transform.SetParent(group,false);
            light.transform.localPosition=position;light.type=type;light.color=color;
            light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
            return light;
        }
    }
}

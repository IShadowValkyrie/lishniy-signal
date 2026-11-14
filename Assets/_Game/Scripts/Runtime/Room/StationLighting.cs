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
            RenderSettings.ambientSkyColor=new Color(.12f,.15f,.19f);
            RenderSettings.ambientEquatorColor=new Color(.075f,.085f,.095f);
            RenderSettings.ambientGroundColor=new Color(.027f,.028f,.030f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.045f,.07f,.11f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;
            var group=room.Find("Lighting");
            var moon=Set(group,"Moon",new Vector3(0,6,0),new Color(.39f,.52f,.70f),.28f,100,LightType.Directional);
            moon.transform.localRotation=Quaternion.Euler(35,-145,0);moon.shadows=LightShadows.Soft;moon.shadowStrength=.7f;
            var direction=new Vector3(.72f,-.66f,-.22f).normalized;
            var lamp=Set(group,"Desk lamp light",new Vector3(-1.42f,1.766f,.983f),settings.warmLight,settings.deskLampIntensity,3.4f,LightType.Spot);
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
            Set(group,"Window fill",new Vector3(.3f,2.5f,2.95f),new Color(.36f,.53f,.72f),settings.windowFillIntensity,5.2f);
            Set(group,"Ceiling fill",new Vector3(-.5f,3.15f,-.9f),new Color(.73f,.79f,.83f),settings.ceilingFillIntensity,5.5f);
            Set(group,"Warm desk bounce",new Vector3(-.2f,1.8f,-.15f),new Color(1,.83f,.65f),settings.deskBounceIntensity,2.8f);
            Set(group,"CRT bounce",new Vector3(0,1.55f,1.10f),settings.screenLight,settings.screenBounceIntensity,1.65f);
            var exterior=Set(group,"Exterior lamp light",new Vector3(2.3f,2.7f,5.0f),new Color(.5f,.62f,.75f),2,12);
            exterior.shadows=LightShadows.Soft;
        }

        private static Light Set(Transform group,string name,Vector3 position,Color color,float intensity,float range,LightType type=LightType.Point)
        {
            var light=group.Find(name).GetComponent<Light>();
            light.transform.localPosition=position;light.type=type;light.color=color;
            light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
            return light;
        }
    }
}

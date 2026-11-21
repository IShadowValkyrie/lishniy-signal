using UnityEngine;

namespace Signal.Room
{
    /// <summary>Station time and sky. Artist plates with a painted moon suppress the separate disc.</summary>
    public sealed class StationNightSky : MonoBehaviour
    {
        public static readonly Vector2 InitialMoonUv = new Vector2(.25f, .87f);
        public static readonly Vector2 LaterMoonUv = new Vector2(.62f, .82f);
        public static readonly Vector2 PanoramaTiling = new Vector2(1.1952042f, 1.7544357f);
        public static readonly Vector2 PanoramaOffset = new Vector2(-0.0976021f, -0.6072927f);
        public const float PanoramaAspect = 2.9357923f;
        public bool HasIndependentMoon => sky!=null && sky.GetFloat("_EmbeddedMoon")<.5f;
        public const float ArtistPanoramaAspect=3924f/1200f;
        public static bool ApplyArtistPanorama(Material material,Texture2D supplied=null,Texture2D later=null)
        {
            var image=supplied!=null?supplied:Resources.Load<Texture2D>("Textures/background_2");if(image==null)return false;
            var laterImage=later!=null?later:Resources.Load<Texture2D>("Textures/background_1");
            material.SetTexture("_LaterTex",laterImage!=null?laterImage:image);material.SetTexture("_MoonTex",null);
            float scaleY=PanoramaTiling.x*ArtistPanoramaAspect/2f;
            // Keep the established camera framing; compensate for the new source aspect.
            float centerY=(.5f-PanoramaOffset.y)/PanoramaTiling.y;
            material.mainTexture=image;material.mainTextureScale=new Vector2(PanoramaTiling.x,scaleY);
            material.mainTextureOffset=new Vector2(PanoramaOffset.x,.5f-centerY*scaleY);
            material.SetFloat("_PanoramaAspect",ArtistPanoramaAspect);material.SetFloat("_EmbeddedMoon",1);
            return true;
        }
        public float ElapsedHours { get; private set; }
        public Vector2 MoonUv => Vector2.Lerp(InitialMoonUv, LaterMoonUv, ElapsedHours / 2);
        private Material sky;
        private Transform moonLight;
        private Quaternion initialLightRotation;
        private static readonly int ElapsedId = Shader.PropertyToID("_TimeAdvance");

        public void Initialize(StationRoom room)
        {
            var backdrop = room.transform.Find("Exterior silhouettes/Mountain night panorama");
            if (backdrop == null) return;
            var renderer = backdrop.GetComponent<Renderer>();
            sky = new Material(Resources.Load<Shader>("Shaders/NightSky")) { name = "Night sky with independent moon", mainTexture = renderer.sharedMaterial.mainTexture };
            sky.mainTextureScale = renderer.sharedMaterial.mainTextureScale;
            sky.mainTextureOffset = renderer.sharedMaterial.mainTextureOffset;
            sky.SetFloat("_PanoramaAspect", renderer.sharedMaterial.GetFloat("_PanoramaAspect"));
            sky.SetFloat("_EmbeddedMoon",renderer.sharedMaterial.GetFloat("_EmbeddedMoon"));
            if(!ApplyArtistPanorama(sky))sky.SetTexture("_MoonTex",Resources.Load<Texture2D>("Art/MountainNight"));
            renderer.sharedMaterial = sky;
            moonLight = room.transform.Find("Lighting/Moon");
            if (moonLight != null) initialLightRotation = moonLight.localRotation;
        }

        public void SetElapsedHours(float hours)
        {
            float value = Mathf.Clamp(hours, 0, 2);
            if (Mathf.Approximately(value, ElapsedHours)) return;
            ElapsedHours = value;
            if (sky != null) sky.SetFloat(ElapsedId, value / 2);
            if (moonLight != null)
                moonLight.localRotation = Quaternion.Slerp(initialLightRotation, Quaternion.Euler(30, -115, 0), value / 2);
        }

        private void OnDestroy()
        {
            if (sky != null) Destroy(sky);
        }
    }
}

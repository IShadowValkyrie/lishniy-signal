using UnityEngine;

namespace Signal.Room
{
    /// <summary>Independent moon layer on the existing panorama; scenery UVs never move.</summary>
    public sealed class StationNightSky : MonoBehaviour
    {
        public static readonly Vector2 InitialMoonUv = new Vector2(.25f, .87f);
        public static readonly Vector2 LaterMoonUv = new Vector2(.62f, .82f);
        public static readonly Vector2 PanoramaTiling = new Vector2(1.1952042f, 1.7544357f);
        public static readonly Vector2 PanoramaOffset = new Vector2(-0.0976021f, -0.6072927f);
        public const float PanoramaAspect = 2.9357923f;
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
            sky.SetTexture("_MoonTex", Resources.Load<Texture2D>("Art/MountainNight"));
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

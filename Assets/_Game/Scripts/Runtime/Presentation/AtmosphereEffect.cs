using UnityEngine;

namespace Signal.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class AtmosphereEffect : MonoBehaviour
    {
        private Material material;
        private void OnEnable()
        {
            var shader = Resources.Load<Shader>("Shaders/Atmosphere");
            if (shader == null) shader = Shader.Find("Signal/Atmosphere");
            if (shader != null && shader.isSupported) material = new Material(shader);
        }
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material != null) Graphics.Blit(source, destination, material);
            else Graphics.Blit(source, destination);
        }
        private void OnDisable() { if (material != null) Destroy(material); }
    }
}

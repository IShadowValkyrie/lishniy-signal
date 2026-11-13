using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Depth-tested font materials shared per font, with event-driven atlas updates.</summary>
    public sealed class WorldTextDepth : MonoBehaviour
    {
        private readonly Dictionary<Font,Material> fonts=new Dictionary<Font,Material>();
        public void Initialize(List<Object> owned)
        {
            var shader=Resources.Load<Shader>("Shaders/WorldText");
            foreach(var label in GetComponentsInChildren<TextMesh>(true))
            {
                var renderer=label.GetComponent<Renderer>();
                if(label.font==null||renderer.sharedMaterial.shader.name=="Signal/CRTText")continue;
                if(!fonts.TryGetValue(label.font,out var material))
                {
                    material=new Material(label.font.material){name="Depth-tested "+label.font.name,shader=shader,renderQueue=-1};
                    material.color=Color.white;
                    fonts.Add(label.font,material);owned.Add(material);
                }
                renderer.sharedMaterial=material;
            }
            Font.textureRebuilt+=RefreshAtlas;
        }
        private void RefreshAtlas(Font font)
        {
            if(fonts.TryGetValue(font,out var material)&&material!=null)material.mainTexture=font.material.mainTexture;
        }
        private void OnDestroy(){Font.textureRebuilt-=RefreshAtlas;}
    }
}

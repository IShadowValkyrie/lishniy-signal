#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Signal.Core
{
    public static class WorldTextDepthChecks
    {
        public static void Run(TextMesh source,Action<bool,string> require)
        {
            var root=new GameObject("Text occlusion diagnostic");root.transform.position=new Vector3(1000,1000,1000);
            var target=RenderTexture.GetTemporary(96,96,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(96,96,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            Material blockerMaterial=null;
            try
            {
                var view=new GameObject("Diagnostic camera");view.transform.SetParent(root.transform,false);view.transform.localPosition=new Vector3(0,0,-2);
                var camera=view.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<31;camera.targetTexture=target;
                // WorldText is lit. Give the isolated test a fixed light so room ambience cannot
                // change the glyph visibility threshold used to check depth occlusion.
                var lightObject=new GameObject("Diagnostic text light");
                lightObject.transform.SetParent(root.transform,false);
                var light=lightObject.AddComponent<Light>();
                light.type=LightType.Directional;
                light.cullingMask=1<<31;
                light.intensity=1;
                light.renderMode=LightRenderMode.ForcePixel;
                var text=new GameObject("Diagnostic text");text.layer=31;text.transform.SetParent(root.transform,false);
                var label=text.AddComponent<TextMesh>();label.font=source.font;label.fontSize=64;label.text="DEPTH";label.characterSize=.025f;label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;
                text.GetComponent<Renderer>().sharedMaterial=source.GetComponent<Renderer>().sharedMaterial;
                var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.layer=31;cube.transform.SetParent(root.transform,false);cube.transform.localPosition=new Vector3(0,0,-.2f);cube.transform.localScale=new Vector3(1.2f,1.2f,.1f);
                blockerMaterial=new Material(Shader.Find("Unlit/Color")){color=Color.black};cube.GetComponent<Renderer>().sharedMaterial=blockerMaterial;
                camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,96,96),0,0);image.Apply();
                int hidden=BrightPixels(image);require(hidden==0,"World text is visible through an opaque surface");
                cube.SetActive(false);camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,96,96),0,0);image.Apply();
                require(BrightPixels(image)>10,"Depth-tested world text is not visible when unobstructed");
                Debug.Log("SIGNAL WORLD TEXT: opaque geometry hides text; unobstructed glyphs remain visible");
            }
            finally
            {
                RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.Destroy(image);Object.Destroy(root);
                if(blockerMaterial!=null)Object.Destroy(blockerMaterial);
            }
        }
        private static int BrightPixels(Texture2D image)
        {
            int count=0;foreach(var pixel in image.GetPixels32())if(pixel.r>20)count++;return count;
        }
    }
}

#endif

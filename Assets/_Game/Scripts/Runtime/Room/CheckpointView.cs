using System.Collections.Generic;
using Signal.Narrative;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Signal.Room
{
    /// <summary>Single illustrated CCTV still for the checkpoint; further story frames can be added later.</summary>
    public sealed class CheckpointView : MonoBehaviour
    {
        private MimicInvestigation model;
        private Transform set;
        private Camera view;
        private RenderTexture image;
        private Material screen,artMaterial;
        private Texture original;
        private TextMesh footer;
        private string footerSource;
        private readonly List<Object> owned=new List<Object>();
        public RenderTexture Image=>image;
        public bool Bound=>screen!=null;
        public void Initialize(StationRoom room,MimicInvestigation investigation)
        {
            if(model!=null)model.Changed-=Refresh;
            model=investigation;
            if(set==null)Build(room);
            model.Changed+=Refresh;Refresh();
        }
        private void Build(StationRoom room)
        {
            set=new GameObject("Checkpoint CCTV illustration").transform;set.SetParent(transform,false);set.localPosition=new Vector3(1000,1000,1000);
            var art=Resources.Load<Texture2D>(MonitorTextureFactory.GateCameraResource);
            if(art==null)
            {
                Debug.LogError("Checkpoint illustration is missing; continuing without the CCTV still.");
                return;
            }
            // Unity strips built-in shaders that are only looked up by name from release players.
            // Load this shader as a Resources asset so Linux builds always include it.
            var illustrationShader=Resources.Load<Shader>("Shaders/CheckpointIllustration");
            if(illustrationShader==null)
            {
                Debug.LogError("Checkpoint illustration shader is missing; continuing without the CCTV still.");
                return;
            }
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Checkpoint single illustrated frame";quad.layer=30;quad.transform.SetParent(set,false);
            const float distance=10f,fieldOfView=48f;
            float height=2*distance*Mathf.Tan(fieldOfView*.5f*Mathf.Deg2Rad);
            quad.transform.localPosition=Vector3.zero;quad.transform.localScale=new Vector3(height*4f/3f,height,1);
            Object.Destroy(quad.GetComponent<Collider>());
            artMaterial=new Material(illustrationShader){name="Checkpoint illustration"};artMaterial.mainTexture=art;
            var crop=MonitorTextureFactory.GateCameraUv;
            artMaterial.mainTextureScale=crop.size;
            artMaterial.mainTextureOffset=crop.position;
            owned.Add(artMaterial);
            quad.GetComponent<Renderer>().sharedMaterial=artMaterial;
            var goCam=new GameObject("Checkpoint security camera");goCam.layer=30;goCam.transform.SetParent(set,false);view=goCam.AddComponent<Camera>();view.enabled=false;view.cullingMask=1<<30;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.006f,.010f,.015f);view.fieldOfView=fieldOfView;view.nearClipPlane=.1f;view.farClipPlane=45;goCam.transform.localPosition=new Vector3(0,0,-distance);goCam.transform.localRotation=Quaternion.identity;
            image=new RenderTexture(1024,768,24,RenderTextureFormat.ARGB32){name="Checkpoint CCTV still"};image.Create();view.targetTexture=image;view.Render();
            foreach(var marker in room.GetComponentsInChildren<MonitorSurface>())
            {
                var terminal=marker.transform.parent;
                if(terminal.name!="Security terminal")continue;
                screen=marker.GetComponent<Renderer>().sharedMaterial;
                original=screen.mainTexture;
                footer=terminal.Find("Screen footer")?.GetComponent<TextMesh>();
                break;
            }
        }
        private void Refresh()
        {
            bool atGate=model.AtGate;
            if(screen!=null)screen.mainTexture=atGate?image:original;
            if(!atGate||!model.HasBeresta||footer==null)return;
            string source=model.CameraCheckpointStatus;
            if(source==footerSource)return;
            footerSource=source;
            LocalizedWorldLabel.Set(footer,source);
        }
        private void OnDestroy()
        {
            if(model!=null)model.Changed-=Refresh;
            if(screen!=null)screen.mainTexture=original;
            if(view!=null)view.targetTexture=null;
            if(image!=null){image.Release();Destroy(image);}
            foreach(var item in owned)if(item!=null)Destroy(item);
        }
    }
}

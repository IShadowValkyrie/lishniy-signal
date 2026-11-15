using System;
using System.Collections.Generic;
using System.IO;
using Signal.Core;
using Signal.Room;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Signal.Editor
{
    /// <summary>Opt-in visual study only. Never applied during ordinary play or player builds.</summary>
    public static class MonitorHousingPreview
    {
        public static void Capture(StationDirector app)
        {
            var folder="Builds/ArtReview/MonitorHousingFinal";Directory.CreateDirectory(folder);
            var camera=new GameObject("Monitor study camera").AddComponent<Camera>();camera.CopyFrom(app.CurrentRoom.WorldCamera);camera.enabled=false;
            var target=RenderTexture.GetTemporary(1920,1080,24);var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            var monitor=app.CurrentRoom.transform.Find("Instruments/Map terminal");
            var positions=new[]{new Vector3(0,1.63f,-.83f),new Vector3(-2.75f,2.12f,.25f),new Vector3(-2.45f,1.62f,1.67f),new Vector3(-.10f,2.10f,2.90f),monitor.TransformPoint(new Vector3(-.78f,-.28f,-.72f))};
            var looks=new[]{new Vector3(0,1.35f,1f),new Vector3(-.45f,1.52f,1.55f),new Vector3(-.55f,1.48f,1.67f),new Vector3(0,1.45f,1.65f),monitor.TransformPoint(new Vector3(0,-.40f,.03f))};
            string[] names={"desk","three-quarter","side","rear","stand"};
            try
            {
                camera.targetTexture=target;
                for(int variant=0;variant<1;variant++)
                {
                    for(int i=0;i<positions.Length;i++)
                    {camera.fieldOfView=i==4?40:app.Settings.fieldOfView;camera.transform.position=positions[i];camera.transform.LookAt(looks[i]);camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();File.WriteAllBytes(folder+"/"+"final-"+names[i]+".png",pixels.EncodeToPNG());}
                }
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(pixels);Object.DestroyImmediate(camera.gameObject);}
            Debug.Log("SIGNAL MONITOR REVIEW PASS: integrated tapered housings captured in Play Mode with original supports.");
        }
    }
}

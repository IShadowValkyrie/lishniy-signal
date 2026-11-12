using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Static physical leads and a wall-mounted power strip; two shared-material meshes.</summary>
    public static class RoomPowerWiring
    {
        public static void Prepare(Transform room,List<Object> owned)
        {
            var previous=room.Find("Power wiring");
            if(previous!=null && previous.Find("Grouped power layout v2")!=null)return;
            if(previous!=null)Remove(previous.gameObject);
            var obsolete=room.Find("Instruments/Receiver mains connection");if(obsolete!=null)Remove(obsolete.gameObject);
            var root=new GameObject("Power wiring").transform;root.SetParent(room,false);
            var version=new GameObject("Grouped power layout v2").transform;version.SetParent(root,false);
            var rubber=room.Find("Instruments/Desk lamp/Lamp base").GetComponent<Renderer>().sharedMaterial;
            var ivory=room.Find("Room props/Cabinet door/Routine checklist").GetComponent<Renderer>().sharedMaterial;
            var dark=new Geometry();var light=new Geometry();
            // One horizontal strip and one aligned wall outlet, below the rear edge of the desk.
            light.Box(new Vector3(-1.05f,.90f,3.38f),new Vector3(1.06f,.16f,.05f),Quaternion.identity);
            light.Box(new Vector3(-1.87f,.90f,3.4125f),new Vector3(.13f,.16f,.025f),Quaternion.identity);
            dark.Box(new Vector3(-1.87f,.90f,3.365f),new Vector3(.06f,.07f,.07f),Quaternion.identity);
            dark.Tube(new[]{new Vector3(-1.58f,.90f,3.38f),new Vector3(-1.66f,.88f,3.32f),new Vector3(-1.76f,.87f,3.32f),new Vector3(-1.87f,.90f,3.33f)},.007f);
            var lamp=room.Find("Instruments/Desk lamp/Lamp base");
            var start=lamp.position+new Vector3(0,-.005f,.15f);
            Lead(root,dark,"Lamp feed",start,0,new[]{start,new Vector3(-1.88f,1.119f,1.25f),new Vector3(-2.12f,1.119f,1.46f),new Vector3(-2.20f,1.119f,1.83f),new Vector3(-2.20f,1.119f,2.02f),new Vector3(-2.20f,1.02f,2.14f),new Vector3(-1.70f,.95f,2.18f),new Vector3(-1.45f,.72f,3.14f)});
            for(int i=0;i<3;i++)
            {
                var monitor=room.Find("Instruments/"+new[]{"Map terminal","Security terminal","Radio terminal"}[i]);
                start=monitor.TransformPoint(new Vector3(.22f,-.19f,.317f));
                dark.Box(monitor.TransformPoint(new Vector3(.22f,-.19f,.302f)),new Vector3(.07f,.05f,.035f),monitor.rotation);
                float portX=-1.25f+i*.2f;
                Lead(root,dark,"Monitor feed "+i,start,i+1,new[]{start,start+monitor.forward*.10f,new Vector3((start+monitor.forward*.18f).x,1.24f,2.04f),new Vector3(start.x,.95f-i*.015f,2.20f),new Vector3(portX,.91f-i*.015f,2.30f),new Vector3(portX,.72f,3.14f)});
            }
            var radio=room.Find("Instruments/Shortwave receiver");start=radio.TransformPoint(new Vector3(-.20f,.055f,.18f));
            Lead(root,dark,"Radio feed",start,4,new[]{start,new Vector3(-1.23f,1.118f,1.25f),new Vector3(-1.56f,1.118f,1.68f),new Vector3(-1.56f,1.118f,2.02f),new Vector3(-1.56f,1.00f,2.14f),new Vector3(-.65f,.91f,2.32f),new Vector3(-.65f,.72f,3.14f)});
            dark.Box(new Vector3(-.56f,.90f,3.343f),new Vector3(.035f,.065f,.023f),Quaternion.identity);
            dark.Build(root,"Power leads and plugs",rubber,owned);light.Build(root,"Power strip and outlet",ivory,owned);
        }
        public static void ValidateDeskClearance(Transform room)
        {
            var desk=room.Find("Desk");var wire=room.Find("Power wiring/Power leads and plugs");
            if(desk==null || wire==null)throw new System.InvalidOperationException("Desk or wiring missing");
            var solids=new List<Bounds>();
            foreach(var renderer in desk.GetComponentsInChildren<Renderer>())
                if(renderer.name.StartsWith("Walnut top plank") || renderer.name=="Front edge")solids.Add(renderer.bounds);
            var mesh=wire.GetComponent<MeshFilter>().sharedMesh;
            foreach(var vertex in mesh.vertices)
            {
                var point=wire.TransformPoint(vertex);
                foreach(var solid in solids)
                    if(solid.Contains(point))throw new System.InvalidOperationException("Power cable intersects tabletop at "+point);
            }
        }
        private static void Remove(GameObject item)
        {
            item.SetActive(false);if(Application.isPlaying)Object.Destroy(item);else Object.DestroyImmediate(item);
        }
        private static void Lead(Transform root,Geometry geometry,string name,Vector3 start,int slot,Vector3[] route)
        {
            float x=-1.45f+slot*.2f;
            var points=new List<Vector3>(route){new Vector3(x,.76f,3.27f),new Vector3(x,.86f,3.305f),new Vector3(x,.90f,3.3125f)};
            geometry.Tube(points.ToArray(),.006f);
            geometry.Box(new Vector3(x,.90f,3.337f),new Vector3(.09f,.075f,.06f),Quaternion.identity);
            var anchor=new GameObject(name).transform;anchor.SetParent(root,false);anchor.position=start;
        }
        private sealed class Geometry
        {
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<int> triangles=new List<int>();
            public void Box(Vector3 center,Vector3 size,Quaternion rotation)
            {
                var mesh=BeveledBox.Create(size);int offset=vertices.Count;
                foreach(var v in mesh.vertices)vertices.Add(center+rotation*v);
                foreach(var index in mesh.triangles)triangles.Add(offset+index);
                if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
            }
            public void Tube(Vector3[] controls,float radius)
            {
                var points=new List<Vector3>();
                for(int i=0;i<controls.Length-1;i++)
                {
                    var a=controls[Mathf.Max(0,i-1)];var b=controls[i];var c=controls[i+1];var d=controls[Mathf.Min(controls.Length-1,i+2)];
                    int steps=Mathf.Max(4,Mathf.CeilToInt(Vector3.Distance(b,c)/.06f));
                    for(int j=0;j<steps;j++)
                    {
                        float t=j/(float)steps;
                        var point=.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
                        // Keep height within the segment endpoints: a spline must not sag into the tabletop.
                        point.y=Mathf.Lerp(b.y,c.y,Mathf.SmoothStep(0,1,t));points.Add(point);
                    }
                }
                points.Add(controls[controls.Length-1]);int first=vertices.Count;
                for(int i=0;i<points.Count;i++)
                {
                    var tangent=points[Mathf.Min(i+1,points.Count-1)]-points[Mathf.Max(0,i-1)];
                    var rotation=Quaternion.FromToRotation(Vector3.forward,tangent.normalized);
                    for(int n=0;n<8;n++){float angle=n*Mathf.PI/4;vertices.Add(points[i]+rotation*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*radius);}
                    if(i==0)continue;
                    for(int n=0;n<8;n++)
                    {
                        int a=first+(i-1)*8+n,b=first+(i-1)*8+(n+1)%8,c=first+i*8+n,d=first+i*8+(n+1)%8;
                        triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(b);triangles.Add(d);triangles.Add(c);
                    }
                }
            }
            public void Build(Transform parent,string name,Material material,List<Object> owned)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
        }
    }
}

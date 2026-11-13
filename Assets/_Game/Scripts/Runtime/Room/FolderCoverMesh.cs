using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>A single thin card sheet folded around the document stack.</summary>
    public static class FolderCoverMesh
    {
        public static Mesh Create()
        {
            const int bendSteps=16;
            var outer=new List<Vector2>{new Vector2(.20f,0),new Vector2(-.195f,0)};
            var inner=new List<Vector2>{new Vector2(.20f,.0008f),new Vector2(-.195f,.0008f)};
            for(int i=1;i<=bendSteps;i++)
            {
                float a=-Mathf.PI*.5f-i*Mathf.PI/bendSteps;
                var center=new Vector2(-.195f,.0029f);
                outer.Add(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.0029f);
                inner.Add(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.0021f);
            }
            outer.Add(new Vector2(.20f,.0058f));inner.Add(new Vector2(.20f,.0050f));
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int i=0;i<outer.Count-1;i++)
            {
                Quad(vertices,triangles,V(outer[i],-.245f),V(outer[i],.245f),V(outer[i+1],.245f),V(outer[i+1],-.245f));
                Quad(vertices,triangles,V(inner[i+1],-.245f),V(inner[i+1],.245f),V(inner[i],.245f),V(inner[i],-.245f));
                Quad(vertices,triangles,V(outer[i],-.245f),V(outer[i+1],-.245f),V(inner[i+1],-.245f),V(inner[i],-.245f));
                Quad(vertices,triangles,V(inner[i],.245f),V(inner[i+1],.245f),V(outer[i+1],.245f),V(outer[i],.245f));
            }
            foreach(int i in new[]{0,outer.Count-1})
            {
                var a=V(outer[i],-.245f);var b=V(outer[i],.245f);var c=V(inner[i],.245f);var d=V(inner[i],-.245f);
                if(i==0)Quad(vertices,triangles,d,c,b,a);else Quad(vertices,triangles,a,b,c,d);
            }
            var mesh=new Mesh{name="Thin folded archive cover"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static Vector3 V(Vector2 p,float z)=>new Vector3(p.x,p.y,z);
        private static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
    }
}

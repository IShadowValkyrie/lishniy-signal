using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    public static class LatheMesh
    {
        public static Mesh Create(Vector2[] profile, int segments = 40)
        {
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for(int row=0;row<profile.Length;row++)for(int i=0;i<=segments;i++)
            {
                float a=i*Mathf.PI*2/segments;
                vertices.Add(new Vector3(Mathf.Cos(a)*profile[row].x,profile[row].y,Mathf.Sin(a)*profile[row].x));
                uv.Add(new Vector2((float)i/segments,(float)row/(profile.Length-1)));
            }
            for(int row=0;row<profile.Length-1;row++)for(int i=0;i<segments;i++)
            {
                int a=row*(segments+1)+i,b=a+segments+1;
                triangles.Add(a);triangles.Add(b);triangles.Add(a+1);
                triangles.Add(a+1);triangles.Add(b);triangles.Add(b+1);
            }
            var mesh=new Mesh{name="Turned ceramic or metal shell"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}

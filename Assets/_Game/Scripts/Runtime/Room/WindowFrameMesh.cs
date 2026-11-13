using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>One solid frame with three openings; joints have no overlapping bars or end caps.</summary>
    public static class WindowFrameMesh
    {
        public static Mesh Create()
        {
            float[] x={-2.45f,-2.355f,-1.545f,-1.455f,1.455f,1.545f,2.355f,2.45f};
            float[] y={1.58f,1.68f,3.12f,3.22f};
            const float front=3.375f,back=3.475f;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int i=0;i<7;i++)for(int j=0;j<3;j++)
            {
                if(!Solid(i,j))continue;
                float a=x[i],b=x[i+1],c=y[j],d=y[j+1];
                Quad(vertices,triangles,new Vector3(a,c,front),new Vector3(a,d,front),new Vector3(b,d,front),new Vector3(b,c,front));
                Quad(vertices,triangles,new Vector3(a,c,back),new Vector3(b,c,back),new Vector3(b,d,back),new Vector3(a,d,back));
                if(!Solid(i-1,j))Quad(vertices,triangles,new Vector3(a,c,back),new Vector3(a,d,back),new Vector3(a,d,front),new Vector3(a,c,front));
                if(!Solid(i+1,j))Quad(vertices,triangles,new Vector3(b,c,front),new Vector3(b,d,front),new Vector3(b,d,back),new Vector3(b,c,back));
                if(!Solid(i,j-1))Quad(vertices,triangles,new Vector3(a,c,front),new Vector3(b,c,front),new Vector3(b,c,back),new Vector3(a,c,back));
                if(!Solid(i,j+1))Quad(vertices,triangles,new Vector3(a,d,back),new Vector3(b,d,back),new Vector3(b,d,front),new Vector3(a,d,front));
            }
            var mesh=new Mesh{name="Continuous three-section window frame"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static bool Solid(int x,int y)=>x>=0&&x<7&&y>=0&&y<3&&(y!=1||x%2==0);
        private static void Quad(List<Vector3> vertices,List<int> triangles,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
    }
}

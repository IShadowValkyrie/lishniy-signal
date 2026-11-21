using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Small physical edge radii catch the light on painted instruments and furniture.</summary>
    public static class BeveledBox
    {
        /// <summary>Map the complete image to an existing horizontal surface by physical X/Z coordinates.</summary>
        public static void ProjectTopUvs(Mesh mesh)
        {
            var vertices=mesh.vertices;var uv=new Vector2[vertices.Length];var bounds=mesh.bounds;
            for(int i=0;i<vertices.Length;i++)uv[i]=new Vector2((vertices[i].x-bounds.min.x)/bounds.size.x,(vertices[i].z-bounds.min.z)/bounds.size.z);
            mesh.uv=uv;
        }

        public static Mesh Create(Vector3 size)
        {
            Vector3 h = size * .5f;
            float radius = Mathf.Min(.018f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .16f);
            Vector3 inner = h - Vector3.one * radius;
            var vertices = new List<Vector3>(); var normals = new List<Vector3>();
            var uv = new List<Vector2>(); var triangles = new List<int>();
            Vector3[] directions = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (Vector3 direction in directions)
            {
                Vector3 u = direction.y == 0 ? Vector3.up : Vector3.forward;
                Vector3 v = Vector3.Cross(direction, u);
                float hu = Vector3.Dot(h, new Vector3(Mathf.Abs(u.x), Mathf.Abs(u.y), Mathf.Abs(u.z)));
                float hv = Vector3.Dot(h, new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)));
                float hn = Vector3.Dot(h, new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
                float[] xs = { -hu, -hu + radius, hu - radius, hu };
                float[] ys = { -hv, -hv + radius, hv - radius, hv };
                int start = vertices.Count;
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
                {
                    Vector3 p = direction * hn + u * xs[x] + v * ys[y];
                    Vector3 core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    Vector3 n = (p - core).normalized;
                    vertices.Add(core + n * radius); normals.Add(n);
                    uv.Add(new Vector2((float)x / 3, (float)y / 3));
                }
                for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++)
                {
                    int a = start + y * 4 + x;
                    triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 5);
                    triangles.Add(a); triangles.Add(a + 5); triangles.Add(a + 4);
                }
            }
            var mesh = new Mesh { name = "Beveled box" };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds(); return mesh;
        }
    }
}

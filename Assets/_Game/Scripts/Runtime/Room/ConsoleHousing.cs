using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>A flat-bottomed enclosure with an inclined front panel, rather than a rotated box.</summary>
    public static class ConsoleHousing
    {
        public static Mesh Create()
        {
            Vector3[] p={new Vector3(-.33f,0,-.17f),new Vector3(.33f,0,-.17f),new Vector3(.33f,0,.17f),new Vector3(-.33f,0,.17f),new Vector3(-.33f,.25f,-.04f),new Vector3(.33f,.25f,-.04f),new Vector3(.33f,.25f,.17f),new Vector3(-.33f,.25f,.17f)};
            int[][] faces={new[]{0,3,2,1},new[]{4,5,6,7},new[]{0,1,5,4},new[]{3,7,6,2},new[]{0,4,7,3},new[]{1,2,6,5}};
            var vertices=new List<Vector3>();var triangles=new List<int>();
            foreach(var face in faces){int start=vertices.Count;foreach(int index in face)vertices.Add(p[index]);triangles.Add(start);triangles.Add(start+2);triangles.Add(start+1);triangles.Add(start);triangles.Add(start+3);triangles.Add(start+2);}
            var mesh=new Mesh{name="Flat base wedge console"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}

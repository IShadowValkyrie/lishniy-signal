using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    public sealed class StationRadioDisplay : MonoBehaviour
    {
        public const string WorkingFrequency = "164.250 MHz", EmergencyFrequency = "156.800 MHz";
        public string Frequency => IsEmergency ? EmergencyFrequency : WorkingFrequency;
        public bool IsEmergency { get; private set; }
        private Transform needle;
        private readonly TextMesh[] divisions = new TextMesh[5];
        public void Initialize(StationRoom room)
        {
            foreach (var item in room.GetComponentsInChildren<Transform>()) if (item.name == "Tuning needle") needle = item;
            if(needle!=null)
            {
                var scale=needle.parent.Find("Analogue tuning scale");
                if(scale!=null)for(int i=0;i<5;i++)divisions[i]=scale.Find("Dial label "+i)?.GetComponent<TextMesh>();
            }
            Tune(false);
        }
        public void Tune(bool emergency)
        {
            IsEmergency = emergency;
            for(int i=0;i<divisions.Length;i++)if(divisions[i]!=null)divisions[i].text=((emergency?152:162)+i*2).ToString();
            if (needle != null)
            {
                var p = needle.localPosition; p.x = Mathf.Lerp(-.145f,.143f,((emergency?156.8f:164.25f)-(emergency?151:161))/10); needle.localPosition = p;
            }
        }
        /// <summary>Mechanical band scale; eighth-MHz subdivisions, one mesh, individually aligned major labels.</summary>
        public static Mesh BuildAnalogueScale(Transform receiver, Material ink, Font font)
        {
            var scale = new GameObject("Analogue tuning scale");scale.transform.SetParent(receiver,false);
            scale.transform.localPosition = new Vector3(0,.195f,-.220f);
            var vertices = new List<Vector3>();var triangles = new List<int>();
            for(int i=0;i<=80;i++)
            {
                float x=Mathf.Lerp(-.145f,.143f,i/80f);
                float height=i%16==8?.033f:i%4==0?.024f:i%2==0?.016f:.009f;
                float width=i%4==0?.0017f:.0009f;int n=vertices.Count;
                vertices.Add(new Vector3(x-width/2,-height/2,0));vertices.Add(new Vector3(x+width/2,-height/2,0));
                vertices.Add(new Vector3(x+width/2,height/2,0));vertices.Add(new Vector3(x-width/2,height/2,0));
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+1);triangles.Add(n);triangles.Add(n+3);triangles.Add(n+2);
            }
            var mesh=new Mesh {name="VHF analogue dial divisions"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            scale.AddComponent<MeshFilter>().sharedMesh=mesh;scale.AddComponent<MeshRenderer>().sharedMaterial=ink;
            for(int i=0;i<5;i++)
            {
                var go=new GameObject("Dial label "+i);go.transform.SetParent(scale.transform,false);
                go.transform.localPosition=new Vector3(Mathf.Lerp(-.145f,.143f,.1f+i*.2f),-.035f,-.005f);
                var label=go.AddComponent<TextMesh>();label.text=(162+i*2).ToString();label.font=font;label.fontSize=64;label.characterSize=.009f*.25f;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=new Color(.14f,.11f,.06f);
                go.GetComponent<Renderer>().sharedMaterial=font.material;
            }
            var unit=new GameObject("Dial unit");unit.transform.SetParent(scale.transform,false);unit.transform.localPosition=new Vector3(.138f,.023f,-.005f);
            var units=unit.AddComponent<TextMesh>();units.text="МГц";units.font=font;units.fontSize=64;units.characterSize=.006f*.25f;units.anchor=TextAnchor.MiddleRight;units.color=new Color(.14f,.11f,.06f);unit.GetComponent<Renderer>().sharedMaterial=font.material;
            return mesh;
        }
    }
}

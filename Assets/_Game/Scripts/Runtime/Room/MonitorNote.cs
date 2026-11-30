using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Localized paper note on the central CRT, independent of monitor power.</summary>
    public sealed class MonitorNote : MonoBehaviour
    {
        private Material paper,reverse;
        private Mesh paperMesh;
        private Texture2D russian,english;
        public static void Prepare(Transform room)
        {
            var monitor=room.Find("Instruments/Security terminal");
            if(monitor==null||monitor.Find("Useful monitor note")!=null)return;
            var ru=Resources.Load<Texture2D>("Art/NoteRu");
            var en=Resources.Load<Texture2D>("Art/NoteEng");
            if(ru==null||en==null)return;
            var note=new GameObject("Useful monitor note");
            note.name="Useful monitor note";
            note.transform.SetParent(monitor,false);
            note.transform.localPosition=new Vector3(.33f,-.40f,-.35f);
            note.transform.localRotation=Quaternion.Euler(0,0,-3);
            note.transform.localScale=Vector3.one*.93f;

            var binding=note.AddComponent<MonitorNote>();
            binding.russian=ru;binding.english=en;
            binding.paper=new Material(Shader.Find("Standard")){name="Localized monitor paper front"};
            binding.paper.SetFloat("_Glossiness",.04f);
            binding.reverse=new Material(Shader.Find("Signal/Surface")){name="Monitor paper back and cut edges",color=new Color(.85f,.74f,.51f)};
            binding.reverse.SetFloat("_SurfaceKind",2);
            binding.reverse.SetFloat("_Glossiness",.04f);
            binding.paperMesh=CreatePaperMesh();
            note.AddComponent<MeshFilter>().sharedMesh=binding.paperMesh;
            note.AddComponent<MeshRenderer>().sharedMaterials=new[]{binding.paper,binding.reverse};
            var collider=note.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,0,-.012f);
            collider.size=new Vector3(.242f,.242f,.04f);
            var hit=note.AddComponent<StationInteractable>();
            hit.action=RoomAction.FocusMonitorNote;
            hit.displayName="Полезные заметки";
            hit.prompt="Нажмите, чтобы прочитать";
            binding.Refresh();
        }
        // A closed, two-sided paper mesh: glued top, bowed sheet and a curled lower corner.
        // Front and reverse share the same silhouette with a 0.8 mm cut edge.
        private static Mesh CreatePaperMesh()
        {
            const int steps=12,stride=steps+1,count=stride*stride;
            const float half=.12f,thickness=.0008f;
            var vertices=new Vector3[count*2];var uv=new Vector2[count*2];
            for(int y=0;y<=steps;y++)for(int x=0;x<=steps;x++)
            {
                float u=x/(float)steps,v=y/(float)steps;
                float lower=Mathf.Clamp01((.70f-v)/.70f);
                float curl=lower*lower*(.014f+Mathf.Pow(u,4)*.014f);
                int i=y*stride+x;
                vertices[i]=new Vector3((u-.5f)*half*2,(v-.5f)*half*2,-curl);
                vertices[i+count]=vertices[i]+Vector3.forward*thickness;
                uv[i]=uv[i+count]=new Vector2(u,v);
            }
            var front=new System.Collections.Generic.List<int>();
            var back=new System.Collections.Generic.List<int>();
            for(int y=0;y<steps;y++)for(int x=0;x<steps;x++)
            {
                int i=y*stride+x;
                front.AddRange(new[]{i,i+stride,i+1,i+1,i+stride,i+stride+1});
                back.AddRange(new[]{i+count,i+1+count,i+stride+count,i+1+count,i+stride+1+count,i+stride+count});
            }
            // Walk the front perimeter counter-clockwise, closing all four cut edges.
            var edge=new System.Collections.Generic.List<int>();
            for(int x=0;x<steps;x++)edge.Add(x);
            for(int y=0;y<steps;y++)edge.Add(y*stride+steps);
            for(int x=steps;x>0;x--)edge.Add(steps*stride+x);
            for(int y=steps;y>0;y--)edge.Add(y*stride);
            for(int k=0;k<edge.Count;k++)
            {
                int a=edge[k],b=edge[(k+1)%edge.Count];
                back.AddRange(new[]{a,b,b+count,a,b+count,a+count});
            }
            var mesh=new Mesh{name="Curled monitor paper 3D"};
            mesh.vertices=vertices;mesh.uv=uv;mesh.subMeshCount=2;
            mesh.SetTriangles(front,0);mesh.SetTriangles(back,1);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private void OnEnable(){Localization.Changed+=Refresh;Refresh();}
        private void OnDisable(){Localization.Changed-=Refresh;}
        private void Refresh()
        {if(paper!=null)paper.mainTexture=Localization.Language==GameLanguage.English?english:russian;}
        private void OnDestroy()
        {
            if(paper!=null)Destroy(paper);
            if(reverse!=null)Destroy(reverse);
            if(paperMesh!=null)Destroy(paperMesh);
        }
    }
}

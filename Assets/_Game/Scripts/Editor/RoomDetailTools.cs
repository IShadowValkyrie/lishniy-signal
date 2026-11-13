using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Signal.Editor
{
    public static class RoomDetailTools
    {
        [MenuItem("Лишний сигнал/Обновить детали комнаты")]
        public static void UpdateAuthoredDetails()
        {
            const string path="Assets/_Game/Art/Generated/SmoothMugHandle.asset";
            const int steps=48,sides=16;
            var vertices=new Vector3[(steps+1)*(sides+1)];var normals=new Vector3[vertices.Length];var triangles=new int[steps*sides*6];
            for(int i=0;i<=steps;i++)
            {
                float a=i*Mathf.PI/steps;
                var center=new Vector3(-.078f-Mathf.Sin(a)*.071f,.09f+Mathf.Cos(a)*.057f,0);
                var radial=new Vector3(-Mathf.Sin(a)*.057f,Mathf.Cos(a)*.071f,0).normalized;
                float radius=.007f+.0015f*Mathf.Pow(Mathf.Abs(Mathf.Cos(a)),8);
                for(int j=0;j<=sides;j++)
                {
                    float b=j*Mathf.PI*2/sides;int k=i*(sides+1)+j;
                    normals[k]=radial*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b);vertices[k]=center+normals[k]*radius;
                }
            }
            int n=0;
            for(int i=0;i<steps;i++)for(int j=0;j<sides;j++)
            {
                int a=i*(sides+1)+j,b=a+sides+1;
                triangles[n++]=a;triangles[n++]=b;triangles[n++]=a+1;
                triangles[n++]=a+1;triangles[n++]=b;triangles[n++]=b+1;
            }
            var mesh=new Mesh{name="Continuous enamel mug handle"};mesh.vertices=vertices;mesh.normals=normals;mesh.triangles=triangles;mesh.RecalculateBounds();
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);}
            AssetDatabase.SaveAssets();
            const string framePath="Assets/_Game/Art/Generated/ContinuousWindowFrame.asset";
            var frameMesh=Signal.Room.WindowFrameMesh.Create();
            var savedFrame=AssetDatabase.LoadAssetAtPath<Mesh>(framePath);
            if(savedFrame==null)AssetDatabase.CreateAsset(frameMesh,framePath);
            else{EditorUtility.CopySerialized(frameMesh,savedFrame);Object.DestroyImmediate(frameMesh);frameMesh=savedFrame;EditorUtility.SetDirty(savedFrame);}
            AssetDatabase.SaveAssets();
            foreach(string scene in new[]{"Title","Dispatch"})
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/"+scene+".unity");
                var room=Object.FindAnyObjectByType<Signal.Room.StationRoom>();
                var tea=room.transform.Find("Room props/Tea and mug");
                foreach(Transform part in tea)if(part.name=="Curved cup handle")part.gameObject.SetActive(false);
                var handle=tea.Find("Smooth cup handle");
                if(handle==null){handle=new GameObject("Smooth cup handle").transform;handle.SetParent(tea,false);handle.gameObject.AddComponent<MeshFilter>();handle.gameObject.AddComponent<MeshRenderer>();}
                handle.GetComponent<MeshFilter>().sharedMesh=mesh;
                handle.GetComponent<MeshRenderer>().sharedMaterial=tea.Find("Enamel tea mug").GetComponent<Renderer>().sharedMaterial;
                foreach(var part in room.GetComponentsInChildren<Transform>(true))
                {
                    if(part.name=="Loose form")part.gameObject.SetActive(false);
                    if(part.name=="Carcass base")
                    {
                        var position=part.localPosition;position.y=.0525f;part.localPosition=position;
                    }
                    if(part.name=="Carcass side"||part.name=="Carcass back")
                    {
                        var position=part.localPosition;position.y=.5025f;part.localPosition=position;
                        part.localScale=new Vector3(1,.925f/.95f,1);
                    }
                }
                var window=room.transform.Find("Architecture/Window");
                Material frameMaterial=null;
                foreach(Transform part in window)
                {
                    if(part.name=="Window upright")frameMaterial=part.GetComponent<Renderer>().sharedMaterial;
                    if(part.name=="Window upright"||part.name=="Window sill"||part.name=="Window crossbar"||part.name=="Left vertical divider"||part.name=="Right vertical divider")part.gameObject.SetActive(false);
                }
                var frame=window.Find("Continuous three-section frame");
                if(frameMaterial==null&&frame!=null)frameMaterial=frame.GetComponent<Renderer>().sharedMaterial;
                if(frame==null){frame=new GameObject("Continuous three-section frame").transform;frame.SetParent(window,false);frame.gameObject.AddComponent<MeshFilter>();frame.gameObject.AddComponent<MeshRenderer>();}
                frame.GetComponent<MeshFilter>().sharedMesh=frameMesh;frame.GetComponent<Renderer>().sharedMaterial=frameMaterial;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
        }
        public static void UpdateAndBuild(){UpdateAuthoredDetails();ProjectTools.BuildPreviews();ProjectTools.BuildLinux();}
    }
}

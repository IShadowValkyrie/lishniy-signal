using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Signal.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Signal.Editor
{
    public static class DeskCdPlayerArt
    {
        private const string Root="Assets/_Game/Resources/Props";
        private const string Prefab=Root+"/DeskCdPlayer.prefab";
        private const string Geometry=Root+"/DeskCdPlayerArt.asset";

        [MenuItem("Лишний сигнал/Обновить модель CD-плеера")]
        public static void Install()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            var assets=new List<Object>();
            const string playerName="Desk CD player";
            var preview=EditorSceneManager.NewPreviewScene();
            GameObject prefab;
            try
            {
                var player=new GameObject(playerName);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player,preview);
                new Model(player.transform,assets).Build();
                SaveMeshes(player,assets);
                prefab=PrefabUtility.SaveAsPrefabAsset(player,Prefab);
                if(prefab==null)throw new InvalidOperationException("Could not save the CD player prefab.");
            }
            finally {EditorSceneManager.ClosePreviewScene(preview);}
            foreach(string name in new[]{"Title","Dispatch"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/"+name+".unity");
                var instruments=scene.GetRootGameObjects().Single(root=>root.GetComponent<StationRoom>()!=null)
                    .transform.Find("Instruments");
                var existing=instruments.Find(playerName);
                if(existing!=null)
                {
                    existing.SetLocalPositionAndRotation(prefab.transform.localPosition,prefab.transform.localRotation);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(existing);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                else
                {
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,instruments);
                    instance.name=playerName;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void SaveMeshes(GameObject player,List<Object> assets)
        {
            var previous=AssetDatabase.LoadAllAssetsAtPath(Geometry);
            if(previous.Length==0)
            {
                AssetDatabase.CreateAsset(assets[0],Geometry);
                foreach(var asset in assets.Skip(1))AssetDatabase.AddObjectToAsset(asset,Geometry);
            }
            else
            {
                var saved=new Dictionary<Object,Object>();
                foreach(var asset in assets)
                {
                    var match=previous.FirstOrDefault(old=>old.GetType()==asset.GetType()&&old.name==asset.name);
                    if(match==null){AssetDatabase.AddObjectToAsset(asset,Geometry);continue;}
                    EditorUtility.CopySerialized(asset,match);
                    saved.Add(asset,match);
                }
                foreach(var mesh in player.GetComponentsInChildren<MeshFilter>())
                    if(saved.TryGetValue(mesh.sharedMesh,out var match))mesh.sharedMesh=(Mesh)match;
                foreach(var renderer in player.GetComponentsInChildren<MeshRenderer>())
                    if(saved.TryGetValue(renderer.sharedMaterial,out var match))renderer.sharedMaterial=(Material)match;
                foreach(var asset in saved.Keys)Object.DestroyImmediate(asset);
            }
            AssetDatabase.SaveAssets();
        }

        private sealed class Model
        {
            private readonly Transform root;
            private readonly List<Object> assets;
            private readonly Dictionary<Material,List<CombineInstance>> groups=new Dictionary<Material,List<CombineInstance>>();
            private readonly Material shell,trim,black,steel,ink,screen,segments,paper,clear;
            private readonly Font font=Resources.Load<Font>("Fonts/LiberationSans");

            public Model(Transform root,List<Object> assets)
            {
                this.root=root;this.assets=assets;
                shell=Surface("Graphite moulded ABS",new Color(.133f,.122f,.111f),.04f,.27f);
                shell.SetFloat("_Wear",.34f);
                shell.SetTexture("_WearMap",Resources.Load<Texture2D>("Textures/DesktopWear"));
                shell.SetTextureScale("_WearMap",new Vector2(1.2f,1.2f));
                trim=Surface("Worn dark steel and plastic",new Color(.15f,.14f,.13f),.42f,.36f);
                black=Surface("Rubber and speaker cloth",new Color(.022f,.024f,.024f),0,.14f);
                steel=Surface("Tarnished nickel",new Color(.35f,.33f,.28f),.68f,.40f);
                ink=Surface("Faded ivory markings",new Color(.63f,.58f,.48f),0,.25f);
                screen=Surface("Amber LCD filter",new Color(.28f,.17f,.08f),.10f,.53f);
                screen.SetColor("_EmissionColor",new Color(.065f,.032f,.008f));
                segments=Surface("Unlit LCD segments",new Color(.036f,.022f,.009f),0,.22f);
                paper=Surface("Aged CD booklet",new Color(.58f,.51f,.41f),0,.20f);
                clear=new Material(Shader.Find("Standard")){name="Clear CD jewel case"};
                clear.color=new Color(.65f,.73f,.77f,.26f);
                clear.SetFloat("_Glossiness",.79f);
                clear.SetFloat("_Mode",3);
                clear.SetOverrideTag("RenderType","Transparent");
                clear.SetInt("_SrcBlend",(int)BlendMode.One);
                clear.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                clear.SetInt("_ZWrite",0);
                clear.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                clear.renderQueue=(int)RenderQueue.Transparent;
                assets.Add(clear);
            }

            private Material Surface(string name,Color color,float metal,float smooth)
            {
                var material=new Material(Shader.Find("Signal/Surface")){name=name,color=color};
                material.SetFloat("_Metallic",metal);
                material.SetFloat("_Glossiness",smooth);
                assets.Add(material);
                return material;
            }

            private void Add(Mesh mesh,Material material,Vector3 center,Quaternion rotation)
            {
                if(!groups.TryGetValue(material,out var list))
                    groups.Add(material,list=new List<CombineInstance>());
                list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(center,rotation,Vector3.one)});
            }

            private void Box(Material material,Vector3 center,Vector3 size,Quaternion? rotation=null)
                =>Add(BeveledBox.Create(size),material,center,rotation??Quaternion.identity);

            private static Vector3 Front(float x,float y,float z=-.111f)=>new Vector3(x,y,z);

            public void Build()
            {
                root.localPosition=new Vector3(1.228f,1.11f,.720f);
                root.localRotation=Quaternion.Euler(0,38,0);
                Box(shell,new Vector3(0,.08325f,0),new Vector3(.307f,.1165f,.217f));
                Box(black,new Vector3(0,.0235f,.0005f),new Vector3(.292f,.008f,.199f));
                Box(shell,new Vector3(0,.015f,.001f),new Vector3(.300f,.016f,.212f));
                foreach(float x in new[]{-.113f,.113f})
                foreach(float z in new[]{-.073f,.073f})
                    Disc(black,new Vector3(x,0,z),Vector3.up,.014f,.009f,28);

                BuildLid();
                BuildSpeaker();
                BuildControls();
                BuildRear();
                BuildJewelCase();
                BakeRenderers();

                var hit=root.gameObject.AddComponent<BoxCollider>();
                hit.center=new Vector3(0,.074f,0);
                hit.size=new Vector3(.308f,.14f,.222f);
                var inspect=root.gameObject.AddComponent<StationInteractable>();
                inspect.action=RoomAction.FocusCdPlayer;
                inspect.displayName="CD-плеер";
                inspect.prompt="Нажмите, чтобы осмотреть";
            }

            private void BuildLid()
            {
                var lid=new Vector3(-.010f,.1415f,.005f);
                Disc(black,lid,Vector3.up,.081f,.0026f,80);
                Revolve(shell,lid+Vector3.up*.0022f,Vector3.up,80,new[]
                {
                    new Vector2(0,0),new Vector2(.0785f,0),new Vector2(.0785f,.0008f),
                    new Vector2(.0762f,.0032f),new Vector2(.071f,.0043f),new Vector2(0,.0043f)
                });
                Box(black,new Vector3(-.01f,.1425f,-.077f),new Vector3(.031f,.0025f,.013f));
                Box(trim,new Vector3(-.01f,.1445f,-.078f),new Vector3(.022f,.002f,.005f));
                foreach(float x in new[]{-.046f,.027f})
                    Box(trim,new Vector3(x,.141f,.087f),new Vector3(.025f,.005f,.012f));
                Label("Lid marking","PUSH OPEN",new Vector3(-.010f,.1425f,-.092f),Quaternion.Euler(90,0,0),.0038f,new Color(.46f,.43f,.38f));
            }

            private void BuildSpeaker()
            {
                var center=Front(-.074f,.073f,-.111f);
                Disc(black,center+Vector3.forward*.0005f,Vector3.forward,.0565f,.0065f,72);
                Revolve(trim,center,Vector3.back,80,new[]{
                    new Vector2(.064f,-.003f),new Vector2(.064f,0),new Vector2(.060f,.0037f),
                    new Vector2(.056f,.0045f),new Vector2(.0535f,.003f),new Vector2(.0535f,.001f)
                });
                var grille=new MeshData();
                const float pitch=.00625f;
                for(int row=-11;row<=11;row++)
                for(int col=-11;col<=11;col++)
                {
                    var offset=new Vector2((col+((row&1)*.5f))*pitch,row*pitch*.8660254f);
                    if(offset.sqrMagnitude>.057f*.057f)continue;
                    var cell=center+new Vector3(offset.x,offset.y,-.0026f);
                    for(int side=0;side<6;side++)
                    {
                        float a=(side+.5f)*Mathf.PI/3;
                        float b=a+Mathf.PI/3;
                        var outerA=AtAngle(a,pitch/Mathf.Sqrt(3));
                        var outerB=AtAngle(b,pitch/Mathf.Sqrt(3));
                        var outerMiddle=(outerA+outerB)*.5f;
                        HoleSection(a,(a+b)*.5f,outerA,outerMiddle);
                        HoleSection((a+b)*.5f,b,outerMiddle,outerB);
                    }
                    void HoleSection(float a,float b,Vector3 outsideA,Vector3 outsideB)
                    {
                        var insideA=AtAngle(a,.00225f)+Vector3.forward*.00045f;
                        var insideB=AtAngle(b,.00225f)+Vector3.forward*.00045f;
                        grille.Quad(cell+outsideA,cell+outsideB,cell+insideB,cell+insideA,Vector3.back);
                        var wall=Vector3.forward*.0017f;
                        grille.Quad(cell+insideA,cell+insideB,cell+insideB+wall,cell+insideA+wall,-insideA);
                    }
                }
                // The acoustic cloth sits behind the real perforations instead of painting dots on the grille.
                Add(grille.Mesh(),trim,Vector3.zero,Quaternion.identity);
            }

            private static Vector3 AtAngle(float radians,float radius)=>new Vector3(Mathf.Cos(radians)*radius,Mathf.Sin(radians)*radius,0);

            private void BuildControls()
            {
                Box(black,Front(.065f,.099f,-.1125f),new Vector3(.116f,.041f,.009f));
                Box(screen,Front(.065f,.099f,-.1167f),new Vector3(.104f,.0315f,.0025f));
                Label("LCD mode","CD",Front(.027f,.108f,-.1182f),Quaternion.identity,.007f,new Color(.10f,.065f,.032f));
                Box(segments,Front(.070f,.098f,-.1183f),new Vector3(.0017f,.013f,.0005f),Quaternion.Euler(0,0,-20));
                DisplayDigit("bc",.085f);
                DisplayDigit("abcdef",.105f);

                foreach(float x in new[]{.014f,.057f})
                {
                    Box(black,Front(x,.045f,-.112f),new Vector3(.039f,.030f,.009f));
                    Box(shell,Front(x,.045f,-.117f),new Vector3(.033f,.025f,.008f));
                }
                PlaySymbol(.007f,.045f,.0085f);
                foreach(float x in new[]{.0142f,.0180f})
                    Box(ink,Front(x,.045f,-.1213f),new Vector3(.0018f,.009f,.00045f));
                PlaySymbol(.050f,.045f,.0074f);
                PlaySymbol(.057f,.045f,.0074f);
                Box(ink,Front(.0635f,.045f,-.1213f),new Vector3(.0018f,.009f,.00045f));

                var knob=Front(.111f,.047f,-.110f);
                Disc(black,knob,Vector3.back,.023f,.004f,56);
                Revolve(shell,knob+Vector3.back*.004f,Vector3.back,96,new[]{
                    new Vector2(0,0),new Vector2(.0195f,0),new Vector2(.021f,.003f),
                    new Vector2(.021f,.0115f),new Vector2(.0187f,.0142f),new Vector2(0,.0142f)
                },true);
                for(int i=0;i<9;i++)
                {
                    float angle=(-207f+31f*i)*Mathf.Deg2Rad;
                    var tick=knob+AtAngle(angle,.026f)+Vector3.back*.001f;
                    Box(ink,tick,new Vector3(.0024f,.0008f,.00045f),Quaternion.Euler(0,0,angle*Mathf.Rad2Deg));
                }
                Label("Volume label","VOL",Front(.111f,.076f,-.1102f),Quaternion.identity,.0042f,new Color(.58f,.55f,.48f));
                Label("Compact disc marking","COMPACT DISC",Front(.044f,.127f,-.1105f),Quaternion.identity,.0047f,new Color(.51f,.46f,.39f));
            }

            private void DisplayDigit(string pattern,float x)
            {
                const float y=.097f,z=-.11845f;
                foreach(char segment in pattern)
                {
                    bool horizontal=segment=='a'||segment=='d'||segment=='g';
                    float height=segment=='a'?.009f:segment=='d'?-.009f:segment=='g'?0:segment=='b'||segment=='f'?.0047f:-.0047f;
                    float dx=segment=='b'||segment=='c'?.0043f:segment=='e'||segment=='f'?-.0043f:0;
                    Box(segments,Front(x+dx,y+height,z),horizontal?new Vector3(.0074f,.0015f,.0005f):new Vector3(.0015f,.0078f,.0005f));
                }
            }

            private void PlaySymbol(float x,float y,float size)
            {
                var mesh=new MeshData();
                mesh.Triangle(Front(x-size*.5f,y-size*.6f,-.1215f),Front(x-size*.5f,y+size*.6f,-.1215f),Front(x+size*.5f,y,-.1215f),Vector3.back);
                Add(mesh.Mesh(),ink,Vector3.zero,Quaternion.identity);
            }

            private void BuildRear()
            {
                for(int i=0;i<13;i++)
                    Box(black,new Vector3(-.093f+i*.0118f,.106f,.1088f),new Vector3(.0065f,.026f,.0014f));
                foreach(float x in new[]{-.115f,.114f})
                foreach(float y in new[]{.040f,.112f})
                {
                    var position=new Vector3(x,y,.1085f);
                    Disc(black,position,Vector3.forward,.0042f,.0013f,16);
                    Disc(steel,position+Vector3.forward*.001f,Vector3.forward,.0034f,.0009f,16);
                    Box(black,position+Vector3.forward*.0019f,new Vector3(.0047f,.0007f,.0004f),Quaternion.Euler(0,0,x<0?29f:-16f));
                }
                var exit=new Vector3(.108f,.041f,.1084f);
                Disc(black,exit,Vector3.forward,.0063f,.010f,28);
                for(int i=0;i<4;i++)
                    Disc(trim,exit+Vector3.forward*(.006f+i*.002f),Vector3.forward,.0048f-i*.00035f,.0015f,20);

                var wire=new List<Vector3>();
                var cableStart=exit+Vector3.forward*.012f;
                Vector3 DeskPoint(float x,float height,float z)
                    =>Quaternion.Inverse(root.localRotation)*(new Vector3(x,root.localPosition.y+height,z)-root.localPosition);
                // Follow the space between the console and the folder before turning behind the folder.
                var edgeOfFolder=DeskPoint(1.393f,.003f,.888f);
                Curve(wire,cableStart,cableStart+Vector3.forward*.034f,DeskPoint(1.393f,.003f,.80f),edgeOfFolder);
                var loop=DeskPoint(1.60f,.003f,1.18f);
                Curve(wire,edgeOfFolder,DeskPoint(1.393f,.003f,1.04f),DeskPoint(1.53f,.003f,1.12f),loop);
                var finish=DeskPoint(1.99f,.003f,1.929f);
                Curve(wire,loop,DeskPoint(1.74f,.003f,1.30f),DeskPoint(2.02f,.003f,1.62f),finish);
                Curve(wire,finish,DeskPoint(1.987f,.003f,1.99f),DeskPoint(1.968f,-.085f,1.99f),DeskPoint(1.965f,-.17f,1.99f));
                Add(Cable(wire),black,Vector3.zero,Quaternion.identity);
            }

            private void BuildJewelCase()
            {
                var position=new Vector3(.079f,.002f,-.239f);
                var rotation=Quaternion.Euler(0,-23f,0);
                void Layer(Material material,Vector3 offset,Vector3 size)
                    =>Box(material,position+rotation*offset,size,rotation);
                Layer(black,new Vector3(0,.002f,0),new Vector3(.144f,.004f,.126f));
                Layer(paper,new Vector3(.006f,.005f,0),new Vector3(.126f,.0018f,.113f));
                Layer(clear,new Vector3(0,.0074f,0),new Vector3(.144f,.0016f,.124f));
                foreach(float x in new[]{-.071f,.071f})
                    Layer(clear,new Vector3(x,.0044f,0),new Vector3(.003f,.008f,.126f));
                foreach(float z in new[]{-.061f,.061f})
                    Layer(clear,new Vector3(0,.0044f,z),new Vector3(.142f,.008f,.003f));
                for(int i=0;i<27;i++)
                    Layer(trim,new Vector3(-.065f,.0068f,-.056f+i*.0043f),new Vector3(.009f,.0012f,.0018f));
                foreach(float x in new[]{-.051f,.055f})
                {
                    Layer(clear,new Vector3(x,.0073f,-.057f),new Vector3(.012f,.002f,.009f));
                    Layer(black,new Vector3(x,.003f,.063f),new Vector3(.016f,.004f,.004f));
                }
                Label("CD insert title","Для ночной\nсмены",position+rotation*new Vector3(.010f,.0062f,.011f),
                    rotation*Quaternion.Euler(90,0,-5),.012f,new Color(.16f,.13f,.12f),FontStyle.Italic);
                Label("CD insert date","СЕВЕР-7  /  2001",position+rotation*new Vector3(.009f,.0062f,-.038f),
                    rotation*Quaternion.Euler(90,0,0),.0056f,new Color(.25f,.20f,.16f));
            }

            private void Label(string name,string text,Vector3 point,Quaternion rotation,float metres,Color color,FontStyle style=FontStyle.Normal)
            {
                var label=new GameObject(name).AddComponent<TextMesh>();
                label.transform.SetParent(root,false);
                label.transform.localPosition=point;
                label.transform.localRotation=rotation;
                label.font=font;
                label.GetComponent<MeshRenderer>().sharedMaterial=font.material;
                label.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
                label.color=color;label.fontStyle=style;label.fontSize=96;label.characterSize=metres*.25f*(64f/96f);
            }

            private void Disc(Material material,Vector3 position,Vector3 axis,float radius,float height,int count)
                =>Revolve(material,position,axis,count,new[]{Vector2.zero,new Vector2(radius,0),new Vector2(radius,height),new Vector2(0,height)});

            private void Revolve(Material material,Vector3 center,Vector3 axis,int count,Vector2[] profile,bool grip=false)
            {
                var mesh=new MeshData();
                for(int ring=1;ring<profile.Length;ring++)
                for(int side=0;side<count;side++)
                {
                    var a=profile[ring-1];
                    var b=profile[ring];
                    var radial=new Vector3(Mathf.Cos((side+.5f)*2*Mathf.PI/count),0,Mathf.Sin((side+.5f)*2*Mathf.PI/count));
                    var outward=(radial*(b.y-a.y)+Vector3.down*(b.x-a.x)).normalized;
                    mesh.Quad(Point(ring-1,side),Point(ring-1,side+1),Point(ring,side+1),Point(ring,side),outward);
                }
                Add(mesh.Mesh(),material,center,Quaternion.FromToRotation(Vector3.up,axis));
                Vector3 Point(int ring,int side)
                {
                    float angle=side*2*Mathf.PI/count;
                    var point=profile[ring];
                    float radius=point.x+(grip&&(ring==2||ring==3)&&side%2==0?.0007f:0);
                    return new Vector3(radius*Mathf.Cos(angle),point.y,radius*Mathf.Sin(angle));
                }
            }

            private static void Curve(List<Vector3> points,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                const int count=16;
                for(int i=points.Count==0?0:1;i<=count;i++)
                {
                    float t=i/(float)count,s=1-t;
                    points.Add(a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t));
                }
            }

            private static Mesh Cable(IReadOnlyList<Vector3> path)
            {
                const int sides=10;
                const float radius=.0028f;
                var mesh=new MeshData();
                for(int i=1;i<path.Count;i++)
                for(int j=0;j<sides;j++)
                {
                    var a=Point(i-1,j);var b=Point(i-1,j+1);var c=Point(i,j+1);var d=Point(i,j);
                    mesh.Quad(a,b,c,d,((a+b)*.5f-path[i-1]).normalized);
                }
                return mesh.Mesh();
                Vector3 Point(int i,int side)
                {
                    var tangent=(path[Math.Min(i+1,path.Count-1)]-path[Math.Max(i-1,0)]).normalized;
                    var flat=Vector3.Cross(tangent,Vector3.up).normalized;
                    var vertical=Vector3.Cross(flat,tangent);
                    float angle=side*Mathf.PI*2/sides;
                    return path[i]+radius*(flat*Mathf.Cos(angle)+vertical*Mathf.Sin(angle));
                }
            }

            private void BakeRenderers()
            {
                foreach(var pair in groups)
                {
                    int vertices=pair.Value.Sum(instance=>instance.mesh.vertexCount);
                    var mesh=new Mesh{name=pair.Key.name,indexFormat=vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                    mesh.CombineMeshes(pair.Value.ToArray());
                    MeshUtility.SetMeshCompression(mesh,ModelImporterMeshCompression.Medium);
                    assets.Add(mesh);
                    var part=new GameObject(mesh.name);
                    part.transform.SetParent(root,false);
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=part.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=pair.Key;
                    if(pair.Key==clear)renderer.shadowCastingMode=ShadowCastingMode.Off;
                    foreach(var instance in pair.Value)Object.DestroyImmediate(instance.mesh);
                }
            }
        }

        private sealed class MeshData
        {
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<int> triangles=new List<int>();

            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward)
            {
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.sqrMagnitude<1e-19f||Vector3.Cross(c-a,d-a).sqrMagnitude<1e-19f)
                {Triangle(a,b,c,outward);Triangle(a,c,d,outward);return;}
                int start=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                if(Vector3.Dot(cross,outward)>0)
                {
                    triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                    triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
                }
                else
                {
                    triangles.Add(start);triangles.Add(start+2);triangles.Add(start+1);
                    triangles.Add(start);triangles.Add(start+3);triangles.Add(start+2);
                }
            }

            public void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 outward)
            {
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.sqrMagnitude<1e-19f)return;
                int start=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                triangles.Add(start);
                bool front=Vector3.Dot(cross,outward)>0;
                triangles.Add(start+(front?1:2));triangles.Add(start+(front?2:1));
            }

            public Mesh Mesh()
            {
                var mesh=new Mesh {indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

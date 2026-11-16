using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Authored desk upgrade, shared by existing scenes and the fallback builder.</summary>
    public static class DeskDrawers
    {
        public static void Prepare(Transform room,List<Object> owned)
        {
            var desk=room.Find("Desk");var previous=desk.Find("Inspectable pedestals");
            if(previous!=null&&previous.Find("Drawer layout v4")!=null)
            {
                if(previous.Find("Protocol reminder flat face v1")!=null){PreparePrintedLabels(previous,owned);PrepareConcealedContents(previous,owned);return;}
                // Upgrade the source mesh and rebuild its authored drawer material clusters.
                foreach(var filter in previous.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(filter.name!="Protocol reminder")continue;
                    var mesh=BeveledBox.Create(new Vector3(.236f,.001f,.235f));mesh.name="Flat protocol reminder";owned.Add(mesh);
                    filter.sharedMesh=mesh;filter.transform.localPosition=new Vector3(0,.003f,0);
                    var drawer=filter.GetComponentInParent<StationDrawer>();
                    if(drawer!=null)
                    {
                        var oldGroups=new List<GameObject>();
                        foreach(Transform child in drawer.transform)if(child.name.StartsWith(drawer.name+" material group ",System.StringComparison.Ordinal))oldGroups.Add(child.gameObject);
                        foreach(var group in oldGroups){group.SetActive(false);if(Application.isPlaying)Object.Destroy(group);else Object.DestroyImmediate(group);}
                        new Builder(previous,owned).Combine(drawer.transform);
                    }
                    break;
                }
                new GameObject("Protocol reminder flat face v1").transform.SetParent(previous,false);
                PreparePrintedLabels(previous,owned);
                PrepareConcealedContents(previous,owned);
                return;
            }
            Material paint=null,front=null,brass=null;
            var obsolete=new List<GameObject>();
            foreach(Transform child in desk)
            {
                if(child.name=="Steel pedestal")paint=child.GetComponent<Renderer>().sharedMaterial;
                else if(child.name=="Drawer front")front=child.GetComponent<Renderer>().sharedMaterial;
                else if(child.name=="Drawer handle")brass=child.GetComponent<Renderer>().sharedMaterial;
                else continue;
                obsolete.Add(child.gameObject);
            }
            if(previous!=null)
            {
                paint=previous.Find("Left pedestal shell/Carcass side").GetComponent<Renderer>().sharedMaterial;
                front=previous.Find("Working drawer/Sliding drawer front").GetComponent<Renderer>().sharedMaterial;
                brass=previous.Find("Working drawer/Sliding drawer handle").GetComponent<Renderer>().sharedMaterial;
                obsolete.Add(previous.gameObject);
            }
            if(paint==null||front==null||brass==null)throw new System.InvalidOperationException("Original pedestal materials missing");
            foreach(var go in obsolete){go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}
            var root=new GameObject("Inspectable pedestals").transform;root.SetParent(desk,false);
            new GameObject("Drawer layout v4").transform.SetParent(root,false);
            var b=new Builder(root,owned);
            var felt=b.Material("Drawer felt",new Color(.13f,.16f,.145f));
            var paper=b.Material("Drawer document stock",new Color(.94f,.90f,.78f));
            var envelope=b.Material("Drawer manila envelope",new Color(.69f,.52f,.30f));
            var red=b.Material("Drawer red security seal",new Color(.31f,.066f,.047f));
            var rubber=b.Material("Drawer dark rubber",new Color(.025f,.033f,.032f));
            var ivory=b.Material("Drawer ceramic ivory",new Color(.85f,.86f,.77f));
            var wornSteel=b.Material("Drawer exposed steel",new Color(.32f,.33f,.30f),.65f);
            var amber=b.Material("Drawer sample amber",new Color(.26f,.13f,.055f),.18f);
            for(int side=0;side<2;side++)
            {
                float x=side==0?-1.8f:1.8f;
                var shell=b.Group(side==0?"Left pedestal shell":"Right pedestal shell",root);
                foreach(float sign in new[]{-1f,1f})b.Box("Carcass side",new Vector3(x+sign*.3125f,.5025f,1.13f),new Vector3(.025f,.925f,1.35f),paint,shell,true);
                b.Box("Carcass back",new Vector3(x,.5025f,1.7925f),new Vector3(.60f,.925f,.025f),paint,shell,true);
                b.Box("Carcass base",new Vector3(x,.0525f,1.13f),new Vector3(.60f,.025f,1.35f),paint,shell,true);
                b.Box("Pedestal top fascia",new Vector3(x,.915f,.463f),new Vector3(.60f,.10f,.024f),paint,shell,true);
                b.Box("Carcass top",new Vector3(x,.9525f,1.13f),new Vector3(.60f,.025f,1.35f),paint,shell,true);
                b.Box("Drawer lower shelf",new Vector3(x,.622f,.82f),new Vector3(.60f,.018f,.73f),paint,shell);
                for(int row=0;row<2;row++)
                {
                    b.Box("Locked archive front",new Vector3(x,.25f+row*.25f,.44f),new Vector3(.59f,.22f,.035f),front,shell,true);
                    b.Box("Locked archive handle",new Vector3(x,.28f+row*.25f,.40f),new Vector3(.18f,.026f,.05f),brass,shell);
                }
                float lockX=x+(side==0?-.235f:.235f);
                b.Box("Archive locking bar",new Vector3(lockX,.375f,.408f),new Vector3(.029f,.47f,.022f),paint,shell);
                b.Cylinder("Archive key barrel",new Vector3(lockX,.39f,.391f),.020f,.006f,brass,shell,Quaternion.Euler(90,0,0));
                b.Box("Key slot",new Vector3(lockX,.39f,.386f),new Vector3(.003f,.012f,.002f),rubber,shell);
                foreach(float sign in new[]{-1f,1f})b.Box("Fixed runner",new Vector3(x+sign*.291f,.708f,.76f),new Vector3(.014f,.042f,.60f),wornSteel,shell);
                var drawer=b.Group(side==0?"Working drawer":"Service drawer",root);drawer.localPosition=new Vector3(x,.75f,.44f);
                drawer.gameObject.AddComponent<DynamicRoomGeometry>();
                var slide=drawer.gameObject.AddComponent<StationDrawer>();slide.focusId=side==0?"drawer-left":"drawer-right";slide.closedPosition=drawer.localPosition;slide.enabled=false;
                var interact=drawer.gameObject.AddComponent<StationInteractable>();interact.action=RoomAction.ToggleDrawer;
                interact.displayName=side==0?"Рабочий ящик · ЗИП":"Служебный ящик · Север-7";interact.prompt="Нажмите, чтобы открыть и осмотреть";
                b.Box("Sliding drawer front",Vector3.zero,new Vector3(.59f,.22f,.035f),front,drawer,true);
                b.Box("Sliding drawer handle",new Vector3(0,.03f,-.04f),new Vector3(.18f,.026f,.05f),brass,drawer,true);
                b.Box("Drawer bottom",new Vector3(0,-.092f,.318f),new Vector3(.56f,.016f,.60f),paint,drawer,true);
                b.Box("Felt lining",new Vector3(0,-.082f,.318f),new Vector3(.527f,.004f,.565f),felt,drawer);
                foreach(float sign in new[]{-1f,1f})
                {
                    b.Box("Drawer side",new Vector3(sign*.274f,-.012f,.318f),new Vector3(.016f,.176f,.60f),paint,drawer);
                    b.Box("Sliding runner",new Vector3(sign*.283f,-.045f,.318f),new Vector3(.008f,.026f,.58f),wornSteel,drawer);
                }
                b.Box("Drawer back",new Vector3(0,-.012f,.610f),new Vector3(.56f,.176f,.016f),paint,drawer);
                var plate=b.Group("Worn drawer label",drawer);plate.localPosition=new Vector3(-.183f,-.038f,-.019f);plate.localRotation=Quaternion.Euler(0,0,side==0?-1.8f:1.2f);
                b.Box("Drawer front label",Vector3.zero,new Vector3(.135f,.036f,.003f),ivory,plate);
                b.FrontText(side==0?"ЗИП / 01":"СЛУЖ. / 02",new Vector3(0,0,-.003f),.009f,plate);
                b.FrontWear(drawer,wornSteel,side);
                if(side==0)WorkingContents(b,drawer,brass,rubber,ivory,paper,envelope);
                else ServiceContents(b,drawer,brass,rubber,ivory,paper,envelope,red,amber);
                b.Combine(drawer);
                // Half-travel intermediate stages bridge the fixed and inner rails at full extension.
                var runners=b.Group("Telescoping runners",root);runners.localPosition=new Vector3(x,.75f,.44f);
                runners.gameObject.AddComponent<DynamicRoomGeometry>();
                slide.intermediateRunners=runners;
                foreach(float sign in new[]{-1f,1f})
                {
                    b.Box("Intermediate runner web",new Vector3(sign*.287f,-.045f,.318f),new Vector3(.006f,.034f,.60f),wornSteel,runners);
                    foreach(float lip in new[]{-.017f,.017f})
                        b.Box("Runner return lip",new Vector3(sign*.287f,-.045f+lip,.318f),new Vector3(.016f,.004f,.60f),wornSteel,runners);
                    b.Box("Runner end stop",new Vector3(sign*.287f,-.045f,.036f),new Vector3(.018f,.028f,.012f),rubber,runners);
                }
                b.Combine(runners);
            }
            PreparePrintedLabels(root,owned);
            new GameObject("Concealed drawer batches v1").transform.SetParent(root,false);
        }

        private static void PreparePrintedLabels(Transform root,List<Object> owned)
        {
            // A curled corner tilted the entire low-poly face through its printed text.
            if(root.Find("Envelope print face v1")==null)
            {
                var drawer=root.Find("Service drawer");
                if(drawer!=null)
                {
                    foreach(var filter in drawer.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if(filter.name!="Creased envelope flap")continue;
                        var mesh=BeveledBox.Create(new Vector3(.231f,.003f,.075f));mesh.name="Flat envelope printing face";owned.Add(mesh);filter.sharedMesh=mesh;
                    }
                    foreach(var filter in drawer.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if(!filter.name.StartsWith(drawer.name+" material group ",System.StringComparison.Ordinal))continue;
                        filter.gameObject.SetActive(false);
                        if(Application.isPlaying)Object.Destroy(filter.gameObject);else Object.DestroyImmediate(filter.gameObject);
                    }
                    new Builder(root,owned).Combine(drawer);
                }
                new GameObject("Envelope print face v1").transform.SetParent(root,false);
            }
            // Upgrade retained authored drawers as well as newly generated ones.
            foreach(var label in root.GetComponentsInChildren<TextMesh>(true))
            {
                var value=label.text;
                if(value=="2 A")
                {
                    label.gameObject.SetActive(false);
                    if(Application.isPlaying)Object.Destroy(label.gameObject);else Object.DestroyImmediate(label.gameObject);
                    continue;
                }
                Vector2 maximum;
                if(value=="СЕВЕР-7 / ДЕЖУРНОМУ\n\nПРИ ПОТЕРЕ СВЯЗИ\nВСКРЫТЬ ПО РЕГЛАМЕНТУ")
                {
                    label.transform.localPosition=new Vector3(-.242f,-.0639f,.321f);
                    maximum=new Vector2(.213f,.061f);
                }
                else if(value=="ПАМЯТКА ДЕЖУРНОМУ\n\nПозывной — не\nподтверждение личности.\n\nКонтрольный ответ\nзаписать дословно.")maximum=new Vector2(.216f,.207f);
                else if(value=="СЕВЕР-7\nЖУРНАЛ СМЕНЫ")maximum=new Vector2(.230f,.060f);
                else if(value=="СЕВЕР-7\nДОПУСК / 02")maximum=new Vector2(.202f,.052f);
                else if(value=="ОБРАЗЕЦ 07\nНЕ ВСКРЫВАТЬ")maximum=new Vector2(.205f,.075f);
                else if(value=="РЕЗЕРВ / 3 ШТ.")maximum=new Vector2(.200f,.018f);
                else if(value=="+")maximum=new Vector2(.012f,.012f);
                else maximum=new Vector2(.123f,.026f);
                LocalizedWorldLabel.Fit(label,maximum);
            }
        }

        private static void PrepareConcealedContents(Transform root,List<Object> owned)
        {
            if(root.Find("Concealed drawer batches v1")!=null)return;
            // Existing scenes contain material batches mixing the drawer front and its contents.
            // Rebuild only those batches from the retained source meshes, without rebuilding the scene.
            foreach(var drawer in root.GetComponentsInChildren<StationDrawer>(true))
            {
                foreach(var filter in drawer.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(!filter.name.StartsWith(drawer.name+" material group ",System.StringComparison.Ordinal))continue;
                    filter.gameObject.SetActive(false);
                    if(Application.isPlaying)Object.Destroy(filter.gameObject);else Object.DestroyImmediate(filter.gameObject);
                }
                new Builder(root,owned).Combine(drawer.transform);
            }
            new GameObject("Concealed drawer batches v1").transform.SetParent(root,false);
        }

        private static void WorkingContents(Builder b,Transform drawer,Material brass,Material rubber,Material ivory,Material paper,Material envelope)
        {
            var contents=b.Group("Working supplies",drawer);
            b.Box("Battery tray",new Vector3(-.125f,-.068f,.18f),new Vector3(.22f,.024f,.23f),ivory,contents);
            for(int i=0;i<3;i++)
            {
                float x=-.19f+i*.065f;
                b.Cylinder("Spare receiver cell",new Vector3(x,-.040f,.18f),.032f,.125f,rubber,contents,Quaternion.Euler(90,0,0));
                b.Cylinder("Cell positive cap",new Vector3(x,-.040f,.113f),.029f,.010f,brass,contents,Quaternion.Euler(90,0,0));
                b.Cylinder("Cell negative cap",new Vector3(x,-.040f,.243f),.029f,.007f,brass,contents,Quaternion.Euler(90,0,0));
                b.TopText("+",new Vector3(x-.005f,-.023f,.20f),.011f,contents);
            }
            b.TopText("РЕЗЕРВ / 3 ШТ.",new Vector3(-.225f,-.055f,.078f),.007f,contents);
            b.Ring("Electrical tape",new Vector3(.135f,-.080f,.145f),.062f,.036f,.032f,rubber,contents);
            b.Ring("Tape cardboard core",new Vector3(.135f,-.080f,.145f),.036f,.032f,.031f,envelope,contents);
            for(int i=0;i<2;i++)
            {
                float x=.083f+i*.088f;
                var fuse=b.Group("Loose fuse "+i,contents);fuse.localPosition=new Vector3(x,0,.318f);fuse.localRotation=Quaternion.Euler(0,i==0?-7:4,0);
                b.Cylinder("Ceramic fuse",new Vector3(0,-.0695f,0),.019f,.09f,ivory,fuse,Quaternion.Euler(90,0,0));
                foreach(float end in new[]{-.044f,.044f})b.Cylinder("Fuse end cap",new Vector3(0,-.0695f,end),.021f,.015f,brass,fuse,Quaternion.Euler(90,0,0));
            }
            Transform topSheet=null;
            for(int i=0;i<3;i++)
            {
                var sheet=b.Group("Used shift form "+i,contents);sheet.localPosition=new Vector3(-.115f+i*.003f,-.079f+i*.0021f,.448f+i*.002f);sheet.localRotation=Quaternion.Euler(0,new[]{1.6f,-2.1f,.8f}[i],0);
                if(i==2)b.CurledPaper("Dog-eared shift form",Vector3.zero,new Vector3(.265f,.002f,.19f),paper,sheet);
                else b.Box("Shift form",Vector3.zero,new Vector3(.265f,.002f,.19f),paper,sheet);
                topSheet=sheet;
            }
            b.TopText("СЕВЕР-7\nЖУРНАЛ СМЕНЫ",new Vector3(-.115f,.003f,.067f),.010f,topSheet);
            for(int i=0;i<3;i++)b.Box("Form ruled line",new Vector3(-.005f,.0028f,-.013f-i*.025f),new Vector3(.20f,.0005f,.001f),rubber,topSheet);
            for(int i=0;i<2;i++)
            {
                float x=.13f+i*.048f;
                var pencil=b.Group("Loose spare pencil "+i,contents);pencil.localPosition=new Vector3(x,0,.475f+i*.008f);pencil.localRotation=Quaternion.Euler(0,i==0?-6:3,0);
                b.Cylinder("Spare pencil",new Vector3(0,-.074f,0),.012f,.19f,brass,pencil,Quaternion.Euler(90,0,0));
                b.Cone("Pencil exposed wood",new Vector3(0,-.074f,-.106f),.006f,.021f,envelope,pencil);
                b.Cone("Pencil graphite point",new Vector3(0,-.074f,-.109f),.0018f,.009f,rubber,pencil);
            }
        }
        private static void ServiceContents(Builder b,Transform drawer,Material brass,Material rubber,Material ivory,Material paper,Material envelope,Material red,Material amber)
        {
            var contents=b.Group("Station service materials",drawer);
            b.Box("Sealed radio procedure envelope",new Vector3(-.135f,-.074f,.205f),new Vector3(.245f,.012f,.285f),envelope,contents);
            b.Box("Creased envelope flap",new Vector3(-.135f,-.0665f,.292f),new Vector3(.231f,.003f,.075f),paper,contents);
            b.TopText("СЕВЕР-7 / ДЕЖУРНОМУ\n\nПРИ ПОТЕРЕ СВЯЗИ\nВСКРЫТЬ ПО РЕГЛАМЕНТУ",new Vector3(-.242f,-.064f,.277f),.0078f,contents);
            b.Cylinder("Envelope wax seal",new Vector3(-.135f,-.0645f,.102f),.029f,.007f,red,contents,Quaternion.identity);
            var reminder=b.Group("Used protocol reminder",contents);reminder.localPosition=new Vector3(.139f,-.0765f,.181f);reminder.localRotation=Quaternion.Euler(0,-2.5f,0);
            // Keep the printed face planar: the former curled box sloped through half of each text line.
            b.Box("Protocol reminder",new Vector3(0,.003f,0),new Vector3(.236f,.001f,.235f),paper,reminder);
            b.TopText("ПАМЯТКА ДЕЖУРНОМУ\n\nПозывной — не\nподтверждение личности.\n\nКонтрольный ответ\nзаписать дословно.",new Vector3(-.109f,.0047f,.097f),.0078f,reminder);
            b.Box("Clearance card",new Vector3(.139f,-.0775f,.383f),new Vector3(.224f,.005f,.115f),ivory,contents);
            b.Box("Clearance magnetic strip",new Vector3(.139f,-.0745f,.415f),new Vector3(.20f,.001f,.014f),rubber,contents);
            b.TopText("СЕВЕР-7\nДОПУСК / 02",new Vector3(.035f,-.0735f,.393f),.009f,contents);
            b.Box("Tamper evident specimen sleeve",new Vector3(-.135f,-.0645f,.473f),new Vector3(.23f,.031f,.17f),paper,contents);
            b.Box("Specimen security tape",new Vector3(-.135f,-.048f,.515f),new Vector3(.224f,.002f,.025f),red,contents);
            b.TopText("ОБРАЗЕЦ 07\nНЕ ВСКРЫВАТЬ",new Vector3(-.234f,-.0475f,.481f),.009f,contents);
            for(int i=0;i<3;i++)
            {
                float x=.061f+i*.073f;
                b.Cylinder("Sample vial",new Vector3(x,-.050f,.525f),.036f,.06f,amber,contents,Quaternion.identity);
                b.Cylinder("Vial screw cap",new Vector3(x,-.014f,.525f),.039f,.012f,rubber,contents,Quaternion.identity);
                b.Box("Vial sample label",new Vector3(x,-.042f,.505f),new Vector3(.027f,.025f,.002f),ivory,contents);
            }
        }

        private sealed class Builder
        {
            private readonly List<Object> owned;
            private readonly Dictionary<Vector3,Mesh> boxes=new Dictionary<Vector3,Mesh>();
            private readonly Font font=Resources.Load<Font>("Fonts/DejaVuSansMono");
            public Builder(Transform root,List<Object> assets){owned=assets;}
            public Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
            public Material Material(string name,Color color,float metallic=0)
            {
                var mat=new Material(Shader.Find("Signal/Surface")){name=name,color=color};mat.SetFloat("_Metallic",metallic);mat.SetFloat("_Glossiness",.18f);owned.Add(mat);return mat;
            }
            public void Box(string name,Vector3 position,Vector3 size,Material material,Transform parent,bool collider=false)
            {
                if(!boxes.TryGetValue(size,out var mesh)){mesh=BeveledBox.Create(size);mesh.name="Drawer box "+size.ToString("F4");boxes.Add(size,mesh);owned.Add(mesh);}
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
                if(collider)go.AddComponent<BoxCollider>().size=size;
            }
            public GameObject Cylinder(string name,Vector3 position,float diameter,float height,Material material,Transform parent,Quaternion rotation)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=rotation;go.transform.localScale=new Vector3(diameter,height*.5f,diameter);
                go.GetComponent<Renderer>().sharedMaterial=material;var collider=go.GetComponent<Collider>();if(Application.isPlaying)Object.Destroy(collider);else Object.DestroyImmediate(collider);return go;
            }
            public void CurledPaper(string name,Vector3 position,Vector3 size,Material material,Transform parent)
            {
                var mesh=BeveledBox.Create(size);mesh.name="Drawer "+name;
                var vertices=mesh.vertices;
                for(int i=0;i<vertices.Length;i++)
                {
                    float corner=Mathf.Max(0,vertices[i].x/size.x+vertices[i].z/size.z-.55f);
                    vertices[i].y+=corner*corner*.018f;
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            public void FrontWear(Transform drawer,Material material,int side)
            {
                var vertices=new List<Vector3>();var triangles=new List<int>();var random=new System.Random(271+side*113);
                foreach(var spot in new[]{new Vector2(-.268f,.099f),new Vector2(.24f,-.099f),new Vector2(-.22f,-.097f),new Vector2(.12f,.092f),new Vector2(.08f,.014f)})
                {
                    for(int mark=0;mark<3;mark++)
                    {
                        float x=spot.x+(float)random.NextDouble()*.021f,y=spot.y+((float)random.NextDouble()-.5f)*.004f;
                        float length=.006f+(float)random.NextDouble()*.018f,width=.0006f+(float)random.NextDouble()*.0014f;
                        int start=vertices.Count;
                        vertices.Add(new Vector3(x,y,-.0179f));vertices.Add(new Vector3(x+length*.47f,y+width,-.0179f));
                        vertices.Add(new Vector3(x+length,y+width*.35f,-.0179f));vertices.Add(new Vector3(x+length*.64f,y-width*.5f,-.0179f));
                        triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
                    }
                }
                var mesh=new Mesh{name=drawer.name+" edge scuffs"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
                var go=new GameObject("Worn front edges");go.transform.SetParent(drawer,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            public void Ring(string name,Vector3 position,float outer,float inner,float height,Material material,Transform parent)
            {
                var mesh=LatheMesh.Create(new[]{new Vector2(inner,0),new Vector2(outer,0),new Vector2(outer,height),new Vector2(inner,height),new Vector2(inner,0)},32);mesh.name="Drawer "+name;owned.Add(mesh);
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            public void Cone(string name,Vector3 point,float radius,float length,Material material,Transform parent)
            {
                var mesh=LatheMesh.Create(new[]{new Vector2(0,0),new Vector2(radius,length),new Vector2(0,length)},12);mesh.name="Drawer "+name;owned.Add(mesh);
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=point;go.transform.localRotation=Quaternion.Euler(90,0,0);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            public void TopText(string text,Vector3 position,float size,Transform parent){Text(text,position,size,parent,Quaternion.Euler(90,0,0),TextAnchor.UpperLeft);}
            public void FrontText(string text,Vector3 position,float size,Transform parent){Text(text,position,size,parent,Quaternion.identity,TextAnchor.MiddleCenter);}
            private void Text(string text,Vector3 position,float size,Transform parent,Quaternion rotation,TextAnchor anchor)
            {
                var go=new GameObject("Drawer label");go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=rotation;
                var label=go.AddComponent<TextMesh>();label.text=text;label.font=font;label.fontSize=64;label.characterSize=size*.25f;label.anchor=anchor;label.color=new Color(.003f,.004f,.003f);go.GetComponent<Renderer>().sharedMaterial=font.material;
            }
            public void Combine(Transform drawer)
            {
                var contents=drawer.Find("Working supplies");if(contents==null)contents=drawer.Find("Station service materials");
                var groups=new Dictionary<(Material material,Transform parent),List<MeshFilter>>();
                foreach(var filter in drawer.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null||filter.GetComponent<TextMesh>()!=null)continue;
                    // Contents must have their own batches so their parent can stop all drawing,
                    // including text and shadow passes, while the opaque drawer remains closed.
                    var parent=contents!=null&&filter.transform.IsChildOf(contents)?contents:drawer;
                    var key=(renderer.sharedMaterial,parent);
                    if(!groups.TryGetValue(key,out var list)){list=new List<MeshFilter>();groups.Add(key,list);}list.Add(filter);
                }
                int index=0;
                foreach(var pair in groups)
                {
                    if(pair.Value.Count<2){pair.Value[0].GetComponent<MeshRenderer>().enabled=true;continue;}
                    var instances=new CombineInstance[pair.Value.Count];
                    for(int i=0;i<instances.Length;i++)instances[i]=new CombineInstance{mesh=pair.Value[i].sharedMesh,transform=pair.Key.parent.worldToLocalMatrix*pair.Value[i].transform.localToWorldMatrix};
                    var merged=new Mesh{name=drawer.name+" material group "+index++};merged.CombineMeshes(instances,true,true);owned.Add(merged);
                    var go=new GameObject(merged.name);go.transform.SetParent(pair.Key.parent,false);go.AddComponent<MeshFilter>().sharedMesh=merged;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key.material;
                    foreach(var source in pair.Value)source.GetComponent<MeshRenderer>().enabled=false;
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Static environmental clues; no story state or per-frame work.</summary>
    public static class RestrictedRoomDetails
    {
        public static void Prepare(Transform room, List<Object> owned)
        {
            if (room.Find("Restricted records") != null) return;
            var b = new Builder(room, owned);
            var card = b.Material("Faded restricted folder", new Color(.65f,.54f,.35f));
            var paper = b.Material("Aged incident paper", new Color(.89f,.85f,.73f));
            var edge = b.Material("Exposed folder fibres", new Color(.47f,.43f,.30f));
            var board = b.Material("Incident board backing", new Color(.12f,.15f,.13f));
            var seal = b.Material("Faded security ink", new Color(.28f,.065f,.045f));
            var metal = b.Material("Tarnished document clips", new Color(.23f,.24f,.21f), .6f);
            Color ink = new Color(.012f,.016f,.014f), red = new Color(.32f,.035f,.022f);

            var folder = b.Group("Restricted folder", new Vector3(1.65f,1.11f,.66f), Quaternion.Euler(0,-11,0));
            var cover=new GameObject("Folded card cover");cover.transform.SetParent(folder,false);
            var coverMesh=FolderCoverMesh.Create();owned.Add(coverMesh);
            cover.AddComponent<MeshFilter>().sharedMesh=coverMesh;cover.AddComponent<MeshRenderer>().sharedMaterial=card;
            for(int i=0;i<3;i++)
                b.Box("Document leaf edge",folder,new Vector3(.003f-i*.001f,.0017f+i*.0008f,.001f+i*.001f),new Vector3(.378f,.0006f,.464f),paper);
            var face=b.Group("Folder cover print",Vector3.zero,Quaternion.Euler(90,0,0),folder);
            face.localPosition=new Vector3(0,.0063f,0);
            b.Text("Security classification","TOP SECRET",face,new Vector3(0,.162f,-.0003f),.027f,red);
            b.Box("Stamp top",face,new Vector3(0,.187f,0),new Vector3(.31f,.0017f,.0002f),seal);
            b.Box("Stamp bottom",face,new Vector3(0,.136f,0),new Vector3(.31f,.0017f,.0002f),seal);
            b.Text("Restricted area","ЗОНА К-17",face,new Vector3(0,.075f,-.0003f),.027f,ink);
            b.Text("Folder subtitle","ШИФРОВАННЫЕ ЗАПИСИ",face,new Vector3(0,.033f,-.0003f),.012f,ink);
            b.Text("Folder register","СЕВЕР-7 / ЭКЗ. 02\n\nДОСТУП ПО СПИСКУ\n\nНЕ ВЫНОСИТЬ С ПОСТА",face,new Vector3(0,-.067f,-.0003f),.0115f,ink);
            b.Hit(folder,new Vector3(0,.014f,0),new Vector3(.40f,.035f,.50f),RoomAction.FocusRestrictedFile,"TOP SECRET · зашифрованные записи");

            // Replace the former blank chart, retaining the wall and the rest of the authored room.
            var obsolete=new List<GameObject>();
            foreach(var renderer in room.GetComponentsInChildren<Renderer>())
                if(renderer.name=="Wall chart back"||renderer.name=="Wall chart paper"||renderer.name=="Chart grid")obsolete.Add(renderer.gameObject);
            foreach(var go in obsolete){go.SetActive(false);Object.Destroy(go);}
            var notice=b.Group("Incident board",new Vector3(3.39f,2.15f,-.3f),Quaternion.Euler(0,90,0));
            b.Box("Worn notice board",notice,Vector3.zero,new Vector3(1.48f,1.08f,.025f),board);
            var sheet=b.Group("Pinned incident notice",new Vector3(-.10f,.035f,-.018f),Quaternion.Euler(0,0,-2.3f),notice);
            b.Box("Yellowed report sheet",sheet,Vector3.zero,new Vector3(1.10f,.85f,.003f),paper);
            b.Text("Notice heading","СЕВЕР-7 / ВНУТРЕННИЙ КОНТРОЛЬ",sheet,new Vector3(0,.342f,-.002f),.026f,ink);
            b.Text("Incident heading","ЗОНА К-17",sheet,new Vector3(0,.249f,-.002f),.049f,ink);
            b.Text("Notice body","ЖУРНАЛ ПРОВЕРОК\n\nПРОВЕРКА 01       02:14\nПРОВЕРКА 02       02:14\nПРОВЕРКА 03       02:14",sheet,new Vector3(-.43f,.12f,-.002f),.028f,ink,TextAnchor.UpperLeft);
            b.Text("Incident stamp","КОПИЯ. ОРИГИНАЛ ИЗЪЯТ",sheet,new Vector3(0,-.265f,-.002f),.024f,red);
            var slip=b.Group("Operator correction",new Vector3(.16f,-.418f,-.025f),Quaternion.Euler(0,0,4.8f),notice);
            b.Box("Correction paper",slip,Vector3.zero,new Vector3(.96f,.15f,.003f),paper);
            b.Text("Correction note","Часы заменили. Время то же.",slip,new Vector3(0,0,-.002f),.028f,ink);
            foreach(var point in new[]{new Vector3(-.51f,.37f,-.004f),new Vector3(.50f,.36f,-.004f)})
                b.Box("Tarnished notice pin",sheet,point,new Vector3(.015f,.014f,.005f),metal);
            b.Box("Old pin hole",notice,new Vector3(.66f,.41f,-.014f),new Vector3(.007f,.008f,.002f),seal);
            b.Hit(notice,new Vector3(0,0,-.03f),new Vector3(1.48f,1.08f,.035f),RoomAction.FocusIncidentBoard,"Извещение внутреннего контроля");
            var plan=b.Group("Zone control plan",new Vector3(-3.39f,2.13f,-.32f),Quaternion.Euler(0,-90,0));
            b.Box("Perimeter plan frame",plan,Vector3.zero,new Vector3(1.24f,.94f,.025f),board);
            b.Box("Faded plan stock",plan,new Vector3(0,0,-.016f),new Vector3(1.15f,.85f,.003f),paper);
            b.Text("Plan title","К-17 / КОНТРОЛЬ ПЕРИМЕТРА",plan,new Vector3(0,.34f,-.019f),.029f,ink);
            b.Text("Plan footer","СХЕМА 04 · СЛУЖЕБНОЕ ПОЛЬЗОВАНИЕ",plan,new Vector3(0,-.34f,-.019f),.019f,ink);
            var survey=b.Material("Faded survey drafting",new Color(.39f,.42f,.37f));
            var perimeter=new[]{new Vector2(-.48f,-.13f),new Vector2(-.44f,.13f),new Vector2(-.26f,.245f),new Vector2(.05f,.21f),new Vector2(.27f,.23f),new Vector2(.46f,.10f),new Vector2(.49f,-.10f),new Vector2(.30f,-.23f),new Vector2(-.08f,-.19f),new Vector2(-.27f,-.23f),new Vector2(-.48f,-.13f)};
            // Terrain contours, exclusion boundary and access infrastructure are distinct layers.
            for(int row=0;row<5;row++)
            {
                float y=.21f-row*.083f;
                b.Path("Survey contour",plan,new[]{new Vector2(-.49f,y-.07f),new Vector2(-.37f,y-.025f),new Vector2(-.26f,y+.02f),new Vector2(-.12f,y+.045f),new Vector2(.05f,y+.012f),new Vector2(.20f,y+.018f),new Vector2(.36f,y-.035f),new Vector2(.49f,y-.015f)},.0011f,survey,-.021f,new Vector2(.33f,.08f),perimeter);
            }
            b.Path("Outer control boundary",plan,perimeter,.004f,board);
            b.Path("Inner exclusion boundary",plan,new[]{new Vector2(-.21f,-.05f),new Vector2(-.22f,.12f),new Vector2(-.10f,.17f),new Vector2(.13f,.13f),new Vector2(.22f,.035f),new Vector2(.12f,-.09f),new Vector2(-.09f,-.11f),new Vector2(-.21f,-.05f)},.004f,seal);
            for(int hatch=0;hatch<6;hatch++)
                b.Path("Restricted area hatching",plan,new[]{new Vector2(-.16f+hatch*.05f,-.055f),new Vector2(-.12f+hatch*.05f,.005f)},.0013f,seal);
            b.Path("Service corridor",plan,new[]{new Vector2(-.4723077f,-.08f),new Vector2(-.32f,-.08f),new Vector2(-.25f,-.14f),new Vector2(.20f,-.14f),new Vector2(.35f,-.05f),new Vector2(.43f,.03f)},.003f,board);
            b.Path("Northern service branch",plan,new[]{new Vector2(-.32f,-.08f),new Vector2(-.31f,.10f),new Vector2(-.23f,.19f)},.002f,board);
            foreach(var point in new[]{new Vector2(-.32f,-.08f),new Vector2(-.23f,.19f),new Vector2(.35f,-.05f)})
            {
                b.Box("Checkpoint field",plan,new Vector3(point.x,point.y,-.022f),new Vector3(.027f,.027f,.001f),paper);
                b.Path("Checkpoint symbol",plan,new[]{point+new Vector2(-.012f,-.012f),point+new Vector2(-.012f,.012f),point+new Vector2(.012f,.012f),point+new Vector2(.012f,-.012f),point+new Vector2(-.012f,-.012f)},.0025f,board,-.023f);
            }
            b.Text("Inner sector","К-17",plan,new Vector3(0,.075f,-.024f),.026f,ink);
            b.Text("Checkpoint 01","П-01",plan,new Vector3(-.37f,-.14f,-.024f),.012f,ink);
            b.Text("Checkpoint 02","П-02",plan,new Vector3(-.31f,.235f,-.024f),.012f,ink);
            b.Text("Checkpoint 03","П-03",plan,new Vector3(.39f,-.13f,-.024f),.012f,ink);
            b.Text("Plan legend","ГРАНИЦА / ПОСТ / ПРОХОД",plan,new Vector3(-.22f,-.275f,-.024f),.012f,ink);
            b.Text("Perimeter annotation","ПРОХОД ЗАКРЫТ",plan,new Vector3(.29f,-.275f,-.024f),.014f,red);
            b.Path("Hand crossed passage",plan,new[]{new Vector2(.285f,.035f),new Vector2(.375f,.12f)},.0065f,seal,-.024f);
            b.Path("Hand crossed passage",plan,new[]{new Vector2(.295f,.125f),new Vector2(.375f,.035f)},.005f,seal,-.024f);
            b.Path("North arrow",plan,new[]{new Vector2(.51f,.15f),new Vector2(.51f,.25f),new Vector2(.495f,.23f),new Vector2(.51f,.25f),new Vector2(.525f,.23f)},.002f,board);
            b.Text("North mark","С",plan,new Vector3(.51f,.28f,-.024f),.012f,ink);
            b.Box("Bent frame edge",plan,new Vector3(-.60f,-.27f,-.016f),new Vector3(.012f,.13f,.002f),edge);
            foreach(float x in new[]{-.58f,.58f})
                b.Box("Frame mounting screw",plan,new Vector3(x,.42f,-.017f),new Vector3(.013f,.013f,.004f),metal);
            b.Hit(plan,new Vector3(0,0,-.03f),new Vector3(1.24f,.94f,.035f),RoomAction.FocusZonePlan,"Схема контроля зоны К-17");

            // Give existing handles visible rosettes and real stems back to the door faces.
            var mounts=b.Group("Door handle mountings",Vector3.zero,Quaternion.identity);
            b.Box("Entrance handle backplate",mounts,new Vector3(-1.83f,1.07f,-3.253f),new Vector3(.24f,.075f,.014f),metal);
            foreach(float x in new[]{-1.905f,-1.755f})
                b.Box("Entrance handle stem",mounts,new Vector3(x,1.07f,-3.215f),new Vector3(.018f,.025f,.09f),metal);
            foreach(float x in new[]{2.81f,3.01f})
            {
                b.Box("Cabinet handle backplate",mounts,new Vector3(x,1.05f,2.229f),new Vector3(.052f,.21f,.008f),metal);
                foreach(float y in new[]{.98f,1.12f})
                    b.Box("Cabinet handle stem",mounts,new Vector3(x,y,2.218f),new Vector3(.028f,.016f,.030f),metal);
            }
            b.Combine();
        }

        private sealed class Builder
        {
            private readonly Transform root;
            private readonly List<Object> owned;
            private readonly Font font=Resources.Load<Font>("Fonts/DejaVuSansMono");
            public Builder(Transform room,List<Object> owned)
            {
                root=new GameObject("Restricted records").transform;root.SetParent(room,false);this.owned=owned;
            }
            public Transform Group(string name,Vector3 position,Quaternion rotation,Transform parent=null)
            {
                var t=new GameObject(name).transform;t.SetParent(parent==null?root:parent,false);t.localPosition=position;t.localRotation=rotation;return t;
            }
            public Material Material(string name,Color color,float metallic=0)
            {
                var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",.12f);m.SetFloat("_Metallic",metallic);owned.Add(m);return m;
            }
            public Transform Box(string name,Transform parent,Vector3 position,Vector3 size,Material material)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
                go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
                Object.Destroy(go.GetComponent<Collider>());return go.transform;
            }
            public void Path(string name,Transform parent,Vector2[] points,float width,Material material,float z=-.021f,Vector2? clear=null,Vector2[] boundary=null)
            {
                for(int i=1;i<points.Length;i++)
                {
                    var a=points[i-1];var b=points[i];var delta=b-a;
                    if(boundary!=null)
                    {
                        var cuts=new List<float>{0,1};
                        for(int edge=1;edge<boundary.Length;edge++)
                        {
                            var c=boundary[edge-1];var side=boundary[edge]-c;
                            float denominator=Cross(delta,side);
                            if(Mathf.Abs(denominator)<.0000001f)continue;
                            float t=Cross(c-a,side)/denominator,u=Cross(c-a,delta)/denominator;
                            if(t>0&&t<1&&u>=0&&u<=1)cuts.Add(t);
                        }
                        cuts.Sort();
                        for(int cut=1;cut<cuts.Count;cut++)
                        {
                            float start=cuts[cut-1],end=cuts[cut];
                            if(Inside(a+delta*((start+end)*.5f),boundary))
                                Path(name,parent,new[]{a+delta*start,a+delta*end},width,material,z,clear);
                        }
                        continue;
                    }
                    if(clear.HasValue)
                    {
                        var f=a-clear.Value;float aa=Vector2.Dot(delta,delta),bb=2*Vector2.Dot(f,delta),cc=Vector2.Dot(f,f)-.077f*.077f;
                        float disc=bb*bb-4*aa*cc;
                        if(aa>.0000001f&&disc>=0)
                        {
                            float t0=(-bb-Mathf.Sqrt(disc))/(2*aa),t1=(-bb+Mathf.Sqrt(disc))/(2*aa);
                            if(t1>0&&t0<1)
                            {
                                Segment(name,parent,a,a+delta*Mathf.Clamp01(t0),width,material,z);
                                Segment(name,parent,a+delta*Mathf.Clamp01(t1),b,width,material,z);continue;
                            }
                        }
                    }
                    Segment(name,parent,a,b,width,material,z);
                }
            }
            private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            private static bool Inside(Vector2 point,Vector2[] boundary)
            {
                bool inside=false;
                for(int i=1;i<boundary.Length;i++)
                {
                    var a=boundary[i-1];var b=boundary[i];
                    if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)
                        inside=!inside;
                }
                return inside;
            }
            private void Segment(string name,Transform parent,Vector2 a,Vector2 b,float width,Material material,float z)
            {
                var delta=b-a;if(delta.sqrMagnitude<.0000001f)return;
                var part=Box(name,parent,new Vector3((a.x+b.x)*.5f,(a.y+b.y)*.5f,z),new Vector3(delta.magnitude,width,.0005f),material);
                part.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
            public void Text(string name,string text,Transform parent,Vector3 position,float size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
                var t=go.AddComponent<TextMesh>();t.font=(name=="Incident heading"||name=="Restricted area"||name=="Security classification")?Resources.Load<Font>("Fonts/DejaVuSans"):font;t.fontSize=96;t.characterSize=size*.25f*(64f/96);t.anchor=anchor;t.alignment=anchor==TextAnchor.UpperLeft?TextAlignment.Left:TextAlignment.Center;t.text=text;t.color=color;if(name=="Incident heading"||name=="Restricted area"||name=="Security classification")t.fontStyle=FontStyle.Bold;
                go.GetComponent<Renderer>().sharedMaterial=t.font.material;
                Vector2 maximum;
                switch(name)
                {
                    case "Security classification": maximum=new Vector2(.31f,.047f);break;
                    case "Restricted area": maximum=new Vector2(.32f,.052f);break;
                    case "Folder subtitle": maximum=new Vector2(.31f,.027f);break;
                    case "Folder register": maximum=new Vector2(.31f,.155f);break;
                    case "Notice heading": maximum=new Vector2(.94f,.04f);break;
                    case "Incident heading": maximum=new Vector2(.85f,.065f);break;
                    case "Notice body": maximum=new Vector2(.87f,.33f);break;
                    case "Incident stamp": maximum=new Vector2(.88f,.035f);break;
                    case "Correction note": maximum=new Vector2(.86f,.08f);break;
                    case "Plan title": maximum=new Vector2(1.02f,.044f);break;
                    case "Plan footer": maximum=new Vector2(1.02f,.03f);break;
                    case "Inner sector": maximum=new Vector2(.25f,.07f);break;
                    default: maximum=new Vector2(.36f,.030f);break;
                }
                LocalizedWorldLabel.Fit(t,maximum);
            }
            public void Hit(Transform t,Vector3 center,Vector3 size,RoomAction action,string title)
            {
                var hit=t.gameObject.AddComponent<BoxCollider>();hit.center=center;hit.size=size;
                var i=t.gameObject.AddComponent<StationInteractable>();i.action=action;i.displayName=title;i.prompt="Нажмите, чтобы прочитать";
            }
            public void Combine()
            {
                var groups=new Dictionary<Material,List<MeshFilter>>();
                foreach(var f in root.GetComponentsInChildren<MeshFilter>())
                {
                    var r=f.GetComponent<MeshRenderer>();if(r==null)continue;
                    if(!groups.TryGetValue(r.sharedMaterial,out var list)){list=new List<MeshFilter>();groups.Add(r.sharedMaterial,list);}list.Add(f);
                }
                foreach(var pair in groups)
                {
                    var instances=new CombineInstance[pair.Value.Count];
                    for(int i=0;i<instances.Length;i++)instances[i]=new CombineInstance{mesh=pair.Value[i].sharedMesh,transform=root.worldToLocalMatrix*pair.Value[i].transform.localToWorldMatrix};
                    var mesh=new Mesh{name="Restricted records / "+pair.Key.name};mesh.CombineMeshes(instances);owned.Add(mesh);
                    var go=new GameObject(mesh.name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
                    foreach(var f in pair.Value)f.GetComponent<MeshRenderer>().enabled=false;
                }
            }
        }
    }
}

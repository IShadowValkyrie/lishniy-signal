using System.Collections.Generic;
using Signal.Core;
using Signal.Presentation;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Deterministic greybox / art foundation. Creates named objects that can be baked into a scene.</summary>
    public static class StationRoomFactory
    {
        private sealed class Builder
        {
            public Transform root;
            public List<Object> owned;
            public StationSettings settings;
            public Material metal, dark, wood, paper, green, brass, glass, warm, cool, rubber;
            public Font font;
            public System.Random random = new System.Random(410);

            public Material Mat(string name, Color color, float metallic=0, float smooth=.25f, float emission=0)
            {
                var shader=Shader.Find("Standard");
                var m=new Material(shader){name=name,color=color};
                m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",smooth);
                if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);}
                owned.Add(m);return m;
            }
            public Transform Group(string name,Transform parent=null)
            {
                var t=new GameObject(name).transform;t.SetParent(parent==null?root:parent,false);return t;
            }
            public GameObject Primitive(string name,PrimitiveType type,Vector3 position,Vector3 size,Material material,Transform parent, bool collider=true)
            {
                var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;
                go.GetComponent<Renderer>().sharedMaterial=material;
                if(!collider)Remove(go.GetComponent<Collider>());
                return go;
            }
            public GameObject Cube(string name,Vector3 p,Vector3 size,Material m,Transform parent,bool collider=true){return Primitive(name,PrimitiveType.Cube,p,size,m,parent,collider);}
            public GameObject Cylinder(string name,Vector3 p,Vector3 size,Material m,Transform parent,bool collider=false){return Primitive(name,PrimitiveType.Cylinder,p,size,m,parent,collider);}
            public void Rod(string name,Vector3 a,Vector3 c,float radius,Material m,Transform parent)
            {
                var go=Cylinder(name,(a+c)*.5f,new Vector3(radius,(c-a).magnitude*.5f,radius),m,parent);go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,c-a);
            }
            public GameObject Quad(string name,Vector3 p,Vector2 size,Material material,Transform parent)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=p;
                var mesh=new Mesh{name=name+" mesh"};float x=size.x*.5f,y=size.y*.5f;
                mesh.vertices=new[]{new Vector3(-x,-y,0),new Vector3(x,-y,0),new Vector3(x,y,0),new Vector3(-x,y,0)};
                mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
                mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
            }
            public void Text(string name,string text,Vector3 p,float size,Color color,Transform parent)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=p;
                var label=go.AddComponent<TextMesh>();label.font=font;label.text=text;label.fontSize=64;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=color;
                if(font!=null)go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            }
            public void Interactive(GameObject go,RoomAction action,string title,string prompt="Нажмите, чтобы осмотреть")
            {
                if(go.GetComponent<Collider>()==null)go.AddComponent<BoxCollider>();
                var i=go.AddComponent<StationInteractable>();i.action=action;i.displayName=title;i.prompt=prompt;
            }
            public Light Light(string name,Vector3 p,Color color,float intensity,float range,Transform parent,LightType type=LightType.Point)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=p;var light=go.AddComponent<Light>();light.type=type;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.Soft;return light;
            }
        }

        public static void Build(Transform root,StationSettings settings,List<Object> owned)
        {
            var b=new Builder{root=root,settings=settings,owned=owned,font=Resources.Load<Font>("Fonts/DejaVuSansMono")};
            b.metal=b.Mat("Painted steel",settings.metal,.45f,.3f);
            b.dark=b.Mat("Black enamel",new Color(.028f,.04f,.045f),.2f,.28f);
            b.wood=b.Mat("Walnut desk",settings.wood,0,.28f);
            b.paper=b.Mat("Paper",new Color(.63f,.61f,.46f),0,.05f);
            b.green=b.Mat("Instrument casing",new Color(.23f,.29f,.26f),.3f,.2f);
            b.brass=b.Mat("Brushed brass",new Color(.38f,.28f,.12f),.7f,.3f);
            b.rubber=b.Mat("Rubber",new Color(.025f,.028f,.027f),0,.05f);
            b.warm=b.Mat("Amber indicator",new Color(1,.48f,.11f),0,.1f,2);
            b.cool=b.Mat("Green indicator",new Color(.22f,.8f,.6f),0,.1f,1.5f);
            b.glass=b.Mat("Night glass",new Color(.025f,.06f,.09f),.7f,.85f);
            Architecture(b);Desk(b);Equipment(b);Props(b);Exterior(b);Weather(b);Lighting(b);CreateCamera(b);
        }

        private static void Architecture(Builder b)
        {
            var g=b.Group("Architecture");
            var floorMat=b.Mat("Floor boards",new Color(.19f,.16f,.12f),0,.18f);
            b.Cube("Subfloor",new Vector3(0,-.12f,0),new Vector3(7,.2f,7),b.dark,g);
            for(int i=0;i<20;i++)
            {
                var m=b.Mat("Board tone "+i,new Color(.15f+i%4*.013f,.13f+i%3*.012f,.10f),0,.14f);
                b.Cube("Floor board "+i,new Vector3(-3.33f+i*.35f,0,0),new Vector3(.34f,.08f,7),m,g);
            }
            var wall=b.Mat("Olive plaster",b.settings.wall,0,.05f);
            var lower=b.Mat("Wall lower boards",new Color(.10f,.14f,.13f),0,.15f);
            b.Cube("Left wall",new Vector3(-3.55f,1.75f,0),new Vector3(.15f,3.5f,7),wall,g);
            b.Cube("Right wall",new Vector3(3.55f,1.75f,0),new Vector3(.15f,3.5f,7),wall,g);
            b.Cube("Front wall",new Vector3(0,1.75f,-3.5f),new Vector3(7,3.5f,.15f),wall,g);
            b.Cube("Ceiling",new Vector3(0,3.55f,0),new Vector3(7.2f,.14f,7.2f),lower,g);
            b.Cube("Back lower wall",new Vector3(0,.83f,3.5f),new Vector3(7,1.66f,.15f),lower,g);
            b.Cube("Back lintel",new Vector3(0,3.34f,3.5f),new Vector3(7,.36f,.15f),wall,g);
            b.Cube("Back wall left",new Vector3(-2.95f,2.40f,3.5f),new Vector3(1.10f,1.5f,.15f),wall,g);
            b.Cube("Back wall right",new Vector3(2.95f,2.40f,3.5f),new Vector3(1.10f,1.5f,.15f),wall,g);
            foreach(float x in new[]{-3.45f,3.45f})
            {
                b.Cube("Wainscot",new Vector3(x,.58f,0),new Vector3(.08f,1.12f,6.9f),lower,g);
                b.Cube("Wood rail",new Vector3(x,1.16f,0),new Vector3(.12f,.06f,6.9f),b.wood,g);
            }
            for(int i=-2;i<=2;i++)b.Cube("Ceiling beam",new Vector3(i*1.5f,3.43f,0),new Vector3(.11f,.18f,7),b.wood,g);
            var window=b.Group("Window",g);
            foreach(float x in new[]{-2.4f,0f,2.4f})b.Cube("Window upright",new Vector3(x,2.4f,3.4f),new Vector3(.09f,1.62f,.15f),b.metal,window);
            foreach(float y in new[]{1.63f,3.17f})b.Cube("Window sill",new Vector3(0,y,3.4f),new Vector3(4.9f,.10f,.30f),b.wood,window);
            b.Cube("Window crossbar",new Vector3(0,2.4f,3.4f),new Vector3(4.8f,.045f,.08f),b.metal,window);
            // The opening is real geometry, not a painted room background.
            var door=b.Group("Entrance door",g);
            b.Cube("Door frame",new Vector3(-2.25f,1.32f,-3.38f),new Vector3(1.3f,2.64f,.10f),b.wood,door);
            b.Cube("Door leaf",new Vector3(-2.25f,1.28f,-3.30f),new Vector3(1.12f,2.48f,.08f),b.green,door);
            b.Cube("Door inset",new Vector3(-2.25f,1.35f,-3.24f),new Vector3(.88f,1.72f,.025f),lower,door);
            b.Cube("Door handle",new Vector3(-1.83f,1.07f,-3.16f),new Vector3(.19f,.04f,.07f),b.brass,door);
        }

        private static void Desk(Builder b)
        {
            var g=b.Group("Desk");
            for(int i=0;i<6;i++)b.Cube("Walnut top plank "+i,new Vector3(0,1.05f,.45f+i*.27f),new Vector3(4.55f,.12f,.265f),b.wood,g);
            b.Cube("Front edge",new Vector3(0,1.04f,.24f),new Vector3(4.58f,.16f,.08f),b.wood,g);
            foreach(float x in new[]{-1.8f,1.8f})
            {
                b.Cube("Steel pedestal",new Vector3(x,.49f,1.13f),new Vector3(.65f,.95f,1.35f),b.green,g);
                for(int i=0;i<3;i++)
                {
                    b.Cube("Drawer front",new Vector3(x,.25f+i*.25f,.44f),new Vector3(.59f,.22f,.035f),b.metal,g);
                    b.Cube("Drawer handle",new Vector3(x,.28f+i*.25f,.40f),new Vector3(.18f,.026f,.05f),b.brass,g);
                }
            }
            var chair=b.Group("Operator chair");
            b.Cylinder("Chair support",new Vector3(0,.28f,-1.05f),new Vector3(.10f,.25f,.10f),b.metal,chair);
            b.Cube("Seat cushion",new Vector3(0,.57f,-1.05f),new Vector3(.70f,.16f,.65f),b.rubber,chair);
            b.Cube("Back cushion",new Vector3(0,.99f,-1.39f),new Vector3(.70f,.75f,.13f),b.rubber,chair);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5;var end=new Vector3(Mathf.Cos(a)*.43f,.09f,-1.05f+Mathf.Sin(a)*.43f);
                b.Rod("Chair spoke",new Vector3(0,.16f,-1.05f),end,.035f,b.metal,chair);
                b.Primitive("Caster",PrimitiveType.Sphere,end,new Vector3(.09f,.09f,.09f),b.rubber,chair,false);
            }
        }

        private static void Equipment(Builder b)
        {
            var g=b.Group("Instruments");
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*1.0f;
                var monitor=b.Group(new[]{"Map terminal","Security terminal","Radio terminal"}[i],g);
                b.Cube("Stand base",new Vector3(x,1.14f,1.57f),new Vector3(.52f,.07f,.40f),b.metal,monitor);
                b.Cube("Stand neck",new Vector3(x,1.24f,1.62f),new Vector3(.16f,.22f,.14f),b.metal,monitor);
                var body=b.Cube("CRT housing",new Vector3(x,1.66f,1.67f),new Vector3(.94f,.73f,.59f),b.green,monitor);
                b.Cube("Front bezel",new Vector3(x,1.65f,1.35f),new Vector3(.91f,.69f,.07f),b.metal,monitor);
                b.Cube("Black screen recess",new Vector3(x,1.69f,1.306f),new Vector3(.80f,.53f,.025f),b.dark,monitor);
                var display=new Material(Shader.Find("Signal/CRT")){name="CRT material "+i};b.owned.Add(display);
                var texture=MonitorTextureFactory.Create(i);b.owned.Add(texture);display.mainTexture=texture;
                display.SetColor("_Tint",i==1?new Color(.64f,.80f,.77f):new Color(.5f,1,.87f));
                var screen=b.Quad("Display",new Vector3(x,1.69f,1.289f),new Vector2(.745f,.475f),display,monitor);screen.AddComponent<MonitorSurface>();
                var interaction=monitor.gameObject.AddComponent<StationInteractable>();
                interaction.action=i==0?RoomAction.FocusMap:i==1?RoomAction.FocusCamera:RoomAction.FocusRadio;
                interaction.displayName=new[]{"Карта станции","Камера наблюдения","Приёмный терминал"}[i];interaction.prompt="Нажмите, чтобы осмотреть";
                b.Text("Screen heading",new[]{"СХЕМА СТАНЦИИ","КАМЕРА / ОЖИДАНИЕ","СВЯЗЬ / ОЖИДАНИЕ"}[i],new Vector3(x,1.89f,1.278f),.022f,new Color(.35f,.80f,.68f),monitor);
                b.Text("Screen footer",i==0?"МАРШРУТЫ НЕ ЗАДАНЫ":"НЕТ ВХОДЯЩИХ ДАННЫХ",new Vector3(x,1.49f,1.278f),.016f,new Color(.25f,.55f,.47f),monitor);
                for(int k=0;k<5;k++)b.Cube("Vent slot",new Vector3(x+.34f,1.43f,1.302f+k*.0001f),new Vector3(.006f,.024f,.02f),b.dark,monitor,false).transform.localPosition+=new Vector3(-k*.025f,0,0);
                b.Cube("Power LED",new Vector3(x-.35f,1.39f,1.3f),new Vector3(.022f,.012f,.01f),b.cool,monitor,false);
                b.Text("Terminal plate","ПУ-0"+(i+1),new Vector3(x,1.38f,1.302f),.018f,new Color(.54f,.57f,.50f),monitor);
            }
            Radio(b,g);PowerConsole(b,g);Lamp(b,g);
        }

        private static void Radio(Builder b,Transform parent)
        {
            var g=b.Group("Shortwave receiver",parent);
            var body=b.Cube("Receiver body",new Vector3(-1.35f,1.25f,.67f),new Vector3(.67f,.29f,.36f),b.metal,g);
            var interaction=g.gameObject.AddComponent<StationInteractable>();interaction.action=RoomAction.FocusRadio;interaction.displayName="Радиоприёмник";interaction.prompt="Нажмите, чтобы осмотреть";
            b.Cube("Tuning display",new Vector3(-1.40f,1.29f,.478f),new Vector3(.35f,.10f,.012f),b.warm,g);
            for(int k=0;k<15;k++)b.Cube("Tuning scale",new Vector3(-1.55f+k*.023f,1.30f,.467f),new Vector3(.003f,k%3==0?.045f:.025f,.005f),b.dark,g,false);
            var knob=b.Cylinder("Power and volume",new Vector3(-1.10f,1.24f,.43f),new Vector3(.088f,.04f,.088f),b.rubber,g,true);knob.transform.localRotation=Quaternion.Euler(90,0,0);
            b.Interactive(knob,RoomAction.ToggleReceiver,"Приёмник","Нажмите, чтобы включить или выключить приём");
            b.Text("Receiver label","ПРИЁМ",new Vector3(-1.1f,1.34f,.46f),.018f,new Color(.6f,.6f,.48f),g);
            var mic=b.Cube("Desk microphone",new Vector3(-.83f,1.20f,.39f),new Vector3(.14f,.16f,.24f),b.rubber,g);
            mic.transform.localRotation=Quaternion.Euler(-14,0,0);
            for(int k=0;k<6;k++)b.Cube("Mic grille",new Vector3(-.83f,1.20f+k*.015f,.26f),new Vector3(.11f,.005f,.008f),b.metal,g,false);
            Vector3 previous=new Vector3(-1.63f,1.13f,.48f);
            for(int i=1;i<100;i++)
            {
                float t=i/99f;var point=new Vector3(Mathf.Lerp(-1.63f,-.83f,t),1.13f+Mathf.Sin(t*19*Mathf.PI*2)*.018f,.42f+Mathf.Cos(t*19*Mathf.PI*2)*.022f);
                b.Rod("Coiled microphone cable",previous,point,.009f,b.rubber,g);previous=point;
            }
        }

        private static void PowerConsole(Builder b,Transform parent)
        {
            var g=b.Group("Power distribution",parent);
            b.Cube("Power console",new Vector3(1.60f,1.24f,.67f),new Vector3(.83f,.30f,.36f),b.metal,g);
            for(int i=0;i<3;i++)
            {
                float x=1.33f+i*.27f;
                var plate=b.Cube("Switch plate",new Vector3(x,1.25f,.473f),new Vector3(.20f,.23f,.015f),b.dark,g);
                b.Interactive(plate,new[]{RoomAction.ToggleMonitors,RoomAction.ToggleLamp,RoomAction.ToggleExterior}[i],new[]{"Питание мониторов","Настольная лампа","Наружное освещение"}[i],"Нажмите, чтобы переключить");
                var lever=b.Cube("Switch lever",new Vector3(x,1.26f,.44f),new Vector3(.045f,.09f,.045f),b.brass,g);
                b.Interactive(lever,new[]{RoomAction.ToggleMonitors,RoomAction.ToggleLamp,RoomAction.ToggleExterior}[i],new[]{"Питание мониторов","Настольная лампа","Наружное освещение"}[i],"Нажмите, чтобы переключить");
                var indicator=b.Cube("Switch indicator",new Vector3(x,1.35f,.45f),new Vector3(.055f,.012f,.012f),b.cool,g,false);
                var visual=plate.AddComponent<StationToggleVisual>();visual.action=(RoomAction)(new[]{RoomAction.ToggleMonitors,RoomAction.ToggleLamp,RoomAction.ToggleExterior}[i]);visual.lever=lever.transform;visual.indicator=indicator.GetComponent<Renderer>();
                b.Text("Switch label",new[]{"ЭКРАНЫ","ЛАМПА","СВЕТ"}[i],new Vector3(x,1.17f,.46f),.016f,new Color(.65f,.64f,.51f),g);
            }
        }

        private static void Lamp(Builder b,Transform parent)
        {
            var g=b.Group("Desk lamp",parent);
            var lampBase=b.Cylinder("Lamp base",new Vector3(-1.94f,1.14f,1.02f),new Vector3(.32f,.035f,.32f),b.dark,g,true);
            b.Interactive(lampBase,RoomAction.ToggleLamp,"Настольная лампа","Нажмите, чтобы переключить свет");
            b.Rod("Lamp lower arm",new Vector3(-1.94f,1.18f,1.02f),new Vector3(-2.05f,1.68f,1.05f),.035f,b.brass,g);
            b.Rod("Lamp upper arm",new Vector3(-2.05f,1.68f,1.05f),new Vector3(-1.65f,1.94f,1.00f),.032f,b.brass,g);
            var shade=b.Cylinder("Lamp shade",new Vector3(-1.58f,1.88f,.99f),new Vector3(.31f,.13f,.31f),b.green,g);
            shade.transform.localRotation=Quaternion.Euler(0,0,-35);
            b.Primitive("Lamp bulb",PrimitiveType.Sphere,new Vector3(-1.52f,1.78f,.99f),new Vector3(.12f,.08f,.12f),b.warm,g,false);
        }

        private static void Props(Builder b)
        {
            var g=b.Group("Room props");
            var journal=b.Cube("Open journal",new Vector3(.34f,1.13f,.57f),new Vector3(.69f,.035f,.45f),b.paper,g);
            b.Interactive(journal,RoomAction.FocusJournal,"Журнал дежурного");
            b.Cube("Journal spine",new Vector3(.34f,1.152f,.57f),new Vector3(.012f,.006f,.43f),b.wood,g,false);
            for(int page=0;page<2;page++)for(int i=0;i<12;i++)b.Cube("Journal ruled line",new Vector3(.17f+page*.34f,1.152f,.39f+i*.03f),new Vector3(.26f,.001f,.0015f),b.green,g,false);
            b.Rod("Pencil",new Vector3(.89f,1.14f,.48f),new Vector3(1.01f,1.14f,.84f),.012f,b.brass,g);
            var mug=b.Cylinder("Enamel mug",new Vector3(-1.84f,1.24f,.40f),new Vector3(.18f,.13f,.18f),b.paper,g);
            b.Cylinder("Coffee",new Vector3(-1.84f,1.375f,.40f),new Vector3(.155f,.002f,.155f),b.dark,g);
            b.Rod("Mug handle",new Vector3(-1.96f,1.30f,.40f),new Vector3(-2.03f,1.30f,.40f),.023f,b.paper,g);
            b.Rod("Mug handle",new Vector3(-2.03f,1.30f,.40f),new Vector3(-2.03f,1.18f,.40f),.023f,b.paper,g);
            b.Rod("Mug handle",new Vector3(-2.03f,1.18f,.40f),new Vector3(-1.96f,1.18f,.40f),.023f,b.paper,g);
            // Cabinet, files and shelf give the room a lived-in silhouette from both camera poses.
            b.Cube("Storage cabinet",new Vector3(2.91f,1.05f,2.59f),new Vector3(.91f,2.1f,.65f),b.green,g);
            for(int side=0;side<2;side++)
            {
                float x=2.69f+side*.44f;b.Cube("Cabinet door",new Vector3(x,1.08f,2.245f),new Vector3(.41f,1.94f,.025f),b.metal,g);
                b.Cube("Cabinet handle",new Vector3(x+(side==0?.12f:-.12f),1.05f,2.21f),new Vector3(.025f,.18f,.045f),b.brass,g);
            }
            var shelf=b.Group("Bookshelf",g);
            b.Cube("Shelf left post",new Vector3(-3.10f,1.1f,1.45f),new Vector3(.08f,2.2f,.65f),b.wood,shelf);
            b.Cube("Shelf right post",new Vector3(-2.45f,1.1f,1.45f),new Vector3(.08f,2.2f,.65f),b.wood,shelf);
            for(int i=0;i<4;i++)b.Cube("Shelf board",new Vector3(-2.775f,.15f+i*.63f,1.45f),new Vector3(.72f,.07f,.68f),b.wood,shelf);
            for(int i=0;i<15;i++)
            {
                int level=i/5;float height=.30f+(i%3)*.05f;
                var mat=b.Mat("File color "+i,new Color(.18f+(i%4)*.045f,.19f+(i%3)*.035f,.16f+(i%2)*.02f),0,.1f);
                b.Cube("Archive folder",new Vector3(-3.02f+i%5*.115f,.22f+level*.63f+height*.5f,1.43f),new Vector3(.085f,height,.40f),mat,shelf);
                b.Cube("Folder label",new Vector3(-3.02f+i%5*.115f,.22f+level*.63f+height*.65f,1.222f),new Vector3(.055f,.05f,.004f),b.paper,shelf,false);
            }
            b.Cube("Wall chart back",new Vector3(3.43f,2.15f,-.3f),new Vector3(.035f,1.15f,1.6f),b.wood,g);
            b.Cube("Wall chart paper",new Vector3(3.405f,2.15f,-.3f),new Vector3(.007f,1.02f,1.47f),b.paper,g,false);
            for(int i=0;i<8;i++)b.Cube("Chart grid",new Vector3(3.395f,1.73f+i*.12f,-.3f),new Vector3(.002f,.004f,1.42f),b.green,g,false);
            b.Cylinder("Bin",new Vector3(2.34f,.26f,.15f),new Vector3(.43f,.26f,.43f),b.metal,g);
        }

        private static void Exterior(Builder b)
        {
            var g=b.Group("Exterior silhouettes");
            var ground=b.Mat("Snow ground",new Color(.15f,.22f,.29f),0,.05f);
            b.Cube("Snow field",new Vector3(0,-.10f,24),new Vector3(180,.15f,80),ground,g);
            for(int layer=0;layer<3;layer++)for(int i=0;i<9;i++)
            {
                float x=-65+i*16+(layer%2)*7,z=32+layer*20,y=4+(float)b.random.NextDouble()*8;
                var mat=b.Mat("Mountain shade "+layer+" "+i,new Color(.055f+layer*.014f,.10f+layer*.015f,.16f+layer*.018f),0,0);
                var mesh=new Mesh{name="Mountain silhouette"};
                mesh.vertices=new[]{new Vector3(x-14,0,z),new Vector3(x+15,0,z),new Vector3(x,y,z),new Vector3(x,y*.48f,z-7)};
                mesh.triangles=new[]{0,2,3,3,2,1};mesh.RecalculateNormals();mesh.RecalculateBounds();b.owned.Add(mesh);
                var go=new GameObject("Mountain "+layer+" "+i);go.transform.SetParent(g,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                var snowMesh=new Mesh{name="Snow cap"};snowMesh.vertices=new[]{new Vector3(x-3,y*.77f,z-.02f),new Vector3(x+3.5f,y*.76f,z-.02f),new Vector3(x,y,z-.02f)};snowMesh.triangles=new[]{0,2,1};snowMesh.RecalculateNormals();b.owned.Add(snowMesh);
                var cap=new GameObject("Snow cap");cap.transform.SetParent(g,false);cap.AddComponent<MeshFilter>().sharedMesh=snowMesh;cap.AddComponent<MeshRenderer>().sharedMaterial=ground;
            }
            var station=b.Group("Distant station",g);
            b.Cube("Outpost body",new Vector3(7,1.3f,17),new Vector3(5,2.6f,4),b.metal,station);
            b.Cube("Outpost roof",new Vector3(7,2.72f,17),new Vector3(5.5f,.18f,4.5f),ground,station);
            for(int i=0;i<4;i++)b.Cube("Outpost lit window",new Vector3(5.4f+i,1.6f,14.97f),new Vector3(.48f,.58f,.02f),b.warm,station,false);
            b.Rod("Radio mast",new Vector3(8,2.8f,17),new Vector3(8,7.8f,17),.045f,b.metal,station);
            b.Rod("Mast brace",new Vector3(7,2.8f,17),new Vector3(8,7.8f,17),.02f,b.metal,station);
            b.Primitive("Mast warning lamp",PrimitiveType.Sphere,new Vector3(8,7.8f,17),Vector3.one*.13f,b.warm,station,false);
        }

        private static void Weather(Builder b)
        {
            var go=new GameObject("Snow outside the window");go.transform.SetParent(b.root,false);go.transform.localPosition=new Vector3(0,4.5f,10);
            var particles=go.AddComponent<ParticleSystem>();
            var main=particles.main;main.loop=true;main.prewarm=true;main.startLifetime=10;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.015f,.035f);main.startColor=new Color(.63f,.76f,.87f,.7f);main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=400;
            var emission=particles.emission;emission.rateOverTime=30;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(12,6,12);
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-.18f;velocity.y=-.52f;velocity.z=.07f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            var material=new Material(Shader.Find("Signal/Snow")){name="Snow particles"};renderer.sharedMaterial=material;b.owned.Add(material);
        }

        private static void Lighting(Builder b)
        {
            var g=b.Group("Lighting");
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.11f,.16f,.22f);RenderSettings.ambientEquatorColor=new Color(.055f,.075f,.085f);RenderSettings.ambientGroundColor=new Color(.025f,.03f,.035f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.045f,.07f,.11f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;
            var moon=b.Light("Moon",new Vector3(0,6,0),new Color(.35f,.49f,.68f),.85f,100,g,LightType.Directional);moon.transform.rotation=Quaternion.Euler(35,-145,0);
            b.Light("Desk lamp light",new Vector3(-1.48f,1.73f,.88f),b.settings.warmLight,3,3.8f,g);
            var window=b.Light("Window fill",new Vector3(.2f,2.5f,3.05f),new Color(.21f,.40f,.58f),1.6f,6,g);window.shadows=LightShadows.None;
            var ceiling=b.Light("Ceiling fill",new Vector3(-.5f,3.15f,-.9f),new Color(.7f,.63f,.45f),.65f,6,g);ceiling.shadows=LightShadows.None;
            var monitor=b.Light("CRT bounce",new Vector3(0,1.55f,1.10f),b.settings.screenLight,.38f,2.5f,g);monitor.shadows=LightShadows.None;
            b.Light("Exterior lamp light",new Vector3(2.3f,2.7f,5.0f),new Color(.5f,.62f,.75f),2,12,g);
        }

        private static void CreateCamera(Builder b)
        {
            var go=new GameObject("Operator Camera");go.tag="MainCamera";go.transform.SetParent(b.root,false);
            var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.055f,.085f);camera.nearClipPlane=.035f;camera.farClipPlane=150;camera.fieldOfView=b.settings.fieldOfView;camera.allowHDR=true;camera.allowMSAA=true;
            go.transform.localPosition=new Vector3(-2.6f,1.95f,-2.55f);go.transform.localRotation=Quaternion.LookRotation(new Vector3(.42f,1.57f,1.5f)-go.transform.localPosition);
            go.AddComponent<AudioListener>();go.AddComponent<StationCameraRig>();go.AddComponent<AtmosphereEffect>();
        }

        private static void Remove(Object value)
        {
            if(value==null)return;
            if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);
        }
    }
}

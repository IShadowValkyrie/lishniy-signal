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
            private readonly Dictionary<Vector3, Mesh> boxes = new Dictionary<Vector3, Mesh>();
            public System.Random random = new System.Random(410);

            public Material Mat(string name, Color color, float metallic=0, float smooth=.25f, float emission=0)
            {
                var shader=Shader.Find("Signal/Surface");
                if(shader==null)shader=Shader.Find("Standard");
                var m=new Material(shader){name=name,color=color};
                m.SetFloat("_SurfaceKind",name.Contains("Walnut")||name.Contains("Board tone")||name.Contains("Floor boards")?1:name=="Paper"?2:0);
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
            public GameObject Cube(string name,Vector3 p,Vector3 size,Material m,Transform parent,bool collider=true)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=p;
                if(!boxes.TryGetValue(size,out var mesh)){mesh=BeveledBox.Create(size);boxes.Add(size,mesh);owned.Add(mesh);}
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=m;
                if(collider)go.AddComponent<BoxCollider>().size=size;
                return go;
            }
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
            public GameObject Lathe(string name,Vector3 position,Vector2[] profile,Material material,Transform parent)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
                var mesh=LatheMesh.Create(profile);owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
                return go;
            }
            public void Text(string name,string text,Vector3 p,float size,Color color,Transform parent,TextAnchor anchor=TextAnchor.MiddleCenter)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=p;
                var label=go.AddComponent<TextMesh>();label.font=font;label.text=text;label.fontSize=64;label.characterSize=size*.25f;label.anchor=anchor;label.alignment=anchor==TextAnchor.MiddleLeft?TextAlignment.Left:TextAlignment.Center;label.color=color;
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
            b.paper=b.Mat("Paper",new Color(.75f,.73f,.65f),0,.05f);
            b.green=b.Mat("Instrument casing",new Color(.23f,.29f,.26f),.3f,.2f);
            b.brass=b.Mat("Brushed brass",new Color(.38f,.28f,.12f),.7f,.3f);
            b.rubber=b.Mat("Rubber",new Color(.025f,.028f,.027f),0,.05f);
            b.warm=b.Mat("Amber indicator",new Color(1,.48f,.11f),0,.1f,2);
            b.cool=b.Mat("Green indicator",new Color(.22f,.8f,.6f),0,.1f,1.5f);
            b.glass=b.Mat("Night glass",new Color(.025f,.06f,.09f),.7f,.85f);
            Architecture(b);Desk(b);Equipment(b);Props(b);PersonalDetails(b);Exterior(b);Weather(b);Lighting(b);CreateCamera(b);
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
            var desktop=b.Mat("Walnut desktop patina",b.settings.wood,0,.28f);
            desktop.SetFloat("_Wear",.75f);
            desktop.SetTexture("_WearMap",Resources.Load<Texture2D>("Textures/DesktopWear"));
            desktop.SetTextureScale("_WearMap",new Vector2(1/4.6f,1/1.8f));
            desktop.SetTextureOffset("_WearMap",new Vector2(.5f,-.2f/1.8f));
            for(int i=0;i<6;i++)b.Cube("Walnut top plank "+i,new Vector3(0,1.05f,.45f+i*.27f),new Vector3(4.55f,.12f,.265f),desktop,g);
            b.Cube("Front edge",new Vector3(0,1.04f,.24f),new Vector3(4.58f,.16f,.08f),desktop,g);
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
                var body=b.Cube("CRT housing",new Vector3(x,1.66f,1.67f),new Vector3(.94f,.73f,.59f),b.metal,monitor);
                b.Cube("Black screen recess",new Vector3(x,1.69f,1.364f),new Vector3(.80f,.60f,.025f),b.dark,monitor);
                var display=new Material(Shader.Find("Signal/CRT")){name="CRT material "+i};b.owned.Add(display);
                var texture=MonitorTextureFactory.Create(i);b.owned.Add(texture);display.mainTexture=texture;
                display.SetColor("_Tint",i==2?new Color(.84f,1,.91f):new Color(.96f,.99f,1));
                var screen=b.Quad("Display",new Vector3(x,1.69f,1.348f),new Vector2(.745f,.55875f),display,monitor);screen.AddComponent<MonitorSurface>();
                var interaction=monitor.gameObject.AddComponent<StationInteractable>();
                interaction.action=i==0?RoomAction.FocusMap:i==1?RoomAction.FocusCamera:RoomAction.FocusRadio;
                interaction.displayName=new[]{"Карта станции","Камера наблюдения","Приёмный терминал"}[i];interaction.prompt="Нажмите, чтобы осмотреть";
                b.Text("Screen heading",new[]{"КАРТА","КАМЕРА 02","СВЯЗЬ"}[i],new Vector3(x-.335f,1.93f,1.342f),.028f,new Color(.68f,.81f,.82f),monitor,TextAnchor.MiddleLeft);
                b.Text("Screen footer",i==0?"СХЕМА УЧАСТКА":i==1?"КАМЕРА ГОТОВА":"ОЖИДАНИЕ СВЯЗИ",new Vector3(x,1.44f,1.342f),.020f,new Color(.25f,.55f,.47f),monitor);
                if(i==2)for(int n=0;n<4;n++)
                    b.Text("Channel index",(n+1).ToString("00"),new Vector3(x-.302f,1.69f+((192-n*43)/384f-.5f)*.55875f,1.339f),.014f,new Color(.62f,.74f,.75f),monitor);
                for(int k=0;k<5;k++)b.Cube("Vent slot",new Vector3(x+.34f,1.43f,1.368f+k*.0001f),new Vector3(.006f,.024f,.02f),b.dark,monitor,false).transform.localPosition+=new Vector3(-k*.025f,0,0);
                b.Cube("Power LED",new Vector3(x-.35f,1.39f,1.368f),new Vector3(.022f,.012f,.01f),b.cool,monitor,false);
                b.Text("Terminal plate","ПУ-0"+(i+1),new Vector3(x,1.335f,1.368f),.018f,new Color(.54f,.57f,.50f),monitor);
                Vector3 pivot=new Vector3(x,1.66f,1.67f);
                foreach(Transform child in monitor)child.localPosition-=pivot;
                // Hinge the side fronts against the center front corners: no overlap or artificial gap.
                float angle=15f*Mathf.Deg2Rad, halfWidth=.94f*.9f*.5f, halfDepth=.59f*.9f*.5f;
                float sideX=halfWidth*(1+Mathf.Cos(angle))+halfDepth*Mathf.Sin(angle);
                float sideZ=1.67f-halfDepth+halfDepth*Mathf.Cos(angle)-halfWidth*Mathf.Sin(angle);
                monitor.localPosition=new Vector3(i==1?0:(i-1)*sideX,1.6045f,i==1?1.67f:sideZ);
                monitor.localScale=Vector3.one*.9f;
                monitor.localRotation=Quaternion.Euler(0,(i-1)*15f,0);
            }
            Radio(b,g);PowerConsole(b,g);Lamp(b,g);
        }

        private static void Radio(Builder b,Transform parent)
        {
            var g=b.Group("Shortwave receiver",parent);g.localPosition=new Vector3(.4f,0,.35f);
            var body=b.Cube("Receiver body",new Vector3(-1.35f,1.25f,.67f),new Vector3(.67f,.29f,.36f),b.metal,g);
            var interaction=g.gameObject.AddComponent<StationInteractable>();interaction.action=RoomAction.FocusRadio;interaction.displayName="Радиоприёмник";interaction.prompt="Нажмите, чтобы осмотреть";
            b.Cube("Receiver inset face",new Vector3(-1.35f,1.25f,.482f),new Vector3(.625f,.245f,.015f),b.dark,g,false);
            var amber=b.Mat("Radio scale amber",new Color(.58f,.35f,.12f),0,.15f,.65f);
            b.Cube("Tuning scale surround",new Vector3(-1.35f,1.29f,.468f),new Vector3(.355f,.108f,.018f),b.brass,g,false);
            b.Cube("Tuning display",new Vector3(-1.35f,1.29f,.456f),new Vector3(.325f,.080f,.008f),amber,g,false);
            b.Cube("Tuning needle",new Vector3(-1.32f,1.29f,.447f),new Vector3(.0025f,.069f,.002f),b.Mat("Radio tuning red",new Color(.5f,.10f,.035f)),g,false);
            for(int k=0;k<9;k++)b.Cube("Receiver speaker grille",new Vector3(-1.605f,1.18f+k*.018f,.469f),new Vector3(.072f,.006f,.008f),b.rubber,g,false);
            var knob=b.Cylinder("Power and volume",new Vector3(-1.10f,1.24f,.43f),new Vector3(.11f,.04f,.11f),b.rubber,g,true);knob.transform.localRotation=Quaternion.Euler(90,0,0);
            b.Interactive(knob,RoomAction.ToggleReceiver,"Приёмник","Нажмите, чтобы включить или выключить приём");
            var knobCap=b.Cylinder("Volume dial face",new Vector3(-1.10f,1.24f,.406f),new Vector3(.085f,.006f,.085f),b.metal,g);knobCap.transform.localRotation=Quaternion.Euler(90,0,0);
            b.Cube("Volume dial mark",new Vector3(-1.10f,1.266f,.401f),new Vector3(.003f,.014f,.003f),b.paper,g,false);
            b.Text("Receiver label","ПРИЁМ",new Vector3(-1.1f,1.34f,.46f),.014f,new Color(.6f,.6f,.48f),g);
            for(int i=0;i<5;i++)b.Cube("Receiver preset key",new Vector3(-1.48f+i*.063f,1.17f,.458f),new Vector3(.044f,.025f,.024f),b.rubber,g);
            for(int side=-1;side<=1;side+=2)
            {
                b.Cube("Receiver protective cheek",new Vector3(-1.35f+side*.323f,1.25f,.477f),new Vector3(.018f,.27f,.035f),b.metal,g,false);
                for(int row=0;row<2;row++)
                {
                    var screw=b.Cylinder("Receiver face screw",new Vector3(-1.35f+side*.296f,1.145f+row*.21f,.465f),new Vector3(.009f,.003f,.009f),b.brass,g);screw.transform.localRotation=Quaternion.Euler(90,0,0);
                }
            }
            for(int k=0;k<9;k++)b.Cube("Receiver top ventilation",new Vector3(-1.54f+k*.045f,1.396f,.72f),new Vector3(.016f,.003f,.13f),b.dark,g,false);

            var microphone=b.Group("Handheld radio microphone",g);microphone.localPosition=new Vector3(-.83f,1.142f,.16f);microphone.localRotation=Quaternion.Euler(0,-12,0);microphone.localScale=Vector3.one*.75f;
            b.Cube("Microphone shell",Vector3.zero,new Vector3(.11f,.085f,.17f),b.rubber,microphone);
            for(int k=0;k<5;k++)b.Cube("Mic grille",new Vector3(0,.044f,-.05f+k*.02f),new Vector3(.08f,.003f,.004f),b.metal,microphone,false);
            b.Cube("Push to talk key",new Vector3(.056f,0,0),new Vector3(.012f,.028f,.052f),b.dark,microphone,false);
            Vector3 previous=new Vector3(-1.63f,1.13f,.48f);
            for(int i=1;i<100;i++)
            {
                float t=i/99f;var point=new Vector3(Mathf.Lerp(-1.63f,-.83f,t),1.123f+Mathf.Sin(t*14*Mathf.PI*2)*.015f,Mathf.Lerp(.42f,.16f,t)+Mathf.Cos(t*14*Mathf.PI*2)*.018f);
                b.Rod("Coiled microphone cable",previous,point,.006f,b.rubber,g);previous=point;
            }
            Vector3 receiverBase=new Vector3(-1.35f,1.105f,.67f);
            foreach(Transform child in g)child.localPosition-=receiverBase;
            g.localPosition=new Vector3(-.95f,1.11f,.90f);g.localScale=Vector3.one*.68f;g.localRotation=Quaternion.Euler(0,-15,0);
            b.owned.Add(StationRadioDisplay.BuildAnalogueScale(g,b.dark,b.font));

        }

        private static void PowerConsole(Builder b,Transform parent)
        {
            var g=b.Group("Power distribution",parent);g.localPosition=new Vector3(.90f,1.11f,1.10f);g.localRotation=Quaternion.Euler(0,18,0);g.localScale=Vector3.one*.72f;
            var body=new GameObject("Wedge console housing");body.transform.SetParent(g,false);
            var mesh=ConsoleHousing.Create();b.owned.Add(mesh);body.AddComponent<MeshFilter>().sharedMesh=mesh;body.AddComponent<MeshRenderer>().sharedMaterial=b.metal;
            body.AddComponent<MeshCollider>().sharedMesh=mesh;
            var panel=b.Group("Inclined front panel",g);panel.localPosition=new Vector3(0,.128f,-.111f);panel.localRotation=Quaternion.Euler(Mathf.Atan(.13f/.25f)*Mathf.Rad2Deg,0,0);
            b.Cube("Console front plate",Vector3.zero,new Vector3(.64f,.272f,.014f),b.metal,panel,false);
            for(int i=0;i<3;i++)
            {
                float x=-.21f+i*.21f;
                var action=new[]{RoomAction.ToggleMonitors,RoomAction.ToggleLamp,RoomAction.ToggleExterior}[i];
                string title=new[]{"Питание мониторов","Настольная лампа","Наружное освещение"}[i];
                var socket=b.Cube("Recessed rocker socket",new Vector3(x,.015f,-.012f),new Vector3(.15f,.15f,.016f),b.dark,panel);
                b.Interactive(socket,action,title,"Нажмите, чтобы переключить");
                var rocker=b.Cube("Switch rocker",new Vector3(x,.015f,-.026f),new Vector3(.075f,.105f,.026f),b.rubber,panel);
                b.Interactive(rocker,action,title,"Нажмите, чтобы переключить");
                b.Cube("Flush ivory rocker face",new Vector3(0,0,-.017f),new Vector3(.067f,.094f,.008f),b.Mat("Ivory rocker "+i,new Color(.56f,.59f,.54f),0,.25f),rocker.transform,false);
                var indicator=b.Cube("Switch indicator",new Vector3(x,.111f,-.014f),new Vector3(.037f,.008f,.008f),b.cool,panel,false);
                var visual=socket.AddComponent<StationToggleVisual>();visual.action=action;visual.lever=rocker.transform;visual.indicator=indicator.GetComponent<Renderer>();
                b.Text("Switch label",new[]{"ЭКРАНЫ","ЛАМПА","СВЕТ"}[i],new Vector3(x,-.103f,-.012f),.018f,new Color(.78f,.80f,.72f),panel);
            }
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                var screw=b.Cylinder("Console fixing screw",new Vector3(x*.302f,y*.118f,-.01f),new Vector3(.012f,.003f,.012f),b.brass,panel);
                screw.transform.localRotation=Quaternion.Euler(90,0,0);
            }
        }

        private static void Lamp(Builder b,Transform parent)
        {
            var g=b.Group("Desk lamp",parent);g.localPosition=new Vector3(.14f,0,0);
            var lampBase=b.Cylinder("Lamp base",new Vector3(-1.94f,1.14f,1.02f),new Vector3(.32f,.035f,.32f),b.dark,g,true);
            b.Interactive(lampBase,RoomAction.ToggleLamp,"Настольная лампа","Нажмите, чтобы переключить свет");
            b.Rod("Lamp lower arm",new Vector3(-1.94f,1.18f,1.02f),new Vector3(-2.05f,1.68f,1.05f),.035f,b.brass,g);
            b.Rod("Lamp upper arm",new Vector3(-2.05f,1.68f,1.05f),new Vector3(-1.65f,1.94f,1.00f),.032f,b.brass,g);
            var shade=b.Lathe("Lamp shade",new Vector3(-1.58f,1.78f,.99f),new[]{new Vector2(.17f,0),new Vector2(.17f,.018f),new Vector2(.075f,.20f),new Vector2(.055f,.21f),new Vector2(.055f,.19f),new Vector2(.155f,.01f)},b.green,g);
            shade.transform.localRotation=Quaternion.FromToRotation(Vector3.down,new Vector3(.45f,-.86f,-.22f).normalized);
            var liner=b.Lathe("Warm lamp reflector",new Vector3(-1.58f,1.78f,.99f),new[]{new Vector2(.154f,.012f),new Vector2(.054f,.188f)},b.Mat("Lamp reflector ivory",new Color(.9f,.77f,.52f),0,.25f,.45f),g);liner.transform.localRotation=shade.transform.localRotation;
            var diffuser=new Material(Shader.Find("Signal/LampDiffuser")){name="Warm opal light",color=new Color(.95f,.78f,.5f)};b.owned.Add(diffuser);
            b.Cylinder("Lamp bulb",new Vector3(0,.023f,0),new Vector3(.29f,.002f,.29f),diffuser,shade.transform,false);
        }

        private static void Props(Builder b)
        {
            var g=b.Group("Room props");
            var journalGroup=b.Group("Duty notebook",g);
            b.Cube("Notebook cover",new Vector3(.34f,1.12f,.57f),new Vector3(.72f,.014f,.47f),b.rubber,journalGroup,false);
            var leftPage=b.Cube("Left paper pages",new Vector3(.165f,1.135f,.57f),new Vector3(.33f,.012f,.43f),b.paper,journalGroup,false);
            var rightPage=b.Cube("Right paper pages",new Vector3(.515f,1.135f,.57f),new Vector3(.33f,.012f,.43f),b.paper,journalGroup,false);
            leftPage.transform.localRotation=Quaternion.Euler(0,0,2);rightPage.transform.localRotation=Quaternion.Euler(0,0,-2);
            var dossier=journalGroup.gameObject.AddComponent<ExpeditionJournal>();dossier.leftPage=leftPage.transform;dossier.rightPage=rightPage.transform;
            b.Interactive(leftPage,RoomAction.PreviousDossier,"Досье экспедиции","Нажмите: осмотреть / предыдущее досье");
            b.Interactive(rightPage,RoomAction.NextDossier,"Досье экспедиции","Нажмите: осмотреть / следующее досье");
            for(int ring=0;ring<12;ring++)for(int segment=0;segment<8;segment++)
            {
                float a=segment*Mathf.PI/8,c=(segment+1)*Mathf.PI/8,z=.39f+ring*.032f;
                b.Rod("Notebook binding wire",new Vector3(.34f+Mathf.Cos(a)*.023f,1.148f+Mathf.Sin(a)*.015f,z),new Vector3(.34f+Mathf.Cos(c)*.023f,1.148f+Mathf.Sin(c)*.015f,z),.003f,b.metal,journalGroup);
            }
            Vector3 journalPivot=new Vector3(.34f,1.1125f,.57f);
            foreach(Transform child in journalGroup)child.localPosition-=journalPivot;
            journalGroup.localPosition=journalPivot;journalGroup.localScale=Vector3.one*.78f;
            b.Rod("Pencil",new Vector3(.70f,1.1255f,.36f),new Vector3(.79f,1.1255f,.62f),.012f,b.brass,g);
            SharpenPencil(b.root,b.owned);
            var teaGroup=b.Group("Tea and mug",g);teaGroup.localPosition=new Vector3(.42f,0,.15f);
            b.Lathe("Enamel tea mug",new Vector3(-1.5200f,1.11f,.40f),new[]{new Vector2(0,.002f),new Vector2(.074f,.002f),new Vector2(.085f,.015f),new Vector2(.088f,.15f),new Vector2(.083f,.16f),new Vector2(.075f,.158f),new Vector2(.072f,.022f),new Vector2(0,.022f)},b.Mat("Ivory enamel",new Color(.68f,.67f,.57f),0,.48f),teaGroup);
            var teaMaterial=new Material(Shader.Find("Unlit/Color")){name="Amber tea surface",color=new Color(.095f,.043f,.014f)};b.owned.Add(teaMaterial);
            b.Cylinder("Tea",new Vector3(-1.5200f,1.251f,.40f),new Vector3(.147f,.001f,.147f),teaMaterial,teaGroup);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/12,c=(i+1)*Mathf.PI/12;
                b.Rod("Curved cup handle",new Vector3(-1.6020f-Mathf.Sin(a)*.06f,1.20f+Mathf.Cos(a)*.05f,.40f),new Vector3(-1.6020f-Mathf.Sin(c)*.06f,1.20f+Mathf.Cos(c)*.05f,.40f),.009f,b.paper,teaGroup);
            }
            var mugInk=b.Mat("Mug mountain print",new Color(.08f,.20f,.23f),0,.2f);
            b.Rod("Mug emblem",new Vector3(-1.5610f,1.174f,.316f),new Vector3(-1.5300f,1.215f,.309f),.002f,mugInk,teaGroup);
            b.Rod("Mug emblem",new Vector3(-1.5300f,1.215f,.309f),new Vector3(-1.4950f,1.174f,.316f),.002f,mugInk,teaGroup);
            b.Rod("Mug emblem",new Vector3(-1.5250f,1.187f,.310f),new Vector3(-1.5030f,1.22f,.314f),.002f,mugInk,teaGroup);
            b.Rod("Mug emblem",new Vector3(-1.5030f,1.22f,.314f),new Vector3(-1.4810f,1.187f,.323f),.002f,mugInk,teaGroup);
            var steamGo=new GameObject("Tea steam");steamGo.transform.SetParent(teaGroup,false);steamGo.transform.localPosition=new Vector3(-1.52f,1.27f,.4f);
            var steam=steamGo.AddComponent<ParticleSystem>();var steamMain=steam.main;steamMain.loop=true;steamMain.prewarm=true;steamMain.startLifetime=1.8f;steamMain.startSpeed=.035f;steamMain.startSize=new ParticleSystem.MinMaxCurve(.012f,.032f);steamMain.startColor=new Color(.7f,.72f,.67f,.13f);steamMain.maxParticles=12;
            var steamEmission=steam.emission;steamEmission.rateOverTime=3;
            var steamShape=steam.shape;steamShape.shapeType=ParticleSystemShapeType.Cone;steamShape.angle=5;steamShape.radius=.02f;steamGo.transform.localRotation=Quaternion.Euler(-90,0,0);
            var steamRenderer=steamGo.GetComponent<ParticleSystemRenderer>();steamRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var steamMaterial=new Material(Shader.Find("Signal/Snow")){name="Soft tea steam"};b.owned.Add(steamMaterial);steamRenderer.sharedMaterial=steamMaterial;
            Vector3 cupBase=new Vector3(-1.52f,1.11f,.4f);
            foreach(Transform child in teaGroup)child.localPosition-=cupBase;
            teaGroup.localPosition=new Vector3(-.48f,1.11f,1.00f);teaGroup.localRotation=Quaternion.Euler(0,-35,0);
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
                float shelfTop=.15f+level*.63f+.07f*.5f;
                var mat=b.Mat("File color "+i,new Color(.18f+(i%4)*.045f,.19f+(i%3)*.035f,.16f+(i%2)*.02f),0,.1f);
                b.Cube("Archive folder",new Vector3(-3.02f+i%5*.115f,shelfTop+height*.5f,1.43f),new Vector3(.085f,height,.40f),mat,shelf);
                b.Cube("Folder label",new Vector3(-3.02f+i%5*.115f,shelfTop+height*.65f,1.222f),new Vector3(.055f,.05f,.004f),b.paper,shelf,false);
            }
            b.Cube("Wall chart back",new Vector3(3.43f,2.15f,-.3f),new Vector3(.035f,1.15f,1.6f),b.wood,g);
            b.Cube("Wall chart paper",new Vector3(3.405f,2.15f,-.3f),new Vector3(.007f,1.02f,1.47f),b.paper,g,false);
            for(int i=0;i<8;i++)b.Cube("Chart grid",new Vector3(3.395f,1.73f+i*.12f,-.3f),new Vector3(.002f,.004f,1.42f),b.green,g,false);
            var bin=b.Group("Wastepaper basket",g);bin.localPosition=new Vector3(2.34f,.04f,.15f);
            var basketPaint=b.Mat("Wastebasket worn enamel",new Color(.12f,.155f,.16f),.35f,.22f);
            b.Lathe("Hollow wastebasket",Vector3.zero,new[]{new Vector2(0,0),new Vector2(.17f,0),new Vector2(.185f,.025f),new Vector2(.217f,.455f),new Vector2(.22f,.473f),new Vector2(.215f,.486f),new Vector2(.202f,.486f),new Vector2(.199f,.466f),new Vector2(.168f,.045f),new Vector2(0,.045f)},basketPaint,bin);
            b.Lathe("Rolled wastebasket rim",Vector3.zero,new[]{new Vector2(.201f,.469f),new Vector2(.198f,.481f),new Vector2(.203f,.493f),new Vector2(.219f,.493f),new Vector2(.226f,.481f),new Vector2(.222f,.469f),new Vector2(.201f,.469f)},b.metal,bin);
            b.Lathe("Wastebasket foot ring",Vector3.zero,new[]{new Vector2(.173f,.002f),new Vector2(.183f,.002f),new Vector2(.187f,.024f),new Vector2(.177f,.028f),new Vector2(.173f,.002f)},b.rubber,bin);
            for(int rib=0;rib<18;rib++)
            {
                float a=rib*Mathf.PI*2/18;
                b.Rod("Pressed basket rib",new Vector3(Mathf.Cos(a)*.188f,.07f,Mathf.Sin(a)*.188f),new Vector3(Mathf.Cos(a)*.215f,.43f,Mathf.Sin(a)*.215f),.008f,basketPaint,bin);
            }
            var usedPaper=b.Mat("Discarded paper",new Color(.44f,.43f,.35f),0,.05f);
            for(int scrap=0;scrap<5;scrap++)
            {
                float a=scrap*2.4f;
                var sheet=b.Cube("Folded discarded note",new Vector3(Mathf.Cos(a)*.07f,.07f+scrap*.025f,Mathf.Sin(a)*.065f),new Vector3(.13f,.024f,.09f),usedPaper,bin,false);
                sheet.transform.localRotation=Quaternion.Euler(15+scrap*11,scrap*57,12-scrap*9);
                var crease=b.Cube("Paper fold",new Vector3(.024f,.014f,0),new Vector3(.06f,.006f,.08f),b.paper,sheet.transform,false);crease.transform.localRotation=Quaternion.Euler(0,0,-24);
            }
        }

        public static void SharpenPencil(Transform root,List<Object> owned)
        {
            var body=root.Find("Room props/Pencil");
            if(body==null || body.parent.Find("Pencil exposed wood")!=null)return;
            const float woodLength=.024f, leadLength=.004f;
            float halfLength=body.localScale.y, radius=body.localScale.x*.5f;
            Vector3 direction=-(body.localRotation*Vector3.up);
            Vector3 tipBase=body.localPosition+direction*(halfLength-woodLength-leadLength);
            var shader=body.GetComponent<Renderer>().sharedMaterial.shader;
            var wood=new Material(shader){name="Pencil exposed cedar",color=new Color(.65f,.43f,.24f)};
            var lead=new Material(shader){name="Pencil graphite",color=new Color(.025f,.028f,.031f)};
            wood.SetFloat("_Metallic",0);wood.SetFloat("_Glossiness",.12f);
            lead.SetFloat("_Metallic",.05f);lead.SetFloat("_Glossiness",.2f);
            owned.Add(wood);owned.Add(lead);
            var profiles=new[]{
                new[]{new Vector2(0,0),new Vector2(radius,0),new Vector2(.0009f,woodLength),new Vector2(0,woodLength)},
                new[]{new Vector2(0,woodLength),new Vector2(.0009f,woodLength),new Vector2(0,woodLength+leadLength)}
            };
            for(int i=0;i<2;i++)
            {
                var part=new GameObject(i==0?"Pencil exposed wood":"Pencil graphite tip");
                part.transform.SetParent(body.parent,false);part.transform.localPosition=tipBase;
                part.transform.localRotation=Quaternion.FromToRotation(Vector3.up,direction);
                var mesh=LatheMesh.Create(profiles[i],i==0?12:8);mesh.name=i==0?"Pencil cedar tip":"Pencil graphite point";owned.Add(mesh);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=i==0?wood:lead;
            }
            body.localPosition-=direction*((woodLength+leadLength)*.5f);
            var size=body.localScale;size.y=halfLength-(woodLength+leadLength)*.5f;body.localScale=size;
        }

        private static void PersonalDetails(Builder b)
        {
            var g=b.Group("Signs of the operator");
            var leather=b.Mat("Worn desk leather",new Color(.075f,.11f,.10f),0,.18f);
            b.Cube("Desk writing mat",new Vector3(.34f,1.115f,.65f),new Vector3(1.38f,.009f,.67f),leather,g,false);
            for(int i=0;i<4;i++)
            {
                var paper=b.Cube("Loose form",new Vector3(1.65f,1.111f+i*.0025f,.66f),new Vector3(.31f,.002f,.4f),b.paper,g,false);
                paper.transform.localRotation=Quaternion.Euler(0,-8+i*3,0);
            }
            var note=b.Cube("Routine checklist",new Vector3(0,.5f,-.018f),new Vector3(.23f,.28f,.008f),b.paper,b.root.Find("Room props/Cabinet door"),false);
            note.transform.localRotation=Quaternion.Euler(0,0,-5);
            b.Text("Checklist text","ПЕРЕД СМЕНОЙ\n\n01  ПИТАНИЕ\n02  СВЯЗЬ\n03  ЖУРНАЛ",new Vector3(0,0,-.005f),.012f,new Color(.13f,.18f,.16f),note.transform);
            b.Cube("Checklist tape",new Vector3(0,.142f,-.0055f),new Vector3(.09f,.025f,.003f),b.Mat("Old masking tape",new Color(.51f,.48f,.33f),0,.1f),note.transform,false);
            b.Cube("Desk maker plate",new Vector3(.38f,.99f,.188f),new Vector3(.53f,.075f,.005f),b.brass,g,false);
            b.Text("Desk maker engraving","ПОСТ 07 / ДЕЖУРНЫЙ",new Vector3(.38f,.99f,.183f),.012f,new Color(.1f,.13f,.11f),g);
            for(int terminal=0;terminal<3;terminal++)for(int side=-1;side<=1;side+=2)for(int row=0;row<2;row++)
            {
                var screw=b.Cylinder("Bezel screw",new Vector3(side*.425f,-.295f+row*.58f,-.302f),new Vector3(.014f,.003f,.014f),b.brass,b.root.Find("Instruments/"+new[]{"Map terminal","Security terminal","Radio terminal"}[terminal]));
                screw.transform.localRotation=Quaternion.Euler(90,0,0);
            }
            var clock=b.Group("Station clock",g);
            var rim=b.Cylinder("Clock rim",new Vector3(2.91f,2.66f,3.37f),new Vector3(.55f,.035f,.55f),b.dark,clock);
            rim.transform.localRotation=Quaternion.Euler(90,0,0);
            var face=b.Cylinder("Clock face",new Vector3(2.91f,2.66f,3.33f),new Vector3(.49f,.005f,.49f),b.paper,clock);
            face.transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                var tick=b.Cube("Clock tick",new Vector3(2.91f+Mathf.Sin(a)*.205f,2.66f+Mathf.Cos(a)*.205f,3.322f),new Vector3(.012f,.032f,.004f),b.dark,clock,false);
                tick.transform.localRotation=Quaternion.Euler(0,0,-i*30);
            }
            b.Rod("Clock minute hand",new Vector3(2.91f,2.66f,3.31f),new Vector3(2.91f,2.83f,3.31f),.009f,b.dark,clock);
            b.Rod("Clock hour hand",new Vector3(2.91f,2.66f,3.305f),new Vector3(2.81f,2.72f,3.305f),.013f,b.dark,clock);
        }

        private static void Exterior(Builder b)
        {
            var g=b.Group("Exterior silhouettes");
            var panorama=Resources.Load<Texture2D>("Art/MountainNight");
            if(panorama!=null)
            {
                var material=new Material(Shader.Find("Unlit/Texture")){name="Painted mountain night",mainTexture=panorama};b.owned.Add(material);
                var backdrop=b.Quad("Mountain night panorama",new Vector3(0,2.1f,4.1f),new Vector2(6.6f,3.3f),material,g);
                backdrop.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }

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
            var go=new GameObject("Snow outside the window");go.transform.SetParent(b.root,false);go.transform.localPosition=new Vector3(0,3.8f,3.78f);
            var particles=go.AddComponent<ParticleSystem>();
            var main=particles.main;main.loop=true;main.prewarm=true;main.startLifetime=10;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.015f,.035f);main.startColor=new Color(.63f,.76f,.87f,.7f);main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=120;
            var emission=particles.emission;emission.rateOverTime=12;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(5.6f,1,.16f);
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-.18f;velocity.y=-.52f;velocity.z=.07f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            var material=new Material(Shader.Find("Signal/Snow")){name="Snow particles"};renderer.sharedMaterial=material;b.owned.Add(material);
        }

        private static void Lighting(Builder b)
        {
            var g=b.Group("Lighting");
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.16f,.18f,.20f);RenderSettings.ambientEquatorColor=new Color(.085f,.09f,.085f);RenderSettings.ambientGroundColor=new Color(.04f,.038f,.033f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.045f,.07f,.11f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;
            var moon=b.Light("Moon",new Vector3(0,6,0),new Color(.35f,.49f,.68f),.28f,100,g,LightType.Directional);moon.transform.rotation=Quaternion.Euler(35,-145,0);
            var lamp=b.Light("Desk lamp light",new Vector3(-1.42f,1.766f,.983f),b.settings.warmLight,3f,3.8f,g,LightType.Spot);lamp.shadowStrength=.4f;lamp.spotAngle=85;lamp.innerSpotAngle=55;lamp.transform.rotation=Quaternion.LookRotation(new Vector3(.45f,-.86f,-.22f));
            var window=b.Light("Window fill",new Vector3(.2f,2.5f,3.05f),new Color(.21f,.40f,.58f),.8f,6,g);window.shadows=LightShadows.None;
            var ceiling=b.Light("Ceiling fill",new Vector3(-.5f,3.15f,-.9f),new Color(.9f,.85f,.72f),1.0f,6,g);ceiling.shadows=LightShadows.None;
            var bounce=b.Light("Warm desk bounce",new Vector3(.1f,2.1f,-.25f),new Color(1,.86f,.68f),1.4f,4,g);bounce.shadows=LightShadows.None;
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

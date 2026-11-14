using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Inspectable memories. Story answers and chess gameplay are deliberately separate.</summary>
    public static class StationMemoryProps
    {
        public static void Prepare(Transform room, List<Object> owned)
        {
            if(room.Find("Personal memories")!=null)return;
            var b=new Builder(room,owned);
            var wood=b.Material("Side table walnut",new Color(.22f,.12f,.065f));
            var pale=b.Material("Ivory chessmen",new Color(.73f,.65f,.45f));
            var dark=b.Material("Dark chessmen",new Color(.065f,.043f,.028f));
            var table=b.Group("Chess side table",new Vector3(-2.85f,0,-.82f),Quaternion.identity);
            b.Box(table,"Solid tabletop",new Vector3(0,.76f,0),new Vector3(.82f,.065f,.78f),wood);
            foreach(float x in new[]{-.32f,.32f})foreach(float z in new[]{-.30f,.30f})
                b.Box(table,"Table leg",new Vector3(x,.37f,z),new Vector3(.055f,.74f,.055f),wood);
            b.Box(table,"Table apron",new Vector3(0,.68f,0),new Vector3(.69f,.12f,.65f),wood);
            b.Chair(table,"White player chair",new Vector3(0,0,-.77f),Quaternion.identity,wood);
            b.Chair(table,"Black player chair",new Vector3(0,0,.77f),Quaternion.Euler(0,180,0),wood);
            b.Clock(table);
            var board=b.Group("Unfinished chess game",new Vector3(0,.804f,0),Quaternion.identity,table);
            b.Box(board,"Board rim",Vector3.zero,new Vector3(.55f,.022f,.55f),dark);
            var lightSquare=b.Material("Maple chess squares",new Color(.55f,.43f,.27f));
            var darkSquare=b.Material("Walnut chess squares",new Color(.16f,.095f,.05f));
            const float step=.062f;
            for(int file=0;file<8;file++)for(int rank=0;rank<8;rank++)
                b.Box(board,"Inlaid square",new Vector3((file-3.5f)*step,.012f,(rank-3.5f)*step),new Vector3(step,.002f,step),(file+rank)%2==0?darkSquare:lightSquare);
            // BND (2200) - agamsharma (2310), 10+0, after 13...Bd7. White to move.
            // Stockfish 17.1 depth 27: +1.06. Source PGN and analysis: Docs/Chess.
            // No clue is inferred from this until a narrative explicitly refers to it.
            string[] ranks={"R.BQR.K.",".PP..PPP","...P..N.","..B.....","P..nN...","..p.pn..","pp.bbppp",".r.q.rk."};
            for(int rank=0;rank<8;rank++)for(int file=0;file<8;file++)
            {
                char c=ranks[rank][file];if(c=='.')continue;
                b.Piece(board,c,new Vector3((file-3.5f)*step,.014f,(rank-3.5f)*step),char.IsUpper(c)?pale:dark);
            }
            // 2.exd5 Qxd5: each side has captured one pawn; keep both on the table.
            var captured=b.Group("Captured pawns",new Vector3(0,.793f,0),Quaternion.identity,table);
            b.Piece(captured,'p',new Vector3(-.11f,0,-.33f),dark);
            b.Piece(captured,'P',new Vector3(.11f,0,.33f),pale);
            var lamp= b.Group("Chess table reading lamp",new Vector3(-.34f,.793f,.32f),Quaternion.identity,table);
            var lampMetal=b.Material("Reading lamp green enamel",new Color(.10f,.16f,.12f));
            b.Lamp(lamp,lampMetal);
            b.Hit(board,new Vector3(0,.045f,0),new Vector3(.56f,.12f,.56f),RoomAction.FocusChess,"Недоигранная партия");
            // Photographs are temporarily excluded from the room.
            b.Combine();
        }

        // Retained layout for a later artist pass; deliberately not called by Prepare.
        private static void AddPhotographs(Builder b)
        {
            var frame=b.Material("Worn photograph frames",new Color(.095f,.065f,.042f));
            var paper=b.Material("Photograph cream borders",new Color(.83f,.79f,.66f));
            b.Photo("Family photograph","FamilyMemory",new Vector3(1.88f,1.24f,1.12f),Quaternion.Euler(-12,0,-4),.32f,.213333f,frame,paper,RoomAction.FocusFamilyPhoto,"Семейная фотография",true);
            b.Photo("Fishing photograph","FishingMemory",new Vector3(-2.77f,2.20f,1.27f),Quaternion.Euler(-8,0,3),.34f,.226667f,frame,paper,RoomAction.FocusFishingPhoto,"Рыбалка с Кремнем",true);
            b.Photo("Station celebration photograph","StationCelebration",new Vector3(-3.37f,2.18f,-1.85f),Quaternion.Euler(0,-90,-3),.53f,.353333f,frame,paper,RoomAction.FocusPartyPhoto,"Праздник на станции",false);
        }

        private sealed class Builder
        {
            private readonly Transform root;
            private readonly List<Object> owned;
            public Builder(Transform room,List<Object> assets){owned=assets;root=new GameObject("Personal memories").transform;root.SetParent(room,false);}
            public Transform Group(string name,Vector3 position,Quaternion rotation,Transform parent=null)
            {var t=new GameObject(name).transform;t.SetParent(parent==null?root:parent,false);t.localPosition=position;t.localRotation=rotation;return t;}
            public Material Material(string name,Color color)
            {var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",.12f);owned.Add(m);return m;}
            public Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material)
            {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;Object.Destroy(go.GetComponent<Collider>());return go.transform;}
            private void Round(Transform parent,string name,Vector3 position,Vector3 size,Material material,PrimitiveType type)
            {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;Object.Destroy(go.GetComponent<Collider>());}
            public void Piece(Transform board,char token,Vector3 position,Material material)
            {
                char kind=char.ToUpperInvariant(token);
                var t=Group("Chessman "+token,position,Quaternion.Euler(0,char.IsUpper(token)?-90:90,0),board);
                float height=kind=='P'?.038f:kind=='K'?.067f:kind=='Q'?.061f:.052f;
                // A single turned silhouette for the body: base, collar, tapered stem and crown.
                var profile=new[]{new Vector2(.020f,0),new Vector2(.021f,.003f),new Vector2(.018f,.007f),new Vector2(.012f,.011f),new Vector2(.007f,height*.55f),new Vector2(.011f,height*.67f),new Vector2(.012f,height*.73f),new Vector2(.008f,height*.78f),new Vector2(.008f,height*.88f),new Vector2(0,height*.88f)};
                const int sides=24;var vertices=new Vector3[profile.Length*sides];var triangles=new List<int>();
                for(int j=0;j<profile.Length;j++)for(int i=0;i<sides;i++)
                {float a=i*Mathf.PI*2/sides;vertices[j*sides+i]=new Vector3(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x);
                 if(j==0)continue;int a0=(j-1)*sides+i,b0=(j-1)*sides+(i+1)%sides,c0=j*sides+i,d0=j*sides+(i+1)%sides;triangles.AddRange(new[]{a0,c0,b0,b0,c0,d0});}
                var mesh=new Mesh{name="Turned chessman"};mesh.vertices=vertices;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();owned.Add(mesh);
                var body=new GameObject("Turned body");body.transform.SetParent(t,false);body.AddComponent<MeshFilter>().sharedMesh=mesh;body.AddComponent<MeshRenderer>().sharedMaterial=material;
                if(kind=='N')
                {
                    var neck=Box(t,"Carved knight neck",new Vector3(0,height*.80f,0),new Vector3(.014f,.025f,.012f),material);neck.localRotation=Quaternion.Euler(0,0,-20);
                    Box(t,"Knight muzzle",new Vector3(.007f,height,0),new Vector3(.023f,.013f,.013f),material);
                    foreach(float z in new[]{-.004f,.004f})Box(t,"Knight ears",new Vector3(-.004f,height+.01f,z),new Vector3(.005f,.011f,.004f),material);
                }
                else if(kind=='R')
                {Round(t,"Rook crown",new Vector3(0,height*.86f,0),new Vector3(.029f,.004f,.029f),material,PrimitiveType.Cylinder);for(int i=0;i<4;i++){float a=i*Mathf.PI/2;Box(t,"Rook battlement",new Vector3(Mathf.Cos(a)*.011f,height*.97f,Mathf.Sin(a)*.011f),new Vector3(.009f,.009f,.009f),material);}}
                else
                {
                    Round(t,"Chessman head",new Vector3(0,height*.89f,0),new Vector3(.018f,.018f,.018f),material,PrimitiveType.Sphere);
                    if(kind=='K'){Box(t,"King cross upright",new Vector3(0,height+.009f,0),new Vector3(.005f,.021f,.005f),material);Box(t,"King cross bar",new Vector3(0,height+.012f,0),new Vector3(.017f,.005f,.005f),material);}
                    if(kind=='B'){var fin=Box(t,"Bishop mitre",new Vector3(0,height+.002f,0),new Vector3(.009f,.018f,.009f),material);fin.localRotation=Quaternion.Euler(0,0,30);}
                    if(kind=='Q')for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;Round(t,"Queen crown point",new Vector3(Mathf.Cos(a)*.010f,height,Mathf.Sin(a)*.010f),Vector3.one*.006f,material,PrimitiveType.Sphere);}
                }
            }
            public void Chair(Transform table,string name,Vector3 position,Quaternion rotation,Material wood)
            {
                var chair=Group(name,position,rotation,table);
                Box(chair,"Chair seat",new Vector3(0,.44f,0),new Vector3(.47f,.045f,.46f),wood);
                foreach(float x in new[]{-.18f,.18f})foreach(float z in new[]{-.17f,.17f})
                    Box(chair,"Chair leg",new Vector3(x,.22f,z),new Vector3(.037f,.44f,.037f),wood);
                foreach(float x in new[]{-.19f,.19f})
                    Box(chair,"Back upright",new Vector3(x,.665f,-.20f),new Vector3(.037f,.49f,.037f),wood);
                for(int i=0;i<3;i++)Box(chair,"Backrest slat",new Vector3(0,.65f+i*.10f,-.20f),new Vector3(.39f,.055f,.025f),wood);
                foreach(float x in new[]{-.18f,.18f})Box(chair,"Chair stretcher",new Vector3(x,.19f,0),new Vector3(.025f,.025f,.34f),wood);
            }
            public void Clock(Transform table)
            {
                var t=Group("Paused 10+0 chess clock",new Vector3(.345f,.793f,0),Quaternion.Euler(0,90,0),table);
                var housing=Material("Tournament clock burgundy shell",new Color(.30f,.082f,.068f));housing.SetFloat("_Glossiness",.27f);
                var rubber=Material("Clock recess and rubber foot",new Color(.018f,.021f,.022f));
                var ivory=Material("Clock ivory seesaw",new Color(.86f,.89f,.88f));
                var blue=Material("Clock blue control keys",new Color(.065f,.16f,.55f));
                blue.EnableKeyword("_EMISSION");blue.SetColor("_EmissionColor",new Color(.003f,.008f,.025f));
                var symbols=Material("Clock printed key symbols",new Color(.78f,.82f,.81f));
                var lcd=Material("Clock olive LCD",new Color(.70f,.75f,.53f));
                lcd.EnableKeyword("_EMISSION");lcd.SetColor("_EmissionColor",new Color(.035f,.040f,.024f));
                var ink=Material("Clock active LCD segments",new Color(.008f,.017f,.010f));
                RoundedBox(t,"Rubber plinth",new Vector3(0,.003f,0),new Vector3(.231f,.006f,.083f),.002f,rubber);
                ClockShell(t,housing,rubber);
                // The shell itself is tapered. Only its planar front inserts follow the face slope.
                var face=Group("Sloping display and controls",new Vector3(0,.054f,-.0378267f),Quaternion.Euler(20.4723f,0,0),t);
                RoundedBox(face,"Inset burgundy display surround",new Vector3(0,.014f,-.0015f),new Vector3(.224f,.052f,.005f),.002f,housing);
                RoundedBox(face,"Display gasket",new Vector3(0,.014f,-.0043f),new Vector3(.217f,.045f,.002f),.001f,rubber);
                RoundedBox(face,"Continuous LCD glass",new Vector3(0,.014f,-.0055f),new Vector3(.211f,.040f,.001f),.0004f,lcd);
                Box(face,"LCD centre separator",new Vector3(0,.014f,-.0062f),new Vector3(.0005f,.036f,.0002f),ink);
                DigitalTime(face,"09:35",new Vector3(-.054f,.014f,-.0063f),ink);
                DigitalTime(face,"08:41",new Vector3(.054f,.014f,-.0063f),ink);
                // Four recessed front keys: minus, plus, start/pause and confirm/settings.
                float[] keyX={-.084f,-.037f,.024f,.084f};float[] keyWidth={.044f,.047f,.072f,.044f};
                RoundedBox(face,"Control row recess",new Vector3(0,-.028f,-.001f),new Vector3(.222f,.016f,.004f),.0015f,rubber);
                for(int i=0;i<4;i++)
                {
                    RoundedBox(face,"Blue front control key",new Vector3(keyX[i],-.028f,-.003f),new Vector3(keyWidth[i]-.001f,.012f,.004f),.0015f,blue);
                    var key=Group("Control key icon",new Vector3(keyX[i],-.028f,-.0053f),Quaternion.identity,face);
                    if(i==0||i==1)
                    {
                        IconPath(key,new[]{new Vector2(-.004f,0),new Vector2(.004f,0)},symbols);
                        if(i==1)IconPath(key,new[]{new Vector2(0,-.0035f),new Vector2(0,.0035f)},symbols);
                    }
                    else if(i==2)
                    {
                        IconPath(key,new[]{new Vector2(-.006f,-.003f),new Vector2(-.006f,.003f),new Vector2(-.001f,0),new Vector2(-.006f,-.003f)},symbols);
                        foreach(float x in new[]{.003f,.006f})IconPath(key,new[]{new Vector2(x,-.003f),new Vector2(x,.003f)},symbols);
                    }
                    else IconPath(key,new[]{new Vector2(-.004f,0),new Vector2(-.001f,-.0025f),new Vector2(.0045f,.003f)},symbols);
                }
                // The full top opening has a dark floor and inner walls; the depressed end enters it.
                var rocker=Group("Seesaw seated inside top opening",new Vector3(0,.103f,.0135f),Quaternion.Euler(0,0,-3),t);
                ClockPaddle(rocker,ivory);
                RoundedBox(rocker,"Moulded centre pivot ridge",new Vector3(0,.003f,0),new Vector3(.013f,.018f,.041f),.005f,ivory);
                var hit=t.gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,.058f,0);hit.size=new Vector3(.25f,.12f,.108f);
                var interaction=t.gameObject.AddComponent<StationInteractable>();interaction.action=RoomAction.FocusChess;interaction.displayName="Недоигранная партия";interaction.prompt="Нажмите, чтобы осмотреть";
            }
            private void IconPath(Transform parent,Vector2[] points,Material material)
            {
                for(int i=1;i<points.Length;i++)
                {
                    var d=points[i]-points[i-1];var mid=(points[i]+points[i-1])*.5f;
                    var line=Box(parent,"Printed control stroke",new Vector3(mid.x,mid.y,0),new Vector3(d.magnitude,.00065f,.00015f),material);
                    line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                }
            }
            private static Vector3[] ClockRing(float y,float halfWidth,float front,float back,float radius)
            {
                const int arcSteps=8;var points=new Vector3[arcSteps*4];
                for(int corner=0;corner<4;corner++)for(int k=0;k<arcSteps;k++)
                {
                    float a=(corner*90f+k*90f/arcSteps)*Mathf.Deg2Rad;
                    float cx=(corner==0||corner==3)?halfWidth-radius:-halfWidth+radius;
                    float cz=(corner<2)?back-radius:front+radius;
                    points[corner*arcSteps+k]=new Vector3(cx+Mathf.Cos(a)*radius,y,cz+Mathf.Sin(a)*radius);
                }
                return points;
            }
            private void ClockMesh(Transform parent,string name,List<Vector3> vertices,List<int> triangles,Material material)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();owned.Add(mesh);
                var go=Group(name,Vector3.zero,Quaternion.identity,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            private static void RingStrip(List<int> triangles,int a,int b,int count,bool reverse=false)
            {
                for(int i=0;i<count;i++){int j=(i+1)%count;if(reverse)triangles.AddRange(new[]{a+i,a+j,b+i,a+j,b+j,b+i});else triangles.AddRange(new[]{a+i,b+i,a+j,a+j,b+i,b+j});}
            }
            private void ClockShell(Transform parent,Material shell,Material well)
            {
                const int n=32;var v=new List<Vector3>();var tris=new List<int>();
                v.AddRange(ClockRing(.006f,.120f,-.054f,.039f,.009f));
                v.AddRange(ClockRing(.012f,.124f,-.0535067f,.042f,.011f));
                v.AddRange(ClockRing(.083f,.119f,-.027f,.047f,.009f));
                v.AddRange(ClockRing(.108f,.111f,-.017f,.043f,.010f));
                for(int level=0;level<3;level++)RingStrip(tris,level*n,(level+1)*n,n);
                v.AddRange(ClockRing(.108f,.102f,-.010f,.037f,.007f));
                // Top is an annulus, not a solid lid underneath the paddle.
                RingStrip(tris,3*n,4*n,n);
                ClockMesh(parent,"Tapered burgundy shell with open top",v,tris,shell);
                var cavity=new List<Vector3>();var walls=new List<int>();
                cavity.AddRange(ClockRing(.108f,.102f,-.010f,.037f,.007f));
                cavity.AddRange(ClockRing(.081f,.102f,-.010f,.037f,.007f));
                RingStrip(walls,0,n,n);
                int centre=cavity.Count;cavity.Add(new Vector3(0,.081f,.0135f));
                for(int i=0;i<n;i++)walls.AddRange(new[]{centre,n+(i+1)%n,n+i});
                ClockMesh(parent,"Dark recessed paddle well and inner walls",cavity,walls,well);
            }
            private void ClockPaddle(Transform parent,Material material)
            {
                const int n=32;var v=new List<Vector3>();var tris=new List<int>();
                v.AddRange(ClockRing(-.006f,.098f,-.020f,.020f,.005f));
                v.AddRange(ClockRing(.004f,.097f,-.018f,.018f,.006f));
                v.AddRange(ClockRing(.007f,.095f,-.015f,.016f,.007f));
                RingStrip(tris,0,n,n);RingStrip(tris,n,2*n,n);
                int top=v.Count;v.Add(new Vector3(0,.007f,0));int bottom=v.Count;v.Add(new Vector3(0,-.006f,0));
                for(int i=0;i<n;i++){tris.AddRange(new[]{top,2*n+(i+1)%n,2*n+i});tris.AddRange(new[]{bottom,i,(i+1)%n});}
                ClockMesh(parent,"Chamfered ivory paddle with sloping edges",v,tris,material);
            }
            private void DigitalTime(Transform parent,string value,Vector3 position,Material ink)
            {
                var t=Group("Seven segment time "+value,position,Quaternion.identity,parent);
                string[] segments={"abcdef","bc","abdeg","abcdg","bcfg","acdfg","acdefg","abc","abcdefg","abcdfg"};
                float cursor=-.042f;
                foreach(char c in value)
                {
                    if(c==':')
                    {
                        foreach(float y in new[]{-.005f,.005f})Box(t,"LCD colon",new Vector3(cursor+.004f,y,0),new Vector3(.0025f,.0025f,.0003f),ink);
                        cursor+=.008f;continue;
                    }
                    float x=cursor+.0095f;cursor+=.019f;
                    Vector2[] centers={new Vector2(0,.014f),new Vector2(.007f,.007f),new Vector2(.007f,-.007f),new Vector2(0,-.014f),new Vector2(-.007f,-.007f),new Vector2(-.007f,.007f),Vector2.zero};
                    for(int i=0;i<7;i++)
                    {
                        if(segments[c-'0'].IndexOf((char)('a'+i))<0)continue;
                        bool vertical=i==1||i==2||i==4||i==5;
                        var segment=Group("LCD segment",new Vector3(x+centers[i].x,centers[i].y,0),Quaternion.Euler(0,0,vertical?90:0),t);
                        float length=vertical?.011f:.012f,thickness=.0023f;
                        Vector3[] vertices={new Vector3(-length*.5f,0,0),new Vector3(-length*.5f+thickness*.5f,-thickness*.5f,0),new Vector3(length*.5f-thickness*.5f,-thickness*.5f,0),new Vector3(length*.5f,0,0),new Vector3(length*.5f-thickness*.5f,thickness*.5f,0),new Vector3(-length*.5f+thickness*.5f,thickness*.5f,0)};
                        var mesh=new Mesh{name="LCD tapered segment"};mesh.vertices=vertices;mesh.triangles=new[]{0,2,1,0,3,2,0,4,3,0,5,4};mesh.RecalculateNormals();owned.Add(mesh);
                        segment.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;segment.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ink;
                    }
                }
            }
            private void RoundedBox(Transform parent,string name,Vector3 position,Vector3 size,float radius,Material material)
            {
                const int steps=10;var vertices=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();
                Vector3[] ns={Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down};
                Vector3[] us={Vector3.right,Vector3.left,Vector3.back,Vector3.forward,Vector3.right,Vector3.right};
                Vector3[] vs={Vector3.up,Vector3.up,Vector3.up,Vector3.up,Vector3.back,Vector3.forward};
                var half=size*.5f;radius=Mathf.Min(radius,half.x,half.y,half.z);var inner=half-Vector3.one*radius;
                for(int face=0;face<6;face++)
                {
                    int start=vertices.Count;
                    for(int y=0;y<=steps;y++)for(int x=0;x<=steps;x++)
                    {
                        var p=Vector3.Scale(ns[face],half)+Vector3.Scale(us[face],half)*(2f*x/steps-1)+Vector3.Scale(vs[face],half)*(2f*y/steps-1);
                        var q=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                        var n=(p-q).normalized;vertices.Add(q+n*radius);normals.Add(n);
                        if(x==steps||y==steps)continue;int a=start+y*(steps+1)+x,b=a+1,c=a+steps+1,d=c+1;indices.AddRange(new[]{a,b,c,b,d,c});
                    }
                }
                var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(indices,0);owned.Add(mesh);
                var go=Group(name,position,Quaternion.identity,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            public void Lamp(Transform lamp,Material metal)
            {
                Round(lamp,"Weighted lamp foot",new Vector3(0,.008f,0),new Vector3(.12f,.008f,.12f),metal,PrimitiveType.Cylinder);
                Round(lamp,"Lamp stem",new Vector3(0,.19f,0),new Vector3(.012f,.185f,.012f),metal,PrimitiveType.Cylinder);
                var lining=Material("Reading shade ivory inner enamel",new Color(.72f,.70f,.59f));
                var profile=new[]{new Vector2(0,.379f),new Vector2(.025f,.379f),new Vector2(.035f,.373f),new Vector2(.042f,.360f),new Vector2(.055f,.342f),new Vector2(.074f,.315f),new Vector2(.091f,.292f),new Vector2(.092f,.286f),new Vector2(.089f,.282f),new Vector2(.086f,.286f),new Vector2(.086f,.291f),new Vector2(.070f,.313f),new Vector2(.050f,.340f),new Vector2(.036f,.357f),new Vector2(.030f,.369f),new Vector2(.023f,.373f),new Vector2(0,.373f)};
                const int n=48;var vertices=new Vector3[n*profile.Length];var outer=new List<int>();var inner=new List<int>();
                for(int j=0;j<profile.Length;j++)for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.PI*2/n;vertices[j*n+i]=new Vector3(Mathf.Cos(angle)*profile[j].x,profile[j].y,Mathf.Sin(angle)*profile[j].x);
                    if(j==0)continue;int a=(j-1)*n+i,b=(j-1)*n+(i+1)%n,c=j*n+i,d=j*n+(i+1)%n;
                    (j<=9?outer:inner).AddRange(new[]{a,b,c,b,d,c});
                }
                var all=new Mesh{name="Closed shade normal surface"};all.vertices=vertices;var complete=new List<int>(outer);complete.AddRange(inner);all.SetTriangles(complete,0);all.RecalculateNormals();owned.Add(all);
                for(int side=0;side<2;side++)
                {
                    var mesh=new Mesh{name=side==0?"Closed curved enamel shade":"Shade inner lining"};mesh.vertices=vertices;mesh.normals=all.normals;mesh.SetTriangles(side==0?outer:inner,0);owned.Add(mesh);
                    var shade=new GameObject(mesh.name);shade.transform.SetParent(lamp,false);shade.AddComponent<MeshFilter>().sharedMesh=mesh;shade.AddComponent<MeshRenderer>().sharedMaterial=side==0?metal:lining;
                }
                Round(lamp,"Shade top retaining cap",new Vector3(0,.383f,0),new Vector3(.025f,.004f,.025f),metal,PrimitiveType.Cylinder);
                var bulb=Material("Reading lamp warm bulb",new Color(1,.75f,.36f));bulb.EnableKeyword("_EMISSION");bulb.SetColor("_EmissionColor",new Color(1,.6f,.2f)*2);
                Round(lamp,"Reading lamp bulb",new Vector3(0,.29f,0),new Vector3(.027f,.025f,.027f),bulb,PrimitiveType.Sphere);
                var lightGo=new GameObject("Chess reading light");lightGo.transform.SetParent(lamp,false);lightGo.transform.localPosition=new Vector3(0,.275f,0);
                var light=lightGo.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.78f,.49f);light.intensity=.9f;light.range=1.5f;light.shadows=LightShadows.Soft;light.shadowNearPlane=.03f;light.renderMode=LightRenderMode.ForcePixel;
            }
            public void Photo(string name,string texture,Vector3 position,Quaternion rotation,float width,float height,Material frame,Material paper,RoomAction action,string title,bool standing)
            {
                var t=Group(name,position,rotation);
                Box(t,"Frame backing",Vector3.zero,new Vector3(width+.032f,height+.032f,.018f),frame);
                Box(t,"Photo mount",new Vector3(0,0,-.010f),new Vector3(width+.010f,height+.010f,.002f),paper);
                var print=Material(name+" print",Color.white);print.mainTexture=Resources.Load<Texture2D>("Art/"+texture);
                // A baked diffuse fill keeps paper legible in this room's heavily simplified bounce lighting.
                // It illuminates no neighbouring surfaces and does not replace direct lighting.
                print.SetTexture("_EmissionMap",print.mainTexture);print.SetColor("_EmissionColor",new Color(.5f,.5f,.5f));
                print.EnableKeyword("_EMISSION");print.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                // Quad faces local -Z, as do the existing wall documents. Lit and depth tested.
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Photographic print";go.transform.SetParent(t,false);go.transform.localPosition=new Vector3(0,0,-.0112f);go.transform.localScale=new Vector3(width,height,1);go.GetComponent<Renderer>().sharedMaterial=print;Object.Destroy(go.GetComponent<Collider>());
                if(standing){var support=Box(t,"Folding frame stand",new Vector3(0,-height*.22f,.052f),new Vector3(width*.45f,height*.54f,.012f),frame);support.localRotation=Quaternion.Euler(-25,0,0);}
                Hit(t,new Vector3(0,0,-.013f),new Vector3(width+.033f,height+.033f,.025f),action,title);
            }
            public void Hit(Transform t,Vector3 center,Vector3 size,RoomAction action,string title)
            {var c=t.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;var i=t.gameObject.AddComponent<StationInteractable>();i.action=action;i.displayName=title;i.prompt="Нажмите, чтобы осмотреть";}
            public void Combine()
            {
                var groups=new Dictionary<Material,List<MeshFilter>>();
                foreach(var f in root.GetComponentsInChildren<MeshFilter>()){var m=f.GetComponent<MeshRenderer>().sharedMaterial;if(!groups.TryGetValue(m,out var list)){list=new List<MeshFilter>();groups.Add(m,list);}list.Add(f);}
                foreach(var pair in groups){var instances=new CombineInstance[pair.Value.Count];for(int i=0;i<instances.Length;i++)instances[i]=new CombineInstance{mesh=pair.Value[i].sharedMesh,transform=root.worldToLocalMatrix*pair.Value[i].transform.localToWorldMatrix};var mesh=new Mesh{name=pair.Key.name+" combined",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(instances);owned.Add(mesh);var go=new GameObject(mesh.name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;foreach(var f in pair.Value)f.GetComponent<MeshRenderer>().enabled=false;}
            }
        }
    }
}

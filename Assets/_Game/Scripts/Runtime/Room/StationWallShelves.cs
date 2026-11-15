using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Wall-mounted station storage. Builds once; no story clues or frame updates.</summary>
    public static class StationWallShelves
    {
        public static void Prepare(Transform room,List<Object> owned)
        {
            var obsolete=room.Find("Room props/Bookshelf");if(obsolete!=null)obsolete.gameObject.SetActive(false);
            if(room.Find("Station wall shelves")!=null)return;
            var b=new Builder(room,owned);
            b.Build();b.Combine();
        }

        private sealed class Builder
        {
            private readonly Transform root;
            private readonly List<Object> owned;
            private readonly Material wood,steel,metal,dark,paper,ink,olive,cloth,tape;
            public Builder(Transform room,List<Object> assets)
            {
                owned=assets;root=new GameObject("Station wall shelves").transform;root.SetParent(room,false);
                var wall=room.Find("Architecture/Left wall");
                float wallFace=wall!=null?room.InverseTransformPoint(wall.GetComponent<Renderer>().bounds.center+Vector3.right*wall.GetComponent<Renderer>().bounds.extents.x).x:-3.475f;
                root.localPosition=new Vector3(wallFace,0,2.0f);root.localRotation=Quaternion.Euler(0,-90,0);
                wood=Mat("Shelf dark walnut",new Color(.24f,.16f,.09f),0,.24f,true);
                steel=Mat("Shelf enamel steel",new Color(.12f,.16f,.16f),.45f,.25f);
                metal=Mat("Shelf brushed hardware",new Color(.38f,.40f,.37f),.75f,.32f);
                dark=Mat("Shelf rubber and cable",new Color(.023f,.029f,.027f),0,.19f);
                paper=Mat("Shelf aged paper",new Color(.70f,.69f,.56f),0,.08f);
                ink=Mat("Shelf printed ink",new Color(.055f,.08f,.075f),0,.08f);
                olive=Mat("Shelf instrument olive enamel",new Color(.22f,.27f,.23f),.25f,.28f);
                cloth=Mat("Shelf canvas gloves",new Color(.31f,.29f,.22f),0,.08f);
                tape=Mat("Shelf cloth tape",new Color(.39f,.36f,.25f),0,.06f);
            }
            private Material Mat(string name,Color color,float metallic=0,float gloss=.2f,bool grain=false)
            {
                var m=new Material(Shader.Find("Signal/Surface")){name=name,color=color};m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",gloss);m.SetFloat("_SurfaceKind",grain?1:0);owned.Add(m);return m;
            }
            private Transform Group(Transform parent,string name,Vector3 position,Quaternion rotation)
            {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;t.localRotation=rotation;return t;}
            private Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material mat,float bevel=0,bool flushBack=false)
            {
                if(bevel<=0){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;Object.Destroy(go.GetComponent<Collider>());return go.transform;}
                var mesh=BevelBox(size,Mathf.Min(bevel,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.4f),flushBack);return Mesh(parent,name,position,mesh,mat);
            }
            private Transform Mesh(Transform parent,string name,Vector3 position,Mesh mesh,Material mat)
            {mesh.name=name;owned.Add(mesh);var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;return go.transform;}
            private Transform Cylinder(Transform parent,string name,Vector3 pos,float radius,float height,Material mat,Quaternion rotation)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=rotation;go.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);go.GetComponent<Renderer>().sharedMaterial=mat;Object.Destroy(go.GetComponent<Collider>());return go.transform;
            }
            private void Screw(Transform parent,Vector3 center,float radius=.003f)
            {
                Cylinder(parent,"Recessed fixing screw",center,radius,.0025f,metal,Quaternion.Euler(90,0,0));
                Box(parent,"Screw slot",center+Vector3.back*.0014f,new Vector3(radius*1.35f,.0008f,.0004f),dark);
            }
            private void Label(Transform parent,string name,string value,Vector3 pos,Vector2 maximum,float height=.015f,Color? color=null)
            {
                var t=Group(parent,name,pos,Quaternion.identity);var text=t.gameObject.AddComponent<TextMesh>();text.font=Resources.Load<Font>("Fonts/DejaVuSansMono");text.fontSize=64;text.characterSize=height*.25f;text.text=value;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color??new Color(.09f,.12f,.10f);t.GetComponent<Renderer>().sharedMaterial=text.font.material;LocalizedWorldLabel.Fit(text,maximum);
            }
            public void Build()
            {
                foreach(float x in new[]{-.63f,.63f})
                {
                    Box(root,"Wall mounting rail",new Vector3(x,2.12f,-.016f),new Vector3(.038f,1.85f,.032f),steel,.003f);
                    foreach(float y in new[]{1.27f,1.78f,2.39f,2.97f})Screw(root,new Vector3(x,y,-.034f),.005f);
                    for(float y=1.37f;y<2.95f;y+=.09f)Box(root,"Rail adjustment slot",new Vector3(x,y,-.0325f),new Vector3(.009f,.022f,.001f),dark);
                }
                for(int i=0;i<3;i++)
                {
                    float y=1.52f+i*.60f;
                    var shelf=Group(root,"Shelf level "+i,new Vector3(0,y,0),Quaternion.identity);
                    var board=Box(shelf,"Solid walnut shelf",new Vector3(0,0,-.205f),new Vector3(1.82f,.032f,.410f),wood,.004f,true);
                    board.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.82f,.032f,.410f);
                    Box(shelf,"Flush wall support cleat",new Vector3(0,-.046f,-.018f),new Vector3(1.82f,.060f,.038f),wood);
                    foreach(float x in new[]{-.63f,.63f})
                    {
                        Box(shelf,"Bracket vertical leg",new Vector3(x,-.125f,-.045f),new Vector3(.030f,.235f,.022f),steel,.002f);
                        Box(shelf,"Bracket support arm",new Vector3(x,-.028f,-.205f),new Vector3(.030f,.024f,.35f),steel,.002f);
                        Tube(shelf,"Bracket diagonal brace",new[]{new Vector3(x,-.224f,-.057f),new Vector3(x,-.050f,-.353f)},.009f,steel);
                        Screw(shelf,new Vector3(x,-.17f,-.058f),.004f);
                        foreach(float z in new[]{-.10f,-.31f})Cylinder(shelf,"Underside shelf bolt",new Vector3(x,-.0405f,z),.004f,.003f,metal,Quaternion.identity);
                    }
                }
                Archive(2.736f);Equipment(2.136f);DailyItems(1.536f);WallDetails();
                var hit=root.gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,2.12f,-.00025f);hit.size=new Vector3(1.84f,1.90f,.0005f);
                var interaction=root.gameObject.AddComponent<StationInteractable>();interaction.action=RoomAction.FocusStationShelves;interaction.displayName="Полки · архив и оборудование";interaction.prompt="Нажмите, чтобы осмотреть";
            }
            private void Archive(float top)
            {
                var blue=Mat("Archive faded blue cloth",new Color(.13f,.20f,.25f));var ochre=Mat("Archive ochre cloth",new Color(.35f,.30f,.18f));var grey=Mat("Archive grey cloth",new Color(.25f,.28f,.26f));
                for(int i=0;i<7;i++)
                {
                    var folder=Group(root,"Archive ring binder "+i,new Vector3(-.77f+i*.094f,top,0),Quaternion.identity);var mat=i%3==0?blue:i%3==1?grey:ochre;float h=.285f+i%3*.012f;
                    foreach(float x in new[]{-.036f,.036f})Box(folder,"Binder stiff cover",new Vector3(x,h*.5f,-.165f),new Vector3(.003f,h,.27f),mat,.0008f);
                    Mesh(folder,"Spine with real finger hole",Vector3.zero,Spine(.069f,h,.046f,.012f,-.301f,.004f),mat);
                    var grommet=Group(folder,"Finger hole metal eyelet",new Vector3(0,.046f,-.302f),Quaternion.Euler(90,0,0));
                    Lathe(grommet,"Hollow binder eyelet",new[]{new Vector2(.012f,-.0015f),new Vector2(.0145f,-.0015f),new Vector2(.0145f,.0015f),new Vector2(.012f,.0015f),new Vector2(.012f,-.0015f)},metal);
                    Box(folder,"Recessed paper block",new Vector3(0,.075f+(h-.093f)*.5f,-.156f),new Vector3(.057f,h-.093f,.224f),paper);
                    Box(folder,"Spine label holder",new Vector3(0,h*.65f,-.305f),new Vector3(.055f,.125f,.002f),metal,.0005f);
                    Box(folder,"Spine paper label",new Vector3(0,h*.65f,-.3063f),new Vector3(.048f,.116f,.0006f),paper);
                    Label(folder,"Archive year",(1986+i).ToString(),new Vector3(0,h*.65f,-.307f),new Vector2(.040f,.018f),.012f);
                    foreach(float dy in new[]{-.034f,.029f})Box(folder,"Label type line",new Vector3(0,h*.65f+dy,-.3071f),new Vector3(.028f,.0012f,.0004f),ink);
                }
                var end=Group(root,"Archive bookend",new Vector3(-.13f,top,0),Quaternion.identity);
                Box(end,"Bookend upright",new Vector3(0,.094f,-.17f),new Vector3(.008f,.18f,.23f),steel,.002f);Box(end,"Bookend foot",new Vector3(.035f,.003f,-.17f),new Vector3(.08f,.006f,.23f),steel,.001f);
                for(int i=0;i<3;i++)
                {
                    var book=Group(root,"Technical manual "+i,new Vector3(.37f,top+i*.026f,-.19f),Quaternion.Euler(0,i==1?4:0,0));
                    Box(book,"Bound paper pages",new Vector3(0,.012f,0),new Vector3(.29f,.018f,.22f),paper);
                    foreach(float y in new[]{.001f,.024f})Box(book,"Manual board cover",new Vector3(0,y,0),new Vector3(.306f,.003f,.23f),i==1?ochre:blue,.0008f);
                    Box(book,"Manual cloth spine",new Vector3(0,.012f,-.114f),new Vector3(.306f,.023f,.006f),i==1?ochre:blue,.001f);
                    Label(book,"Technical manual title",i==0?"СВЯЗЬ":i==1?"ЭЛЕКТРОТЕХНИКА":"МЕТЕО",new Vector3(0,.012f,-.118f),new Vector2(.26f,.013f),.011f,new Color(.66f,.65f,.52f));
                }
            }
            private void Equipment(float top)
            {
                var unit=Group(root,"Line test instrument",new Vector3(-.44f,top,-.04f),Quaternion.identity);
                foreach(float x in new[]{-.175f,.175f})foreach(float z in new[]{-.035f,-.22f})Cylinder(unit,"Instrument rubber foot",new Vector3(x,.007f,z),.014f,.014f,dark,Quaternion.identity);
                Box(unit,"Rounded instrument enclosure",new Vector3(0,.144f,-.13f),new Vector3(.46f,.26f,.26f),olive,.015f);
                Box(unit,"Inset front bezel",new Vector3(0,.145f,-.263f),new Vector3(.427f,.23f,.008f),steel,.004f);
                Box(unit,"Instrument face plate",new Vector3(0,.145f,-.268f),new Vector3(.410f,.214f,.003f),paper,.001f);
                Box(unit,"Meter black surround",new Vector3(-.083f,.161f,-.271f),new Vector3(.235f,.131f,.007f),dark,.006f);
                Box(unit,"Meter ivory dial",new Vector3(-.083f,.161f,-.275f),new Vector3(.219f,.114f,.002f),paper,.002f);
                for(int i=0;i<17;i++)
                {
                    float a=Mathf.Lerp(35,145,i/16f)*Mathf.Deg2Rad;var p=new Vector3(-.083f+Mathf.Cos(a)*.089f,.126f+Mathf.Sin(a)*.080f,-.277f);
                    var tick=Box(unit,"Meter engraved scale tick",p,new Vector3(.0012f,i%4==0?.012f:.006f,.0005f),ink);tick.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
                }
                Tube(unit,"Meter pointer",new[]{new Vector3(-.083f,.126f,-.279f),new Vector3(-.119f,.202f,-.279f)},.001f,ink);
                Cylinder(unit,"Pointer spindle",new Vector3(-.083f,.126f,-.280f),.004f,.002f,metal,Quaternion.Euler(90,0,0));
                Label(unit,"Meter units","мА",new Vector3(-.083f,.111f,-.280f),new Vector2(.031f,.009f),.009f);
                for(int i=0;i<5;i++){float a=Mathf.Lerp(145,35,i/4f)*Mathf.Deg2Rad;Label(unit,"Meter scale number",(i*10).ToString(),new Vector3(-.083f+Mathf.Cos(a)*.069f,.126f+Mathf.Sin(a)*.060f,-.279f),new Vector2(.018f,.010f),.009f);}
                foreach(float y in new[]{.110f,.204f})Knob(unit,new Vector3(.133f,y,-.280f),.022f);
                Label(unit,"Instrument title","КОНТРОЛЬ ЛИНИИ",new Vector3(-.035f,.067f,-.271f),new Vector2(.27f,.014f),.012f);
                foreach(float x in new[]{-.194f,.194f})foreach(float y in new[]{.051f,.240f})Screw(unit,new Vector3(x,y,-.2715f));
                for(int i=0;i<6;i++)Box(unit,"Side ventilation slot",new Vector3(-.231f,.16f,-.06f-i*.027f),new Vector3(.001f,.065f,.008f),dark);
                Tube(unit,"Curved instrument carrying handle",new[]{new Vector3(-.10f,.276f,-.13f),new Vector3(-.10f,.306f,-.13f),new Vector3(-.090f,.316f,-.13f),new Vector3(.090f,.316f,-.13f),new Vector3(.10f,.306f,-.13f),new Vector3(.10f,.276f,-.13f)},.007f,metal);
                var radio=Group(root,"Spare handheld radio",new Vector3(.19f,top,-.21f),Quaternion.Euler(0,-7,0));
                Box(radio,"Handheld radio body",new Vector3(0,.111f,0),new Vector3(.105f,.218f,.073f),olive,.009f);
                Box(radio,"Radio battery seam",new Vector3(0,.032f,0),new Vector3(.106f,.002f,.074f),dark);
                for(int i=0;i<6;i++)Box(radio,"Recessed speaker grille",new Vector3(0,.087f+i*.012f,-.037f),new Vector3(.065f,.004f,.001f),dark);
                Box(radio,"Handheld channel window",new Vector3(0,.181f,-.037f),new Vector3(.065f,.024f,.0015f),dark,.0005f);
                Label(radio,"Handheld channel","01",new Vector3(0,.181f,-.038f),new Vector2(.035f,.018f),.014f,new Color(.48f,.56f,.43f));
                Cylinder(radio,"Antenna strain relief",new Vector3(-.029f,.228f,0),.009f,.018f,dark,Quaternion.identity);
                Cylinder(radio,"Flexible whip antenna",new Vector3(-.029f,.319f,0),.004f,.17f,dark,Quaternion.identity);
                Cylinder(radio,"Channel selector",new Vector3(.027f,.224f,0),.012f,.018f,dark,Quaternion.identity);
                var box=Group(root,"Lidded spare parts box",new Vector3(.59f,top,-.19f),Quaternion.identity);
                Box(box,"Parts box base",new Vector3(0,.055f,0),new Vector3(.27f,.104f,.25f),steel,.007f);
                Box(box,"Parts box lid",new Vector3(0,.114f,0),new Vector3(.282f,.012f,.262f),olive,.004f);
                Box(box,"Parts box label",new Vector3(0,.065f,-.126f),new Vector3(.16f,.040f,.001f),paper);
                Label(box,"Parts box caption","ЗИП",new Vector3(0,.065f,-.127f),new Vector2(.14f,.027f),.021f);
                Box(box,"Parts box latch",new Vector3(0,.106f,-.132f),new Vector3(.023f,.035f,.009f),metal,.002f);
                foreach(float x in new[]{-.085f,.085f})Cylinder(box,"Parts box rear hinge",new Vector3(x,.109f,.128f),.004f,.035f,metal,Quaternion.Euler(0,0,90));
            }
            private void Knob(Transform parent,Vector3 p,float radius)
            {
                Cylinder(parent,"Knob metal washer",p,radius*1.12f,.002f,metal,Quaternion.Euler(90,0,0));
                Cylinder(parent,"Knurled knob",p+Vector3.back*.010f,radius,.019f,dark,Quaternion.Euler(90,0,0));
                for(int i=0;i<16;i++){float a=i*Mathf.PI/8;Cylinder(parent,"Knob grip flute",p+new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.01f),.0012f,.016f,steel,Quaternion.Euler(90,0,0));}
                Box(parent,"Knob position mark",p+new Vector3(0,radius*.57f,-.020f),new Vector3(.002f,radius*.50f,.0005f),paper);
            }
            private void DailyItems(float top)
            {
                var thermos=Group(root,"Metal vacuum flask",new Vector3(-.73f,top,-.19f),Quaternion.identity);
                Lathe(thermos,"Thermos rounded body",new[]{new Vector2(0,0),new Vector2(.042f,0),new Vector2(.046f,.008f),new Vector2(.046f,.238f),new Vector2(.040f,.251f),new Vector2(.032f,.261f),new Vector2(.032f,.273f),new Vector2(0,.273f)},olive);
                Lathe(thermos,"Thermos rubber foot",new[]{new Vector2(0,0),new Vector2(.047f,0),new Vector2(.047f,.013f),new Vector2(0,.013f)},dark);
                Lathe(thermos,"Thermos cup lid",new[]{new Vector2(0,.274f),new Vector2(.042f,.274f),new Vector2(.043f,.278f),new Vector2(.043f,.326f),new Vector2(.039f,.333f),new Vector2(0,.333f)},metal);
                Lathe(thermos,"Thermos lid seal",new[]{new Vector2(.031f,.269f),new Vector2(.041f,.269f),new Vector2(.041f,.273f),new Vector2(.031f,.273f)},dark);
                var gloves=Group(root,"Pair of work gloves",new Vector3(-.37f,top,-.22f),Quaternion.Euler(0,-13,0));
                Glove(gloves,Vector3.zero,Quaternion.identity);Glove(gloves,new Vector3(.065f,.016f,.025f),Quaternion.Euler(0,17,0));
                var torch=Group(root,"Spare flashlight",new Vector3(.035f,top+.035f,-.105f),Quaternion.Euler(-90,0,-7));
                Lathe(torch,"Flashlight grip and head",new[]{new Vector2(0,0),new Vector2(.021f,0),new Vector2(.023f,.007f),new Vector2(.023f,.145f),new Vector2(.030f,.164f),new Vector2(.034f,.178f),new Vector2(.034f,.214f),new Vector2(.030f,.219f),new Vector2(.026f,.213f),new Vector2(.026f,.197f),new Vector2(0,.197f)},steel);
                for(int i=0;i<5;i++)Lathe(torch,"Flashlight grip ring",new[]{new Vector2(.023f,.029f+i*.021f),new Vector2(.0245f,.029f+i*.021f),new Vector2(.0245f,.035f+i*.021f),new Vector2(.023f,.035f+i*.021f)},dark);
                Cylinder(torch,"Flashlight recessed lens",new Vector3(0,.201f,0),.025f,.002f,metal,Quaternion.identity);
                Cylinder(torch,"Flashlight dark bulb",new Vector3(0,.203f,0),.006f,.003f,dark,Quaternion.identity);
                Box(torch,"Flashlight slide switch",new Vector3(0,.105f,-.023f),new Vector3(.014f,.027f,.004f),dark,.001f);
                var tin=Group(root,"Personal utility tin",new Vector3(.49f,top,-.22f),Quaternion.Euler(0,4,0));
                Box(tin,"Tin rounded base",new Vector3(0,.039f,0),new Vector3(.25f,.074f,.19f),metal,.009f);
                Box(tin,"Tin rolled lid",new Vector3(0,.080f,0),new Vector3(.258f,.011f,.198f),steel,.004f);
                Box(tin,"Tin clasp",new Vector3(0,.066f,-.101f),new Vector3(.027f,.034f,.008f),metal,.002f);
                foreach(float x in new[]{-.079f,.079f})Cylinder(tin,"Tin back hinge",new Vector3(x,.075f,.098f),.0035f,.031f,metal,Quaternion.Euler(0,0,90));
            }
            private void Glove(Transform parent,Vector3 p,Quaternion rotation)
            {
                var glove=Group(parent,"Canvas work glove",p,rotation);
                var outline=new[]{new Vector2(-.038f,-.090f),new Vector2(.038f,-.090f),new Vector2(.040f,-.040f),new Vector2(.069f,-.004f),new Vector2(.074f,.022f),new Vector2(.065f,.030f),new Vector2(.047f,.010f),new Vector2(.037f,.006f),new Vector2(.038f,.064f),new Vector2(.027f,.074f),new Vector2(.019f,.066f),new Vector2(.018f,.023f),new Vector2(.013f,.084f),new Vector2(.003f,.092f),new Vector2(-.005f,.084f),new Vector2(-.006f,.025f),new Vector2(-.014f,.078f),new Vector2(-.024f,.082f),new Vector2(-.030f,.073f),new Vector2(-.028f,.019f),new Vector2(-.036f,.059f),new Vector2(-.045f,.059f),new Vector2(-.049f,.048f),new Vector2(-.040f,-.025f)};
                Mesh(glove,"Sewn glove silhouette",new Vector3(0,.008f,0),Extrude(outline,.014f),cloth);
                Box(glove,"Glove knitted cuff",new Vector3(0,.010f,-.075f),new Vector3(.079f,.020f,.036f),cloth,.006f);
                for(int i=0;i<8;i++)Box(glove,"Cuff rib stitch",new Vector3(-.033f+i*.009f,.0203f,-.075f),new Vector3(.001f,.0007f,.031f),tape);
                Tube(glove,"Glove palm seam",new[]{new Vector3(-.027f,.0155f,-.047f),new Vector3(-.020f,.0155f,-.012f),new Vector3(.016f,.0155f,.009f),new Vector3(.030f,.0155f,-.005f)},.0007f,tape);
            }
            private void WallDetails()
            {
                var sheet=Group(root,"Pinned wiring diagram",new Vector3(.36f,1.89f,-.001f),Quaternion.Euler(0,0,-2));
                Box(sheet,"Diagram paper",Vector3.zero,new Vector3(.32f,.33f,.0015f),paper);
                Label(sheet,"Diagram heading","ПИТАНИЕ / СВЯЗЬ",new Vector3(0,.125f,-.0015f),new Vector2(.27f,.027f),.021f);
                foreach(float x in new[]{-.11f,0,.11f})
                {
                    Box(sheet,"Diagram component",new Vector3(x,.010f,-.0015f),new Vector3(.045f,.050f,.0005f),steel);
                    Label(sheet,"Terminal schematic id",x<0?"01":x>0?"03":"02",new Vector3(x,.011f,-.002f),new Vector2(.033f,.020f),.016f,new Color(.60f,.65f,.56f));
                    Tube(sheet,"Diagram supply line",new[]{new Vector3(x,-.015f,-.002f),new Vector3(x,-.070f,-.002f),new Vector3(-.11f,-.070f,-.002f)},.0007f,ink);
                }
                Box(sheet,"Diagram common bus",new Vector3(0,.069f,-.002f),new Vector3(.22f,.0012f,.0005f),ink);
                foreach(float x in new[]{-.11f,0,.11f})Box(sheet,"Diagram bus branch",new Vector3(x,.045f,-.002f),new Vector3(.0012f,.048f,.0005f),ink);
                Label(sheet,"Diagram supply voltage","12 В",new Vector3(0,-.115f,-.002f),new Vector2(.10f,.023f),.018f);
                foreach(float x in new[]{-.11f,.11f})Box(sheet,"Wiring sheet masking tape",new Vector3(x,.163f,-.002f),new Vector3(.043f,.024f,.001f),tape);
                var roster=Group(root,"Duty roster",new Vector3(.34f,2.48f,-.001f),Quaternion.Euler(0,0,3));
                Box(roster,"Roster paper",Vector3.zero,new Vector3(.245f,.23f,.0015f),paper);
                Label(roster,"Roster heading","ДЕЖУРСТВА",new Vector3(0,.084f,-.0015f),new Vector2(.205f,.024f),.020f);
                for(int i=0;i<4;i++){float y=.043f-i*.033f;Box(roster,"Roster ruled line",new Vector3(0,y,-.0015f),new Vector3(.205f,.0008f,.0005f),ink);Label(roster,"Roster shift number",(i+1).ToString("00"),new Vector3(-.077f,y-.015f,-.002f),new Vector2(.027f,.018f),.013f);}
                Box(roster,"Roster column divider",new Vector3(-.05f,-.012f,-.0015f),new Vector3(.0008f,.14f,.0005f),ink);
                Screw(roster,new Vector3(0,.106f,-.002f),.003f);
                // Continuous cable from the rear instrument gland to a fixed wall junction.
                var cable=new[]{new Vector3(-.44f,2.25f,-.036f),new Vector3(-.44f,2.22f,-.011f),new Vector3(-.12f,2.18f,-.012f),new Vector3(.76f,2.18f,-.012f),new Vector3(.80f,2.13f,-.012f),new Vector3(.80f,1.87f,-.012f)};
                Tube(root,"Instrument supply cable",cable,.004f,dark);
                Cylinder(root,"Instrument cable gland",new Vector3(-.44f,2.25f,-.034f),.009f,.018f,dark,Quaternion.Euler(90,0,0));
                foreach(var p in new[]{new Vector3(.03f,2.18f,-.014f),new Vector3(.56f,2.18f,-.014f),new Vector3(.80f,2.01f,-.014f)})
                {Box(root,"Cable saddle clip",p,new Vector3(.022f,.014f,.012f),metal,.002f);Screw(root,p+new Vector3(0,.010f,-.008f),.002f);}
                Box(root,"Wall junction enclosure",new Vector3(.80f,1.82f,-.025f),new Vector3(.09f,.10f,.05f),steel,.005f);
                foreach(float y in new[]{1.788f,1.853f})Screw(root,new Vector3(.80f,y,-.051f),.0025f);
                FieldSketches();Headphones();
            }
            private void FieldSketches()
            {
                // Ordinary field drawings, deliberately unrelated to the secret notebook.
                var graphite=Mat("Field sketch graphite",new Color(.16f,.18f,.17f),0,.03f);
                var stock=Mat("Field sketch drawing paper",new Color(.66f,.65f,.55f),0,.04f);
                for(int page=0;page<3;page++)
                {
                    bool large=page==0;float w=large?.29f:page==1?.27f:.22f,h=large?.36f:page==1?.21f:.25f;
                    var sheet=Group(root,large?"Pinned mountain survey":page==1?"Pinned ridge study":"Pinned antenna study",
                        large?new Vector3(-.21f,1.84f,-.0012f):new Vector3(page==1?-.43f:-.10f,1.32f,-.0012f),Quaternion.Euler(0,0,page==1?4:page==2?-3:-2));
                    Box(sheet,"Drawing paper",Vector3.zero,new Vector3(w,h,.0016f),stock);
                    var hit=sheet.gameObject.AddComponent<BoxCollider>();hit.size=new Vector3(w,h,.002f);
                    var interaction=sheet.gameObject.AddComponent<StationInteractable>();
                    interaction.action=large?RoomAction.FocusMountainSketch:page==1?RoomAction.FocusRidgeSketch:RoomAction.FocusAntennaSketch;
                    interaction.displayName=large?"Горный маршрут":page==1?"Зарисовка хребта":"Зарисовка радиомачты";
                    interaction.prompt="Нажмите, чтобы осмотреть";
                    // Normalised pen coordinates make all strokes remain inside the paper border.
                    System.Action<Vector2[]> stroke=points=>{var line=new Vector3[points.Length];for(int i=0;i<line.Length;i++)line[i]=new Vector3(points[i].x*w,points[i].y*h,-.0015f);Tube(sheet,"Pencil stroke",line,.0005f,graphite);};
                    if(page<2)
                    {
                        stroke(new[]{new Vector2(-.43f,-.22f),new Vector2(-.30f,-.02f),new Vector2(-.19f,-.12f),new Vector2(.04f,.31f),new Vector2(.23f,.03f),new Vector2(.32f,.10f),new Vector2(.44f,-.18f)});
                        stroke(new[]{new Vector2(-.43f,-.05f),new Vector2(-.28f,.15f),new Vector2(-.15f,.03f)});
                        stroke(new[]{new Vector2(.04f,.31f),new Vector2(.005f,.08f),new Vector2(.10f,-.04f),new Vector2(.05f,-.14f),new Vector2(.18f,-.29f)});
                        stroke(new[]{new Vector2(-.09f,.07f),new Vector2(-.02f,.10f),new Vector2(.005f,.08f),new Vector2(.08f,.13f),new Vector2(.15f,.10f)});
                        stroke(new[]{new Vector2(-.44f,-.31f),new Vector2(-.25f,-.24f),new Vector2(-.10f,-.28f),new Vector2(.07f,-.21f),new Vector2(.28f,-.27f),new Vector2(.44f,-.21f)});
                        for(int i=0;i<13;i++){float x=-.34f+i*.056f;float y=.20f-Mathf.Abs(x-.04f)*1.1f;stroke(new[]{new Vector2(x,y-.06f),new Vector2(x-.045f,y-.15f)});}
                        if(large)
                        {
                            // Dashed ascent route and three survey stations, not a puzzle code.
                            for(int i=0;i<9;i++){float y=-.35f+i*.057f;float x=-.21f+.025f*Mathf.Sin(i*1.6f);stroke(new[]{new Vector2(x,y),new Vector2(x+.009f,y+.025f)});}
                            foreach(var point in new[]{new Vector2(-.21f,-.35f),new Vector2(-.19f,-.09f),new Vector2(-.21f,.15f)})
                            {var circle=new Vector2[17];for(int i=0;i<circle.Length;i++){float a=i*Mathf.PI/8;circle[i]=point+new Vector2(Mathf.Cos(a)*.016f,Mathf.Sin(a)*.013f);}stroke(circle);}
                        }
                    }
                    else
                    {
                        stroke(new[]{new Vector2(-.43f,-.31f),new Vector2(-.23f,-.23f),new Vector2(.13f,-.25f),new Vector2(.43f,-.32f)});
                        stroke(new[]{new Vector2(-.11f,-.24f),new Vector2(0,.34f),new Vector2(.11f,-.24f)});
                        stroke(new[]{new Vector2(0,.37f),new Vector2(0,-.24f)});
                        for(int i=0;i<5;i++){float y=-.21f+i*.10f;float a=.10f-i*.017f;stroke(new[]{new Vector2(-a,y),new Vector2(a*.83f,y+.085f),new Vector2(-a*.83f,y+.085f)});}
                        stroke(new[]{new Vector2(-.37f,-.28f),new Vector2(0,.17f),new Vector2(.38f,-.29f)});
                        stroke(new[]{new Vector2(-.24f,-.25f),new Vector2(0,.30f),new Vector2(.28f,-.27f)});
                    }
                    // Decorative Russian Morse: СЕВЕР / ВЕТЕР / СВЯЗЬ.
                    // Standard timing ratio: dot 1, dash 3, symbol gap 1, letter gap 3.
                    string[] letters=page==0?new[]{"...",".",".--",".",".-."}:page==1?new[]{".--",".","-",".",".-."}:new[]{"...",".--",".-.-","--..","-..-"};
                    int units=-3;foreach(string letter in letters){foreach(char symbol in letter)units+=(symbol=='-'?3:1)+1;units+=2;}
                    float unit=w*.78f/units,cursor=-w*.39f,footerY=-h*.40f;
                    foreach(string letter in letters)
                    {
                        foreach(char symbol in letter)
                        {
                            float length=(symbol=='-'?3:1)*unit;
                            if(symbol=='.')Cylinder(sheet,"Morse dot",new Vector3(cursor+unit*.5f,footerY,-.0017f),unit*.39f,.0006f,graphite,Quaternion.Euler(90,0,0));
                            else Tube(sheet,"Morse dash",new[]{new Vector3(cursor+unit*.25f,footerY,-.0017f),new Vector3(cursor+length-unit*.25f,footerY,-.0017f)},unit*.28f,graphite);
                            cursor+=length+unit;
                        }
                        cursor+=unit*2;
                    }
                    // Two pieces of actual masking tape.
                    foreach(float x in new[]{-.31f,.31f})Box(sheet,"Drawing masking tape",new Vector3(x*w,h*.49f,-.0021f),new Vector3(.033f,.021f,.001f),tape);
                }
            }
            private void Headphones()
            {
                // The padded round peg supports the inner surface of the broad padded crown.
                // Keep the assembly between the shelf brackets, clear of the wall rail below.
                var hook=Group(root,"Headphone wall hook",new Vector3(.25f,1.40f,-.006f),Quaternion.identity);
                Box(hook,"Hook mounting plate",Vector3.zero,new Vector3(.042f,.072f,.012f),metal,.002f);
                foreach(float y in new[]{-.024f,.024f})Screw(hook,new Vector3(0,y,-.007f),.0035f);
                Tube(hook,"Rounded headphone hook",new[]{new Vector3(0,.012f,-.009f),new Vector3(0,.036f,-.035f),new Vector3(0,.041f,-.052f),new Vector3(0,.041f,-.180f),new Vector3(0,.058f,-.180f)},.006f,metal);
                var sleeve=Mat("Headphone hook soft sleeve",new Color(.18f,.20f,.18f),0,.14f);
                // Two millimeters of pad compression makes the resting contact explicit in profile.
                Cylinder(hook,"Rounded headband support sleeve",new Vector3(0,.041f,-.134f),.014f,.058f,sleeve,Quaternion.Euler(90,0,0));
                var headphones=Group(root,"Hanging station headphones",new Vector3(.25f,1.32f,-.14f),Quaternion.identity);
                Mesh(headphones,"Broad spring steel headband",Vector3.zero,BandStrip(.107f,.145f,.005f,.035f,0,Mathf.PI,0),steel);
                Mesh(headphones,"Sewn headband cushion",Vector3.zero,BandStrip(.107f,.145f,.014f,.043f,Mathf.PI*.17f,Mathf.PI*.83f,-.005f),dark);
                // Leather edge seams follow the padded crown without forming separate tubular bands.
                foreach(float z in new[]{-.019f,.019f})
                {
                    var seam=new List<Vector3>();
                    for(int i=0;i<=36;i++){float a=Mathf.Lerp(Mathf.PI*.18f,Mathf.PI*.82f,i/36f);var n=new Vector2(Mathf.Cos(a)/.107f,Mathf.Sin(a)/.145f).normalized;seam.Add(new Vector3(Mathf.Cos(a)*.107f+n.x*.0022f,Mathf.Sin(a)*.145f+n.y*.0022f,z));}
                    Tube(headphones,"Headband edge stitching",seam.ToArray(),.00055f,tape);
                }
                foreach(float sign in new[]{-1f,1f})
                {
                    var cup=Group(headphones,sign<0?"Left earcup":"Right earcup",new Vector3(sign*.089f,-.057f,0),Quaternion.Euler(0,0,-sign*90));
                    cup.localScale=new Vector3(1.18f,1,.88f);
                    Lathe(cup,"Rounded earcup enclosure",new[]{new Vector2(0,0),new Vector2(.035f,0),new Vector2(.043f,.006f),new Vector2(.044f,.019f),new Vector2(.040f,.030f),new Vector2(.031f,.035f),new Vector2(0,.035f)},olive);
                    Lathe(cup,"Oval padded ear seal",new[]{new Vector2(.026f,.002f),new Vector2(.040f,.002f),new Vector2(.044f,-.008f),new Vector2(.043f,-.020f),new Vector2(.035f,-.025f),new Vector2(.026f,-.021f),new Vector2(.026f,.002f)},dark);
                    Cylinder(cup,"Recessed speaker fabric",new Vector3(0,-.001f,0),.0265f,.001f,cloth,Quaternion.identity);
                    Cylinder(cup,"Outer cover fixing",new Vector3(0,.035f,0),.0045f,.002f,metal,Quaternion.identity);
                    Box(cup,"Cover fixing slot",new Vector3(0,.0362f,0),new Vector3(.006f,.0005f,.001f),dark);
                    Box(headphones,"Slider guide housing",new Vector3(sign*.107f,.008f,0),new Vector3(.015f,.038f,.036f),dark,.003f);
                    Box(headphones,"Headband adjustment tongue",new Vector3(sign*.107f,-.011f,0),new Vector3(.006f,.035f,.025f),metal,.001f);
                    Tube(headphones,"Slider to yoke bridge",new[]{new Vector3(sign*.107f,-.008f,0),new Vector3(sign*.117f,.012f,0),new Vector3(sign*.129f,.018f,0)},.0045f,metal);
                    Tube(headphones,"Continuous earcup fork",new[]{new Vector3(sign*.129f,-.057f,-.033f),new Vector3(sign*.129f,-.005f,-.033f),new Vector3(sign*.129f,.011f,-.023f),new Vector3(sign*.129f,.018f,0),new Vector3(sign*.129f,.011f,.023f),new Vector3(sign*.129f,-.005f,.033f),new Vector3(sign*.129f,-.057f,.033f)},.003f,metal);
                    foreach(float z in new[]{-.033f,.033f})
                    {
                        Box(headphones,"Earcup hinge boss",new Vector3(sign*.117f,-.057f,z),new Vector3(.024f,.014f,.014f),olive,.003f);
                        Cylinder(headphones,"Fork pivot screw",new Vector3(sign*.132f,-.057f,z),.005f,.007f,metal,Quaternion.Euler(0,0,90));
                        Cylinder(headphones,"Fork pivot dark center",new Vector3(sign*.136f,-.057f,z),.002f,.0006f,dark,Quaternion.Euler(0,0,90));
                    }
                }
                Cylinder(root,"Headphone cable strain relief",new Vector3(.15f,1.212f,-.14f),.0045f,.022f,dark,Quaternion.identity);
                var lead=new List<Vector3>();
                for(int i=0;i<=20;i++){float t=i/20f,u=1-t;lead.Add(u*u*u*new Vector3(.15f,1.201f,-.14f)+3*u*u*t*new Vector3(.15f,1.183f,-.14f)+3*u*t*t*new Vector3(.13f,1.184f,-.15f)+t*t*t*new Vector3(.138f,1.16f,-.15f));}
                for(int i=1;i<=288;i++){float a=i*Mathf.PI/12;lead.Add(new Vector3(.13f+Mathf.Cos(a)*.008f,1.16f-i*.00055f,-.15f+Mathf.Sin(a)*.008f));}
                for(int i=1;i<=20;i++){float t=i/20f,u=1-t;lead.Add(u*u*u*new Vector3(.138f,1.0016f,-.15f)+3*u*u*t*new Vector3(.138f,.978f,-.15f)+3*u*t*t*new Vector3(.105f,.965f,-.15f)+t*t*t*new Vector3(.076f,.965f,-.15f));}
                Tube(root,"Coiled headphone lead",lead.ToArray(),.0018f,dark);
                Cylinder(root,"Loose headphone jack",new Vector3(.063f,.965f,-.15f),.0035f,.026f,metal,Quaternion.Euler(0,0,90));
            }
            private static Mesh BandStrip(float rx,float ry,float thickness,float width,float start,float end,float offset)
            {
                const int steps=48;var v=new List<Vector3>();var triangles=new List<int>();
                System.Action<Vector3,Vector3,Vector3,Vector3,Vector3> quad=(a,b,c,d,normal)=>
                {
                    int k=v.Count;v.AddRange(new[]{a,b,c,d});
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>=0)triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                    else triangles.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});
                };
                var rings=new Vector3[steps+1][];var normals=new Vector3[steps+1];
                for(int i=0;i<=steps;i++)
                {
                    float a=Mathf.Lerp(start,end,i/(float)steps);var normal=new Vector3(Mathf.Cos(a)/rx,Mathf.Sin(a)/ry,0).normalized;normals[i]=normal;
                    var center=new Vector3(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry,0)+normal*offset;
                    rings[i]=new[]{center-normal*thickness*.5f+Vector3.back*width*.5f,center+normal*thickness*.5f+Vector3.back*width*.5f,center+normal*thickness*.5f+Vector3.forward*width*.5f,center-normal*thickness*.5f+Vector3.forward*width*.5f};
                    if(i==0)continue;var p=rings[i-1];var q=rings[i];var n=(normals[i-1]+normal).normalized;
                    quad(p[0],p[1],q[1],q[0],Vector3.back);quad(p[1],p[2],q[2],q[1],n);quad(p[2],p[3],q[3],q[2],Vector3.forward);quad(p[3],p[0],q[0],q[3],-n);
                }
                var first=rings[0];var last=rings[steps];quad(first[0],first[3],first[2],first[1],new Vector3(Mathf.Sin(start),-Mathf.Cos(start),0));quad(last[0],last[1],last[2],last[3],new Vector3(-Mathf.Sin(end),Mathf.Cos(end),0));
                var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();return mesh;
            }
            private void Lathe(Transform parent,string name,Vector2[] profile,Material mat)
            {
                const int sides=48;var v=new Vector3[profile.Length*sides];var indices=new List<int>();
                for(int j=0;j<profile.Length;j++)for(int i=0;i<sides;i++)
                {float a=i*Mathf.PI*2/sides;v[j*sides+i]=new Vector3(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x);if(j>0){int a0=(j-1)*sides+i,b0=(j-1)*sides+(i+1)%sides,c0=j*sides+i,d0=j*sides+(i+1)%sides;indices.AddRange(new[]{a0,c0,b0,b0,c0,d0});}}
                var mesh=new Mesh{vertices=v};mesh.SetTriangles(indices,0);mesh.RecalculateNormals();Mesh(parent,name,Vector3.zero,mesh,mat);
            }
            private void Tube(Transform parent,string name,Vector3[] points,float radius,Material mat)
            {
                const int sides=10;var v=new List<Vector3>();var indices=new List<int>();
                for(int j=0;j<points.Length;j++)
                {
                    Vector3 tangent=(points[Mathf.Min(j+1,points.Length-1)]-points[Mathf.Max(j-1,0)]).normalized;
                    Vector3 normal=Vector3.Cross(tangent,Mathf.Abs(Vector3.Dot(tangent,Vector3.forward))>.9f?Vector3.up:Vector3.forward).normalized;Vector3 binormal=Vector3.Cross(tangent,normal).normalized;
                    for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;v.Add(points[j]+(normal*Mathf.Cos(a)+binormal*Mathf.Sin(a))*radius);if(j>0){int a0=(j-1)*sides+i,b0=(j-1)*sides+(i+1)%sides,c0=j*sides+i,d0=j*sides+(i+1)%sides;indices.AddRange(new[]{a0,b0,c0,b0,d0,c0});}}
                }
                v.Add(points[0]);v.Add(points[points.Length-1]);for(int i=0;i<sides;i++){indices.AddRange(new[]{v.Count-2,(i+1)%sides,i});int end=(points.Length-1)*sides;indices.AddRange(new[]{v.Count-1,end+i,end+(i+1)%sides});}
                var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();Mesh(parent,name,Vector3.zero,mesh,mat);
            }
            private static Mesh BevelBox(Vector3 size,float b,bool flushBack)
            {
                var v=new List<Vector3>();var t=new List<int>();float hx=size.x*.5f,hz=size.z*.5f;
                for(int ring=0;ring<4;ring++)
                {
                    float inset=ring==0||ring==3?b:0;float x=hx-inset,z=hz-inset,r=b;float y=ring==0?-size.y*.5f:ring==1?-size.y*.5f+b:ring==2?size.y*.5f-b:size.y*.5f;
                    var outline=new[]{new Vector2(-x+r,-z),new Vector2(x-r,-z),new Vector2(x,-z+r),new Vector2(x,z-r),new Vector2(x-r,z),new Vector2(-x+r,z),new Vector2(-x,z-r),new Vector2(-x,-z+r)};
                    foreach(var p in outline)v.Add(new Vector3(p.x,y,flushBack&&p.y>hz-b*2?hz:p.y));
                    if(ring>0)for(int i=0;i<8;i++){int a=(ring-1)*8+i,c=ring*8+i,n=(i+1)%8;t.AddRange(new[]{a,c,(ring-1)*8+n,(ring-1)*8+n,c,ring*8+n});}
                }
                for(int i=1;i<7;i++){t.AddRange(new[]{0,i,i+1});t.AddRange(new[]{24,24+i+1,24+i});}
                var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
            }
            private static Mesh Spine(float width,float height,float holeY,float radius,float front,float thickness)
            {
                var angles=new List<float>();for(int i=0;i<40;i++)angles.Add(i*Mathf.PI*2/40);
                foreach(float x in new[]{-width*.5f,width*.5f})foreach(float y in new[]{-holeY,height-holeY}){float angle=Mathf.Atan2(y,x);if(angle<0)angle+=Mathf.PI*2;angles.Add(angle);}angles.Sort();
                int sides=angles.Count;var v=new List<Vector3>();var t=new List<int>();
                for(int layer=0;layer<2;layer++)for(int i=0;i<sides;i++)
                {
                    float a=angles[i],c=Mathf.Cos(a),s=Mathf.Sin(a);float reach=Mathf.Min(width*.5f/Mathf.Max(Mathf.Abs(c),.0001f),(s>=0?height-holeY:holeY)/Mathf.Max(Mathf.Abs(s),.0001f));
                    v.Add(new Vector3(c*radius,holeY+s*radius,front+layer*thickness));v.Add(new Vector3(c*reach,holeY+s*reach,front+layer*thickness));
                }
                for(int i=0;i<sides;i++)
                {
                    int a=i*2,b=((i+1)%sides)*2,back=sides*2;
                    t.AddRange(new[]{a,b,a+1,a+1,b,b+1,back+a,back+a+1,back+b,back+a+1,back+b+1,back+b,a,back+a,b,b,back+a,back+b,a+1,b+1,back+a+1,b+1,back+b+1,back+a+1});
                }
                var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
            }
            private static Mesh Extrude(Vector2[] outline,float height)
            {
                var v=new List<Vector3>();var t=new List<int>();int n=outline.Length;float area=0;
                for(int i=0;i<n;i++){var a=outline[i];var b=outline[(i+1)%n];area+=a.x*b.y-b.x*a.y;}
                if(area<0)System.Array.Reverse(outline);
                foreach(float y in new[]{-height*.5f,height*.5f})foreach(var p in outline)v.Add(new Vector3(p.x,y,p.y));
                var remaining=new List<int>();for(int i=0;i<n;i++)remaining.Add(i);int guard=0;
                while(remaining.Count>2&&guard++<n*n)
                {
                    bool cut=false;
                    for(int j=0;j<remaining.Count;j++)
                    {
                        int a=remaining[(j+remaining.Count-1)%remaining.Count],b=remaining[j],c=remaining[(j+1)%remaining.Count];var pa=outline[a];var pb=outline[b];var pc=outline[c];if(Cross(pb-pa,pc-pb)<=0)continue;
                        bool inside=false;foreach(int k in remaining)if(k!=a&&k!=b&&k!=c){var p=outline[k];if(Cross(pb-pa,p-pa)>=0&&Cross(pc-pb,p-pb)>=0&&Cross(pa-pc,p-pc)>=0){inside=true;break;}}
                        if(inside)continue;t.AddRange(new[]{a,b,c,n+a,n+c,n+b});remaining.RemoveAt(j);cut=true;break;
                    }
                    if(!cut)break;
                }
                for(int i=0;i<n;i++){int j=(i+1)%n;t.AddRange(new[]{i,n+i,j,j,n+i,n+j});}
                var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
            }
            private static float Cross(Vector2 a,Vector2 b){return a.x*b.y-a.y*b.x;}
            public void Combine()
            {
                var groups=new Dictionary<Material,List<MeshFilter>>();foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                {var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null||filter.GetComponent<TextMesh>()!=null)continue;if(!groups.TryGetValue(renderer.sharedMaterial,out var list))groups.Add(renderer.sharedMaterial,list=new List<MeshFilter>());list.Add(filter);}
                foreach(var pair in groups)
                {
                    var instances=new CombineInstance[pair.Value.Count];for(int i=0;i<instances.Length;i++)instances[i]=new CombineInstance{mesh=pair.Value[i].sharedMesh,transform=root.worldToLocalMatrix*pair.Value[i].transform.localToWorldMatrix};
                    var mesh=new Mesh{name=pair.Key.name+" combined",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(instances);owned.Add(mesh);var go=new GameObject(mesh.name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
                    foreach(var filter in pair.Value)filter.GetComponent<MeshRenderer>().enabled=false;
                }
            }
        }
    }
}

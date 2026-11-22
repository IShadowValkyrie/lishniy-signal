using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>Static anglepoise mechanism. All dimensions in metres, including spring wire and socket.</summary>
    public static class ArticulatedDeskLamp
    {
        public static void Prepare(Transform room,List<Object> owned)
        {
            var old=room.Find("Instruments/Desk lamp");
            if(old==null||old.Find("Articulated mechanism")!=null)return;
            foreach(Transform child in old){child.gameObject.SetActive(false);child.name="Legacy "+child.name;}
            new Builder(old,owned,room.Find("Lighting/Desk lamp light").GetComponent<Light>()).Build();
        }
        private sealed class Builder
        {
            readonly Transform root,mechanism;readonly List<Object> owned;readonly Light light;
            readonly Material enamel,steel,rubber,ivory,glass,ceramic;
            readonly Vector3 a=new Vector3(-1.94f,1.245f,1.02f),b=new Vector3(-2.13f,1.60f,1.02f);
            public Builder(Transform parent,List<Object> assets,Light source)
            {
                root=parent;owned=assets;light=source;mechanism=Group(root,"Articulated mechanism",Vector3.zero);
                enamel=Mat("Lamp satin black enamel",new Color(.027f,.030f,.032f),.62f,.48f);
                steel=Mat("Lamp nickel hardware",new Color(.40f,.42f,.43f),.85f,.57f);
                rubber=Mat("Lamp flexible black cable",new Color(.014f,.016f,.018f),0,.18f);
                ivory=Mat("Lamp ivory reflector",new Color(.79f,.78f,.69f),.15f,.32f);
                ivory.shader=Resources.Load<Shader>("Shaders/LampReflector");
                ceramic=Mat("Lamp ceramic socket",new Color(.36f,.34f,.29f),0,.16f);
                glass=Mat("Lamp opal bulb glass",new Color(.95f,.78f,.5f),0,.32f);
                glass.shader=Shader.Find("Signal/LampOpal");
                glass.SetColor("_EmissionColor",new Color(1.15f,.95f,.6f));
            }
            Material Mat(string name,Color color,float metallic,float gloss)
            {var m=new Material(Shader.Find("Signal/Surface")){name=name,color=color};m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",gloss);owned.Add(m);return m;}
            Transform Group(Transform parent,string name,Vector3 pos)
            {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;}
            Transform Mesh(Transform parent,string name,Mesh mesh,Material mat)
            {mesh.name=name;owned.Add(mesh);var t=Group(parent,name,Vector3.zero);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return t;}
            Transform Lathe(Transform parent,string name,Vector3 pos,Vector2[] profile,Material mat)
            {
                const int n=64;var v=new List<Vector3>();var tri=new List<int>();
                for(int j=0;j<profile.Length;j++)for(int i=0;i<n;i++)
                {float angle=i*Mathf.PI*2/n;v.Add(new Vector3(Mathf.Cos(angle)*profile[j].x,profile[j].y,Mathf.Sin(angle)*profile[j].x));if(j>0){int x=(j-1)*n+i,y=(j-1)*n+(i+1)%n,z=j*n+i,w=j*n+(i+1)%n;tri.AddRange(new[]{x,z,y,y,z,w});}}
                var m=new Mesh();m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();var t=Mesh(parent,name,m,mat);t.localPosition=pos;return t;
            }
            Transform Tube(Transform parent,string name,IList<Vector3> points,float radius,Material mat,int sides=10)
            {
                var v=new List<Vector3>();var tri=new List<int>();
                for(int j=0;j<points.Count;j++)
                {
                    var tangent=(points[Mathf.Min(j+1,points.Count-1)]-points[Mathf.Max(j-1,0)]).normalized;
                    var normal=Vector3.Cross(tangent,Mathf.Abs(tangent.z)>.9f?Vector3.up:Vector3.forward).normalized;var binormal=Vector3.Cross(tangent,normal).normalized;
                    for(int i=0;i<sides;i++){float angle=i*Mathf.PI*2/sides;v.Add(points[j]+radius*(normal*Mathf.Cos(angle)+binormal*Mathf.Sin(angle)));if(j>0){int x=(j-1)*sides+i,y=(j-1)*sides+(i+1)%sides,z=j*sides+i,w=j*sides+(i+1)%sides;tri.AddRange(new[]{x,y,z,y,w,z});}}
                }
                v.Add(points[0]);v.Add(points[points.Count-1]);for(int i=0;i<sides;i++){tri.AddRange(new[]{v.Count-2,(i+1)%sides,i});int end=(points.Count-1)*sides;tri.AddRange(new[]{v.Count-1,end+i,end+(i+1)%sides});}
                var m=new Mesh();m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();return Mesh(parent,name,m,mat);
            }
            Transform Rod(Transform parent,string name,Vector3 x,Vector3 y,float r,Material mat)
            {return Tube(parent,name,new[]{x,y},r,mat,16);}
            void Rail(Vector3 x,Vector3 y)
            {
                var direction=(y-x).normalized;var normal=new Vector3(-direction.y,direction.x,0);var side=Vector3.forward;
                // An octagonal section breaks the sharp cube edge and catches narrow enamel highlights.
                var v=new List<Vector3>();var tri=new List<int>();
                for(int end=0;end<2;end++)for(int i=0;i<8;i++)
                {float angle=(i+.5f)*Mathf.PI/4;v.Add((end==0?x:y)+normal*Mathf.Cos(angle)*.011f+side*Mathf.Sin(angle)*.010f);}
                for(int i=0;i<8;i++){int next=(i+1)%8;tri.AddRange(new[]{i,next,i+8,next,next+8,i+8});}for(int i=1;i<7;i++){tri.AddRange(new[]{0,i+1,i,8,8+i,8+i+1});}
                var m=new Mesh();m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();Mesh(mechanism,"Chamfered parallel arm",m,enamel);
            }
            void Frame(Vector3 x,Vector3 y)
            {var d=(y-x).normalized;var n=new Vector3(-d.y,d.x,0)*.025f;Rail(x+n,y+n);Rail(x-n,y-n);foreach(var p in new[]{x,y}){Rod(mechanism,"Parallel linkage cross pin",p-n,p+n,.007f,steel);}}
            void Pivot(Vector3 p,float r)
            {
                Rod(mechanism,"Through axle",p+Vector3.back*.034f,p+Vector3.forward*.034f,.006f,steel);
                foreach(float sign in new[]{-1f,1f})
                {
                    var q=p+Vector3.forward*sign*.018f;
                    var plate=Lathe(mechanism,"Round hinge cheek",q,new[]{new Vector2(0,0),new Vector2(r,0),new Vector2(r,.005f),new Vector2(0,.005f)},enamel);plate.localRotation=Quaternion.Euler(sign*90,0,0);
                    q=p+Vector3.forward*sign*.032f;Rod(mechanism,"Pivot washer",q,q+Vector3.forward*sign*.0018f,r*.50f,steel);
                    Rod(mechanism,"Pivot slotted screw",q+Vector3.forward*sign*.002f,q+Vector3.forward*sign*.004f,r*.32f,steel);
                    Rod(mechanism,"Screwdriver recess",q+Vector3.forward*sign*.0042f+Vector3.left*r*.20f,q+Vector3.forward*sign*.0042f+Vector3.right*r*.20f,.00065f,rubber);
                }
            }
            void Spring(Vector3 start,Vector3 end,int turns)
            {
                var axis=(end-start).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;var w=Vector3.Cross(axis,u);const float radius=.0054f;
                var points=new List<Vector3>();var first=start+axis*.014f;var last=end-axis*.014f;
                // Closed eyelets wrap the actual anchor pins, joined continuously to the winding.
                for(int i=0;i<=24;i++){float t=i/24f;float angle=-Mathf.PI/2+t*Mathf.PI*2;points.Add(start+axis*.004f+(axis*Mathf.Sin(angle)+u*Mathf.Cos(angle))*.004f);}
                points.Add(first+u*radius);
                for(int i=0;i<=turns*16;i++){float t=i/(turns*16f),angle=t*turns*Mathf.PI*2;points.Add(Vector3.Lerp(first,last,t)+radius*(u*Mathf.Cos(angle)+w*Mathf.Sin(angle)));}
                for(int i=0;i<=24;i++){float t=i/24f;float angle=Mathf.PI/2+t*Mathf.PI*2;points.Add(end-axis*.004f+(axis*Mathf.Sin(angle)+u*Mathf.Cos(angle))*.004f);}
                Tube(mechanism,"Tension spring with hooked ends",points,.00085f,steel,8);
                foreach(var p in new[]{start,end})Rod(mechanism,"Spring retaining pin",p-Vector3.forward*.008f,p+Vector3.forward*.008f,.0025f,steel);
            }
            void CombineStaticParts()
            {
                // Preserve bulb/reflector renderers for the power switch and base collider for mouse input.
                var groups=new Dictionary<Material,List<CombineInstance>>();
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<MeshRenderer>();
                    if(renderer==null||filter.name=="Lamp bulb"||filter.name=="Warm lamp reflector"||filter.name=="Lamp base")continue;
                    var mat=renderer.sharedMaterial;if(!groups.TryGetValue(mat,out var items)){items=new List<CombineInstance>();groups.Add(mat,items);}
                    items.Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});renderer.enabled=false;
                }
                foreach(var pair in groups)
                {var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);Mesh(root,"Batched "+pair.Key.name,mesh,pair.Key);}
            }
            void Curve(List<Vector3> points,Vector3 a0,Vector3 a1,Vector3 a2,Vector3 a3)
            {for(int i=points.Count==0?0:1;i<=24;i++){float t=i/24f,s=1-t;points.Add(s*s*s*a0+3*s*s*t*a1+3*s*t*t*a2+t*t*t*a3);}}
            public void Build()
            {
                var opening=root.InverseTransformPoint(light.transform.position);var down=root.InverseTransformDirection(light.transform.forward).normalized;
                var shadeRotation=Quaternion.FromToRotation(Vector3.down,down);
                var up=shadeRotation*Vector3.up;var radial=shadeRotation*Vector3.left;var axis=shadeRotation*Vector3.forward;
                var housingCenter=opening+up*.220f;
                // Terminate the arm OUTSIDE the housing. The old diagonal neck passed through its cap.
                var c=housingCenter+radial*.145f;
                var basePos=new Vector3(-1.94f,1.14f,1.02f);
                var foot=Lathe(root,"Lamp base",basePos,new[]{new Vector2(0,-.0175f),new Vector2(.145f,-.0175f),new Vector2(.158f,-.014f),new Vector2(.16f,-.009f),new Vector2(.16f,.008f),new Vector2(.157f,.014f),new Vector2(.145f,.019f),new Vector2(.10f,.024f),new Vector2(0,.026f)},enamel);
                var hit=foot.gameObject.AddComponent<BoxCollider>();hit.center=Vector3.up*.003f;hit.size=new Vector3(.32f,.04f,.32f);
                var action=foot.gameObject.AddComponent<StationInteractable>();action.action=RoomAction.ToggleLamp;action.displayName="Настольная лампа";action.prompt="Нажмите, чтобы переключить свет";
                Rod(mechanism,"Base swivel post",basePos+Vector3.up*.022f,a,.014f,enamel);
                Rod(mechanism,"Swivel collar",basePos+Vector3.up*.033f,basePos+Vector3.up*.049f,.020f,enamel);
                Rod(mechanism,"Swivel locking thumbscrew",basePos+new Vector3(-.019f,.056f,0),basePos+new Vector3(-.031f,.056f,0),.007f,enamel);
                Frame(a,b);Frame(b,c);Pivot(a,.027f);Pivot(b,.025f);Pivot(c,.020f);
                foreach(float z in new[]{-.027f,.027f})
                {
                    Vector3 start=a+new Vector3(.022f,.014f,z),end=Vector3.Lerp(a,b,.51f)+new Vector3(.023f,0,z);
                    Rod(mechanism,"Lower spring bracket",a+Vector3.forward*z,start,.005f,enamel);Rod(mechanism,"Lower arm spring anchor",Vector3.Lerp(a,b,.51f),end,.004f,enamel);Spring(start,end,32);
                    start=b+new Vector3(.017f,.020f,z);end=Vector3.Lerp(b,c,.48f)+new Vector3(.008f,-.025f,z);
                    Rod(mechanism,"Elbow spring bracket",b+Vector3.forward*z,start,.004f,enamel);Rod(mechanism,"Upper spring cross anchor",Vector3.Lerp(b,c,.48f),end,.004f,enamel);Spring(start,end,22);
                }
                var shade=Group(root,"Lamp shade",opening);shade.localRotation=shadeRotation;
                // Open double-wall reflector; no luminous disk hiding the real bulb.
                Lathe(shade,"Black bell outer shell",Vector3.zero,new[]{new Vector2(.157f,0),new Vector2(.158f,.006f),new Vector2(.156f,.025f),new Vector2(.151f,.052f),new Vector2(.141f,.078f),new Vector2(.124f,.106f),new Vector2(.098f,.13f),new Vector2(.067f,.147f),new Vector2(.054f,.150f),new Vector2(.050f,.155f)},enamel);
                Lathe(shade,"Warm lamp reflector",Vector3.zero,new[]{new Vector2(.022f,.158f),new Vector2(.050f,.151f),new Vector2(.064f,.143f),new Vector2(.094f,.125f),new Vector2(.120f,.100f),new Vector2(.137f,.073f),new Vector2(.147f,.048f),new Vector2(.153f,.022f),new Vector2(.154f,.003f)},ivory);
                Lathe(shade,"Rolled reflector lip",Vector3.zero,new[]{new Vector2(.154f,.004f),new Vector2(.154f,-.001f),new Vector2(.156f,-.003f),new Vector2(.159f,-.001f),new Vector2(.160f,.002f),new Vector2(.158f,.006f),new Vector2(.154f,.004f)},enamel);
                Lathe(shade,"Rounded socket housing",Vector3.zero,new[]{new Vector2(0,.148f),new Vector2(.050f,.148f),new Vector2(.052f,.155f),new Vector2(.052f,.251f),new Vector2(.050f,.268f),new Vector2(.043f,.283f),new Vector2(.030f,.296f),new Vector2(.014f,.302f),new Vector2(0,.304f)},enamel);
                Lathe(shade,"Ceramic bulb holder",Vector3.zero,new[]{new Vector2(0,.109f),new Vector2(.019f,.109f),new Vector2(.023f,.116f),new Vector2(.022f,.180f),new Vector2(0,.180f)},ceramic);
                Lathe(shade,"E27 metal screw cap",Vector3.zero,new[]{new Vector2(0,.091f),new Vector2(.013f,.091f),new Vector2(.013f,.116f),new Vector2(0,.116f)},steel);
                var thread=new List<Vector3>();for(int i=0;i<=160;i++){float t=i/160f,angle=t*8*Mathf.PI;thread.Add(new Vector3(Mathf.Cos(angle)*.0135f,.093f+t*.022f,Mathf.Sin(angle)*.0135f));}Tube(shade,"E27 helical thread",thread,.001f,steel,8);
                Lathe(shade,"Lamp bulb",Vector3.zero,new[]{new Vector2(0,.010f),new Vector2(.012f,.012f),new Vector2(.022f,.020f),new Vector2(.028f,.031f),new Vector2(.030f,.046f),new Vector2(.028f,.061f),new Vector2(.020f,.077f),new Vector2(.013f,.086f),new Vector2(.012f,.094f),new Vector2(0,.094f)},glass);
                Lathe(shade,"Housing mounting collar",Vector3.zero,new[]{new Vector2(.051f,.202f),new Vector2(.056f,.202f),new Vector2(.058f,.205f),new Vector2(.058f,.235f),new Vector2(.056f,.238f),new Vector2(.051f,.238f),new Vector2(.051f,.202f)},enamel);
                var pivot=housingCenter+radial*.082f;
                Group(mechanism,"Shade hinge centre",pivot);
                Group(mechanism,"Upper arm terminal",c);
                foreach(float sign in new[]{-1f,1f})
                {
                    // Two short fixed lugs grow from the collar and carry the transverse hinge axle.
                    Rod(mechanism,"Collar hinge lug",housingCenter+radial*.055f+axis*(sign*.023f),pivot+axis*(sign*.023f),.010f,enamel);
                    Rod(mechanism,"Shade support fork",c+axis*(sign*.026f),pivot+axis*(sign*.035f),.008f,enamel);
                    Rod(mechanism,"Fork terminal bridge",c,c+axis*(sign*.026f),.009f,enamel);
                    Rod(mechanism,"Hinge friction washer",pivot+axis*(sign*.030f),pivot+axis*(sign*.042f),.014f,steel);
                    Rod(mechanism,"Shade hinge screw",pivot+axis*(sign*.042f),pivot+axis*(sign*.046f),.009f,enamel);
                    Rod(mechanism,"Shade hinge screw slot",pivot+axis*(sign*.0463f)-up*.006f,pivot+axis*(sign*.0463f)+up*.006f,.0008f,steel);
                }
                Rod(mechanism,"Shade load bearing axle",pivot-axis*.045f,pivot+axis*.045f,.005f,steel);
                var entry=shade.localPosition+shade.localRotation*new Vector3(0,.299f,0);
                Rod(mechanism,"Cable entry grommet",entry,entry+shade.up*.014f,.006f,rubber);
                var cable=new List<Vector3>();Vector3 exit=basePos+new Vector3(0,-.005f,.15f),lower=a+new Vector3(-.035f,0,.025f),elbow=b+new Vector3(-.035f,.01f,.025f),wrist=c+axis*.045f+up*.03f;
                Curve(cable,exit,basePos+new Vector3(-.07f,.01f,.12f),a+new Vector3(-.05f,-.04f,.025f),lower);
                Curve(cable,lower,lower+Vector3.up*.12f,elbow+Vector3.down*.12f,elbow);
                Curve(cable,elbow,elbow+new Vector3(-.04f,.11f,0),b+new Vector3(.045f,.105f,.025f),b+new Vector3(.06f,.075f,.025f));
                Curve(cable,b+new Vector3(.06f,.075f,.025f),b+new Vector3(.12f,.14f,.025f),wrist+new Vector3(-.06f,-.07f,0),wrist);
                Curve(cable,wrist,wrist+up*.17f+axis*.035f,entry+shade.up*.13f+axis*.03f,entry+shade.up*.009f);
                Tube(mechanism,"Continuous flexible power cord",cable,.003f,rubber,12);
                foreach(float t in new[]{.28f,.70f})
                {var pos=Vector3.Lerp(lower,elbow,t);Rod(mechanism,"Cable retaining clip",pos-Vector3.forward*.005f,pos+Vector3.forward*.005f,.0044f,enamel);}
                Rod(mechanism,"Base cord strain relief",exit-Vector3.forward*.010f,exit+Vector3.forward*.009f,.0055f,rubber);
                CombineStaticParts();
            }
        }
    }
}

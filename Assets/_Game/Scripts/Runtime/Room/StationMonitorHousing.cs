using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Signal.Room
{
    /// <summary>Tapered ventilated monitor shells; authored support dimensions are preserved.</summary>
    public static class StationMonitorHousing
    {
        public static void Prepare(Transform room,List<Object> owned)
        {
            bool prepared=true;
            foreach(string name in new[]{"Map terminal","Security terminal","Radio terminal"})
                if(room.Find("Instruments/"+name+"/Tapered monitor housing")==null)prepared=false;
            if(!prepared)new Builder(owned).Apply(room);
        }
        private sealed class Builder
        {
            readonly List<Object> assets;
            readonly Material paint,black,steel;
            public Builder(List<Object> owned)
            {
                assets=owned;
                paint=Mat("Preview monitor graphite enamel",new Color(.12f,.15f,.16f),.45f,.28f);
                black=Mat("Preview monitor recessed ventilation",new Color(.013f,.019f,.020f),0,.12f);
                steel=Mat("Preview monitor hinge steel",new Color(.27f,.30f,.30f),.75f,.38f);
            }
            Material Mat(string name,Color color,float metal,float gloss)
            {var m=new Material(Shader.Find("Signal/Surface")){name=name,color=color};m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",gloss);assets.Add(m);return m;}
            Transform Group(Transform parent,string name)
            {var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
            Transform Mesh(Transform parent,string name,List<Vector3> v,List<int> t,Material mat)
            {var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();assets.Add(mesh);var go=Group(parent,name);go.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;go.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;}
            Transform Box(Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
            {var mesh=BeveledBox.Create(size);assets.Add(mesh);var go=Group(parent,name);go.localPosition=pos;go.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;go.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;}
            static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
            {int i=v.Count;v.AddRange(new[]{a,b,c,d});if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0)t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});else t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});}
            static Vector3[] Ring(float z,float w,float h,float cy)
            {float b=.014f;return new[]{new Vector3(-w+b,cy-h,z),new Vector3(w-b,cy-h,z),new Vector3(w,cy-h+b,z),new Vector3(w,cy+h-b,z),new Vector3(w-b,cy+h,z),new Vector3(-w+b,cy+h,z),new Vector3(-w,cy+h-b,z),new Vector3(-w,cy-h+b,z)};}
            void Housing(Transform root)
            {
                var rings=new[]{Ring(-.295f,.47f,.365f,0),Ring(-.220f,.47f,.365f,0),Ring(-.140f,.44f,.350f,0),Ring(.260f,.30f,.270f,.010f),Ring(.300f,.28f,.250f,.010f)};
                var v=new List<Vector3>();var t=new List<int>();
                for(int r=0;r<rings.Length-1;r++)for(int i=0;i<8;i++)
                {
                    if(r==2&&(i==2||i==6))continue;int next=(i+1)%8;
                    var normal=(rings[r][i]+rings[r][next])*.5f;normal.z=0;
                    Quad(v,t,rings[r][i],rings[r][next],rings[r+1][next],rings[r+1][i],normal);
                }
                foreach(int end in new[]{0,4})
                {var ring=rings[end];var center=new Vector3(0,end==0?0:.01f,ring[0].z);for(int i=0;i<8;i++)Quad(v,t,center,ring[i],ring[(i+1)%8],center,end==0?Vector3.back:Vector3.forward);}
                Mesh(root,"Tapered CRT shell",v,t,paint);
                foreach(float sign in new[]{-1f,1f})SideVents(root,sign);
                Box(root,"Rear connector inset",new Vector3(.22f,-.19f,.301f),new Vector3(.084f,.06f,.008f),black);
                Box(root,"Rear service plate",new Vector3(-.11f,-.08f,.302f),new Vector3(.20f,.105f,.004f),steel);
                for(int i=0;i<11;i++)Box(root,"Service plate barcode",new Vector3(-.18f+i*.012f,-.088f,.305f),new Vector3(i%3==0?.004f:.002f,.037f,.001f),black);
                foreach(float x in new[]{-.194f,-.026f})foreach(float y in new[]{-.119f,-.041f})
                    Box(root,"Service plate rivet",new Vector3(x,y,.306f),new Vector3(.005f,.005f,.002f),black);
            }
            static Vector3 SidePoint(float sign,float z,float y,float inset=0)
            {return new Vector3(sign*(Mathf.Lerp(.44f,.30f,(z+.14f)/.40f)-inset),y,z);}
            void SideVents(Transform root,float sign)
            {
                var boundaries=new List<float>{-.14f,.26f};for(int i=0;i<10;i++){boundaries.Add(-.065f+i*.025f);boundaries.Add(-.055f+i*.025f);}boundaries.Sort();
                var v=new List<Vector3>();var t=new List<int>();
                for(int i=0;i<boundaries.Count-1;i++)
                {
                    float z0=boundaries[i],z1=boundaries[i+1],mid=(z0+z1)*.5f;bool hole=false;
                    for(int n=0;n<10;n++)if(mid>-.065f+n*.025f&&mid<-.055f+n*.025f)hole=true;
                    float u0=(z0+.14f)/.4f,u1=(z1+.14f)/.4f;
                    float bottom0=Mathf.Lerp(-.336f,-.246f,u0),bottom1=Mathf.Lerp(-.336f,-.246f,u1);
                    float top0=Mathf.Lerp(.336f,.266f,u0),top1=Mathf.Lerp(.336f,.266f,u1);
                    Quad(v,t,SidePoint(sign,z0,bottom0),SidePoint(sign,z1,bottom1),SidePoint(sign,z1,.065f),SidePoint(sign,z0,.065f),Vector3.right*sign);
                    Quad(v,t,SidePoint(sign,z0,.205f),SidePoint(sign,z1,.205f),SidePoint(sign,z1,top1),SidePoint(sign,z0,top0),Vector3.right*sign);
                    if(!hole)Quad(v,t,SidePoint(sign,z0,.065f),SidePoint(sign,z1,.065f),SidePoint(sign,z1,.205f),SidePoint(sign,z0,.205f),Vector3.right*sign);
                    else
                    {
                        foreach(float y in new[]{.065f,.205f})Quad(v,t,SidePoint(sign,z0,y),SidePoint(sign,z1,y),SidePoint(sign,z1,y,.005f),SidePoint(sign,z0,y,.005f),y<.1f?Vector3.up:Vector3.down);
                        foreach(float z in new[]{z0,z1})Quad(v,t,SidePoint(sign,z,.065f),SidePoint(sign,z,.205f),SidePoint(sign,z,.205f,.005f),SidePoint(sign,z,.065f,.005f),z==z0?Vector3.forward:Vector3.back);
                    }
                }
                Mesh(root,"Ventilated tapered side "+sign,v,t,paint);
                v=new List<Vector3>();t=new List<int>();Quad(v,t,SidePoint(sign,-.072f,.059f,.020f),SidePoint(sign,.180f,.059f,.020f),SidePoint(sign,.180f,.212f,.020f),SidePoint(sign,-.072f,.212f,.020f),Vector3.right*sign);Mesh(root,"Dark vent cavity "+sign,v,t,black);
            }
            void CombineHousing(Transform root)
            {
                // These newly built parts never move or change material. Keep one local group per
                // monitor so culling remains tight and screens, labels and supports stay independent.
                var groups=new Dictionary<Material,List<CombineInstance>>();
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<MeshRenderer>();
                    var material=renderer.sharedMaterial;
                    if(!groups.TryGetValue(material,out var parts))groups.Add(material,parts=new List<CombineInstance>());
                    parts.Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                    renderer.enabled=false;
                }
                foreach(var group in groups)
                {
                    var mesh=new Mesh{name="Combined monitor "+group.Key.name};
                    mesh.CombineMeshes(group.Value.ToArray(),true,true);
                    assets.Add(mesh);
                    var combined=Group(root,mesh.name);
                    combined.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    combined.gameObject.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
                }
            }
            public void Apply(Transform room)
            {
                foreach(string name in new[]{"Map terminal","Security terminal","Radio terminal"})
                {
                    var monitor=room.Find("Instruments/"+name);
                    foreach(string part in new[]{"CRT housing"})
                    {var renderer=monitor.Find(part).GetComponent<Renderer>();renderer.enabled=false;}
                    if(monitor.Find("Tapered monitor housing")!=null)continue;
                    var root=Group(monitor,"Tapered monitor housing");Housing(root);
                    // Keep the authored support and its desk footprint unchanged.
                    if(root.Find("Tapered CRT shell")==null)throw new InvalidOperationException("Incomplete monitor housing");
                    CombineHousing(root);
                }
            }
        }
    }
}

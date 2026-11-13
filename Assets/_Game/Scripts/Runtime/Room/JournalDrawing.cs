using System.Collections.Generic;
using Signal.Core;
using Signal.Persistence;
using UnityEngine;
using UnityEngine.Rendering;

namespace Signal.Room
{
    /// <summary>Notebook gestures, two reusable overlay textures, and lazy per-leaf pencil masks.</summary>
    public sealed class JournalDrawing : MonoBehaviour
    {
        private enum Gesture { None,Pencil,Lasso }
        private const float HalfWidth=.165f,HalfHeight=.215f,NavigationTop=-.163f;
        private const int MaxContourPoints=512;
        private StationRoom room;
        private StationDirector app;
        private StationCameraRig rig;
        private ExpeditionJournal journal;
        private readonly Dictionary<int,JournalInkPage> pages=new Dictionary<int,JournalInkPage>();
        private readonly Dictionary<int,SavedInk> savedInk=new Dictionary<int,SavedInk>();
        private readonly List<Vector2> contour=new List<Vector2>(MaxContourPoints);
        private readonly List<Vector2> closed=new List<Vector2>(MaxContourPoints);
        private readonly Texture2D[] textures=new Texture2D[2];
        private readonly Material[] materials=new Material[2];
        private readonly byte[] empty=new byte[JournalInkPage.Width*JournalInkPage.Height];
        private Mesh overlayMesh;
        private LineRenderer outline;
        private Material outlineMaterial;
        private Gesture gesture;
        private int activeLeaf=-1,screenWidth,screenHeight;
        private Vector2 lastPoint;
        private bool hasLastPoint,rightCaptured;
        public bool BlocksLook => rightCaptured;
        public bool OwnsPointer { get; private set; }
        public int StoredLeafCount => pages.Count;

        public void Initialize(StationRoom owner,StationDirector director)
        {
            room=owner;app=director;journal=owner.Journal;rig=owner.WorldCamera.GetComponent<StationCameraRig>();
            overlayMesh=new Mesh{name="Notebook pencil overlay"};
            overlayMesh.vertices=new[]{new Vector3(-HalfWidth,0,-HalfHeight),new Vector3(HalfWidth,0,-HalfHeight),new Vector3(HalfWidth,0,HalfHeight),new Vector3(-HalfWidth,0,HalfHeight)};
            overlayMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            overlayMesh.triangles=new[]{0,2,1,0,3,2};overlayMesh.RecalculateNormals();overlayMesh.RecalculateBounds();
            var shader=Resources.Load<Shader>("Shaders/JournalInk");
            for(int leaf=0;leaf<2;leaf++)
            {
                textures[leaf]=new Texture2D(JournalInkPage.Width,JournalInkPage.Height,TextureFormat.Alpha8,false,true){name="Active notebook pencil "+leaf,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                materials[leaf]=new Material(shader){name="Notebook graphite "+leaf,mainTexture=textures[leaf]};
                var overlay=new GameObject("Player pencil drawing");overlay.transform.SetParent(Page(leaf),false);overlay.transform.localPosition=new Vector3(0,.0088f,0);
                overlay.AddComponent<MeshFilter>().sharedMesh=overlayMesh;
                var renderer=overlay.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[leaf];renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            outlineMaterial=new Material(shader){name="Notebook erase contour",color=new Color(.12f,.36f,.36f),mainTexture=Texture2D.whiteTexture,renderQueue=3060};
            var selection=new GameObject("Pencil erase contour");selection.transform.SetParent(journal.transform,false);
            outline=selection.AddComponent<LineRenderer>();outline.sharedMaterial=outlineMaterial;outline.useWorldSpace=false;
            outline.startWidth=outline.endWidth=.0015f;outline.numCapVertices=2;outline.numCornerVertices=2;
            outline.shadowCastingMode=ShadowCastingMode.Off;outline.receiveShadows=false;outline.enabled=false;
            journal.SpreadChanged+=SpreadChanged;screenWidth=Screen.width;screenHeight=Screen.height;
            SpreadChanged();
        }

        private Transform Page(int leaf)=>leaf==0?journal.leftPage:journal.rightPage;
        private int Key(int leaf)=>(journal.CurrentPage-ExpeditionJournal.FirstSpread)*2+leaf;
        public JournalInkPage GetInk(int spread,int leaf)
        {
            pages.TryGetValue((spread-ExpeditionJournal.FirstSpread)*2+leaf,out var ink);return ink;
        }
        public SavedInk[] CaptureInk()
        {
            var result=new List<SavedInk>();
            foreach(var pair in pages)
            {
                if(!savedInk.TryGetValue(pair.Key,out var saved))
                {
                    saved=new SavedInk{leaf=pair.Key,compressed=ShiftSaveRepository.EncodeInk(pair.Value.Pixels)};
                    savedInk[pair.Key]=saved;
                }
                result.Add(saved);
            }
            return result.ToArray();
        }
        public void RestoreInk(SavedInk[] saved)
        {
            CancelGesture();pages.Clear();savedInk.Clear();
            foreach(var leaf in saved)
            {
                var page=new JournalInkPage();System.Array.Copy(leaf.pixels,page.Pixels,page.Pixels.Length);
                pages.Add(leaf.leaf,page);savedInk.Add(leaf.leaf,leaf);
            }
            Upload(0);Upload(1);
        }
        private void Upload(int leaf)
        {
            pages.TryGetValue(Key(leaf),out var ink);
            textures[leaf].SetPixelData(ink==null?empty:ink.Pixels,0);textures[leaf].Apply(false,false);
        }
        private void SpreadChanged(){CancelGesture();Upload(0);Upload(1);}
        public void CancelGesture()
        {
            gesture=Gesture.None;hasLastPoint=false;activeLeaf=-1;contour.Clear();
            if(outline!=null){outline.enabled=false;outline.positionCount=0;}
        }
        private bool Available => app.Stage==AppStage.Room&&room.CurrentFocus=="journal"&&!app.IsOverlayOpen&&!app.UI.IsAuditOpen;
        public void Tick()
        {
            if(!Available || screenWidth!=Screen.width || screenHeight!=Screen.height)CancelGesture();
            screenWidth=Screen.width;screenHeight=Screen.height;
            OwnsPointer=false;
            if(!app.UI.AcceptPhysicalInput)return;
            OwnsPointer=ProcessPointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),Input.GetMouseButtonUp(0),Input.GetMouseButtonDown(1),Input.GetMouseButton(1),Input.GetMouseButtonUp(1));
        }

        /// <summary>Shared by the physical mouse and real-player gesture checks; coordinates are screen pixels.</summary>
        public bool ProcessPointer(Vector2 screen,bool leftDown,bool leftHeld,bool leftUp,bool rightDown,bool rightHeld,bool rightUp)
        {
            if(rightUp||!rightHeld)rightCaptured=false;
            if(!Available||app.UI.IsPointerOverControl(screen)||app.UI.InputConsumedThisFrame){CancelGesture();return rightCaptured;}
            bool hit=TryPoint(screen,out int leaf,out Vector2 point,out float z);
            if(rightDown&&(hit||gesture!=Gesture.None))rightCaptured=true;
            bool consumed=hit||gesture!=Gesture.None||rightCaptured;
            if(!rig.IsSettled){CancelGesture();return consumed;}
            if(gesture==Gesture.None)
            {
                if(leftDown&&hit)
                {
                    if(z<=NavigationTop){journal.Turn(leaf==0?-1:1);app.Sound.PlayClick();return true;}
                    gesture=Gesture.Pencil;activeLeaf=leaf;hasLastPoint=false;
                }
                else if(rightDown&&hit)
                {
                    gesture=Gesture.Lasso;activeLeaf=leaf;contour.Clear();outline.transform.SetParent(Page(leaf),false);
                }
            }
            if(gesture==Gesture.Pencil)
            {
                if(leftUp||!leftHeld){CancelGesture();return consumed;}
                if(!hit||z<=NavigationTop){hasLastPoint=false;return consumed;}
                if(leaf!=activeLeaf){activeLeaf=leaf;hasLastPoint=false;}
                if(!hasLastPoint||Vector2.SqrMagnitude(point-lastPoint)>.09f)
                {
                    if(!pages.TryGetValue(Key(leaf),out var ink)){ink=new JournalInkPage();pages.Add(Key(leaf),ink);}
                    savedInk.Remove(Key(leaf));
                    ink.Draw(hasLastPoint?lastPoint:point,point);lastPoint=point;hasLastPoint=true;Upload(leaf);
                }
            }
            else if(gesture==Gesture.Lasso)
            {
                if(rightUp||!rightHeld||!hit||leaf!=activeLeaf){CancelGesture();return consumed;}
                ExtendContour(point);
            }
            return consumed;
        }

        private bool TryPoint(Vector2 screen,out int leaf,out Vector2 point,out float localZ)
        {
            var ray=room.WorldCamera.ScreenPointToRay(screen);
            for(int i=0;i<2;i++)
            {
                var page=Page(i);var plane=new Plane(page.up,page.TransformPoint(new Vector3(0,.0088f,0)));
                if(!plane.Raycast(ray,out float distance))continue;
                Vector3 local=page.InverseTransformPoint(ray.GetPoint(distance));
                if(Mathf.Abs(local.x)>HalfWidth-.003f||Mathf.Abs(local.z)>HalfHeight-.003f)continue;
                leaf=i;localZ=local.z;
                point=new Vector2((local.x/(HalfWidth*2)+.5f)*(JournalInkPage.Width-1),(local.z/(HalfHeight*2)+.5f)*(JournalInkPage.Height-1));return true;
            }
            leaf=-1;point=default;localZ=0;return false;
        }
        private void ExtendContour(Vector2 point)
        {
            if(contour.Count>0&&Vector2.SqrMagnitude(point-contour[contour.Count-1])<4)return;
            if(contour.Count>=MaxContourPoints){CancelGesture();return;}
            if(contour.Count>=3)
            {
                var previous=contour[contour.Count-1];
                for(int i=0;i<contour.Count-2;i++)
                {
                    if(!Intersection(previous,point,contour[i],contour[i+1],out var crossing))continue;
                    closed.Clear();closed.Add(crossing);
                    for(int j=i+1;j<contour.Count;j++)closed.Add(contour[j]);
                    if(Area(closed)>20){EraseClosed();return;}
                }
                if(contour.Count>=3&&Vector2.Distance(point,contour[0])<7)
                {
                    closed.Clear();closed.AddRange(contour);
                    if(Area(closed)>20){EraseClosed();return;}
                }
            }
            contour.Add(point);outline.positionCount=contour.Count;outline.enabled=contour.Count>1;
            for(int i=0;i<contour.Count;i++)outline.SetPosition(i,LocalPoint(contour[i]));
        }
        private static Vector3 LocalPoint(Vector2 p)=>new Vector3((p.x/(JournalInkPage.Width-1)-.5f)*HalfWidth*2,.010f,(p.y/(JournalInkPage.Height-1)-.5f)*HalfHeight*2);
        private void EraseClosed()
        {
            if(pages.TryGetValue(Key(activeLeaf),out var ink)&&ink.Erase(closed)){savedInk.Remove(Key(activeLeaf));Upload(activeLeaf);}
            CancelGesture(); // The captured RMB stays owned until release, so the camera cannot jump.
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        private static bool Intersection(Vector2 a,Vector2 b,Vector2 c,Vector2 d,out Vector2 point)
        {
            Vector2 r=b-a,s=d-c;float denominator=Cross(r,s);point=default;
            if(Mathf.Abs(denominator)<.00001f)return false;
            float t=Cross(c-a,s)/denominator,u=Cross(c-a,r)/denominator;
            if(t<0||t>1||u<0||u>1)return false;
            point=a+r*t;return true;
        }
        private static float Area(List<Vector2> polygon)
        {
            float sum=0;for(int i=0,j=polygon.Count-1;i<polygon.Count;j=i++)sum+=Cross(polygon[j],polygon[i]);return Mathf.Abs(sum)*.5f;
        }
        private void OnApplicationFocus(bool focused){if(!focused)CancelGesture();}
        private void OnDestroy()
        {
            if(journal!=null)journal.SpreadChanged-=SpreadChanged;
            foreach(var t in textures)if(t!=null)Destroy(t);
            foreach(var m in materials)if(m!=null)Destroy(m);
            if(overlayMesh!=null)Destroy(overlayMesh);if(outlineMaterial!=null)Destroy(outlineMaterial);
        }
    }
}

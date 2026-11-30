#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Signal.Room;
using UnityEngine;

namespace Signal.Core
{
    internal static class DrawerChecks
    {
        public static IEnumerator Run(StationDirector app,Action<bool,string> check,Func<string,IEnumerator> capture,Func<string,Vector3,Vector3,IEnumerator> captureView)
        {
            var room=app.CurrentRoom;var drawers=room.GetComponentsInChildren<StationDrawer>();
            check(drawers.Length==2,"Expected two inspectable drawers");
            foreach(var drawer in drawers)
            {
                check(!drawer.IsOpen&&!drawer.IsMoving,"A new drawer must start closed and dormant");
                check(drawer.ContentsRoot!=null&&!drawer.ContentsRoot.gameObject.activeInHierarchy,"Closed drawer contents still participate in rendering");
                foreach(var renderer in drawer.GetComponentsInChildren<MeshRenderer>())check(!renderer.isPartOfStaticBatch,"Moving drawer geometry was statically batched");
                var target=drawer.GetComponent<StationInteractable>();
                room.Focus(drawer.focusId);yield return new WaitForSecondsRealtime(1.5f);
                var ray=new Ray(new Vector3(drawer.closedPosition.x,1.55f,-.72f),drawer.transform.position-new Vector3(drawer.closedPosition.x,1.55f,-.72f));
                check(Physics.Raycast(ray,out var hit,8)&&hit.collider.GetComponentInParent<StationDrawer>()==drawer,"Drawer front cannot be clicked from its inspection view");
                room.Activate(target);yield return new WaitForSecondsRealtime(.13f);
                check(drawer.IsOpen&&drawer.IsMoving&&Vector3.Distance(drawer.transform.localPosition,drawer.closedPosition)>.01f,"Drawer did not animate opening");
                check(drawer.ContentsRoot.gameObject.activeInHierarchy,"Opening drawer did not reveal its contents");
                CheckRunners(drawer,check);
                var reversing=drawer.transform.localPosition;room.Activate(target);
                check(Vector3.Distance(drawer.transform.localPosition,reversing)<.0001f,"Reversing drawer snapped its position");
                yield return new WaitForSecondsRealtime(.85f);
                yield return WaitForMotion(drawer);
                check(!drawer.IsOpen&&!drawer.IsMoving&&Vector3.Distance(drawer.transform.localPosition,drawer.closedPosition)<.0001f,"Drawer did not return exactly closed");
                check(!drawer.ContentsRoot.gameObject.activeInHierarchy,"Closing drawer did not stop rendering its contents");
                app.ToggleQuietPause();room.Activate(target);yield return new WaitForSecondsRealtime(1.5f);
                check(app.IsQuietPaused&&Time.timeScale==0&&drawer.IsOpen&&!drawer.IsMoving,"Quiet pause blocked drawer inspection");
                check(Mathf.Abs(drawer.transform.localPosition.z-(drawer.closedPosition.z-drawer.travel))<.0001f,"Drawer opening exceeded its runner travel");
                var inside=drawer.transform.TransformPoint(new Vector3(0,-.082f,.28f));
                var insideRay=room.WorldCamera.ScreenPointToRay(room.WorldCamera.WorldToScreenPoint(inside));
                bool insideFound=Physics.Raycast(insideRay,out var insideHit,8);
                check(insideFound&&insideHit.collider.GetComponentInParent<StationDrawer>()==drawer,"Open drawer interior cannot be clicked to close: "+(insideFound?insideHit.collider.name:"no collider"));
                CheckRunners(drawer,check);
                foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    app.Preferences.SetLanguage(language);yield return null;yield return null;
                    foreach(var label in drawer.GetComponentsInChildren<TextMesh>())
                    {
                        check(label.text!="2 A","Obsolete fuse marking remains visible");
                        var binding=label.GetComponent<LocalizedWorldLabel>();
                        if(binding==null||binding.MaximumSize.x<=0)continue;
                        var size=label.GetComponent<Renderer>().localBounds.size;
                        check(size.x<=binding.MaximumSize.x+.001f&&size.y<=binding.MaximumSize.y+.001f,"Drawer label exceeds its printing area: "+label.text+" "+size+" / "+binding.MaximumSize);
                    }
                    yield return capture(drawer.focusId+"-open-"+language);
                    var center=drawer.transform.TransformPoint(new Vector3(0,-.06f,.30f));
                    yield return captureView(drawer.focusId+"-labels-"+language,center+new Vector3(0,.72f,-.23f),center);
                }
                app.Preferences.SetLanguage(GameLanguage.Russian);
                yield return capture(drawer.focusId+"-open");
                float side=Mathf.Sign(drawer.closedPosition.x);
                yield return captureView(drawer.focusId+"-runners",new Vector3(side*2.60f,1.35f,-1.00f),new Vector3(side*1.8f,.70f,.26f));
                app.ToggleQuietPause();room.Activate(target);yield return new WaitForSecondsRealtime(.12f);
                app.TogglePause();var paused=drawer.transform.localPosition;bool state=drawer.IsOpen;
                room.Activate(target);yield return new WaitForSecondsRealtime(.3f);
                check(drawer.IsOpen==state&&Vector3.Distance(drawer.transform.localPosition,paused)<.0001f,"Modal pause allowed drawer animation or interaction");
                app.TogglePause();yield return new WaitForSecondsRealtime(.85f);
                yield return WaitForMotion(drawer);
                check(!drawer.IsOpen&&!drawer.IsMoving&&Vector3.Distance(drawer.transform.localPosition,drawer.closedPosition)<.0001f,"Drawer failed to finish after modal pause");
            }
            room.ReturnToDesk();yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("SIGNAL DRAWERS: two hollow pedestals, independent moving geometry, clickable fronts, smooth reversal, exact limits, dormant idle, quiet-pause inspection and modal-pause safety passed");
        }
        private static IEnumerator WaitForMotion(StationDrawer drawer)
        {
            float deadline=Time.realtimeSinceStartup+3;
            while(drawer.IsMoving&&Time.realtimeSinceStartup<deadline)yield return null;
        }
        private static void CheckRunners(StationDrawer drawer,Action<bool,string> check)
        {
            check(drawer.intermediateRunners!=null,"Drawer has no telescoping support");
            var shell=drawer.transform.parent.Find(drawer.closedPosition.x<0?"Left pedestal shell":"Right pedestal shell");
            var fixedRails=shell.GetComponentsInChildren<MeshFilter>();
            foreach(var middle in drawer.intermediateRunners.GetComponentsInChildren<MeshFilter>())
            {
                if(middle.name!="Intermediate runner web")continue;
                var mid=Bounds(middle);bool attachedToCabinet=false,attachedToDrawer=false;
                foreach(var rail in fixedRails)
                    if(rail.name=="Fixed runner"&&mid.Intersects(Bounds(rail)))attachedToCabinet=true;
                foreach(var rail in drawer.GetComponentsInChildren<MeshFilter>())
                    if(rail.name=="Sliding runner"&&mid.Intersects(Bounds(rail)))attachedToDrawer=true;
                check(attachedToCabinet&&attachedToDrawer,"Telescoping runner is disconnected from the cabinet or drawer");
            }
        }
        private static Bounds Bounds(MeshFilter filter)
        {
            // Static batching may give a filter a shared mesh spanning more than this rail.
            return filter.GetComponent<Renderer>().bounds;
        }
    }
}

#endif

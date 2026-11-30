#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Signal.Room;
using UnityEngine;

namespace Signal.Core
{
    /// <summary>Opt-in player checks for real notebook gestures, clipping, persistence and pause routing.</summary>
    internal static class JournalDrawingChecks
    {
        public static IEnumerator Run(StationDirector app,Action<bool,string> check,Func<string,IEnumerator> capture)
        {
            var room=app.CurrentRoom;var journal=room.Journal;var drawing=room.Drawing;
            yield return new WaitForSecondsRealtime(.4f);
            var cameraRig=room.WorldCamera.GetComponent<StationCameraRig>();float settleDeadline=Time.realtimeSinceStartup+4;
            while(!cameraRig.IsSettled&&Time.realtimeSinceStartup<settleDeadline)yield return null;
            check(room.CurrentFocus=="journal"&&cameraRig.IsSettled,"Notebook camera did not settle before gesture checks");
            check(drawing.StoredLeafCount==0,"A fresh shift must not allocate ink masks for blank leaves");
            int spread=journal.CurrentPage;
            var portrait=journal.leftPage.Find("Dossier left content/Personnel photograph").GetComponent<Renderer>().sharedMaterial.mainTexture;
            Stroke(room,0,new Vector2(-.11f,.055f),new Vector2(.11f,.055f));
            Stroke(room,0,new Vector2(-.11f,-.075f),new Vector2(.11f,-.075f));
            Stroke(room,1,new Vector2(-.11f,.025f),new Vector2(.11f,.025f));
            var left=drawing.GetInk(spread,0);var right=drawing.GetInk(spread,1);
            check(left!=null&&right!=null&&Pixel(left,Vector2.up*.055f)>0,"Pencil drag did not reach the leaf mask");
            check(journal.CurrentPage==spread,"Pencil stroke flipped the notebook");
            var overlay=(Texture2D)journal.leftPage.Find("Player pencil drawing").GetComponent<Renderer>().sharedMaterial.mainTexture;
            var center=PixelPosition(Vector2.up*.055f);
            check(overlay.GetPixel(center.x,center.y).a>.1f,"Pencil mask was not uploaded to the visible overlay");
            yield return capture("journal-pencil-before");
            var rectangle=new[]{new Vector2(-.045f,.02f),new Vector2(.045f,.02f),new Vector2(.045f,.085f),new Vector2(-.045f,.085f),new Vector2(-.0448f,.0202f)};
            Pointer(room,0,rectangle[0],rightDown:true,rightHeld:true);
            for(int i=1;i<rectangle.Length-1;i++)Pointer(room,0,rectangle[i],rightHeld:true);
            check(drawing.BlocksLook,"Erase contour did not capture RMB away from camera look");
            yield return capture("journal-erase-contour");
            Pointer(room,0,rectangle[4],rightHeld:true);
            check(drawing.BlocksLook,"Closing a contour released camera look before RMB release");
            Pointer(room,0,rectangle[4],rightUp:true);
            check(!drawing.BlocksLook,"RMB capture remained after release");
            check(Pixel(left,new Vector2(0,.055f))==0,"Closed contour did not erase its interior");
            check(Pixel(left,new Vector2(-.09f,.055f))>0&&Pixel(left,new Vector2(0,-.075f))>0,"Contour erased pencil outside its interior");
            check(Pixel(right,new Vector2(.08f,.025f))>0,"Left-leaf eraser damaged the right leaf");
            check(journal.leftPage.Find("Dossier left content/Personnel photograph").GetComponent<Renderer>().sharedMaterial.mainTexture==portrait,"Eraser modified printed dossier content");
            int count=InkCount(left);
            Pointer(room,0,new Vector2(-.12f,-.11f),rightDown:true,rightHeld:true);
            Pointer(room,0,new Vector2(.12f,-.11f),rightHeld:true);
            Pointer(room,0,new Vector2(.12f,-.04f),rightHeld:true);
            Pointer(room,0,new Vector2(.12f,-.04f),rightUp:true);
            check(InkCount(left)==count,"Releasing an unclosed contour erased ink");
            // Cross an earlier edge away from the starting point: the newly closed loop must work too.
            var crossing=new[]{new Vector2(-.12f,-.04f),new Vector2(.12f,-.04f),new Vector2(.12f,.09f),new Vector2(-.04f,.09f),new Vector2(-.04f,-.09f)};
            Pointer(room,1,crossing[0],rightDown:true,rightHeld:true);
            for(int i=1;i<crossing.Length;i++)Pointer(room,1,crossing[i],rightHeld:true);
            Pointer(room,1,crossing[4],rightUp:true);
            check(Pixel(right,new Vector2(.08f,.025f))==0&&Pixel(right,new Vector2(-.09f,.025f))>0,"Self-intersecting contour failed to isolate its closed loop");
            journal.Turn(1);
            check(drawing.GetInk(spread+1,0)==null&&overlay.GetPixel(center.x,center.y).a==0,"Ink leaked to another spread");
            journal.Turn(-1);
            check(ReferenceEquals(drawing.GetInk(spread,0),left)&&Pixel(left,new Vector2(-.09f,.055f))>0,"Page turning lost pencil notes");
            Pointer(room,0,new Vector2(0,-.19f),leftDown:true,leftHeld:true);Pointer(room,0,new Vector2(0,-.19f),leftUp:true);
            check(journal.CurrentPage==spread-1,"Left footer did not turn backward: current="+journal.CurrentPage+" expected="+(spread-1));
            Pointer(room,1,new Vector2(0,-.19f),leftDown:true,leftHeld:true);Pointer(room,1,new Vector2(0,-.19f),leftUp:true);
            check(journal.CurrentPage==spread,"Right footer did not turn forward");
            app.ToggleQuietPause();yield return new WaitForSecondsRealtime(.2f);
            Stroke(room,1,new Vector2(-.1f,-.09f),new Vector2(.1f,-.09f));
            check(app.IsQuietPaused&&Time.timeScale==0&&Pixel(right,new Vector2(0,-.09f))>0,"Quiet pause blocked notebook drawing");
            app.ToggleQuietPause();app.TogglePause();yield return new WaitForSecondsRealtime(.1f);
            count=InkCount(left);Stroke(room,0,new Vector2(-.1f,-.12f),new Vector2(.1f,-.12f));
            check(InkCount(left)==count,"Modal pause let mouse gestures through to the notebook");
            app.TogglePause();yield return new WaitForSecondsRealtime(.2f);
            var concave=new JournalInkPage();concave.Draw(new Vector2(100,300),new Vector2(400,300));
            concave.Erase(new[]{new Vector2(150,200),new Vector2(350,200),new Vector2(350,400),new Vector2(280,400),new Vector2(280,270),new Vector2(220,270),new Vector2(220,400),new Vector2(150,400)});
            check(concave.Pixels[300*JournalInkPage.Width+180]==0&&concave.Pixels[300*JournalInkPage.Width+320]==0&&concave.Pixels[300*JournalInkPage.Width+250]>0&&concave.Pixels[300*JournalInkPage.Width+110]>0,"Concave contour fill erased the wrong region");
            yield return capture("journal-pencil-after");
            Debug.Log("SIGNAL JOURNAL DRAWING: pencil, visible mask, closed/self-intersecting/concave erasure, outside preservation, unclosed cancellation, page isolation, footer navigation, quiet/modal pause and RMB ownership passed");
        }
        private static Vector2Int PixelPosition(Vector2 local)=>new Vector2Int(Mathf.RoundToInt((local.x/.33f+.5f)*(JournalInkPage.Width-1)),Mathf.RoundToInt((local.y/.43f+.5f)*(JournalInkPage.Height-1)));
        private static byte Pixel(JournalInkPage page,Vector2 local){var p=PixelPosition(local);return page.Pixels[p.y*JournalInkPage.Width+p.x];}
        private static int InkCount(JournalInkPage page){int count=0;foreach(byte value in page.Pixels)if(value!=0)count++;return count;}
        private static void Stroke(StationRoom room,int leaf,Vector2 from,Vector2 to)
        {
            Pointer(room,leaf,from,leftDown:true,leftHeld:true);
            for(int i=1;i<=16;i++)Pointer(room,leaf,Vector2.Lerp(from,to,i/16f),leftHeld:true);
            Pointer(room,leaf,to,leftUp:true);
        }
        private static void Pointer(StationRoom room,int leaf,Vector2 local,bool leftDown=false,bool leftHeld=false,bool leftUp=false,bool rightDown=false,bool rightHeld=false,bool rightUp=false)
        {
            var page=leaf==0?room.Journal.leftPage:room.Journal.rightPage;
            Vector2 screen=room.WorldCamera.WorldToScreenPoint(page.TransformPoint(new Vector3(local.x,.0088f,local.y)));
            room.Drawing.ProcessPointer(screen,leftDown,leftHeld,leftUp,rightDown,rightHeld,rightUp);
        }
    }
}

#endif

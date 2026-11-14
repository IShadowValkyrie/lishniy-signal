using System;
using System.IO;
using Signal.Core;
using Signal.Room;
using UnityEngine;

namespace Signal.Editor
{
    /// <summary>Author-only integration checks. Opaque proofs are read from an external private file.</summary>
    public static class CipherNotebookChecks
    {
        [Serializable] private sealed class Proof {public string id="",code="";}
        [Serializable] private sealed class Pack {public Proof[] proofs=new Proof[0];}
        public static string ProofPath
        {
            get {var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-signal-cipher-proof-file");return i>=0&&i+1<args.Length?args[i+1]:null;}
        }
        private static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException("Cipher check: "+message);}
        public static void Run(StationDirector app)
        {
            var pack=JsonUtility.FromJson<Pack>(File.ReadAllText(ProofPath));
            Check(pack.proofs.Length==5,"five external proofs required");
            string[] codes=new string[5];
            for(int i=0;i<5;i++){foreach(var proof in pack.proofs)if(proof.id=="K"+(i+1))codes[i]=proof.code;Check(codes[i]!=null,"external proof missing");}
            var progress=app.Discoveries;
            Check(progress.CipherCount==0&&progress.FifthRecord==null,"test profile must be isolated");
            app.OpenCipherNotebook(true);Check(!app.IsOverlayOpen,"fifth page opened before permit");
            Check(!progress.SubmitCipherCode("K1","invalid",out _),"invalid proof accepted");
            Check(!progress.SubmitCipherCode("K1",codes[1],out _),"proof from another page accepted");
            Check(!progress.SubmitCipherCode("K5",codes[4],out _),"fifth proof accepted before discovery");
            int events=0;Action<string> onFound=id=>events++;progress.CipherFound+=onFound;
            try
            {
                Check(progress.SubmitCipherCode("K1",codes[0].ToLowerInvariant().Insert(16," "),out bool fresh)&&fresh,"normalization or first proof failed");
                Check(progress.SubmitCipherCode("K1",codes[0],out fresh)&&!fresh&&events==1,"duplicate achievement");
                for(int i=1;i<4;i++)Check(progress.SubmitCipherCode("K"+(i+1),codes[i],out fresh)&&fresh,"proof or authenticated envelope failed");
                Check(progress.FifthRecord!=null&&!progress.FifthNoteFound&&progress.CipherCount==4,"permit must reveal only encrypted record");
                Check(!progress.SubmitCipherCode("K5",codes[4],out _),"finding note was bypassed");
                string focus=progress.FifthRecord.drawerFocus;
                StationDrawer selected=null;foreach(var drawer in app.CurrentRoom.GetComponentsInChildren<StationDrawer>())if(drawer.focusId==focus)selected=drawer;
                Check(selected!=null,"drawer missing");selected.Restore(true);app.CurrentRoom.Focus(focus);
                Check(app.CurrentRoom.CanInspectCipherNote,"compartment unavailable after permit");
                app.OpenCipherNotebook(true);
                Check(app.IsOverlayOpen&&progress.FifthNoteFound&&progress.CipherCount==4,"opening note must not award achievement");
                Check(app.CurrentRoom.transform.Find("Folded fifth cipher note")==null&&selected.transform.Find("Folded fifth cipher note")!=null,"physical note missing from drawer");
                app.CloseCipherNotebook();Check(!app.IsPaused&&!app.IsOverlayOpen&&Time.timeScale==1,"reader did not restore running state");
                Check(progress.SubmitCipherCode("K5",codes[4],out fresh)&&fresh&&progress.CipherCount==5&&events==5,"fifth achievement failed");
                app.ToggleQuietPause();app.OpenCipherNotebook();app.CloseCipherNotebook();Check(app.IsQuietPaused&&!app.IsOverlayOpen,"quiet pause not preserved");app.ToggleQuietPause();
                Persistence(codes);
                selected.Restore(false);app.CurrentRoom.SnapToDesk();app.OpenCipherNotebook();
                Check(app.IsOverlayOpen&&Time.timeScale==0,"reader modal failed");
            }
            finally {progress.CipherFound-=onFound;}
            Debug.Log("SIGNAL CIPHER CHECKS PASS: five proofs, envelope, drawer gating, persistence and modal pause.");
        }
        public static void ShowPageForCapture(StationDirector app,int index)
        {
            Check(index>=0&&index<5,"capture page out of range");
            if(index<4)
            {
                var field=typeof(Signal.Presentation.StationUI).GetField("cipherIndex",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                Check(field!=null,"reader tab state missing");field.SetValue(app.UI,index);app.UI.ShowCipherNotebook();
            }
            else
            {
                app.CloseCipherNotebook();var focus=app.Discoveries.FifthRecord.drawerFocus;
                foreach(var drawer in app.CurrentRoom.GetComponentsInChildren<StationDrawer>())if(drawer.focusId==focus)drawer.Restore(true);
                app.CurrentRoom.Focus(focus);app.OpenCipherNotebook(true);
            }
        }

        public static void CaptureNoteInRoom(StationDirector app)
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-cipher-note-review")<0)return;
            var focus=app.Discoveries.FifthRecord.drawerFocus;StationDrawer selected=null;
            foreach(var drawer in app.CurrentRoom.GetComponentsInChildren<StationDrawer>())if(drawer.focusId==focus)selected=drawer;
            Check(selected!=null,"note review drawer missing");selected.Restore(true);
            var note=selected.transform.Find("Folded fifth cipher note");Check(note!=null,"note review physical slip missing");
            var go=new GameObject("Cipher note review camera");var view=go.AddComponent<Camera>();view.CopyFrom(app.CurrentRoom.WorldCamera);view.enabled=false;
            var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                view.targetTexture=target;
                float x=selected.transform.position.x;Vector3 center=note.position;
                var poses=new[]{new Vector3(x*.35f,1.63f,-1.0f),new Vector3(x+.28f,1.65f,-.25f),center+new Vector3(.025f,.43f,-.012f)};
                var looks=new[]{new Vector3(x,.85f,.25f),new Vector3(x,.68f,.06f),center};
                string[] names={"cipher-note-location","cipher-note-drawer","cipher-note-close"};
                for(int i=0;i<poses.Length;i++)
                {
                    view.transform.position=poses[i];view.transform.LookAt(looks[i]);view.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes("Builds/SmokeTest/"+names[i]+".png",image.EncodeToPNG());
                }
            }
            finally{RenderTexture.active=previous;view.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
            selected.Restore(false);
        }

        private static void Persistence(string[] codes)
        {
            string key="Signal.Test.CipherPersistence."+Guid.NewGuid().ToString("N");
            using(var first=new DiscoveryCollection(key))
            {
                for(int i=0;i<4;i++)Check(first.SubmitCipherCode("K"+(i+1),codes[i],out _),"persist proof failed");
                first.RevealFifthNote();Check(first.SubmitCipherCode("K5",codes[4],out _),"persist fifth failed");
                string cache=PlayerPrefs.GetString(key+".FifthRecord","");foreach(string code in codes)Check(!cache.Contains(code),"raw proof saved to cache");
                using(var restored=new DiscoveryCollection(key))Check(restored.CipherCount==5&&restored.FifthRecord!=null&&restored.FifthNoteFound,"reload lost discoveries");
            }
            Check(!PlayerPrefs.HasKey(key+".FifthRecord"),"test profile cleanup failed");
        }
    }
}

using System;
using System.Linq;
using Signal.Communications;
using Signal.Core;
using Signal.Narrative;
using Signal.Persistence;
using UnityEngine;
using UnityEngine.UIElements;
namespace Signal.Editor
{
    public static class MimicChecks
    {
        public static void Drain(MimicInvestigation m){int guard=0;while(m.Current!=null){if(++guard>150)throw new Exception("Narrative queue loop");m.Next();}Require(MimicInvestigation.Valid(m.State),"Invalid resulting story state");}
        public static void Choose(MimicInvestigation m,string id){var c=m.Choices().FirstOrDefault(x=>x.Id==id);Require(c!=null,"Unavailable choice: "+id);c.Select();Drain(m);}
        private static MimicInvestigation Clone(MimicInvestigation m)=>new MimicInvestigation(new TransmissionLog(),JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(m.State)));
        public static void RestorePower(MimicInvestigation m)
        {Choose(m,"generator"+m.Slot(0));Choose(m,"heating"+m.Slot(m.HeatTechnician));Choose(m,"divideShelter");Choose(m,"dispatchRepair");Choose(m,"completeRepair");}
        public static void Run()
        {
            foreach(string name in new[]{"MimicGoodArrival","MimicGoodTea","MimicNeutralRooms","MimicNeutralWindow","MimicBadEntry","MimicBadOutside","MimicBadRadio"})Require(Resources.Load<Texture2D>("Art/Endings/"+name)!=null,"Missing ending illustration "+name);
            int worlds=0;var routes=new int[2,2];
            foreach(var slots in Permutations(new[]{0,1,2,3},0))for(int identity=0;identity<3;identity++)for(int swap=0;swap<2;swap++)for(int first=0;first<2;first++)for(int side=0;side<2;side++)
            {
                var log=new TransmissionLog();var m=new MimicInvestigation(log,worlds+1);m.State.identity=identity;m.State.swap=swap;m.State.slots=(int[])slots.Clone();
                Choose(m,"begin");Choose(m,"meet"+first);routes[first,m.State.first]++;
                Require(m.FirstMinutes==(first==0?6:12),"Travel time discloses identity");
                Choose(m,"return");RestorePower(m); // All evidence remains accessible at the checkpoint.
                Choose(m,"history");Choose(m,"objects");if(identity==1)Choose(m,"match");
                var gate=Clone(m);Choose(m,side==0?"isolate01":"isolate10");
                Require(m.Isolated(0)&&m.Isolated(1),"Claimants not separated");Choose(m,"heat");
                Choose(m,"admit"+m.Slot(2));Choose(m,"admit"+m.Slot(3));
                Require(m.State.outcome==0,"Safe escorts caused a premature ending");
                Require(!m.Choices().Any(c=>c.Id=="abandon"),"Safe shelter can be retroactively withdrawn");
                var neutral=Clone(m);Choose(neutral,"defer");Require(neutral.State.outcome==2,"Neutral unavailable");
                var wrong=Clone(m);Choose(wrong,"admit"+wrong.Slot(1));Require(wrong.State.outcome==3,"Mimic entry not bad");
                Choose(m,"admit"+m.Slot(0));Require(m.State.outcome==1,"Good unavailable");
                var pair=Clone(gate);Choose(pair,"admit"+pair.Slot(2));Require(pair.WouldLeavePair(3),"No unsafe-pair warning");Choose(pair,"admit"+pair.Slot(3));Require(pair.State.trapped&&pair.State.victim==0&&!pair.Choices().Any(c=>c.Id.StartsWith("isolate")),"Pair did not lock bad ending");Choose(pair,"admit"+pair.Slot(0));Require(pair.State.outcome==3,"Refusing the mimic after trapping a victim was recoverable");Require(Signal.Presentation.StationUI.EndingFrame(pair.State)=="MimicBadRadio","Final bad image selection failed");
                var early=Clone(gate);Choose(early,"admit"+early.Slot(0));Choose(early,"isolate01");Choose(early,"admit"+early.Slot(2));Choose(early,"admit"+early.Slot(3));Require(early.State.outcome==1,"Early true admission cannot recover safely");
                var cold=Clone(gate);Choose(cold,"abandon");Require(cold.State.outcome==3&&cold.State.victim>=0,"Refusal not resolved");
                var roundTrip=Clone(gate);var scene=roundTrip.Choices().First(c=>c.Id=="isolate01");scene.Select();
                var saved=Clone(roundTrip);Require(saved.Current.id==roundTrip.Current.id&&saved.State.inside==roundTrip.State.inside,"Mid-line resume changed story");Drain(saved);
                var invalid=JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(gate.State));invalid.slots[1]=invalid.slots[0];Require(!MimicInvestigation.Valid(invalid),"Duplicate saved contacts accepted");
                Require(!log.Entries.Any(e=>e.Source.Contains("Мимик")||e.Text.Contains("{H}")),"Truth label or unresolved token in transcript");
                worlds++;
            }
            Require(worlds==576&&routes[0,0]==routes[0,1]&&routes[1,0]==routes[1,1],"Location is correlated with role");
            Debug.Log("SIGNAL MIMIC MODEL PASS: 576 configurations; all three endings, both destinations, early admission, safe isolation, unsafe pairs, heating and mid-line persistence.");
        }
        private static System.Collections.Generic.IEnumerable<int[]> Permutations(int[] a,int i)
        {
            if(i==a.Length){yield return (int[])a.Clone();yield break;}
            for(int j=i;j<a.Length;j++){int t=a[i];a[i]=a[j];a[j]=t;foreach(var p in Permutations(a,i+1))yield return p;t=a[i];a[i]=a[j];a[j]=t;}
        }
        public static void CaptureCheckpoint(StationDirector app)
        {
            var checkpoint=app.CurrentRoom.GetComponent<Signal.Room.CheckpointView>();Require(checkpoint!=null&&checkpoint.Bound,"Live CCTV not bound to security monitor");
            CaptureTexture(checkpoint.Image,"mimic-checkpoint-feed");
            var cam=app.CurrentRoom.WorldCamera;var original=cam.targetTexture;var target=RenderTexture.GetTemporary(1920,1080,24);
            try{cam.targetTexture=target;cam.Render();CaptureTexture(target,"mimic-checkpoint-room");}finally{cam.targetTexture=original;RenderTexture.ReleaseTemporary(target);}
        }
        private static void CaptureTexture(RenderTexture source,string name)
        {
            var previous=RenderTexture.active;var texture=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);
            try{RenderTexture.active=source;texture.ReadPixels(new Rect(0,0,source.width,source.height),0,0);texture.Apply();System.IO.File.WriteAllBytes("Builds/SmokeTest/"+name+".png",texture.EncodeToPNG());}
            finally{RenderTexture.active=previous;UnityEngine.Object.Destroy(texture);}
        }
        public static void Click(StationDirector app,string id)
        {
            var root=app.UI.GetComponent<UIDocument>().rootVisualElement;var button=root.Q<Button>(id);Require(button!=null,"Missing mouse target "+id);
            var origin=RuntimePanelUtils.ScreenToPanel(root.panel,Vector2.zero);var edge=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(Screen.width,Screen.height));var point=button.worldBound.center;
            var screen=new Vector2((point.x-origin.x)/(edge.x-origin.x)*Screen.width,(1-(point.y-origin.y)/(edge.y-origin.y))*Screen.height);
            app.UI.ProcessPointer(screen,true,false);app.UI.ProcessPointer(screen,false,true);
        }
        public static void Require(bool value,string message){if(!value)throw new Exception(message);}
    }
}

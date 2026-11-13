using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Received channel availability and speech, independent of the prologue and crew identities.</summary>
    public sealed class StationSignalDisplay : MonoBehaviour
    {
        private StationRoom room;
        private StationDirector app;
        private Material display;
        private readonly TextMesh[] labels=new TextMesh[4];
        private Vector4 contacts, speaking;
        private Vector4 shownContacts=Vector4.zero, shownSpeaking=Vector4.zero;
        private bool animating;
        public Vector4 SpeakingWeights => shownSpeaking;
        public int VisibleSignalCount
        {
            get {int count=0;for(int i=0;i<4;i++)if(shownContacts[i]>.05f)count++;return count;}
        }
        private static readonly int ContactsId=Shader.PropertyToID("_Contacts"), SpeakingId=Shader.PropertyToID("_Speaking");
        private static readonly Color Idle=new Color(.22f,.38f,.34f), Active=new Color(.69f,.95f,.80f);

        public void Initialize(StationRoom room,StationDirector app)
        {
            this.room=room;this.app=app;
            var terminal=room.transform.Find("Instruments/Radio terminal");
            display=terminal.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            display.SetFloat("_SignalMode",2);
            // The map contains landmarks only. Receiving a voice must never disclose its position.
            var map=room.transform.Find("Instruments/Map terminal");
            map.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial.SetFloat("_SignalMode",0);
            foreach(var label in terminal.GetComponentsInChildren<TextMesh>(true))
                if(label.name=="Channel index" && int.TryParse(label.text,out int slot) && slot>=1 && slot<=4)labels[slot-1]=label;
            room.Communications.Changed+=RefreshSpeech;
            room.Radio.Changed+=RefreshVisibility;app.StateChanged+=RefreshVisibility;
            RefreshSpeech();WriteVisuals(true);
        }
        public void SnapRestoredState()
        {
            shownContacts=contacts;shownSpeaking=speaking;animating=false;WriteVisuals(true);
        }
        public void SetContacts(Vector4 availability)
        {
            for(int i=0;i<4;i++)availability[i]=Mathf.Clamp01(availability[i]);
            if(contacts==availability)return;
            contacts=availability;animating=true;
        }
        private void RefreshSpeech()
        {
            var next=Vector4.zero;
            int slot=room.Communications.SpeakingSlot;
            if(slot>=0 && slot<4)next[slot]=1;
            if(next==speaking)return;
            speaking=next;animating=true;
        }
        private void RefreshVisibility()
        {
            bool received=app.Stage!=AppStage.Room || room.Radio.OnGroupFrequency;
            for(int i=0;i<4;i++)if(labels[i]!=null)
            {
                bool visible=received && shownContacts[i]>.03f;
                if(labels[i].gameObject.activeSelf!=visible)labels[i].gameObject.SetActive(visible);
            }
        }
        private void WriteVisuals(bool speechChanged)
        {
            display.SetVector(ContactsId,shownContacts);
            if(speechChanged)
            {
                display.SetVector(SpeakingId,shownSpeaking);
                for(int i=0;i<4;i++)if(labels[i]!=null)labels[i].color=Color.Lerp(Idle,Active,shownSpeaking[i]);
            }
            RefreshVisibility();
        }
        private void Update()
        {
            if(!animating || Time.deltaTime==0)return;
            var previousSpeech=shownSpeaking;
            for(int i=0;i<4;i++)
            {
                shownContacts[i]=Mathf.MoveTowards(shownContacts[i],contacts[i],Time.deltaTime*1.8f);
                shownSpeaking[i]=Mathf.MoveTowards(shownSpeaking[i],speaking[i],Time.deltaTime*5);
            }
            WriteVisuals(previousSpeech!=shownSpeaking);
            animating=shownContacts!=contacts || shownSpeaking!=speaking;
        }
        private void OnDestroy()
        {
            if(room!=null){room.Communications.Changed-=RefreshSpeech;if(room.Radio!=null)room.Radio.Changed-=RefreshVisibility;}
            if(app!=null)app.StateChanged-=RefreshVisibility;
        }
    }
}

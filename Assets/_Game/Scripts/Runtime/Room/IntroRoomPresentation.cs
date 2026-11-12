using System.Collections.Generic;
using Signal.Narrative;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Room-only audiovisual state for the prologue. No identities or investigation rules.</summary>
    public sealed class IntroRoomPresentation : MonoBehaviour
    {
        public int SignalCount { get; private set; }
        public bool TimeAdvanced { get; private set; }
        private readonly List<Material> displays = new List<Material>();
        private readonly List<int> modes = new List<int>();
        private ParticleSystem snow, steam;
        private TextMesh radioFooter, cameraFooter;
        private Transform hourHand;
        private Vector3 hourPosition;
        private Quaternion hourRotation;
        private Vector4 contacts, displayedContacts = Vector4.zero;
        private Vector4 speaking, displayedSpeaking = Vector4.zero;
        private StationRoom room;
        public Vector4 SpeakingWeights => displayedSpeaking;
        private readonly TextMesh[] channelLabels=new TextMesh[4];
        public int VisibleSignalCount
        {
            get {int count=0;for(int i=0;i<4;i++)if(displayedContacts[i]>.05f)count++;return count;}
        }
        private StationRadioDisplay radio;
        private StationNightSky nightSky;
        private WindowBlizzard weather;
        private static readonly Vector2[] locations = { new Vector2(.80f,.70f), new Vector2(.89f,.58f), new Vector2(.84f,.40f), new Vector2(.90f,.28f) };
        private static readonly int SignalModeId=Shader.PropertyToID("_SignalMode"), ContactsId=Shader.PropertyToID("_Contacts"), SpeakingId=Shader.PropertyToID("_Speaking");

        public void Initialize(StationRoom room)
        {
            this.room=room;
            radio = room.Radio; nightSky = room.NightSky;
            foreach (var screen in room.GetComponentsInChildren<MonitorSurface>())
            {
                string terminal = screen.transform.parent.name;
                int mode = terminal == "Map terminal" ? 1 : terminal == "Radio terminal" ? 2 : 0;
                var material = screen.GetComponent<Renderer>().sharedMaterial;
                displays.Add(material); modes.Add(mode); material.SetFloat(SignalModeId, mode);
            }
            foreach (var label in room.GetComponentsInChildren<TextMesh>())
            {
                if (label.name == "Screen footer" && label.transform.parent.name == "Radio terminal") radioFooter = label;
                if(label.name=="Channel index" && int.TryParse(label.text,out int slot) && slot>=1 && slot<=4)channelLabels[slot-1]=label;
                if (label.name == "Screen footer" && label.transform.parent.name == "Security terminal") cameraFooter = label;
            }
            foreach (var particles in room.GetComponentsInChildren<ParticleSystem>())
            {
                if (particles.name == "Tea steam") steam = particles;
                if (particles.name == "Snow outside the window") snow = particles;
            }
            weather=room.gameObject.AddComponent<WindowBlizzard>();weather.Initialize(snow);
            foreach (var item in room.GetComponentsInChildren<Transform>())
                if (item.name == "Clock hour hand") { hourHand = item; hourPosition = item.localPosition; hourRotation = item.localRotation; }
        }
        public void Apply(IntroBeat beat, int[] order)
        {
            if (beat.phase != "departure" && beat.phase != "jump") AdvanceTime();
            SignalCount = Mathf.Clamp(beat.signals, 0, 4);
            radio.Tune(beat.phase == "emergency" || beat.phase == "calm");
            contacts = Vector4.zero;
            for (int i = 0; i < SignalCount; i++) contacts[beat.phase == "emergency" ? order[i] : i] = 1;
            speaking=Vector4.zero;
            int active=room.Communications.SpeakingSlot;
            if(active>=0 && SignalCount>0)
            {
                speaking[active]=1;
                if(contacts[active]==0){contacts[SignalCount-1]=0;contacts[active]=1;}
            }
            bool departure = beat.phase == "departure";
            for (int i = 0; i < displays.Count; i++)
            {
                for (int n = 0; n < 4; n++)
                {
                    Vector2 p = departure ? new Vector2(.19f + n * .045f, .23f + n * .035f) : locations[n];
                    displays[i].SetVector("_Contact" + n, new Vector4(p.x,p.y,0,0));
                }
            }
            if (radioFooter != null) radioFooter.text = departure ? "РАБОЧИЙ / DW" : beat.phase == "lost" ? "СВЯЗЬ ПОТЕРЯНА" : beat.phase == "emergency" || beat.phase == "calm" ? "АВАРИЙНЫЙ / DW" : "СВЯЗЬ НЕУСТОЙЧИВА";
            if (cameraFooter != null) cameraFooter.text = departure ? "ВОРОТА / ВЫХОД ГРУППЫ" : "СНЕЖНЫЙ ФРОНТ";
            SetWeather(departure ? .05f : beat.phase == "calm" ? .28f : .9f);
        }
        private void AdvanceTime()
        {
            if (TimeAdvanced) return;
            TimeAdvanced = true;
            nightSky.SetElapsedHours(2);room.Communications.AdvanceTwoHours();
            if (steam != null) steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (hourHand != null)
            {
                var center = new Vector3(2.91f,2.66f,3.305f);
                var rotation = Quaternion.AngleAxis(60,Vector3.back);
                hourHand.localPosition = center + rotation * (hourPosition - center);
                hourHand.localRotation = rotation * hourRotation;
            }
        }
        private void SetWeather(float strength)
        {
            if(weather!=null)weather.SetStrength(strength);
        }
        public void SetFinalState()
        {
            Apply(new IntroBeat { phase="calm",signals=4,interference=0 }, new[]{0,1,2,3});
        }
        private void Update()
        {
            if (Time.deltaTime == 0) return;
            Vector4 previous=displayedContacts, previousSpeaking=displayedSpeaking;
            for(int n=0;n<4;n++)
            {
                displayedSpeaking[n]=Mathf.MoveTowards(displayedSpeaking[n],speaking[n],Time.deltaTime*5);
                displayedContacts[n]=Mathf.MoveTowards(displayedContacts[n],contacts[n],Time.deltaTime*1.8f);
                if(channelLabels[n]!=null)
                {
                    channelLabels[n].color=Color.Lerp(new Color(.22f,.38f,.34f),new Color(.69f,.95f,.80f),displayedSpeaking[n]);
                    bool visible=displayedContacts[n]>.03f && (Signal.Core.StationDirector.Instance.Stage!=Signal.Core.AppStage.Room || radio.OnGroupFrequency);
                    if(channelLabels[n].gameObject.activeSelf!=visible)channelLabels[n].gameObject.SetActive(visible);
                }
            }
            if(previous==displayedContacts && previousSpeaking==displayedSpeaking)return;
            for (int i = 0; i < displays.Count; i++)
                if(modes[i]!=0)
                {displays[i].SetVector(ContactsId,displayedContacts);displays[i].SetVector(SpeakingId,displayedSpeaking); }
        }
    }
}

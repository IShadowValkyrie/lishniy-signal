using Signal.Narrative;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Room-only audiovisual state for the prologue. No identities or investigation rules.</summary>
    public sealed class IntroRoomPresentation : MonoBehaviour
    {
        public int SignalCount { get; private set; }
        public bool TimeAdvanced { get; private set; }
        private ParticleSystem steam;
        private TextMesh radioFooter, cameraFooter;
        private Transform hourHand;
        private Vector3 hourPosition;
        private Quaternion hourRotation;
        private StationRoom room;
        public Vector4 SpeakingWeights => room.Signals.SpeakingWeights;
        public int VisibleSignalCount => room.Signals.VisibleSignalCount;
        private StationRadioDisplay radio;
        private StationNightSky nightSky;
        private WindowBlizzard weather;

        public void Initialize(StationRoom room)
        {
            this.room=room;
            radio = room.Radio; nightSky = room.NightSky;
            foreach (var label in room.GetComponentsInChildren<TextMesh>())
            {
                if (label.name == "Screen footer" && label.transform.parent.name == "Radio terminal") radioFooter = label;
                if (label.name == "Screen footer" && label.transform.parent.name == "Security terminal") cameraFooter = label;
            }
            ParticleSystem snow = null;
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
            var contacts = Vector4.zero;
            for (int i = 0; i < SignalCount; i++) contacts[beat.phase == "emergency" ? order[i] : i] = 1;
            int active=room.Communications.SpeakingSlot;
            if(active>=0 && SignalCount>0)
            {
                if(contacts[active]==0){contacts[SignalCount-1]=0;contacts[active]=1;}
            }
            bool departure = beat.phase == "departure";
            room.Signals.SetContacts(contacts);
            if (radioFooter != null) LocalizedWorldLabel.Set(radioFooter,departure ? "РАБОЧИЙ / DW" : beat.phase == "lost" ? "СВЯЗЬ ПОТЕРЯНА" : beat.phase == "emergency" || beat.phase == "calm" ? "АВАРИЙНЫЙ / DW" : "СВЯЗЬ НЕУСТОЙЧИВА");
            if (cameraFooter != null) LocalizedWorldLabel.Set(cameraFooter,departure ? "ВОРОТА / ВЫХОД ГРУППЫ" : "СНЕЖНЫЙ ФРОНТ");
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
    }
}

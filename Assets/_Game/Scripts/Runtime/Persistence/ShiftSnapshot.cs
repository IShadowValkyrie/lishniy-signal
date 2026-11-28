using System;

namespace Signal.Persistence
{
    [Serializable] public sealed class SavedTransmission
    { public int slot;public string time="",source="",text="",template="";public string[] tokens=Array.Empty<string>(); }
    [Serializable] public sealed class SavedInk
    { public int leaf;public string compressed="";[NonSerialized] public byte[] pixels; }
    [Serializable] public sealed class ShiftSnapshot
    {
        public Signal.Narrative.MimicState mimic;
        public int version=1;
        public string savedUtc="",introScript="";
        public bool introCompleted;
        public int beat;
        public float beatElapsed,curtain;
        public double radioTime;
        public bool timeAdvanced;
        public int speakingSlot=-1;
        public SavedTransmission[] transmissions=Array.Empty<SavedTransmission>();
        public int spread;
        public string focus="desk";
        public bool lamp=true,monitors=true,exterior=true,receiver=true;
        public bool emergency,manualFrequency;
        public float frequency=164.25f;
        public bool leftDrawer,rightDrawer;
        public bool hasCdSettings,cdPlaying;
        public int cdTrack,cdSample;
        public float cdVolume=.45f;
        public SavedInk[] ink=Array.Empty<SavedInk>();
    }
}

using System;
using System.Collections.Generic;

namespace Signal.Communications
{
    public sealed class TransmissionEntry
    {
        public int Number { get; }
        public int Slot { get; }
        public string Time { get; }
        public string Source { get; }
        public string Text { get; }
        public TransmissionEntry(int number, int slot, string time, string source, string text)
        { Number=number; Slot=slot; Time=time; Source=source; Text=text; }
    }

    /// <summary>Session transcript of what the operator heard. Contains no true identities.</summary>
    public sealed class TransmissionLog
    {
        public event Action Changed;
        private readonly List<TransmissionEntry> entries=new List<TransmissionEntry>();
        private readonly IReadOnlyList<TransmissionEntry> view;
        private double elapsed;
        private bool advanced;
        public IReadOnlyList<TransmissionEntry> Entries => view;
        public int SpeakingSlot { get; private set; } = -1;
        public TransmissionLog() { view=entries.AsReadOnly(); }
        public void Reset() { entries.Clear(); elapsed=0; advanced=false; SpeakingSlot=-1; Changed?.Invoke(); }
        public void Tick(float seconds) { elapsed+=seconds; }
        public void AdvanceTwoHours() { if(!advanced){elapsed+=7200;advanced=true;} }
        public void Record(int slot, string speaker, string text)
        {
            SpeakingSlot=slot;
            if(!string.IsNullOrWhiteSpace(text))
            {
                var time=TimeSpan.FromSeconds((22*3600+elapsed)%(24*3600));
                string source=slot<0?"ПОСТ":(slot+1).ToString("00")+(speaker=="ГОЛОС"?"":" · "+speaker.Split('·')[0].Trim());
                entries.Add(new TransmissionEntry(entries.Count+1,slot,time.ToString(@"hh\:mm\:ss"),source,text));
            }
            Changed?.Invoke();
        }
        public void EndSpeech() { if(SpeakingSlot==-1)return; SpeakingSlot=-1; Changed?.Invoke(); }
        public static int KnownCrewSlot(string speaker)
        {
            if(speaker.StartsWith("КЕДР",StringComparison.Ordinal))return 0;
            if(speaker.StartsWith("СОВА",StringComparison.Ordinal))return 1;
            if(speaker.StartsWith("КРЕМЕНЬ",StringComparison.Ordinal))return 2;
            return -1;
        }
    }
}

using System;
using Signal.Persistence;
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
        public string Template {get;}
        public string[] Tokens {get;}
        public TransmissionEntry(int number, int slot, string time, string source, string text,string template="",string[] tokens=null)
        { Number=number; Slot=slot; Time=time; Source=source; Text=text;Template=template;Tokens=tokens; }
    }

    /// <summary>Session transcript of what the operator heard. Contains no true identities.</summary>
    public sealed class TransmissionLog
    {
        public event Action Changed;
        public event Action EntriesChanged;
        private readonly List<TransmissionEntry> entries=new List<TransmissionEntry>();
        private readonly IReadOnlyList<TransmissionEntry> view;
        private double elapsed;
        private bool advanced;
        public IReadOnlyList<TransmissionEntry> Entries => view;
        public int SpeakingSlot { get; private set; } = -1;
        public TransmissionLog() { view=entries.AsReadOnly(); }
        public void Capture(ShiftSnapshot save)
        {
            save.radioTime=elapsed;save.timeAdvanced=advanced;save.speakingSlot=SpeakingSlot;
            save.transmissions=new SavedTransmission[entries.Count];
            for(int i=0;i<entries.Count;i++)save.transmissions[i]=new SavedTransmission{slot=entries[i].Slot,time=entries[i].Time,source=entries[i].Source,text=entries[i].Text,template=entries[i].Template,tokens=entries[i].Tokens};
        }
        public void Restore(ShiftSnapshot save)
        {
            entries.Clear();elapsed=save.radioTime;advanced=save.timeAdvanced;SpeakingSlot=save.speakingSlot;
            foreach(var entry in save.transmissions)entries.Add(new TransmissionEntry(entries.Count+1,entry.slot,entry.time,entry.source,entry.text,entry.template,entry.tokens));
            EntriesChanged?.Invoke();Changed?.Invoke();
        }
        public void Reset() { entries.Clear(); elapsed=0; advanced=false; SpeakingSlot=-1; EntriesChanged?.Invoke(); Changed?.Invoke(); }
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
                EntriesChanged?.Invoke();
            }
            Changed?.Invoke();
        }
        public void RecordNarrative(int slot,string speaker,string template,string[] tokens,int? storyMinute=null)
        {
            SpeakingSlot=slot;string text=template;
            for(int i=0;i+1<tokens.Length;i+=2)text=text.Replace("{"+tokens[i]+"}",tokens[i+1]);
            var time=storyMinute.HasValue?TimeSpan.FromMinutes(storyMinute.Value):TimeSpan.FromSeconds((22*3600+elapsed)%(24*3600));
            string source=slot<0?(storyMinute.HasValue?speaker:"ПОСТ"):(slot+1).ToString("00")+" · "+speaker;
            entries.Add(new TransmissionEntry(entries.Count+1,slot,time.ToString(@"hh\:mm\:ss"),source,text,template,(string[])tokens.Clone()));
            EntriesChanged?.Invoke();Changed?.Invoke();
        }
        public void EndSpeech() { if(SpeakingSlot==-1)return; SpeakingSlot=-1; Changed?.Invoke(); }
    }
}

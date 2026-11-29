using System;
using System.Collections;
using Signal.Core;
using Signal.Persistence;
using Signal.Room;
using UnityEngine;

namespace Signal.Narrative
{
    [Serializable]
    public sealed class IntroBeat
    {
        public string phase = "departure", speaker = "", text = "", kind = "line";
        public float seconds = 4, interference;
        public int signals = 3;
    }
    [Serializable] internal sealed class IntroScript { public IntroBeat[] beats = Array.Empty<IntroBeat>(); }

    /// <summary>Presentation-only prologue; future identity simulation belongs to a separate session model.</summary>
    public sealed class IntroSequence : MonoBehaviour
    {
        public event Action Changed;
        public IntroBeat Beat { get; private set; }
        public int BeatIndex { get; private set; } = -1;
        public float BeatElapsed { get; private set; }
        public float Curtain { get; private set; }
        public bool Running => routine != null;
        public int SignalCount => roomPresentation != null ? roomPresentation.SignalCount : 0;
        public IntroRoomPresentation RoomPresentation => roomPresentation;
        private StationDirector app;
        private Coroutine routine;
        private IntroScript script;
        private IntroRoomPresentation roomPresentation;
        private bool next, nextWhilePaused;
        private readonly int[] arrivalOrder = { 0, 1, 2, 3 };
        public int CurrentSignalSlot { get; private set; } = -1;
        public int CurrentSpeakerSlot { get; private set; } = -1;

        public void Initialize(StationDirector director)
        {
            app = director;
            script = JsonUtility.FromJson<IntroScript>(Resources.Load<TextAsset>("Settings/IntroScript").text);
            if (script.beats.Length == 0) throw new InvalidOperationException("Intro script is empty");
        }
        public void Begin()
        {
            Cancel();
            roomPresentation = app.CurrentRoom.gameObject.AddComponent<IntroRoomPresentation>();
            roomPresentation.Initialize(app.CurrentRoom);
            app.CurrentRoom.Communications.Reset();
            // Top-to-bottom slots indicate reception order, never a fixed identity.
            for (int i = 0; i < 4; i++) arrivalOrder[i] = i;
            routine = StartCoroutine(Play());
        }
        public void Restore(ShiftSnapshot save)
        {
            Cancel();roomPresentation=app.CurrentRoom.gameObject.AddComponent<IntroRoomPresentation>();
            roomPresentation.Initialize(app.CurrentRoom);app.CurrentRoom.Communications.Restore(save);
            for(int i=0;i<4;i++)arrivalOrder[i]=i;
            if(save.introCompleted)
            {
                BeatIndex=save.beat;roomPresentation.SetFinalState();app.Sound.SetNarrativeMix(.28f,0);
            }
            else routine=StartCoroutine(Play(save.beat,save.beatElapsed,save.curtain,true));
        }
        private IEnumerator Play(int start=0,float elapsed=0,float curtain=0,bool resuming=false)
        {
            for (int i = start; i < script.beats.Length; i++)
            {
                bool restored=resuming&&i==start;
                BeatIndex = i; BeatElapsed = restored?Mathf.Min(elapsed,script.beats[i].seconds):0; next = nextWhilePaused = false; Beat = script.beats[i];
                if(restored)Curtain=curtain;
                CurrentSignalSlot = Beat.phase == "emergency" && Beat.signals > 0 ? arrivalOrder[Beat.signals - 1] : -1;
                CurrentSpeakerSlot=SpeakerSlot(Beat);
                if(!restored)
                {
                    if(Beat.kind=="line")app.CurrentRoom.Communications.Record(CurrentSpeakerSlot,Beat.speaker,Beat.text);
                    else app.CurrentRoom.Communications.EndSpeech();
                }
                if(Beat.kind=="jump")app.CurrentRoom.ReturnToDesk();
                roomPresentation.Apply(Beat, arrivalOrder);
                app.Sound.SetNarrativeMix(Beat.phase == "departure" ? .05f : Beat.phase == "calm" ? .28f : .9f, Beat.interference);
                if (!restored && Beat.kind == "scan") app.Sound.PlayRetune();
                else if (!restored && Beat.kind == "line" && Beat.speaker != "ДЕЖУРНЫЙ") app.Sound.PlayClick();
                Changed?.Invoke();
                bool line = Beat.kind == "line";
                while (!next && (BeatElapsed < Beat.seconds || (line && app.Preferences.ManualDialogue)))
                {
                    if (!app.IsPaused)
                    {
                        BeatElapsed = Mathf.Min(Beat.seconds, BeatElapsed + Time.unscaledDeltaTime);
                        float target = Beat.kind == "jump" ? 1 : 0;
                        Curtain = Mathf.MoveTowards(Curtain, target, Time.unscaledDeltaTime / .7f);
                    }
                    yield return null;
                }
                // Only a fresh click during quiet pause can cross a paused beat boundary.
                while (app.IsPaused && !(app.IsQuietPaused && nextWhilePaused)) yield return null;
            }
            routine = null; Finish(keepQuietPause:true);
        }
        public void Next()
        {
            if (!Running || Beat == null || app.IsOverlayOpen) return;
            if (app.IsPaused && !app.IsQuietPaused) return;
            if (Beat.kind != "line" && !app.IsQuietPaused) return;
            next = true;
            nextWhilePaused = app.IsQuietPaused;
        }
        public void Skip()
        {
            if (app.Stage != AppStage.Intro) return;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            // Skipping changes presentation, not what happened in this shift.
            var log=app.CurrentRoom.Communications;
            if(Beat!=null)log.Tick(Mathf.Max(0,Beat.seconds-BeatElapsed));
            for(int i=BeatIndex+1;i<script.beats.Length;i++)
            {
                var skipped=script.beats[i];
                if(skipped.phase!="departure" && skipped.phase!="jump")log.AdvanceTwoHours();
                if(skipped.kind=="line")log.Record(SpeakerSlot(skipped),skipped.speaker,skipped.text);
                log.Tick(skipped.seconds);
            }
            Finish();
        }
        private int SpeakerSlot(IntroBeat beat)
        {
            if(beat.kind!="line" || beat.speaker=="ДЕЖУРНЫЙ")return -1;
            return beat.phase=="emergency" && beat.signals>0?arrivalOrder[beat.signals-1]:KnownCrewSlot(beat.speaker);
        }
        private static int KnownCrewSlot(string speaker)
        {
            if(speaker.StartsWith("КЕДР",StringComparison.Ordinal))return 0;
            if(speaker.StartsWith("СОВА",StringComparison.Ordinal))return 1;
            if(speaker.StartsWith("КРЕМЕНЬ",StringComparison.Ordinal))return 2;
            return -1;
        }
        private void Finish(bool keepQuietPause=false)
        {
            Curtain = 0; Beat = null; CurrentSpeakerSlot=-1;
            app.CurrentRoom.Communications.EndSpeech();
            if (roomPresentation != null) roomPresentation.SetFinalState();
            app.Sound.SetNarrativeMix(.28f, 0);
            app.CompleteIntro(keepQuietPause);
        }
        public void Cancel()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null; Beat = null; BeatIndex = -1; BeatElapsed = Curtain = 0; CurrentSignalSlot = CurrentSpeakerSlot = -1;
            roomPresentation = null;
            if (app != null) app.Sound.SetNarrativeMix(0, 0);
        }
    }
}

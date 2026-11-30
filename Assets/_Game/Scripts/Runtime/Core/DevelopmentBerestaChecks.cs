#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Signal.Communications;
using Signal.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Core
{
    public sealed partial class DevelopmentSmokeTest
    {
        private void DrainBeresta(MimicInvestigation model)
        {
            int guard=0;
            while(model.Current!=null)
            {
                Require(++guard<100,"Beresta dialogue did not advance");
                Require(MimicInvestigation.Valid(model.State),"Beresta state invalid during "+model.Current.id);
                model.Next();
            }
            Require(MimicInvestigation.Valid(model.State),"Beresta state invalid between lines");
        }

        private void SelectBeresta(MimicInvestigation model,params string[] ids)
        {
            foreach(string id in ids)
            {
                var choice=model.Choices().SingleOrDefault(item=>item.Id==id);
                Require(choice!=null,"Beresta choice unavailable: "+id+" in "+model.State.beresta.menu);
                choice.Select();
                DrainBeresta(model);
            }
        }

        private MimicInvestigation BerestaGate(UnknownIdentity identity,int seed=17)
        {
            var model=new MimicInvestigation(new TransmissionLog(),seed,identity);
            SelectBeresta(model,"begin","return");
            Require(model.State.beresta.minutes==30&&model.AtGate,"Beresta route should take 30 minutes");
            return model;
        }

        private MimicInvestigation CloneBeresta(MimicInvestigation model)
        {
            var snapshot=JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(model.State));
            Require(MimicInvestigation.Valid(snapshot),"Beresta JSON round-trip failed");
            return new MimicInvestigation(new TransmissionLog(),snapshot);
        }

        private void CheckBerestaRoutes()
        {
            var randomSeeds=Enumerable.Range(0,36);
            var patients=randomSeeds.Select(seed=>new MimicInvestigation(new TransmissionLog(),seed,UnknownIdentity.Scientist).State.beresta.patient);
            Require(patients.Distinct().Count()==3,"Not all crew can be the patient");

            foreach(var identity in new[]{UnknownIdentity.Scientist,UnknownIdentity.Agent})
            {
                var neutral=BerestaGate(identity);
                SelectBeresta(neutral,"separate","handover");
                Require(neutral.State.outcome==2,"Isolated warm compartments should reach a middle outcome");

                var cold=BerestaGate(identity);
                SelectBeresta(cold,"admitBoth","outside","confirmoutside");
                Require(cold.State.cause=="endingCold"&&cold.State.beresta.places.Count(place=>place==ContactPlace.Station)==2,
                    "Cold ending must preserve the crew already admitted");

                foreach(string method in new[]{"transfer","shared","medbay"})
                {
                    var model=BerestaGate(identity);
                    if(method=="transfer")SelectBeresta(model,"separate","transfer");
                    if(method=="shared")SelectBeresta(model,"together","prepare");
                    if(method=="medbay")SelectBeresta(model,"admitBoth","medbay");
                    if(identity==UnknownIdentity.Scientist)
                    {
                        SelectBeresta(model,"treat","handover");
                        Require(model.State.cause=="endingRescue","Scientist rescue failed by "+method);
                    }
                    else Require(model.State.beresta.basicCare&&!model.State.beresta.deviceReady,
                        "Agent equipment should fail verification by "+method);
                }
            }

            var scientist=BerestaGate(UnknownIdentity.Scientist);
            SelectBeresta(scientist,"separate","transfer");
            foreach(int start in new[]{130,131})
            {
                var deadline=CloneBeresta(scientist);
                deadline.State.beresta.minutes=start;
                SelectBeresta(deadline,"treat","handover");
                Require(deadline.State.cause==(start==130?"endingRescue":"endingQuarantine"),"Deadline off by one");
            }

            var dose=BerestaGate(UnknownIdentity.Scientist);
            SelectBeresta(dose,"separate","dose","confirmdose","transfer","treat","handover");
            Require(dose.State.cause=="endingRescue","A nearby working emitter could not prevent early deterioration");
            var lateDose=BerestaGate(UnknownIdentity.Scientist);
            SelectBeresta(lateDose,"separate","dose","confirmdose","post","rest","back","handover");
            Require(lateDose.State.cause=="endingQuarantine"&&lateDose.State.beresta.late,"Dose without emitter did not worsen condition");
            var shared=BerestaGate(UnknownIdentity.Scientist);
            SelectBeresta(shared,"together","sharedWait","confirmsharedWait");
            Require(shared.State.cause=="endingShared","Shared compartment needs its own ending");
            var breach=BerestaGate(UnknownIdentity.Scientist);
            SelectBeresta(breach,"admitBoth","inside","confirminside","outside","confirmoutside");
            Require(breach.State.cause=="endingBreach","Untreated admittance needs its own ending");

            var agent=BerestaGate(UnknownIdentity.Agent);
            SelectBeresta(agent,"separate","lab","inventory","back","post","wound","back");
            agent=CloneBeresta(agent);
            Require(agent.State.beresta.minutes==53&&agent.State.beresta.reportDue==55,"Delayed reply did not survive save");
            SelectBeresta(agent,"lab","tray","wrapper","back");
            Require(agent.State.beresta.reportMinute==55&&agent.State.beresta.reportDue==-1,"Paid action did not receive pending reply on time");
            SelectBeresta(agent,"evidence","citeWound","citeDevice","dressAtPost","handover");
            Require(agent.State.cause=="endingAgent","Agent could not be exposed and detained");

            var archive=BerestaGate(UnknownIdentity.Agent);
            SelectBeresta(archive,"separate","archiveRequest","showCopy");
            Require(archive.State.beresta.copyShown&&!archive.State.beresta.papersMissing,"Showing a copy caused theft");
            SelectBeresta(archive,"archiveRequest","escort","confirmescort","handover");
            Require(archive.State.cause=="endingArchive","Escorted archive access failed to permit theft");

            var mimic=new MimicInvestigation(new TransmissionLog(),8);
            var old=JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(mimic.State));
            Require(MimicInvestigation.Valid(old)&&!new MimicInvestigation(new TransmissionLog(),old).HasBeresta,
                "Existing Mimic saves must stay in the Mimic route");
        }

        private IEnumerator CheckBerestaPlayer(StationDirector app)
        {
            CheckBerestaRoutes();
            yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
            app.StartShift();
            while(app.Stage!=AppStage.Room)
            {
                if(app.Stage==AppStage.Intro)app.Intro.Skip();
                yield return null;
            }
            var model=app.Investigation;
            Require(model.HasBeresta,"Set -signal-scenario Scientist or Agent for this player check");
            yield return WaitFor(()=>model.Current!=null);
            int line=model.State.index;
            int minute=model.State.beresta.minutes;
            app.ToggleQuietPause();
            Require(app.IsQuietPaused,"Middle mouse quiet pause unavailable");
            yield return new WaitForSecondsRealtime(.4f);
            Require(model.State.index==line&&model.State.beresta.minutes==minute,"Pause allowed active dialogue to advance");
            app.ToggleQuietPause();
            DrainBeresta(model);
            yield return null;
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Button>("investigation-return")!=null,"Arrival choice missing from UI");
            SelectBeresta(model,"return","separate","post","thermal","back");
            yield return Capture("checkpoint-ru");
            app.Preferences.SetLanguage(GameLanguage.English);
            yield return null;
            yield return Capture("checkpoint-en");
            Require(app.Saves.Save(),"Could not save the Beresta shift");
            app.Saves.Repository.Reload();
            var saved=app.Saves.Repository.Latest.mimic;
            Require(saved.scenario==model.Unknown&&saved.beresta.minutes==model.State.beresta.minutes,
                "Save repository lost selected branch or time");
            if(model.Unknown==UnknownIdentity.Scientist)
                SelectBeresta(model,"transfer","treat");
            else
                SelectBeresta(model,"post","wound","back","transfer","evidence","citeWound","citeDevice");
            var ending=model.Choices().Single(choice=>choice.Id=="handover");
            ending.Select();
            Require(app.UI.IsEndingVisible&&app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Image>("ending-art")?.image!=null,"Illustrated ending missing");
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("ending-first");
            DrainBeresta(model);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("ending-last");
            Require(model.State.outcome==1,"Player did not reach its branch’s good ending");
            var finalIdentity=model.Unknown;
            app.ReturnToTitle();
            yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
            app.ContinueShift();
            yield return WaitFor(()=>app.Stage==AppStage.Room&&!app.IsTransitioning);
            Require(app.UI.IsEndingVisible&&app.Investigation.Unknown==finalIdentity&&app.Investigation.Finished,
                "Continue did not restore the completed Beresta shift");
            Finish(true,"Beresta routes, all outcomes, deadline, delayed replies, old Mimic save, middle mouse pause, save repository and illustrated endings");
        }
    }
}

#endif

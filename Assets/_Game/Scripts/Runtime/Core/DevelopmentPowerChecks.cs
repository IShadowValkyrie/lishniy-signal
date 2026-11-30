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
        private void PowerDrain(MimicInvestigation model)
        {int guard=0;while(model.Current!=null){if(++guard>150)throw new Exception("Power narrative loop");model.Next();}Require(MimicInvestigation.Valid(model.State),"Invalid power state");}
        private void PowerChoose(MimicInvestigation model,string id)
        {var choice=model.Choices().FirstOrDefault(c=>c.Id==id);Require(choice!=null,"Missing power choice "+id);choice.Select();PowerDrain(model);}
        private MimicInvestigation PowerClone(MimicInvestigation model)=>new MimicInvestigation(new TransmissionLog(),JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(model.State)));
        private MimicInvestigation PowerGate(int seed)
        {var model=new MimicInvestigation(new TransmissionLog(),seed);PowerChoose(model,"begin");PowerChoose(model,"meet0");PowerChoose(model,"return");Require(model.State.powerStage==1,"Power failure absent on arrival");return model;}
        private void PowerPlan(MimicInvestigation m,int generator,int heating,bool partition)
        {PowerChoose(m,"generator"+m.Slot(generator));PowerChoose(m,"heating"+m.Slot(heating));if(partition&&!m.State.shelterDivided)PowerChoose(m,"divideShelter");PowerChoose(m,"dispatchRepair");}
        private void CheckPowerModel()
        {
            int routes=0;
            // Every role assignment, partition setting and observation choice in every identity case.
            for(int identity=0;identity<3;identity++)for(int seed=0;seed<24;seed++)
            {
                var gate=PowerGate(seed);gate.State.identity=identity;
                Require(!gate.Choices().Any(c=>c.Id.StartsWith("admit")),"Outage can be bypassed by admission");
                var before=JsonUtility.ToJson(gate.State);gate.Admit(0);gate.Separate(false);gate.Abandon();Require(before==JsonUtility.ToJson(gate.State),"Direct old command bypassed outage");
                for(int g=0;g<4;g++)for(int h=0;h<4;h++)if(g!=h)for(int divided=0;divided<2;divided++)for(int observed=0;observed<2;observed++)
                {
                    var m=PowerClone(gate);PowerPlan(m,g,h,divided==1);
                    var resumed=PowerClone(m);Require(JsonUtility.ToJson(resumed.State)==JsonUtility.ToJson(m.State),"Assignments lost on save");m=resumed;
                    if(observed==1)
                    {
                        var observation=m.Choices().First(c=>c.Id=="repairCamera");observation.Select();string report=g==1||h==1?"cameraDeviation":divided==0?"cameraShelter":"cameraRoutes";
                        Require(m.State.cameraChecked&&m.Current.id==report+".0","Wrong camera observation");
                        var midLine=PowerClone(m);Require(midLine.Current.id==m.Current.id&&midLine.State.cameraChecked,"Camera report lost on resume");PowerDrain(m);
                        // A route violation can be corrected before a consequence is committed.
                        var recalled=PowerClone(m);PowerChoose(recalled,"recallRepair");PowerChoose(recalled,"reservePower");Require(recalled.State.powerResult==2&&recalled.State.outcome==0,"Camera recall cannot preserve lives");
                    }
                    PowerChoose(m,"completeRepair");bool dangerous=g==1||h==1||divided==0;
                    if(dangerous)Require(m.State.outcome==3&&m.State.cause=="badRepair"&&m.State.victim>=0&&m.State.victim!=1,"Unsafe work has no consequence");
                    else
                    {
                        bool full=g==0&&h==m.HeatTechnician;
                        Require(m.State.powerResult==(full?1:2)&&m.State.outcome==0,"Skills did not affect recovery");
                        if(full)PowerChoose(m,"isolate01");
                        PowerChoose(m,"admit"+m.Slot(2));PowerChoose(m,"admit"+m.Slot(3));
                        var deferred=PowerClone(m);if(full)PowerChoose(deferred,"heat");PowerChoose(deferred,"defer");Require(deferred.State.outcome==2,"Safe handover missing");
                        PowerChoose(m,"admit"+m.Slot(0));Require(m.State.outcome==(full?1:2),"Recovery did not affect final ending");
                    }
                    routes++;
                }
                var reserve=PowerClone(gate);PowerChoose(reserve,"reservePower");Require(reserve.Isolated(0)&&reserve.Isolated(1)&&reserve.State.heated,"Reserve not sheltered");
                PowerChoose(reserve,"admit"+reserve.Slot(2));PowerChoose(reserve,"admit"+reserve.Slot(3));PowerChoose(reserve,"defer");Require(reserve.State.outcome==2,"Reserve did not reach neutral ending");
            }
            var legacy=PowerGate(1).State;legacy.version=1;legacy.scriptHash="kmatHBLrHcCL2L2HIuaxPrE1VIFyQCCbPta7PmNxSIY=";legacy.powerStage=0;legacy.powerResult=0;
            var migrated=new MimicInvestigation(new TransmissionLog(),legacy);Require(migrated.State.version==2&&migrated.State.powerStage==4&&MimicInvestigation.Valid(migrated.State),"Previous gate save not migrated");
            var invalid=PowerGate(2).State;invalid.generatorRole=invalid.heatRole=0;Require(!MimicInvestigation.Valid(invalid),"Duplicate assignment accepted");
            Debug.Log("SIGNAL POWER MODEL PASS: "+routes+" plans, all identity cases, unsafe routes, skills, reserve, recall, persistence and legacy migration.");
        }
        private IEnumerator CheckPowerPlayer(StationDirector app)
        {
            CheckPowerModel();
            yield return WaitFor(()=>app.Stage==AppStage.Title&&!app.IsTransitioning);
            app.StartShift();while(app.Stage!=AppStage.Room){if(app.Stage==AppStage.Intro)app.Intro.Skip();yield return null;}
            var model=app.Investigation;PowerDrain(model);PowerChoose(model,"meet0");PowerChoose(model,"return");
            app.CurrentRoom.ReturnToDesk();yield return new WaitForSecondsRealtime(1);
            yield return Capture("power-01-arrival-ru");
            app.Preferences.SetLanguage(GameLanguage.English);yield return new WaitForSecondsRealtime(.3f);yield return Capture("power-02-planning-en");
            Require(app.UI.GetComponent<UIDocument>().rootVisualElement.Q<Button>("investigation-reservePower").text.Contains("Cancel repairs"),"Power choices not localized");
            app.Preferences.SetLanguage(GameLanguage.Russian);
            PowerChoose(model,"generator"+model.Slot(1));PowerChoose(model,"heating"+model.Slot(model.HeatTechnician));PowerChoose(model,"divideShelter");PowerChoose(model,"dispatchRepair");
            Require(app.Saves.Save(),"Power save failed");app.Saves.Repository.Reload();var restored=new MimicInvestigation(new TransmissionLog(),app.Saves.Repository.Latest.mimic);Require(restored.State.generatorRole==1&&restored.State.powerStage==2,"Player save lost repair plan");
            yield return Click("Проверить маршруты на камере");Require(app.CurrentRoom.CurrentFocus=="camera"&&model.State.cameraChecked&&model.Current.id.StartsWith("cameraDeviation"),"Real camera action did not reveal route violation");
            app.ToggleQuietPause();yield return new WaitForSecondsRealtime(1);yield return Capture("power-03-camera-warning");app.ToggleQuietPause();PowerDrain(model);
            yield return Click("Отозвать группы за шлюз и пересмотреть назначения");PowerDrain(model);
            PowerPlan(model,0,model.HeatTechnician,true);PowerChoose(model,"repairCamera");PowerChoose(model,"completeRepair");
            Require(model.State.powerResult==1,"Corrected plan failed");app.CurrentRoom.ReturnToDesk();yield return Capture("power-04-restored");
            PowerChoose(model,"isolate01");PowerChoose(model,"heat");PowerChoose(model,"admit"+model.Slot(2));PowerChoose(model,"admit"+model.Slot(3));PowerChoose(model,"admit"+model.Slot(0));
            Require(model.State.outcome==1,"Player good ending unreachable after repair");yield return Capture("power-05-ending");
            Finish(true,"Power failure: 3456 model plans, RU/EN, real mouse camera/recall, player save/resume, recovery and illustrated ending passed.");
        }
    }
}

#endif

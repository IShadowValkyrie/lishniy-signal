using System;
using System.Collections.Generic;
using Signal.Core;
namespace Signal.Narrative
{
    public sealed partial class MimicInvestigation
    {
        // Stage 4 preserves already-arrived saves from the previous story revision.
        private const string PreviousScriptHash="kmatHBLrHcCL2L2HIuaxPrE1VIFyQCCbPta7PmNxSIY=";
        private static bool CompatibleScript(MimicState s)=>s.scriptHash==ScriptHash||(s.version==1&&s.scriptHash==PreviousScriptHash);
        public bool PowerPending=>State.powerStage==1||State.powerStage==2;
        public int InjuredRole=>State.identity==1?3:2;
        public int HeatTechnician=>State.identity==1?2:3;
        private static bool ValidPower(MimicState s)
        {
            if(s.powerStage<0||s.powerStage>4||s.generatorRole< -1||s.generatorRole>3||s.heatRole< -1||s.heatRole>3||s.powerResult<0||s.powerResult>2)return false;
            if(s.generatorRole>=0&&s.generatorRole==s.heatRole)return false;
            if(s.powerStage==0&&(s.powerResult!=0||s.generatorRole!=-1||s.heatRole!=-1||s.shelterDivided||s.cameraChecked))return false;
            if((s.powerStage==1||s.powerStage==2)&&s.powerResult!=0)return false;
            if(s.powerStage==2&&(s.generatorRole<0||s.heatRole<0))return false;
            if(s.powerStage==3&&s.powerResult==0)return false;
            if(s.powerStage>0&&s.phase<3&&s.afterPhase<3)return false;
            if((s.powerStage==1||s.powerStage==2)&&s.inside!=0)return false;
            if(s.cameraChecked&&s.powerStage==0)return false;
            if(s.version==2&&s.outcome==1&&s.powerStage!=4&&s.powerResult!=1)return false;
            return true;
        }
        private void StartPowerFailure(){State.powerStage=1;Play(3,"powerFailure",Case("repairSkills"),"repairBrief");}
        private string RoleLabel(int role)=>role<0?Localization.Text("не назначен"):Contact(role);
        public string PowerStatus
        {
            get
            {
                if(State.powerStage==1||State.powerStage==2)
                    {
                    string shelter="";for(int role=0;role<4;role++)if(role!=State.generatorRole&&role!=State.heatRole)shelter+=(shelter.Length==0?"":", ")+Contact(role);
                    return Localization.Text("Генератор: ")+RoleLabel(State.generatorRole)+"  ·  "+Localization.Text("Теплотрасса: ")+RoleLabel(State.heatRole)+"\n"+Localization.Text("Укрытие: ")+shelter+"  ·  "+Localization.Text(State.shelterDivided?"Укрытие разделено":"В укрытии нет перегородки");
                }
                return State.powerStage==3?Localization.Text(State.powerResult==1?"Питание восстановлено":"Резервное тепло · проверку передать смене"):"";
            }
        }
        private void PowerChoices(List<MimicChoice> choices)
        {
            Action<string,string,Action> add=(id,text,action)=>choices.Add(new MimicChoice(id,text,action));
            if(State.powerStage==1)
            {
                if((State.asked&1)==0)add("history","Восстановить события до бури",()=>{State.asked|=1;Play(3,Case("history"));});
                if((State.asked&2)==0)add("objects","Попросить спутников проверить вещи",()=>{State.asked|=2;Play(3,Case("objects"));});
                if(State.identity==1&&(State.asked&2)!=0&&!State.packagingMatched)add("match","Сопоставить обрывки упаковки у поста",()=>{State.packagingMatched=true;Play(3,"c1.match");});
                if(State.memorySeen&&(State.asked&4)==0)add("memory","Спросить о вещи в диспетчерской",()=>{State.asked|=4;Play(3,Case("memory"));});
                for(int slot=0;slot<4;slot++)
                {
                    int role=Array.IndexOf(State.slots,slot);
                    if(role!=State.generatorRole&&role!=State.heatRole)
                    {
                        if(State.generatorRole<0)add("generator"+slot,Localization.Text("К генератору: ")+Contact(role),()=>{State.generatorRole=role;Play(3,"assignGenerator");});
                        if(State.generatorRole>=0&&State.heatRole<0)add("heating"+slot,Localization.Text("К теплотрассе: ")+Contact(role),()=>{State.heatRole=role;Play(3,"assignHeating");});
                    }
                }
                if(State.generatorRole>=0||State.heatRole>=0)add("clearRepair","Отменить назначения групп",()=>{State.generatorRole=State.heatRole=-1;Play(3,"clearRepair");});
                if(!State.shelterDivided)add("divideShelter","Закрыть перегородку между местами в укрытии",()=>{State.shelterDivided=true;Play(3,"divideShelter");});
                if(State.generatorRole>=0&&State.heatRole>=0)add("dispatchRepair","Отправить три группы по местам",DispatchRepair);
            }
            else
            {
                if(!State.cameraChecked)add("repairCamera","Проверить маршруты на камере",()=>NoticeFocus("camera"));
                add("recallRepair","Отозвать группы за шлюз и пересмотреть назначения",()=>{State.powerStage=1;State.generatorRole=State.heatRole=-1;State.cameraChecked=false;Play(3,"recallRepair");});
                add("completeRepair",State.cameraChecked?"Подтвердить работы по текущему распределению":"Начать работы без проверки маршрутов",CompleteRepair);
            }
            add("reservePower","Отказаться от ремонта: резервное тепло и следующая смена",ReservePower);
        }
        private void DispatchRepair()
        {
            if(Current!=null||State.powerStage!=1||State.generatorRole<0||State.heatRole<0||State.generatorRole==State.heatRole)return;
            State.powerStage=2;State.cameraChecked=false;Play(3,"dispatchRepair");
        }
        private void ObserveRepairCamera()
        {
            if(Current!=null||State.powerStage!=2||State.cameraChecked)return;
            State.cameraChecked=true;
            string report=State.generatorRole==1||State.heatRole==1?"cameraDeviation":!State.shelterDivided?"cameraShelter":"cameraRoutes";
            Play(3,report);
        }
        private void CompleteRepair()
        {
            if(Current!=null||State.powerStage!=2)return;
            // The outside gates stay locked until this explicit command. Reading and pausing are safe.
            if(State.generatorRole==1||State.heatRole==1||!State.shelterDivided)
            {
                State.victim=State.generatorRole==1?State.heatRole:State.heatRole==1?State.generatorRole:-1;
                if(State.victim<0)for(int role=0;role<4;role++)if(role!=1&&role!=State.generatorRole&&role!=State.heatRole)State.victim=role;
                End(3,"badRepair");return;
            }
            bool full=State.generatorRole==0&&State.heatRole==HeatTechnician;
            State.powerResult=full?1:2;State.powerStage=3;log.Tick((full?12:18)*60);
            if(full)Play(3,"repairFull");else UseReserve("repairPartial");
        }
        private void ReservePower()
        {if(Current!=null||!PowerPending)return;State.powerResult=2;State.powerStage=3;UseReserve("reservePower");}
        private void UseReserve(string scene)
        {
            // Four protected places: two locked claimant cubicles and the staff's inner buffer.
            // No suspect is silently admitted to the station by choosing the emergency route.
            State.left=0;State.right=1;State.roomsUsed=3;State.heated=true;
            Play(3,scene);
        }
    }
}

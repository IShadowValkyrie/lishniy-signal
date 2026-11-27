using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Signal.Core;
using UnityEngine;

namespace Signal.Narrative
{
    public enum UnknownIdentity { Mimic, Scientist, Agent }
    public enum ContactPlace { Outside, Left, Right, Medbay, Station, Departed }

    [Serializable] public sealed class BerestaState
    {
        public UnknownIdentity identity;
        public int patient, minutes, reportDue=-1, reportMinute=-1, doseDue=-1, accused=-1;
        public ContactPlace[] places=new ContactPlace[4];
        public string[] checkedIds=Array.Empty<string>();
        public string menu="", pending="", firstFact="", citedEvidence="", cameraMode="";
        public bool doseUsed, deviceReady, recovered, late, injuredGuest, evidenceFiled, basicCare;
        public bool archiveOpen, copyShown, papersMissing;
    }

    [Serializable] internal sealed class BerestaCheck
    {
        public string id="", menu="", label="";
        public int minutes=0;
    }
    [Serializable] internal sealed class BerestaScript
    {
        public int version=0;
        public MimicLine[] lines=Array.Empty<MimicLine>();
        public BerestaCheck[] checks=Array.Empty<BerestaCheck>();
    }

    public sealed partial class MimicInvestigation
    {
        private const int Deadline=150;
        private const int Handover=480;
        private const int Guest=3;
        private static string berestaHash;
        private static BerestaScript berestaScript;
        private static Dictionary<string,MimicLine> berestaLines;
        private static BerestaScript BerestaData
        {
            get
            {
                if(berestaScript!=null)return berestaScript;
                var json=Resources.Load<TextAsset>("Settings/BerestaScript").text;
                using(var hash=SHA256.Create())berestaHash=Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(json)));
                berestaScript=JsonUtility.FromJson<BerestaScript>(json);
                if(berestaScript.version!=1)throw new InvalidOperationException("Unsupported Beresta story data");
                berestaLines=berestaScript.lines.ToDictionary(line=>line.id,StringComparer.Ordinal);
                return berestaScript;
            }
        }
        private static Dictionary<string,MimicLine> BerestaLines { get { _=BerestaData;return berestaLines; } }
        public bool HasBeresta=>State.scenario!=UnknownIdentity.Mimic;
        private BerestaState Visitor=>State.beresta;
        private bool Scientist=>Visitor.identity==UnknownIdentity.Scientist;
        public UnknownIdentity Unknown=>HasBeresta?Visitor.identity:UnknownIdentity.Mimic;
        private int Patient=>Visitor.patient;
        private bool Separated=>BerestaIsolated(Patient)&&BerestaIsolated(Guest)&&!Together;
        private bool Together=>BerestaIsolated(Patient)&&Visitor.places[Patient]==Visitor.places[Guest];
        private bool ComeInside=>Visitor.places[Patient]==ContactPlace.Medbay&&Visitor.places[Guest]==ContactPlace.Medbay;
        private bool Exposed=>Visitor.places.Any(place=>place==ContactPlace.Outside);
        private bool AtPost(int contact)=>Visitor.places[contact]!=ContactPlace.Departed;
        private bool HaveReport=>Checked("inventory")&&Visitor.reportDue<0;
        private bool ReadyForCare=>Visitor.places[Patient]!=ContactPlace.Outside&&AtPost(Patient);
        private bool StaffAvailable=>Enumerable.Range(0,3).Any(role=>role!=Patient&&BerestaInside(role));
        private bool NeedTreatment=>!Visitor.recovered&&!Visitor.late&&Visitor.minutes<=Deadline;
        private bool CanPrepare=>NeedTreatment&&(!Visitor.doseUsed||Visitor.doseDue>=0)&&!Visitor.deviceReady&&AtPost(Guest)&&(Scientist||!Checked("device"));
        private bool HasEvidence=>Checked("wound")||Checked("occupation");
        private bool HasMaterialEvidence=>Checked("wrapper")||HaveReport||Checked("device")||Checked("analysis");
        private bool Checked(string id)=>Array.IndexOf(Visitor.checkedIds,id)>=0;
        private int SafeSpeaker=>Patient==1?0:1;

        private void InitializeBeresta(UnknownIdentity identity,int patient)
        {
            _=BerestaData;
            State.scenario=identity;
            State.beresta=new BerestaState{identity=identity,patient=patient};
            State.scriptHash=berestaHash;
        }

        private static bool ValidBeresta(MimicState state)
        {
            _=BerestaData;
            var visitor=state.beresta;
            if(state.version!=2||state.scriptHash!=berestaHash||visitor.identity!=state.scenario||visitor.identity<UnknownIdentity.Scientist||
                visitor.identity>UnknownIdentity.Agent||visitor.patient<0||visitor.patient>2||visitor.accused< -1||visitor.accused>3||
                visitor.minutes<0||visitor.minutes>Handover||visitor.places==null||visitor.places.Length!=4||
                visitor.places.Any(p=>p<ContactPlace.Outside||p>ContactPlace.Departed)||
                visitor.checkedIds==null||visitor.checkedIds.Length>32||
                visitor.checkedIds.Distinct().Count()!=visitor.checkedIds.Length||
                visitor.checkedIds.Any(id=>id!="device"&&!BerestaData.checks.Any(check=>check.id==id))||
                visitor.reportDue!= -1&&(visitor.reportDue<=visitor.minutes||visitor.reportDue>Handover||
                    !visitor.checkedIds.Contains("inventory"))||
                visitor.reportMinute< -1||visitor.reportMinute>visitor.minutes||
                visitor.doseDue!= -1&&(visitor.doseDue<=visitor.minutes||visitor.doseDue>Handover||!visitor.doseUsed)||
                state.phase<0||state.phase>4||state.afterPhase<0||state.afterPhase>4||
                state.outcome<0||state.outcome>3||state.slots==null||state.slots.Length!=4||
                state.slots.Distinct().Count()!=4||state.slots.Any(slot=>slot<0||slot>3)||
                state.queue==null||state.queue.Length>100||state.index<0||
                state.index>=Math.Max(state.queue.Length,1)||state.queue.Any(id=>id==null||!BerestaLines.ContainsKey(id))||
                float.IsNaN(state.speechElapsed)||float.IsInfinity(state.speechElapsed)||state.speechElapsed<0||state.speechElapsed>3600||
                visitor.menu==null||visitor.pending==null||visitor.firstFact==null||visitor.citedEvidence==null||
                !new[]{"","thermal","uv","smile","wound"}.Contains(visitor.cameraMode)||
                !new[]{"","route","accuse","post","lab","station","archive","evidence"}.Contains(visitor.menu)||
                !new[]{"","exile","dose","analysis","inside","archive","escort","outside","sharedWait"}.Contains(visitor.pending)||
                !new[]{"","wound","occupation"}.Contains(visitor.firstFact))
                return false;
            if((visitor.recovered||visitor.late||visitor.injuredGuest)&&visitor.identity!=UnknownIdentity.Scientist||
                visitor.recovered&&(!visitor.doseUsed||visitor.late)||
                visitor.papersMissing&&(visitor.identity!=UnknownIdentity.Agent||!visitor.archiveOpen)||
                !state.started&&(state.phase!=0||state.queue.Length!=0||visitor.minutes!=0)||
                (state.phase==4||state.afterPhase==4)!=(state.outcome!=0))
                return false;
            return true;
        }

        private static string CrewName(int role)=>role==0?"КЕДР":role==1?"СОВА":"КРЕМЕНЬ";
        private int BerestaSpeaker(int speaker)
        {
            if(speaker==7)return -1;
            if(speaker==4)return Patient;
            if(speaker==5)return SafeSpeaker;
            if(speaker==6)return Enumerable.Range(0,3).First(role=>role!=Patient&&role!=SafeSpeaker);
            return speaker;
        }
        public string SpeakerName(MimicLine line)=>HasBeresta&&line.speaker==7?"ГРЯДА-3":Speaker(line)<0?"ДЕЖУРНЫЙ":Contact(Speaker(line));
        private string[] BerestaTokens()=>new[]{"patient",CrewName(Patient),"observer",CrewName(SafeSpeaker)};
        private bool BerestaIsolated(int role)=>Visitor.places[role]==ContactPlace.Left||Visitor.places[role]==ContactPlace.Right;
        private bool BerestaInside(int role)=>Visitor.places[role]==ContactPlace.Station||Visitor.places[role]==ContactPlace.Medbay;
        public string PlaceName(int role)
        {
            switch(Visitor.places[role])
            {
                case ContactPlace.Left:return "Левый отсек";
                case ContactPlace.Right:return "Правый отсек";
                case ContactPlace.Medbay:return "Медпункт";
                case ContactPlace.Station:return "Внутри станции";
                case ContactPlace.Departed:return "Покинул пост";
                default:return "Во дворе";
            }
        }
        public string BerestaStatus
        {
            get
            {
                string status=Localization.Text("От четвёртого сигнала")+" "+Clock(Visitor.minutes);
                if(Checked("wound")&&!Visitor.recovered)
                    status+="  ·  "+Localization.Text(Visitor.minutes<=Deadline?"Если это укус, закончить лечение к 02:30":"Расчётное окно лечения прошло");
                if(Visitor.reportDue>=0)status+="  ·  "+Localization.Text("Ответ Гряды-3 в")+" "+Clock(Visitor.reportDue);
                if(Visitor.doseDue>=0)status+="  ·  "+Localization.Text("Прибор нужен до")+" "+Clock(Visitor.doseDue);
                return status;
            }
        }
        public string CameraCheckpointStatus
        {
            get
            {
                switch(Visitor.cameraMode)
                {
                    case "thermal":return "КПП · ТЕПЛОВИЗОР";
                    case "uv":return "КПП · УФ-ЛАМПА";
                    case "wound":return Scientist?"РАНА · РВАНЫЙ КРАЙ":"РАНА · РОВНЫЙ КРАЙ";
                    default:return "КПП · РЕЗЕРВ";
                }
            }
        }
        private static string Clock(int minute)=>string.Format("{0:00}:{1:00}",minute/60,minute%60);
        private string Scene(string id)
        {
            string version=(Scientist?"scientist.":"agent.")+id;
            return BerestaLines.ContainsKey(version+".0")?version:id;
        }
        private int BerestaLineMinute(string id)=>id.Contains(".inventoryReport.")&&Visitor.reportMinute>=0?Visitor.reportMinute:Visitor.minutes;
        private void Mark(string id)
        {
            if(!Checked(id))Visitor.checkedIds=Visitor.checkedIds.Concat(new[]{id}).ToArray();
        }
        private void BerestaGroups()=>Run(15,"groups");
        private void Run(int minutes,string scene,int phase=-1)
        {
            int previous=Visitor.minutes;
            Visitor.minutes=Math.Min(Handover,previous+minutes);
            var scenes=new List<string>();
            if(Visitor.reportDue>=0&&Visitor.reportDue<=Visitor.minutes)
            {
                Visitor.reportMinute=Visitor.reportDue;Visitor.reportDue=-1;
                scenes.Insert(0,Scene("inventoryReport"));
            }
            if(Visitor.doseDue>=0&&Visitor.doseDue<=Visitor.minutes)
            {
                Visitor.doseDue=-1;
                if(Scientist&&!Visitor.recovered)
                {
                    Visitor.late=true;
                    scenes.Add("doseWorse");
                }
            }
            if(!Visitor.recovered&&previous<=Deadline&&Visitor.minutes>Deadline&&!Visitor.late)
            {
                Visitor.late=Scientist;
                if(phase!=4)scenes.Add("lateWarning");
            }
            if(!string.IsNullOrEmpty(scene))scenes.Add(Scene(scene));
            int next=phase<0?State.phase:phase;
            if(next==2&&State.phase==2)next=1;
            if(scenes.Count>0)Play(next,scenes.ToArray());else Changed?.Invoke();
        }

        private IReadOnlyList<MimicChoice> BerestaChoices()
        {
            var choices=new List<MimicChoice>();
            void Add(string id,string text,Action action,int minutes=0)
            {
                if(minutes>0)
                    text=Localization.Text(text)+"  ·  "+minutes+" "+Localization.Text("мин");
                choices.Add(new MimicChoice(id,text,()=>
                {
                    if(Current==null&&!Finished)action();
                }));
            }
            void Menu(string id,string text)=>Add(id,text,()=>{Visitor.menu=id;Changed?.Invoke();});
            void Back()=>Add("back","Вернуться к распоряжениям",()=>{Visitor.menu="";Visitor.firstFact="";Changed?.Invoke();});
            void Warn(string id,string label,string warning)=>Add(id,label,()=>
            {
                Visitor.pending=id;Visitor.menu="";Run(0,warning);
            });
            void Checks(string menu)
            {
                foreach(var check in BerestaData.checks.Where(check=>check.menu==menu&&!Checked(check.id)))
                {
                    if(check.id=="analysis"&&(!Checked("tray")||Visitor.doseUsed))continue;
                    if(check.id=="wrapper"&&!Checked("tray"))continue;
                    if(check.id=="card"&&!Checked("tray"))continue;
                    if(check.id=="inventory"&&!AtPost(Guest))continue;
                    if(check.id=="tray"&&!BerestaIsolated(Guest))continue;
                    if(check.id=="sweat"||check.id=="copper"||check.id=="rest")
                        if(!BerestaIsolated(Patient))continue;
                    if(check.id=="analysis")Warn("analysis",Localization.Text(check.label)+"  ·  "+check.minutes+" "+Localization.Text("мин"),"warnAnalysis");
                    else Add(check.id,check.label,()=>RunCheck(check),check.minutes);
                }
            }

            if(!State.started){Add("begin","Начать перекличку",BeginBeresta);return choices;}
            if(Visitor.pending.Length>0)
            {
                if(Visitor.pending=="exile")
                {
                    Add("warnUnderLamp","Разойтись только под лампой поста",()=>{Visitor.pending="";Run(15,"gate",3);},15);
                    if(Visitor.accused==Guest)
                        Add("confirmExile","Оставить раненого без сопровождения",()=>{Visitor.pending="";Visitor.places[Guest]=ContactPlace.Departed;Run(15,"guestLeaves",3);},15);
                }
                else Add("confirm"+Visitor.pending,"Подтвердить распоряжение",ConfirmBeresta);
                Add("cancel","Отменить распоряжение",()=>{Visitor.pending="";Changed?.Invoke();});
                return choices;
            }
            if(Visitor.menu=="route")
            {
                Checks("route");
                if(!Checked("medical"))Add("medical","Запросить короткий медицинский доклад",()=>{Mark("medical");Run(0,"medical"+Patient);});
                Back();return choices;
            }
            if(Visitor.menu=="accuse")
            {
                foreach(int role in Enumerable.Range(0,4).Where(role=>role!=Patient).OrderBy(Slot))
                    Add("accuse"+Slot(role),Localization.Text("Потребовать объяснений у контакта")+" "+Contact(role),()=>
                    {
                        Visitor.accused=role;Visitor.pending="exile";Visitor.menu="";
                        Run(0,role==Guest?"accusation":"accusationStaff");
                    });
                Back();return choices;
            }
            if(Visitor.menu=="archive")
            {
                Add("refuseArchive","Отказать в доступе к архиву",()=>{Visitor.menu="";Run(0,"archiveRefusal");});
                if(!Visitor.copyShown)Add("showCopy","Показать разрешённую копию через стекло",()=>{Visitor.menu="";Visitor.copyShown=true;Run(0,"archiveCopy");});
                if(!Visitor.archiveOpen)
                {
                    Warn("escort","Открыть архив с сопровождающим","warnArchive");
                    Warn("archive","Открыть архив без сопровождения","warnArchive");
                }
                Back();return choices;
            }
            if(Visitor.menu=="evidence")
            {
                if(Visitor.firstFact.Length==0)
                {
                    if(Checked("wound"))Add("citeWound","Сослаться на осмотр раны",()=>SelectFact("wound"));
                    if(Checked("occupation"))Add("citeRoster","Сослаться на сменный журнал Гряды-3",()=>SelectFact("occupation"));
                }
                else
                {
                    if(Checked("analysis"))Add("citeAnalysis","Сопоставить с результатом анализа",()=>FileEvidence("analysis"));
                    if(Checked("wrapper"))Add("citeWrapper","Сопоставить с этикеткой набора",()=>FileEvidence("wrapper"));
                    if(HaveReport||Checked("device"))Add("citeDevice","Сопоставить с проверкой излучателя",()=>FileEvidence("device"));
                }
                Back();return choices;
            }
            if(Visitor.menu.Length>0)
            {
                Checks(Visitor.menu);
                if(Visitor.menu=="lab"&&Visitor.reportDue>=0)
                    Add("waitReport","Дождаться ответа Гряды-3",()=>Run(Visitor.reportDue-Visitor.minutes,""),Visitor.reportDue-Visitor.minutes);
                Back();return choices;
            }
            if(State.phase==1)
            {
                Menu("route","Проверить рассказ и состояние группы");
                Add("return","Обе группы к проверочному посту",()=>Run(15,"gate",3),15);
                Menu("accuse","Открыто усомниться в одном из контактов");
                return choices;
            }
            if(!AtGate)return choices;

            if(AtPost(Guest)&&(!Separated||!StaffAvailable)&&!Visitor.recovered)
                Add("separate","Рассадить Бересту и раненого по тёплым отсекам",SeparateBeresta,
                    Together?8:10);
            if(AtPost(Guest)&&!Together&&!ComeInside&&NeedTreatment)
                Add("together","Поместить обоих в один закрытый отсек",ShareBeresta,Separated?8:10);
            if(!StaffAvailable)
            {
                Add("admitStaff","Впустить одного из подтверждённых сотрудников",()=>AdmitStaff(false));
                Add("admitBoth","Впустить обоих подтверждённых сотрудников",()=>AdmitStaff(true));
            }
            else if(Enumerable.Range(0,3).Any(role=>role!=Patient&&!BerestaInside(role)))
                Add("admitBoth","Впустить второго подтверждённого сотрудника",()=>AdmitStaff(true));

            if(!AtPost(Guest))
            {
                if(!ReadyForCare)Add("warmPatient","Открыть раненому отдельный тёплый отсек",WarmPatient,10);
                if(!Checked("recall"))Add("recallGuest","Вызвать ушедшего Бересту",RecallBeresta,15);
            }
            if(BerestaInside(Guest)&&Visitor.basicCare)
                Add("lockGuest","Проводить Бересту обратно в закрытый отсек",LockGuest,8);
            if(!ReadyForCare||!Visitor.basicCare)
            {
                if(ReadyForCare&&!BerestaInside(Patient))
                    Add("dressAtPost","Перевязать рану у поста, сохранив изоляцию",BasicCare,5);
                if(!BerestaInside(Patient))Warn("inside","Впустить раненого в медпункт для перевязки","warnInside");
                else Add("bandage","Перевязать рану и согреть пострадавшего",BasicCare,5);
            }

            Menu("post","Камера и осмотр раненого");
            if(ReadyForCare)Menu("lab","Лоток, набор и связь с Грядой-3");
            Menu("station","Журналы станции");
            if(AtPost(Guest)&&ReadyForCare&&!Visitor.archiveOpen)
                Add("archiveRequest","Обсудить архивный протокол",()=>{Visitor.menu="archive";Run(0,"archiveRequest");});
            if(!Visitor.evidenceFiled&&HasEvidence&&HasMaterialEvidence)Menu("evidence","Сопоставить факты для доклада");

            if(CanPrepare)
            {
                if((Together||ComeInside))Add("prepare","Проверить излучатель рядом с раненым",()=>PrepareDevice(0,"prepared"));
                if(Separated&&StaffAvailable)Add("transfer","Перенести комплект по наружной площадке",()=>PrepareDevice(14,"transfer"),14);

            }
            if(!ComeInside&&StaffAvailable&&AtPost(Guest)&&!Visitor.basicCare&&NeedTreatment)
                Add("medbay","Провести обоих в медблок, служебная дверь заперта",BringToMedbay,6);
            if(Visitor.deviceReady&&!Visitor.recovered&&!Visitor.late)
                Add("treat","Начать обработку по полному протоколу",Treat,20);
            if(ReadyForCare&&AtPost(Guest)&&NeedTreatment&&!Visitor.deviceReady&&!Visitor.doseUsed)
                Warn("dose","Дать дозу отдельно от прибора","warnDose");
            if(ReadyForCare&&BerestaInside(Patient)&&!Visitor.recovered)
                Add("isolatePatient","Перевести раненого в закрытый отдельный отсек",IsolatePatient,8);

            if(Exposed)Warn("outside","Ждать смену, оставив людей на холоде","warnOutside");
            if((Together||ComeInside)&&!Visitor.recovered)Warn("sharedWait","Ждать смену, оставив Бересту рядом с раненым","warnShared");
            else if(ReadyForCare&&!Exposed)
            {
                if(BerestaInside(Patient)&&!Visitor.recovered)
                    Warn("sharedWait","Передать людей и журнал следующей смене","warnInside");
                else Add("handover","Передать людей и журнал следующей смене",HandoverBeresta);
            }
            return choices;
        }

        private void BeginBeresta()
        {
            State.started=true;
            var scenes=new List<string>{"opening"};
            for(int slot=0;slot<4;slot++)
            {
                int role=Array.IndexOf(State.slots,slot);
                scenes.Add(role==Guest?Scene("guestOpening"):role==Patient?Scene("patientOpening"):"contact"+role);
            }
            Play(2,scenes.ToArray());
        }
        private void RunCheck(BerestaCheck check)
        {
            Mark(check.id);
            if(check.menu=="post"&&(check.id=="thermal"||check.id=="uv"||check.id=="smile"||check.id=="wound"))
                Visitor.cameraMode=check.id;
            if(check.id=="inventory")Visitor.reportDue=Math.Min(Handover,Visitor.minutes+check.minutes+10);
            Run(check.minutes,check.id);
        }
        private void SelectFact(string fact){Visitor.firstFact=fact;Changed?.Invoke();}
        private void FileEvidence(string material)
        {
            Visitor.citedEvidence=Visitor.firstFact+"+"+material;
            Visitor.menu="";Visitor.firstFact="";
            Visitor.evidenceFiled=true;
            Run(0,"fileEvidence"+(material=="analysis"?"Analysis":material=="wrapper"?"Wrapper":"Device"));
        }
        private void AdmitStaff(bool both)
        {
            foreach(int role in Enumerable.Range(0,3).Where(role=>role!=Patient&&!BerestaInside(role)))
            {
                Visitor.places[role]=ContactPlace.Station;
                if(!both)break;
            }
            Run(0,"admitStaff");
        }
        private void SeparateBeresta()
        {
            int cost=Together?8:10;
            Visitor.places[Guest]=ContactPlace.Left;
            Visitor.places[Patient]=ContactPlace.Right;
            MoveStaffInside();
            Run(cost,"separated");
        }
        private void ShareBeresta()
        {
            int cost=Separated?8:10;
            Visitor.places[Patient]=Visitor.places[Guest]=ContactPlace.Left;
            MoveStaffInside();
            Run(cost,"shared");
        }
        private void MoveStaffInside()
        {
            for(int role=0;role<3;role++)if(role!=Patient)Visitor.places[role]=ContactPlace.Station;
        }
        private void WarmPatient()
        {
            Visitor.places[Patient]=ContactPlace.Right;
            Run(10,"warmPatient");
        }
        private void BasicCare()
        {
            Visitor.basicCare=true;
            Run(5,"bandage");
        }
        private void RecallBeresta()
        {
            Mark("recall");
            if(Scientist)Visitor.places[Guest]=ContactPlace.Outside;
            Run(15,"recall");
        }
        private void BringToMedbay()
        {
            Visitor.places[Guest]=Visitor.places[Patient]=ContactPlace.Medbay;
            if(CanPrepare)PrepareDevice(6,"medbay");
            else Run(6,"medbayMove");
        }
        private void PrepareDevice(int time,string scene)
        {
            Mark("device");
            Visitor.deviceReady=Scientist;
            int next=Visitor.minutes+time;
            if(!Scientist)Visitor.basicCare=true;
            Run(time,next>Deadline&&Scientist?"cannotStart":scene);
        }
        private void Treat()
        {
            Visitor.doseUsed=true;
            Visitor.doseDue=-1;
            Visitor.recovered=Visitor.minutes+20<=Deadline;
            Visitor.late=!Visitor.recovered;
            Visitor.basicCare=true;
            Run(20,Visitor.recovered?"recovered":"treatmentLate");
        }
        private void LockGuest()
        {
            Visitor.places[Guest]=Visitor.places[Patient]==ContactPlace.Left?ContactPlace.Right:ContactPlace.Left;
            Run(8,"lockGuest");
        }
        private void IsolatePatient()
        {
            Visitor.places[Patient]=Visitor.places[Guest]==ContactPlace.Right?ContactPlace.Left:ContactPlace.Right;
            Run(8,"isolatePatient");
        }

        private void ConfirmBeresta()
        {
            string pending=Visitor.pending;
            Visitor.pending="";
            switch(pending)
            {
                case "inside":Visitor.places[Patient]=ContactPlace.Medbay;BasicCare();break;
                case "dose":
                    Visitor.doseUsed=true;
                    if(Scientist&&Visitor.minutes<Handover)Visitor.doseDue=Math.Min(Handover,Visitor.minutes+15);
                    Run(0,"dose");break;
                case "analysis":Visitor.doseUsed=true;Mark("analysis");Run(180,"analysis");break;
                case "escort":
                case "archive":
                    Visitor.archiveOpen=true;Visitor.papersMissing=!Scientist;
                    if(!Scientist)Visitor.places[Guest]=ContactPlace.Departed;
                    Run(8,pending=="escort"?"archiveEscort":"archiveUnescorted");break;
                case "outside":HandoverBeresta();break;
                case "sharedWait":HandoverBeresta();break;
            }
        }
        private void HandoverBeresta()
        {
            bool guestHeld=BerestaIsolated(Guest)&&!Together;
            bool internalExposure=Scientist&&!Visitor.recovered&&BerestaInside(Patient);
            Visitor.injuredGuest=Scientist&&!Visitor.recovered&&Together;
            if(Visitor.papersMissing)EndBeresta(3,"endingArchive");
            else if(Visitor.places[Patient]==ContactPlace.Outside)EndBeresta(3,"endingCold");
            else if(internalExposure)EndBeresta(3,"endingBreach");
            else if(Scientist&&Visitor.recovered&&!Exposed)EndBeresta(1,"endingRescue");
            else if(!Scientist&&Visitor.evidenceFiled&&guestHeld&&Visitor.basicCare&&!Exposed)EndBeresta(1,"endingAgent");
            else if(Visitor.injuredGuest)EndBeresta(2,"endingShared");
            else if(Scientist&&!Visitor.recovered)EndBeresta(2,"endingQuarantine");
            else EndBeresta(2,"endingHandover");
        }
        private void EndBeresta(int outcome,string cause)
        {
            State.outcome=outcome;State.cause=cause;
            Run(Handover-Visitor.minutes,cause,4);
        }
    }
}

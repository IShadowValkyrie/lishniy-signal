using System;
using System.Collections.Generic;
using Signal.Core;
using Signal.Communications;
using UnityEngine;
namespace Signal.Narrative
{
    [Serializable] public sealed class MimicLine { public string id="",text=""; public int speaker=-1; }
    [Serializable] public sealed class MimicScript { public int version; public MimicLine[] lines=Array.Empty<MimicLine>(); }
    [Serializable] public sealed class MimicState
    {
        public int victim=-1,roomsUsed,passage=-1;
        public float speechElapsed;
        public string cause="",scriptHash="";
        public int powerStage,generatorRole=-1,heatRole=-1,powerResult;
        public bool shelterDivided,cameraChecked;
        public UnknownIdentity scenario;
        public BerestaState beresta;
        public int version=2,identity,swap,phase,afterPhase,first=-1,asked,inside,left=-1,right=-1,outcome,index;
        public int[] slots=Array.Empty<int>(); public bool heated,memorySeen,started,trapped,packagingMatched; public string[] queue=Array.Empty<string>();
    }
    public sealed class MimicChoice
    {
        public string Id,Text;public Action Select;
        public MimicChoice(string id,string text,Action action){Id=id;Text=text;Select=action;}
    }
    /// <summary>Persisted investigation. No frame timers, presentation or scene geometry.</summary>
    public sealed partial class MimicInvestigation
    {
        public event Action Changed;
        public MimicState State {get;private set;}
        private Dictionary<string,MimicLine> ActiveLines=>HasBeresta?BerestaLines:Lines;
        public MimicLine Current=>State.queue.Length>0?ActiveLines[State.queue[State.index]]:null;
        public bool AtGate=>State.phase>=3;
        public bool Finished=>State.outcome>0&&State.queue.Length==0;
        private readonly TransmissionLog log;
        private static Dictionary<string,MimicLine> lines;
        private static string scriptHash;
        public static string ScriptHash
        {
            get{if(scriptHash==null)using(var hash=System.Security.Cryptography.SHA256.Create())scriptHash=Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(Resources.Load<TextAsset>("Settings/MimicScript").text)));return scriptHash;}
        }
        public static Dictionary<string,MimicLine> Lines
        {get{if(lines==null){lines=new Dictionary<string,MimicLine>();foreach(var l in JsonUtility.FromJson<MimicScript>(Resources.Load<TextAsset>("Settings/MimicScript").text).lines)lines.Add(l.id,l);}return lines;}}
        public MimicInvestigation(TransmissionLog log,int seed,UnknownIdentity unknown=UnknownIdentity.Mimic)
        {this.log=log;var random=new System.Random(seed);var slots=new[]{0,1,2,3};for(int i=3;i>0;i--){int j=random.Next(i+1),t=slots[i];slots[i]=slots[j];slots[j]=t;}State=new MimicState{identity=random.Next(3),swap=random.Next(2),slots=slots,scriptHash=ScriptHash};if(unknown!=UnknownIdentity.Mimic)InitializeBeresta(unknown,random.Next(3));}
        public MimicInvestigation(TransmissionLog log,MimicState saved)
        {this.log=log;if(!Valid(saved))throw new ArgumentException("Invalid mimic save");State=JsonUtility.FromJson<MimicState>(JsonUtility.ToJson(saved));if(State.version==1){State.version=2;State.scriptHash=ScriptHash;if(State.phase>=3||State.afterPhase>=3)State.powerStage=4;}}
        private static bool Isolated(MimicState s,int role)=>s.left==role||s.right==role;
        public static bool Valid(MimicState s)
        {
            if(s!=null&&s.scenario!=UnknownIdentity.Mimic)return s.beresta!=null&&ValidBeresta(s);
            if(s==null||float.IsNaN(s.speechElapsed)||float.IsInfinity(s.speechElapsed)||s.speechElapsed<0||s.speechElapsed>3600||!CompatibleScript(s)||(s.version!=1&&s.version!=2)||s.identity<0||s.identity>2||s.swap<0||s.swap>1||s.phase<0||s.phase>4||s.afterPhase<0||s.afterPhase>4||s.first< -1||s.first>1||s.asked<0||s.asked>7||s.inside<0||s.inside>15||s.left< -1||s.left>3||s.right< -1||s.right>3||s.passage< -1||s.passage>2||s.roomsUsed<0||s.roomsUsed>3||s.victim< -1||s.victim>3||s.outcome<0||s.outcome>3||s.slots==null||s.slots.Length!=4||s.queue==null||s.queue.Length>100)return false;
            if(!ValidPower(s))return false;
            if((s.phase>=2||s.afterPhase>=2)&&s.first<0)return false;
            if(s.phase==4&&s.outcome==0)return false;
            if(s.packagingMatched&&s.identity!=1)return false;
            int mask=0;foreach(int n in s.slots){if(n<0||n>3||(mask&(1<<n))!=0)return false;mask|=1<<n;}
            if(s.left>=0&&s.left==s.right)return false;
            if((s.left>=0&&(s.inside&(1<<s.left))!=0)||(s.right>=0&&(s.inside&(1<<s.right))!=0))return false;
            if(s.index<0||(s.queue.Length>0&&s.index>=s.queue.Length)||(s.queue.Length==0&&s.index!=0))return false;
            foreach(var id in s.queue)
            {
                if(id==null||!Lines.ContainsKey(id))return false;
                if(id.Length>2&&id[0]=='c'&&char.IsDigit(id[1])&&!id.StartsWith("c"+s.identity+".",StringComparison.Ordinal))return false;
                if(Lines[id].speaker==4&&s.victim<0)return false;
                if(Lines[id].speaker>=5&&s.first<0)return false;
            }
            if(!s.started&&(s.phase!=0||s.queue.Length>0||s.inside!=0||s.outcome!=0))return false;
            if(s.outcome>0&&s.cause!="good"&&s.cause!="neutral"&&s.cause!="badEntry"&&s.cause!="badPair"&&s.cause!="badCold"&&s.cause!="badRepair"&&s.cause!="powerNeutral")return false;
            if(s.outcome==1&&(s.inside!=13||!Isolated(s,1)))return false;
            if(s.outcome==2&&!(s.cause=="powerNeutral"?s.powerResult==2&&s.inside==13&&Isolated(s,1):s.inside==12&&s.heated&&Isolated(s,0)&&Isolated(s,1)))return false;
            return true;
        }
        public bool Isolated(int role)=>HasBeresta?BerestaIsolated(role):Isolated(State,role);
        public bool Inside(int role)=>HasBeresta?BerestaInside(role):(State.inside&(1<<role))!=0;
        public int Slot(int role)=>State.slots[role];
        public string CallSign(int role)
        {if(HasBeresta)return role==3?"БЕРЕСТА":CrewName(role);int crew=role<2?State.identity:State.identity==0?(role==2?1:2):State.identity==1?(role==2?0:2):(role==2?0:1);return crew==0?"КЕДР":crew==1?"СОВА":"КРЕМЕНЬ";}
        public string Contact(int role)=>(Slot(role)+1).ToString("00")+" · "+Localization.Text(CallSign(role));
        public string Site(int role)=>((role==0?State.swap:1-State.swap)==0)?"Нижний изгиб":"Укрытие со стороны мачты";
        public int FirstMinutes=>Site(State.first)=="Нижний изгиб"?6:12;
        public string[] Tokens()=>new[]{"H",(Slot(0)+1).ToString("00"),"M",(Slot(1)+1).ToString("00"),"C",(Slot(2)+1).ToString("00"),"W",(Slot(3)+1).ToString("00"),"Hsite",Site(0),"Msite",Site(1),"minutes",State.first<0?"":FirstMinutes.ToString(),"Cname",CallSign(2),"Wname",CallSign(3),"A",(Math.Min(Slot(0),Slot(1))+1).ToString("00"),"B",(Math.Max(Slot(0),Slot(1))+1).ToString("00")};
        public string Render(string text)=>Localization.Narrative(text,HasBeresta?BerestaTokens():Tokens());
        public void NoticeFocus(string focus)
        {if(HasBeresta)return;if(focus=="camera"&&State.powerStage==2&&!State.cameraChecked){ObserveRepairCamera();return;}if(State.memorySeen)return;if((State.identity==0&&focus=="chess")||(State.identity==1&&focus=="antenna-sketch")||(State.identity==2&&focus=="station-shelves")){State.memorySeen=true;Changed?.Invoke();}}
        private string Case(string name)=>"c"+State.identity+"."+name;
        private void Play(int phase,params string[] groups)
        {var ids=new List<string>();foreach(string g in groups)
            {
                if(!HasBeresta&&g=="separate")
                {
                    ids.Add("separate.0");ids.Add(State.left==0?"separate.1":"separate.2");ids.Add(State.right==0?"separate.1":"separate.2");ids.Add("separate.3");
                }
                else for(int i=0;ActiveLines.ContainsKey(g+"."+i);i++)ids.Add(g+"."+i);
            }if(ids.Count==0)throw new InvalidOperationException("Missing narrative scene");State.speechElapsed=0;State.queue=ids.ToArray();State.index=0;State.afterPhase=phase;Publish();}
        public int Speaker(MimicLine line)=>HasBeresta?BerestaSpeaker(line.speaker):line.speaker==4?State.victim:line.speaker==5?(State.first==0?2:3):line.speaker==6?(State.first==0?3:2):line.speaker;
        private void Publish(){var l=Current;if(l.id=="secondTime.0")log.Tick((15-FirstMinutes)*60);log.RecordNarrative(Speaker(l)<0?-1:Slot(Speaker(l)),HasBeresta&&l.speaker==7?"ГРЯДА-3":Speaker(l)<0?"ДЕЖУРНЫЙ":CallSign(Speaker(l)),l.text,HasBeresta?BerestaTokens():Tokens(),HasBeresta?BerestaLineMinute(l.id):(int?)null);Changed?.Invoke();}
        public void Next()
        {if(Current==null)return;State.speechElapsed=0;if(++State.index<State.queue.Length)Publish();else{State.queue=Array.Empty<string>();State.index=0;State.passage=-1;State.phase=State.afterPhase;log.EndSpeech();if(HasBeresta){if(State.phase==2)BerestaGroups();else Changed?.Invoke();return;}if(State.phase==3&&State.powerStage==0&&State.outcome==0)StartPowerFailure();else Changed?.Invoke();}}
        public float SpeechDuration
        {
            get
            {
                if(Current==null)return 0;
                // Reserve enough time for either locale, so switching language never skips a line.
                string ru=Current.text,en=Localization.Text(Current.text);
                return Mathf.Max(4.5f,1.8f+Mathf.Max(ru.Length,en.Length)/14f);
            }
        }
        public void AdvanceSpeech(float delta)
        {
            if(Current==null||delta<=0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            State.speechElapsed+=delta;
            if(State.speechElapsed>=SpeechDuration)Next();
        }
        public IReadOnlyList<MimicChoice> Choices()
        {
            var result=new List<MimicChoice>();if(Current!=null||Finished)return result;
            if(HasBeresta)return BerestaChoices();
            Action<string,string,Action> add=(id,text,action)=>result.Add(new MimicChoice(id,text,action));
            if(!State.started){add("begin","Начать перекличку",()=>{State.started=true;var groups=new List<string>{"opening"};for(int slot=0;slot<4;slot++)groups.Add(Case("open"+Array.IndexOf(State.slots,slot)));groups.Add("openingEnd");Play(1,groups.ToArray());});return result;}
            if(State.phase==1||State.phase==2)
            {
                if((State.asked&1)==0)add("history","Восстановить события до бури",()=>{State.asked|=1;Play(State.phase,Case("history"));});
                if(State.phase==2&&(State.asked&2)==0)add("objects","Попросить спутников проверить вещи",()=>{State.asked|=2;Play(2,Case("objects"));});
                if(State.phase==2&&State.memorySeen&&(State.asked&4)==0)add("memory","Спросить о вещи в диспетчерской",()=>{State.asked|=4;Play(2,Case("memory"));});
                if(State.phase==1)for(int site=0;site<2;site++){int point=site,role=State.swap==point?0:1;add("meet"+point,Site(role),()=>{State.first=role;log.Tick(FirstMinutes*60);Play(2,"meetingTime",Case(role==0?"meetTrue":"meetMimic"),"secondTime",Case(role==0?"secondMimic":"secondTrue"),"twoGroups");});}
                else add("return","Обе группы к проверочному посту",()=>{log.Tick(15*60);Play(3,"return",Case("medical"),"gate");});
                return result;
            }
            if(State.phase==3&&State.powerStage>0&&State.powerStage<3){PowerChoices(result);return result;}
            if(State.phase==3&&State.trapped)
            {
                for(int slot=0;slot<4;slot++){int role=Array.IndexOf(State.slots,slot);if(!Inside(role))add("admit"+slot,Localization.Text("Допуск на станцию: ")+Contact(role),()=>Admit(role));}
                add("wait","Оставить обоих снаружи",()=>End(3,"badPair"));return result;
            }
            if(State.phase==3)
            {
                if(State.identity==1&&(State.asked&2)!=0&&!State.packagingMatched)add("match","Сопоставить обрывки упаковки у поста",()=>{State.packagingMatched=true;Play(3,"c1.match");});
                if((State.asked&1)==0)add("history","Восстановить события до бури",()=>{State.asked|=1;Play(3,Case("history"));});
                if((State.asked&2)==0)add("objects","Попросить спутников проверить вещи",()=>{State.asked|=2;Play(3,Case("objects"));});
                if(State.memorySeen&&(State.asked&4)==0)add("memory","Спросить о вещи в диспетчерской",()=>{State.asked|=4;Play(3,Case("memory"));});
                if(!Isolated(0)&&!Isolated(1))
                {
                    if(Inside(0)){add("isolate01","Контакт {M} в левый отсек",()=>Separate(true));add("isolate10","Контакт {M} в правый отсек",()=>Separate(false));}
                    else{bool lowerIsM=Slot(1)<Slot(0);add("isolate01","Контакт {A} в левый отсек, {B} в правый",()=>Separate(lowerIsM));add("isolate10","Контакт {B} в левый отсек, {A} в правый",()=>Separate(!lowerIsM));}
                }
                if(Isolated(0)&&Isolated(1)&&!State.heated)add("heat","Включить и проверить обогрев обоих отсеков",()=>{State.heated=true;Play(3,"heat");});
                for(int slot=0;slot<4;slot++){int role=Array.IndexOf(State.slots,slot);if(Inside(role))continue;add("admit"+slot,Localization.Text("Допуск на станцию: ")+Contact(role),()=>Admit(role));}
                if(State.heated&&Isolated(0)&&Isolated(1)&&Inside(2)&&Inside(3))add("defer","Передать проверку следующей смене",()=>End(2,"neutral"));
                bool exposed=false;foreach(int role in new[]{0,2,3})if(!Inside(role)&&!(Isolated(role)&&State.heated))exposed=true;
                if(exposed)add("abandon","Отказать в допуске и укрытии",()=>Abandon());
            }
            return result;
        }
        public bool WouldLeavePair(int role)
        {if(role==1)return false;int mask=State.inside|(1<<role),count=0;for(int i=0;i<4;i++)if((mask&(1<<i))!=0)count++;if(count!=2||Isolated(1))return false;for(int i=0;i<4;i++)if((mask&(1<<i))==0&&i!=1&&!Isolated(i))return true;return false;}
        public void Separate(bool reverse)
        {if(Current!=null||State.phase!=3||State.trapped||Isolated(0)||Isolated(1)||State.outcome>0||PowerPending)return;State.left=reverse?1:(Inside(0)?-1:0);State.right=reverse?(Inside(0)?-1:0):1;State.roomsUsed=(State.left>=0?1:0)|(State.right>=0?2:0);Play(3,Inside(0)?"separateSingle":"separate");}
        public void Admit(int role)
        {if(Current!=null||State.phase!=3||role<0||role>3||Inside(role)||State.outcome>0||PowerPending)return;if(State.trapped&&role!=1){End(3,"badPair");return;}bool doomed=WouldLeavePair(role);State.passage=State.left==role?0:State.right==role?1:2;State.inside|=1<<role;if(State.left==role)State.left=-1;if(State.right==role)State.right=-1;if(role==1){End(3,"badEntry");return;}if(doomed){for(int i=0;i<4;i++)if(i!=1&&!Inside(i)&&!Isolated(i))State.victim=i;State.trapped=true;Play(3,"trapped");return;}if(State.inside==13&&Isolated(1)){End(State.powerResult==2?2:1,State.powerResult==2?"powerNeutral":"good");return;}Play(3,"admitted");}
        public void Abandon(){if(Current==null&&State.phase==3&&State.outcome==0&&!State.trapped&&!PowerPending){int preferred=State.identity==1?3:2;var choices=new[]{preferred,0,2,3};foreach(int role in choices)if(!Inside(role)&&!(Isolated(role)&&State.heated)){State.victim=role;log.Tick(40*60);End(3,"badCold");return;}}}
        private void End(int ending,string scene){State.outcome=ending;State.cause=scene;Play(4,scene);}
    }
}

using Signal.Core;
using Signal.Narrative;
using UnityEngine;
using UnityEngine.UIElements;
namespace Signal.Presentation
{
    public sealed partial class StationUI
    {
        public static string EndingFrame(MimicState state)
        {
            if(state.scenario!=UnknownIdentity.Mimic)return BerestaEndingFrame(state);
            bool second=state.queue.Length==0||state.index>=(state.queue.Length+1)/2;
            if(state.outcome==1)return second?"MimicGoodTea":"MimicGoodArrival";
            if(state.outcome==2)return second?"MimicNeutralWindow":"MimicNeutralRooms";
            return second?"MimicBadRadio":state.cause=="badEntry"?"MimicBadEntry":"MimicBadOutside";
        }
        private static int BerestaEndingIndex(MimicState state)
        {
            if(state.queue.Length==0)return 2;
            string line=state.queue[state.index];
            return line.StartsWith(state.cause+".",System.StringComparison.Ordinal)
                &&int.TryParse(line.Substring(state.cause.Length+1),out int index)?Mathf.Clamp(index,0,2):0;
        }
        private static string BerestaEndingFrame(MimicState state)
        {
            int index=BerestaEndingIndex(state);
            switch(state.cause)
            {
                case "endingRescue":return index==0?"MimicGoodArrival":index==1?"MimicNeutralRooms":"MimicGoodTea";
                case "endingAgent":return index==0?"MimicNeutralRooms":index==1?"MimicNeutralWindow":"MimicGoodTea";
                case "endingArchive":return index==0?"MimicBadEntry":index==1?"MimicBadRadio":"MimicNeutralRooms";
                case "endingCold":return index==0?"MimicNeutralRooms":index==1?"MimicBadOutside":"MimicBadRadio";
                case "endingBreach":return index==0?"MimicBadEntry":index==1?"MimicBadRadio":"MimicNeutralRooms";
                case "endingShared":return index==0?"MimicNeutralRooms":index==1?"MimicBadRadio":"MimicNeutralRooms";
                default:return index==0?"MimicNeutralRooms":index==1?"MimicNeutralWindow":"MimicGoodTea";
            }
        }
        private static string BerestaEndingSummary(string cause)
        {
            switch(cause)
            {
                case "endingRescue":return "Раненый спасён. Смена приняла пост.";
                case "endingAgent":return "Агент задержан. Документы на месте.";
                case "endingArchive":return "Из сейфа исчезли листы 1 и 5.";
                case "endingCold":return "На посту остались люди без укрытия.";
                case "endingBreach":return "Изоляция раненого сорвана.";
                case "endingShared":return "Береста не пережил ночь в общем отсеке.";
                case "endingQuarantine":return "Раненый передан смене в изоляции.";
                default:return "Смена приняла людей и журнал.";
            }
        }
        private string lastEndingImage="";
        public void ShowMimicEnding()
        {
            currentView="Ending";IsAuditOpen=false;Clear();
            var model=app.Investigation;string key=EndingFrame(model.State);
            var veil=new VisualElement{name="modal-veil"};screens.Add(veil);
            var stage=new VisualElement{name="ending-stage"};veil.Add(stage);
            var art=new Image{name="ending-art",image=Resources.Load<Texture2D>("Art/Endings/"+key),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};stage.Add(art);
            if(lastEndingImage!=key){art.style.opacity=0;art.schedule.Execute(()=>art.style.opacity=1).StartingIn(16);lastEndingImage=key;}
            var top=new VisualElement{name="ending-top"};stage.Add(top);
            bool second=model.State.queue.Length==0||model.State.index>=(model.State.queue.Length+1)/2;
            Label(top,model.HasBeresta?(BerestaEndingIndex(model.State)+1).ToString("00")+" / 03":second?"02 / 02":"01 / 02","ending-counter");
            Button(top,app.IsQuietPaused?"▶   Продолжить":"Ⅱ   Пауза",app.TogglePause);
            var caption=new VisualElement{name="ending-caption"};stage.Add(caption);
            if(model.Current!=null)
            {
                Label(caption,model.SpeakerName(model.Current),"ending-source");
                Label(caption,model.Render(model.Current.text),"ending-copy");
                Button(caption,"Далее →",()=>{if(app.PauseState!=PauseMode.Menu)model.Next();}).name="ending-next";
            }
            else
            {
                Label(caption,model.State.outcome==1?"ХОРОШАЯ КОНЦОВКА":model.State.outcome==2?"НЕЙТРАЛЬНАЯ КОНЦОВКА":"ПЛОХАЯ КОНЦОВКА","ending-title");
                Label(caption,model.HasBeresta?BerestaEndingSummary(model.State.cause):model.State.outcome==1?"Трое вернулись. Лишний остался за дверью.":model.State.outcome==2?(model.State.powerResult==2?"Люди в тепле. Восстановление станции не завершено.":"Все наши живы. Возвращение не завершено."):model.State.cause=="badEntry"?"Лишний вошёл на станцию.":"Один из наших не вернулся.","ending-copy");
                Button(caption,"В ГЛАВНОЕ МЕНЮ",app.ReturnToTitle,true).name="ending-menu";
            }
        }
    }
}

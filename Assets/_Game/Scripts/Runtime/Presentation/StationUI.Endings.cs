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
            bool second=state.queue.Length==0||state.index>=(state.queue.Length+1)/2;
            if(state.outcome==1)return second?"MimicGoodTea":"MimicGoodArrival";
            if(state.outcome==2)return second?"MimicNeutralWindow":"MimicNeutralRooms";
            return second?"MimicBadRadio":state.cause=="badEntry"?"MimicBadEntry":"MimicBadOutside";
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
            Label(top,second?"02 / 02":"01 / 02","ending-counter");
            Button(top,"Ⅱ   Пауза",app.TogglePause);
            var caption=new VisualElement{name="ending-caption"};stage.Add(caption);
            if(model.Current!=null)
            {
                Label(caption,model.Speaker(model.Current)<0?"ДЕЖУРНЫЙ":model.Contact(model.Speaker(model.Current)),"ending-source");
                Label(caption,model.Render(model.Current.text),"ending-copy");

            }
            else
            {
                Label(caption,model.State.outcome==1?"ХОРОШАЯ КОНЦОВКА":model.State.outcome==2?"НЕЙТРАЛЬНАЯ КОНЦОВКА":"ПЛОХАЯ КОНЦОВКА","ending-title");
                Label(caption,model.State.outcome==1?"Трое вернулись. Лишний остался за дверью.":model.State.outcome==2?(model.State.powerResult==2?"Люди в тепле. Восстановление станции не завершено.":"Все наши живы. Возвращение не завершено."):model.State.cause=="badEntry"?"Лишний вошёл на станцию.":"Один из наших не вернулся.","ending-copy");
                Button(caption,"В ГЛАВНОЕ МЕНЮ",app.ReturnToTitle,true).name="ending-menu";
            }
        }
    }
}

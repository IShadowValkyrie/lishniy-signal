using System;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;
namespace Signal.Presentation
{
    public sealed partial class StationUI
    {
        public bool IsEndingVisible=>currentView=="Ending";
        private bool dialogueReceiving;
        private bool dialogueBuilt;
        public void RefreshInvestigation()
        {
            if(app.IsPaused||IsAuditOpen)return;
            if(currentView=="Room"||currentView=="Investigation"||currentView=="Ending")ShowInvestigation();
        }
        public void ShowInvestigation()
        {
            if(app.Investigation!=null&&app.Investigation.State.outcome>0){ShowMimicEnding();return;}
            ShowRoom();
        }
        private void BuildRoomDialogue()
        {
            var model=app.Investigation;dialogueBuilt=false;
            if(!app.IntroCompleted||model==null||IsAuditOpen)return;
            var panel=new VisualElement{name="radio-dialogue",pickingMode=PickingMode.Position};screens.Add(panel);dialogueBuilt=true;
            dialogueReceiving=app.CurrentRoom.ReceiverOn&&app.CurrentRoom.Radio.OnGroupFrequency;
            if(!dialogueReceiving)
            {
                Label(panel,"Нет приёма · включите радио и настройте 156,800 МГц в аварийном диапазоне.","radio-status");return;
            }
            if(model.Current!=null)
            {
                var line=model.Current;
                Label(panel,model.Speaker(line)<0?"ДЕЖУРНЫЙ":model.Contact(model.Speaker(line)),"radio-source");
                Label(panel,model.Render(line.text),"radio-speech").name="investigation-speech";
                if(app.CurrentRoom.CurrentFocus=="journal")Label(panel,"Чтение досье · разговор приостановлен","radio-status");
                return;
            }
            if(!model.State.started){panel.style.display=DisplayStyle.None;return;}
            Label(panel,"ДЕЖУРНЫЙ · ВЫБЕРИТЕ ОТВЕТ","radio-source");
            if(model.AtGate)
            {
                string status=Localization.Text(model.State.heated?"Обогрев подтверждён":"Обогрев не включён");
                for(int slot=0;slot<4;slot++)
                {
                    int role=Array.IndexOf(model.State.slots,slot);
                    string place=model.Inside(role)?"Внутри станции":model.State.left==role?"Левый отсек":model.State.right==role?"Правый отсек":"Во дворе";
                    status+="  ·  "+(slot+1).ToString("00")+": "+Localization.Text(place);
                }
                Label(panel,status,"radio-status");
            }
            var scroll=new ScrollView(ScrollViewMode.Vertical){name="radio-choices"};panel.Add(scroll);
                foreach(var choice in model.Choices())
                {
                    var c=choice;Button(scroll,model.Render(c.Text),()=>
                    {
                        // Admission is an immediate command: the consequence is already stated in the choice text.
                        c.Select();
                    }).name="investigation-"+c.Id;
                }

        }
        private void TickRoomDialogue()
        {
            if(currentView!="Room"||!app.IntroCompleted||app.Investigation==null||IsAuditOpen)return;
            bool receiving=app.CurrentRoom.ReceiverOn&&app.CurrentRoom.Radio.OnGroupFrequency;
            if(!dialogueBuilt||receiving!=dialogueReceiving)ShowRoom();
        }
    }
}

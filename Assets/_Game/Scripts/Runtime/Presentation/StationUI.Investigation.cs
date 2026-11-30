using System;
using System.Collections.Generic;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;
namespace Signal.Presentation
{
    public sealed partial class StationUI
    {
        public bool IsEndingVisible=>currentView=="Ending";
        private bool dialogueReceiving, dialogueMonitorsOn;
        private bool dialogueBuilt;
        private VisualElement dialoguePanel, dialogueSpeechRow;
        private Label dialogueSource, dialogueSpeech, dialogueStatus;
        private ScrollView dialogueChoices;
        private readonly List<Button> dialogueButtons=new List<Button>();
        private void ClearRoomDialogue()
        {
            dialogueBuilt=false;dialoguePanel=null;dialogueSpeechRow=null;dialogueSource=null;dialogueSpeech=null;
            dialogueStatus=null;dialogueChoices=null;dialogueButtons.Clear();
        }
        public void RefreshInvestigation()
        {
            if(app.PauseState==PauseMode.Menu||IsAuditOpen)return;
            if(currentView=="Room"&&app.Investigation!=null&&app.Investigation.State.outcome==0)
            {BuildRoomDialogue();return;}
            if(currentView=="Room"||currentView=="Investigation"||currentView=="Ending")ShowInvestigation();
        }
        public void ShowInvestigation()
        {
            if(app.Investigation!=null&&app.Investigation.State.outcome>0){ShowMimicEnding();return;}
            ShowRoom();
        }
        private string RoomObjective=>app.Investigation!=null&&app.Investigation.PowerPending?"Восстановить питание или обеспечить резервное тепло":"Установить личности людей на связи";
        private void BuildRoomDialogue()
        {
            var model=app.Investigation;dialogueBuilt=false;
            var objective=screens.Q<Label>(className:"room-objective");if(objective!=null)objective.text=Localization.Text(RoomObjective);
            if(!app.IntroCompleted||model==null||IsAuditOpen)return;
            if(dialoguePanel==null||dialoguePanel.parent!=screens)
            {
                dialogueButtons.Clear();
                dialoguePanel=new VisualElement{name="radio-dialogue",pickingMode=PickingMode.Position};screens.Add(dialoguePanel);
                dialogueSource=Label(dialoguePanel,"","radio-source");
                dialogueSpeechRow=new VisualElement{name="radio-speech-row"};dialoguePanel.Add(dialogueSpeechRow);
                dialogueSpeech=Label(dialogueSpeechRow,"","radio-speech");dialogueSpeech.name="investigation-speech";
                var next=Button(dialogueSpeechRow,"Далее →",()=>
                {
                    if(app.PauseState==PauseMode.Menu||app.IsOverlayOpen||IsAuditOpen||currentView!="Room"||
                        app.CurrentRoom.CurrentFocus=="journal"||!app.CurrentRoom.DialogueReceiving)return;
                    app.Investigation?.Next();
                });next.name="investigation-next";
                dialogueStatus=Label(dialoguePanel,"","radio-status");
                dialogueChoices=new ScrollView(ScrollViewMode.Vertical){name="radio-choices"};dialoguePanel.Add(dialogueChoices);
            }
            // Keep the HUD and subtitle labels alive across lines. Removed answers must also leave
            // the mouse command registry, otherwise an invisible answer could still receive a click.
            foreach(var button in dialogueButtons)pointer.Unregister(button);
            dialogueButtons.Clear();dialogueChoices.Clear();
            dialoguePanel.style.display=DisplayStyle.Flex;
            dialogueSource.style.display=DisplayStyle.None;dialogueSpeechRow.style.display=DisplayStyle.None;
            dialogueStatus.style.display=DisplayStyle.None;dialogueChoices.style.display=DisplayStyle.None;
            dialogueBuilt=true;
            dialogueReceiving=app.CurrentRoom.DialogueReceiving;
            dialogueMonitorsOn=app.CurrentRoom.MonitorsOn;
            if(!dialogueReceiving)
            {
                if(!model.State.started&&!app.CurrentRoom.ReceiverOn)
                    dialogueStatus.text=Localization.Text("Передышка · осмотрите станцию. Включите радио, когда будете готовы продолжить.");
                else dialogueStatus.text=Localization.Text(!app.CurrentRoom.MonitorsOn?"Мониторы выключены · разговор приостановлен":"Нет приёма · включите радио и настройте 156,800 МГц в аварийном диапазоне.");
                dialogueStatus.style.display=DisplayStyle.Flex;return;
            }
            // Both speech and pending answers must leave the notebook footer accessible.
            // The current line/choice is retained until the player returns to the desk.
            if(app.CurrentRoom.CurrentFocus=="journal")
            {dialogueStatus.text=Localization.Text("Чтение досье · разговор приостановлен");dialogueStatus.style.display=DisplayStyle.Flex;return;}
            if(model.Current!=null)
            {
                var line=model.Current;
                dialogueSource.text=Localization.Text(model.SpeakerName(line));
                dialogueSpeech.text=model.Render(line.text);
                dialogueSource.style.display=DisplayStyle.Flex;dialogueSpeechRow.style.display=DisplayStyle.Flex;
                if(model.HasBeresta&&!model.AtGate)
                {
                    dialogueStatus.text=model.BerestaStatus;
                    dialogueStatus.style.display=DisplayStyle.Flex;
                }
                return;
            }
            // Leave the physical player buttons clear, then restore the same pending choices at the desk.
            if((!model.State.started&&!app.IsQuietPaused)||app.CurrentRoom.CurrentFocus=="cd-player")
            {dialoguePanel.style.display=DisplayStyle.None;return;}
            dialogueSource.text=Localization.Text("ДЕЖУРНЫЙ · ВЫБЕРИТЕ ОТВЕТ");dialogueSource.style.display=DisplayStyle.Flex;
            if(model.AtGate||model.HasBeresta)
            {
                string status=model.HasBeresta?model.BerestaStatus:Localization.Text(model.State.heated?"Обогрев подтверждён":"Обогрев не включён");
                if(model.AtGate&&model.HasBeresta)status+="\n";
                for(int slot=0;model.AtGate&&slot<4;slot++)
                {
                    int role=Array.IndexOf(model.State.slots,slot);
                    string place=model.HasBeresta?model.PlaceName(role):model.Inside(role)?"Внутри станции":model.State.left==role?"Левый отсек":model.State.right==role?"Правый отсек":"Во дворе";
                    status+="  ·  "+(slot+1).ToString("00")+": "+Localization.Text(place);
                }
                if(model.PowerStatus.Length>0)status=model.PowerStatus+(model.PowerPending?"":"\n"+status);
                dialogueStatus.text=status;dialogueStatus.style.display=DisplayStyle.Flex;
            }
            dialogueChoices.style.display=DisplayStyle.Flex;
            foreach(var choice in model.Choices())
            {
                var c=choice;var button=Button(dialogueChoices,model.Render(c.Text),()=>
                {
                    if(app.PauseState==PauseMode.Menu||app.IsOverlayOpen||IsAuditOpen||currentView!="Room"||
                        app.CurrentRoom.CurrentFocus=="journal"||!app.CurrentRoom.DialogueReceiving)return;
                    if(c.Id=="repairCamera"){app.CurrentRoom.Focus("camera");return;}
                    if(c.Id=="thermal"||c.Id=="uv"||c.Id=="smile"||c.Id=="wound")
                        app.CurrentRoom.Focus("camera");
                    c.Select();
                });button.name="investigation-"+c.Id;
                dialogueButtons.Add(button);
            }
        }
        private void TickRoomDialogue()
        {
            if(currentView!="Room"||!app.IntroCompleted||app.Investigation==null||IsAuditOpen)return;
            bool receiving=app.CurrentRoom.DialogueReceiving;
            if(!dialogueBuilt||receiving!=dialogueReceiving||app.CurrentRoom.MonitorsOn!=dialogueMonitorsOn)BuildRoomDialogue();
        }
    }
}

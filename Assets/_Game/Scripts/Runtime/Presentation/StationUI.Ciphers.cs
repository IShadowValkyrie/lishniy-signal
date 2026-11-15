using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    public sealed partial class StationUI
    {
        private int cipherIndex;
        private bool cipherFifth;
        public void ShowCipherNotebook(bool fifth=false)
        {
            currentView="CipherNotebook";cipherFifth=fifth;
            if(fifth&&app.Discoveries.FifthRecord==null){app.CloseCipherNotebook();return;}
            var page=fifth?app.Discoveries.FifthRecord:CipherNotebook.Pages[Mathf.Clamp(cipherIndex,0,3)];
            var panel=Modal(fifth?"Отдельная записка / K5":"TOP SECRET / K1–K4","Необязательные записи. Расшифровка не требуется для возвращения экспедиции.");
            panel.AddToClassList("cipher-modal");
            if(!fifth)
            {
                var tabs=new VisualElement();tabs.AddToClassList("cipher-tabs");panel.Add(tabs);
                for(int i=0;i<4;i++){int index=i;var tab=Button(tabs,"K"+(i+1),()=>{cipherIndex=index;ShowCipherNotebook();});tab.EnableInClassList("cipher-selected",i==cipherIndex);}
            }
            var scroll=new ScrollView(ScrollViewMode.Vertical);scroll.AddToClassList("cipher-paper");panel.Add(scroll);
            var text=new Label(page.ciphertext){name="ciphertext",pickingMode=PickingMode.Ignore};text.AddToClassList("ciphertext");
            text.style.unityFontDefinition=FontDefinition.FromFont(Resources.Load<Font>("Fonts/LiberationMono"));scroll.Add(text);
            var actions=new VisualElement();actions.AddToClassList("cipher-actions");panel.Add(actions);
            var feedback=Label(panel,app.Discoveries.CipherSolved(fifth?4:cipherIndex)?"Эта страница уже расшифрована.":"После расшифровки скопируйте 32-буквенный код подтверждения из записи.","cipher-feedback");
            Button(actions,"СКОПИРОВАТЬ ШИФРОТЕКСТ",()=>{GUIUtility.systemCopyBuffer=page.ciphertext;feedback.text=Localization.Text("Шифротекст скопирован.");});
            Button(actions,"ВСТАВИТЬ И ПРОВЕРИТЬ КОД",()=>
            {
                bool accepted=app.Discoveries.SubmitCipherCode(page.id,GUIUtility.systemCopyBuffer,out bool newlyUnlocked);
                feedback.text=Localization.Text(accepted?(newlyUnlocked?"Расшифровка подтверждена. Достижение открыто.":"Эта страница уже расшифрована."):"Код не подошёл. Проверьте расшифровку и выбранную страницу.");
            });
            Button(panel,"ЗАКРЫТЬ ЗАПИСИ",app.CloseCipherNotebook,true);
        }
        private void AddCipherAchievements(VisualElement panel)
        {
            var list=new VisualElement();list.AddToClassList("cipher-achievements");panel.Add(list);
            for(int i=0;i<5;i++)
            {
                bool found=app.Discoveries.CipherSolved(i);var row=new VisualElement();row.AddToClassList("cipher-achievement");list.Add(row);
                Label(row,"K"+(i+1),"cipher-achievement-id");
                Label(row,found?CipherNotebook.AchievementName(i):"Неизвестное достижение","cipher-achievement-name");
                Label(row,found?"ОТКРЫТО":"НЕ ОТКРЫТО","discovery-status");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Signal.Communications;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    public sealed class AuditViewState
    {
        public int Filter=-2, Page=-1;
        public void Reset(){Filter=-2;Page=-1;}
    }

    /// <summary>Paged view of the session log. Reading never changes the world's pause mode.</summary>
    public sealed class TransmissionLogPanel : IDisposable
    {
        private const int PageSize=6;
        private readonly TransmissionLog log;
        private readonly VisualElement rows, panel;
        private readonly Label counter, empty;
        private readonly Button previous, next;
        private readonly List<Button> filters=new List<Button>();
        private readonly List<TransmissionEntry> visible=new List<TransmissionEntry>();
        private readonly VisualElement[] rowPool=new VisualElement[PageSize];
        private readonly Label[,] rowLabels=new Label[PageSize,3];
        private readonly AuditViewState state;
        public TransmissionLogPanel(TransmissionLog log, VisualElement parent, Action<Button,Action> register, Action close, AuditViewState state)
        {
            this.log=log;this.state=state;
            var veil=new VisualElement {name="comms-veil"};parent.Add(veil);
            panel=new VisualElement {name="audit-panel"};veil.Add(panel);
            AddLabel(panel,"ПУ-03 / РАДИООБМЕН","audit-kicker");
            var heading=new VisualElement();heading.AddToClassList("audit-heading");panel.Add(heading);
            AddLabel(heading,"Журнал аудита","audit-title");
            AddButton(heading,"Закрыть  ×",close,register);
            AddLabel(panel,"Зафиксированные реплики · номера обозначают сигналы, а не подтверждённые личности","audit-description");
            var controls=new VisualElement();controls.AddToClassList("audit-filters");panel.Add(controls);
            for(int i=-2;i<4;i++)
            {
                int value=i;
                var button=AddButton(controls,i==-2?"Все":i==-1?"Пост":(i+1).ToString("00"),()=>{state.Filter=value;state.Page=0;Refresh(true);},register);
                filters.Add(button);
            }
            var columns=new VisualElement();columns.AddToClassList("audit-columns");panel.Add(columns);
            AddLabel(columns,"ВРЕМЯ","audit-time");AddLabel(columns,"ИСТОЧНИК","audit-source");AddLabel(columns,"ЗАПИСЬ","audit-text");
            rows=new VisualElement();rows.AddToClassList("audit-rows");panel.Add(rows);
            for(int i=0;i<PageSize;i++)
            {
                var row=new VisualElement();row.AddToClassList("audit-row");if(i%2==1)row.AddToClassList("audit-row-alternate");rowPool[i]=row;
                rowLabels[i,0]=AddLabel(row,"","audit-time");rowLabels[i,1]=AddLabel(row,"","audit-source");rowLabels[i,2]=AddLabel(row,"","audit-text");
            }
            empty=AddLabel(panel,"Радиообмен ещё не записан.","audit-empty");
            var footer=new VisualElement();footer.AddToClassList("audit-footer");panel.Add(footer);
            previous=AddButton(footer,"← Раньше",()=>{state.Page--;Refresh();},register);
            counter=AddLabel(footer,"","audit-counter");
            next=AddButton(footer,"Позже →",()=>{state.Page++;Refresh();},register);
            AddLabel(panel,"СКМ — тихая пауза для чтения. Закрытие журнала не меняет состояние паузы.","audit-help");
            log.EntriesChanged+=OnChanged;
            if(state.Page<0)state.Page=int.MaxValue;Refresh(true);
        }
        private void OnChanged()
        {
            bool atEnd=state.Page>=Mathf.Max(0,(visible.Count-1)/PageSize);
            if(atEnd)state.Page=int.MaxValue;Refresh(true);
        }
        private void Refresh(bool rebuildFilter=false)
        {
            if(rebuildFilter)
            {
                visible.Clear();
                foreach(var entry in log.Entries)if(state.Filter==-2||entry.Slot==state.Filter)visible.Add(entry);
            }
            int pages=Mathf.Max(1,(visible.Count+PageSize-1)/PageSize);state.Page=Mathf.Clamp(state.Page,0,pages-1);
            empty.style.display=visible.Count==0?DisplayStyle.Flex:DisplayStyle.None;
            if(visible.Count==0)empty.text=Localization.Text(log.Entries.Count==0?"Радиообмен ещё не записан.":"Для этого сигнала записей пока нет.");
            for(int rowIndex=0;rowIndex<PageSize;rowIndex++)
            {
                int i=state.Page*PageSize+rowIndex;var row=rowPool[rowIndex];
                if(i>=visible.Count){row.RemoveFromHierarchy();continue;}
                if(row.parent!=rows)rows.Add(row);
                var entry=visible[i];
                rowLabels[rowIndex,0].text=entry.Time;
                rowLabels[rowIndex,1].text=Localization.TransmissionSource(entry.Source);
                rowLabels[rowIndex,2].text=Localization.Text(string.IsNullOrEmpty(entry.Template)?entry.Text:Localization.Narrative(entry.Template,entry.Tokens));
            }
            for(int i=0;i<filters.Count;i++)filters[i].EnableInClassList("audit-selected",i-2==state.Filter);
            counter.text=(state.Page+1)+" / "+pages+Localization.Text("   ·   Записей: ")+visible.Count;
            previous.SetEnabled(state.Page>0);next.SetEnabled(state.Page<pages-1);
        }
        private static Label AddLabel(VisualElement parent,string text,string style)
        {var label=new Label(Localization.Text(text)){pickingMode=PickingMode.Ignore};label.AddToClassList(style);parent.Add(label);return label;}
        private static Button AddButton(VisualElement parent,string text,Action action,Action<Button,Action> register)
        {var b=new Button{text=Localization.Text(text),focusable=false};b.clickable=null;b.AddToClassList("menu-button");register(b,action);parent.Add(b);return b;}
        public bool Scroll(Vector2 screenPosition,float wheel)
        {
            if(panel.panel==null || Mathf.Abs(wheel)<.01f)return false;
            var point=RuntimePanelUtils.ScreenToPanel(panel.panel,new Vector2(screenPosition.x,Screen.height-screenPosition.y));
            if(!panel.worldBound.Contains(point))return false;
            TurnPage(wheel>0?-1:1);return true;
        }
        public void TurnPage(int direction) { state.Page+=Math.Sign(direction);Refresh(); }
        public void Dispose(){log.EntriesChanged-=OnChanged;}
    }
}

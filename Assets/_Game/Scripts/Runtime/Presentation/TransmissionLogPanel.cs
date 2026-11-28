using System;
using System.Collections.Generic;
using Signal.Communications;
using Signal.Core;
using Signal.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    public sealed class AuditViewState
    {
        public int Filter=-2, Page=-1;
        public int NotesPage=-1;
        public bool ShowNotes;
        public void Reset(){Filter=-2;Page=-1;NotesPage=-1;ShowNotes=false;}
    }

    /// <summary>Paged view of the session log. Reading never changes the world's pause mode.</summary>
    public sealed class TransmissionLogPanel : IDisposable
    {
        private const int PageSize=6;
        private readonly TransmissionLog log;
        private readonly VisualElement rows, panel, controls, columns;
        private readonly Label description;
        private readonly Button transmissionsTab, notesTab;
        private readonly MimicInvestigation investigation;
        private readonly List<(string Time, string Text)> notes=new List<(string, string)>();
        private readonly HashSet<string> notedTemplates=new HashSet<string>();
        private readonly Label counter, empty;
        private readonly Button previous, next;
        private readonly List<Button> filters=new List<Button>();
        private readonly List<TransmissionEntry> visible=new List<TransmissionEntry>();
        private readonly VisualElement[] rowPool=new VisualElement[PageSize];
        private readonly Label[,] rowLabels=new Label[PageSize,3];
        private readonly AuditViewState state;
        public TransmissionLogPanel(TransmissionLog log, VisualElement parent, Action<Button,Action> register, Action close, AuditViewState state, MimicInvestigation investigation)
        {
            this.log=log;this.state=state;this.investigation=investigation;
            var veil=new VisualElement {name="comms-veil"};parent.Add(veil);
            panel=new VisualElement {name="audit-panel"};veil.Add(panel);
            AddLabel(panel,"ПУ-03 / РАДИООБМЕН","audit-kicker");
            var heading=new VisualElement();heading.AddToClassList("audit-heading");panel.Add(heading);
            AddLabel(heading,"Журнал аудита","audit-title");
            AddButton(heading,"Закрыть  ×",close,register);
            var tabs=new VisualElement();tabs.AddToClassList("audit-filters");panel.Add(tabs);
            transmissionsTab=AddButton(tabs,"Переговоры",()=>SelectNotes(false),register);
            notesTab=AddButton(tabs,"Заметки дежурного",()=>SelectNotes(true),register);
            description=AddLabel(panel,"Зафиксированные реплики · номера обозначают сигналы, а не подтверждённые личности","audit-description");
            controls=new VisualElement();controls.AddToClassList("audit-filters");panel.Add(controls);
            for(int i=-2;i<4;i++)
            {
                int value=i;
                var button=AddButton(controls,i==-2?"Все":i==-1?"Пост":(i+1).ToString("00"),()=>{state.Filter=value;state.Page=0;Refresh(true);},register);
                filters.Add(button);
            }
            columns=new VisualElement();columns.AddToClassList("audit-columns");panel.Add(columns);
            AddLabel(columns,"ВРЕМЯ","audit-time");AddLabel(columns,"ИСТОЧНИК","audit-source");AddLabel(columns,"ЗАПИСЬ","audit-text");
            rows=new VisualElement();rows.AddToClassList("audit-rows");panel.Add(rows);
            for(int i=0;i<PageSize;i++)
            {
                var row=new VisualElement();row.AddToClassList("audit-row");if(i%2==1)row.AddToClassList("audit-row-alternate");rowPool[i]=row;
                rowLabels[i,0]=AddLabel(row,"","audit-time");rowLabels[i,1]=AddLabel(row,"","audit-source");rowLabels[i,2]=AddLabel(row,"","audit-text");
            }
            empty=AddLabel(panel,"Радиообмен ещё не записан.","audit-empty");
            var footer=new VisualElement();footer.AddToClassList("audit-footer");panel.Add(footer);
            previous=AddButton(footer,"← Раньше",()=>TurnPage(-1),register);
            counter=AddLabel(footer,"","audit-counter");
            next=AddButton(footer,"Позже →",()=>TurnPage(1),register);
            AddLabel(panel,"СКМ — тихая пауза для чтения. Закрытие журнала не меняет состояние паузы.","audit-help");
            log.EntriesChanged+=OnChanged;
            if(Page<0)Page=int.MaxValue;Refresh(true);
        }
        private int Page
        {
            get => state.ShowNotes ? state.NotesPage : state.Page;
            set { if(state.ShowNotes)state.NotesPage=value;else state.Page=value; }
        }
        private int EntryCount => state.ShowNotes ? notes.Count : visible.Count;
        private void SelectNotes(bool selected)
        {
            state.ShowNotes=selected;
            if(Page<0)Page=int.MaxValue;
            Refresh(true);
        }
        private void OnChanged()
        {
            bool atEnd=Page>=Mathf.Max(0,(EntryCount-1)/PageSize);
            if(atEnd)Page=int.MaxValue;Refresh(true);
        }
        private void Refresh(bool rebuildFilter=false)
        {
            bool showingNotes=state.ShowNotes;
            transmissionsTab.EnableInClassList("audit-selected",!showingNotes);
            notesTab.EnableInClassList("audit-selected",showingNotes);
            notesTab.SetEnabled(investigation!=null);
            controls.style.display=columns.style.display=showingNotes?DisplayStyle.None:DisplayStyle.Flex;
            description.text=Localization.Text(showingNotes
                ?"Короткие записи по уже полученным сведениям."
                :"Зафиксированные реплики · номера обозначают сигналы, а не подтверждённые личности");

            if(rebuildFilter)
            {
                if(showingNotes)
                {
                    notes.Clear();notedTemplates.Clear();
                    if(investigation!=null)
                        foreach(var entry in log.Entries)
                        {
                            var note=investigation.DutyNoteFor(entry);
                            if(note!=null&&notedTemplates.Add(entry.Template))notes.Add((entry.Time,note));
                        }
                }
                else
                {
                    visible.Clear();
                    foreach(var entry in log.Entries)
                        if(state.Filter==-2||entry.Slot==state.Filter)visible.Add(entry);
                }
            }

            int count=EntryCount;
            int pages=Mathf.Max(1,(count+PageSize-1)/PageSize);
            Page=Mathf.Clamp(Page,0,pages-1);
            empty.style.display=count==0?DisplayStyle.Flex:DisplayStyle.None;
            if(count==0)empty.text=Localization.Text(showingNotes
                ?"Пока записывать нечего. Заметки появятся после переговоров."
                :log.Entries.Count==0?"Радиообмен ещё не записан.":"Для этого сигнала записей пока нет.");

            for(int rowIndex=0;rowIndex<PageSize;rowIndex++)
            {
                int i=Page*PageSize+rowIndex;
                var row=rowPool[rowIndex];
                if(i>=count){row.RemoveFromHierarchy();continue;}
                if(row.parent!=rows)rows.Add(row);
                var source=rowLabels[rowIndex,1];
                source.style.display=showingNotes?DisplayStyle.None:DisplayStyle.Flex;
                if(showingNotes)
                {
                    rowLabels[rowIndex,0].text=notes[i].Time;
                    rowLabels[rowIndex,2].text=notes[i].Text;
                    continue;
                }
                var entry=visible[i];
                rowLabels[rowIndex,0].text=entry.Time;
                source.text=Localization.TransmissionSource(entry.Source);
                rowLabels[rowIndex,2].text=Localization.Text(string.IsNullOrEmpty(entry.Template)?entry.Text:Localization.Narrative(entry.Template,entry.Tokens));
            }
            for(int i=0;i<filters.Count;i++)filters[i].EnableInClassList("audit-selected",i-2==state.Filter);
            counter.text=(Page+1)+" / "+pages+Localization.Text("   ·   Записей: ")+count;
            previous.SetEnabled(Page>0);next.SetEnabled(Page<pages-1);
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
        public void TurnPage(int direction) { Page+=Math.Sign(direction);Refresh(); }
        public void Dispose(){log.EntriesChanged-=OnChanged;}
    }
}

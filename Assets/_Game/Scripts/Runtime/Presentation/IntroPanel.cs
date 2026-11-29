using System;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    /// <summary>Subtitle/receiver view. Rebuilding a modal never restarts its narrative beat.</summary>
    public sealed class IntroPanel : IDisposable
    {
        private readonly StationDirector app;
        private readonly VisualElement curtain, subtitle, jump;
        private readonly Label speaker, body, index;
        private readonly Button next, nextTransition;
        private float previousCurtain = -1;
        public IntroPanel(StationDirector app, VisualElement parent, Action<Button,Action> register)
        {
            this.app = app;
            var view = new VisualElement { name="intro-view",pickingMode=PickingMode.Ignore };parent.Add(view);
            curtain = new VisualElement {name="intro-curtain",pickingMode=PickingMode.Ignore};view.Add(curtain);
            var header=new VisualElement {name="intro-header",pickingMode=PickingMode.Ignore};view.Add(header);
            Label(header,"СЕВЕР-7  /  ДЕЖУРНЫЙ ПОСТ","room-location");
            var actions=new VisualElement();actions.AddToClassList("intro-actions");header.Add(actions);
            AddButton(actions,"В меню",app.ReturnToTitle,register);
            AddButton(actions,app.IsQuietPaused?"▶   Продолжить":"Ⅱ   Пауза",app.TogglePause,register);
            AddButton(actions,"Пропустить вступление",app.Intro.Skip,register);
            nextTransition=AddButton(actions,"Далее  →",app.Intro.Next,register);
            if(app.IsQuietPaused)Label(view,"ВРЕМЯ ОСТАНОВЛЕНО · СКМ — ПРОДОЛЖИТЬ","quiet-pause");
            jump=new VisualElement {name="intro-time-jump",pickingMode=PickingMode.Ignore};view.Add(jump);
            Label(jump,"СЕВЕР-7 / НОЧНАЯ СМЕНА","intro-kicker");Label(jump,"Два часа спустя","intro-jump-title");
            subtitle=new VisualElement {name="intro-subtitle",pickingMode=PickingMode.Ignore};view.Add(subtitle);
            var top=new VisualElement();top.AddToClassList("intro-subtitle-top");subtitle.Add(top);
            speaker=Label(top,"","intro-speaker");index=Label(top,"","intro-reception");
            body=Label(subtitle,"","intro-body");
            var foot=new VisualElement();foot.AddToClassList("intro-subtitle-footer");subtitle.Add(foot);
            Label(foot,"СКМ — остановить время и прочитать","intro-help");
            next=AddButton(foot,"Далее  →",app.Intro.Next,register);next.name="intro-next";
            app.Intro.Changed+=Refresh;Refresh();Tick();
        }
        private static Label Label(VisualElement parent,string text,string style)
        {
            var label=new Label(Localization.Text(text)) {pickingMode=PickingMode.Ignore};label.AddToClassList(style);parent.Add(label);return label;
        }
        private static Button AddButton(VisualElement parent,string caption,Action action,Action<Button,Action> register)
        {
            var button=new Button {text=Localization.Text(caption),focusable=false};button.clickable=null;button.AddToClassList("menu-button");register(button,action);parent.Add(button);return button;
        }
        private void Refresh()
        {
            var beat=app.Intro.Beat;if(beat==null)return;
            bool timeJump=beat.kind=="jump", line=beat.kind=="line";
            jump.style.display=timeJump?DisplayStyle.Flex:DisplayStyle.None;
            bool hasText=line&&!string.IsNullOrEmpty(beat.text);
            subtitle.style.display=hasText?DisplayStyle.Flex:DisplayStyle.None;
            speaker.text=Localization.Text(beat.speaker);
            index.text=beat.speaker=="ГОЛОС"?Localization.Text("СИГНАЛ ")+(app.Intro.CurrentSignalSlot+1).ToString("00"):beat.speaker=="ДЕЖУРНЫЙ"?Localization.Text("ПЕРЕДАЧА / СЕВЕР-7"):Localization.Text("ПРИЁМ");
            body.text=Localization.Text(beat.text);
            nextTransition.style.display=app.IsQuietPaused&&!hasText?DisplayStyle.Flex:DisplayStyle.None;
            next.style.display=hasText?DisplayStyle.Flex:DisplayStyle.None;
        }
        public void Tick()
        {
            float value=app.Intro.Curtain;
            if(Mathf.Approximately(value,previousCurtain))return;
            previousCurtain=value;curtain.style.opacity=value;
            curtain.style.display=value>.0001f?DisplayStyle.Flex:DisplayStyle.None;
            jump.style.opacity=Mathf.Clamp01((value-.3f)/.7f);
        }
        public void Dispose(){app.Intro.Changed-=Refresh;}
    }
}

using System;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class StationUI : MonoBehaviour
    {
        private StationDirector app;
        private VisualElement root, screens, fade, tooltip;
        private Label tooltipTitle, tooltipAction;
        public float Fade { get; private set; } = 1;
        private float splashStarted;
        private Label splashMark;
        private Label splashWord;
        private Label splashCaption;
        private Label arrivalLabel;
        private StationPointerRouter pointer;
        private IntroPanel introPanel;
        private TransmissionLogPanel auditPanel;
        private readonly AuditViewState auditState=new AuditViewState();
        public bool IsAuditOpen { get; private set; }
        public bool InputConsumedThisFrame { get; private set; }
        // Automated runs inject complete gestures through ProcessPointer; physical input stays enabled in normal play.
        public bool AcceptPhysicalInput { get; set; } = true;
        private PanelSettings runtimePanel;
        private int viewportWidth,viewportHeight;
        private VisualElement toast;
        private float toastStarted=-100;
        private string currentView;
        private void RefreshLanguage()
        {
            switch(currentView)
            {
                case "Ending":ShowMimicEnding();break;
                case "InvestigationConfirm":
                case "InvestigationAudit":
                case "Investigation":ShowInvestigation();break;
                case "Settings":ShowSettings();break;
                case "NewShift":ShowNewShiftConfirmation();break;
                case "Pause":ShowPause();break;
                case "Title":ShowTitle();break;
                case "Discoveries":ShowDiscoveries();break;
                case "CipherNotebook":ShowCipherNotebook(cipherFifth);break;
                case "Intro":ShowIntro();break;
                case "Room":ShowRoom();break;
                case "Arrival":ShowArrival();break;
                case "Splash":ShowSplash();break;
            }
        }


        public void Initialize(StationDirector director)
        {
            app = director;Localization.Changed+=RefreshLanguage;
            var template = Resources.Load<PanelSettings>("UI/StationPanel");
            var settings = template != null ? Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            runtimePanel=settings;
            settings.name = "Signal Runtime Panel";
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            UpdateViewport();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/RuntimeTheme");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
            pointer = new StationPointerRouter(root, app.Sound.PlayClick);
            root.name = "signal-root"; root.pickingMode = PickingMode.Ignore;
            var style = Resources.Load<StyleSheet>("UI/Station");
            if (style != null) root.styleSheets.Add(style);
            var font = Resources.Load<Font>("Fonts/LiberationSans");
            if (font != null) root.style.unityFontDefinition = FontDefinition.FromFont(font);
            screens = new VisualElement { name = "screens", pickingMode = PickingMode.Ignore };
            root.Add(screens);
            tooltip = new VisualElement { name = "tooltip", pickingMode = PickingMode.Ignore };
            tooltipTitle = new Label(); tooltipAction = new Label(); tooltipAction.AddToClassList("muted");
            tooltip.Add(tooltipTitle); tooltip.Add(tooltipAction); root.Add(tooltip); tooltip.style.display = DisplayStyle.None;
            toast=new VisualElement {name="discovery-toast",pickingMode=PickingMode.Ignore,usageHints=UsageHints.DynamicTransform};root.Add(toast);toast.style.display=DisplayStyle.None;
            fade = new VisualElement { name = "fade", pickingMode = PickingMode.Ignore }; root.Add(fade); SetFade(1);
        }

        public void SetFade(float value) { Fade = Mathf.Clamp01(value); if (fade != null) {fade.style.opacity = Fade;fade.style.display=Fade>0?DisplayStyle.Flex:DisplayStyle.None;} }
        private void Clear() { auditPanel?.Dispose();auditPanel=null;introPanel?.Dispose();introPanel=null;pointer.Clear();screens.Clear();ClearRoomDialogue(); splashMark = null; splashWord = null; splashCaption = null; arrivalLabel = null; SetTooltip(null, null); }
        public void HideScreens() { Clear();HideToast(); }

        private Label Label(VisualElement parent, string text, string className)
        {
            var label = new Label(Localization.Text(text)); label.AddToClassList(className); label.pickingMode = PickingMode.Ignore; parent.Add(label); return label;
        }

        private Button Button(VisualElement parent, string text, Action clicked, bool primary = false)
        {
            // One mouse route owns buttons. Native Clickable and world raycasts must not both consume the gesture.
            var button = new Button { text = Localization.Text(text), focusable=false };
            button.clickable=null;pointer.Register(button,clicked);
            button.AddToClassList(primary ? "primary-button" : "menu-button");
            parent.Add(button); return button;
        }

        public void ShowSplash()
        {
            currentView="Splash";
            Clear(); splashStarted = Time.unscaledTime;
            var splash = new VisualElement { name = "splash" }; screens.Add(splash);
            splashWord = Label(splash, "Я К У Д З А", "splash-word");
            splashMark = Label(splash, "G A M E S", "splash-caption");
            splashCaption = Label(splash, "П Р Е Д С Т А В Л Я Е Т", "splash-small");
        }

        public void ShowTitle()
        {
            currentView="Title";
            IsAuditOpen=false;auditState.Reset();
            Clear();
            var panel = new VisualElement { name = "title-panel" }; screens.Add(panel);
            Label(panel, app.Settings.teamName.ToUpperInvariant(), "eyebrow");
            var titleTexture=Resources.Load<Texture2D>("Art/TitleLogo");
            if(Localization.Language==GameLanguage.Russian&&titleTexture!=null)
            {
                var logo=new Image {name="title-logo",image=titleTexture,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
                logo.AddToClassList("game-title-logo");panel.Add(logo);
            }
            else Label(panel, Localization.Text(app.Settings.gameTitle).Replace(" ", "\n"), "game-title");
            Label(panel, "Три сотрудника. Четыре сигнала.", "tagline");
            var buttons = new VisualElement(); buttons.AddToClassList("menu-actions"); panel.Add(buttons);
            if(app.Saves.Repository.HasSave)Button(buttons,"ПРОДОЛЖИТЬ     →",app.ContinueShift,true);
            Button(buttons, "НАЧАТЬ СМЕНУ     →", app.RequestStartShift, !app.Saves.Repository.HasSave);
            Button(buttons, "Настройки", app.ShowSettings);
            Button(buttons, "Достижения", app.ShowDiscoveries);
            Button(buttons, "Выйти", app.Quit);
            Label(panel, "ДЕТЕКТИВНЫЙ КВЕСТ", "title-footer");
            if(app.Saves.Repository.RecoveredBackup)Label(panel,"Восстановлена резервная копия сохранения.","setting-help");
            else if(app.Saves.Repository.HasReadError)Label(panel,"Сохранение недоступно или несовместимо с этой версией.","setting-help");
        }

        public void ShowNewShiftConfirmation()
        {
            currentView="NewShift";
            var panel=Modal("Начать новую смену?","Новая смена заменит текущее сохранение. Достижения и настройки сохранятся.");
            panel.Add(new VisualElement{name="new-shift-confirm",pickingMode=PickingMode.Ignore});
            Button(panel,"НАЧАТЬ ЗАНОВО  →",app.StartShift,true);
            Button(panel,"НАЗАД  →",ShowTitle);
        }
        public void ShowArrival()
        {
            currentView="Arrival";
            IsAuditOpen=false;auditState.Reset();
            Clear();
            var arrival = new VisualElement { name = "arrival" }; screens.Add(arrival);
            Label(arrival, "ДИСПЕТЧЕРСКАЯ", "eyebrow");
            arrivalLabel = Label(arrival, "Подготовка рабочего места", "arrival-caption");
        }

        public void ShowIntro()
        {
            currentView="Intro";
            Clear(); HideToast();
            introPanel = new IntroPanel(app, screens, pointer.Register);
            if(IsAuditOpen)BuildAudit();
        }

        public void ShowRoom()
        {
            currentView="Room";
            Clear();HideToast();
            var header = new VisualElement { name = "room-header", pickingMode = PickingMode.Ignore }; screens.Add(header);
            BuildRoomCornerActions(header);
            if(app.IsQuietPaused)Label(screens,"ВРЕМЯ ОСТАНОВЛЕНО · СКМ — ПРОДОЛЖИТЬ","quiet-pause");
            if(app.IntroCompleted)Label(screens,RoomObjective,"room-objective");
            BuildRoomNavigation();
            if(app.CurrentRoom.CurrentFocus=="communications")
            {
                var tools=new VisualElement{name="comms-tools"};screens.Add(tools);
                Label(tools,"ПУ-03 / ТЕРМИНАЛ СВЯЗИ","section-caption");
                Button(tools,"Журнал аудита",ToggleAudit);
            }
            if(app.CurrentRoom.CurrentFocus=="restricted-file")
            {
                var tools=new VisualElement{name="comms-tools"};screens.Add(tools);Label(tools,"TOP SECRET / K1–K4","section-caption");
                Button(tools,"ОТКРЫТЬ ЗАПИСИ",()=>app.OpenCipherNotebook());
            }
            if(app.CurrentRoom.CanInspectCipherNote)
            {
                var tools=new VisualElement{name="comms-tools"};screens.Add(tools);Button(tools,"ОСМОТРЕТЬ СКРЫТЫЙ ОТСЕК",()=>app.OpenCipherNotebook(true));
            }
            BuildRoomDialogue();
            if(IsAuditOpen)BuildAudit();
        }

        public void RefreshSession()
        {
            if(app.Stage==AppStage.Intro)ShowIntro();else if(app.Stage==AppStage.Room)ShowRoom();
        }
        public void ToggleAudit()
        {
            if(app.Stage!=AppStage.Room)return;
            IsAuditOpen=!IsAuditOpen;RefreshSession();
        }
        private void BuildAudit()
        {
            auditPanel=new TransmissionLogPanel(app.CurrentRoom.Communications,screens,pointer.Register,ToggleAudit,auditState,app.Investigation);
        }

        private VisualElement Modal(string title, string description)
        {
            Clear();
            var veil = new VisualElement { name = "modal-veil" }; screens.Add(veil);
            var panel = new VisualElement { name = "modal" }; veil.Add(panel);
            Label(panel,"ПОСТ 07  /  СЕВЕР-7","panel-code");
            Label(panel, app.Settings.gameTitle, "eyebrow");
            Label(panel, title, "modal-title");
            if (!string.IsNullOrEmpty(description)) Label(panel, description, "modal-description");
            return panel;
        }

        public void ShowPause()
        {
            currentView="Pause";
            var panel=Modal("Смена приостановлена", "События и перемещения остановлены. Можно спокойно перевести дух.");
            Button(panel,"ПРОДОЛЖИТЬ СМЕНУ  →",app.TogglePause,true);
            var row=new VisualElement();row.AddToClassList("action-grid");panel.Add(row);
            Button(row,"Настройки",app.ShowSettings);
            var saveStatus=Label(panel,"Смена сохраняется автоматически каждые 15 секунд и при выходе.","setting-help");
            Button(panel,"Сохранить смену",()=>saveStatus.text=Localization.Text(app.Saves.Save()?"Смена сохранена":"Не удалось сохранить смену. Проверьте доступ к папке сохранений."));
            Divider(panel);
            Button(panel,"В ГЛАВНОЕ МЕНЮ",app.ReturnToTitle);
            Button(panel,"Выйти из игры",app.Quit).AddToClassList("quiet-button");
        }
        private void Divider(VisualElement parent)
        {
            var line=new VisualElement {pickingMode=PickingMode.Ignore};line.AddToClassList("panel-divider");parent.Add(line);
        }
        private void SettingSlider(VisualElement panel,string title,string hint,float min,float max,float current,Action<float> changed,bool percent)
        {
            var group=new VisualElement();group.AddToClassList("setting-group");panel.Add(group);
            var row=new VisualElement();row.AddToClassList("setting-row");group.Add(row);
            Label(row,title,"setting-label");
            var value=Label(row,percent?Mathf.RoundToInt(current*100)+" %":current.ToString("0.0")+" ×","setting-value");
            Label(group,hint,"setting-help");
            var slider=new Slider(min,max){value=current};group.Add(slider);
            slider.RegisterValueChangedCallback(e=>{changed(e.newValue);value.text=percent?Mathf.RoundToInt(e.newValue*100)+" %":e.newValue.ToString("0.0")+" ×";});
        }
        public void ShowSettings()
        {
            currentView="Settings";
            var panel=Modal("Настройки", "Подстройте станцию под себя.");
            Label(panel,"01  /  ЗВУК","section-caption");
            SettingSlider(panel,"Громкость","Звуки комнаты, интерфейса и радиоприёмника",0,1,app.Preferences.Volume,app.Preferences.SetVolume,true);
            Divider(panel);Label(panel,"02  /  УПРАВЛЕНИЕ И КАМЕРА","section-caption");
            SettingSlider(panel,"Чувствительность обзора","Поворот камеры при удержании правой кнопки мыши",.2f,2,app.Preferences.Sensitivity,app.Preferences.SetSensitivity,false);
            var motion=new Toggle{text=Localization.Text("Уменьшить движение камеры"),value=app.Preferences.ReducedMotion};panel.Add(motion);
            AddVisibleCheckmark(motion);
            motion.RegisterValueChangedCallback(e=>app.Preferences.SetReducedMotion(e.newValue));
            var manualDialogue=new Toggle{text=Localization.Text("Ручное перелистывание реплик"),value=app.Preferences.ManualDialogue};
            panel.Add(manualDialogue);
            AddVisibleCheckmark(manualDialogue);
            manualDialogue.RegisterValueChangedCallback(e=>app.Preferences.SetManualDialogue(e.newValue));
            Divider(panel);Label(panel,"03  /  ЭКРАН","section-caption");
            var fullscreen=new Toggle{text=Localization.Text("Полноэкранный режим"),value=app.Preferences.Fullscreen};panel.Add(fullscreen);
            var fullscreenMark=AddVisibleCheckmark(fullscreen);
            fullscreen.RegisterValueChangedCallback(e=>app.Preferences.SetFullscreen(e.newValue));
            fullscreen.schedule.Execute(() =>
            {
                bool active=app.Preferences.Fullscreen;
                fullscreen.SetValueWithoutNotify(active);
                if(fullscreenMark!=null)fullscreenMark.style.display=active?DisplayStyle.Flex:DisplayStyle.None;
            }).Every(200);
            Divider(panel);Label(panel,"04  /  ЯЗЫК","section-caption");
            Label(panel,"Язык интерфейса и текста игры","setting-help");
            var languages=new VisualElement();languages.AddToClassList("language-options");panel.Add(languages);
            var russian=Button(languages,"Русский",()=>app.Preferences.SetLanguage(GameLanguage.Russian));russian.name="language-ru";
            var english=Button(languages,"English",()=>app.Preferences.SetLanguage(GameLanguage.English));english.name="language-en";
            russian.EnableInClassList("language-selected",app.Preferences.Language==GameLanguage.Russian);
            english.EnableInClassList("language-selected",app.Preferences.Language==GameLanguage.English);
            Label(panel,"Изменения сохраняются автоматически","setting-help");
            Button(panel,"ГОТОВО  →",app.CloseSettings,true);
        }
        private static VisualElement AddVisibleCheckmark(Toggle toggle)
        {
            var checkmark=toggle.Q<VisualElement>(className:"unity-toggle__checkmark");
            if(checkmark==null)return null;
            var mark=new VisualElement { pickingMode=PickingMode.Ignore };
            mark.AddToClassList("setting-checkmark");
            checkmark.Add(mark);
            mark.style.display=toggle.value?DisplayStyle.Flex:DisplayStyle.None;
            toggle.RegisterValueChangedCallback(e=>mark.style.display=e.newValue?DisplayStyle.Flex:DisplayStyle.None);
            return mark;
        }
        public void ShowDiscoveries()
        {
            currentView="Discoveries";
            bool found=app.Discoveries.ConsultantFound;
            var panel=Modal("Достижения", "Находки, сделанные во время смены.");panel.AddToClassList("discoveries-modal");
            Label(panel,((found?1:0)+app.Discoveries.CipherCount).ToString("00")+Localization.Text(" / 06   ДОСТИЖЕНИЙ"),"collection-progress");
            var scroll=new ScrollView(ScrollViewMode.Vertical);scroll.AddToClassList("discovery-scroll");panel.Add(scroll);
            var card=new VisualElement();card.AddToClassList("discovery-card");scroll.Add(card);
            if(found)
            {
                var portrait=new Image {image=Resources.Load<Texture2D>("Art/SecretPortraitCutout"),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};portrait.AddToClassList("discovery-portrait");card.Add(portrait);
            }
            else Label(card,"?","discovery-symbol");
            var content=new VisualElement();content.AddToClassList("discovery-copy");card.Add(content);
            Label(content,"СКРЫТОЕ ДОСТИЖЕНИЕ","section-caption");
            Label(content,found?"Особый консультант":"Неизвестное достижение","discovery-title");
            Label(content,found?"Найдена незарегистрированная вклейка в конце блокнота. Совпадение? Вряд ли.":"Осматривайте комнату и заглядывайте туда, где, казалось бы, уже ничего нет.","discovery-description");
            Label(content,found?"ОТКРЫТО":"НЕ ОТКРЫТО","discovery-status");
            AddCipherAchievements(scroll);
            Divider(panel);Button(panel,"НАЗАД  →",app.CloseDiscoveries,true);
        }
        private void HideToast(){if(toast!=null)toast.style.display=DisplayStyle.None;}
        public void ShowDiscoveryToast(){BuildDiscoveryToast("Особый консультант");}
        public void ShowCipherDiscoveryToast(string id)
        {int index=id=="K1"?0:id=="K2"?1:id=="K3"?2:id=="K4"?3:4;BuildDiscoveryToast(CipherNotebook.AchievementName(index));}
        private void BuildDiscoveryToast(string title)
        {
            if(app.Stage!=AppStage.Room)return;
            app.Sound.PlayConfirm();toast.Clear();toastStarted=Time.unscaledTime;toast.style.display=DisplayStyle.Flex;
            var badge=new VisualElement();badge.AddToClassList("toast-badge");badge.pickingMode=PickingMode.Ignore;toast.Add(badge);Label(badge,"✦","toast-star");
            var copy=new VisualElement {pickingMode=PickingMode.Ignore};copy.AddToClassList("toast-copy");toast.Add(copy);
            Label(copy,"ДОСТИЖЕНИЕ ОТКРЫТО","toast-eyebrow");Label(copy,title,"toast-title");Label(copy,"Сохранено в списке достижений","toast-description");
        }
        /// <summary>The real mouse and regression checks share this pixel-coordinate route.</summary>
        public bool ProcessAuditScroll(Vector2 position,float wheel)
        {
            bool consumed=auditPanel!=null && auditPanel.Scroll(position,wheel);
            InputConsumedThisFrame|=consumed;return consumed;
        }
        public void ProcessPointer(Vector2 screenPosition,bool down,bool up)
        {
            InputConsumedThisFrame |= pointer != null && pointer.Process(screenPosition,down,up);
        }

        public void SetTooltip(string title, string action)
        {
            if (tooltip == null) return;
            if(app.Stage==AppStage.Intro){title=null;action=null;}
            tooltip.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            tooltipTitle.text = Localization.Text(title ?? ""); tooltipAction.text = Localization.Text(action ?? "");
            if(root.panel!=null)
            {
                var point=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y));
                tooltip.style.left=Mathf.Clamp(point.x+22,15,Mathf.Max(15,root.resolvedStyle.width-315));
                tooltip.style.top=Mathf.Clamp(point.y+25,85,Mathf.Max(85,root.resolvedStyle.height-120));
            }
        }

        public bool IsPointerOverControl(Vector2 screenPosition) => pointer != null && pointer.IsOverControl(screenPosition);

        private void UpdateViewport()
        {
            if(runtimePanel==null || (viewportWidth==Screen.width&&viewportHeight==Screen.height))return;
            viewportWidth=Screen.width;viewportHeight=Screen.height;
            runtimePanel.referenceResolution=(float)Screen.width/Screen.height<1.4f?new Vector2Int(1280,1080):new Vector2Int(1920,1080);
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused)pointer?.Cancel();
        }

        private void OnDestroy()
        {
            Localization.Changed-=RefreshLanguage;
            DisposeRoomIcons();
            introPanel?.Dispose();
            auditPanel?.Dispose();
            pointer?.Clear();
            var document = GetComponent<UIDocument>();
            if (document != null) document.panelSettings = null;
            if (runtimePanel != null) Destroy(runtimePanel);
        }

        private void Update()
        {
            app.Preferences.UpdateDisplay();
            if(AcceptPhysicalInput && Input.GetKeyDown(KeyCode.F11))
                app.Preferences.SetFullscreen(!app.Preferences.Fullscreen);
            UpdateViewport();
            introPanel?.Tick();
            TickRoomDialogue();
            InputConsumedThisFrame=false;
            if(AcceptPhysicalInput)
            {
                ProcessAuditScroll(Input.mousePosition,Input.mouseScrollDelta.y);
                ProcessPointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
                if(Input.GetMouseButtonDown(2))app.ToggleQuietPause();
            }
            if(toast!=null && toast.style.display.value!=DisplayStyle.None)
            {
                float elapsed=Time.unscaledTime-toastStarted;
                toast.style.opacity=Mathf.Min(Mathf.Clamp01(elapsed/.35f),Mathf.Clamp01((6-elapsed)/.65f));
                // Translate the existing geometry instead of relaying out the toast and its labels.
                toast.style.translate=new Translate(-Mathf.Pow(1-Mathf.Clamp01(elapsed/.4f),3)*45,0,0);
                if(elapsed>=6)toast.style.display=DisplayStyle.None;
            }
            app.TickInvestigation(Time.unscaledDeltaTime);
            if (splashMark != null)
            {
                float t = Time.unscaledTime - splashStarted;
                splashWord.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.5f));
                splashMark.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .45f) * 1.4f));
                splashCaption.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 1.05f) * 1.5f));
            }
            if (arrivalLabel != null && app.CurrentRoom != null && app.CurrentRoom.Powered) arrivalLabel.text = Localization.Text("Системы готовы");
        }
    }
}

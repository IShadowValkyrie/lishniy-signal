using System;
using System.Collections.Generic;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    [DefaultExecutionOrder(-1000)]
    public sealed class StationUI : MonoBehaviour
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
        private readonly Dictionary<Button,Action> commands=new Dictionary<Button,Action>();
        private Button pressedButton;
        public bool InputConsumedThisFrame { get; private set; }
        private PanelSettings runtimePanel;
        private int viewportWidth,viewportHeight;
        private VisualElement toast;
        private float toastStarted=-100;


        public void Initialize(StationDirector director)
        {
            app = director;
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
            root.name = "signal-root"; root.pickingMode = PickingMode.Ignore;
            var style = Resources.Load<StyleSheet>("UI/Station");
            if (style != null) root.styleSheets.Add(style);
            var font = Resources.Load<Font>("Fonts/DejaVuSans");
            if (font != null) root.style.unityFontDefinition = FontDefinition.FromFont(font);
            screens = new VisualElement { name = "screens", pickingMode = PickingMode.Ignore };
            root.Add(screens);
            tooltip = new VisualElement { name = "tooltip", pickingMode = PickingMode.Ignore };
            tooltipTitle = new Label(); tooltipAction = new Label(); tooltipAction.AddToClassList("muted");
            tooltip.Add(tooltipTitle); tooltip.Add(tooltipAction); root.Add(tooltip); tooltip.style.display = DisplayStyle.None;
            toast=new VisualElement {name="discovery-toast",pickingMode=PickingMode.Ignore};root.Add(toast);toast.style.display=DisplayStyle.None;
            fade = new VisualElement { name = "fade", pickingMode = PickingMode.Ignore }; root.Add(fade); SetFade(1);
        }

        public void SetFade(float value) { Fade = Mathf.Clamp01(value); if (fade != null) fade.style.opacity = Fade; }
        private void Clear() { pressedButton=null;commands.Clear();screens.Clear(); splashMark = null; splashWord = null; splashCaption = null; arrivalLabel = null; SetTooltip(null, null); }
        public void HideScreens() { Clear();HideToast(); }

        private Label Label(VisualElement parent, string text, string className)
        {
            var label = new Label(text); label.AddToClassList(className); label.pickingMode = PickingMode.Ignore; parent.Add(label); return label;
        }

        private Button Button(VisualElement parent, string text, Action clicked, bool primary = false)
        {
            // One mouse route owns buttons. Native Clickable and world raycasts must not both consume the gesture.
            var button = new Button { text = text, focusable=false };
            button.clickable=null;commands.Add(button,clicked);
            button.AddToClassList(primary ? "primary-button" : "menu-button");
            parent.Add(button); return button;
        }

        public void ShowSplash()
        {
            Clear(); splashStarted = Time.unscaledTime;
            var splash = new VisualElement { name = "splash" }; screens.Add(splash);
            splashWord = Label(splash, "Я К У Д З А", "splash-word");
            splashMark = Label(splash, "G A M E S", "splash-caption");
            splashCaption = Label(splash, "П Р Е Д С Т А В Л Я Е Т", "splash-small");
        }

        public void ShowTitle()
        {
            Clear();
            var panel = new VisualElement { name = "title-panel" }; screens.Add(panel);
            Label(panel, app.Settings.teamName.ToUpperInvariant(), "eyebrow");
            Label(panel, app.Settings.gameTitle.Replace(" ", "\n"), "game-title");
            Label(panel, "Три сотрудника. Четыре сигнала.", "tagline");
            var buttons = new VisualElement(); buttons.AddToClassList("menu-actions"); panel.Add(buttons);
            Button(buttons, "НАЧАТЬ СМЕНУ     →", app.StartShift, true);
            Button(buttons, "Настройки", app.ShowSettings);
            Button(buttons, "Достижения", app.ShowDiscoveries);
            Button(buttons, "Выйти", app.Quit);
            Label(panel, "ДЕТЕКТИВНЫЙ КВЕСТ", "title-footer");
        }

        public void ShowArrival()
        {
            Clear();
            var arrival = new VisualElement { name = "arrival" }; screens.Add(arrival);
            Label(arrival, "ДИСПЕТЧЕРСКАЯ", "eyebrow");
            arrivalLabel = Label(arrival, "Подготовка рабочего места", "arrival-caption");
        }

        public void ShowRoom()
        {
            Clear();HideToast();
            var header = new VisualElement { name = "room-header", pickingMode = PickingMode.Ignore }; screens.Add(header);
            Label(header, "СТАНЦИЯ / ДИСПЕТЧЕРСКАЯ", "room-location");
            var roomActions=new VisualElement();roomActions.style.flexDirection=FlexDirection.Row;header.Add(roomActions);
            Button(roomActions,"В меню",app.ReturnToTitle);
            Button(roomActions, app.IsQuietPaused?"▶   Продолжить":"Ⅱ   Пауза", app.TogglePause);
            if(app.IsQuietPaused)Label(screens,"ВРЕМЯ ОСТАНОВЛЕНО · СКМ — ПРОДОЛЖИТЬ","quiet-pause");
            var dock = new VisualElement { name = "room-dock" }; screens.Add(dock);
            Button(dock, "Карта", () => app.CurrentRoom.Focus("map"));
            Button(dock, "Камера", () => app.CurrentRoom.Focus("camera"));
            Button(dock, "Радио", () => app.CurrentRoom.Focus("radio"));
            Button(dock, "Досье", () => app.CurrentRoom.Focus("journal"));
            Button(dock, "К пульту", () => app.CurrentRoom.ReturnToDesk());
            Label(dock, "ПКМ: обзор  ·  СКМ: тихая пауза", "dock-hint");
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
            var panel=Modal("Смена приостановлена", "События и перемещения остановлены. Можно спокойно перевести дух.");
            Button(panel,"ПРОДОЛЖИТЬ СМЕНУ  →",app.TogglePause,true);
            var row=new VisualElement();row.AddToClassList("action-grid");panel.Add(row);
            Button(row,"Настройки",app.ShowSettings);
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
            var panel=Modal("Настройки", "Подстройте станцию под себя.");
            Label(panel,"01  /  ЗВУК","section-caption");
            SettingSlider(panel,"Громкость","Звуки комнаты, интерфейса и радиоприёмника",0,1,app.Preferences.Volume,app.Preferences.SetVolume,true);
            Divider(panel);Label(panel,"02  /  УПРАВЛЕНИЕ И КАМЕРА","section-caption");
            SettingSlider(panel,"Чувствительность обзора","Поворот камеры при удержании правой кнопки мыши",.2f,2,app.Preferences.Sensitivity,app.Preferences.SetSensitivity,false);
            var motion=new Toggle{text="Уменьшить движение камеры",value=app.Preferences.ReducedMotion};panel.Add(motion);
            motion.RegisterValueChangedCallback(e=>app.Preferences.SetReducedMotion(e.newValue));
            Divider(panel);Label(panel,"03  /  ЭКРАН","section-caption");
            var fullscreen=new Toggle{text="Полноэкранный режим",value=app.Preferences.Fullscreen};panel.Add(fullscreen);
            fullscreen.RegisterValueChangedCallback(e=>app.Preferences.SetFullscreen(e.newValue));
            Label(panel,"Изменения сохраняются автоматически","setting-help");
            Button(panel,"ГОТОВО  →",app.CloseSettings,true);
        }
        public void ShowDiscoveries()
        {
            bool found=app.Discoveries.ConsultantFound;
            var panel=Modal("Достижения", "Маленькие открытия, оставшиеся после смены.");
            Label(panel,(found?"01":"00")+" / 01   ДОСТИЖЕНИЙ","collection-progress");
            var card=new VisualElement();card.AddToClassList("discovery-card");panel.Add(card);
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
            Divider(panel);Button(panel,"НАЗАД  →",app.CloseDiscoveries,true);
        }
        private void HideToast(){if(toast!=null)toast.style.display=DisplayStyle.None;}
        public void ShowDiscoveryToast()
        {
            if(app.Stage!=AppStage.Title)return;
            app.Sound.PlayConfirm();toast.Clear();toastStarted=Time.unscaledTime;toast.style.display=DisplayStyle.Flex;
            var badge=new VisualElement();badge.AddToClassList("toast-badge");badge.pickingMode=PickingMode.Ignore;toast.Add(badge);Label(badge,"✦","toast-star");
            var copy=new VisualElement {pickingMode=PickingMode.Ignore};copy.AddToClassList("toast-copy");toast.Add(copy);
            Label(copy,"ДОСТИЖЕНИЕ ОТКРЫТО","toast-eyebrow");Label(copy,"Особый консультант","toast-title");Label(copy,"Сохранено в списке достижений","toast-description");
        }
        private Vector2 PanelPoint(Vector2 screenPosition)
        {
            return RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(screenPosition.x,Screen.height-screenPosition.y));
        }
        private Button ButtonAt(Vector2 point)
        {
            foreach(var pair in commands)
                if(pair.Key.panel!=null && pair.Key.enabledInHierarchy && pair.Key.resolvedStyle.display!=DisplayStyle.None && pair.Key.worldBound.Contains(point))return pair.Key;
            return null;
        }
        /// <summary>The same pixel-coordinate route is used by the real mouse and regression checks.</summary>
        public void ProcessPointer(Vector2 screenPosition,bool down,bool up)
        {
            if(root?.panel==null)return;
            var button=ButtonAt(PanelPoint(screenPosition));
            if(down)
            {
                pressedButton=button;
                if(button!=null){InputConsumedThisFrame=true;button.AddToClassList("is-pressed");}
            }
            if(up)
            {
                var pressed=pressedButton;pressedButton=null;
                if(pressed!=null)
                {
                    pressed.RemoveFromClassList("is-pressed");InputConsumedThisFrame=true;
                    if(pressed==button && commands.TryGetValue(pressed,out var action)){app.Sound.PlayClick();action();}
                }
            }
        }

        public void SetTooltip(string title, string action)
        {
            if (tooltip == null) return;
            tooltip.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            tooltipTitle.text = title ?? ""; tooltipAction.text = action ?? "";
        }

        public bool IsPointerOverControl(Vector2 screenPosition)
        {
            if (root?.panel == null) return false;
            var point = PanelPoint(screenPosition);
            if(ButtonAt(point)!=null)return true;
            var picked = root.panel.Pick(point);
            while (picked != null)
            {
                if (picked is Button || picked is Slider || picked is Toggle || picked.name == "modal-veil") return true;
                picked = picked.parent;
            }
            return false;
        }

        private void UpdateViewport()
        {
            if(runtimePanel==null || (viewportWidth==Screen.width&&viewportHeight==Screen.height))return;
            viewportWidth=Screen.width;viewportHeight=Screen.height;
            runtimePanel.referenceResolution=(float)Screen.width/Screen.height<1.4f?new Vector2Int(1280,1080):new Vector2Int(1920,1080);
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused && pressedButton!=null){pressedButton.RemoveFromClassList("is-pressed");pressedButton=null;}
        }

        private void Update()
        {
            UpdateViewport();
            InputConsumedThisFrame=false;
            ProcessPointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            if(Input.GetMouseButtonDown(2))app.ToggleQuietPause();
            if(toast!=null && toast.style.display.value!=DisplayStyle.None)
            {
                float elapsed=Time.unscaledTime-toastStarted;
                toast.style.opacity=Mathf.Min(Mathf.Clamp01(elapsed/.35f),Mathf.Clamp01((6-elapsed)/.65f));
                toast.style.right=35+Mathf.Pow(1-Mathf.Clamp01(elapsed/.4f),3)*45;
                if(elapsed>=6)toast.style.display=DisplayStyle.None;
            }
            if (splashMark != null)
            {
                float t = Time.unscaledTime - splashStarted;
                splashWord.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.5f));
                splashMark.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .45f) * 1.4f));
                splashCaption.style.opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 1.05f) * 1.5f));
            }
            if (arrivalLabel != null && app.CurrentRoom != null && app.CurrentRoom.Powered) arrivalLabel.text = "Системы готовы";
        }
    }
}

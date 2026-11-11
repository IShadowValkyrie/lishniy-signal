using System;
using Signal.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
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

        public void Initialize(StationDirector director)
        {
            app = director;
            var template = Resources.Load<PanelSettings>("UI/StationPanel");
            var settings = template != null ? Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Signal Runtime Panel";
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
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
            fade = new VisualElement { name = "fade", pickingMode = PickingMode.Ignore }; root.Add(fade); SetFade(1);
        }

        public void SetFade(float value) { Fade = Mathf.Clamp01(value); if (fade != null) fade.style.opacity = Fade; }
        private void Clear() { screens.Clear(); splashMark = null; splashWord = null; splashCaption = null; arrivalLabel = null; SetTooltip(null, null); }
        public void HideScreens() { Clear(); }

        private Label Label(VisualElement parent, string text, string className)
        {
            var label = new Label(text); label.AddToClassList(className); label.pickingMode = PickingMode.Ignore; parent.Add(label); return label;
        }

        private Button Button(VisualElement parent, string text, Action clicked, bool primary = false)
        {
            var button = new Button(() => { app.Sound.PlayClick(); clicked(); }) { text = text };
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
            Clear();
            var header = new VisualElement { name = "room-header", pickingMode = PickingMode.Ignore }; screens.Add(header);
            Label(header, "СТАНЦИЯ / ДИСПЕТЧЕРСКАЯ", "room-location");
            var roomActions=new VisualElement();roomActions.style.flexDirection=FlexDirection.Row;header.Add(roomActions);
            Button(roomActions,"В меню",app.ReturnToTitle);
            Button(roomActions, "Ⅱ   Пауза", app.TogglePause);
            var dock = new VisualElement { name = "room-dock" }; screens.Add(dock);
            Button(dock, "Карта", () => app.CurrentRoom.Focus("map"));
            Button(dock, "Камера", () => app.CurrentRoom.Focus("camera"));
            Button(dock, "Радио", () => app.CurrentRoom.Focus("radio"));
            Button(dock, "Досье", () => app.CurrentRoom.Focus("journal"));
            Button(dock, "К пульту", () => app.CurrentRoom.ReturnToDesk());
            Label(dock, "Обзор: удерживайте правую кнопку мыши", "dock-hint");
        }

        private VisualElement Modal(string title, string description)
        {
            Clear();
            var veil = new VisualElement { name = "modal-veil" }; screens.Add(veil);
            var panel = new VisualElement { name = "modal" }; veil.Add(panel);
            Label(panel, app.Settings.gameTitle, "eyebrow");
            Label(panel, title, "modal-title");
            if (!string.IsNullOrEmpty(description)) Label(panel, description, "modal-description");
            return panel;
        }

        public void ShowPause()
        {
            var panel = Modal("Пауза", "Время остановлено. Продолжите, когда будете готовы.");
            Button(panel, "ПРОДОЛЖИТЬ", app.TogglePause, true);
            Button(panel, "Настройки", app.ShowSettings);
            Button(panel, "В ГЛАВНОЕ МЕНЮ", app.ReturnToTitle, true);
            Button(panel, "Выйти из игры", app.Quit);
        }

        public void ShowSettings()
        {
            var panel = Modal("Настройки", "Параметры сохраняются на этом устройстве.");
            Label(panel, "Громкость", "setting-label");
            var volume = new Slider(0, 1) { value = app.Preferences.Volume }; panel.Add(volume);
            volume.RegisterValueChangedCallback(e => app.Preferences.SetVolume(e.newValue));
            Label(panel, "Чувствительность обзора", "setting-label");
            var sensitivity = new Slider(.2f, 2f) { value = app.Preferences.Sensitivity }; panel.Add(sensitivity);
            sensitivity.RegisterValueChangedCallback(e => app.Preferences.SetSensitivity(e.newValue));
            var motion = new Toggle("Уменьшить движение камеры") { value = app.Preferences.ReducedMotion }; panel.Add(motion);
            motion.RegisterValueChangedCallback(e => app.Preferences.SetReducedMotion(e.newValue));
            var fullscreen = new Toggle("Полноэкранный режим") { value = app.Preferences.Fullscreen }; panel.Add(fullscreen);
            fullscreen.RegisterValueChangedCallback(e => app.Preferences.SetFullscreen(e.newValue));
            Button(panel, "Готово", app.CloseSettings, true);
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
            var point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            var picked = root.panel.Pick(point);
            while (picked != null)
            {
                if (picked is Button || picked is Slider || picked is Toggle || picked.name == "modal-veil") return true;
                picked = picked.parent;
            }
            return false;
        }

        private void Update()
        {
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

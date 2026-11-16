using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    /// <summary>Owns complete mouse gestures so HUD commands cannot also activate world objects.</summary>
    public sealed class StationPointerRouter
    {
        private readonly VisualElement root;
        private readonly Action playClick;
        private readonly Dictionary<Button, Action> commands = new Dictionary<Button, Action>();
        private Button pressedButton;
        private VisualElement dialogueRegion, subtitleRegion;
        private bool regionsCached;

        public StationPointerRouter(VisualElement root, Action playClick)
        {
            this.root = root; this.playClick = playClick;
        }
        public void Register(Button button, Action command) { commands.Add(button, command); }
        public void Unregister(Button button)
        {
            if(pressedButton==button)Cancel();
            commands.Remove(button);
        }
        public void Clear() { Cancel(); commands.Clear();dialogueRegion=null;subtitleRegion=null;regionsCached=false; }
        public void Cancel()
        {
            pressedButton?.RemoveFromClassList("is-pressed"); pressedButton = null;
        }
        private Vector2 PanelPoint(Vector2 position)
        {
            return RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(position.x, Screen.height - position.y));
        }
        private static bool VisibleAt(VisualElement element,Vector2 point)
        {
            for(var node=element;node!=null;node=node.parent)
            {
                if(node.resolvedStyle.display==DisplayStyle.None||node.resolvedStyle.visibility==Visibility.Hidden)return false;
                if(node is ScrollView scroll&&!scroll.contentViewport.worldBound.Contains(point))return false;
            }
            return true;
        }
        private Button ButtonAt(Vector2 point)
        {
            foreach (var pair in commands)
                if (pair.Key.panel != null && pair.Key.enabledInHierarchy && pair.Key.resolvedStyle.display != DisplayStyle.None && pair.Key.worldBound.Contains(point)&&VisibleAt(pair.Key,point)) return pair.Key;
            return null;
        }
        public bool Process(Vector2 position, bool down, bool up)
        {
            // Commands only depend on press/release. Hover and scroll have their own routes.
            if ((!down && !up) || root.panel == null) return false;
            bool consumed = false;
            var button = ButtonAt(PanelPoint(position));
            if (down)
            {
                Cancel(); pressedButton = button;
                if (button != null) { consumed = true; button.AddToClassList("is-pressed"); }
            }
            if (up)
            {
                var pressed = pressedButton; Cancel();
                if (pressed != null)
                {
                    consumed = true;
                    if (pressed == button && commands.TryGetValue(pressed, out var action)) { playClick(); action(); }
                }
            }
            return consumed;
        }
        public bool IsOverControl(Vector2 position)
        {
            if (root.panel == null) return false;
            var point = PanelPoint(position);
            if (ButtonAt(point) != null) return true;
            if(!regionsCached)
            {
                dialogueRegion=root.Q("radio-dialogue");subtitleRegion=root.Q("intro-subtitle");regionsCached=true;
            }
            if(dialogueRegion!=null&&dialogueRegion.resolvedStyle.display!=DisplayStyle.None&&dialogueRegion.worldBound.Contains(point))return true;
            if(subtitleRegion!=null && subtitleRegion.resolvedStyle.display!=DisplayStyle.None && subtitleRegion.worldBound.Contains(point))return true;
            var picked = root.panel.Pick(point);
            while (picked != null)
            {
                if (picked is Button || picked is Slider || picked is Toggle || picked.name == "modal-veil" || picked.name == "comms-veil") return true;
                picked = picked.parent;
            }
            return false;
        }
    }
}

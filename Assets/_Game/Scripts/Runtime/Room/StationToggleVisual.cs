using UnityEngine;

namespace Signal.Room
{
    public sealed class StationToggleVisual : MonoBehaviour
    {
        public RoomAction action;
        public Transform lever;
        public Renderer indicator;
        private MaterialPropertyBlock properties;
        private bool? lastState;
        public void Show(bool enabled)
        {
            if (lastState == enabled) return;
            lastState = enabled;
            if (lever != null) lever.localRotation = Quaternion.Euler(enabled ? -12f : 12f, 0, 0);
            if (indicator == null) return;
            if (properties == null) properties = new MaterialPropertyBlock();
            var color = enabled ? new Color(.28f,.82f,.58f) : new Color(.07f,.08f,.075f);
            properties.SetColor("_Color",color);properties.SetColor("_EmissionColor",enabled ? color*1.5f : Color.black);
            indicator.SetPropertyBlock(properties);
        }
    }
}

using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Event-driven binding for authored text and changing instrument captions; no per-frame work.</summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedWorldLabel : MonoBehaviour
    {
        private TextMesh label;
        private string source;
        private float characterSize;
        public static void Set(TextMesh label,string source)
        {
            if(label==null)return;
            var binding=label.GetComponent<LocalizedWorldLabel>();
            if(binding==null)binding=label.gameObject.AddComponent<LocalizedWorldLabel>();
            binding.label=label;binding.source=source;
            if(binding.characterSize==0)binding.characterSize=label.characterSize;
            binding.Refresh();
        }
        private void OnEnable(){Localization.Changed+=Refresh;}
        private void OnDisable(){Localization.Changed-=Refresh;}
        private void Refresh()
        {
            if(label==null||source==null)return;
            label.text=Localization.Text(source);
            // Preserve the authored footprint of notes and small instrument engravings.
            int before=LongestLine(source),after=LongestLine(label.text);
            label.characterSize=characterSize*Mathf.Min(1,(float)Mathf.Max(before,8)/Mathf.Max(after,1));
        }
        private static int LongestLine(string value)
        {
            int longest=0;foreach(var line in value.Split('\n'))longest=Mathf.Max(longest,line.Length);return longest;
        }
    }
}

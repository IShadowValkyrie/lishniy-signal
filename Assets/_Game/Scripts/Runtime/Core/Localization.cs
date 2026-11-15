using System;
using System.Collections.Generic;
using UnityEngine;

namespace Signal.Core
{
    public enum GameLanguage { Russian, English }

    /// <summary>Presentation-only translation. Narrative identity keys and stored transmissions stay unchanged.</summary>
    public static class Localization
    {
        [Serializable] private sealed class Entry { public string source="",english=""; }
        [Serializable] private sealed class Catalogue { public Entry[] entries=new Entry[0]; }
        private static Dictionary<string,string> english;
        public static GameLanguage Language { get; private set; }
        public static event Action Changed;
        public static void SetLanguage(GameLanguage value)
        {
            value=value==GameLanguage.English?GameLanguage.English:GameLanguage.Russian;
            if(Language==value)return;
            Language=value;Changed?.Invoke();
        }
        public static string Text(string source)
        {
            if(string.IsNullOrEmpty(source)||Language==GameLanguage.Russian)return source;
            if(english==null)
            {
                english=new Dictionary<string,string>(StringComparer.Ordinal);
                var asset=Resources.Load<TextAsset>("Localization/English");
                if(asset!=null)foreach(var entry in JsonUtility.FromJson<Catalogue>(asset.text).entries)english.Add(entry.source,entry.english);
            }
            return english.TryGetValue(source,out var value)?value:source;
        }
        public static string Narrative(string template,string[] tokens)
        {
            string value=Text(template);
            if(tokens!=null)for(int i=0;i+1<tokens.Length;i+=2)value=value.Replace("{"+tokens[i]+"}",Text(tokens[i+1]));
            return value;
        }
        public static string TransmissionSource(string source)
        {
            int split=source.IndexOf(" · ",StringComparison.Ordinal);
            return split<0?Text(source):source.Substring(0,split+3)+Text(source.Substring(split+3));
        }
    }
}

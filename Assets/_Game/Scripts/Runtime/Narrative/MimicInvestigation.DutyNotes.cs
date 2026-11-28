using System;
using System.Collections.Generic;
using Signal.Communications;
using Signal.Core;
using UnityEngine;

namespace Signal.Narrative
{
    public sealed partial class MimicInvestigation
    {
        [Serializable]
        private sealed class NoteDefinition
        {
            public string line = "";
            public string text = "";
        }

        [Serializable]
        private sealed class NoteCatalogue
        {
            public NoteDefinition[] mimic = Array.Empty<NoteDefinition>();
            public NoteDefinition[] beresta = Array.Empty<NoteDefinition>();
        }

        private static NoteCatalogue noteCatalogue;
        private Dictionary<string, string> notesByTemplate;

        // The saved transcript contains the original template even for lines with substituted call signs.
        public string DutyNoteFor(TransmissionEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Template)) return null;
            if (notesByTemplate == null)
            {
                noteCatalogue ??= JsonUtility.FromJson<NoteCatalogue>(StoryAsset.Read("Settings/DutyNotes"));
                notesByTemplate = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var note in HasBeresta ? noteCatalogue.beresta : noteCatalogue.mimic)
                    if (ActiveLines.TryGetValue(note.line, out var line)) notesByTemplate.Add(line.text, note.text);
            }
            return notesByTemplate.TryGetValue(entry.Template, out string text)
                ? Localization.Narrative(text, entry.Tokens) : null;
        }
    }
}

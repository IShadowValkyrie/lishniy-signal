using System;
using System.IO;
using Signal.Core;
using UnityEditor;
using UnityEngine;

namespace Signal.Editor
{
    internal static class ReleaseStoryAssets
    {
        private const string Root = "Assets/_Game/Resources/";
        private const string Backup = "Library/ReleaseStoryAssetBackup";
        private static readonly string[] Files =
        {
            "Settings/IntroScript.json",
            "Settings/MimicScript.json",
            "Settings/BerestaScript.json",
            "Settings/ExpeditionDossiers.json",
            "Settings/DutyNotes.json",
            "Settings/SecretNotebook.json",
            "Settings/SecretNotebookEnglish.json",
            "Localization/English.json",
        };

        public static void WithPackedAssets(Action build)
        {
            if (Directory.Exists(Backup))
                throw new InvalidOperationException("A previous release left the original story JSON in " + Backup + ". Restore the files before building.");
            try
            {
                foreach (string file in Files)
                {
                    string path = Root + file;
                    var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if (source == null) throw new FileNotFoundException("Story asset missing", path);
                    string packed = StoryAsset.Pack(source.text);
                    string backup = Path.Combine(Backup, file);
                    Directory.CreateDirectory(Path.GetDirectoryName(backup));
                    File.Copy(path, backup);
                    File.WriteAllText(path, packed);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                }
                build();
            }
            finally
            {
                if (Directory.Exists(Backup))
                {
                    foreach (string file in Files)
                    {
                        string backup = Path.Combine(Backup, file);
                        if (!File.Exists(backup)) continue;
                        string path = Root + file;
                        File.Copy(backup, path, true);
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    }
                    Directory.Delete(Backup, true);
                }
            }
        }
    }
}

using System;
using Signal.Room;
using UnityEditor;
using UnityEngine;

namespace Signal.Editor
{
    /// <summary>Updates baked terrain displays, keeping room edits and asset references intact.</summary>
    public static class TerrainArtTools
    {
        [MenuItem("Лишний сигнал/Обновить текстуру карты")]
        public static void RefreshMapTexture()
        {
            AssetDatabase.ImportAsset("Assets/_Game/Resources/"+MonitorTextureFactory.ArtistMapResource+".png",
                ImportAssetOptions.ForceUpdate);
        }

        [MenuItem("Лишний сигнал/Обновить текстуры карты и камеры")]
        public static void RefreshTerrainDisplays()
        {
            RefreshMapTexture();
            RefreshDisplay(1, "GateCamera", "068_CRT_display_1");
        }

        private static void RefreshDisplay(int variant, string source, string asset)
        {
            string path = "Assets/_Game/Art/Generated/" + asset + ".asset";
            AssetDatabase.ImportAsset("Assets/_Game/Resources/Art/" + source + ".png", ImportAssetOptions.ForceUpdate);
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing == null) throw new InvalidOperationException("Authored monitor texture is missing: " + path);
            var updated = MonitorTextureFactory.Create(variant);
            try
            {
                EditorUtility.CopySerialized(updated, existing);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(updated); }
            Debug.Log("SIGNAL: " + source + " display refreshed; room scenes and texture GUID preserved.");
        }
    }
}

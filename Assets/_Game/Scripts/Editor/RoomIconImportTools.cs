using UnityEditor;
using UnityEngine;

namespace Signal.Editor
{
    public static class RoomIconImportTools
    {
        public static void Configure()
        {
            AssetDatabase.Refresh();
            foreach(string name in new[]{"Map","Camera","Radio","Dossier","Overview"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/_Game/Resources/UI/RoomIcons/"+name+".png");
                importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;importer.isReadable=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
                importer.maxTextureSize=256;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Debug.Log("SIGNAL: five room icons imported, alpha preserved, max 256 pixels, no mipmaps");
        }
    }
}

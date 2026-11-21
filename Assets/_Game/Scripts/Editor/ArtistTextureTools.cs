using System;
using Signal.Room;
using UnityEditor;
using UnityEngine;

namespace Signal.Editor
{
    /// <summary>Apply supplied artwork to existing materials without rebuilding the authored room.</summary>
    public static class ArtistTextureTools
    {
        public static void Apply()
        {
            Import("covrik",2048);Import("background_1",4096);Import("background_2",4096);
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Generated/146_Worn_desk_leather.mat");
            var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Generated/154_Painted_mountain_night.mat");
            if(mat==null||sky==null)throw new InvalidOperationException("Authored artwork materials missing");
            mat.shader=Shader.Find("Standard");mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Resources/Textures/covrik.png");
            mat.mainTextureScale=Vector2.one;mat.mainTextureOffset=Vector2.zero;mat.color=Color.white;
            mat.SetFloat("_Glossiness",0);mat.SetFloat("_Metallic",0);
            mat.SetFloat("_SpecularHighlights",0);mat.SetFloat("_GlossyReflections",0);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Generated/147_Beveled_box.asset");
            if(mesh==null)throw new InvalidOperationException("Writing mat geometry missing");
            BeveledBox.ProjectTopUvs(mesh);EditorUtility.SetDirty(mesh);
            if(!StationNightSky.ApplyArtistPanorama(sky,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Resources/Textures/background_2.png"),AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Resources/Textures/background_1.png")))throw new InvalidOperationException("Artist panorama missing");
            EditorUtility.SetDirty(mat);EditorUtility.SetDirty(sky);AssetDatabase.SaveAssets();
            Debug.Log("SIGNAL ARTIST TEXTURES: original covrik/background_2/background_1 bound to authored materials; no scene rebuild; painted moon has no duplicate overlay.");
        }
        private static void Import(string name,int maxSize)
        {
            string path="Assets/_Game/Resources/Textures/"+name+".png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Missing artist texture "+path);
            importer.textureType=TextureImporterType.Default;importer.textureShape=TextureImporterShape.Texture2D;importer.sRGBTexture=true;
            importer.mipmapEnabled=true;importer.isReadable=false;importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.alphaSource=TextureImporterAlphaSource.None;
            importer.maxTextureSize=maxSize;importer.npotScale=TextureImporterNPOTScale.ToLarger;
            var desktop=importer.GetPlatformTextureSettings("Standalone");desktop.name="Standalone";
            desktop.overridden=true;desktop.maxTextureSize=maxSize;desktop.format=TextureImporterFormat.BC7;
            desktop.textureCompression=TextureImporterCompression.CompressedHQ;desktop.compressionQuality=100;
            importer.SetPlatformTextureSettings(desktop);importer.SaveAndReimport();
        }
        public static void ApplyAndBuildLinux(){Apply();ProjectTools.BuildLinuxRelease();}
    }
}

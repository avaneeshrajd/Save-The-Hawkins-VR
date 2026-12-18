using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Chapter 1 model import. The owner's source models live in SourceAssets/Chapter1 (outside Assets, so they
/// never ship); Blender reduced each to a Quest budget and exported it to Assets/VecnaCurse/Models/Chapter1.
/// This sets the import options: textures extracted and capped at 1024 px, rigs as Generic, clips looped
/// where they are locomotion, and no cameras or lights.
/// </summary>
public static class VecnaCurseChapter1Models
{
    public const string Folder = "Assets/VecnaCurse/Models/Chapter1";
    static readonly string[] Rigged = { "VC_Demogorgon", "VC_Demodog", "VC_Vecna", "VC_Revolver" };
    static readonly string[] LoopWords = { "idle", "run", "walk", "search" };

    [MenuItem("Save The Hawkins/Vecna Curse/Import Chapter 1 Models")]
    public static void Import()
    {
        string texFolder = Folder + "/Textures";
        if (!AssetDatabase.IsValidFolder(texFolder)) AssetDatabase.CreateFolder(Folder, "Textures");
        foreach (string path in Directory.GetFiles(Folder, "*.fbx"))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string name = Path.GetFileNameWithoutExtension(path);
            bool rigged = Rigged.Contains(name);
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            mi.importAnimation = rigged;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.SaveAndReimport();
            // Each model gets its own texture folder: several sources use the same names (Image_0, Image_2...).
            string own = texFolder + "/" + name;
            if (!AssetDatabase.IsValidFolder(own)) AssetDatabase.CreateFolder(texFolder, name);
            mi.ExtractTextures(own);
            if (rigged)
            {
                ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.name = c.name.Split('|').Last();
                    c.loopTime = LoopWords.Any(w => c.name.ToLowerInvariant().Contains(w));
                }
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
            }
        }
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texFolder }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (ti.maxTextureSize == 1024) continue;
            ti.maxTextureSize = 1024;
            if (ti.assetPath.ToLowerInvariant().Contains("normal") || ti.assetPath.Contains("_N.") || ti.assetPath.Contains("_NM."))
                ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        // Re-import so the models pick up the extracted textures.
        foreach (string path in Directory.GetFiles(Folder, "*.fbx")) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        Debug.Log("[VecnaCurse] Chapter 1 models imported.");
    }
}

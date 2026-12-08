#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// WebGL 텍스처 Max Size / 압축 일괄 적용.
/// - 전체: 기본 512, UI Bg_/Logo 1024
/// - VFX(04_VFX): Max 256 + mipmap off
/// </summary>
public static class WebGLTextureOptimizer
{
    const string Platform = "WebGL";
    const int DefaultMaxSize = 512;
    const int UiLargeMaxSize = 1024;
    const int VfxMaxSize = 256;
    const string VfxFolder = "Assets/00_Project/04_VFX";

    [MenuItem("Tools/WebGL/Optimize All Textures (Max 512, BG/Logo 1024)", false, 1)]
    public static void OptimizeAllTextures()
    {
        Run(
            label: "All",
            pathFilter: null,
            maxSizeForPath: path => IsUiLargeBackgroundOrLogo(path) ? UiLargeMaxSize : DefaultMaxSize,
            disableMipmaps: false);
    }

    [MenuItem("Tools/WebGL/Optimize VFX Textures (Max 256, No Mipmaps)", false, 2)]
    public static void OptimizeVfxTextures()
    {
        Run(
            label: "VFX",
            pathFilter: path => IsUnderVfxFolder(path),
            maxSizeForPath: _ => VfxMaxSize,
            disableMipmaps: true);
    }

    static void Run(
        string label,
        System.Func<string, bool> pathFilter,
        System.Func<string, int> maxSizeForPath,
        bool disableMipmaps)
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D");
        int changed = 0;
        int skipped = 0;
        var toReimport = new List<string>(512);

        try
        {
            AssetDatabase.StartAssetEditing();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (ShouldSkipPath(path))
                {
                    skipped++;
                    continue;
                }

                if (pathFilter != null && !pathFilter(path))
                {
                    skipped++;
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || ShouldSkipImporter(importer))
                {
                    skipped++;
                    continue;
                }

                int maxSize = maxSizeForPath(path);
                var settings = importer.GetPlatformTextureSettings(Platform);

                bool needsUpdate =
                    !settings.overridden ||
                    settings.maxTextureSize != maxSize ||
                    settings.format != TextureImporterFormat.Automatic;

                if (disableMipmaps && importer.mipmapEnabled)
                    needsUpdate = true;

                if (!needsUpdate)
                {
                    skipped++;
                    continue;
                }

                settings.overridden = true;
                settings.maxTextureSize = maxSize;
                settings.format = TextureImporterFormat.Automatic;
                importer.SetPlatformTextureSettings(settings);

                if (disableMipmaps)
                    importer.mipmapEnabled = false;

                EditorUtility.SetDirty(importer);
                changed++;
                toReimport.Add(path);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        for (int i = 0; i < toReimport.Count; i++)
            AssetDatabase.ImportAsset(toReimport[i], ImportAssetOptions.ForceUpdate);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[WebGLTextureOptimizer:{label}] changed={changed}, skipped={skipped}, total={guids.Length}");
        for (int i = 0; i < toReimport.Count && i < 30; i++)
            Debug.Log($"  {toReimport[i]} → max {maxSizeForPath(toReimport[i])}" +
                      (disableMipmaps ? ", mipmap off" : string.Empty));
        if (toReimport.Count > 30)
            Debug.Log($"  ... and {toReimport.Count - 30} more");
    }

    static bool IsUnderVfxFolder(string path)
    {
        string n = path.Replace('\\', '/');
        return n.StartsWith(VfxFolder + "/") || n == VfxFolder;
    }

    static bool ShouldSkipPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return true;

        if (path.StartsWith("Packages/"))
            return true;
        if (path.Contains("/TextMesh Pro/") || path.Contains("\\TextMesh Pro\\"))
            return true;
        if (path.Contains("/Editor/") || path.Contains("\\Editor\\"))
            return true;

        return false;
    }

    static bool ShouldSkipImporter(TextureImporter importer)
    {
        switch (importer.textureType)
        {
            case TextureImporterType.NormalMap:
            case TextureImporterType.Lightmap:
            case TextureImporterType.Cookie:
            case TextureImporterType.SingleChannel:
                return true;
            default:
                return false;
        }
    }

    static bool IsUiLargeBackgroundOrLogo(string path)
    {
        string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrEmpty(fileName))
            return false;

        if (fileName.StartsWith("Bg_", System.StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith("BG_", System.StringComparison.OrdinalIgnoreCase))
            return true;

        if (fileName.IndexOf("Logo", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        return false;
    }
}
#endif

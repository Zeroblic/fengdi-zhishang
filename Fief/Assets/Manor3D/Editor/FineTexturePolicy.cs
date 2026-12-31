using UnityEditor;

// Keep the original 8K masters. Four thousand pixels per facade in the game
// already oversamples our closest view. No global texture limit changes.
sealed class FineTexturePolicy : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Manor3D/Art/Fine/", System.StringComparison.Ordinal)) return;
        var importer=(TextureImporter)assetImporter;
        importer.mipmapEnabled=true;
        importer.sRGBTexture=true;
        importer.wrapMode=assetPath.EndsWith("/Granite.jpg",System.StringComparison.Ordinal)
            ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
        importer.filterMode=UnityEngine.FilterMode.Trilinear;
        importer.maxTextureSize=4096;
        var win=importer.GetPlatformTextureSettings("Standalone");
        win.overridden=true;
        win.maxTextureSize=4096;
        win.format=TextureImporterFormat.BC7;
        win.compressionQuality=65;
        importer.SetPlatformTextureSettings(win);
    }
}

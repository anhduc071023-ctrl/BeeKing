using System;
using UnityEditor;
public sealed class MacroNormalImporter : AssetPostprocessor
{
    public override int GetPostprocessOrder() { return 100; }
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/FlowerKingdom/Textures/", StringComparison.Ordinal) ||
            !assetPath.EndsWith("_Normal.png", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.NormalMap;
        importer.sRGBTexture = false;
    }
}

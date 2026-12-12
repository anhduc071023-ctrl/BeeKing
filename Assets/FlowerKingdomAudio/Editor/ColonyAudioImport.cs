using System;
using UnityEditor;

public sealed class ColonyAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        const string root = "Assets/FlowerKingdomAudio/Resources/ColonyAudio/";
        if (!assetPath.StartsWith(root, StringComparison.Ordinal)) return;
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        bool music = assetPath.Contains("/Music/");
        bool bed = assetPath.Contains("/Ambience/");
        settings.loadType = music ? UnityEngine.AudioClipLoadType.Streaming :
            bed ? UnityEngine.AudioClipLoadType.CompressedInMemory : UnityEngine.AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = music || bed ? UnityEngine.AudioCompressionFormat.Vorbis : UnityEngine.AudioCompressionFormat.PCM;
        settings.quality = .65f;
        importer.defaultSampleSettings = settings;
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BeeKing.Editor
{
    /// <summary>
    /// Mobile Android/iOS build-size auditor & compression preset applier
    /// following the unity-build-size & performance-optimization skills.
    /// </summary>
    public static class BeeKingMobileOptimizer
    {
        [MenuItem("BeeKing/Mobile/Audit Asset & Build Size")]
        public static void AuditBuildSize()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== BEEKING MOBILE BUILD SIZE AUDIT ===");

            string assetsRoot = Application.dataPath;
            foreach (var dir in Directory.GetDirectories(assetsRoot))
            {
                long bytes = Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                    .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    .Sum(f => new FileInfo(f).Length);
                double mb = bytes / (1024.0 * 1024.0);
                if (mb >= 0.5)
                    sb.AppendLine($"  Folder [{Path.GetFileName(dir)}]: {mb:F2} MB");
            }

            // Audit Resources/ directories (everything in Resources/ ALWAYS ships in APK/AAB!)
            var resDirs = Directory.GetDirectories(assetsRoot, "Resources", SearchOption.AllDirectories);
            long totalRes = 0;
            foreach (var rd in resDirs)
            {
                long bytes = Directory.GetFiles(rd, "*", SearchOption.AllDirectories)
                    .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    .Sum(f => new FileInfo(f).Length);
                totalRes += bytes;
                string rel = rd.Replace(assetsRoot, "Assets");
                sb.AppendLine($"  Resources [{rel}]: {bytes / (1024.0 * 1024.0):F2} MB (always included in build)");
            }
            sb.AppendLine($"  TOTAL Resources/: {totalRes / (1024.0 * 1024.0):F2} MB");

            // Check textures in Assets/BeeKing for Android override
            var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/BeeKing" });
            int noAndroidOverride = 0;
            foreach (var g in texGuids)
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (imp == null) continue;
                var androidSet = imp.GetPlatformTextureSettings("Android");
                if (!androidSet.overridden) noAndroidOverride++;
            }
            sb.AppendLine($"  BeeKing Textures: {texGuids.Length} total ({noAndroidOverride} without Android ASTC override)");
            sb.AppendLine($"  Managed Stripping: {PlayerSettings.GetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android)}");
            Debug.Log(sb.ToString());
        }

        [MenuItem("BeeKing/Mobile/Apply Android Compression Preset (ASTC + Vorbis)")]
        public static void ApplyAndroidCompressionPreset()
        {
            int texUpdated = 0;
            var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/BeeKing" });
            foreach (var g in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isUiIcon = path.Contains("/Icons/") || path.Contains("/UI/") || path.Contains("/Portraits/");
                var settings = imp.GetPlatformTextureSettings("Android");
                settings.name = "Android";
                settings.overridden = true;
                settings.maxTextureSize = isUiIcon ? 512 : 1024;
                settings.format = TextureImporterFormat.ASTC_6x6;
                settings.compressionQuality = 50;
                imp.SetPlatformTextureSettings(settings);
                imp.SaveAndReimport();
                texUpdated++;
            }

            int audioUpdated = 0;
            string[] audioRoots = AssetDatabase.IsValidFolder("Assets/FlowerKingdomAudio")
                ? new[] { "Assets/FlowerKingdomAudio" }
                : Array.Empty<string>();
            if (audioRoots.Length > 0)
            {
                var audGuids = AssetDatabase.FindAssets("t:AudioClip", audioRoots);
                foreach (var g in audGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (imp == null) continue;
                    var sample = imp.GetOverrideSampleSettings("Android");
                    bool isMusic = path.IndexOf("Music", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("Festival", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("Siege", StringComparison.OrdinalIgnoreCase) >= 0;
                    sample.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = isMusic ? 0.55f : 0.70f;
                    imp.SetOverrideSampleSettings("Android", sample);
                    imp.SaveAndReimport();
                    audioUpdated++;
                }
            }

            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            AssetDatabase.SaveAssets();
            Debug.Log($"BeeKing Android Compression Preset applied: {texUpdated} textures (ASTC 6x6) + {audioUpdated} audio clips (Vorbis) + ManagedStripping=Medium.");
        }
    }
}

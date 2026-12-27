using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// How the files of Assets/OUTBREAK/Resources come into the engine. The rules are here and not in each file's settings, so that a picture that is
    /// made anew always comes in the same way. Raise the version when a rule changes; everything is then imported again.
    /// </summary>
    public sealed class Importers : AssetPostprocessor
    {
        const string Root = "Assets/OUTBREAK/Resources/"; public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return; var t = (TextureImporter)assetImporter; string name = Path.GetFileNameWithoutExtension(assetPath), folder = Path.GetFileName(Path.GetDirectoryName(assetPath)); t.GetSourceTextureWidthAndHeight(out int w, out int h);
            if (name == "env_albedo" || name == "env_surface") Rules(t, w / h, true, true, TextureImporterFormat.ASTC_6x6, 8);
            else if (name == "light") Rules(t, w / h, false, false, TextureImporterFormat.ASTC_5x5, 1);
            else if (name.StartsWith("reflect_", StringComparison.Ordinal)) Rules(t, 1, false, false, TextureImporterFormat.ASTC_4x4, 1);
            else if (name == "decals") Rules(t, 1, true, false, TextureImporterFormat.ASTC_5x5, 8);
            else if (name == "puffs") Rules(t, 1, true, false, TextureImporterFormat.ASTC_5x5, 1);
            else if (name == "letters") Rules(t, 1, false, false, TextureImporterFormat.R8, 1);
            else if (folder == "Bodies") Rules(t, 1, true, false, TextureImporterFormat.ASTC_5x5, 4);
        }

        /// <summary>None of these pictures is a photograph in the usual colour space: the shaders work out what the numbers mean, so nothing may be converted. A sheet with more than one cell is one row, which leaves no doubt about the order.</summary>
        public static void Rules(TextureImporter t, int cells, bool mips, bool repeat, TextureImporterFormat headset, int slant)
        {
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureType = headset == TextureImporterFormat.R8 ? TextureImporterType.SingleChannel : TextureImporterType.Default; if (headset == TextureImporterFormat.R8) s.singleChannelComponent = TextureImporterSingleChannelComponent.Red; s.sRGBTexture = false; s.alphaSource = headset == TextureImporterFormat.R8 ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false;
            s.npotScale = TextureImporterNPOTScale.None; s.readable = false; s.mipmapEnabled = mips; s.mipmapFilter = TextureImporterMipFilter.KaiserFilter; s.streamingMipmaps = false; s.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear; s.aniso = slant; s.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; s.textureShape = TextureImporterShape.Texture2D; if (cells > 1) { s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = cells; s.flipbookRows = 1; } t.SetTextureSettings(s);
            bool plain = headset == TextureImporterFormat.R8; t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 16384, format = headset, compressionQuality = 100, resizeAlgorithm = TextureResizeAlgorithm.Mitchell });
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 16384, format = plain ? TextureImporterFormat.R8 : TextureImporterFormat.BC7, compressionQuality = 50 });
            TextureImporterPlatformSettings d = t.GetDefaultPlatformTextureSettings(); d.maxTextureSize = 16384; d.format = TextureImporterFormat.Automatic; d.textureCompression = plain ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.SetPlatformTextureSettings(d);
        }

        static Dictionary<string, string[]> bank;
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root + "Sound/", StringComparison.Ordinal)) return; if (bank == null) { bank = new Dictionary<string, string[]>(); foreach (string l in File.ReadAllLines(Root + "Sound/bank.txt")) { string[] c = l.Split(' '); if (c.Length > 4) bank[c[0]] = c; } }
            var a = (AudioImporter)assetImporter; string[] row = bank.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out string[] r) ? r : null; string kind = row?[1] ?? "thing"; float seconds = row != null ? float.Parse(row[3], CultureInfo.InvariantCulture) : 1; a.forceToMono = row != null && row[4] == "1"; a.ambisonic = false; a.loadInBackground = false;
            // Long sounds are few and stay packed tightly. Short ones are many at once: ADPCM costs a headset next to nothing to unpack.
            bool wide = kind == "music" || kind == "room"; AudioImporterSampleSettings s = a.defaultSampleSettings; s.loadType = seconds < 0.35f ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory; s.compressionFormat = wide ? AudioCompressionFormat.Vorbis : seconds < 0.35f ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM; s.quality = 0.72f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = true; a.defaultSampleSettings = s; a.ClearSampleSettingOverride("Android");
        }
    }
}

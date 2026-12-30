#nullable enable
using System;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>Import settings for the pictures of the exporter, by folder and name. See World/FORMAT.md.</summary>
    public sealed class TextureRules : AssetPostprocessor
    {
        private const string Terrain = Paths.World + "Terrain/", Textures = Paths.Art + "Textures/";

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Terrain, StringComparison.Ordinal)) { Weights(t); return; }
            // The characters have rules of their own beyond the kind of each picture, and may set them after these.
            if (!assetPath.StartsWith(Textures, StringComparison.Ordinal)) return;

            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            t.mipmapEnabled = true;
            t.streamingMipmaps = true;
            t.anisoLevel = 8;
            t.maxTextureSize = 4096;
            t.wrapMode = TextureWrapMode.Repeat;
            if (name.EndsWith("_normal", StringComparison.Ordinal))
            {
                t.textureType = TextureImporterType.NormalMap;
                t.flipGreenChannel = false;
                return;
            }
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = name.EndsWith("_base", StringComparison.Ordinal);
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (name == "noise") { t.textureCompression = TextureImporterCompression.Uncompressed; t.streamingMipmaps = false; }
            if (assetPath.Contains("/Foliage/") && t.sRGBTexture)
            {
                // Leaves would grow thin in the distance without this.
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = 0.4f;
                t.wrapMode = TextureWrapMode.Clamp;
            }
            if (assetPath.Contains("/Decals/")) t.wrapMode = TextureWrapMode.Clamp;
        }

        /// <summary>Ground weights are numbers, not a picture: no compression, no mips, and readable for footsteps.</summary>
        private static void Weights(TextureImporter t)
        {
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = false;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.streamingMipmaps = false;
            t.isReadable = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            TextureImporterPlatformSettings p = t.GetDefaultPlatformTextureSettings();
            bool way = System.IO.Path.GetFileName(t.assetPath).StartsWith("way_", StringComparison.Ordinal);
            if (way) t.isReadable = false;
            p.format = way ? TextureImporterFormat.R8 : TextureImporterFormat.RGBA32;
            p.textureCompression = TextureImporterCompression.Uncompressed;
            t.SetPlatformTextureSettings(p);
        }
    }
}

#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Play
{
    /// <summary>
    /// How recordings are kept. What has to answer a hand is unpacked beforehand and starts at once. What is long and comes
    /// by itself is read from the disk while it plays. Music lies packed in memory: the tiers of a fight have to start on the
    /// same sample, and a stream cannot promise that.
    /// </summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        private enum Way { AtOnce, Packed, Streamed }

        // Raise this when anything here changes, or Unity keeps what it imported before.
        public override uint GetVersion() => 3;

        private static Way WayOf(string name)
        {
            bool Is(string start) => name.StartsWith(start, StringComparison.Ordinal);
            if (Is("amb_") || Is("story_") || name == "narration") return Way.Streamed;
            return Is("music_") || Is("say_") || Is("taunt_") || name == "gate_call" || Is("bell_") || Is("thunder") || IsBorrowed(name) ? Way.Packed : Way.AtOnce;
        }

        /// <summary>Lines of the Borrowed Voice, but not its cries and blows.</summary>
        private static bool IsBorrowed(string name) => name.StartsWith("voice_", StringComparison.Ordinal) && !char.IsDigit(name[name.Length - 1]);

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(PlayPaths.Sounds + "/", StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            Way way = WayOf(name);
            bool isMusic = name.StartsWith("music_", StringComparison.Ordinal);
            // Files with a place in the world are mono already. Unity would also make each as loud as it can while it mixes one
            // down, and the measured levels would be worth nothing.
            importer.forceToMono = false;
            importer.loadInBackground = !isMusic;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = way == Way.Streamed ? AudioClipLoadType.Streaming : way == Way.Packed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = way == Way.AtOnce ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
            s.quality = isMusic ? 0.72f : 0.6f;
            s.preloadAudioData = way != Way.Streamed;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = s;
        }
    }
}

#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Play
{
    /// <summary>How recordings are kept in memory: short ones ready to play, long ones read while they play.</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(PlayPaths.Sounds + "/", StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool music = name.StartsWith("music_", StringComparison.Ordinal), bed = name.StartsWith("amb_", StringComparison.Ordinal), spoken = name.StartsWith("say_", StringComparison.Ordinal) || name.StartsWith("story_", StringComparison.Ordinal) || name == "narration" || name == "gate_call";
            bool isLong = bed || spoken || name.StartsWith("bell_", StringComparison.Ordinal) || name.StartsWith("thunder", StringComparison.Ordinal);
            // A sound with a place in the world comes from one point.
            importer.forceToMono = !music && !bed && name != "narration";
            // Raise GetVersion when anything here changes, or Unity keeps what it imported before.
            importer.loadInBackground = !music;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music || isLong ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = music ? 0.72f : 0.6f;
            s.preloadAudioData = !spoken;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = s;
        }
    }
}

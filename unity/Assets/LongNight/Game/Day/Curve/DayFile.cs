#nullable enable
using System;

namespace LongNight.Day
{
    // World/day.json, made by tools/unity/detail/day.ts. Names of fields are those in the file.

    [Serializable]
    public sealed class DayFile
    {
        public PathEntry sun = new PathEntry(), moon = new PathEntry();
        public SpanEntry windows = new SpanEntry(), lamps = new SpanEntry();
        public MomentEntry[] moments = Array.Empty<MomentEntry>();
    }

    /// <summary>A point in the day: a phase, and how much of it has passed, from 0 to 1.</summary>
    [Serializable]
    public sealed class WhenEntry { public string phase = ""; public float at; }

    [Serializable]
    public sealed class PathEntry { public WhenEntry rise = new WhenEntry(), set = new WhenEntry(); public float[] azimuth = Array.Empty<float>(); public float top, fade; }

    [Serializable]
    public sealed class SpanEntry
    {
        public WhenEntry from = new WhenEntry(), to = new WhenEntry(), outFrom = new WhenEntry(), outTo = new WhenEntry();
        /// <summary>The share that burns through the whole night.</summary>
        public float last;
    }

    [Serializable]
    public sealed class MomentEntry
    {
        public string name = "", phase = "";
        public float at, sunLux, moonLux, skyNits, fogMetres, fogHeight, mist, mistHeight, ev, contrast, saturation, frost, dew, smoke, motes;
        public float[] sunColor = Array.Empty<float>(), moonColor = Array.Empty<float>(), skyTop = Array.Empty<float>(), skyMiddle = Array.Empty<float>(), skyLow = Array.Empty<float>(), fogColor = Array.Empty<float>(), shadowTint = Array.Empty<float>(), lightTint = Array.Empty<float>();
    }
}

#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The people of the world and what they do. <see cref="TownFolk"/> plays it. The tests have another one, which
    /// repeats the townsfolk of the browser version for its recordings.
    /// </summary>
    internal interface ITown
    {
        /// <summary>Who there is, in the order of their numbers.</summary>
        IReadOnlyList<PersonInfo> Residents { get; }
        /// <summary>Lamps, doors, shutters and stalls, or null when there is nothing to tell of them.</summary>
        TownState? State { get; }
        /// <summary>Rises whenever <see cref="State"/> has changed.</summary>
        int Version { get; }

        /// <summary>Gives them their bodies, once.</summary>
        void Begin(IReadOnlyList<Townsperson> people);
        void Step(double dt, double now, long tick, DayClock clock);
        /// <summary>Somebody says something of this length, and does not walk off while they do.</summary>
        void Speak(Townsperson n, int textLength, double now);
        /// <summary>Something that somebody would rather talk about than say their usual line, or null.</summary>
        /// <summary>Their usual lines take turns with other talk, so that none of them is ever skipped.</summary>
        int UsualEvery { get; }
        TownLine? Topic(ServerPlayer p, Townsperson n);
    }

    /// <summary>One line of talk, and the name of its recording, if anybody makes one.</summary>
    public readonly struct TownLine
    {
        public readonly string Text, Voice;
        internal TownLine(string text, string voice) { Text = text; Voice = voice; }
    }
}

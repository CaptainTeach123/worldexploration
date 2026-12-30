#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What comes before a beast: words for the one who notices, sounds from the dark, and signs on the ground.</summary>
    public sealed class Omen
    {
        internal Omen(CreatureKind beast, string sign, string[] words, string[] inscriptions, params SoundCue[] sounds) { Beast = beast; Sign = sign; Words = words; Readings = inscriptions; Sounds = sounds; }

        public CreatureKind Beast { get; }
        /// <summary>What stands or lies in the road.</summary>
        public string Sign { get; }
        /// <summary>One for each omen of a night, in this order.</summary>
        public IReadOnlyList<string> Words { get; }
        /// <summary>What somebody learns who stoops to look at the sign.</summary>
        public IReadOnlyList<string> Readings { get; }
        public IReadOnlyList<SoundCue> Sounds { get; }
    }

    public static class Omens
    {
        private static readonly Omen[] Table =
        {
            new Omen(CreatureKind.Hound, "Tracks",
                new[] { "The crickets have stopped.", "Something keeps pace with you in the trees, and stops when you stop.", "There are tracks here, over your own.", "A smell of wet dog, and of an opened cellar." },
                new[] { "The prints of a dog the size of a calf. They go round the place where you stand, twice.", "Each print is dry at the bottom, although it has rained." },
                Cue("hound_omen_1", "branch", 0.8, 1), Cue("hound_omen_2", "howl", 0.35, 0.9), Cue("hound_omen_3", "growl", 0.6, 0.8)),
            new Omen(CreatureKind.Marrow, "River weed",
                new[] { "The frogs have gone quiet.", "The road is wet here, and it has not rained.", "River weed hangs from a branch, higher than your head.", "Somebody is humming, down by the water." },
                new[] { "A tangle of net and long grey hair, still dripping.", "Bare footprints come up from the bank. They are full of water. None go back." },
                Cue("marrow_omen_1", "rain", 0.5, 0.6), Cue("marrow_omen_2", "voice_closer", 0.25, 0.55), Cue("marrow_omen_3", "groan", 0.3, 1.6)),
            new Omen(CreatureKind.Warden, "A standing stone",
                new[] { "No wind, and the branches move.", "A stone stands in the road. You are sure that it did not, before.", "The trees have come closer to the road here.", "Under your feet something very large turns over." },
                new[] { "Fresh earth on its foot, and moss on only one side. It has walked.", "Someone has scratched into it: “We gave our word.”" },
                Cue("warden_omen_1", "groan", 0.4, 0.7), Cue("warden_omen_2", "branch", 1, 0.5), Cue("warden_omen_3", "stomp", 0.35, 0.8)),
            new Omen(CreatureKind.Voice, "Footprints",
                new[] { "An owl calls, stops, and calls again in the wrong voice.", "Someone behind you says half of your name.", "A lantern burns on the ground with nobody near it.", "The echo of your steps is one step too long." },
                new[] { "The footprints of a man, walking. They end in the middle of the road, where he was lifted off his feet.", "Two people stood here and talked. Only one of them left prints." },
                Cue("voice_omen_1", "voice_lost", 0.4, 0.95), Cue("voice_omen_2", "voice_hello", 0.35, 1.05), Cue("voice_omen_3", "branch", 0.6, 1.1)),
            new Omen(CreatureKind.Saint, "Candles",
                new[] { "Snow falls, and falls upwards.", "Candles stand in the road, and no hand has lit them.", "Far off, a bell rings an hour that does not exist.", "You remember something that you never confessed." },
                new[] { "Seven stubs in a row, still burning. One has your name pressed into the wax.", "The wax has run uphill." },
                Cue("saint_omen_1", "bell", 0.18, 0.7), Cue("saint_omen_2", "groan", 0.25, 1.9), Cue("saint_omen_3", "bell", 0.12, 1.4)),
        };

        public static Omen Of(CreatureKind beast) => Table[(int)beast];

        private static SoundCue Cue(string name, string like, double volume, double pitch) => new SoundCue(name, like, volume, pitch);
    }
}

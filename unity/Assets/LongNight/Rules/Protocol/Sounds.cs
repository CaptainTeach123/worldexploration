#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The names of every sound that the rules ask for, so that whoever makes the sounds can check that none is missing.</summary>
    public static class Sounds
    {
        internal static readonly SoundCue FireOut = new SoundCue("fire_out", "fire", 1, 0.55), Riposte = new SoundCue("riposte", "flesh", 1.3, 0.8),
            Spell = new SoundCue("spell", "bell", 0.3, 1.8), TurnShadow = new SoundCue("turn_shadow", "groan", 0.6, 1.3), TurnLight = new SoundCue("turn_light", "bell", 0.3, 0.8);
        internal static readonly SoundCue HookShot = new SoundCue("hook_shot", "swing", 1.2, 1.3), HookBite = new SoundCue("hook_bite", "parry", 0.9, 0.7), HookMiss = new SoundCue("hook_miss", "parry", 0.4, 1.4);

        /// <summary>Recordings that events name in <see cref="SoundEvent.Sound"/>. Lines of townsfolk are named by <c>say_{voice}_{d or n}{number}</c>, and what they say to a calling at the first meeting by <c>say_{voice}_hail_{calling}</c>.</summary>
        public static readonly IReadOnlyList<string> Shared = new[]
        {
            "bell", "bite", "branch", "fire", "flesh", "gate", "gate_call", "groan", "growl", "howl", "parry", "rain", "shriek", "stomp", "swing",
            "voice_captain", "voice_closer", "voice_hello", "voice_innkeep", "voice_lost", "voice_priest", "voice_sister",
        };

        /// <summary>
        /// Names in <see cref="SoundEvent.Cue"/>: one for the warning and one for the landing of every move, two cries of
        /// every beast, its omens, and a few more. Each has a shared recording to fall back on.
        /// </summary>
        public static readonly IReadOnlyList<string> Own = ListOwn();

        private static List<string> ListOwn()
        {
            var names = new List<string> { FireOut.Name, Riposte.Name, Spell.Name, TurnShadow.Name, TurnLight.Name, HookShot.Name, HookBite.Name, HookMiss.Name };
            foreach (Move m in Moves.All) { names.Add(m.Cue.Name); names.Add(m.Land.Name); }
            foreach (CreatureKind k in Names.Creatures.All)
            {
                names.Add(Species.Of(k).Cry.Name); names.Add(Species.Of(k).HurtCry.Name);
                foreach (SoundCue c in Omens.Of(k).Sounds) names.Add(c.Name);
            }
            return names;
        }
    }
}

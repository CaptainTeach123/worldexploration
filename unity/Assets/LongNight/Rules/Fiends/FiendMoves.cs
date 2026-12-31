#nullable enable
using System.Collections.Generic;
using static LongNight.Rules.FiendKind;
using static LongNight.Rules.MoveShape;

namespace LongNight.Rules
{
    /// <summary>
    /// Every attack of every demon. The same rules as for the beasts: what is drawn is what strikes. The harm is that of
    /// the first step of the <see cref="Depth"/>. No warning is shorter than three quarters of a second, however deep.
    /// </summary>
    public static class FiendMoves
    {
        private static readonly Move[] Table =
        {
            // Times: warning, active, recovery, commit, turn. Used: near, far, first step of the depth, weight, cooldown.

            // Whoever has struck stands there for a moment, and is spent for another: see Fiend.Drag.
            // Quick and slight. The danger is that there is another one behind.
            new Move(Ribling, "nip", "teeth out of the dark", Pose.Snap, Cone(1.9, 0.7), Veil.Shadow).Times(0.75, 0.10, 1.10, 0.45, 8).Hurts(7, true, true).Used(0, 1.9, 1, 3, 1.2).Sounds(("growl", 0.45, 1.6), ("bite", 0.5, 1.5)),
            new Move(Ribling, "spring", "a leap at the throat", Pose.Pounce, Line(4.8, 0.55), Veil.Shadow).Times(0.95, 0.22, 1.45, 0.60, 7).Hurts(9, true, true).With(m => m.Lunge = 4).Used(2, 4.8, 1, 2, 3).Sounds(("growl", 0.5, 1.4), ("bite", 0.5, 1.35)),
            new Move(Ribling, "worry", "something that hung on to their coat", Pose.Snap, Cone(1.8, 0.8), Veil.Shadow).Times(0.85, 0.10, 1.20, 0.50, 8).Hurts(4, true, true).With(m => m.Winds = 25).Used(0, 1.8, 2, 1.4, 5).Sounds(("growl", 0.5, 1.25), ("bite", 0.5, 1.2)),

            // Two hands, and a whisper.
            new Move(Murmur, "grasp", "two cold hands", Pose.Claw, Cone(2.1, 0.62), Veil.Shadow).Times(0.90, 0.12, 1.30, 0.52, 5).Hurts(10, true, true).Used(0, 2, 1, 3, 1.6).Sounds(("voice_closer", 0.4, 0.8), ("flesh", 0.6, 0.7)),
            new Move(Murmur, "whisper", "a whisper", Pose.Cry, Circle(1.5, 1), Veil.Frost).Times(1.25, 0.12, 1.10, 0.75, 4).Hurts(0).With(m => { m.Winds = 20; m.Dims = 7; }).Used(0, 2.2, 1, 1.6, 7).Sounds(("voice_lost", 0.5, 0.62), ("voice_closer", 0.6, 0.5)),

            // He has time. Everybody has heard him coming.
            new Move(Reeve, "crook", "the Reeve's crook", Pose.Sweep, Cone(3.2, 0.9), Veil.Roots).Times(1.00, 0.14, 1.45, 0.62, 3.2).Hurts(20, true, true).Used(0, 3.2, 1, 3, 2).Sounds(("groan", 0.6, 1.5), ("swing", 1.6, 0.7)),
            new Move(Reeve, "part", "the Parting", Pose.Staff, Line(9, 1.1), Veil.Roots).Times(1.35, 0.20, 1.50, 0.90, 2.4).Hurts(14, true).With(m => m.Parts = 4).Used(0, 8.5, 1, 2, 9).Sounds(("groan", 0.8, 1.15), ("stomp", 1, 1.2)),
        };

        private static readonly Move[][] ByKind = Sort();

        /// <summary>They follow the moves of the beasts in <see cref="Moves.All"/>.</summary>
        internal static IReadOnlyList<Move> All => Table;
        public static IReadOnlyList<Move> Of(FiendKind kind) => ByKind[(int)kind];

        private static Move[][] Sort()
        {
            var sorted = new Move[FiendNature.All.Count][];
            for (int i = 0; i < sorted.Length; i++) sorted[i] = System.Array.FindAll(Table, m => (int)m.Fiend!.Value == i);
            return sorted;
        }
    }
}

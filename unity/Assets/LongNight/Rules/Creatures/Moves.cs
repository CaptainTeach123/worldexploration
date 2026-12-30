#nullable enable
using System.Collections.Generic;
using static LongNight.Rules.CreatureKind;
using static LongNight.Rules.MoveShape;

namespace LongNight.Rules
{
    /// <summary>
    /// Every attack of every beast. A warning is never shorter than 0.7 s, and the greater the blow the longer it is.
    /// The simulation, the marks on the ground, the animation and the sounds all read these numbers.
    /// </summary>
    public static class Moves
    {
        /// <summary>No blow lands with less warning than this.</summary>
        public const double LeastWarning = 0.7;

        private static readonly Move[] Table =
        {
            // Times: warning, active, recovery, commit, turn. Used: near, far, manner, weight, cooldown.

            // The Hollow Hound: quick, low and always from the side. Two bites, never in the same rhythm.
            new Move(Hound, "snap", "a snap of the jaws", Pose.Snap, Cone(3.3, 0.75), Veil.Shadow).Times(0.75, 0.14, 0.95, 0.42, 7).Hurts(48, true, true).Used(0, 4, 0, 3, 1.5).Then("worry", 1).Sounds(("growl", 0.8, 1), ("bite", 1, 1)),
            new Move(Hound, "worry", "the second bite", Pose.Snap, Cone(3.6, 0.9), Veil.Shadow).Times(1.1, 0.14, 1.25, 0.72, 8).Hurts(57, true, true).Used(0, 5, 1, 0, 0).Sounds(("growl", 1, 0.86), ("bite", 1, 0.85)),
            new Move(Hound, "pounce", "a leap out of the dark", Pose.Pounce, Line(10.5, 1.15), Veil.Shadow).Times(1.15, 0.34, 1.35, 0.74, 6).Hurts(65, true, true).With(m => m.Lunge = 9).Used(4, 11, 0, 4, 4).Sounds(("growl", 1, 0.95), ("bite", 1, 0.9)),
            new Move(Hound, "howl", "the howl", Pose.Howl, Circle(6.8), Veil.Leaves).Times(1.7, 0.2, 1.5, 0.2, 0).Hurts(48).With(m => m.Snuffs = true).Used(0, 6, 0, 1.6, 14).Sounds(("howl", 0.8, 0.9), ("shriek", 0.8, 0.62)),
            new Move(Hound, "course", "being run down", Pose.Course, Line(17, 1.3), Veil.Leaves).Times(1.15, 0.6, 0.7, 0.75, 7).Hurts(60, true).With(m => m.Lunge = 16).Used(5, 18, 1, 3, 9).Then("pounce", 2).Sounds(("howl", 0.55, 1.2), ("growl", 1, 1.1)),
            new Move(Hound, "hollow", "the pack that it carries inside", Pose.Hollow, Falls(6, 2, 7, 0.34), Veil.Shadow).Times(1.6, 0.6, 1.7, 0.3, 0).Hurts(54, true).With(m => m.AtPrey = true).Used(0, 16, 2, 3, 13).Sounds(("howl", 1, 0.7), ("bite", 0.9, 0.75)),

            // The Marrow Widow: slow, long in the arm, and never where the water is not.
            new Move(Marrow, "comb", "the comb", Pose.Sweep, Cone(4.8, 1.1), Veil.Water).Times(1.1, 0.18, 1.2, 0.72, 3.5).Hurts(56, true, true).Used(0, 5, 0, 3, 2).Then("back", 1).Sounds(("voice_closer", 0.5, 0.8), ("swing", 2, 0.6)),
            new Move(Marrow, "back", "the comb, coming back", Pose.Back, Cone(5.2, 1.25), Veil.Water).Times(1.35, 0.18, 1.3, 0.95, 3.5).Hurts(60, true, true).Used(0, 6.5, 1, 0, 0).Sounds(("voice_closer", 0.5, 0.68), ("swing", 2, 0.55)),
            new Move(Marrow, "cast", "the net", Pose.Cast, Line(15, 1.35), Veil.Water).Times(1.25, 0.22, 0.6, 0.8, 3).Hurts(18).With(m => m.Drags = true).Used(5, 15, 0, 4, 8).Then("wring", 0).Sounds(("groan", 0.5, 1.7), ("swing", 2, 0.5)),
            new Move(Marrow, "wring", "her two hands", Pose.Wring, Circle(2.7, 2.2), Veil.Water).Times(1.1, 0.18, 1.6, 0.65, 2.6).Hurts(75).Used(0, 4.6, 0, 1.4, 6).Sounds(("voice_closer", 0.8, 0.6), ("flesh", 1.2, 0.6)),
            new Move(Marrow, "flood", "the river, standing up", Pose.Raise, Front(9, 0.6, 5.5, 24), Veil.Water).Times(1.8, 0.5, 1.9, 1.1, 1.8).Hurts(49).With(m => m.Douses = m.Snuffs = true).Used(3, 22, 0, 2, 12).Sounds(("groan", 0.8, 1.3), ("rain", 1.2, 0.7)),
            new Move(Marrow, "well", "deep water, where there was a road", Pose.Open, Falls(7, 2.3, 7.5, 0.4), Veil.Water).Times(1.5, 0.6, 1.9, 0.3, 0).Hurts(52).With(m => m.AtPrey = true).Used(0, 18, 1, 3, 12).Sounds(("groan", 0.7, 1.5), ("rain", 0.9, 1)),
            new Move(Marrow, "undertow", "the undertow", Pose.Stamp, Ring(3.4, 12), Veil.Water).Times(2.1, 0.22, 2.1, 0.3, 0).Hurts(79).Used(0, 11, 2, 3, 12).Sounds(("groan", 1, 1), ("stomp", 1, 1.3)),

            // The Wychwood Warden: vast and patient. What it raises stays raised for as long as it likes.
            new Move(Warden, "slam", "a fist of oak", Pose.Heave, Circle(3.3, 3.8), Veil.Roots).Times(1.35, 0.18, 1.7, 0.85, 1.9).Hurts(63).Used(0, 7, 0, 3, 2.5).Sounds(("groan", 0.7, 1.15), ("stomp", 1.5, 1)),
            new Move(Warden, "hold", "the blow that waited", Pose.Hold, Circle(3.9, 3.8), Veil.Roots).Times(2.25, 0.18, 1.9, 1.75, 2).Hurts(69).Used(0, 7, 1, 2, 8).Sounds(("groan", 0.8, 0.9), ("stomp", 1.7, 0.85)),
            new Move(Warden, "sweep", "a sweeping branch", Pose.Sweep, Cone(7, 1.15), Veil.Leaves).Times(1.2, 0.2, 1.35, 0.75, 2.2).Hurts(49, true, true).Used(0, 7, 0, 3, 3).Sounds(("groan", 0.6, 1.4), ("branch", 1.4, 0.7)),
            new Move(Warden, "roots", "roots", Pose.Stamp, Line(18, 1.5), Veil.Roots).Times(1.45, 0.3, 1.5, 0.95, 2.2).Hurts(43).Used(6, 19, 0, 4, 5).Then("furrow", 2).Sounds(("branch", 1.4, 0.6), ("stomp", 1, 1.2)),
            new Move(Warden, "furrow", "a furrow", Pose.Stamp, Line(18, 1.5), Veil.Roots).Times(1.1, 0.3, 1.6, 0.65, 3).Hurts(43).Used(0, 20, 2, 0, 0).Sounds(("branch", 1.4, 0.75), ("stomp", 1, 1.1)),
            new Move(Warden, "quake", "the ground itself", Pose.Heave, Wave(8.5, 0.55, 17), Veil.Leaves).Times(1.65, 0.5, 1.9, 0.5, 0).Hurts(40).Used(0, 14, 1, 2.4, 11).Sounds(("groan", 1, 0.8), ("stomp", 1.8, 0.75)),
            new Move(Warden, "reproach", "falling stones", Pose.Open, Falls(9, 2.4, 9, 0.32), Veil.Shadow).Times(1.9, 0.8, 2.2, 0.3, 0).Hurts(52).With(m => m.AtPrey = true).Used(0, 20, 2, 3, 15).Sounds(("groan", 1.1, 0.65), ("stomp", 1, 1.25)),

            // The Borrowed Voice: it has learned timing from people, and waits half a breath longer than they would.
            new Move(Voice, "rend", "its nails", Pose.Claw, Cone(3.5, 0.85), Veil.Shadow).Times(0.8, 0.14, 0.95, 0.45, 6).Hurts(38, true, true).Used(0, 4, 0, 3, 1.5).Then("wait", 0).Sounds(("voice_closer", 0.6, 1.1), ("swing", 1.8, 1)),
            new Move(Voice, "wait", "the blow after the last blow", Pose.Back, Cone(3.9, 0.95), Veil.Shadow).Times(1.3, 0.14, 1.2, 0.92, 7).Hurts(47, true, true).Used(0, 5, 0, 0.8, 5).Sounds(("voice_closer", 0.6, 0.9), ("swing", 1.8, 0.85)),
            new Move(Voice, "cry", "a cry", Pose.Cry, Cone(13, 0.42), Veil.Frost).Times(1.3, 0.24, 1.4, 0.85, 3.5).Hurts(38).With(m => m.Snuffs = true).Used(3.5, 13, 0, 3, 6).Sounds(("voice_lost", 0.8, 0.7), ("shriek", 1, 1)),
            new Move(Voice, "behind", "somebody standing behind them", Pose.Wring, Circle(3), Veil.Shadow).Times(1.25, 0.18, 1.35, 0.8, 6).Hurts(52).With(m => m.AtPrey = m.Appears = true).Used(3, 15, 0, 2.6, 7).Sounds(("voice_hello", 0.7, 0.72), ("shriek", 0.8, 0.8)),
            new Move(Voice, "choir", "the choir", Pose.Open, Falls(7, 2.1, 6.5, 0.45), Veil.Frost).Times(1.5, 0.6, 1.7, 0.3, 0).Hurts(40).With(m => m.AtPrey = true).Used(0, 16, 1, 3, 12).Sounds(("voice_sister", 0.9, 0.7), ("voice_closer", 0.7, 1.4)),
            new Move(Voice, "names", "their own name", Pose.Cry, Wave(7.5, 0.5, 15), Veil.Frost).Times(1.55, 0.5, 1, 0.4, 0).Hurts(43).With(m => m.Snuffs = true).Used(0, 13, 2, 3, 10).Then("again", 2).Sounds(("voice_captain", 0.9, 0.65), ("shriek", 1.1, 0.8)),
            new Move(Voice, "again", "their own name, twice", Pose.Cry, Wave(7.5, 0.5, 15), Veil.Frost).Times(1, 0.5, 1.8, 0.4, 0).Hurts(43).With(m => m.Snuffs = true).Used(0, 30, 2, 0, 0).Sounds(("voice_hello", 0.9, 0.6), ("shriek", 1.1, 0.7)),

            // The Antlered Saint: ceremony. Every blow is a sentence, and he gives you time to hear it.
            new Move(Saint, "crook", "the crook", Pose.Staff, Line(6.4, 1.05), Veil.Candle).Times(1.15, 0.16, 1.2, 0.74, 3.5).Hurts(65, true, true).Used(0, 6.5, 0, 3, 2).Then("antlers", 1).Sounds(("groan", 0.5, 1.8), ("stomp", 0.8, 1.5)),
            new Move(Saint, "antlers", "the antlers", Pose.Sweep, Cone(5.4, 1.25), Veil.Candle).Times(1.2, 0.18, 1.4, 0.8, 3).Hurts(57, true, true).Used(0, 6, 0, 2.4, 3).Sounds(("groan", 0.5, 1.6), ("swing", 2, 0.55)),
            new Move(Saint, "candles", "candles", Pose.Raise, Falls(7, 2.1, 7, 0.36), Veil.Candle).Times(1.5, 0.5, 1.7, 0.3, 0).Hurts(54).With(m => m.AtPrey = true).Used(0, 18, 0, 2.6, 9).Sounds(("bell", 0.4, 1.5), ("fire", 1, 1.4)),
            new Move(Saint, "snow", "the cold", Pose.Cast, Front(8, 0.55, 5, 22), Veil.Frost).Times(1.7, 0.5, 1.7, 1, 2).Hurts(48).With(m => m.Snuffs = true).Used(4, 20, 0, 2.4, 9).Sounds(("groan", 0.6, 2), ("swing", 2, 0.4)),
            // Nobody outruns this one from where they stood to strike, and no guard or dodge answers it. The journal does.
            new Move(Saint, "judgement", "judgement", Pose.Hold, Circle(14), Veil.Candle).Times(3.2, 0.25, 2.4, 0.4, 0).Hurts(88).With(m => { m.CanDodge = false; m.SparesKneeling = true; }).Used(0, 12, 1, 3, 20).Sounds(("bell", 0.9, 0.6), ("bell", 1, 0.45)),
            new Move(Saint, "procession", "the procession", Pose.Open, Ring(3.6, 12.5), Veil.Candle).Times(2, 0.22, 0.8, 0.3, 0).Hurts(68).Used(0, 12, 2, 3, 13).Then("kneel", 2).Sounds(("bell", 0.7, 0.8), ("fire", 1.2, 1)),
            new Move(Saint, "kneel", "a saint, kneeling", Pose.Heave, Circle(5.4), Veil.Frost).Times(1.35, 0.2, 2, 0.3, 0).Hurts(68).Used(0, 30, 2, 0, 0).Sounds(("bell", 0.7, 1.05), ("stomp", 1.4, 1.1)),
        };

        /// <summary>Those of the beasts, and after them those of the demons.</summary>
        private static readonly Move[] Every = Join();
        private static readonly Dictionary<string, Move> ById = Index();
        private static readonly Move[][] ByBeast = Sort();

        public static IReadOnlyList<Move> All => Every;
        /// <summary>The moves of one beast, in the order in which it learns them.</summary>
        public static IReadOnlyList<Move> Of(CreatureKind beast) => ByBeast[(int)beast];

        /// <summary>Also answers whether an animation of a beast or a demon is a move.</summary>
        public static bool TryGet(string? id, out Move move) => ById.TryGetValue(id ?? "", out move!);

        public static Move Get(string id) => ById[id];

        private static Move[] Join()
        {
            var all = new Move[Table.Length + FiendMoves.All.Count];
            Table.CopyTo(all, 0);
            for (int i = 0; i < FiendMoves.All.Count; i++) all[Table.Length + i] = FiendMoves.All[i];
            return all;
        }

        private static Dictionary<string, Move> Index()
        {
            var index = new Dictionary<string, Move>();
            for (int i = 0; i < Every.Length; i++) { Every[i].Number = i; index.Add(Every[i].Id, Every[i]); }
            return index;
        }

        private static Move[][] Sort()
        {
            var sorted = new Move[Names.Creatures.All.Count][];
            for (int i = 0; i < sorted.Length; i++) sorted[i] = System.Array.FindAll(Table, m => (int)m.Beast == i);
            return sorted;
        }
    }
}

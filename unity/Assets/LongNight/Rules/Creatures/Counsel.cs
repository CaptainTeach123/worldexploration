#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The first beast that somebody meets is a warning and not yet a sentence. It has less in it, it strikes less hard and
    /// less often, it never changes its manner, and it goes when they are badly hurt or have hurt it. Nobody dies of it.
    /// Only a company in which nobody has met a beast before is treated so. Every later one is met as it is.
    /// </summary>
    public static class Gentle
    {
        /// <summary>Shares of the usual health and harm, and how much longer it hesitates between blows.</summary>
        internal const double Health = 0.7, Harm = 0.6, Rest = 1.6;
        /// <summary>It lets go of somebody with less than this share of their health, and no blow of it leaves them with less than the second, in points.</summary>
        internal const double LetsGoAt = 0.3, Leaves = 8;
        /// <summary>For so many meetings a traveller is told how to get away.</summary>
        internal const int Meetings = 3;
    }

    /// <summary>
    /// Plain words for somebody who has not met a beast before: what is coming, what it cannot bear, and how one gets away.
    /// The journal may lie. These lines never do. A word in braces is an action of the client, which writes its key there.
    /// </summary>
    public sealed class Counsel
    {
        private Counsel(CreatureKind beast, Lesson lesson, string shelter, string weakness, string escape) { Beast = beast; Lesson = lesson; Shelter = shelter; Weakness = weakness; Escape = escape; }

        public CreatureKind Beast { get; }
        /// <summary>The line of the journal that says the same.</summary>
        public Lesson Lesson { get; }
        /// <summary>What can still be done when the first sign is seen.</summary>
        public string Shelter { get; }
        public string Weakness { get; }
        public string Escape { get; }

        public const string Marks = "Dark ground shows where its blow will fall. Step off it, or press {Dodge} just before it lands.";
        public const string LetGo = "It has let you go. It knows your scent now, and the next one will not stop. Bring what it cannot bear, read what others wrote of it, and do not be too proud to run.";
        public const string DrivenOff = "You have driven it off. It will be back on another night with all its strength, so use the days: bring what it cannot bear, and read what others wrote of it.";
        public const string Waited = "Something stood beyond the light of your fire until the morning. It has seen you now. The next will come closer, and a fire will only hold it for a while.";

        private static readonly Counsel[] Table =
        {
            new Counsel(CreatureKind.Hound, new Lesson(LoreId.Hound, 3),
                "Most things that hunt here will not come to a fire. Make one now with {Camp}, stay in its light until morning, and this one will pass.",
                "Iron hardly wounds it. Silver on the blade opens it, and it will not come near a fire.",
                "Run to a fire, or press {Camp} to make one, and stand close to it. The Hound will circle for a while, and then it will go. It also tires of whoever keeps running."),
            new Counsel(CreatureKind.Marrow, new Lesson(LoreId.Marrow, 1),
                "This one belongs to the river. Get well away from the bridge and the water, and it will not follow you.",
                "While she is wet, a blade only parts water. Salt at her feet dries her, and so does a fire at her back.",
                "Hold {Sprint} and leave the river behind you. She goes no further than her water."),
            new Counsel(CreatureKind.Warden, new Lesson(LoreId.Warden, 1),
                "This one answers those who burn and cut. Light nothing and gather no wood between the stones, and walk on.",
                "It bows to rowan that is laid before it, once each time its temper changes.",
                "Lay down rowan and walk away while it bows. Without rowan, run: it is slow, and does not leave its ground."),
            new Counsel(CreatureKind.Voice, new Lesson(LoreId.Voice, 3),
                "Do not follow a voice that you know. Stay by a fire, or walk on without answering.",
                "A hand bell strips it of the shape that it borrowed. It cannot step over salt.",
                "Turn away, hold {Sprint} and do not stop, and it will look for somebody else. It cannot step over a ring of salt."),
            new Counsel(CreatureKind.Saint, new Lesson(LoreId.Saint, 1),
                "He finds people by the light that they carry. Put out your lantern with {Lantern}, and go quietly.",
                "Put out your lamp and kneel with {Crouch}, and his judgement passes over you. When a bell is rung, he has to kneel himself.",
                "Put out your lantern with {Lantern} and hold {Sprint}. Whom he cannot see, he does not follow."),
        };

        public static Counsel Of(CreatureKind beast) => Table[(int)beast];
        internal static IReadOnlyList<Counsel> All => Table;
    }
}

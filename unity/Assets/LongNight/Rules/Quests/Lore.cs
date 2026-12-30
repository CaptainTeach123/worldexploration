#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Folklore. Each entry begins empty and gains lines from clues, and some accounts contradict each other.
    /// The game never says which lines are true.
    /// </summary>
    public static class Lore
    {
        public static readonly IReadOnlyList<LoreEntry> Entries = new[]
        {
            new LoreEntry(LoreId.Hound, "The Hollow Hound", "It walks where someone walks alone.",
                new LoreLine("It follows for miles before it closes. It keeps to the one who lags behind, and leaves a tight company be.", "Widow Aske's diary", true),
                new LoreLine("Fire in the hand will hold it off. Fire on the ground, better.", "Last-Light Shrine", true),
                new LoreLine("Look away and it will lose interest.", "Caravan ledger", false),
                new LoreLine("Iron passes through it like a bad dream. Silver does not.", "Chapel record", true)),
            new LoreEntry(LoreId.Warden, "The Wychwood Warden", "Older than the road that offends it.",
                new LoreLine("It does not hunt. It answers. Fell nothing and burn nothing inside the Reproaches, and pass.", "Carving on the ninth stone", true),
                new LoreLine("Set a rowan sprig down before it, as our mothers did, and stand still.", "Carving on the ninth stone", true),
                new LoreLine("A great fire will drive it back to root.", "Caravan ledger", false),
                new LoreLine("We made our camp inside the stones, for shelter. God forgive us, we cut the oak for kindling.", "Caravan journal", true)),
            new LoreEntry(LoreId.Voice, "The Borrowed Voice", "It has heard you speak.",
                new LoreLine("My husband called from the trees on the third night. My husband is under the yew.", "Widow Aske's diary", true),
                new LoreLine("It leaves no track. What leaves no track cannot step over salt.", "Toll stone at the Marrow", true),
                new LoreLine("Answer it, and it must answer truthfully.", "Toll stone at the Marrow", false),
                new LoreLine("A struck bell is no one’s voice. It shrinks from the sound and for a moment you will see it.", "Chapel record", true)),
        };

        /// <summary>The places that teach folklore, and what each one teaches.</summary>
        public static readonly IReadOnlyList<Clue> Clues = new[]
        {
            new Clue("shrine_rule", "Last-Light Shrine",
                "“Beyond this lamp no ward holds. Carry fire. Go in company. Be under a roof, or be ready.”",
                new Lesson(LoreId.Hound, 1)),
            new Clue("aske_diary", "Widow Aske's Diary",
                "“Third night. He calls me by the name only he used. The dog that is not a dog sits past the well and waits for me to go out alone.”",
                new Lesson(LoreId.Hound, 0), new Lesson(LoreId.Voice, 0)),
            new Clue("wagon_ledger", "Caravan Ledger",
                "“Axle gone. Master Corvin says press on, a large enough fire settles any quarrel with the wood. The dog again. Do not look at it, he says.”",
                new Lesson(LoreId.Hound, 2), new Lesson(LoreId.Warden, 2)),
            new Clue("bridge_stone", "Toll Stone",
                "“Pay the Marrow in salt. It pours a line the voiceless cannot cross.”",
                new Lesson(LoreId.Voice, 1), new Lesson(LoreId.Voice, 2)),
            new Clue("stones_carving", "The Ninth Stone",
                "“Here is the agreement. No blade to living wood. No flame within the ring. Rowan, laid down, says that you remember.”",
                new Lesson(LoreId.Warden, 0), new Lesson(LoreId.Warden, 1)),
            new Clue("chapel_record", "Chapel Record",
                "“Brother Emmerich rang the hand bell until dawn and it could not hold its shape near him. We buried the hound’s work in the north row. The silvered blade is gone with him.”",
                new Lesson(LoreId.Voice, 3), new Lesson(LoreId.Hound, 3)),
            new Clue("caravan_journal", "Master Corvin’s Journal",
                "“We cut the oak. It came at dusk with the stones still on its shoulders. Those who ran, ran toward the voices. I send the reliquary ahead to Saint Veyr’s with the boy. If you read this, do not follow us. Follow the road.”",
                new Lesson(LoreId.Warden, 3)),
        };

        public static Clue GetClue(string id)
        {
            foreach (Clue clue in Clues) if (clue.Id == id) return clue;
            throw new KeyNotFoundException($"No clue is called {id}.");
        }
    }
}

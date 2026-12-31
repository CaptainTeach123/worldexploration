#nullable enable
using System.Collections.Generic;
using static LongNight.Rules.TrophyId;

namespace LongNight.Rules
{
    /// <summary>
    /// Thirty trophies. None is a plain bonus to a number: each changes what its owner can dare. They cannot be sold,
    /// traded or given, because they were never goods. What they do is in <see cref="Charms"/>.
    /// </summary>
    public static class Trophies
    {
        /// <summary>How many can be worn at once.</summary>
        public const int MostWorn = 3;
        public const int DeepestDegree = 2;
        /// <summary>One for each calling.</summary>
        internal static readonly int PerBeast = Names.Callings.All.Count;

        private static readonly Trophy[] Table =
        {
            new Trophy(HoundSoldier, "Collar of the Gate-Dog",
                "It was a guard dog once, and the plate on the collar still names the gate it was shut out of. Whoever wears it cannot stand to see another left outside.",
                "While your guard is up, blows meant for companions within 5 paces fall on your guard instead, and your guard covers your back as well as your front.", "It now reaches 9 paces.", 5, 9),
            new Trophy(HoundMerchant, "The Hollow Purse",
                "The stomach of the hound held no meat, only coins worn smooth, one for every traveller who had tried to buy it off. It turns out that the price was always fair, and that nobody had paid in full.",
                "A blow that would fell you takes all your coin instead, if you carry at least 30, and leaves you standing.", "It accepts 15 coins, and leaves you with more life.", 30, 15),
            new Trophy(HoundFarmer, "Grey Forepaws",
                "You cut them off and buried the rest, as your father did with foxes. In the morning you found your own tracks beside your bed, and they had gone a long way in the night.",
                "Running costs you no breath, and you see which way any waking beast within 200 paces lies, even one that hides.", "You read tracks from 400 paces.", 200, 400),
            new Trophy(HoundCook, "The Black Kettle",
                "Its skull holds four pints and does not leak. What is boiled in it never seems to be enough for one and always turns out to be enough for all.",
                "When you eat or drink anything, every companion within 12 paces is fed and mended by it as well.", "It now reaches 25 paces.", 12, 25),
            new Trophy(HoundProfessor, "The Long Leash",
                "It was wound three times round the hound’s neck, and somebody had gnawed it through from the inside of the gate. You coiled it up out of habit, and since then you always know where the others are.",
                "Whoever you healed last with your spell stays within your mending aura, as far as 30 paces away.", "It reaches 60 paces.", 30, 60),
            new Trophy(HoundVeteran, "The Kennel Chain",
                "Eleven links of it still hung from the collar, and the last had been bitten through from the inside. You let Harrow splice it on to your own, and he would not touch it with his bare hands.",
                "Whatever your hook takes hold of forgets everybody else, and for 6 seconds it hunts only you.", "It hunts only you for 10 seconds.", 6, 10),

            new Trophy(MarrowSoldier, "The Widow’s Net",
                "She had been mending it for two hundred years, for a husband who would need it in the morning. The last knot was still wet when you took it from her.",
                "Cast it at a beast within 11 paces before you, and it is held fast for 3 seconds, whatever it was about to do.", "It holds for 4 and a half seconds.", 3, 4.5, "Cast the net", 75),
            new Trophy(MarrowMerchant, "The Drowned Ledger",
                "The toll-keeper’s book, found in her bodice, records every bargain that was struck on the bridge and who was cheated. The ink still moves when somebody says a price aloud.",
                "Beside any lit fire and away from danger, open it to deal with the last trader you spoke to, however far away they are.", "It no longer needs a fire.", 1, 2, "Open the ledger", 5),
            new Trophy(MarrowFarmer, "A Handful of River Silt",
                "You scooped it from the place where she fell, because it was good black earth and you could not help it. Everything you have dropped into it has come up reeds.",
                "Throw it down, and reeds rise within 6 paces of you for 12 seconds. Beasts wade through them at less than half their pace and turn slowly.", "The reeds stand for 20 seconds.", 12, 20, "Sow the silt", 55),
            new Trophy(MarrowCook, "The Ladle of Bones",
                "She fed the drowned with it, one by one, so that they would not walk up to the houses. They sat up for her when she called them, and they will sit up for you.",
                "You raise a fallen companion in one second, even with a beast upon you, and they rise with most of their life.", "They rise whole.", 70, 100),
            new Trophy(MarrowProfessor, "The Widow’s Thread",
                "She closed the shirts of drowned men with it, and each stitch pulled the next one tight. It is still wet, and it has never once been tangled.",
                "When your spell closes a wound, the thread runs on: of the others within 8 paces of them, the one most hurt is mended half as much.", "They are mended just as much.", 0.5, 1),
            new Trophy(MarrowVeteran, "The Hand She Kept",
                "It was yours, and it was in her sleeve, and it had been kept a good deal better than you have kept the other one. You put it back in the river, and only the ring came home.",
                "While your hook hauls you to something, nothing can touch you.", "Nor for a second and a half after you have arrived.", 0, 1.5),

            new Trophy(WardenSoldier, "Splinter of the Ninth Stone",
                "The ninth stone was the one that never moved, and the others were set round it to learn how. This piece was in the Warden’s shoulder, and had been for longer than the road has had a name.",
                "Stand with your guard raised for a moment and you take root: nothing breaks your guard, and even blows that nobody can block are blocked.", "You take root almost at once.", 0.7, 0.3),
            new Trophy(WardenMerchant, "The First Agreement",
                "A strip of bark on which someone promised the wood a tithe, in a hand very like your own. The clause about what happens if the tithe is late has been underlined.",
                "Invoke it, and for 12 seconds your blows do more than twice their harm. Any blow that wounds you in that time fells you outright.", "Your blows do three times their harm.", 2.2, 3, "Invoke the clause", 60),
            new Trophy(WardenFarmer, "The Rowan Graft",
                "A living twig stood in the Warden’s breast where a heart would be, and it had been grafted there by someone who knew the work. Your grandmother’s knot was on the binding.",
                "A rowan sprig that you lay down takes root and stands for 40 seconds as a little grove, which mends everybody inside it.", "The grove mends twice as quickly.", 3, 6),
            new Trophy(WardenCook, "The Warm Stone",
                "At the middle of the Warden was a hearthstone, with the soot of a cottage still on it. It has not cooled since the cottage was taken.",
                "A camp costs you one piece of wood. Breath returns twice as fast to everybody within 6 paces of a fire that you lit, and no water puts such a fire out.", "The warmth reaches 11 paces.", 6, 11),
            new Trophy(WardenProfessor, "Briar of the Boundary",
                "It grew round the Warden’s wrist like a bracelet, and none of your books has a page for it. At night it creeps after you over stone floors, always on the side where your shadow falls.",
                "While you are your own shadow, briars creep within 5 paces of you, and beasts wade through them at less than half their pace.", "They creep 8 paces from you.", 5, 8),
            new Trophy(WardenVeteran, "A Peg of Heart Oak",
                "Harrow asked for good wood to seat the drum in, and this was what you had in your pocket. Since then the harness has not moved on your shoulder, and on some mornings it has a leaf.",
                "Once your riposte has landed, no blow throws you off balance for 4 seconds. It still hurts.", "You stand firm for 7 seconds.", 4, 7),

            new Trophy(VoiceSoldier, "Tam’s Answer",
                "Among the voices that came out of it at the end was one that you knew, and it did not ask to be let in. It said that the gate had been well kept.",
                "When you turn a blow aside, the beast is laid bare for 4 seconds: everybody’s blows bite deep, whatever protects it.", "It is laid bare for 7 seconds.", 4, 7),
            new Trophy(VoiceMerchant, "A Borrowed Tongue",
                "It is small, dry and still persuasive. It has sold people their own names, and never once gave change.",
                "Throw your voice: for 6 seconds the beast hunts something that is not you.", "It is fooled for 10 seconds.", 6, 10, "Throw your voice", 50),
            new Trophy(VoiceFarmer, "The Scarecrow’s Hood",
                "It wore this when it stood in your father’s field, the spring before the furrows filled with roots. The crows were never fooled, but everything else was.",
                "Stand quite still and beasts overlook you for up to 8 seconds. Move, or strike, and you are a person again.", "You are overlooked for 14 seconds.", 8, 14),
            new Trophy(VoiceCook, "The Supper Bell",
                "You rang one like it every evening for sixteen years, and people came. It kept the sound, and it was the only one that it never dared to use.",
                "Ring it: everybody within 30 paces is mended a little, the fallen are given another full minute, and beasts hear a true bell.", "It mends nearly twice as much.", 25, 45, "Ring for supper", 80),
            new Trophy(VoiceProfessor, "The Name It Never Used",
                "It had borrowed every voice on the road but one, and when it died there was a single word left over in its throat. It was your name, as your mother said it, and the dark does not know what to answer.",
                "Nothing can touch you while you turn into your shadow.", "Nor while you turn back.", 1, 2),
            new Trophy(VoiceVeteran, "The Drill Sergeant",
                "It had a voice in it that counted, one and two and one and two, and it took you a while to know it for your own of twenty years ago. It counts for you now, very quietly, and it is never late.",
                "A riposte that lands opens the way for another, which comes just as quickly.", "And that one for a third.", 1, 2),

            new Trophy(SaintSoldier, "The Candle Crown",
                "The antlers broke off in your hands, and the candles on them went on burning. The brothers say that he was a soldier first, and was made a saint for not running.",
                "When a companion falls near you, or your own life runs low, the candles light, and for 10 seconds nothing can fell you. Once in a night.", "They burn for 16 seconds.", 10, 16),
            new Trophy(SaintMerchant, "The Last Indulgence",
                "It is signed and sealed, and the name has been left blank. He had been carrying it for whoever finally had the nerve to ask what it cost.",
                "Pay 30 coins, and the nearest of the fallen within 25 paces stands up. If nobody has fallen, your own wounds close.", "It costs 15 coins.", 30, 15, "Pay the indulgence", 40),
            new Trophy(SaintFarmer, "Thorns from the Crown",
                "They grew inwards, as they do on a tree that has been tied too long. You planted one to see what it was, and had to leave the field by the gate.",
                "Each blow you land plants a thorn. The fifth makes them all bloom, and the beast is held where it stands.", "Four blows are enough.", 5, 4),
            new Trophy(SaintCook, "The Thirteenth Plate",
                "There was always one plate more than there were guests, and he would not say whom it was for. You have set it at every meal since, and nobody who ate beside it has died of the next thing that tried.",
                "Whoever eats a cooked meal within 12 paces of you is spared by the next blow that would fell them.", "It reaches 25 paces, and they are left with more life.", 12, 25),
            new Trophy(SaintProfessor, "The Candle That Would Not Light",
                "One candle of the crown never burned, and he carried it all the same, in case somebody should need the dark. You pressed it between two pages, and now the book is warm.",
                "When you turn back from your shadow, half of the life that it took from you goes to every companion within 5 paces.", "All of it goes to them.", 0.5, 1),
            new Trophy(SaintVeteran, "The Empty Sleeve",
                "He looked at it for a long time, and did not ask his question. Afterwards you found a stitch in it that you had not made, and it has held against everything since.",
                "While your hook is ready, a blow that would fell you wrecks its chain instead. You keep standing, and it takes 90 seconds to mend.", "It is mended after 45 seconds.", 90, 45),
        };

        public static IReadOnlyList<Trophy> All => Table;
        public static Trophy Get(TrophyId id) => Table[(int)id];
        public static TrophyId For(CreatureKind beast, CallingId calling) => (TrophyId)((int)beast * PerBeast + (int)calling);
    }
}

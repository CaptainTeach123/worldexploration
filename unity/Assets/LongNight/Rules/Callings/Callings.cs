#nullable enable
namespace LongNight.Rules
{
    public static class Callings
    {
        /// <summary>In the order of <see cref="CallingId"/>.</summary>
        private static readonly Calling[] All =
        {
            new Calling(CallingId.Soldier, "Soldier", "The gate was yours to hold.",
                new[]
                {
                    "Eleven winters on the walls of Gravehaven. On the last night of the last one, your brother Tam came back from the road after dark and beat on the gate with both fists. The order was to keep it shut. You kept it shut.",
                    "In the morning there was no body, only his fingernails in the oak. You handed in your badge and kept the crossbow. Three nights ago a sentry swore he heard Tam on the road again, asking to be let in, and walking north.",
                },
                new[]
                {
                    "Carries a sword and a crossbow from the start",
                    "Strikes a quarter harder, and tires less in a fight",
                    "Mail turns some of every blow, and the guard lets less through",
                    "More time to parry",
                },
                new[] { WeaponId.Sword, WeaponId.Crossbow },
                new Inventory { { ItemId.Coin, 60 }, { ItemId.Wood, 1 }, { ItemId.Bandage, 2 }, { ItemId.Bread, 2 }, { ItemId.Oil, 1 }, { ItemId.Bolt, 14 } }) { Might = 1.25, Hide = 0.85, Guard = 0.65, ParryTime = 0.3, Effort = 0.8 },
            new Calling(CallingId.Merchant, "Merchant", "You signed for those wagons.",
                new[]
                {
                    "Corvin drove the caravan, but the ink on the contract is yours. You sent four wagons and eleven people up that road nine days late in the season, because the price of a reliquary falls after the feast of Saint Veyr.",
                    "You have since paid nine of the families. Two would not open the door. What is left of your house fits in one pack, and you have never in your life sold a thing for what it was worth. You mean to walk the route yourself and see what it cost.",
                },
                new[]
                {
                    "Paid half as much again for everything sold",
                    "Can haggle, once a day with each trader. Push too far and they take offence",
                    "Is shown goods that others are not, and can sell them far from where they were bought",
                    "Carries half as much again",
                },
                new[] { WeaponId.Knife },
                new Inventory { { ItemId.Coin, 120 }, { ItemId.Wood, 1 }, { ItemId.Bandage, 1 }, { ItemId.Bread, 2 }, { ItemId.Oil, 1 }, { ItemId.Spice, 1 } }) { Pack = 1.5, SellShare = 0.6 },
            new Calling(CallingId.Farmer, "Farmer", "The field went first.",
                new[]
                {
                    "Your family worked forty acres against the trees at Low Aske. Each spring the wood stood a little closer. Your father said it was the light. Then one morning the far furrow had roots in it as thick as a man, and the plough horse would not go past the hedge.",
                    "You buried your father, and after the thaw he was not where you had buried him. You know what grows on that road, what feeds you and what is only pretending to be food. The abbey keeps the old field rolls. Someone there knows what was promised to the wood, and by whom.",
                },
                new[]
                {
                    "Sees herbs, roots, berries and mushrooms that no one else can find",
                    "Gathers one more of everything",
                    "Goes hungry more slowly",
                    "Swings a woodsman’s axe",
                },
                new[] { WeaponId.Axe },
                new Inventory { { ItemId.Coin, 35 }, { ItemId.Wood, 3 }, { ItemId.Bandage, 1 }, { ItemId.Bread, 2 }, { ItemId.Oil, 1 }, { ItemId.Turnip, 2 }, { ItemId.Yarrow, 1 } }),
            new Calling(CallingId.Cook, "Cook", "You fed them their last supper.",
                new[]
                {
                    "You kept the kitchen at the Drowned Lantern for sixteen years. The night before the caravan left, you fed all eleven: mutton, barley, the good butter. The youngest, a boy of twelve, asked for the recipe to take to his mother.",
                    "Since then every pot you make tastes of iron, and people who ate at your table have been calling your name from the trees. You can put heart into a frightened company with one onion and a fire. You are going to find that boy, and he is going to eat.",
                },
                new[]
                {
                    "Cooks meals at any camp fire, two bowls at a time",
                    "Meals heal, fill the belly and hold off hunger for a long while",
                    "Anyone in the company can eat them",
                    "Carries a kitchen knife, and knows how to use it",
                },
                new[] { WeaponId.Knife },
                new Inventory { { ItemId.Coin, 45 }, { ItemId.Wood, 4 }, { ItemId.Bandage, 1 }, { ItemId.Bread, 1 }, { ItemId.Oil, 1 }, { ItemId.Turnip, 3 }, { ItemId.Pork, 2 }, { ItemId.Mushroom, 1 } }),
            new Calling(CallingId.Professor, "Professor", "You sent your best pupil.",
                new[]
                {
                    "For twenty-two years you kept the physic garden behind the cathedral, and lectured in the cold room above it on what heals, what kills, and how often it is the same leaf. The caravan asked for a botanist. Your knees were bad that week, so you sent Linnet, who was nineteen and better than you.",
                    "Her last letter came from the bridge. In it was a pressed flower that is in none of your books, and since you opened it your shadow has been a little late whenever you turn round. You have packed the good trowel, the wide hat and far too much cheese. You are going to bring that girl home, and then you are going to ask the flower its name.",
                },
                new[]
                {
                    "Everybody within 5 paces of her mends slowly, and so does she",
                    "A spell that closes one wound. The strength for it returns only on entering Gravehaven",
                    "Notices healing herbs that no one else can, and one of them serves all who stand near",
                    "Can become her own shadow, which wastes beasts and wastes her too. The weakest arm of all",
                },
                new[] { WeaponId.Knife },
                new Inventory { { ItemId.Coin, 60 }, { ItemId.Wood, 1 }, { ItemId.Bandage, 1 }, { ItemId.Bread, 2 }, { ItemId.Oil, 1 }, { ItemId.Yarrow, 2 } }) { Health = 80, Breath = 85, Mana = Healing.ManaMax, Might = 0.65, Guard = 1.2, ParryTime = 0.18, Effort = 1.1 },
            new Calling(CallingId.Veteran, "Veteran", "She cut where you told her to.",
                new[]
                {
                    "Thirty-one years a Warden, and the last nine of them teaching recruits which end to hold. One of them was called Ysolde. The winter when patrols still went as far as the toll bridge, something in the river took you by the left hand and did not mean to give it back. She was nineteen, and she had a hatchet. She has never asked whether she did right. You have never brought it up, which is not the same as telling her.",
                    "Harrow built what hangs there now: a drum, thirteen yards of thin chain, and a grapnel that was meant for wells. It pulls well. It does not hold a cup. Last week you saw the captain greasing her boots for the north road, with a gate to keep and nobody to keep it for her. So you are going instead, in her boots. She can be angry when you are back.",
                },
                new[]
                {
                    "A hook on a chain where the left arm was. It drags small things to him and turns large ones round, and what is too heavy to come pulls him to it",
                    "Fences with a rapier. Turn a blow aside, and the next thrust comes at once and bites deeper",
                    "Bears more than anybody, and shoulders a way through those who would hold others",
                    "One hand: no crossbow and no spear, and no blow of his that shakes anything large",
                },
                new[] { WeaponId.Rapier },
                new Inventory { { ItemId.Coin, 50 }, { ItemId.Wood, 1 }, { ItemId.Bandage, 2 }, { ItemId.Bread, 2 }, { ItemId.Oil, 1 } }) { Health = 130, Breath = 95, Hide = 0.9, Guard = 1.15, Push = 1.5, HasHook = true },
        };

        public static Calling Get(CallingId id) => All[(int)id];
    }
}

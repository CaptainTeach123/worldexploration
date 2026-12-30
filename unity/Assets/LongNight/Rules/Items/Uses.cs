#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// Why something that is carried would only be wasted. The server refuses with these words, and the page of the pack
    /// asks the same beforehand.
    /// </summary>
    public static class Uses
    {
        /// <summary>From here on a lantern takes no more oil, and a belly no more food.</summary>
        private const double Full = 95;

        /// <summary>The reason, or null when there is none. What yarrow does in the hands of a Professor is not asked here.</summary>
        public static string? WhyNot(ItemId item, double health, double fullHealth, double oil, double belly, double sated, Pace pace)
        {
            if (item == ItemId.Bandage) return health >= fullHealth ? "You have no wound to bind." : null;
            if (item == ItemId.Oil) return oil >= Full ? "The lantern is full." : null;
            Food? food = Items.Get(item).Food;
            if (food == null) return null;
            // Only refuse what would be wasted: a turnip mends nothing, so a full belly has no use for one.
            bool full = belly > Full || food.Filling == 0, well = health >= fullHealth || food.Heal == 0;
            return full && well && pace.SatedFor(food) <= sated ? "You could not eat another bite." : null;
        }

        /// <summary>Pieces of wood that a camp costs whoever wears these trophies.</summary>
        public static int CampWood(System.Collections.Generic.IReadOnlyList<TrophyId> worn)
        {
            for (int i = 0; i < worn.Count; i++) if (worn[i] == TrophyId.WardenCook) return 1;
            return Survival.FireStartWood;
        }

        public static string NoWood(int needed) => needed == 1 ? "A camp needs a piece of firewood." : $"A camp needs {needed} pieces of firewood.";
    }
}

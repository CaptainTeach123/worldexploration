#nullable enable
namespace LongNight.Rules
{
    public sealed class Recipe
    {
        internal Recipe(ItemId makes, int bowls, Inventory needs) { Makes = makes; Bowls = bowls; Needs = needs; }

        public ItemId Makes { get; }
        public int Bowls { get; }
        public Inventory Needs { get; }
    }

    public static class Recipes
    {
        /// <summary>In the order of <see cref="RecipeId"/>. One pot gives two bowls.</summary>
        private static readonly Recipe[] All =
        {
            new Recipe(ItemId.Pottage, 2, new Inventory { { ItemId.Turnip, 1 }, { ItemId.Mushroom, 1 } }),
            new Recipe(ItemId.Broth, 2, new Inventory { { ItemId.Yarrow, 2 }, { ItemId.Mushroom, 1 } }),
            new Recipe(ItemId.Stew, 2, new Inventory { { ItemId.Pork, 1 }, { ItemId.Turnip, 2 } }),
        };

        public static Recipe Get(RecipeId recipe) => All[(int)recipe];
    }
}

#nullable enable
namespace LongNight.Rules
{
    /// <summary>What eating something does.</summary>
    public sealed class Food
    {
        internal Food(double filling, double heal, double days = 0, bool breath = false) { Filling = filling; Heal = heal; Days = days; Breath = breath; }

        /// <summary>Added to the belly.</summary>
        public double Filling { get; }
        public double Heal { get; }
        /// <summary>For how many whole days it holds hunger off entirely. <see cref="Pace.SatedFor"/> gives the seconds.</summary>
        public double Days { get; }
        /// <summary>Gives all stamina back.</summary>
        public bool Breath { get; }
    }

    public sealed class ItemInfo
    {
        internal ItemInfo(string name, int price, int max, string blurb, Food? food = null) { Name = name; Price = price; Max = max; Blurb = blurb; Food = food; }

        public string Name { get; }
        /// <summary>What it is worth, in coin.</summary>
        public int Price { get; }
        /// <summary>How many fit in an ordinary pack.</summary>
        public int Max { get; }
        public string Blurb { get; }
        /// <summary>Null when it cannot be eaten.</summary>
        public Food? Food { get; }
    }
}

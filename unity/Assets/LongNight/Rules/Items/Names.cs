#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Names used in messages and saves: the enum name in lower case, with an underscore between words.
    /// Only for enums whose values run from zero without gaps.
    /// </summary>
    public sealed class Names<T> where T : struct, Enum
    {
        private readonly string[] _byValue;
        private readonly Dictionary<string, int> _byName = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly T[] _values = (T[])Enum.GetValues(typeof(T));

        internal Names()
        {
            _byValue = new string[_values.Length];
            for (int i = 0; i < _values.Length; i++)
            {
                _byValue[i] = LowerCase(_values[i].ToString());
                _byName[_byValue[i]] = i;
            }
        }

        private static string LowerCase(string name)
        {
            var text = new System.Text.StringBuilder();
            foreach (char c in name)
            {
                if (char.IsUpper(c) && text.Length > 0) text.Append('_');
                text.Append(char.ToLowerInvariant(c));
            }
            return text.ToString();
        }

        public IReadOnlyList<T> All => _values;

        /// <summary>The name of the value with this number.</summary>
        public string this[int value] => _byValue[value];

        public bool TryParse(string? name, out T value)
        {
            bool known = _byName.TryGetValue(name ?? "", out int i);
            value = known ? _values[i] : default;
            return known;
        }
    }

    /// <summary>The names of each kind of thing, and a short way to ask for one.</summary>
    public static class Names
    {
        public static readonly Names<ItemId> Items = new Names<ItemId>();
        public static readonly Names<WeaponId> Weapons = new Names<WeaponId>();
        public static readonly Names<CallingId> Callings = new Names<CallingId>();
        public static readonly Names<AuraKind> Auras = new Names<AuraKind>();
        public static readonly Names<CureKind> Cures = new Names<CureKind>();
        public static readonly Names<RecipeId> Recipes = new Names<RecipeId>();
        public static readonly Names<Weather> Weathers = new Names<Weather>();
        public static readonly Names<DayPhase> Phases = new Names<DayPhase>();
        public static readonly Names<EntityKind> Entities = new Names<EntityKind>();
        public static readonly Names<HitResult> HitResults = new Names<HitResult>();
        public static readonly Names<ActionId> Actions = new Names<ActionId>();
        public static readonly Names<ShopId> Shops = new Names<ShopId>();
        public static readonly Names<LoreId> Lore = new Names<LoreId>();
        public static readonly Names<CreatureKind> Creatures = new Names<CreatureKind>();

        public static readonly Names<TrophyId> Trophies = new Names<TrophyId>();
        public static readonly Names<BeastDeed> Deeds = new Names<BeastDeed>();
        public static readonly Names<PackDeed> PackDeeds = new Names<PackDeed>();
        public static readonly Names<TauntMoment> Taunts = new Names<TauntMoment>();
        public static readonly Names<FiendKind> Fiends = new Names<FiendKind>();
        public static readonly Names<HarmKind> Harms = new Names<HarmKind>();

        public static string Name(this ItemId v) => Items[(int)v];
        public static string Name(this WeaponId v) => Weapons[(int)v];
        public static string Name(this CallingId v) => Callings[(int)v];
        public static string Name(this AuraKind v) => Auras[(int)v];
        public static string Name(this CureKind v) => Cures[(int)v];
        public static string Name(this RecipeId v) => Recipes[(int)v];
        public static string Name(this Weather v) => Weathers[(int)v];
        public static string Name(this DayPhase v) => Phases[(int)v];
        public static string Name(this EntityKind v) => Entities[(int)v];
        public static string Name(this HitResult v) => HitResults[(int)v];
        public static string Name(this ActionId v) => Actions[(int)v];
        public static string Name(this ShopId v) => Shops[(int)v];
        public static string Name(this LoreId v) => Lore[(int)v];
        public static string Name(this CreatureKind v) => Creatures[(int)v];
        public static string Name(this TrophyId v) => Trophies[(int)v];
        public static string Name(this BeastDeed v) => Deeds[(int)v];
        public static string Name(this PackDeed v) => PackDeeds[(int)v];
        public static string Name(this TauntMoment v) => Taunts[(int)v];
        public static string Name(this FiendKind v) => Fiends[(int)v];
        public static string Name(this HarmKind v) => Harms[(int)v];
    }
}

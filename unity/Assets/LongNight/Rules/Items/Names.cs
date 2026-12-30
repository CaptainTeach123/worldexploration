#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Names used in messages and saves: the enum name in lower case, as in the browser version.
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
                _byValue[i] = _values[i].ToString().ToLowerInvariant();
                _byName[_byValue[i]] = i;
            }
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
        public static readonly Names<RecipeId> Recipes = new Names<RecipeId>();
        public static readonly Names<Weather> Weathers = new Names<Weather>();
        public static readonly Names<DayPhase> Phases = new Names<DayPhase>();
        public static readonly Names<EntityKind> Entities = new Names<EntityKind>();
        public static readonly Names<HitResult> HitResults = new Names<HitResult>();
        public static readonly Names<ActionId> Actions = new Names<ActionId>();
        public static readonly Names<ShopId> Shops = new Names<ShopId>();
        public static readonly Names<LoreId> Lore = new Names<LoreId>();
        public static readonly Names<CreatureKind> Creatures = new Names<CreatureKind>();

        public static string Name(this ItemId v) => Items[(int)v];
        public static string Name(this WeaponId v) => Weapons[(int)v];
        public static string Name(this CallingId v) => Callings[(int)v];
        public static string Name(this RecipeId v) => Recipes[(int)v];
        public static string Name(this Weather v) => Weathers[(int)v];
        public static string Name(this DayPhase v) => Phases[(int)v];
        public static string Name(this EntityKind v) => Entities[(int)v];
        public static string Name(this HitResult v) => HitResults[(int)v];
        public static string Name(this ActionId v) => Actions[(int)v];
        public static string Name(this ShopId v) => Shops[(int)v];
        public static string Name(this LoreId v) => Lore[(int)v];
        public static string Name(this CreatureKind v) => Creatures[(int)v];
    }
}

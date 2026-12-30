#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LongNight.Rules
{
    /// <summary>Everything kept about one character. The server makes a new one for each save and does not touch it again.</summary>
    public sealed class CharacterSave
    {
        public string Name { get; set; } = "";
        public double Health { get; set; } = 100;
        public WeaponId Weapon { get; set; }
        public List<WeaponId> Weapons { get; set; } = new List<WeaponId>();
        public Inventory Pack { get; set; } = new Inventory();
        public Journal Journal { get; set; } = new Journal();
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Oil { get; set; } = Survival.LanternOilMax;
        /// <summary>Null in characters made before callings existed.</summary>
        public CallingId? Calling { get; set; }
        public double Food { get; set; } = 80;
        public double Sated { get; set; }
        /// <summary>Terms agreed with each trader, by the trader's id.</summary>
        public Dictionary<string, Deal> Deals { get; set; } = new Dictionary<string, Deal>();
    }

    /// <summary>Everything kept about the world.</summary>
    public sealed class WorldSave
    {
        public double Time { get; set; }
        public int Day { get; set; } = 1;
        public int Stage { get; set; }
        public Weather Weather { get; set; }
        /// <summary>Coin that each trader has left on this day.</summary>
        public Dictionary<string, int> Purses { get; set; } = new Dictionary<string, int>();
        /// <summary>Gathered places by number, and seconds until each grows back.</summary>
        public List<KeyValuePair<int, int>> Taken { get; set; } = new List<KeyValuePair<int, int>>();
    }

    /// <summary>
    /// Where saves are kept. Loading may take time and finish on another thread: the server picks the result up at
    /// the start of a tick.
    /// </summary>
    public interface IPersistence
    {
        /// <summary>Null when nobody has this token.</summary>
        Task<CharacterSave?> LoadCharacterAsync(string token);
        void SaveCharacter(string token, CharacterSave character);
        void SaveWorld(WorldSave world);
    }
}

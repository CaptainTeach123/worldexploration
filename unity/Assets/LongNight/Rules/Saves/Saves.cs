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
        /// <summary>What a Professor has left for spells, and whether she has been far enough from the city to be filled on coming back.</summary>
        public double Mana { get; set; } = Healing.ManaMax;
        public bool HasRoamed { get; set; }
        /// <summary>Terms agreed with each trader, by the trader's id.</summary>
        public Dictionary<string, Deal> Deals { get; set; } = new Dictionary<string, Deal>();
        /// <summary>Trophies, and what they remember.</summary>
        public CharmSave Charm { get; set; } = new CharmSave();
        /// <summary>Beasts met, and whether a fire has held one off for a night already.</summary>
        public int Encounters { get; set; }
        public bool WasSheltered { get; set; }
        /// <summary>Packs that have come at them, what they have been told of packs, the waves of this night that they have had, and seconds until the next one.</summary>
        public int PacksMet { get; set; }
        public int PackLessons { get; set; }
        public int Waves { get; set; }
        public double WaveWait { get; set; }
        /// <summary>Dawns seen.</summary>
        public int Dawns { get; set; }
        /// <summary>Seconds that they have already lain dying, and what brought them down. Null for anybody on their feet.</summary>
        public double? DownFor { get; set; }
        public CreatureKind? Foe { get; set; }
        public string? FoeBlow { get; set; }
        /// <summary>
        /// Set once the character is dead for good. Everything else is gone then, and the server lets nobody in with
        /// this save. Keep it in place of the character: deleting it would let the token begin again unnoticed.
        /// </summary>
        public DeathReport? Death { get; set; }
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
        /// <summary>Null in worlds from before there were hunts.</summary>
        public HuntSave? Hunt { get; set; }
        public List<Grave> Graves { get; } = new List<Grave>();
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

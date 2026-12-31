#nullable enable
namespace LongNight.Rules
{
    /// <summary>Somebody in town, as they are now.</summary>
    public sealed class Townsperson
    {
        internal Townsperson(int id, PersonInfo info, double y, double wait)
        {
            Id = id; Info = info; X = info.X; Y = y; Z = info.Z; Yaw = info.Yaw; FacingWhenIdle = info.Yaw; Wait = wait; Purse = info.Shop is ShopId shop ? Shops.PurseOf(shop) : Prices.DailyPurse;
        }

        public int Id { get; }
        public PersonInfo Info { get; }
        public double X { get; internal set; }
        public double Y { get; internal set; }
        public double Z { get; internal set; }
        public double Yaw { get; internal set; }
        public double Speed { get; internal set; }
        /// <summary>What they do with their hands, one of <see cref="Pastime"/>, or "move" while they walk or do nothing in particular.</summary>
        public string Act { get; private set; } = "move";
        /// <summary>When that began. Zero when it does not matter.</summary>
        internal double ActSince { get; private set; }
        /// <summary>What they carry, one of <see cref="TownProp"/>, or null.</summary>
        public string? Prop { get; internal set; }
        internal void Play(string act, double now) { if (act == Act) return; Act = act; ActSince = now; }

        /// <summary>Behind a door, and so nowhere to be seen.</summary>
        public bool Indoors { get; internal set; }

        /// <summary>Coin that a trader will still spend on <see cref="PurseDay"/>.</summary>
        internal int Purse { get; set; }
        internal int PurseDay { get; set; }

        internal GroundPoint? Goal { get; set; }
        /// <summary>Seconds until they think of somewhere to go.</summary>
        internal double Wait { get; set; }
        internal double TurnSpeed { get; set; }
        internal double FacingWhenIdle { get; set; }
        /// <summary>Seconds for which something has stood in the way.</summary>
        internal double Stuck { get; set; }
        /// <summary>Speaking until this time.</summary>
        internal double TalkUntil { get; set; }
        /// <summary>The player they speak to.</summary>
        internal int TalkTo { get; set; }
    }
}

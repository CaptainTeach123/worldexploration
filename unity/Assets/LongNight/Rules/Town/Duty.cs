#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Something that changes the town when it is done.</summary>
    internal enum Chore { None, LightLamp, DouseLamp, OpenShutters, CloseShutters, SetUpStall, PackStall, OpenShop, CloseShop }

    /// <summary>
    /// Names of what people do with their hands, sent as <see cref="EntityState.Animation"/>. Whoever draws them may
    /// fall back on standing for a name that it does not know. While somebody walks the name is "move".
    /// </summary>
    public static class Pastime
    {
        public const string Stand = "stand", Talk = "talk", Trade = "trade", Hammer = "hammer", Grind = "grind", Wipe = "wipe", Guard = "guard", Pray = "pray", Preach = "preach", Warm = "warm",
            Light = "light", Douse = "douse", Sweep = "sweep", Draw = "draw", Pour = "pour", Load = "load", Dig = "dig", Buy = "buy", Eat = "eat", Drink = "drink", Argue = "argue", Read = "read",
            Mourn = "mourn", Unpack = "unpack", Pack = "pack", Shutter = "shutter", Play = "play", Look = "look", Knock = "knock";

        public static readonly IReadOnlyList<string> All = new[]
        {
            Stand, Talk, Trade, Hammer, Grind, Wipe, Guard, Pray, Preach, Warm, Light, Douse, Sweep, Draw, Pour, Load, Dig, Buy, Eat, Drink, Argue, Read, Mourn, Unpack, Pack, Shutter, Play, Look, Knock,
        };
    }

    /// <summary>What people carry in town, sent as <see cref="EntityState.Prop"/>.</summary>
    public static class TownProp
    {
        public const string Pole = "lamp_pole", Broom = "broom", Buckets = "buckets", Shovel = "shovel", Handcart = "handcart", Crate = "crate", Barrel = "barrel", Halberd = "halberd",
            WatchLight = "watch_light", Book = "book", Bread = "bread", Mug = "mug", Basket = "basket", Flowers = "flowers", Hoop = "hoop";

        public static readonly IReadOnlyList<string> All = new[] { Pole, Broom, Buckets, Shovel, Handcart, Crate, Barrel, Halberd, WatchLight, Book, Bread, Mug, Basket, Flowers, Hoop };
    }

    /// <summary>One thing to do in one place.</summary>
    internal sealed class Stop
    {
        public Stop(GroundPoint at, double yaw, string act, double seconds, Chore chore = Chore.None, int of = -1) { At = at; Yaw = yaw; Act = act; Seconds = seconds; Chore = chore; Of = of; }

        public GroundPoint At { get; }
        /// <summary>The way they face while they do it.</summary>
        public double Yaw { get; }
        public string Act { get; }
        /// <summary>How long it takes. Not a length of the day: a lamp takes as long to light in a short dusk as in a long one.</summary>
        public double Seconds { get; }
        public Chore Chore { get; }
        /// <summary>Number of the lamp, house, stall or shop that the chore is about.</summary>
        public int Of { get; }
        /// <summary>What they carry on the way here. Null for whatever the duty says.</summary>
        public string? Prop { get; set; }
        /// <summary>A shop to go into from here. See TownFolk.Traders.cs.</summary>
        public ShopRoom? Visit { get; set; }
        /// <summary>Said aloud on arrival, one of these each time.</summary>
        public IReadOnlyList<string>? Calls { get; set; }
    }

    /// <summary>What somebody does from one hour until the next duty begins.</summary>
    internal sealed class Duty
    {
        public Duty(Hour from, IReadOnlyList<Stop> stops) { From = from; Stops = stops; }

        public Hour From { get; }
        /// <summary>In this order. None at all means to be at home.</summary>
        public IReadOnlyList<Stop> Stops { get; }
        public bool IsHome => Stops.Count == 0;
        /// <summary>Begins again after the last stop. Otherwise they stay there.</summary>
        public bool Loops { get; set; }
        /// <summary>Every stop is seen to before the next duty begins, however late it gets.</summary>
        public bool MustFinish { get; set; }
        /// <summary>Stays until somebody else has come to stand here, or for a while at most.</summary>
        public bool AwaitsRelief { get; set; }
        /// <summary>Walking speed.</summary>
        public double Speed { get; set; } = 1.15;
        public string? Prop { get; set; }
    }

    /// <summary>Somebody's whole day, in order. The last duty lasts until the first one of the next morning.</summary>
    internal sealed class Timetable
    {
        public Timetable(PersonInfo who, HouseDoor? home, Duty[] duties)
        {
            Who = who; Home = home;
            // In the order of a day that begins at first light, however they were written down.
            System.Array.Sort(duties, (a, b) => a.From.Part != b.From.Part ? a.From.Part.CompareTo(b.From.Part) : a.From.Share.CompareTo(b.From.Share));
            Duties = duties;
        }

        public PersonInfo Who { get; }
        /// <summary>Null for those who never go indoors.</summary>
        public HouseDoor? Home { get; }
        public IReadOnlyList<Duty> Duties { get; }
        /// <summary>Set for those who keep a shop or go from one to the next.</summary>
        public ShopRole? Shop { get; set; }
        /// <summary>Set for whoever serves in a workshop that is open to the street, and goes about like everybody else.</summary>
        public ShopRoom? Workshop { get; set; }

        /// <summary>The duty of this moment.</summary>
        public int At(double seconds, DayCycle cycle)
        {
            int now = Duties.Count - 1;
            for (int i = 0; i < Duties.Count; i++) if (Duties[i].From.In(cycle) <= seconds) now = i;
            return now;
        }
    }
}

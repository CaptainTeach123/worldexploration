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

        // In the street, alone or with somebody. Whatever two do together has a name for each of them: one half, and the other.
        public const string Greet = "greet", Hail = "hail", Converse = "converse", Answer = "answer", Haggle = "haggle", Bargain = "bargain", Whisper = "whisper", Overhear = "overhear",
            Comfort = "comfort", Weep = "weep", Give = "give", Take = "take", Lean = "lean", Sit = "sit", Beg = "beg", Kneel = "kneel",
            Cough = "cough", Cross = "cross", LookUp = "look_up", Wait = "wait", Shrug = "shrug", Stretch = "stretch", Yawn = "yawn", RubHands = "rub_hands",
            Stamp = "stamp", Point = "point", Scratch = "scratch", Swat = "swat", CountCoins = "count_coins", Peer = "peer", Slops = "slops", CallOut = "call_out",
            Toll = "toll", Cense = "cense", Scrub = "scrub", HangWashing = "hang_washing", Chop = "chop", Nail = "nail", Saw = "saw", BoardUp = "board_up",
            Jeer = "jeer";

        public static readonly IReadOnlyList<string> All = new[]
        {
            Stand, Talk, Trade, Hammer, Grind, Wipe, Guard, Pray, Preach, Warm, Light, Douse, Sweep, Draw, Pour, Load, Dig, Buy, Eat, Drink, Argue, Read, Mourn, Unpack, Pack, Shutter, Play, Look, Knock,
            Greet, Hail, Converse, Answer, Haggle, Bargain, Whisper, Overhear, Comfort, Weep, Give, Take, Lean, Sit, Beg, Kneel, Cough, Cross, LookUp, Wait, Shrug, Stretch, Yawn, RubHands, Stamp, Point, Scratch, Swat, CountCoins, Peer, Slops, CallOut, Toll, Cense, Scrub, HangWashing, Chop, Nail, Saw, BoardUp, Jeer,
        };

        /// <summary>The other half of something that two do together, or the same act.</summary>
        public static string HalfOf(string act) => act switch { Converse => Answer, Haggle => Bargain, Whisper => Overhear, Comfort => Weep, Give => Take, Answer => Converse, Bargain => Haggle, Overhear => Whisper, Weep => Comfort, Take => Give, _ => act };
    }

    /// <summary>What people carry in town, sent as <see cref="EntityState.Prop"/>.</summary>
    public static class TownProp
    {
        public const string Pole = "lamp_pole", Broom = "broom", Buckets = "buckets", Shovel = "shovel", Handcart = "handcart", Crate = "crate", Barrel = "barrel", Halberd = "halberd",
            WatchLight = "watch_light", Book = "book", Bread = "bread", Mug = "mug", Basket = "basket", Flowers = "flowers", Hoop = "hoop",
            Cane = "cane", Cross = "procession_cross", Bowl = "bowl", HandBell = "hand_bell", Censer = "censer", Chain = "chain", Bundle = "bundle", Sack = "sack", Infant = "infant",
            CoffinRight = "coffin_right", CoffinLeft = "coffin_left", Hamper = "hamper", HamperEnd = "hamper_end";

        public static readonly IReadOnlyList<string> All = new[] { Pole, Broom, Buckets, Shovel, Handcart, Crate, Barrel, Halberd, WatchLight, Book, Bread, Mug, Basket, Flowers, Hoop, Cane, Cross, Bowl, HandBell, Censer, Chain, Bundle, Sack, Infant, CoffinRight, CoffinLeft, Hamper, HamperEnd };

        /// <summary>Held by one who helps, and shown by another.</summary>
        public static bool IsShare(string prop) => prop == CoffinRight || prop == CoffinLeft || prop == HamperEnd;
    }

    /// <summary>
    /// Where four stand under a coffin, from its middle. Those on its left carry it on the right shoulder. The coffin itself is a thing of
    /// its own, whose place the crowd knows. See <see cref="StreetCrowd.TryCoffin"/>.
    /// </summary>
    internal static class Bier { public const double Side = 0.40, Along = 0.62, Shoulder = 1.45; }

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
        /// <summary>
        /// Somebody whom they meet here. Whoever comes first waits and looks round. Then both begin at the same moment, each with their own
        /// half of the act. Whoever is left waiting too long shrugs.
        /// </summary>
        public string? With { get; set; }
        /// <summary>Cries the news of the day instead of a line of <see cref="Calls"/>.</summary>
        public bool IsNews { get; set; }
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

        /// <summary>Other days of the same person, which take turns with this one. The lamps, shutters and stalls of all of them are the same.</summary>
        public IReadOnlyList<Timetable> OtherDays { get; internal set; } = System.Array.Empty<Timetable>();
        /// <summary>What they do in the rain, and in a storm. Null when it is no matter to them.</summary>
        public Timetable? InRain { get; internal set; }
        public Timetable? InStorm { get; internal set; }

        /// <summary>This one and all the others.</summary>
        internal IEnumerable<Timetable> All { get { yield return this; foreach (Timetable t in OtherDays) yield return t; if (InRain != null) yield return InRain; if (InStorm != null) yield return InStorm; } }

        /// <summary>The day that belongs to a number and a weather.</summary>
        public Timetable For(int day, Weather weather)
        {
            if (weather == Weather.Storm && InStorm != null) return InStorm;
            if ((weather == Weather.Rain || weather == Weather.Storm) && InRain != null) return InRain;
            int i = ((day % (OtherDays.Count + 1)) + OtherDays.Count + 1) % (OtherDays.Count + 1);
            return i == 0 ? this : OtherDays[i - 1];
        }

        /// <summary>The duty of this moment.</summary>
        public int At(double seconds, DayCycle cycle)
        {
            int now = Duties.Count - 1;
            for (int i = 0; i < Duties.Count; i++) if (Duties[i].From.In(cycle) <= seconds) now = i;
            return now;
        }
    }
}

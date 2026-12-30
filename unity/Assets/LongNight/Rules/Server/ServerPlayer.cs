#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>One traveller, as the server knows them. Kept for a while after a connection drops.</summary>
    internal sealed class ServerPlayer
    {
        private Inventory? _sharedPack;
        private int _sharedVersion = -1;

        public ServerPlayer(int id, string token, string name, CallingId calling, Body body) { Id = id; Token = token; Name = name; CallingId = calling; Calling = Callings.Get(calling); Body = body; }

        public int Id { get; }
        public string Token { get; }
        public string Name { get; set; }
        public CallingId CallingId { get; }
        public Calling Calling { get; }
        /// <summary>Null while the traveller is away.</summary>
        public ClientConnection? Connection { get; set; }
        public double LeftAt { get; set; }
        public bool IsHere => Connection != null;

        public Body Body { get; set; }
        public double Health { get; set; } = 100;
        public bool IsUp => Health > 0;
        public double Oil { get; set; } = Survival.LanternOilMax;
        public bool LanternLit { get; set; }
        /// <summary>Replaced, never changed, because snapshots share it.</summary>
        public WeaponId[] Weapons { get; set; } = System.Array.Empty<WeaponId>();
        public Inventory Pack { get; set; } = new Inventory();
        public Journal Journal { get; set; } = new Journal();
        public double Food { get; set; } = 80;
        public double Sated { get; set; }
        public Dictionary<string, Deal> Deals { get; set; } = new Dictionary<string, Deal>();

        // Commands waiting to be used.
        public Queue<InputCommand> Commands { get; } = new Queue<InputCommand>();
        /// <summary>Sequence of the last command in the queue.</summary>
        public long LastQueued { get; set; }
        public long Acknowledged { get; set; }
        /// <summary>Commands that may still be used. It fills with real time.</summary>
        public int InputBudget { get; set; } = Simulation.InputBudgetMax;
        public Buttons Held { get; set; }

        // Fighting.
        /// <summary>Creatures that this stroke has struck already.</summary>
        public HashSet<int> Struck { get; } = new HashSet<int>();
        public bool HasFired { get; set; }
        public double SilverUntil { get; set; }
        public double LastHurt { get; set; } = -99;
        public double DownSince { get; set; }
        /// <summary>Since the last dawn.</summary>
        public int TimesFallen { get; set; }
        /// <summary>Health that a bandage or a meal will still give, if nothing strikes them.</summary>
        public double Mending { get; set; }
        /// <summary>Health that they could still win back.</summary>
        public OwedHealth Owed;
        /// <summary>Where the present stroke began. A lunge may carry them past what it was aimed at.</summary>
        public double StrokeX { get; set; }
        public double StrokeZ { get; set; }
        /// <summary>What struck them last.</summary>
        public CreatureKind? Foe { get; set; }
        public string? FoeBlow { get; set; }
        /// <summary>Dawns seen alive and present.</summary>
        public int Dawns { get; set; }
        /// <summary>Beasts met so far. The first is met more gently, and the first few with advice.</summary>
        public int Encounters { get; set; }
        /// <summary>A fire has kept their first hunt away for a night. It will not do so again.</summary>
        public bool WasSheltered { get; set; }
        /// <summary>They have been told in this fight that they may run.</summary>
        public bool WasToldToRun { get; set; }
        public CharmState Charm { get; set; } = new CharmState();
        /// <summary>A trader dealt with from afar, and from where. Zero for none.</summary>
        public int FarTrader { get; set; }
        public GroundPoint FarFrom { get; set; }
        /// <summary>The trader whose goods they looked at or dealt in last, and for how long he keeps to his counter for that.</summary>
        public int Dealing { get; set; }
        public double DealingUntil { get; set; }

        // What they are busy with.
        /// <summary>The companion being raised, or 0.</summary>
        public int Reviving { get; set; }
        public double ReviveTime { get; set; }
        public double NextUse { get; set; }
        public RecipeId? Cooking { get; set; }
        public double CookingTime { get; set; }

        /// <summary>Waits for the morning by a fire. See GameServer.Rest.cs.</summary>
        public bool IsResting { get; set; }
        public double StillFor { get; set; }

        public double NextNoise { get; set; }
        public Region? Region { get; set; }
        public HashSet<string> Greeted { get; } = new HashSet<string>();
        /// <summary>News that they have been told, and by whom.</summary>
        public HashSet<string> Heard { get; } = new HashSet<string>();
        /// <summary>The state of the town that they were last sent, and when.</summary>
        public int TownVersion { get; set; }
        public double TownSentAt { get; set; } = -99;
        /// <summary>How often they have spoken with each person.</summary>
        public Dictionary<string, int> TimesSpoken { get; } = new Dictionary<string, int>();

        /// <summary>A copy of the pack to send. Made again only when something has changed.</summary>
        public Inventory SharedPack()
        {
            if (_sharedPack != null && _sharedVersion == Pack.Version) return _sharedPack;
            _sharedVersion = Pack.Version;
            return _sharedPack = new Inventory(Pack);
        }

        public double DistanceTo(double x, double z) => GameMath.Distance(Body.X, Body.Z, x, z);
    }
}

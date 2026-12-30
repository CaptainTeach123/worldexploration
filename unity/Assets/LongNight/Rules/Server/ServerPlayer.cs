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

        // What they are busy with.
        /// <summary>The companion being raised, or 0.</summary>
        public int Reviving { get; set; }
        public double ReviveTime { get; set; }
        public double NextUse { get; set; }
        public RecipeId? Cooking { get; set; }
        public double CookingTime { get; set; }
        /// <summary>The last fire that they lit or fed, or 0. They wake beside it.</summary>
        public int CampFire { get; set; }

        public double NextNoise { get; set; }
        public Region? Region { get; set; }
        public HashSet<string> Greeted { get; } = new HashSet<string>();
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

#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum EntityKind { Player, Npc, Hound, Warden, Voice, Fire, Ward, Tripwire, Gather, Clue, Bolt }

    /// <summary>What everyone nearby is told about one thing. Fields that do not apply are null.</summary>
    public struct EntityState
    {
        public int Id;
        public EntityKind Kind;
        public double X, Y, Z, Yaw;
        /// <summary>Animation or behaviour.</summary>
        public string Animation;
        /// <summary>Seconds since it began, so that every client shows the same moment.</summary>
        public double AnimationTime;
        /// <summary>Speed over the ground.</summary>
        public double? Speed;
        /// <summary>Health as a share of full health.</summary>
        public double? Health;
        /// <summary>1 for a lit lantern, or the share of fuel left in a fire.</summary>
        public double? Light;
        /// <summary>A person's name, or what can be gathered or read here.</summary>
        public string? Name;
        public WeaponId? Weapon;
        /// <summary>Picks an appearance.</summary>
        public int? Look;
        public CallingId? Calling;
    }

    /// <summary>What a player is told about themselves. It holds everything that prediction needs.</summary>
    public sealed class SelfState
    {
        internal SelfState(int id, long acknowledged, Body body, IReadOnlyList<WeaponId> weapons, Inventory pack)
        {
            Id = id; Acknowledged = acknowledged; Body = body; Weapons = weapons; Pack = pack;
        }

        public int Id { get; }
        /// <summary>The last command that the server has used.</summary>
        public long Acknowledged { get; }
        /// <summary>A copy, which the client may step forward.</summary>
        public Body Body { get; }
        public IReadOnlyList<WeaponId> Weapons { get; }
        public Inventory Pack { get; }
        public double Health { get; internal set; }
        public double Oil { get; internal set; }
        public bool LanternLit { get; internal set; }
        /// <summary>Belly, from 0 to 100.</summary>
        public double Food { get; internal set; }
        /// <summary>Seconds for which a good meal still holds hunger off.</summary>
        public int Sated { get; internal set; }
        /// <summary>Progress of a pot on the fire, from 0 to 1. Null when there is none.</summary>
        public double? Cooking { get; internal set; }
    }

    public readonly struct WorldState
    {
        public readonly double Time;
        public readonly int Day;
        public readonly Weather Weather;
        public readonly double Wetness;
        public readonly bool GateOpen;

        internal WorldState(double time, int day, Weather weather, double wetness, bool gateOpen) { Time = time; Day = day; Weather = weather; Wetness = wetness; GateOpen = gateOpen; }
    }

    /// <summary>One line of the company list. Companions are shown however far away they are.</summary>
    public readonly struct PartyMember
    {
        public readonly int Id;
        public readonly string Name;
        public readonly CallingId Calling;
        public readonly double Health;
        public readonly int X, Z;
        public readonly bool Down;

        internal PartyMember(int id, string name, CallingId calling, double health, int x, int z, bool down) { Id = id; Name = name; Calling = calling; Health = health; X = x; Z = z; Down = down; }
    }
}

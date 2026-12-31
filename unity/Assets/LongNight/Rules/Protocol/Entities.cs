#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum EntityKind
    {
        Player, Npc, Hound, Warden, Voice, Fire, Ward, Tripwire, Gather, Clue, Bolt, Marrow, Saint,
        /// <summary>Something that a coming beast has left beside the road. Its name is that of the beast.</summary>
        Sign,
        Grave,
        /// <summary>What three of the trophies put into the world.</summary>
        Reeds, Grove, Echo,
        /// <summary>The demons of the night, and what they leave on the ground. Snuffer, Gleaner, Sexton and Find are not built yet.</summary>
        Ribling, Snuffer, Gleaner, Reeve, Sexton, Find,
        /// <summary>A shade that walks and speaks like a person. See <see cref="FiendNature.KindOf"/>.</summary>
        Murmur,
        /// <summary>The hook of a Veteran while it is out. <see cref="EntityState.Look"/> is the player at the other end of the chain, and <see cref="EntityState.Target"/> whom it has hold of, or 0.</summary>
        Hook,
    }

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
        /// <summary>What somebody in town carries: one of <see cref="TownProp"/>, or null.</summary>
        public string? Prop;
        public CallingId? Calling;
        /// <summary>Only for beasts: 0, 1 or 2, as it weakens.</summary>
        public int? Manner;
        /// <summary>Only for beasts: the player whom it looks at, or 0.</summary>
        public int? Target;
        /// <summary>Only for beasts: its weakness has been used and still counts, so it should look dried out or stripped.</summary>
        public bool Bare;
        /// <summary>Only for Professors. While she changes it, this is still the old one, and <see cref="Animation"/> tells of the change.</summary>
        public AuraKind? Aura;
        /// <summary>Only for whatever hunts: what can be seen that it suffers from.</summary>
        public Ail Ails;
        /// <summary>How the thing in the hand shines, in bits: edge, qualities, name. 0 for a plain one.</summary>
        public int Gleam;
        /// <summary>How fast the present act runs, to the hundredth. Null for the usual pace.</summary>
        public double? Tempo;
        /// <summary>Only for Professors whose aura does not reach as far as usual: metres.</summary>
        public double? Reach;
    }

    /// <summary>What a player is told about themselves. It holds everything that prediction needs.</summary>
    public sealed class SelfState
    {
        internal SelfState(int id, long acknowledged, Body body, IReadOnlyList<WeaponId> weapons, Inventory pack)
        {
            Id = id; Acknowledged = acknowledged; Body = body; Weapons = weapons; Pack = pack; MaxHealth = Callings.Get(body.Calling).Health;
        }

        public int Id { get; }
        /// <summary>The last command that the server has used.</summary>
        public long Acknowledged { get; }
        /// <summary>A copy, which the client may step forward.</summary>
        public Body Body { get; }
        public IReadOnlyList<WeaponId> Weapons { get; }
        public Inventory Pack { get; }
        public double Health { get; internal set; }
        /// <summary>Full health and full breath, which are not the same for every calling.</summary>
        public double MaxHealth { get; internal set; }
        public double MaxStamina => Callings.Get(Body.Calling).Breath;
        /// <summary>What a Professor has left for spells, and the most that she can have. Zero for everybody else.</summary>
        public double Mana { get; internal set; }
        public double MaxMana => Callings.Get(Body.Calling).Mana;
        /// <summary>Null for everybody but a Professor.</summary>
        public AuraKind? Aura => Body.Calling == CallingId.Professor ? Body.Aura : (AuraKind?)null;
        /// <summary>Seconds until she can cast again, or until a Veteran can shoot his hook again, and until her aura can change again.</summary>
        public double SpellWait { get; internal set; }
        public double AuraWait { get; internal set; }
        /// <summary>Whether they have a hook on a chain. <see cref="SpellWait"/> is its wait then.</summary>
        public bool HasHook => Callings.Get(Body.Calling).HasHook;
        /// <summary>How many spells and changes of aura the server has answered on this visit, refused ones too. Prediction needs it.</summary>
        public int Answered { get; internal set; }
        /// <summary>What the whole company has learned so far.</summary>
        public int Experience { get; internal set; }
        public double Oil { get; internal set; }
        public bool LanternLit { get; internal set; }
        /// <summary>Something has whispered to them, and their lantern burns low for a while.</summary>
        public bool IsDim { get; internal set; }
        /// <summary>Belly, from 0 to 100.</summary>
        public double Food { get; internal set; }
        /// <summary>Seconds for which a good meal still holds hunger off.</summary>
        public int Sated { get; internal set; }
        /// <summary>Progress of a pot on the fire, from 0 to 1. Null when there is none.</summary>
        public double? Cooking { get; internal set; }
        /// <summary>Health that striking back would still win.</summary>
        public double Owed { get; internal set; }
        /// <summary>Health that a bandage or a meal will still give, unless a blow lands first.</summary>
        public double Mending { get; internal set; }
        /// <summary>Seconds until death for the fallen, or null.</summary>
        public double? TimeLeft { get; internal set; }
        /// <summary>Trophies owned, and those that are worn, in the order of the slots.</summary>
        public IReadOnlyList<OwnedTrophy> Trophies { get; internal set; } = System.Array.Empty<OwnedTrophy>();
        public IReadOnlyList<TrophyId> Worn { get; internal set; } = System.Array.Empty<TrophyId>();
        /// <summary>Worn trophies that can be called on.</summary>
        public IReadOnlyList<RiteState> Rites { get; internal set; } = System.Array.Empty<RiteState>();
        /// <summary>Something stands between them and the next killing blow.</summary>
        public bool IsSpared { get; internal set; }
        /// <summary>Beasts overlook them for now.</summary>
        public bool IsOverlooked { get; internal set; }
        /// <summary>The clause is invoked: any blow that wounds them kills.</summary>
        public bool IsUnderPact { get; internal set; }
        /// <summary>At rest by a fire. The hours go by quickly when everybody is.</summary>
        public bool IsResting { get; internal set; }
        /// <summary>Where beasts are, to the nearest metre. Null for anybody who cannot read tracks.</summary>
        public IReadOnlyList<GroundPoint>? Tracks { get; internal set; }
    }

    public readonly struct WorldState
    {
        public readonly double Time;
        public readonly int Day;
        public readonly Weather Weather;
        public readonly double Wetness;
        public readonly bool GateOpen;

        /// <summary>How quiet the animals have fallen, from 0 to 1, because something is coming.</summary>
        public readonly double Hush;

        internal WorldState(double time, int day, Weather weather, double wetness, bool gateOpen, double hush) { Hush = hush; Time = time; Day = day; Weather = weather; Wetness = wetness; GateOpen = gateOpen; }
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
        /// <summary>A Professor who heals no more.</summary>
        public readonly bool Closed;
        /// <summary>A pack has chosen them.</summary>
        public readonly bool Chosen;

        internal PartyMember(int id, string name, CallingId calling, double health, int x, int z, bool down, bool closed = false, bool chosen = false) { Id = id; Name = name; Calling = calling; Health = health; X = x; Z = z; Down = down; Closed = closed; Chosen = chosen; }
    }
}

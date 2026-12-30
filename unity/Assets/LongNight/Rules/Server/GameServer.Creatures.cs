#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // The world as beasts see it, and what others may ask of them.
    public sealed partial class GameServer : ICreatureWorld
    {
        /// <summary>Whoever is nearer than this belongs to the company that a beast faces.</summary>
        internal const double CompanyRadius = 130;
        /// <summary>Beyond this nobody could perceive a beast, and the hunt is over.</summary>
        private const double ActiveDistance = 190;
        private const double MireRadius = 6;
        /// <summary>How far away something that is used reaches a beast.</summary>
        private const double OfferReach = 26;
        private const int DirectorEvery = 15;
        private const double NoiseLasts = 0.5;

        /// <summary>For beasts alone, so that nothing they do changes the weather or the town.</summary>
        private readonly Rng _huntRandom;
        private readonly bool _hunts;
        private readonly List<Prey> _prey = new List<Prey>(), _preyPool = new List<Prey>();
        private readonly List<NoiseMade> _noises = new List<NoiseMade>();
        private readonly PathFinder _paths = new PathFinder();

        internal Director Director { get; }

        DayPhase ICreatureWorld.Phase => Clock.Phase;
        double ICreatureWorld.Ambient => Clock.Light * 0.9 + 0.08;
        Rng ICreatureWorld.Random => _huntRandom;
        IReadOnlyList<Prey> ICreatureWorld.Prey => _prey;
        IReadOnlyList<NoiseMade> ICreatureWorld.Noises => _noises;
        PathFinder ICreatureWorld.Paths => _paths;
        bool ICreatureWorld.IsSanctuary(double x, double z) => Map.IsSanctuary(x, z);
        bool ICreatureWorld.IsRiver(double x, double z) => Map.Terrain.IsInRiver(x, z);
        bool ICreatureWorld.IsMired(double x, double z) => ThingNear(EntityKind.Reeds, x, z, MireRadius) != null || _charms.IsBriared(x, z);
        /// <summary>In the river itself, and not on the bridge over it.</summary>
        private bool IsWater(double x, double z) => Map.Terrain.IsInRiver(x, z) && !Map.Terrain.Bridge.Covers(x, z);
        /// <summary>Between the bridge and the water below it, where nobody can step from the one to the other.</summary>
        internal bool IsBridgeEdge(double fromX, double fromZ, double x, double z) => Map.Terrain.Bridge.Covers(fromX, fromZ) != Map.Terrain.Bridge.Covers(x, z) && (IsWater(fromX, fromZ) || IsWater(x, z));
        void ICreatureWorld.Say(Beast beast, string name, string text) => Tell(new SayEvent(beast.Id, name, text), beast.X, beast.Z);
        void ICreatureWorld.Spend(in Ward ward) { if (_things.Find(ward.Id) is Thing t) t.Until = Now - Dt; }

        Ward? ICreatureWorld.WardNear(double x, double z)
        {
            Thing? t = ThingNear(EntityKind.Ward, x, z, Survival.WardRadius);
            return t == null ? (Ward?)null : new Ward(t.Id, t.X, t.Z);
        }

        void ICreatureWorld.Report(Beast beast, BeastDeed deed) => Report(beast, deed);

        private void Report(Beast beast, BeastDeed deed)
        {
            Tell(new BeastEvent(deed, beast.Kind, beast.Id, beast.Manner, GameMath.RoundTo(beast.X), GameMath.RoundTo(beast.Z)), beast.X, beast.Z);
            // Written down at once, so that closing the game does not undo it.
            if (deed == BeastDeed.Meet) { ExplainFight(beast); SaveWorld(); }
            else if (deed == BeastDeed.BreakOff || deed == BeastDeed.Slain) CountMeeting(beast, deed);
        }

        internal Beast BeastOf(CreatureKind kind)
        {
            foreach (Beast b in _beasts) if (b.Kind == kind) return b;
            throw new ArgumentException($"There is no {kind} in this world.", nameof(kind));
        }

        /// <summary>Who took part is forgotten when a night begins or ends, but not in the middle of a fight.</summary>
        private void ClearMusters() { foreach (Beast b in _beasts) if (b.Asleep) b.Muster.Clear(); }

        private void MakeNoise(double x, double z, double loudness, int by) => _noises.Add(new NoiseMade(x, z, loudness, Now, by));

        private void ForgetOldNoises()
        {
            int kept = 0;
            for (int i = 0; i < _noises.Count; i++) if (Now - _noises[i].Time < NoiseLasts) _noises[kept++] = _noises[i];
            _noises.RemoveRange(kept, _noises.Count - kept);
        }

        /// <summary>Fire and felled wood on the Warden's ground are held against the company until morning.</summary>
        private void Offend(double x, double z) { if (BeastOf(CreatureKind.Warden).Home.Contains(x, z)) Director.WasOffended = true; }

        /// <summary>Something was used that a beast may care about. True when one did.</summary>
        internal bool Offer(ServerPlayer p, ItemId item, double reach)
        {
            bool answered = item == ItemId.Bell && HasPacks && RingAt(p);
            if (answered) Toast(p, "Every head comes up, and none of them remembers why it came.");
            foreach (Beast b in _beasts)
            {
                if (b.Asleep || (b.Hidden && b.Kind != CreatureKind.Voice) || p.DistanceTo(b.X, b.Z) > reach) continue;
                string? said = b.Species.Answer(b, item);
                if (said == null) continue;
                answered = true;
                Toast(p, said);
                b.Muster.TookHand(p.Id);
            }
            return answered;
        }

        internal bool IsBeastWithin(double x, double z, double distance)
        {
            foreach (Beast b in _beasts) if (!b.Asleep && b.DistanceTo(x, z) < distance) return true;
            return false;
        }

        internal bool IsAnyoneWithin(double x, double z, double distance) => CountNear(x, z, distance) > 0;

        internal int CountNear(double x, double z, double distance)
        {
            int count = 0;
            foreach (ServerPlayer p in _players) if (p.DistanceTo(x, z) < distance) count++;
            return count;
        }

        /// <summary>Pulling the plug does not take anybody out of a fight at once.</summary>
        private bool IsInTheWorld(ServerPlayer p) => p.IsHere || Now - p.LeftAt < Hunting.Ghost;

        /// <summary>Works out what beasts may know about each player.</summary>
        private void LookAtPrey()
        {
            _prey.Clear();
            int party = 0;
            foreach (ServerPlayer p in _players) if (IsInTheWorld(p)) party++;
            foreach (ServerPlayer p in _players)
            {
                if (!IsInTheWorld(p)) continue;
                Prey q = NextPrey();
                Body b = p.Body;
                q.Id = p.Id; q.Name = p.Name; q.X = b.X; q.Z = b.Z; q.Yaw = b.Yaw; q.Speed = b.Speed;
                q.Health = p.Share; q.Down = !p.IsUp; q.Safe = Map.IsSanctuary(b.X, b.Z);
                q.Light = p.LanternLit ? 0.7 : FireNear(b.X, b.Z, 8) != null ? 0.8 : 0; q.HasLamp = p.LanternLit;
                q.Crouched = (p.Held & Buttons.Crouch) != 0;
                q.Apart = DistanceToCompanion(p); q.Party = party;
                q.IsOverlooked = p.Charm.IsOverlooked; q.IsDecoy = false; q.Y = b.Y; q.IsInWater = IsWater(b.X, b.Z);
                if (_packs.Count > 0) Regard(p, q);
            }
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind != EntityKind.Echo) continue;
                Prey q = NextPrey();
                q.Id = t.Id; q.Name = "Somebody"; q.X = t.X; q.Z = t.Z; q.Yaw = t.Yaw; q.Speed = 1; q.Health = 1; q.Down = q.Safe = q.HasLamp = q.Crouched = q.IsOverlooked = false; q.Light = 0;
                q.Apart = double.PositiveInfinity; q.Party = 1; q.IsDecoy = true; q.Y = t.Y; q.IsInWater = IsWater(t.X, t.Z);
            }
        }

        /// <summary>What only packs ask. The dear part is looked up a few times a second, for one after another.</summary>
        private void Regard(ServerPlayer p, Prey q)
        {
            Body b = p.Body;
            if ((TickCount + p.Id) % 5 == 0 || p.LookedUpAt < Now - 1)
            {
                p.LookedUpAt = Now;
                p.FireGap = FireNear(b.X, b.Z, 10)?.Distance ?? double.PositiveInfinity;
                p.IsWarded = ThingNear(EntityKind.Ward, b.X, b.Z, Survival.WardRadius) != null;
                p.IsMired = ((ICreatureWorld)this).IsMired(b.X, b.Z);
            }
            q.Gaze = p.Aim; q.VelocityX = b.VelocityX; q.VelocityZ = b.VelocityZ; q.Breath = b.Stamina;
            q.IsRaising = p.Reviving != 0; q.IsBusy = p.Reviving != 0 || p.Cooking != null || p.Mending > 0 || b.Action == ActionId.Cast;
            q.IsLit = (p.LanternLit && p.DimUntil < Now) || p.FireGap < 8;
            foreach (ServerPlayer o in _players) if (o != p && o.LanternLit && o.DimUntil < Now && o.DistanceTo(b.X, b.Z) < 6) q.IsLit = true;
            q.WentDark = Now - p.DarkAt < 5; q.HasHealed = Now - p.HealedAt < 6;
            q.IsShadow = p.Casts(AuraKind.Shadow); q.IsHealer = Now - p.HealedAt < 20 || (p.Casts(AuraKind.Mending) && p.Means.MayHeal);
            q.IsSlow = b.Hungry || p.IsMired; q.Frail = Weakness.FrailtyOf(p.FullHealth, p.Calling.Hide);
            q.FireGap = p.FireGap; q.IsWarded = p.IsWarded; q.StaggeredAt = p.StaggeredAt; q.Parting = 0;
            foreach (ServerPlayer o in _players)
            {
                if (o == p || !o.IsHere || !o.IsUp || o.DistanceTo(b.X, b.Z) > q.Apart + 0.01) continue;
                double dx = b.X - o.Body.X, dz = b.Z - o.Body.Z, d = Math.Max(0.1, StableMath.Hypot(dx, dz));
                q.Parting = ((b.VelocityX - o.Body.VelocityX) * dx + (b.VelocityZ - o.Body.VelocityZ) * dz) / d;
            }
        }

        private Prey NextPrey()
        {
            if (_preyPool.Count == _prey.Count) _preyPool.Add(new Prey());
            Prey q = _preyPool[_prey.Count];
            _prey.Add(q);
            return q;
        }

        private double DistanceToCompanion(ServerPlayer p)
        {
            double nearest = double.PositiveInfinity;
            foreach (ServerPlayer q in _players) if (q != p && q.IsHere && q.IsUp) nearest = Math.Min(nearest, p.DistanceTo(q.Body.X, q.Body.Z));
            return nearest;
        }

        private void StepBeasts()
        {
            for (int i = 0; i < _beasts.Count; i++)
            {
                Beast b = _beasts[i];
                if (b.Asleep) continue;
                double near = CountCompany(b, b.Muster, out int hunters);
                if (near > ActiveDistance) { b.Sleep(); continue; }
                // Whoever joins later makes it stronger, but it never grows weaker again.
                double full = b.Species.HealthAgainst(hunters) * (b.IsGentle ? Gentle.Health : 1);
                if (hunters > 0 && full > b.FullHealth) { b.Health *= full / b.FullHealth; b.FullHealth = full; }
                b.Species.Live(b, Dt);
                b.States.Tick(Dt);
                if (b.Asleep) continue;
                KeepApart(b);
                b.Settle(Dt);
                SpringTripwires(b, b.X, b.Y, b.Z);
                if (b.Kind == CreatureKind.Hound && b.Speed > 1 && near < 40 && _huntRandom.Next() < Dt * 0.06) PlaySound("branch", b.X, b.Y, b.Z, 0.7);
            }
        }

        /// <summary>Notes who stands in the fight. Returns the distance to the nearest traveller.</summary>
        private double CountCompany(Beast b, Muster muster, out int hunters)
        {
            double nearest = double.PositiveInfinity;
            hunters = 0;
            if (b.HasMet) muster.Step(Dt);
            foreach (Prey p in _prey)
            {
                if (p.IsDecoy) continue;
                double d = b.DistanceTo(p);
                nearest = Math.Min(nearest, d);
                if (d < CompanyRadius) hunters++;
                if (b.HasMet && d < Hunting.Near) muster.WasNear(p.Id, Dt);
            }
            return nearest;
        }

        /// <summary>Bodies do not share a place, so jaws and blades meet in front of a person and not inside them.</summary>
        private void KeepApart(Beast b)
        {
            // With solid bodies a leap ends against somebody, and the lighter of the two gives way: see PlayerStep.
            if (b.Move != null && b.Move.Lunge > 0 && !HasBodies) return;
            foreach (Prey p in _prey)
            {
                double gap = (b.Species.Radius + Moving.Radius - b.DistanceTo(p)) * (HasBodies ? Bodies.Standing / (Bodies.Standing + Bodies.Great) : 1);
                if (gap > 0 && !p.Down && !p.IsDecoy) b.Shove(b.X - p.X, b.Z - p.Z, Math.Min(gap, 4 * Dt));
            }
        }

        private void SpringTripwires(IFoe b, double x, double y, double z)
        {
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind != EntityKind.Tripwire || t.Sprung || GameMath.Distance(t.X, t.Z, x, z) >= (b.Rank == FoeRank.Small ? 0.9 : 1.7)) continue;
                t.Sprung = true; t.Since = Now; t.Until = Now + 4;
                PlaySound("branch", t.X, t.Y, t.Z, 1);
                PlaySound("bell", t.X, t.Y, t.Z, 0.25);
                ServerPlayer? owner = FindPlayer(t.Owner);
                if (owner != null) Toast(owner, "Bells, out in the dark.");
            }
        }

        /// <summary>Leaves a sign beside the road. False when there is no room for it.</summary>
        internal bool PlaceSign(CreatureKind beast, double x, double z, double yaw)
        {
            if (Map.IsSanctuary(x, z) || Physics.IsBlocked(x, z, 0.5)) return false;
            Thing sign = Place(EntityKind.Sign, x, z);
            sign.Beast = beast; sign.Yaw = yaw; sign.Until = Now + _pace.SignLasts;
            return true;
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // The demons of the night: their thinking and their bodies, and what they leave of it to the rest of the world.
    public sealed partial class GameServer
    {
        /// <summary>A pack thinks at every so many ticks, and not all of them in the same one.</summary>
        internal const int ThinkEvery = 6;
        /// <summary>A pack that swarms within this of somebody has them in a fight.</summary>
        internal const double PackFight = 45;
        /// <summary>A bell is heard by them within so many metres. They forget what they were about for a while, and are deaf to it for longer.</summary>
        private const double BellReach = 18, BellHolds = 2.5, BellDeaf = 20;

        private readonly List<Pack> _packs = new List<Pack>();
        private readonly List<Fiend> _fiends = new List<Fiend>();
        private readonly Crowd _crowd = new Crowd();
        private bool _hasSearched, _wasCalm = true;
        private double _bellDeafUntil;

        internal PackDirector PackDirector { get; }
        internal Turns Turns { get; }
        internal Taunts Taunts { get; }
        internal List<Pack> Packs => _packs;
        internal Rng PackRandom => _packRandom;
        internal IReadOnlyList<Fiend> Fiends => _fiends;
        internal int FiendCount => _fiends.Count;
        /// <summary>First light is near, or there. They begin nothing new.</summary>
        internal bool IsUnrest => PackDirector.IsUnrest;
        /// <summary>Told once of every pack that has ended. For growth, for spoils and for tests.</summary>
        internal Action<PackEnd>? PackEnded { get; set; }

        internal int TakeId() => NextId();
        internal void PutFiend(Fiend f) { f.Pack.Add(f); _fiends.Add(f); _foes.Add(f); }

        private void StepPacks()
        {
            if (!HasPacks) return;
            _hasSearched = false;
            // The first omen of a great beast sends them away, and nothing rises until it is over.
            bool isCalm = Director.IsCalm;
            if (_wasCalm && !isCalm) foreach (Pack k in _packs) if (k.Mind.Current != PackMind.Leave && !k.IsRelentless) k.Mind.Go(PackMind.Silent);
            _wasCalm = isCalm;
            if (_hunts && TickCount % DirectorEvery == 7) PackDirector.Step();
            if (_packs.Count == 0) return;
            Turns.Step();

            for (int i = 0; i < _packs.Count; i++)
            {
                Pack k = _packs[i];
                if ((TickCount + k.Id) % ThinkEvery != 0 || k.Members.Count == 0) continue;
                k.Look();
                if (Clock.Phase == DayPhase.Day) continue;
                k.Mind.Tick(Dt * ThinkEvery);
                // Whichever way a rush comes to nothing, a fire, a border or nobody left to want, whoever was told of it is told that it is over.
                if (k.IsToldToPress && k.Mind.Current != PackMind.Press) Tell(k, PackDeed.Break, null);
                Taunts.Step(k);
                ExplainPack(k);
            }
            for (int i = 0; i < _fiends.Count; i++)
            {
                Fiend f = _fiends[i];
                if ((TickCount + f.Id) % 3 == 0 && !f.Nature.IsLeader) f.LookBack(LookedAtFor(f), Dt * 3);
                f.Step(Dt);
            }
            DragTheHooked();
            KeepBodiesApart();
            for (int i = _fiends.Count - 1; i >= 0; i--)
            {
                Fiend f = _fiends[i];
                f.Settle(Dt);
                if ((TickCount + f.Id) % 3 == 0 && !f.IsGone) SpringTripwires(f, f.X, f.Y, f.Z);
                if (f.IsGone) { TakeAway(f); f.Pack.Members.Remove(f); }
            }
            for (int i = _packs.Count - 1; i >= 0; i--) if (_packs[i].Members.Count == 0) End(_packs[i]);
        }

        private void TakeAway(Fiend f) { _fiends.Remove(f); _foes.Remove(f); Turns.Drop(f); }

        private void End(Pack k)
        {
            _packs.Remove(k);
            // Whether it was slain to the last or has gone: nobody may go on waiting for it.
            if (!k.IsToldGone) Tell(k, PackDeed.Gone, null);
            var end = new PackEnd(k, k.Slain >= k.Size ? PackEnding.Beaten : k.Ending, k.X, k.Z);
            PackDirector.HasEnded(end);
            PackEnded?.Invoke(end);
        }

        /// <summary>One has lost its last health. No demon goes the way of a great beast: it gives no trophy, and saves nothing.</summary>
        internal void Fell(Fiend f, ServerPlayer by, bool isHeavy, HarmKind how)
        {
            Pack k = f.Pack;
            _telegraphs.RemoveAll(t => t.By == f.Id && !t.HasLanded);
            Tell(new FellEvent(f.Id, by.Id, f.Kind, isHeavy, how), f.X, f.Z, Simulation.DemonRadius);
            PlaySound(f.Kind == FiendKind.Ribling ? "growl" : f.Kind == FiendKind.Murmur ? "voice_lost" : "groan", f.X, f.Y + f.Nature.Height * 0.6, f.Z, f.Nature.IsLeader ? 0.9 : 0.35, f.Kind == FiendKind.Ribling ? 1.8 : f.Kind == FiendKind.Murmur ? 0.6 : 0.8);
            TakeAway(f);
            k.Lost(f, !k.IsSpent);
            Taunts.Mourn(k);
        }

        /// <summary>First light burns them, wherever they are, and nobody is struck by one from here on.</summary>
        private void BurnPacks()
        {
            foreach (Pack k in _packs)
            {
                k.Ending = PackEnding.Burnt;
                Tell(k, PackDeed.Burn, null);
                foreach (Fiend f in k.Members) f.Burn(f.Nature.IsLeader ? 0.4 : _packRandom.Range(0, Fiend.BurnSpread));
            }
            Turns.Clear(); Taunts.Clear();
        }

        internal void Tell(Pack k, PackDeed deed, Prey? prey)
        {
            if (deed == PackDeed.Rush) k.IsToldToPress = true; else if (deed != PackDeed.Chosen) k.IsToldToPress = false;
            k.IsToldGone |= deed == PackDeed.Gone || deed == PackDeed.Burn;
            Tell(new PackEvent(deed, k.Id, prey == null || prey.IsDecoy ? 0 : prey.Id, k.Members.Count, GameMath.RoundTo(k.X), GameMath.RoundTo(k.Z)), k.X, k.Z, Simulation.DemonRadius);
        }

        /// <summary>The first time that a pack comes at them it counts as met, and the next one is no longer gentle.</summary>
        internal void HasRushed(Pack k)
        {
            if (k.IsMet) return;
            k.IsMet = true;
            foreach (ServerPlayer p in _players) if (p.IsHere && p.DistanceTo(k.X, k.Z) < Pack.Knows) p.PacksMet++;
        }

        // --- What it asks of the world ---

        /// <summary>One search for a way in a tick, for all of them together. One that finds none takes longest.</summary>
        internal bool MaySearch() { if (_hasSearched) return false; return _hasSearched = true; }

        /// <summary>What is left of its pace on this ground.</summary>
        internal double MireAt(double x, double z)
        {
            if (!_hasMire && TickCount % 15 != 0) return 1;
            _hasMire = false;
            for (int i = 0; i < _things.Count && !_hasMire; i++) _hasMire = _things[i].Kind == EntityKind.Reeds;
            return _hasMire && ((ICreatureWorld)this).IsMired(x, z) ? 0.4 : 1;
        }
        private bool _hasMire;

        /// <summary>
        /// The fires and rings of salt around a pack. A fire with two pieces of wood or more on it keeps them off at seven
        /// metres, and one that burns low at four. So it has to be fed while they go round it.
        /// </summary>
        internal void FindBars(double x, double z, List<PackBar> into)
        {
            into.Clear();
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                bool isFire = t.IsBurning;
                if ((!isFire && t.Kind != EntityKind.Ward) || (t.Until != 0 && Now > t.Until) || GameMath.Distance(t.X, t.Z, x, z) > 50) continue;
                into.Add(new PackBar(t.X, t.Z, isFire ? Survival.FireHolds(t.Fuel / _pace.FireFuelMax) : Survival.WardHolds, isFire));
            }
        }

        /// <summary>From where the great beast of this stretch comes.</summary>
        internal GroundPoint LairNear(double x, double z)
        {
            GroundPoint best = default;
            double least = double.PositiveInfinity;
            foreach (Beast b in _beasts) { double d = GameMath.Distance(b.Home.X, b.Home.Z, x, z); if (d < least) { least = d; best = new GroundPoint(b.Home.X, b.Home.Z); } }
            return best;
        }

        /// <summary>For how many seconds in all it stands still under the eyes of whoever looks at it now, or 0 when nobody does.</summary>
        private double LookedAtFor(Fiend f)
        {
            double most = 0;
            for (int i = 0; i < _prey.Count; i++)
            {
                Prey p = _prey[i];
                if (p.Down || p.IsDecoy) continue;
                double dx = f.X - p.X, dz = f.Z - p.Z;
                if (dx * dx + dz * dz > Pack.LookReach * Pack.LookReach || !p.Sees(f.X, f.Z, Pack.LookAngle)) continue;
                double d = StableMath.Hypot(dx, dz);
                if (d > 5 && !Physics.HasClearLine(p.X, p.Z, f.X, f.Z)) continue;
                most = Math.Max(most, f.Pack.Numbers.Stands * (p.HasLamp && d < 9 ? 1.5 : 1));
            }
            return most;
        }

        // --- Bodies ---

        /// <summary>Whether bodies are solid. The old night was measured without that.</summary>
        internal bool HasBodies => HasPacks;

        private static bool IsBodily(ServerPlayer p) => p.IsUp && p.Body.Action != ActionId.Down && p.Body.Action != ActionId.Dead;

        /// <summary>The true places of all who are near enough to matter to one player in this tick.</summary>
        private Crowd? CrowdAround(ServerPlayer p)
        {
            if (!HasBodies) return null;
            for (double far = Crowd.Reach; ; far *= 0.7) { GatherCrowd(p, far); if (!_crowd.IsTooMuch) return _crowd; }
        }

        private void GatherCrowd(ServerPlayer p, double far)
        {
            _crowd.Clear();
            for (int i = 0; i < _foes.Count; i++)
            {
                IFoe f = _foes[i];
                double dx = f.X - p.Body.X, dz = f.Z - p.Body.Z, reach = far + f.Radius;
                if (dx * dx + dz * dz > reach * reach || !f.IsSolid || !Bodies.AreLevel(f.Y, p.Body.Y)) continue;
                _crowd.Add(new Bulk { Id = f.Id, X = f.X, Z = f.Z, VelocityX = f.VelocityX, VelocityZ = f.VelocityZ, Radius = f.Radius, Weight = f.Weight, Presses = f.Presses });
            }
        }

        /// <summary>How far something can go in a direction before it runs into somebody who stands there.</summary>
        double ICreatureWorld.UntilBody(double x, double z, double yaw, double radius, double metres) => UntilBody(x, z, yaw, radius, metres);
        internal double UntilBody(double x, double z, double yaw, double radius, double metres)
        {
            if (!HasBodies) return metres;
            double s = StableMath.Sin(yaw), c = StableMath.Cos(yaw), reach = radius + Moving.Radius;
            foreach (ServerPlayer p in _players)
            {
                if (!IsBodily(p) || !IsInTheWorld(p)) continue;
                double dx = p.Body.X - x, dz = p.Body.Z - z, along = dx * s + dz * c, aside = dx * c - dz * s;
                if (along <= 0 || Math.Abs(aside) >= reach) continue;
                metres = Math.Min(metres, Math.Max(0, along - Math.Sqrt(reach * reach - aside * aside)));
            }
            return metres;
        }

        /// <summary>
        /// Nobody shares a place with anybody. Each gives way by the weight of the other, over a few steps and never in a
        /// jump. The part of a player is in <see cref="PlayerStep"/>, because it has to be foretold.
        /// </summary>
        private void KeepBodiesApart()
        {
            for (int i = 0; i < _fiends.Count; i++)
            {
                Fiend a = _fiends[i];
                if (!a.IsSolid) continue;
                for (int k = i + 1; k < _fiends.Count; k++) if (_fiends[k].IsSolid) Part(a, _fiends[k]);
                foreach (ServerPlayer p in _players) if (IsBodily(p) && IsInTheWorld(p) && Bodies.AreLevel(a.Y, p.Body.Y)) GiveWay(a, p);
            }
        }

        private static void Part(Fiend a, Fiend b)
        {
            double dx = a.X - b.X, dz = a.Z - b.Z, wanted = a.Nature.Radius + b.Nature.Radius, d2 = dx * dx + dz * dz;
            if (d2 >= wanted * wanted) return;
            double d = Math.Sqrt(d2);
            if (d < 1e-6) { dx = StableMath.Sin(a.Id); dz = StableMath.Cos(a.Id); } else { dx /= d; dz /= d; }
            double over = Math.Min(wanted - d, 0.12), sum = a.Nature.Weight + b.Nature.Weight;
            a.Nudge(dx * over * b.Nature.Weight / sum, dz * over * b.Nature.Weight / sum);
            b.Nudge(-dx * over * a.Nature.Weight / sum, -dz * over * a.Nature.Weight / sum);
            // Whoever is thrown takes along those who stand behind.
            PassOn(a, b, -dx, -dz); PassOn(b, a, dx, dz);
        }

        private static void PassOn(Fiend from, Fiend to, double dx, double dz)
        {
            double into = from.ThrownX * dx + from.ThrownZ * dz;
            if (into < 2.5 || to.Thrown > 1.5 || to.Nature.IsLeader) return;
            to.Shove(dx, dz, Math.Min(0.9, into * 0.09)); to.Trip();
        }

        private static void GiveWay(Fiend f, ServerPlayer p)
        {
            if (!Bodies.GiveWay(p.Body, f.Id, f.X, f.Z, f.Nature.Radius, f.Nature.Weight, out double moveX, out double moveZ, out double throwX, out double throwZ)) return;
            if (throwX != 0 || throwZ != 0)
            {
                // Once for each time that somebody runs into it.
                if (f.Thrown < 1.5) { f.Shove(throwX, throwZ, StableMath.Hypot(throwX, throwZ)); f.Trip(); }
            }
            else if (moveX != 0 || moveZ != 0) f.Nudge(moveX, moveZ);
        }

        // --- What others ask ---

        /// <summary>Whether a pack swarms so near.</summary>
        internal bool IsPackPressing(double x, double z, double distance)
        {
            foreach (Pack k in _packs) if (k.Mind.Current == PackMind.Press && GameMath.Distance(k.X, k.Z, x, z) < distance) return true;
            return false;
        }

        internal bool IsPackWithin(double x, double z, double distance)
        {
            foreach (Fiend f in _fiends) if (GameMath.Distance(f.X, f.Z, x, z) < distance) return true;
            return false;
        }

        private bool IsChosen(ServerPlayer p)
        {
            foreach (Pack k in _packs) if (k.Chosen == p.Id && k.Mind.Current != PackMind.Approach && k.Mind.Current != PackMind.Leave && k.Mind.Current != PackMind.Scatter && k.Mind.Current != PackMind.Silent) return true;
            return false;
        }

        /// <summary>How still the animals are because of them: when they stalk, and entirely in the silence before a rush.</summary>
        private double PackHush
        {
            get
            {
                double hush = 0;
                // In the middle of the noise of another pack nobody would hear that anything has fallen silent.
                foreach (Pack k in _packs) hush = Math.Max(hush, k.Mind.Current == PackMind.Hush ? IsPackPressing(k.X, k.Z, Pack.InEarshot) ? 0 : 1 : k.Mind.Current == PackMind.Stalk || k.Mind.Current == PackMind.Feint ? 0.6 : 0);
                return hush;
            }
        }

        /// <summary>A bell lifts every head. For a moment they do not know what they were about.</summary>
        private bool RingAt(ServerPlayer p)
        {
            if (Now < _bellDeafUntil) return false;
            bool heard = false;
            foreach (Pack k in _packs)
            {
                if (GameMath.Distance(k.X, k.Z, p.Body.X, p.Body.Z) > BellReach || k.Mind.Current == PackMind.Leave) continue;
                heard = true;
                k.HoldsUntil = Math.Max(k.HoldsUntil, Now + BellHolds); k.TiltsUntil = Now + BellHolds; k.Courage -= 0.2; k.Nerve *= 0.5;
                if (k.Mind.Current == PackMind.Press || k.Mind.Current == PackMind.Hush) k.Mind.Go(PackMind.Break);
            }
            if (heard) _bellDeafUntil = Now + BellDeaf;
            return heard;
        }

        // --- What they are told ---

        [Flags]
        internal enum PackLesson { None = 0, Look = 1, Together = 2, Chosen = 4, Push = 8, Fire = 16, Water = 32 }

        private void ExplainPack(Pack k)
        {
            State<Pack> now = k.Mind.Current;
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere || !p.IsUp || p.PacksMet > 2 || p.DistanceTo(k.X, k.Z) > 30 || Now < p.NextLesson) continue;
                if (k.Chosen == p.Id && IsWater(p.Body.X, p.Body.Z)) Teach(p, PackLesson.Water, "The river keeps off only half of them", "What goes on four legs stays on the bank. The shades walk in after you. When none of them is left that can, the rest will go, and others come later.");
                else if (now == PackMind.Stalk && k.Mind.Time > 2) Teach(p, PackLesson.Look, "Something keeps step with you", "They stand still while you look at them, and not for ever. Turn to the ones that matter. With a lantern in your hand they stand longer.");
                else if (now == PackMind.Press && k.Mind.Time > 1.5 && k.Chosen == p.Id) Teach(p, PackLesson.Push, "They push, and you can push back", "Their touch does you no harm, only a blow that you have seen coming. Walk into them, run through them, or {Dodge} out of the ring.");
                else if (now == PackMind.Break && k.Chosen == p.Id && DistanceToCompanion(p) < 60) Teach(p, PackLesson.Chosen, "They have picked you", "The eye beside a name shows whom they want. They will try to walk you away from the others.");
                else if (now == PackMind.Break && DistanceToCompanion(p) < 60) Teach(p, PackLesson.Together, "Stay within a few steps of one another", "Fewer of them dare to strike at somebody who has a friend beside them.");
                else if (k.IsBehindABarOf(p.Id)) Teach(p, PackLesson.Fire, "They will not cross the light", "A fire keeps them off for as long as you feed it. In the end they grow tired of waiting.");
            }
        }

        private void Teach(ServerPlayer p, PackLesson lesson, string title, string text)
        {
            if ((p.PackLessons & lesson) != 0) return;
            p.PackLessons |= lesson; p.NextLesson = Now + 14;
            Advise(p, title, text);
        }
    }
}

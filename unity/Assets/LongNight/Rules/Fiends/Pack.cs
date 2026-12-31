#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>How a pack goes about it. Drawn when it rises.</summary>
    internal enum PackTemper
    {
        /// <summary>They come soon, and stay until it is decided.</summary>
        Hunters,
        /// <summary>They wait long, come from behind, and go back into the dark in between.</summary>
        Stalkers,
        /// <summary>They only come where somebody is weak, take what they can, and are gone.</summary>
        Opportunists,
    }

    /// <summary>How the night of a pack ended.</summary>
    internal enum PackEnding { Beaten, Scattered, LetGo, Bought, Burnt }

    /// <summary>What is known of a pack when it is over. Growth and spoils will hang on this and on nothing else.</summary>
    internal readonly struct PackEnd
    {
        public readonly Pack Pack;
        public readonly PackEnding How;
        public readonly double X, Z;

        public PackEnd(Pack pack, PackEnding how, double x, double z) { Pack = pack; How = how; X = x; Z = z; }

        public int Wave => Pack.Wave;
        public int Step => Pack.Step;
        public int Size => Pack.Size;
        public int Slain => Pack.Slain;
        public bool LeaderSlain => Pack.IsLeaderSlain;
        /// <summary>A small one counts 1 and a leader 3. What was struck from hallowed ground or over a border counts nothing.</summary>
        public double Budget => Pack.Budget;
        public double SlainBudget => Pack.SlainBudget;
        public Muster Muster => Pack.Muster;
    }

    /// <summary>Something that a small one will not cross: the light of a fire, or a ring of salt.</summary>
    internal readonly struct PackBar
    {
        public readonly double X, Z, Radius;
        public readonly bool IsFire;
        public PackBar(double x, double z, double radius, bool isFire) { X = x; Z = z; Radius = radius; IsFire = isFire; }
        public bool Holds(double x, double z) => GameMath.Distance(x, z, X, Z) < Radius;
    }

    /// <summary>
    /// One pack: who belongs to it, what it knows, and what it is about to do. It thinks as one, five times a second, in
    /// <see cref="PackMind"/>. Its members only carry out orders and keep to the rules of their body.
    /// </summary>
    internal sealed class Pack
    {
        /// <summary>It knows nothing of anybody further away.</summary>
        internal const double Knows = 60;
        /// <summary>A pack that swarms within this of another one drowns the silence of it.</summary>
        internal const double InEarshot = 34;
        /// <summary>From how far somebody notices what looks at them, and within what angle of where they look.</summary>
        internal const double LookReach = 14, LookAngle = 0.6;

        private readonly GameServer _world;
        private readonly List<PackBar> _bars = new List<PackBar>();

        public Pack(int id, int step, int wave, PackTemper temper, GameServer world)
        {
            Id = id; Step = step; Wave = wave; Temper = temper; _world = world; Numbers = Depth.Of(step);
            // It never follows further in than one step, and never into the reach of the bells from outside it.
            LeastStep = step <= 1 ? 1 : Math.Max(2, step - 1);
            Courage = 0.6 + 0.1 * step;
            Mind = new StateMachine<Pack>(this, PackMind.Approach);
        }

        public int Id { get; }
        /// <summary>The step of the <see cref="Depth"/> in which it rose, which it keeps.</summary>
        public int Step { get; }
        public int LeastStep { get; }
        public int Wave { get; }
        public DepthNumbers Numbers { get; }
        public PackTemper Temper { get; set; }
        public StateMachine<Pack> Mind { get; }
        public GameServer World => _world;

        public List<Fiend> Members { get; } = new List<Fiend>();
        /// <summary>For whom it rose. A wave of theirs is not over while it lives.</summary>
        public List<int> Group { get; } = new List<int>();
        public Muster Muster { get; } = new Muster();
        public int Size { get; private set; }
        public double Budget { get; private set; }
        public int Slain { get; private set; }
        public double SlainBudget { get; private set; }
        public bool IsLeaderSlain { get; private set; }
        /// <summary>Met by somebody who has never met one.</summary>
        public bool IsGentle { get; set; }
        /// <summary>It has come at somebody.</summary>
        public bool IsMet { get; set; }
        /// <summary>For measuring only, see the shortcut "swarm": it comes at once, and neither tires nor flees until it is dead or the night is over.</summary>
        public bool IsRelentless { get; set; }
        /// <summary>
        /// Of several relentless packs, how many are before it. The first two strike and lean, and the others stand further out
        /// behind them until there is room, or a hundred would want the same four metres. 0 for every other pack.
        /// </summary>
        public int Rank { get { int before = 0; if (IsRelentless) foreach (Pack o in _world.Packs) { if (o == this) break; if (o.IsRelentless) before++; } return before; } }
        /// <summary>False only to measure what pressing is worth: then whoever has no turn just goes round.</summary>
        public bool MayPress { get; set; } = true;
        /// <summary>False only to measure what it is worth that those who wait stand away from the friends of the one they want.</summary>
        public bool MayLure { get; set; } = true;

        /// <summary>Whom it has chosen, since when, and how weak they are.</summary>
        public int Chosen { get; set; }
        public double ChosenAt { get; set; }
        public double Want { get; set; }
        /// <summary>How ready it is to strike, and how much it can still bear. Each from 0 to 1.</summary>
        public double Nerve { get; set; }
        public double Courage { get; set; }
        /// <summary>No blow is begun before then: in the hush, and while they savour something.</summary>
        public double HoldsUntil { get; set; }
        /// <summary>All heads lean to the same side until then.</summary>
        public double TiltsUntil { get; set; }
        public bool Tilts => _world.Now < TiltsUntil;
        /// <summary>Multiplies how long they stand between two bursts.</summary>
        public double Restless { get; set; } = 1;
        /// <summary>The company was told that it is upon them, and not yet that it is no longer.</summary>
        public bool IsToldToPress { get; set; }
        /// <summary>The company was told that it is gone, or burns.</summary>
        public bool IsToldGone { get; set; }
        public PackEnding Ending { get; set; } = PackEnding.LetGo;

        // For use by the mind alone.
        public double NextTilt, Lonely, Opening, Fled, Besieged, Raid, NextChoice, Drift, NextTaunt, UntilLeaves;
        /// <summary>For how long the one whom it wants has stood in the river, where none of those who are left can go.</summary>
        public double Stranded;
        public int Shot, Runner;
        public bool HasRushed, HasSavoured, HasFeinted, WasAtBorder, IsSpent;
        public double RunnerSince;

        public void Add(Fiend f)
        {
            Members.Add(f);
            Size++; Budget += f.Nature.Cost;
        }

        /// <summary>One has been slain. True when it was their leader.</summary>
        public bool Lost(Fiend f, bool counts)
        {
            Members.Remove(f);
            Slain++;
            if (counts) SlainBudget += f.Nature.Cost;
            bool wasLeader = f.Nature.IsLeader;
            IsLeaderSlain |= wasLeader;
            Courage -= wasLeader ? 0.35 : 0.5 / Math.Max(1, Size);
            return wasLeader;
        }

        public Fiend? Leader { get { foreach (Fiend f in Members) if (f.Nature.IsLeader) return f; return null; } }

        /// <summary>Its middle.</summary>
        public double X { get; set; }
        public double Z { get; set; }

        /// <summary>Its middle, and what around it will not be crossed. Before every thought.</summary>
        public void Look()
        {
            double x = 0, z = 0;
            foreach (Fiend f in Members) { x += f.X; z += f.Z; }
            if (Members.Count > 0) { X = x / Members.Count; Z = z / Members.Count; }
            _world.FindBars(X, Z, _bars);
        }

        public IReadOnlyList<PackBar> Bars => _bars;

        public Prey? FindPrey(int id)
        {
            IReadOnlyList<Prey> prey = ((ICreatureWorld)_world).Prey;
            for (int i = 0; i < prey.Count; i++) if (prey[i].Id == id) return prey[i];
            return null;
        }

        /// <summary>Metres to the nearest traveller, whoever it is.</summary>
        public double NearestGap(double x, double z)
        {
            double least = double.PositiveInfinity;
            IReadOnlyList<Prey> prey = ((ICreatureWorld)_world).Prey;
            for (int i = 0; i < prey.Count; i++) if (!prey[i].IsDecoy) least = Math.Min(least, GameMath.Distance(prey[i].X, prey[i].Z, x, z));
            return least;
        }

        /// <summary>Whether one of them may not go to a place. Whoever stands where it should not be may always leave.</summary>
        public bool IsBarred(Fiend f, double x, double z)
        {
            for (int i = 0; i < _bars.Count; i++)
            {
                PackBar b = _bars[i];
                double d = GameMath.Distance(x, z, b.X, b.Z);
                if (d < b.Radius && d < GameMath.Distance(f.X, f.Z, b.X, b.Z)) return true;
            }
            return LeastStep > 1 && Depth.StepAt(x, z) < LeastStep && Depth.StepAt(f.X, f.Z) >= LeastStep;
        }

        /// <summary>Whether a fire or a ring of salt lies between one of them and a place inside it.</summary>
        public bool IsHeldOff(Fiend f, double x, double z)
        {
            for (int i = 0; i < _bars.Count; i++) if (_bars[i].Holds(x, z) && !_bars[i].Holds(f.X, f.Z)) return true;
            return false;
        }

        /// <summary>Moves a place out of whatever they will not cross.</summary>
        public void Unbar(ref double x, ref double z)
        {
            for (int i = 0; i < _bars.Count; i++)
            {
                PackBar b = _bars[i];
                double dx = x - b.X, dz = z - b.Z, d = StableMath.Hypot(dx, dz), wanted = b.Radius + 1;
                if (d >= wanted) continue;
                if (d < 0.01) { dx = X - b.X; dz = Z - b.Z; d = Math.Max(0.01, StableMath.Hypot(dx, dz)); }
                x = b.X + dx / d * wanted; z = b.Z + dz / d * wanted;
            }
        }

        /// <summary>Whether any of them can go into the water.</summary>
        public bool CanWade { get { foreach (Fiend f in Members) if (f.Wades) return true; return false; } }

        public bool IsBehindABarOf(int player) => Chosen == player && FindPrey(player) is Prey p && IsBehindABar(p);
        public bool IsBehindABar(Prey p) => p.IsWarded || (p.FireGap < 7 && IsInside(p.X, p.Z));

        private bool IsInside(double x, double z)
        {
            for (int i = 0; i < _bars.Count; i++) if (GameMath.Distance(x, z, _bars[i].X, _bars[i].Z) < _bars[i].Radius) return true;
            return false;
        }

        /// <summary>Never two neighbours at once.</summary>
        public bool MayBurst(Fiend f)
        {
            foreach (Fiend g in Members) if (g != f && g.Animation == "dart" && GameMath.Distance(f.X, f.Z, g.X, g.Z) < 5) return false;
            return true;
        }

        public void WasHurt(Fiend f, ServerPlayer by, bool isBlow)
        {
            Fled = 0;
            if (isBlow) PackMind.Hurt(this, by);
        }

        public override string ToString() => $"{Temper} {Id} in {Depth.NameOf(Step)}, {Members.Count} of {Size}, {Mind.Current.Name}, nerve {Nerve:F2}, courage {Courage:F2}";
    }
}

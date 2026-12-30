#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The course of a night: three waves with a breath between them, for each group of travellers who keep together, by
    /// how many they are and how deep in the dark. Nothing rises near anybody, on hallowed ground, or while a great beast
    /// is about. When the sun comes everything burns.
    /// </summary>
    internal sealed class PackDirector
    {
        /// <summary>Travellers this near to one another are one group, and so are those between whom others stand.</summary>
        internal const double Together = 40;
        /// <summary>Nothing rises nearer than this to anybody.</summary>
        internal const double Clear = 56, Far = 74;
        internal const int MostAlive = 24, MostInPack = 9, Waves = 3;
        private const double FirstLeast = 8, FirstMost = 20;
        /// <summary>Before first light: no wave rises any more, and then they grow uneasy.</summary>
        internal const double LastWave = 55, Unrest = 27;
        private const double Hour1 = 0.8, Hour2 = 1, Hour3 = 1.15;
        private static readonly double[] Base = { 0, 6, 9, 12, 15 };
        /// <summary>Hunters, stalkers and opportunists, by step.</summary>
        private static readonly double[][] Mixture = { Array.Empty<double>(), new[] { 0.60, 0.30, 0.10 }, new[] { 0.55, 0.25, 0.20 }, new[] { 0.50, 0.25, 0.25 }, new[] { 0.50, 0.20, 0.30 } };

        private readonly GameServer _world;
        private readonly Rng _random;
        private readonly List<List<ServerPlayer>> _groups = new List<List<ServerPlayer>>();
        private readonly Stack<List<ServerPlayer>> _spare = new Stack<List<ServerPlayer>>();
        private double _nightFrom = -1;

        public PackDirector(GameServer world, Rng random) { _world = world; _random = random; }

        /// <summary>The level of the company. A wave may only have more bodies by it, and never stronger ones. The part that lets them grow will set it.</summary>
        public int CompanyLevel { get; set; } = 1;

        private double UntilDawn => (1 - _world.Clock.Time) * _world.Clock.Cycle.Length;
        public bool IsUnrest => _world.Clock.Phase != DayPhase.Night || UntilDawn < Unrest;

        public void BeginPhase(DayPhase phase)
        {
            if (phase != DayPhase.Night) return;
            _nightFrom = _world.Now;
            foreach (ServerPlayer p in _world.Players) { p.Waves = 0; p.NextWaveAt = _world.Now + _random.Range(FirstLeast, FirstMost); }
        }

        /// <summary>A world that was saved in the middle of a night goes on with it.</summary>
        public void Resume() => _nightFrom = _world.Now;

        /// <summary>No pack is kept. One that was still about comes again a little after the world is loaded, so that nobody can leave one by closing the game.</summary>
        public int WavesToKeep(ServerPlayer p) => IsHunting(p) ? Math.Max(0, p.Waves - 1) : p.Waves;
        public double WaitToKeep(ServerPlayer p) => IsHunting(p) ? 20 : Math.Max(0, p.NextWaveAt - _world.Now);
        private bool IsHunting(ServerPlayer p) => _world.Packs.Exists(k => k.Group.Contains(p.Id) && k.Mind.Current != PackMind.Leave);

        /// <summary>The hours go by faster than the clock on the wall.</summary>
        public void Hurry(double seconds) { foreach (ServerPlayer p in _world.Players) p.NextWaveAt -= seconds; }

        /// <summary>Whether nothing hunts them, so that they can rest.</summary>
        public bool IsCalmFor(ServerPlayer p)
        {
            foreach (Pack k in _world.Packs) if (GameMath.Distance(k.X, k.Z, p.Body.X, p.Body.Z) < 75) return false;
            return true;
        }

        public void Step()
        {
            if (_world.Clock.Phase != DayPhase.Night || !_world.Director.IsCalm) return;
            if (_nightFrom < 0) BeginPhase(DayPhase.Night);
            if (UntilDawn < LastWave || !IsAnyoneDue()) return;
            FindGroups();
            for (int i = 0; i < _groups.Count; i++) if (TryWave(_groups[i])) return;
        }

        private bool IsAnyoneDue()
        {
            foreach (ServerPlayer p in _world.Players) if (p.Waves < Waves && _world.Now >= p.NextWaveAt) return true;
            return false;
        }

        /// <summary>Everybody who is out there, by chains of <see cref="Together"/>.</summary>
        private void FindGroups()
        {
            foreach (List<ServerPlayer> g in _groups) { g.Clear(); _spare.Push(g); }
            _groups.Clear();
            foreach (ServerPlayer p in _world.Players)
            {
                if (!p.IsHere || !p.IsUp || _world.Map.IsSanctuary(p.Body.X, p.Body.Z)) continue;
                List<ServerPlayer>? into = null;
                for (int i = _groups.Count - 1; i >= 0; i--)
                {
                    List<ServerPlayer> g = _groups[i];
                    if (!IsAmong(g, p)) continue;
                    if (into == null) into = g; else { into.AddRange(g); _groups.RemoveAt(i); g.Clear(); _spare.Push(g); }
                }
                if (into == null) _groups.Add(into = _spare.Count > 0 ? _spare.Pop() : new List<ServerPlayer>());
                into.Add(p);
            }
        }

        private static bool IsAmong(List<ServerPlayer> group, ServerPlayer p)
        {
            foreach (ServerPlayer q in group) if (q.DistanceTo(p.Body.X, p.Body.Z) < Together) return true;
            return false;
        }

        private bool TryWave(List<ServerPlayer> group)
        {
            int wave = 0;
            double at = 0;
            foreach (ServerPlayer p in group) { wave = Math.Max(wave, p.Waves); at = Math.Max(at, p.NextWaveAt); }
            if (wave >= Waves || _world.Now < at || IsHunted(group)) return false;
            return Rise(group, wave);
        }

        /// <summary>A wave is over when nothing of it is left. Those who meet share what is there already.</summary>
        private bool IsHunted(List<ServerPlayer> group)
        {
            foreach (Pack k in _world.Packs) foreach (ServerPlayer p in group) if (k.Group.Contains(p.Id) || GameMath.Distance(k.X, k.Z, p.Body.X, p.Body.Z) < Pack.Knows) return true;
            return false;
        }

        /// <summary>For tools and tests: a wave for whoever this one walks with, here and now.</summary>
        public bool Call(ServerPlayer p, int wave)
        {
            if (_world.Map.IsSanctuary(p.Body.X, p.Body.Z)) return false;
            var group = new List<ServerPlayer> { p };
            foreach (ServerPlayer q in _world.Players) if (q != p && q.IsUp && q.DistanceTo(p.Body.X, p.Body.Z) < Together) group.Add(q);
            return Rise(group, (int)GameMath.Clamp(wave, 0, Waves - 1));
        }

        /// <summary>Budget of a wave, where a small one counts 1 and a leader 3.</summary>
        internal static int BudgetOf(int players, int step, int wave) =>
            Math.Max(3, (int)GameMath.RoundHalfUp(Base[Math.Min(players, Simulation.MaxPlayers)] * Depth.Of(step).Bodies * (wave == 0 ? Hour1 : wave == 1 ? Hour2 : Hour3)));

        /// <summary>How many leaders and packs a budget has.</summary>
        internal static (int Leaders, int Packs) Divide(int budget, int step) => (budget >= 14 && step >= 3 ? 2 : budget >= 6 ? 1 : 0, Math.Min(3, (budget + 7) / 8));

        private bool Rise(List<ServerPlayer> group, int wave)
        {
            ServerPlayer first = group[0];
            int step = Depth.StepAt(first.Body.X, first.Body.Z);
            if (step == 0) return false;
            bool isGentle = step <= 2 && CompanyLevel <= 2 && group.TrueForAll(p => p.PacksMet == 0);
            int budget = isGentle ? 4 : BudgetOf(group.Count, step, wave);
            if (!isGentle && group.TrueForAll(p => p.PacksMet <= 1)) budget = Math.Max(3, (int)Math.Ceiling(budget * 0.8));
            (int leaders, int packs) = isGentle ? (0, 1) : Divide(budget, step);
            int small = budget - leaders * 3 + (isGentle ? 0 : GraceOfLevel(step));
            if (_world.FiendCount + small + leaders > MostAlive) return false;

            double ahead = AheadOf(first), turn = _random.Next() < 0.5 ? 1 : -1;
            PackTemper? last = null;
            bool rose = false;
            for (int i = 0; i < packs; i++)
            {
                PackTemper temper = isGentle ? PackTemper.Hunters : Draw(step, last, packs == 1);
                last = temper;
                int n = small / packs + (i < small % packs ? 1 : 0);
                // Hunters lie ahead, stalkers follow, and opportunists come from beside the road. No two from the same side.
                double from = ahead + (temper == PackTemper.Hunters ? 0.4 * turn : temper == PackTemper.Stalkers ? Math.PI - 0.5 * turn : Math.PI / 2 * turn) + i * 2.1 * turn;
                rose |= RisePack(group, step, wave, temper, i < leaders, n, from, isGentle);
            }
            if (!rose) { foreach (ServerPlayer p in group) p.NextWaveAt = _world.Now + 4; return false; }
            foreach (ServerPlayer p in group) { p.Waves = wave + 1; p.NextWaveAt = _world.Now + Depth.Of(step).WavePause; }
            return true;
        }

        /// <summary>An old company meets more bodies on the ground that it has long known, never tougher ones, and they count for nothing.</summary>
        private int GraceOfLevel(int step) => Math.Min(2, Math.Max(0, CompanyLevel - (step == 1 ? 2 : step == 2 ? 4 : step == 3 ? 7 : 10)) / 4);

        private PackTemper Draw(int step, PackTemper? last, bool isAlone)
        {
            double[] m = Mixture[step];
            double roll = _random.Next();
            PackTemper t = roll < m[0] ? PackTemper.Hunters : roll < m[0] + m[1] ? PackTemper.Stalkers : PackTemper.Opportunists;
            // Nobody spends a night among those who only look on.
            if (isAlone && t == PackTemper.Opportunists) return PackTemper.Stalkers;
            return t == last ? (PackTemper)(((int)t + 1) % 3) : t;
        }

        /// <summary>The way that somebody walks, or looks when they stand.</summary>
        private static double AheadOf(ServerPlayer p) => p.Body.Speed > 1 ? GameMath.Heading(p.Body.VelocityX, p.Body.VelocityZ) : p.Aim;

        private bool RisePack(List<ServerPlayer> group, int step, int wave, PackTemper temper, bool hasLeader, int small, double from, bool isGentle)
        {
            ServerPlayer first = group[_random.Index(group.Count)];
            var pack = new Pack(_world.TakeId(), step, wave, temper, _world) { IsGentle = isGentle };
            foreach (ServerPlayer p in group) pack.Group.Add(p.Id);
            for (int i = 0; i < 40; i++)
            {
                double a = from + (_random.Next() - 0.5) * (i < 14 ? 1 : i < 26 ? 2.4 : GameMath.Tau), d = _random.Range(Clear + 2, Far);
                double x = first.Body.X + StableMath.Sin(a) * d, z = first.Body.Z + StableMath.Cos(a) * d;
                if (_world.IsAnyoneWithin(x, z, Clear) || !MayStand(pack, x, z) || _world.FireNear(x, z, 12) != null) continue;
                int shades = Math.Max(hasLeader || small >= 3 ? 1 : 0, (int)GameMath.RoundHalfUp(small * 0.4));
                double company = FiendNature.Company(group.Count);
                if (hasLeader) Put(pack, FiendKind.Reeve, x, z, first, FiendNature.Of(FiendKind.Reeve).Health * pack.Numbers.LeaderHealth * company);
                for (int n = 0; n < small; n++)
                {
                    FiendKind kind = n < shades ? FiendKind.Murmur : FiendKind.Ribling;
                    double health = FiendNature.Of(kind).Health * pack.Numbers.SmallHealth, px = x, pz = z;
                    bool found = false;
                    for (int k = 0; k < 12 && !found; k++)
                    {
                        double b = _random.Next() * GameMath.Tau, r = _random.Range(1.5, 7);
                        px = x + StableMath.Sin(b) * r; pz = z + StableMath.Cos(b) * r;
                        found = MayStand(pack, px, pz) && !_world.IsAnyoneWithin(px, pz, Clear - 1) && !IsTaken(pack, px, pz);
                    }
                    if (found) Put(pack, kind, px, pz, first, health);
                }
                if (pack.Members.Count == 0) return false;
                pack.Look();
                _world.Packs.Add(pack);
                return true;
            }
            return false;
        }

        private bool MayStand(Pack pack, double x, double z) => !_world.Physics.IsBlocked(x, z, 0.5) && Depth.StepAt(x, z) >= Math.Max(1, pack.LeastStep);
        private static bool IsTaken(Pack pack, double x, double z) => pack.Members.Exists(f => GameMath.Distance(f.X, f.Z, x, z) < 1.1);

        private void Put(Pack pack, FiendKind kind, double x, double z, ServerPlayer first, double health)
        {
            var f = new Fiend(_world.TakeId(), kind, _random.Index(3), pack, _world);
            f.PutAt(x, z, GameMath.Heading(first.Body.X - x, first.Body.Z - z), health);
            _world.PutFiend(f);
        }

        /// <summary>A pack has ended. The breath until the next wave begins now, longer or shorter by chance.</summary>
        public void HasEnded(in PackEnd e)
        {
            double pause = e.Pack.Numbers.WavePause * _random.Range(0.8, 1.2);
            foreach (ServerPlayer p in _world.Players) if (e.Pack.Group.Contains(p.Id)) p.NextWaveAt = Math.Max(p.NextWaveAt, _world.Now + pause);
        }
    }
}

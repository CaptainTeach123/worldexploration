#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Who may strike at whom, over all packs of the world. Nobody begins a blow without a turn, and this is what makes
    /// ten demons fair: few blows are on their way at once, and no two of them land together on one person.
    /// </summary>
    internal sealed class Turns
    {
        /// <summary>A friend on their feet this near takes one turn from them. This far from everybody gives them more.</summary>
        internal const double Beside = 4, Alone = 8;
        private const int ForTheLonely = 2, MostAtOnce = 9;
        /// <summary>After somebody was thrown off balance nothing lands on them that was not under way already, and nothing throws them again.</summary>
        internal const double AfterStagger = 0.9, NoSecondStagger = 1.1;
        /// <summary>Three blows within so many seconds overwhelm somebody. Then there is one turn for a while. Not in the last step.</summary>
        private const double Within = 4, Mercy = 2;
        /// <summary>
        /// For so long after its blow has landed a demon keeps its turn, multiplied by the pause of the depth. Without this the
        /// next one would begin at once, and nobody could ever strike back at the one that is spent.
        /// </summary>
        internal const double Keeps = 1.6;

        private readonly struct Turn
        {
            public readonly int By, Prey;
            public readonly double LandsAt, EndsAt;
            public Turn(int by, int prey, double landsAt, double endsAt) { By = by; Prey = prey; LandsAt = landsAt; EndsAt = endsAt; }
        }

        private readonly GameServer _world;
        private readonly List<Turn> _turns = new List<Turn>();
        private readonly Dictionary<int, Struck> _struck = new Dictionary<int, Struck>();

        private sealed class Struck { public double A = -99, B = -99, C = -99, MercyUntil; }

        public Turns(GameServer world) => _world = world;

        /// <summary>Blows on their way, and those that have only just landed.</summary>
        public int Count => _turns.Count;

        /// <summary>
        /// How many may strike at somebody at once, as they stand now. In the first two steps it is one, whoever stands where:
        /// between two that strike in a pair there is no time to strike back at either.
        /// </summary>
        public int For(Prey p, int step)
        {
            int turns = Depth.Of(step).Turns;
            if (turns <= 1) return 1;
            if (p.Party <= 1) turns = 2;
            else if (p.Apart < Beside) turns = Math.Max(1, turns - 1);
            else if (p.Apart > Alone) turns += ForTheLonely;
            return step < Depth.Deepest && _struck.TryGetValue(p.Id, out Struck? s) && s.MercyUntil > _world.Now ? 1 : turns;
        }

        public int On(int prey)
        {
            int count = 0;
            for (int i = 0; i < _turns.Count; i++) if (_turns[i].Prey == prey) count++;
            return count;
        }

        /// <summary>Whether this blow may be announced now. When it may not, the same is asked again a moment later, so it only comes later.</summary>
        public bool May(Fiend by, Prey p, Move m)
        {
            double lands = _world.Now + m.Windup, gap = by.Pack.Numbers.LandingGap;
            if (lands < p.StaggeredAt + AfterStagger || _world.Now < by.Pack.HoldsUntil) return false;
            int onThem = 0;
            for (int i = 0; i < _turns.Count; i++)
            {
                if (_turns[i].By == by.Id) return false;
                if (_turns[i].Prey != p.Id) continue;
                onThem++;
                if (Math.Abs(_turns[i].LandsAt - lands) < gap) return false;
            }
            // A leader waits for nobody's turn, only for the gaps. His own blow counts like any other, so while he strikes and is spent the small ones hold back.
            if (by.Nature.IsLeader) return true;
            return onThem < For(p, by.Pack.Step) && _turns.Count < Math.Min(MostAtOnce, _world.PlayerCount + by.Pack.Step + 1 + (p.Apart > Alone ? ForTheLonely : 0));
        }

        public void Take(Fiend by, Prey p, Telegraph blow) => _turns.Add(new Turn(by.Id, p.Id, blow.LandsAt, blow.LandsAt + Keeps * by.Pack.Numbers.Pause));
        public void Drop(Fiend by) { for (int i = _turns.Count - 1; i >= 0; i--) if (_turns[i].By == by.Id) _turns.RemoveAt(i); }

        public void Step() { for (int i = _turns.Count - 1; i >= 0; i--) if (_world.Now > _turns[i].EndsAt) _turns.RemoveAt(i); }

        /// <summary>A blow of a demon has hurt somebody.</summary>
        public void HasStruck(int player)
        {
            if (!_struck.TryGetValue(player, out Struck? s)) _struck[player] = s = new Struck();
            s.A = s.B; s.B = s.C; s.C = _world.Now;
            if (_world.Now - s.A < Within) s.MercyUntil = _world.Now + Mercy;
        }

        public void Clear() { _turns.Clear(); _struck.Clear(); }
    }
}

#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What a Murmur speaks about. The names are part of the protocol, and of the names of the recordings.</summary>
    public enum TauntMoment
    {
        /// <summary>They have found somebody, and follow.</summary>
        Stalked,
        /// <summary>They have made up their mind whom they want.</summary>
        Chosen,
        Alone, Hurt,
        /// <summary>A lantern has gone out.</summary>
        Dark,
        /// <summary>To somebody who is down.</summary>
        Fallen,
        Healing,
        /// <summary>To a Professor who is her own shadow.</summary>
        Shadow,
        /// <summary>The last word before the silence.</summary>
        Rush,
        /// <summary>In the middle of it.</summary>
        Swarm,
        /// <summary>One of theirs has fallen.</summary>
        Mourning,
        /// <summary>First light is near.</summary>
        Dawn,
    }

    /// <summary>
    /// Who of a pack speaks, when, and to whom. It is always about something true, so that whoever listens knows what the
    /// pack has in mind. The words are chosen by the client. There is one voice at a time for each traveller, with a pause
    /// after it, and nothing over the announced sound of a blow.
    /// </summary>
    internal sealed class Taunts
    {
        /// <summary>Seconds that a line may take, and that pass in silence after it: while they stalk, and while they swarm.</summary>
        internal const double LineLasts = 3.2, PauseStalking = 7, PauseSwarming = 4;
        /// <summary>The same thing is not said again to the same person for so long.</summary>
        private const double Stale = 26;
        private const double AfterWarning = 0.45, AfterRush = 1;

        private sealed class Ear { public double Next, Until; public readonly double[] Said = NewSaid(); private static double[] NewSaid() { var s = new double[Names.Taunts.All.Count]; for (int i = 0; i < s.Length; i++) s[i] = -999; return s; } }

        private readonly GameServer _world;
        private readonly Dictionary<int, Ear> _ears = new Dictionary<int, Ear>();
        private double _warnedAt = -9;

        public Taunts(GameServer world) => _world = world;

        /// <summary>A blow has been announced. Its sound is not to be spoken over.</summary>
        public void HasWarned() => _warnedAt = _world.Now;

        private Ear EarOf(int player)
        {
            if (!_ears.TryGetValue(player, out Ear? e)) _ears[player] = e = new Ear();
            return e;
        }

        /// <summary>Whether nobody speaks within their hearing.</summary>
        public bool IsSilentFor(int player) => !_ears.TryGetValue(player, out Ear? e) || _world.Now >= e.Until;

        /// <summary>After every thought of a pack.</summary>
        public void Step(Pack k)
        {
            State<Pack> now = k.Mind.Current;
            // Nothing over the first cry of a rush either.
            if (now == PackMind.Press && k.Mind.Time < AfterRush) return;
            bool swarms = now == PackMind.Press, stalks = now == PackMind.Stalk || now == PackMind.Break || now == PackMind.Row;
            if ((!swarms && !stalks) || !(k.FindPrey(k.Chosen) is Prey p)) return;
            if (_world.IsUnrest && _world.Clock.Phase == DayPhase.Night && Say(k, TauntMoment.Dawn, p, swarms)) return;
            // Somebody who is down hears it first.
            IReadOnlyList<Prey> prey = ((ICreatureWorld)_world).Prey;
            for (int i = 0; i < prey.Count; i++)
                if (prey[i].Down && !prey[i].IsDecoy && GameMath.Distance(prey[i].X, prey[i].Z, k.X, k.Z) < 18 && Say(k, TauntMoment.Fallen, prey[i], swarms)) return;
            if (p.IsShadow && Say(k, TauntMoment.Shadow, p, swarms)) return;
            if (p.HasHealed && Say(k, TauntMoment.Healing, p, swarms)) return;
            if (p.WentDark && Say(k, TauntMoment.Dark, p, swarms)) return;
            if (p.Health < 0.4 && Say(k, TauntMoment.Hurt, p, swarms)) return;
            if (p.Party > 1 && p.Apart > 10 && Say(k, TauntMoment.Alone, p, swarms)) return;
            if (stalks && k.Nerve > 0.72 && k.Nerve < 0.86 && Say(k, TauntMoment.Rush, p, false)) return;
            if (_world.Now - k.ChosenAt < 3 && p.Party > 1 && Say(k, TauntMoment.Chosen, p, swarms)) return;
            if (_world.Now < k.NextTaunt) return;
            if (Say(k, swarms ? TauntMoment.Swarm : TauntMoment.Stalked, p, swarms)) k.NextTaunt = _world.Now + _world.PackRandom.Range(swarms ? 9 : 14, swarms ? 16 : 24);
        }

        /// <summary>One of theirs has been slain.</summary>
        public void Mourn(Pack k) { if (k.FindPrey(k.Chosen) is Prey p) Say(k, TauntMoment.Mourning, p, true); }

        private bool Say(Pack k, TauntMoment moment, Prey to, bool swarms)
        {
            if (_world.Now < k.HoldsUntil || _world.Now < _warnedAt + AfterWarning) return false;
            // The silence before a rush is that of every pack.
            foreach (Pack o in _world.Packs) if ((o.Mind.Current == PackMind.Hush || PackMind.IsAboutToHush(o)) && GameMath.Distance(o.X, o.Z, to.X, to.Z) < Pack.Knows) return false;
            Ear ear = EarOf(to.Id);
            if (_world.Now < ear.Next || _world.Now < ear.Said[(int)moment] + Stale) return false;
            // Near them in a fight. Before that from the wrong side: from where they do not look.
            Fiend? by = null;
            double best = double.NegativeInfinity;
            foreach (Fiend f in k.Members)
            {
                if (f.Kind != FiendKind.Murmur || f.Now == Fiend.State.Act || f.Now == Fiend.State.Thrown || f.Now == Fiend.State.Burn) continue;
                double d = GameMath.Distance(f.X, f.Z, to.X, to.Z), behind = Math.Abs(GameMath.WrapAngle(GameMath.Heading(f.X - to.X, f.Z - to.Z) - to.Gaze));
                double score = swarms ? -d : behind * 4 - d * 0.3;
                if (d < 22 && score > best) { best = score; by = f; }
            }
            if (by == null) return false;
            // Whoever is told of this voice hears it, so it waits until theirs has ended and been silent, too.
            foreach (ServerPlayer q in _world.Players) if (q.Id != to.Id && Hears(q, by) && _world.Now < EarOf(q.Id).Next) return false;
            ear.Said[(int)moment] = _world.Now;
            double next = _world.Now + LineLasts + (swarms ? PauseSwarming : PauseStalking);
            // Whoever stands near hears it too, as a murmur. So it is a voice for them as well, and theirs has to wait.
            foreach (ServerPlayer q in _world.Players)
            {
                if (q.Id != to.Id && !Hears(q, by)) continue;
                Ear e = EarOf(q.Id);
                e.Next = Math.Max(e.Next, next); e.Until = _world.Now + LineLasts;
            }
            _world.Tell(new TauntEvent(moment, by.Id, to.Id, GameMath.RoundTo(by.X), GameMath.RoundTo(by.Y + 1.5), GameMath.RoundTo(by.Z)), by.X, by.Z, Simulation.DemonRadius);
            return true;
        }

        private static bool Hears(ServerPlayer q, Fiend by) => q.DistanceTo(by.X, by.Z) < Simulation.DemonRadius;

        public void Clear() => _ears.Clear();
    }
}

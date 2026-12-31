#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // What makes a street of the people in it: they meet, they stand still together, they make way for the dead, and they keep out of the rain.
    internal sealed partial class TownFolk
    {
        /// <summary>For so long somebody waits for whoever they were to meet.</summary>
        internal const double Waits = 24;
        /// <summary>From here on a procession is let pass, and from there on they go their own way again.</summary>
        private const double Bows = 5.2, Parts = 6.4;

        private readonly Dictionary<string, int> _byId = new Dictionary<string, int>();
        private CrowdPlanner? _planner;
        private CrowdPlan? _solemn;
        private GroundPoint[] _procession = Array.Empty<GroundPoint>();
        private readonly List<int> _passing = new List<int>();
        private long _processionAt = -1;

        // --- Days ---

        /// <summary>
        /// Everybody has several days that take turns, and another one for the rain and for a storm. The next one is begun at home, or in the
        /// street when the weather turns, but never in the middle of something that others count on.
        /// </summary>
        private void ChooseDay(Walker w)
        {
            Timetable day = _tables[w.Index].For(_clock.Day, _world.Weather);
            if (day == w.Table) return;
            if (w.Phase != Phase.Inside)
            {
                Duty d = w.Now;
                if (w.Phase == Phase.ComingOut || w.Phase == Phase.GoingIn || d.AwaitsRelief || (d.MustFinish && w.Stop < d.Stops.Count)) return;
                if (w.Phase == Phase.Busy && w.Stop < d.Stops.Count && !w.HasDone && d.Stops[w.Stop].Chore != Chore.None) return;
            }
            bool isInside = w.Phase == Phase.Inside;
            w.Table = day;
            int next = day.At(_clock.Seconds, _clock.Cycle);
            // Whoever is at home has seen to the first chores of this duty already, if it began a while ago.
            if (isInside) { w.Duty = next; w.Stop = w.Now.IsHome || !w.Now.MustFinish || Overdue(w, next) < 5 ? 0 : w.Now.Stops.Count; w.HasDone = false; return; }
            Begin(w, next);
        }

        // --- Meeting ---

        private Walker? PartnerOf(Stop s)
        {
            if (_byId.Count == 0) foreach (Walker w in _walkers) _byId[w.Table.Who.Id] = w.Index;
            return s.With != null && _byId.TryGetValue(s.With, out int i) ? _walkers[i] : null;
        }

        /// <summary>True once both are here, or the other one will not come. The time of the stop is counted from then on.</summary>
        private bool Meet(Walker w, Stop s)
        {
            if (w.HasMet) return true;
            Walker? o = PartnerOf(s);
            if (o != null && o.Phase == Phase.Busy && o.Goal?.With == w.Table.Who.Id && !o.IsAlone && GameMath.Distance(o.N.X, o.N.Z, w.N.X, w.N.Z) < 2.6)
            {
                // Both have to stand still, or one would begin their half some steps after the other.
                if (w.N.Speed >= 0.1 || o.N.Speed >= 0.1) return false;
                w.HasMet = o.HasMet = true; w.IsAlone = o.IsAlone = false; w.Time = o.Time = 0;
                Meetings++;
                return true;
            }
            if (w.Time < Waits) return false;
            w.HasMet = w.IsAlone = true; w.Time = 0;
            return true;
        }

        /// <summary>Whoever had to step aside in the middle of a talk comes in again where the other one is, and not at the beginning.</summary>
        private void KeepTime(Walker w)
        {
            if (!w.HasMet || w.IsAlone || w.Goal?.With == null || PartnerOf(w.Goal) is not Walker o || o.Phase != Phase.Busy || o.N.Act != Pastime.HalfOf(w.N.Act) || o.N.ActSince >= w.N.ActSince) return;
            w.N.ActSince = o.N.ActSince;
        }

        /// <summary>How many have met since the server began. For tests.</summary>
        internal int Meetings { get; private set; }

        private string ActOf(Walker w, Stop s)
        {
            if (s.With != null) return !w.HasMet ? Pastime.Wait : w.IsAlone ? w.Time < 2.6 ? Pastime.Shrug : Pastime.Wait : s.Act;
            // Whoever sells answers a customer who haggles.
            if (s.Act == Pastime.Trade)
                foreach (Walker o in _walkers)
                    if (o != w && o.Phase == Phase.Busy && o.Goal is Stop q && q.Act == Pastime.Haggle && q.At.DistanceTo(s.At.X, s.At.Z) < 3.6) return Pastime.Bargain;
            return s.Act;
        }

        // --- News ---

        private int _cried;

        /// <summary>One thing after another: what the day brings, the sky, and the dead of the company, each by name.</summary>
        private string News()
        {
            var all = new List<string>
            {
                TownDay.AffairOf(_clock.Day) == TownAffair.Funeral ? "A coffin leaves East street when the bell begins to count. Make way for it, and take off your hats!" : TownDay.AffairOf(_clock.Day) == TownAffair.Penitents ? "The penitents come in by the gate this afternoon. Eight went out. Count them, if you like!" : "Market until the light goes! Whatever is left on the boards at dusk goes to the poor, and what the poor leave goes to the pigs!",
                _world.Weather == Weather.Rain ? "Rain, and more of it. The gutters are to be kept open, by order!" : _world.Weather == Weather.Storm ? "A storm! Whoever has a door, stand behind it!" : _world.Weather == Weather.Mist ? "Mist on the road. Nobody goes out alone, by order. Nobody comes back alone, by custom!" : "Dry stones and a pale sky! Curfew is at the first stroke of dusk, as it was yesterday!",
            };
            IReadOnlyList<Grave> graves = _world.Graves;
            for (int i = graves.Count - 1; i >= 0 && i >= graves.Count - 3; i--) all.Add($"{graves[i].Of.Name}, who went out by this gate, is dead upon the road. Say the name once, and then go on!");
            if (_world.Slain.Count > 0) all.Add($"There {(_world.Slain.Count == 1 ? "is one thing" : $"are {_world.Slain.Count} things")} fewer in the wood than there {(_world.Slain.Count == 1 ? "was" : "were")}. Thank those who did it, while they are here to be thanked!");
            return all[_cried++ % all.Count];
        }

        // --- The bell, and the dead ---

        /// <summary>
        /// For the noon bell everybody stands still. Before a funeral or the penitents they stop, turn and cross themselves until it has passed.
        /// True while they do.
        /// </summary>
        private bool Honour(Walker w, double dt, double near)
        {
            Townsperson n = w.N;
            bool canStop = (w.Phase == Phase.Walking || w.Phase == Phase.Busy) && !n.Indoors && n.TalkUntil <= _now && !(w.Phase == Phase.Busy && w.Stop < w.Now.Stops.Count && (w.Now.Stops[w.Stop].Chore != Chore.None || w.Now.AwaitsRelief));
            bool isBell = canStop && TownDay.IsStill(_clock.Seconds, _clock.Cycle);
            GroundPoint of = default;
            bool passes = canStop && !isBell && Passes(w, out of);
            if (!isBell && !passes)
            {
                if (w.Honours) { w.Honours = false; if (w.Phase == Phase.Walking) { w.NeedsPath = true; w.Held = 0; } }
                return false;
            }
            if (!w.Honours) { w.Honours = true; w.HonourTime = -(w.Index * 37 % 13) * 0.09; }
            w.HonourTime += dt;
            var intent = new Intent { Facing = passes ? GameMath.Heading(of.X - n.X, of.Z - n.Z) : n.Yaw };
            GiveWay(w, near, ref intent);
            if (passes) foreach (int i in _passing) Avoid(w, _procession[i].X, _procession[i].Z, 0, 0, 1.15, true, StableMath.Sin(n.Yaw), StableMath.Cos(n.Yaw), ref intent);
            TurnAndPace(n, dt, ref intent);
            Move(w, dt, intent);
            Pull(w); n.Prop = w.Prop;
            n.Play(n.Speed > 0.1 || w.HonourTime < 0 ? "move" : isBell && w.Index % 3 == 0 ? Pastime.LookUp : w.HonourTime < 5.6 ? Pastime.Cross : Pastime.Mourn, _now);
            return true;
        }

        /// <summary>The nearest of a procession that goes by at this moment.</summary>
        private bool Passes(Walker w, out GroundPoint nearest)
        {
            nearest = default;
            FollowProcession();
            double least = w.Honours ? Parts : Bows;
            bool found = false;
            foreach (int i in _passing) { double d = _procession[i].DistanceTo(w.N.X, w.N.Z); if (d < least) { least = d; nearest = _procession[i]; found = true; } }
            return found;
        }

        /// <summary>
        /// Where those of today's procession are. It is played by the clients and never sent, but both work out the same plan from the same seed.
        /// </summary>
        private void FollowProcession()
        {
            if (_processionAt == _tick) return;
            _processionAt = _tick; _passing.Clear();
            if (_solemn == null || _solemn.Day != _clock.Day)
            {
                if (TownDay.AffairOf(_clock.Day) == TownAffair.Market) { _solemn = new CrowdPlan { Day = _clock.Day }; return; }
                _planner ??= new CrowdPlanner(_map, _plan, _grid, new SolidIndex(_map));
                _solemn = _planner.Solemn(_clock.Day, _world.WildSeed, _clock.Cycle);
                _procession = new GroundPoint[_solemn.Members.Length];
            }
            double t = TownDay.Moving(_clock.Seconds, _clock.Cycle);
            for (int i = 0; i < _solemn.Members.Length; i++)
            {
                CrowdMember m = _solemn.Members[i];
                int leg = m.LegAt(t);
                // Only the way itself counts. Afterwards they go home like anybody else.
                if (leg < 0 || leg == m.Legs.Length - 1 || m.IsHidden(t)) continue;
                double along = m.Along(m.Legs[leg], t);
                if (along < 0 || along >= m.Legs[leg].Way.Length - 0.1) continue;
                _procession[i] = m.PlaceAt(t, out _); _passing.Add(i);
            }
        }
    }
}

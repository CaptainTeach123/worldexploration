#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static LongNight.Rules.Hour;

namespace LongNight.Rules
{
    // Better days: three of them for each, whom one meets on them, and what the rain does to them.
    internal sealed partial class Residents
    {
        /// <summary>Behind the counter of a stall somebody does more than hold out their hands.</summary>
        private IEnumerable<Stop> Selling(MarketStall s, double yaw, int turn)
        {
            Stop Do(string act, double seconds) => new Stop(s.Behind, yaw, act, seconds);
            var all = new[] { Do(Pastime.Trade, 30), Do(Pastime.CountCoins, 7), Do(Pastime.Trade, 22.5), Do(Pastime.CallOut, 6), Do(Pastime.Trade, 15), Do(Pastime.RubHands, 10), Do(Pastime.Trade, 22.5), Do(Pastime.Scratch, 5), Do(Pastime.Trade, 30), Do(Pastime.Yawn, 6), Do(Pastime.Wipe, 13) };
            // They are kept at it by a duty that is long enough, and no two begin with the same. The last one lasts until they are wanted elsewhere.
            for (int round = 0; round < 3; round++) for (int i = 0; i < all.Length; i++) { Stop q = all[(i + turn * 3) % all.Length]; yield return new Stop(q.At, q.Yaw, q.Act, q.Seconds); }
        }

        private readonly Dictionary<string, List<Timetable>> _more = new Dictionary<string, List<Timetable>>();

        private void Days(WorldMap map)
        {
            foreach (Placement p in map.Settlements) if (p.Kind == "bench" && GameMath.Distance(p.X, p.Z, 0, 0) < Gravehaven.WallRadius) _benches.Add(p);
            Citizens();
            LamplightersByDay();
            Weather();
            foreach (Timetable t in _all) if (_more.TryGetValue(t.Who.Id, out List<Timetable>? more)) t.OtherDays = more;
            Meetings();
            Crier();
        }

        private Timetable Of(string id) => _all.First(t => t.Who.Id == id);

        /// <summary>Another day of somebody: the first and the last duties of their usual one, with others between them.</summary>
        private void Another(string id, params Duty[] middle)
        {
            Timetable usual = Of(id);
            var duties = new List<Duty>(middle);
            foreach (Duty d in usual.Duties) if (d.IsHome || d.MustFinish || d.Stops.All(s => s.Chore != Chore.None)) duties.Add(d);
            if (!_more.TryGetValue(id, out List<Timetable>? all)) _more[id] = all = new List<Timetable>();
            all.Add(new Timetable(usual.Who, usual.Home, duties.ToArray()) { Shop = usual.Shop, Workshop = usual.Workshop });
        }

        private Stop Sat(double x, double z, double seconds)
        {
            // Before the nearest bench, with the back to it.
            Placement? best = null;
            foreach (Placement p in _benches) if (best == null || GameMath.Distance(p.X, p.Z, x, z) < GameMath.Distance(best.X, best.Z, x, z)) best = p;
            if (best == null) return new Stop(Spot(x, z), 0, Pastime.Stand, seconds);
            GroundPoint at = GroundPoint.FromLocal(best.X, best.Z, best.Yaw, 0, 0.6), open = Spot(at.X, at.Z, 1);
            // Something may stand before it. Then they only stand there.
            return new Stop(open, best.Yaw, open.DistanceTo(at.X, at.Z) < 0.4 ? Pastime.Sit : Pastime.Wait, seconds);
        }
        private readonly List<Placement> _benches = new List<Placement>();

        private void Citizens()
        {
            IReadOnlyList<MarketStall> s = _plan.Stalls;
            GroundPoint board = Spot(-11.2, -9, 1), well = Spot(3.2, -8.8), pew = Spot(-3, 56), aisle = Spot(3, 58), steps = Spot(-2.4, 13), rim = Spot(4.4, -5.6), shrine = Spot(6.8, -28.5), graveD = Spot(36, 51), arch = Spot(2.8, -57), ware = Spot(-6.5, -17.5);
            Stop Do(GroundPoint p, string act, double seconds, double yaw = 0) => new Stop(p, yaw, act, seconds);
            Stop Haggles(int i) => new Stop(s[i].Before, s[i].Stall.Yaw + Math.PI, Pastime.Haggle, 13);
            Stop Counts(int i) => new Stop(s[i].Before, s[i].Stall.Yaw + Math.PI, Pastime.CountCoins, 7);
            Duty Round(Hour from, params Stop[] stops) => At(from, stops).With(d => d.Loops = true);

            Another("folk0", Round(Dawn(0.9), Haggles(3), Counts(3), Do(rim, Pastime.Yawn, 6, 2.5), Do(rim, Pastime.LookUp, 7, 2.5)), Round(Day(0.3), Do(steps, Pastime.Cross, 5.6), Do(pew, Pastime.Kneel, 26)), Round(Day(0.45), Do(board, Pastime.Read, 15, 0.8), Do(board, Pastime.Jeer, 8, 0.8), Haggles(0), Counts(0)));
            Another("folk0", Round(Day(0.02), Do(shrine, Pastime.Mourn, 14, 0.8), Do(shrine, Pastime.Cross, 5.6, 0.8), Haggles(5)), Round(Day(0.5), Sat(-4.7, -28.8, 40), Do(ware, Pastime.Point, 5, 2), Do(ware, Pastime.Look, 8.5, 2)));
            Another("folk5", Round(Dawn(0.95), Do(ware, Pastime.Stamp, 7.2, 2.2), Haggles(1), Counts(1)), Round(Day(0.35), Do(aisle, Pastime.Pray, 24), Do(steps, Pastime.Cough, 6.5, 3), Do(rim, Pastime.CountCoins, 7, 2)));
            Another("folk5", Round(Day(0.05), Sat(4.7, -34.2, 45), Haggles(7), Do(board, Pastime.Read, 14, 0.8)), Round(Day(0.6), Do(well, Pastime.Wait, 18, 1), Do(well, Pastime.Scratch, 5, 1), Haggles(3)));
            Another("folk10", Round(Day(0.06), Haggles(4), Counts(4), Haggles(6), Do(rim, Pastime.RubHands, 10, 2.5)).With(d => d.Prop = TownProp.Basket), Round(Day(0.55), Do(shrine, Pastime.Cross, 5.6, 0.8), Haggles(2), Do(ware, Pastime.CallOut, 6, 1)).With(d => d.Prop = TownProp.Basket));
            Another("folk10", Round(Day(0.08), Do(pew, Pastime.Kneel, 22), Do(pew, Pastime.Weep, 18), Haggles(1)).With(d => d.Prop = TownProp.Basket));
            Another("folk15", Round(Day(0.02), Do(arch, Pastime.LookUp, 7, 3.1), Do(arch, Pastime.Cough, 6.5, 3.1), Sat(-4.7, -50, 40), Haggles(7)), Round(Day(0.55), Do(board, Pastime.Read, 18, 0.8), Do(rim, Pastime.Shrug, 5.2, 2.5), Sat(4.7, -34.2, 30)));
            Another("folk15", Round(Day(0.03), Haggles(5), Counts(5), Do(graveD, Pastime.Mourn, 30, 2), Do(graveD, Pastime.Cross, 5.6, 2)));
            Another("folk20", Round(Day(0.1), Haggles(0), Counts(0), Do(ware, Pastime.Peer, 6, 2.5), Do(steps, Pastime.Kneel, 16)), Round(Day(0.6), Sat(-4.7, -28.8, 36), Do(shrine, Pastime.Pray, 16, 0.8)));
            Another("folk20", Round(Day(0.1), Do(aisle, Pastime.Kneel, 30), Do(aisle, Pastime.Cross, 5.6), Do(well, Pastime.Yawn, 6, 1), Haggles(6), Counts(6)));
        }

        /// <summary>By day those with the lamps have wicks to trim, legs to rest and nothing to hurry for.</summary>
        private void LamplightersByDay()
        {
            foreach (string id in new[] { "folk4", "folk14", "folk9", "folk19" })
            {
                HouseDoor home = Of(id).Home!;
                double side = id == "folk4" || id == "folk14" ? 0.86 : 1;
                GroundPoint a = Spot(home.Step.X * side, home.Step.Z + (Math.Abs(home.Yaw) < 1 ? 1.2 : 2.6), 1), b = Spot(home.Step.X * side, home.Step.Z + (Math.Abs(home.Yaw) < 1 ? 1.6 : -3.4), 1);
                Another(id, At(Day(0.4), new Stop(a, home.Yaw, Pastime.Stretch, 7), new Stop(a, home.Yaw, Pastime.RubHands, 10), new Stop(b, home.Yaw + 0.8, Pastime.Look, 17), new Stop(b, home.Yaw + 0.8, Pastime.Yawn, 6)).With(d => d.Loops = true));
                Another(id, At(Day(0.5), new Stop(b, home.Yaw, Pastime.LookUp, 7), new Stop(b, home.Yaw, Pastime.Scratch, 5), new Stop(a, home.Yaw - 0.7, Pastime.Wait, 18), new Stop(a, home.Yaw - 0.7, Pastime.CountCoins, 14)).With(d => d.Loops = true));
            }
        }

        // --- Rain and storm ---

        /// <summary>
        /// In the rain errands are short: under the archway, into the church, or home. In a storm only those are out who have to be: the watch,
        /// the lamplighters, and the captain at her door.
        /// </summary>
        private void Weather()
        {
            GroundPoint[] dry = { Spot(-2.3, -62.2), Spot(2.4, -61.4), Spot(-1.2, 34), Spot(1.3, 36), Spot(-3.2, 40), Spot(3.3, 41) };
            int i = 0;
            foreach (string id in new[] { "folk0", "folk5", "folk10", "folk15", "folk20", "folk21" })
            {
                Timetable t = Of(id);
                GroundPoint at = dry[i % dry.Length], church = dry[2 + i % 4];
                var stops = new[] { new Stop(at, i % 2 == 0 ? 1.4 : -1.4, Pastime.Stamp, 9.6), new Stop(at, i % 2 == 0 ? 1.4 : -1.4, Pastime.Wait, 27), new Stop(at, i % 2 == 0 ? 1.4 : -1.4, i % 3 == 0 ? Pastime.Cough : Pastime.RubHands, i % 3 == 0 ? 6.5 : 10) };
                t.InRain = Around(t, At(Day(0.05 + i * 0.03), stops).With(d => { d.Loops = true; d.Speed = 1.5; }), AtHome(Day(0.36 + i * 0.02)), At(Day(0.55 + i * 0.02), new Stop(church, 0, Pastime.Pray, 400)).With(d => d.Speed = 1.5));
                i++;
            }
            foreach (Timetable t in _all)
            {
                string id = t.Who.Id;
                if (id.StartsWith("child_")) { t.InRain = t.InStorm = Around(t); continue; }
                if (id.StartsWith("sweeper") || id == "preacher") t.InRain = Around(t);
                // Stalls are left as they are, under their cloth. Whoever keeps a shop, a gate or an altar has a roof over it.
                if (t.Home != null && t.Who.Shop == null && t.Duties.Count > 0 && !t.Duties.Any(d => d.AwaitsRelief) && id != "warden_captain" && !id.StartsWith("watch_")) t.InStorm = Around(t);
            }
        }

        /// <summary>The chores of somebody's day, with these in place of everything else.</summary>
        private static Timetable Around(Timetable t, params Duty[] middle)
        {
            var duties = new List<Duty>(middle);
            foreach (Duty d in t.Duties) if (d.IsHome || d.MustFinish || (d.Stops.Count > 0 && d.Stops.All(s => s.Chore != Chore.None))) duties.Add(d);
            if (duties.Count == 0) duties.Add(AtHome(Dawn(0)));
            return new Timetable(t.Who, t.Home, duties.ToArray()) { Shop = t.Shop, Workshop = t.Workshop };
        }

        // --- Meetings ---

        /// <summary>The seconds are those of the usual day.</summary>
        private void Meetings()
        {
            // At noon the market eats, two and two. Then each goes back behind their own stall.
            Meet("folk1", "folk3", 204, -13.5, -13.5, Pastime.Converse, 222); Meet("folk6", "folk18", 206, -11.5, 3.5, Pastime.Haggle, 226); Meet("folk8", "folk11", 208, 13.6, -1.2, Pastime.Whisper, 228); Meet("folk13", "folk16", 210, 7.5, 8.6, Pastime.Converse, 232);
            // Two who have disagreed since before the sickness, every morning by the fountain. In the evening they drink together.
            Meet("folk0", "folk5", 136, 5.3, -9.8, Pastime.Argue, 162); Meet("folk0", "folk5", 318, -17.4, -17.2, Pastime.Converse, 352);
            Meet("folk10", "folk21", 96, 8.4, 3.2, Pastime.Comfort, 122); Meet("folk15", "folk20", 172, -7.2, -9.2, Pastime.Whisper, 194); Meet("folk20", "folk10", 262, 11.2, -13.5, Pastime.Give, 282); Meet("folk15", "folk21", 292, 26.2, 28, Pastime.Converse, 314);
            // Work that takes two: a load handed over, water for the forge, news from the gate.
            Meet("folk2", "sweeper_a", 118, 1.9, -86, Pastime.Converse, 134); Meet("folk7", "water_a", 150, 14.8, -16.4, Pastime.Converse, 164); Meet("folk12", "folk17", 246, 10.5, -21, Pastime.Converse, 270); Meet("folk7", "sweeper_a", 268, 2.2, -47, Pastime.Converse, 282);
            Meet("folk4", "folk14", 244, 2.6, -56.5, Pastime.Converse, 278); Meet("water_b", "sweeper_b", 184, -26.5, 25, Pastime.Converse, 200); Meet("water_b", "folk19", 236, -52, -3.8, Pastime.Give, 250);
        }

        /// <summary>Every morning before the steps, somebody with a good voice says what there is to know.</summary>
        private void Crier()
        {
            GroundPoint at = Spot(-3.2, 9.6);
            Timetable main = Of("folk15");
            Timetable Cries(Timetable t) => With(t, 84, 116, at, Math.PI, Pastime.CallOut, null);
            Timetable changed = Cries(main);
            changed.OtherDays = main.OtherDays.Select(Cries).ToArray(); changed.InRain = main.InRain; changed.InStorm = main.InStorm;
            _all[_all.IndexOf(main)] = changed;
        }

        /// <summary>
        /// Puts a meeting into every day of both, except in the rain. Each sets out as long before it as their way takes, from where they are
        /// likely to be, and goes on afterwards with what they did before.
        /// </summary>
        private void Meet(string first, string second, double at, double x, double z, string act, double until)
        {
            GroundPoint a = Spot(x, z), b = _plan.ReserveNear(a, 1.15, 1.7);
            foreach ((string id, string with, GroundPoint own, GroundPoint other, string half) in new[] { (first, second, a, b, act), (second, first, b, a, Pastime.HalfOf(act)) })
            {
                Timetable main = _all.First(t => t.Who.Id == id);
                int k = _all.IndexOf(main);
                Timetable changed = With(main, at, until, own, Towards(own, other), half, with);
                changed.OtherDays = main.OtherDays.Select(t => With(t, at, until, own, Towards(own, other), half, with)).ToArray(); changed.InRain = main.InRain; changed.InStorm = main.InStorm;
                _all[k] = changed;
            }
        }

        private static Timetable With(Timetable t, double at, double until, GroundPoint own, double yaw, string act, string? with)
        {
            DayCycle u = DayCycle.Default;
            Duty before = t.Duties[t.At(at, u)];
            // From the middle of their round, or from the door.
            double x = 0, z = 0;
            foreach (Stop s in before.Stops) { x += s.At.X / before.Stops.Count; z += s.At.Z / before.Stops.Count; }
            GroundPoint from = before.IsHome && t.Home != null ? t.Home.Step : new GroundPoint(x, z);
            double leaves = at - from.DistanceTo(own.X, own.Z) - 1;
            var duties = new List<Duty>();
            Duty? resumed = null;
            foreach (Duty d in t.Duties)
            {
                double when = d.From.In(u);
                // Whatever would begin in the middle of it begins afterwards.
                if (when > leaves && when < until) { resumed = Again(d, until); continue; }
                duties.Add(d);
            }
            duties.Add(new Duty(Hour.At(Math.Max(1, leaves), u), new[] { with == null ? new Stop(own, yaw, act, 11) { IsNews = true, Calls = Array.Empty<string>() } : new Stop(own, yaw, act, 400) { With = with } }) { Speed = 1.2, Prop = before.Prop });
            duties.Add(resumed ?? Again(before, until));
            return new Timetable(t.Who, t.Home, duties.ToArray()) { Shop = t.Shop, Workshop = t.Workshop };

            static Duty Again(Duty d, double from) => new Duty(Hour.At(from, DayCycle.Default), d.Stops) { Loops = d.Loops, MustFinish = d.MustFinish, AwaitsRelief = d.AwaitsRelief, Speed = d.Speed, Prop = d.Prop };
        }
    }
}

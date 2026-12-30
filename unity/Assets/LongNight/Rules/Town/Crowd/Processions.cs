#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // The funeral and the penitents. Both go one long way in a fixed order, and everybody else gives way.
    internal sealed partial class CrowdPlanner
    {
        /// <summary>The house in East street out of which the coffin is carried, and where the grave has been dug.</summary>
        internal const int HouseOfMourning = 44;
        private const double GraveX = 50.2, GraveZ = 42.6;

        private static readonly GroundPoint[] FuneralWay = { new GroundPoint(66.5, -3), new GroundPoint(46, -3), new GroundPoint(31, -1.5), new GroundPoint(23.5, 9), new GroundPoint(23.5, 26) };
        private static readonly GroundPoint[] PenitentsWay = { new GroundPoint(0, -108), new GroundPoint(0, -90) };

        /// <summary>
        /// A boy with a bell, a priest with a book, four under the coffin, two women, a man with his hat in his hand, and two who came because
        /// somebody has to. The four go as one body.
        /// </summary>
        private void Funeral(CrowdPlan plan)
        {
            const double speed = 1.0;
            if (!Grid.TryNearest(GraveX, GraveZ, out GroundPoint grave, 5, 3) || Way(default, grave, HouseOfMourning, -1, FuneralWay) is not CrowdWay found) return;
            CrowdWay way = Widened(found, 0.95);
            UseDoor(HouseOfMourning, TownDay.FuneralLeaves.In(_cycle) - 20, TownDay.FuneralLeaves.In(_cycle) + 25);
            double start = TownDay.Moving(TownDay.FuneralLeaves.In(_cycle), _cycle);
            Party p = Found(Kind.Alone, speed, (115, 0, 0), (90, 0, 1.5), (83, -Bier.Side, 3.9), (85, Bier.Side, 3.9), (81, -Bier.Side, 3.9 + Bier.Along * 2), (84, Bier.Side, 3.9 + Bier.Along * 2), (99, -0.45, 6.9), (103, 0.45, 7.1), (87, 0, 8.4), (108, -0.4, 9.7), (96, 0.5, 9.9));
            p.FreeAt = 1e9;
            CrowdMember bier = p.Members[2]; bier.Body = 0.6; plan.Coffin = bier.Id;
            for (int i = 3; i < 6; i++) p.Members[i].Leader = bier.Id;
            foreach (CrowdMember m in p.Members) { m.IsSolemn = true; m.Hardiness = 0; }
            way.At(way.Length, out double yaw); plan.Grave = grave; plan.GraveYaw = yaw;
            // Round the grave: the four where they set it down, the others beyond the foot and along the sides.
            (double X, double Z)[] stand = { (-1.5, 1.5), (0.1, 1.75), (-0.95, 0.62), (0.95, 0.62), (-0.95, -0.62), (0.95, -0.62), (1.75, 0.95), (1.8, 0.1), (-1.85, -0.1), (-0.7, -1.9), (0.5, -1.95) };
            double ends = 0;
            Go(p, start, way, speed, i =>
            {
                if (i >= 2 && i < 6) return (GroundPoint.FromLocal(grave.X, grave.Z, yaw, stand[i].X * Bier.Side / 0.95, stand[i].Z), yaw, new[] { A(Pastime.Load, 60) }, i % 2 == 0 ? TownProp.CoffinRight : TownProp.CoffinLeft, null);
                GroundPoint at = GroundPoint.FromLocal(grave.X, grave.Z, yaw, stand[i].X, stand[i].Z);
                if (Solids.IsBlocked(at.X, at.Z, 0.33) && Grid.TryNearest(at.X, at.Z, out GroundPoint free, 2.5, 1)) at = free;
                double to = GameMath.Heading(grave.X - at.X, grave.Z - at.Z);
                switch (i)
                {
                    case 0: return (at, to, new[] { A(Pastime.Toll, 13), A(Pastime.Mourn, 60) }, TownProp.HandBell, TownProp.HandBell);
                    case 1: return (at, to, new[] { A(Pastime.Pray, 200) }, TownProp.Book, TownProp.Book);
                    case 6: return (at, to, new[] { A(Pastime.Weep, 60) }, null, null);
                    case 7: return (at, to - 0.7, new[] { A(Pastime.Comfort, 60) }, null, null);
                    case 9: return (at, to, new[] { A(Pastime.Mourn, 12), A(Pastime.Cough, 6.5), A(Pastime.Mourn, 60) }, TownProp.Cane, TownProp.Cane);
                    default: return (at, to, new[] { A(Pastime.Mourn, 9 + i), A(Pastime.Cross, 5.6), A(Pastime.Mourn, 60) }, i == 10 ? TownProp.Flowers : null, i == 10 ? TownProp.Flowers : null);
                }
            });
            // The four come to a halt together, let it down, and step back from it.
            for (int i = 2; i < 6; i++)
            {
                CrowdLeg l = p.Legs[i][0]; l.IsTogether = true; l.Lag = bier.Behind + Bier.Along;
                GroundPoint back = GroundPoint.FromLocal(grave.X, grave.Z, yaw, stand[i].X * 1.35, stand[i].Z * 1.5);
                if (Solids.IsBlocked(back.X, back.Z, 0.33)) back = l.Goal;
                p.Legs[i].Add(new CrowdLeg { Start = l.Arrives(0) + 3.4, Lag = 0, Speed = 0.7, Way = new CrowdWay(new[] { l.Goal, back.DistanceTo(l.Goal.X, l.Goal.Z) < 0.05 ? new GroundPoint(back.X + 0.02, back.Z) : back }), Goal = back, Yaw = GameMath.Heading(grave.X - back.X, grave.Z - back.Z), Acts = new[] { A(Pastime.Mourn, 5 + i), A(Pastime.Cross, 5.6), A(Pastime.Mourn, 60) } });
            }
            plan.SetDown = p.Legs[2][0].Arrives(0);
            foreach (List<CrowdLeg> l in p.Legs) ends = Math.Max(ends, l[0].Arrives(10));
            Note(way, start, speed, ends + 30, p.Members.Length);
            // They leave one by one, and the priest last.
            for (int i = 0; i < p.Members.Length; i++)
            {
                double leaves = ends + 26 + (i == 1 ? 30 : i * 2.7);
                CrowdLeg here = p.Legs[i][p.Legs[i].Count - 1];
                int door = DoorNear(56, 50, leaves);
                if (door < 0 || Way(here.Goal, default, -1, door) is not CrowdWay home) continue;
                p.Legs[i].Add(new CrowdLeg { Start = leaves, Lag = 0, Speed = 0.95 + i * 0.03, Way = home, Goal = home.At(home.Length, out double y), Yaw = y, Prop = here.PropThere == TownProp.Flowers ? null : here.PropThere });
            }
        }

        /// <summary>Eight in grey, two by two, in at the gate and down the street to the steps of the cathedral. They kneel once, under the arch.</summary>
        private void Penitents()
        {
            const double speed = 1.0;
            var line = new List<GroundPoint> { new GroundPoint(0, -160), new GroundPoint(0, -112) };
            if (Way(PenitentsWay[0], new GroundPoint(0, -66), -1, -1, new[] { PenitentsWay[1] }) is not CrowdWay inside || Way(new GroundPoint(0, -66), new GroundPoint(0, 11.5)) is not CrowdWay on) return;
            line.AddRange(inside.Points);
            var way = new CrowdWay(line);
            var all = new (int, double, double)[8];
            for (int i = 0; i < 8; i++) all[i] = (118, i == 0 ? 0 : i == 7 ? 0.1 : i % 2 == 0 ? 0.48 : -0.48, i == 0 ? 0 : i == 7 ? 6.6 : 1.7 + (i - 1) / 2 * 1.6);
            Party p = Found(Kind.Alone, speed, all); p.FreeAt = 1e9;
            foreach (CrowdMember m in p.Members) { m.IsSolemn = true; m.Hardiness = 0; }
            string? Has(int i) => i == 0 ? TownProp.Cross : i == 7 ? TownProp.Chain : i == 2 ? TownProp.Censer : null;
            double start = TownDay.Moving(TownDay.PenitentsLeave.In(_cycle), _cycle) - 92, kneels = 0;
            GroundPoint arch = way.At(way.Length, out double ahead);
            // Everybody comes to a halt in their own place of the line, so the way ends for each of them a little earlier.
            for (int i = 0; i < 8; i++)
            {
                CrowdMember m = p.Members[i];
                GroundPoint at = GroundPoint.FromLocal(arch.X, arch.Z, ahead, -m.Right, -m.Behind);
                var l = new CrowdLeg { Start = start, Speed = speed, Way = Cut(way, way.Length - m.Behind), Goal = at, Yaw = ahead, Prop = Has(i), PropThere = Has(i), Acts = new[] { A(Pastime.Kneel, 9), A(Pastime.Cross, 60) } };
                p.Legs[i].Add(l); kneels = Math.Max(kneels, l.Arrives(m.Behind));
            }
            Note(way, start, speed, kneels, 8);
            double rises = kneels + 13, down = 0;
            var steps = new List<CrowdSpot>(); foreach (CrowdSpot s in _spots.All) if (s.Kind == SpotKind.Steps) { steps.Add(s); s.Take(0, 1e6); }
            for (int i = 0; i < 8; i++)
            {
                CrowdMember m = p.Members[i];
                CrowdSpot? s = i < steps.Count ? steps[i] : null;
                CrowdWay own = Joined(p.Legs[i][0].Goal, on);
                var l = new CrowdLeg { Start = rises + m.Behind * 0.25, Lag = 0, Speed = speed, Way = own, Goal = s?.At ?? own.At(own.Length, out _), Yaw = 0, Prop = Has(i), PropThere = Has(i), Acts = new[] { A(Pastime.Cross, 5.6), A(Pastime.Kneel, 1000) } };
                p.Legs[i].Add(l); down = Math.Max(down, l.Arrives(m.Behind));
            }
            Note(on, rises, speed, TownDay.PenitentsPart.In(_cycle), 8);
            double parts = Math.Max(down + 14, TownDay.Moving(TownDay.PenitentsPart.In(_cycle), _cycle) - 12);
            for (int i = 0; i < 8; i++)
            {
                CrowdLeg here = p.Legs[i][1];
                double leaves = parts + i * 1.9;
                int door = DoorNear(i % 2 == 0 ? -20 : 20, 98, leaves);
                if (door < 0 || Way(here.Goal, default, -1, door) is not CrowdWay home) continue;
                p.Legs[i].Add(new CrowdLeg { Start = leaves, Lag = 0, Speed = 1.32, Way = home, Goal = home.At(home.Length, out double y), Yaw = y, Prop = Has(i) });
            }
        }

        /// <summary>The first part of a way.</summary>
        private static CrowdWay Cut(CrowdWay way, double length)
        {
            var points = new List<GroundPoint>();
            for (int i = 0; i < way.Points.Length && way.RunOf(i) < length; i++) points.Add(way.Points[i]);
            points.Add(way.At(length, out _));
            return new CrowdWay(points) { OutAt = way.OutAt, From = way.From };
        }

        /// <summary>A way that begins further back.</summary>
        private static CrowdWay Joined(GroundPoint from, CrowdWay way)
        {
            var points = new List<GroundPoint> { from };
            foreach (GroundPoint p in way.Points) if (p.DistanceTo(from.X, from.Z) > 0.6) points.Add(p);
            return new CrowdWay(points);
        }
    }
}

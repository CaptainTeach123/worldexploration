#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>One thing that somebody in the crowd does for so many seconds.</summary>
    internal readonly struct CrowdAct
    {
        public readonly string Name;
        public readonly double Seconds;
        public CrowdAct(string name, double seconds) { Name = name; Seconds = seconds; }
    }

    /// <summary>A way through the town, as one line with the length up to each of its points.</summary>
    internal sealed class CrowdWay
    {
        public readonly GroundPoint[] Points;
        private readonly double[] _run;
        /// <summary>From this length on they are out of the door, and beyond that one they are behind the next. Below 0 or endless when there is no door.</summary>
        public double OutAt = -1e9, InAt = 1e9;
        /// <summary>Numbers of the doors at either end, or -1.</summary>
        public int From = -1, To = -1;

        public CrowdWay(IReadOnlyList<GroundPoint> points)
        {
            Points = new GroundPoint[points.Count]; _run = new double[points.Count];
            for (int i = 0; i < Points.Length; i++) { Points[i] = points[i]; if (i > 0) _run[i] = _run[i - 1] + points[i].DistanceTo(points[i - 1].X, points[i - 1].Z); }
        }

        public double Length => _run[_run.Length - 1];
        public double RunOf(int i) => _run[i];

        /// <summary>The place at a length, and the direction there. Before the start and beyond the end the line goes on straight.</summary>
        public GroundPoint At(double s, out double yaw)
        {
            int i = 0;
            while (i < _run.Length - 2 && s > _run[i + 1]) i++;
            GroundPoint a = Points[i], b = Points[Math.Min(i + 1, Points.Length - 1)];
            double l = Math.Max(1e-6, a.DistanceTo(b.X, b.Z)), t = (s - _run[i]) / l;
            yaw = GameMath.Heading(b.X - a.X, b.Z - a.Z);
            return new GroundPoint(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
        }
    }

    /// <summary>A walk, and what is done at the end of it until the next walk begins.</summary>
    internal sealed class CrowdLeg
    {
        /// <summary>Seconds of the day, without the stillness of noon.</summary>
        public double Start;
        public double Speed = 1.1;
        public CrowdWay Way = null!;
        /// <summary>Where this one stands in the end, which way they face, and what they do there in this order. The last is kept up.</summary>
        public GroundPoint Goal;
        public double Yaw;
        public CrowdAct[] Acts = Array.Empty<CrowdAct>();
        public string? Prop, PropThere;
        /// <summary>Metres behind the first of the party, when it is not the usual number of that member.</summary>
        public double Lag = double.NaN;
        /// <summary>On this way they go with their leader as one body.</summary>
        public bool IsTogether;
        /// <summary>Like that of the member, but only for this errand. Not a number when it is the usual one.</summary>
        public double Hardiness = double.NaN;

        /// <summary>When the last of a party has come to stand, with a little time to turn round.</summary>
        public double Arrives(double behind) => Start + (Way.Length + (double.IsNaN(Lag) ? behind : Lag)) / Speed + 1.2;
    }

    /// <summary>Somebody without a name, for one day.</summary>
    internal sealed class CrowdMember
    {
        public int Id, Look, Party;
        /// <summary>From 0 to 1. In the rain those above 0.6 stay indoors, and in a storm nearly everybody.</summary>
        public double Hardiness;
        /// <summary>Metres to the right of the way and behind the first of the party.</summary>
        public double Right, Behind;
        /// <summary>Goes with somebody else as one body, as those do who carry a thing together. The number of the member who leads, or -1.</summary>
        public int Leader = -1;
        public bool IsChild, IsOld, IsMan;
        /// <summary>Belongs to a procession. Everybody else gives way.</summary>
        public bool IsSolemn;
        public CrowdLeg[] Legs = Array.Empty<CrowdLeg>();
        /// <summary>Room that a leader needs for all whom they lead.</summary>
        public double Body = 0.3;

        /// <summary>The walk of this moment, or -1 before the first.</summary>
        public int LegAt(double t)
        {
            int i = -1;
            while (i + 1 < Legs.Length && Legs[i + 1].Start <= t) i++;
            return i;
        }

        /// <summary>How far along the way of a leg they should be. It may be below nothing for those who come last.</summary>
        public double Along(CrowdLeg l, double t) => Math.Min(l.Way.Length, (t - l.Start) * l.Speed - (double.IsNaN(l.Lag) ? Behind : l.Lag));

        public bool IsHidden(double t)
        {
            int i = LegAt(t);
            if (i < 0) return true;
            CrowdLeg l = Legs[i];
            double s = Along(l, t);
            return s < l.Way.OutAt || s >= l.Way.InAt || (l.Way.To >= 0 && s >= l.Way.Length - 0.05);
        }

        /// <summary>Where they would be if nobody ever stood in their way.</summary>
        public GroundPoint PlaceAt(double t, out double yaw)
        {
            int i = LegAt(t);
            if (i < 0) { yaw = 0; return Legs.Length > 0 ? Legs[0].Way.Points[0] : default; }
            CrowdLeg l = Legs[i];
            double s = Along(l, t);
            if (s >= l.Way.Length - 0.3) { yaw = l.Yaw; return l.Goal; }
            GroundPoint p = l.Way.At(s, out yaw);
            return GroundPoint.FromLocal(p.X, p.Z, yaw, -Right, 0);
        }
    }

    /// <summary>Everybody without a name, for one day, and the funeral or the penitents if it is their day.</summary>
    internal sealed class CrowdPlan
    {
        public int Day;
        public CrowdMember[] Members = Array.Empty<CrowdMember>();
        /// <summary>The member who leads those under the coffin, or -1.</summary>
        public int Coffin = -1;
        /// <summary>Where the coffin is set down, and when.</summary>
        public GroundPoint Grave;
        public double GraveYaw, SetDown = double.PositiveInfinity;

        public int CountOut(double t) { int n = 0; foreach (CrowdMember m in Members) if (!m.IsHidden(t)) n++; return n; }
    }
}

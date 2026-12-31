#nullable enable
using System;

namespace LongNight.Rules
{
    // What keeps the crowd to its plan: whoever is late catches up, nobody is left in the street at night, and a funeral that is broken off stays so.
    public sealed partial class StreetCrowd
    {
        /// <summary>Whoever should be further than this from their door is not sent out of it any more.</summary>
        private const double LateOut = 14;
        /// <summary>Seconds in which four let a coffin down when they have to run.</summary>
        private const double Lowering = 0.9;

        private bool _isLate, _isBroken, _wasLeft;
        private GroundPoint _left;
        private double _leftYaw, _leftAt;

        private static bool IsTogether(Agent a, CrowdLeg l) => l.IsTogether && !a.IsFree;

        // --- Late ---

        /// <summary>
        /// Beyond the edge of the picture nobody is late: they are let go and stand where the plan has them. So two players who meet see the
        /// same people in the same places, whoever was in the way of whom before.
        /// </summary>
        private void PutRight()
        {
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                Agent a = _shown[i];
                if (IsLed(a) || a.IsFree || (a.Flight != null && !a.IsDetour) || GameMath.Distance(a.X, a.Z, _now.X, _now.Z) < Unseen + 0.5 || a.M.IsHidden(_t)) continue;
                int leg = a.M.LegAt(_t);
                CrowdLeg l = a.M.Legs[leg];
                double s = a.M.Along(l, _t);
                if ((l.Way.From >= 0 && s < Doorway + 1) || (l.Way.To >= 0 && s > l.Way.Length - Doorway - 1)) continue;
                GroundPoint p = PlaceOf(a, l, s, out double yaw);
                if (GameMath.Distance(p.X, p.Z, _now.X, _now.Z) < Unseen + 0.5 || p.DistanceTo(a.CX, a.CZ) < 1.5) continue;
                Forget(a); i = Math.Min(i, _shown.Count);
                if (ComesOut(a.M, leg) && TryStand(ref p, 0.75)) Place(a, leg, Math.Max(0, s), p, yaw);
            }
        }

        /// <summary>Somebody who has missed a stop altogether goes to the next one by the shortest way.</summary>
        private void CatchUp(Agent a, int leg)
        {
            CrowdLeg l = a.M.Legs[leg];
            if (_hasSearched || IsTogether(a, l) || a.M.IsSolemn) return;
            _hasSearched = true;
            bool endsInDoor = l.Way.To >= 0;
            GroundPoint goal = endsInDoor ? l.Way.Points[l.Way.Points.Length - 2] : l.Goal;
            if (!_grid.TryFind(a.CX, a.CZ, goal, _path)) return;
            Turn(a, leg);
            _path.Insert(0, new GroundPoint(a.CX, a.CZ)); if (endsInDoor) _path.Add(l.Way.Points[l.Way.Points.Length - 1]);
            a.Flight = new CrowdWay(_path) { To = l.Way.To }; a.IsDetour = true;
        }

        /// <summary>
        /// Notices who has not moved although they want to. By day they may wait a good while. Once the streets have to be empty, nothing
        /// holds them up any more after a few seconds.
        /// </summary>
        private void GetOn(Agent a)
        {
            bool isPair = IsTogether(a, a.M.Legs[a.Leg]), rests = !_isLate && (a.HasArrived || (a.Held <= 0 && !isPair));
            if (rests || GameMath.Distance(a.CX, a.CZ, a.StuckX, a.StuckZ) > 0.5) { a.StuckAt = _clock; a.StuckX = a.CX; a.StuckZ = a.CZ; if (rests || (!_isLate && a.S > a.GhostAt + 2 && !_solids.IsBlocked(a.CX, a.CZ, Body) && !IsStoodOnByOthers(a, new GroundPoint(a.CX, a.CZ)))) a.IsGhost = false; return; }
            if (_clock - a.StuckAt < (_isLate ? 3 : 14) || (!_isLate && a.M.IsSolemn)) return;
            if (!a.IsGhost) a.GhostAt = a.S;
            a.IsGhost = true;
            // A player who stands on the step does not have to be walked through. There are other houses.
            CrowdWay way = a.Flight ?? a.M.Legs[a.Leg].Way;
            if (_isLate && !isPair && way.To >= 0 && a.S < way.Length - Doorway + 0.2 && IsPlayerAt(way.Points[way.Points.Length - 2], 1.3) && RunIn(a)) { a.IsGhost = false; a.StuckAt = _clock; }
        }

        /// <summary>Two who carry something between them and get no further. Whoever stands in their way steps out of it.</summary>
        private bool Insists(Agent a) { Agent lead = a.Leader ?? a; return !lead.M.IsSolemn && lead.IsShown && !lead.HasArrived && IsTogether(lead, lead.M.Legs[lead.Leg]) && _clock - lead.StuckAt > 1.5; }

        private bool IsPlayerAt(GroundPoint p, double room)
        {
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (_now.Others[i].IsPlayer && GameMath.Distance(_now.Others[i].X, _now.Others[i].Z, p.X, p.Z) < room) return true;
            return false;
        }

        /// <summary>Walls and the crowd do not hold up a ghost, but it still goes round players and those with names, on the side that is open.</summary>
        private GroundPoint Round(Agent a, GroundPoint p, double yaw)
        {
            if (_now.Others == null) return p;
            double room = IsTogether(a, a.M.Legs[a.Leg]) ? 1.35 : 0.75;
            double fx = StableMath.Sin(yaw), fz = StableMath.Cos(yaw);
            for (int i = 0; i < _now.Others.Count; i++)
            {
                double dx = p.X - _now.Others[i].X, dz = p.Z - _now.Others[i].Z, ahead = dx * fx + dz * fz, side = dx * fz - dz * fx;
                if (Math.Abs(ahead) >= room + 0.5 || Math.Abs(side) >= room) continue;
                int to = a.CX * fz - a.CZ * fx > _now.Others[i].X * fz - _now.Others[i].Z * fx ? 1 : -1;
                double off = room * GameMath.Clamp((room + 0.5 - Math.Abs(ahead)) / 0.5) * to - side;
                if (off * to > 0) p = new GroundPoint(p.X + fz * off, p.Z - fx * off);
            }
            return p;
        }

        /// <summary>The last who are out when it gets dark go into the nearest house.</summary>
        private bool Curfew(Agent a)
        {
            if (!_isLate) return false;
            if (a.Flight != null && !a.IsDetour) return true;
            CrowdWay own = a.Flight ?? a.M.Legs[a.Leg].Way;
            return (own.To < 0 || own.Length - a.S > 9) && RunIn(a);
        }

        // --- A funeral that is broken off ---

        /// <summary>When a hunt comes while the coffin is on its way, they set it down where they are and run. It lies there until the next day.</summary>
        private void BreakUp()
        {
            if (!_isAfraid || _isBroken || _plan!.Coffin < 0) return;
            Agent bier = _agents[_plan.Coffin];
            if (_t < bier.M.Legs[0].Start || _t >= _plan.SetDown) return;
            double s = bier.IsShown ? bier.S : bier.M.Along(bier.M.Legs[0], _t);
            // Not in the middle of the door. They finish that first.
            if (bier.IsShown && s < Doorway + 1.1) return;
            _isBroken = true;
            foreach (Agent a in _agents) if (a.M.IsSolemn) { a.IsFree = true; a.CX = a.X; a.CZ = a.Z; }
            if (s < Doorway + 1.1) return;
            _left = bier.IsShown ? new GroundPoint(_coffinWas.X, _coffinWas.Z) : bier.M.Legs[0].Way.At(s, out _leftYaw);
            if (bier.IsShown) _leftYaw = bier.Yaw; else if (_left.DistanceTo(_now.X, _now.Z) < Unseen) return;
            _wasLeft = true; _leftAt = _clock;
            foreach (Agent a in _agents) if (a == bier || a.Leader == bier) a.LowersUntil = _clock + Lowering;
        }

        /// <summary>A coffin in the street is walked round.</summary>
        private bool IsAtCoffin(Agent a, double x, double z)
        {
            if (!_wasLeft || a.IsFree) return false;
            for (int i = -1; i <= 1; i++) if (IsNearer(a, x, z, _left.X + StableMath.Sin(_leftYaw) * i * 0.6, _left.Z + StableMath.Cos(_leftYaw) * i * 0.6, 0.62)) return true;
            return false;
        }
    }
}

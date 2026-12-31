#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // How they walk: after the clock, along their way, round one another, and out of the way of everybody who matters more.
    public sealed partial class StreetCrowd
    {
        private const double LookAhead = 2.4, Body = 0.32, Haste = 1.65;
        /// <summary>From the place behind a door to where they are out in the open.</summary>
        private const double Doorway = HouseDoor.Outside + HouseDoor.Inside;

        private struct Aim { public double Facing, Pace, Left, AsideX, AsideZ; public bool Hurry; }

        private bool _hasSearched;
        private readonly List<GroundPoint> _path = new List<GroundPoint>();

        private void StepOne(Agent a)
        {
            CrowdMember m = a.M;
            int now = m.LegAt(_t);
            if (now < 0) { a.IsShown = false; return; }
            if (a.IsFree && _clock < a.LowersUntil) { a.Speed = 0; Show(a, Pastime.Load); return; }
            GetOn(a);
            CrowdLeg l = m.Legs[a.Leg];
            double solemn = Solemn(a, out Agent? passing);
            bool isStill = TownDay.IsStill(_seconds, _now.Cycle), flees = Flee(a) || Curfew(a);
            // The next errand waits until they have come to the end of this one, unless that is out of reach by now.
            if (now > a.Leg && !flees)
            {
                if (l.Way.To >= 0) { if (a.S >= (a.Flight ?? l.Way).Length - 0.2) { GoIn(a); return; } }
                else if (a.HasArrived || l.Goal.DistanceTo(a.X, a.Z) < 1.5 || a.Held > 6) { Turn(a, a.Leg + 1); l = m.Legs[a.Leg]; }
                else if (_t - m.Legs[now].Start > 8) { CatchUp(a, now); l = m.Legs[a.Leg]; }
            }
            CrowdWay way = a.Flight ?? l.Way;
            if (IsTogether(a, l)) Spread(a);
            // On another way to the same goal they are late or early by what is left of it.
            double should = flees || a.Leg < now ? way.Length : m.Along(l, _t) + (a.IsDetour ? way.Length - l.Way.Length : 0), most = should - a.S > 3 ? Haste : 1.4, pace = flees ? _isAfraid ? 3.1 : 1.7 : Math.Min(2.7, l.Speed * GameMath.Clamp(1 + (should - a.S) * 0.35, 0.35, most));
            FindDoor(a, way);
            bool isInDoor = a.IsGhost || (!a.HasArrived && ((way.From >= 0 && a.S < Doorway) || (way.To >= 0 && a.S > way.Length - Doorway)));
            var aim = new Aim { Facing = a.Yaw };
            bool stands = false;
            if (_clock < a.WaitsUntil) { }
            else if (isStill && !isInDoor && !flees) stands = true;
            else if (passing != null && solemn < 5 && !isInDoor && !flees && !(a.HasArrived && Stays(a.Act))) { stands = true; aim.Facing = GameMath.Heading(passing.X - a.X, passing.Z - a.Z); }
            else if (a.HasArrived && !flees) Settle(a, l, ref aim);
            else Go(a, l, way, should, pace, isInDoor, ref aim);
            if (stands) a.StuckAt = _clock;
            if (isInDoor) { Pass(a, way, aim); a.MarkAt = _clock; return; }
            Reroute(a, l, aim.Pace);
            Skirt(a, ref aim);
            GiveWay(a, ref aim);
            TurnAndPace(a, ref aim);
            Move(a, aim);
            if (stands && a.Speed < 0.1) Honour(a, isStill); else Perform(a, l);
            Notice(a);
        }

        /// <summary>
        /// Whoever stands between the step and the hall has come as far as the door, by whatever way. Otherwise somebody who was pushed past
        /// the step would look for the way back to it for ever.
        /// </summary>
        private static void FindDoor(Agent a, CrowdWay way)
        {
            if (way.To < 0 || a.HasArrived || a.S > way.Length - Doorway) return;
            GroundPoint step = way.Points[way.Points.Length - 2], hall = way.Points[way.Points.Length - 1];
            double dx = (hall.X - step.X) / Doorway, dz = (hall.Z - step.Z) / Doorway, x = a.CX - step.X, z = a.CZ - step.Z, along = x * dx + z * dz;
            if (along > 0.02 && along < Doorway && Math.Abs(x * dz - z * dx) < 0.75) a.S = way.Length - Doorway + along;
        }

        // --- Along the way ---

        private void Go(Agent a, CrowdLeg l, CrowdWay way, double should, double pace, bool isInDoor, ref Aim aim)
        {
            // Not before their time: the last of a party waits until the first has gone ahead.
            if (should < 0 && a.S <= 0 && way.From < 0) return;
            bool endsInDoor = way.To >= 0;
            GroundPoint goal = a.Flight != null ? way.Points[way.Points.Length - 1] : l.Goal;
            double left = way.Length - a.S;
            if (!endsInDoor && left < 2.2)
            {
                left = goal.DistanceTo(a.CX, a.CZ);
                if (left < 0.17 || (left < 0.9 && a.Held > 2)) { a.HasArrived = true; a.Held = 0; if (a.IsDetour) { a.Flight = null; a.IsDetour = false; a.S = l.Way.Length; } if (!IsTogether(a, l)) Dress(a, l); return; }
                aim.Facing = GameMath.Heading(goal.X - a.CX, goal.Z - a.CZ);
            }
            else
            {
                GroundPoint p = way.At(Math.Min(way.Length, a.S + (isInDoor ? 0.7 : 1.1)), out double yaw);
                double aside = IsTogether(a, l) || isInDoor ? 0 : a.M.Right * GameMath.Clamp((left - 2) / 3) * (way.From >= 0 ? GameMath.Clamp((a.S - Doorway) / 2) : 1);
                if (endsInDoor && left < Doorway + 2.5) aside = 0;
                if (Math.Abs(aside) > 0.05) { GroundPoint q = GroundPoint.FromLocal(p.X, p.Z, yaw, -aside, 0); if (_grid.IsOpen(q.X, q.Z, 2)) p = q; }
                aim.Facing = GameMath.Heading(p.X - a.CX, p.Z - a.CZ);
                left = Math.Max(left, 1);
            }
            aim.Left = left;
            aim.Pace = endsInDoor ? pace : Math.Min(pace, Math.Sqrt(2 * 1.1 * Math.Max(0, left - 0.06)) + 0.08);
            // Somebody else is in the door.
            if (endsInDoor && !isInDoor && way.Length - a.S < Doorway + 0.9 && IsDoorTaken(a, way)) aim.Pace = 0;
        }

        private bool IsDoorTaken(Agent a, CrowdWay way)
        {
            GroundPoint step = way.Points[way.Points.Length - 2], hall = way.Points[way.Points.Length - 1];
            foreach (Agent o in _shown)
            {
                if (o == a || !o.IsShown) continue;
                CrowdWay w = o.Flight ?? o.M.Legs[o.Leg].Way;
                if ((w.To == way.To && w.Length - o.S < Doorway && w.Length - o.S < way.Length - a.S) || (w.From == way.To && o.S < Doorway + 0.5) || GameMath.Distance(o.X, o.Z, hall.X, hall.Z) < 1) return true;
            }
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (GameMath.Distance(_now.Others[i].X, _now.Others[i].Z, step.X, step.Z) < 0.9) return true;
            return false;
        }

        /// <summary>Straight through a door, where walls do not count but other people do.</summary>
        private void Pass(Agent a, CrowdWay way, Aim aim)
        {
            GiveSpace(a, ref aim);
            TurnAndPace(a, ref aim);
            double s = a.S + Math.Min(a.Speed, 1.6) * Fixed;
            GroundPoint p = way.At(Math.Min(s, way.Length), out double along);
            if (a.IsGhost) p = Round(a, p, along);
            double x = a.CX + (p.X - a.CX) * 0.35, z = a.CZ + (p.Z - a.CZ) * 0.35, step = GameMath.Distance(x, z, a.CX, a.CZ), most = 1.9 * Fixed;
            if (step > most) { x = a.CX + (x - a.CX) * most / step; z = a.CZ + (z - a.CZ) * most / step; }
            if (!a.IsGhost && IsCrowded(a, x, z, way.To)) { a.Speed = 0; Stand(a); Show(a, "move"); return; }
            a.CX = x; a.CZ = z; a.S = s; Stand(a);
            a.Y = _solids.GroundHeight(a.X, a.Z);
            Show(a, "move");
            if (way.To >= 0 && a.S >= way.Length - 0.05) GoIn(a);
        }

        private void GoIn(Agent a) { a.IsShown = false; a.BackAt = _clock + Indoors; }

        /// <summary>The middle of one is where they are. The middle of four is not.</summary>
        private void Stand(Agent a) { if (IsTogether(a, a.M.Legs[a.Leg]) && (a.Flight == null || a.IsDetour)) Offset(a); else { a.X = a.CX; a.Z = a.CZ; } }

        private void GiveSpace(Agent a, ref Aim aim)
        {
            if (_now.Others == null || aim.Pace <= 0) return;
            for (int i = 0; i < _now.Others.Count; i++)
            {
                double dx = _now.Others[i].X - a.X, dz = _now.Others[i].Z - a.Z, d = StableMath.Hypot(dx, dz);
                if (d < 1.1 && dx * StableMath.Sin(a.Yaw) + dz * StableMath.Cos(a.Yaw) > 0) { a.Held += Fixed; if (a.Held < 5) aim.Pace = 0; }
            }
        }

        // --- Where they stop ---

        private void Settle(Agent a, CrowdLeg l, ref Aim aim)
        {
            aim.Facing = IsTogether(a, l) ? a.Yaw : l.Yaw;
            if (IsTogether(a, l)) return;
            double off = l.Goal.DistanceTo(a.X, a.Z);
            // Whoever stepped aside for somebody goes back when they have passed.
            if (off < 0.4 || IsStoodOnByOthers(a, l.Goal)) return;
            aim.Facing = GameMath.Heading(l.Goal.X - a.X, l.Goal.Z - a.Z); aim.Left = off; aim.Pace = Math.Min(0.8, Math.Sqrt(2 * Math.Max(0, off - 0.05)) + 0.05);
        }

        private bool IsStoodOnByOthers(Agent a, GroundPoint p)
        {
            foreach (Agent o in _shown) if (o != a && o.IsShown && GameMath.Distance(o.X, o.Z, p.X, p.Z) < 0.62) return true;
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (GameMath.Distance(_now.Others[i].X, _now.Others[i].Z, p.X, p.Z) < 0.95) return true;
            return false;
        }

        /// <summary>What they do at this moment, by the clock, so that two who do something together stay together.</summary>
        private void Perform(Agent a, CrowdLeg l)
        {
            double since = _t - l.Arrives(a.M.Behind);
            if (!a.HasArrived || since < 0 || a.Speed > 0.12 || l.Acts.Length == 0 || (a.Flight != null && !a.IsDetour) || (!IsTogether(a, l) && l.Goal.DistanceTo(a.X, a.Z) > 0.62)) { if (a.Speed > 0.12 || a.Act == "move") Show(a, "move"); else if (a.Speed < 0.05) Show(a, a.HasArrived && l.Acts.Length > 0 && since >= 0 ? a.Act : "move"); if (!a.HasArrived) Dress(a, l); else if (since >= 0) Dress(a, l); return; }
            int i = 0;
            while (i < l.Acts.Length - 1 && since >= l.Acts[i].Seconds) { since -= l.Acts[i].Seconds; i++; }
            Dress(a, l);
            if (a.Act == l.Acts[i].Name && Math.Abs(_clock - since - a.ActBegan) < 0.4) return;
            a.Act = l.Acts[i].Name; a.ActBegan = _clock - since;
        }

        private void Show(Agent a, string act) { if (a.Act == act) return; a.Act = act; a.ActBegan = _clock; }

        /// <summary>Whoever sits, kneels or works on the ground does not get up for it.</summary>
        private static bool Stays(string act) => act == Pastime.Sit || act == Pastime.Beg || act == Pastime.Kneel || act == Pastime.Scrub;

        /// <summary>For the noon bell and for the dead: they stand, look, and cross themselves, not all at the same moment.</summary>
        private void Honour(Agent a, bool isBell)
        {
            if (a.HasArrived && Stays(a.Act)) return;
            if (a.Act == Pastime.Cross || a.Act == Pastime.LookUp || a.Act == Pastime.Mourn)
            {
                if (a.Act == Pastime.Cross && _clock - a.ActBegan > 5.5) Show(a, Pastime.Mourn);
                return;
            }
            Show(a, isBell && a.M.Id % 3 == 0 ? Pastime.LookUp : Pastime.Cross); a.ActBegan = _clock + a.M.Id * 37 % 13 * 0.08;
        }

        // --- Fear ---

        private bool Flee(Agent a)
        {
            if (!_isAfraid) return a.Flight != null && !a.IsDetour;
            if (a.Flight != null && !a.IsDetour) return true;
            CrowdWay own = a.Flight ?? a.M.Legs[a.Leg].Way;
            if (own.To >= 0 && own.Length - a.S < 9) return false;
            if (own.From >= 0 && a.S < Doorway) return false;
            return RunIn(a);
        }

        /// <summary>Gives them a way into the nearest house, whatever they were about to do.</summary>
        private bool RunIn(Agent a)
        {
            if (_hasSearched) return false;
            _hasSearched = true;
            HouseDoor? best = null;
            double least = 60;
            foreach (HouseDoor d in _doorsOfTown ??= _planner.Result.Doors) { double l = d.Step.DistanceTo(a.X, a.Z) + (d.Number * 7 + a.M.Id * 3) % 9; if (d.IsUsable && l < least && !CrowdSpots.IsShopFront(d.Sill.X, d.Sill.Z) && !IsPlayerAt(d.Step, 1.6)) { least = l; best = d; } }
            if (best == null || !_grid.TryFind(a.X, a.Z, best.Step, _path)) return false;
            _path.Insert(0, new GroundPoint(a.X, a.Z)); _path.Add(best.Hall);
            a.Flight = new CrowdWay(_path) { To = best.Number }; a.IsDetour = false; a.S = 0; a.HasArrived = false; a.Prop = null; a.CX = a.X; a.CZ = a.Z;
            return true;
        }
        private IReadOnlyList<HouseDoor>? _doorsOfTown;

        /// <summary>Whoever gets no further looks for another way to the same place.</summary>
        private void Reroute(Agent a, CrowdLeg l, double wanted)
        {
            if (wanted < 0.15 || GameMath.Distance(a.CX, a.CZ, a.MarkX, a.MarkZ) > 0.5) { a.MarkAt = _clock; a.MarkX = a.CX; a.MarkZ = a.CZ; return; }
            // Two with a hamper need a wide way, and the grid only knows narrow ones. The others let them through: see Insists.
            if (_clock - a.MarkAt < 2 || _hasSearched || (!a.M.IsSolemn && IsTogether(a, l))) return;
            _hasSearched = true; a.MarkAt = _clock;
            CrowdWay way = a.Flight ?? l.Way;
            bool endsInDoor = way.To >= 0;
            GroundPoint goal = endsInDoor ? way.Points[way.Points.Length - 2] : l.Goal;
            _grid.ClearMarks();
            foreach (Agent o in _shown) if (o != a && o.IsShown && o.Speed < 0.2) _grid.Mark(o.X, o.Z);
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) _grid.Mark(_now.Others[i].X, _now.Others[i].Z);
            if (_wasLeft) for (int i = -1; i <= 1; i++) _grid.Mark(_left.X + StableMath.Sin(_leftYaw) * i * 0.6, _left.Z + StableMath.Cos(_leftYaw) * i * 0.6);
            if (!_grid.TryFind(a.CX, a.CZ, goal, _path, true)) return;
            _path.Insert(0, new GroundPoint(a.CX, a.CZ)); if (endsInDoor) _path.Add(way.Points[way.Points.Length - 1]);
            a.IsDetour = a.Flight == null || a.IsDetour; a.Flight = new CrowdWay(_path) { To = way.To }; a.S = 0; a.SideUntil = 0;
        }

        // --- Others ---

        /// <summary>The nearest of a procession that is on its way, unless they belong to it.</summary>
        private double Solemn(Agent a, out Agent? nearest)
        {
            nearest = null;
            double least = 1e9;
            if (a.M.IsSolemn) return least;
            foreach (Agent o in _shown)
            {
                if (!o.IsShown || !o.M.IsSolemn || o.Speed < 0.3) continue;
                double d = GameMath.Distance(o.X, o.Z, a.X, a.Z);
                if (d < least) { least = d; nearest = o; }
            }
            return least;
        }

        private void Notice(Agent a)
        {
            double d = GameMath.Distance(a.X, a.Z, _now.X, _now.Z);
            if (d < 5 && _clock - a.NoticedAt > 60 && a.M.Id * 13 % 5 < 3) a.NoticedAt = _clock + a.M.Id % 4 * 0.2;
            if (_clock - a.SignBegan < 25 || a.M.IsSolemn) return;
            if (d < 2.6 && a.M.Id % 2 == 0 && _clock - a.NoticedAt < 4) { a.Sign = Pastime.Greet; a.SignBegan = _clock; return; }
            // Two who meet on the way.
            if (a.Speed < 0.5) return;
            foreach (Agent o in _shown)
            {
                if (o == a || o.Speed < 0.5 || o.M.Party == a.M.Party || o.M.IsSolemn || (o.M.Id * 31 + a.M.Id * 31) % 3 != 0) continue;
                double dx = o.X - a.X, dz = o.Z - a.Z;
                if (dx * dx + dz * dz > 3 * 3 || StableMath.Cos(o.Yaw - a.Yaw) > -0.6 || dx * StableMath.Sin(a.Yaw) + dz * StableMath.Cos(a.Yaw) < 0.8) continue;
                a.Sign = a.M.Id % 4 == 1 ? Pastime.Hail : Pastime.Greet; a.SignBegan = _clock;
                if (_clock - o.SignBegan > 25) { o.Sign = Pastime.Greet; o.SignBegan = _clock + 0.35; }
                return;
            }
        }

        // --- Steering, after the manner of TownFolk ---

        /// <summary>
        /// Looks for the direction nearest to the wanted one in which nobody stands, three metres ahead. Whoever sees a player in the middle of
        /// the street goes round them in a curve, and does not stop in front of them first.
        /// </summary>
        private void Skirt(Agent a, ref Aim aim)
        {
            if (aim.Pace <= 0.1 || a.HasArrived || (a.M.IsSolemn && IsTogether(a, a.M.Legs[a.Leg]))) { a.Skirts = 0; return; }
            double body = IsTogether(a, a.M.Legs[a.Leg]) ? a.M.Body : Body, reach = Math.Min(3, aim.Left - 0.25);
            _standing.Clear();
            foreach (Agent o in _shown)
                if (o != a && o.IsShown && o.Speed < 0.2 && o.Leader != a && !IsBehindDoor(o) && (Math.Abs(o.X - a.CX) < 3.6 && Math.Abs(o.Z - a.CZ) < 3.6)) _standing.Add((o.X - a.CX, o.Z - a.CZ, body + (o.M.Party == a.M.Party ? 0.32 : 0.42)));
            if (_now.Others != null)
                for (int i = 0; i < _now.Others.Count; i++)
                {
                    CrowdOther o = _now.Others[i];
                    if (o.VelocityX * o.VelocityX + o.VelocityZ * o.VelocityZ < 0.09 && Math.Abs(o.X - a.CX) < 3.6 && Math.Abs(o.Z - a.CZ) < 3.6) _standing.Add((o.X - a.CX, o.Z - a.CZ, body + 0.56));
                }
            if (_standing.Count == 0) { a.Skirts = 0; return; }
            // The side they have chosen is tried first, so that nobody goes to and fro before somebody.
            int side = a.Skirts < 0 ? -1 : 1;
            for (int i = 0; i <= 14; i++)
            {
                double off = (i + 1) / 2 * 0.2 * (i % 2 == 1 ? side : -side);
                if (!IsFreeAhead(a, aim.Facing + off, reach, off != 0)) continue;
                a.Skirts = off; aim.Facing += off;
                return;
            }
            a.Skirts = 0;
        }
        private readonly List<(double X, double Z, double Room)> _standing = new List<(double, double, double)>();

        private bool IsFreeAhead(Agent a, double yaw, double reach, bool minds)
        {
            double fx = StableMath.Sin(yaw), fz = StableMath.Cos(yaw);
            foreach ((double x, double z, double room) in _standing)
            {
                double ahead = x * fx + z * fz;
                if (ahead <= 0 || ahead > reach) continue;
                double side = Math.Abs(x * fz - z * fx);
                // Whoever is already close to somebody only has to get away from them.
                if (side < Math.Min(room, 0.96 * Math.Sqrt(x * x + z * z))) return false;
            }
            return !minds || (_grid.IsOpen(a.CX + fx * 0.8, a.CZ + fz * 0.8) && _grid.IsOpen(a.CX + fx * 1.6, a.CZ + fz * 1.6));
        }

        private void GiveWay(Agent a, ref Aim aim)
        {
            double fx = StableMath.Sin(a.Yaw), fz = StableMath.Cos(a.Yaw), body = IsTogether(a, a.M.Legs[a.Leg]) ? a.M.Body : Body;
            foreach (Agent o in _shown)
            {
                if (o == a || !o.IsShown || (o.Leader == a && IsLed(o)) || IsBehindDoor(o)) continue;
                // Those of one party keep together, and only just do not touch. A procession goes on, and the others make way for it.
                double room = o.M.Party == a.M.Party ? 0.66 : 0.82 + body - Body;
                if (a.M.IsSolemn && !o.M.IsSolemn) room = 0.62;
                bool insists = Insists(o); if (insists) room = 1.15;
                Avoid(a, o.X, o.Z, o.VelocityX, o.VelocityZ, room, insists || (o.M.IsSolemn && !a.M.IsSolemn), fx, fz, ref aim);
            }
            if (_now.Others == null) return;
            for (int i = 0; i < _now.Others.Count; i++)
            {
                CrowdOther o = _now.Others[i];
                Dodge(a, o.X, o.Z, o.VelocityX, o.VelocityZ, 0.86 + body - Body, ref aim);
                Avoid(a, o.X, o.Z, o.VelocityX, o.VelocityZ, (o.IsFierce ? 1.9 : 0.86) + body - Body, true, fx, fz, ref aim);
            }
        }

        private bool IsBehindDoor(Agent o) { CrowdWay w = o.Flight ?? o.M.Legs[o.Leg].Way; return (w.From >= 0 && o.S < HouseDoor.Inside) || (w.To >= 0 && w.Length - o.S < HouseDoor.Inside); }

        /// <summary>
        /// Somebody comes who is faster than people walk: a player who runs, or a child. They are seen from further away, and whoever is in
        /// their line steps out of it before they are there.
        /// </summary>
        private void Dodge(Agent a, double x, double z, double vx, double vz, double room, ref Aim aim)
        {
            double speed = vx * vx + vz * vz;
            if (speed < Fast * Fast) return;
            double dx = a.CX - x, dz = a.CZ - z, rx = vx - a.VelocityX, rz = vz - a.VelocityZ, r = rx * rx + rz * rz;
            if (r < 1) return;
            double when = (dx * rx + dz * rz) / r;
            if (when <= 0 || when > 1.7) return;
            // How far beside them the other one would go by, and to which side.
            double mx = dx - rx * when, mz = dz - rz * when, miss = StableMath.Hypot(mx, mz);
            room += 0.12;
            speed = Math.Sqrt(speed);
            double sx = -vz / speed, sz = vx / speed, at = dx * sx + dz * sz, side = Math.Abs(at) > 0.2 ? at : mx * sx + mz * sz, own = (StableMath.Sin(a.Yaw) * sx + StableMath.Cos(a.Yaw) * sz) * at;
            // Nobody walks into the line just before the other one comes by.
            if (own < 0 && miss < room + 0.7) aim.Pace *= 0.1;
            if (miss >= room) return;
            // On the side on which they are already. Only from the very middle they go to where their own way leads.
            if (a.DodgeUntil < _clock) { a.DodgeSide = side >= 0 ? 1 : -1; if (!_grid.IsOpen(a.CX + sx * a.DodgeSide * 0.8, a.CZ + sz * a.DodgeSide * 0.8)) a.DodgeSide = -a.DodgeSide; }
            a.DodgeUntil = _clock + 0.6;
            double push = GameMath.Clamp((room - at * a.DodgeSide) / Math.Max(0.25, when - 0.1), 0, 1.5);
            aim.Hurry = true; aim.AsideX += sx * a.DodgeSide * push; aim.AsideZ += sz * a.DodgeSide * push;
        }
        private const double Fast = 1.25;

        private void Avoid(Agent a, double x, double z, double vx, double vz, double room, bool isStrong, double fx, double fz, ref Aim aim)
        {
            double dx = x - a.CX, dz = z - a.CZ;
            if (Math.Abs(dx) > LookAhead || Math.Abs(dz) > LookAhead) return;
            double d = StableMath.Hypot(dx, dz);
            if (d > LookAhead || d < 1e-4) return;
            double ahead = dx * fx + dz * fz, right = -dx * fz + dz * fx;
            // Those who stand are walked round in good time: see Skirt.
            if (aim.Pace > 0 && vx * vx + vz * vz > 0.09 && ahead > 0 && Math.Abs(right) < room + 0.2 && aim.Left > d - 0.5)
            {
                double closing = a.Speed - (vx * fx + vz * fz);
                if (closing > 0.1 || d < 1)
                {
                    int side = right > 0.12 ? -1 : 1;
                    if (a.SideUntil > _clock) side = a.Side;
                    else
                    {
                        if (!HasRoom(a, fx, fz, side) && HasRoom(a, fx, fz, -side)) side = -side;
                        a.Side = side; a.SideUntil = _clock + 0.8;
                    }
                    double k = GameMath.Clamp((LookAhead - d) / 1.4) * GameMath.Clamp((room + 0.3 - Math.Abs(right)) / 0.5);
                    aim.Facing -= side * 0.95 * k;
                    if (d < room + 0.35) aim.Pace *= GameMath.Clamp((d - room + 0.35) / 0.7, 0.2);
                }
            }
            if (d >= room) return;
            aim.Hurry |= isStrong;
            double push = (room - d) * (isStrong ? 5 : 1.7) / d;
            aim.AsideX -= dx * push; aim.AsideZ -= dz * push;
        }

        private bool HasRoom(Agent a, double fx, double fz, int side) => _grid.IsOpen(a.CX + fx * 1.1 - fz * side * 0.8, a.CZ + fz * 1.1 + fx * side * 0.8);

        private void TurnAndPace(Agent a, ref Aim aim)
        {
            double most = IsTogether(a, a.M.Legs[a.Leg]) ? 0.9 : 2.9, turn = GameMath.WrapAngle(aim.Facing - a.Yaw), rate = Math.Abs(turn) < 0.02 ? 0 : GameMath.Clamp(turn * 3.8, -most, most);
            a.TurnSpeed += (rate - a.TurnSpeed) * Math.Min(1, Fixed * 9);
            double yaw = GameMath.WrapAngle(a.Yaw + a.TurnSpeed * Fixed);
            if (CanTurn(a, yaw)) a.Yaw = yaw; else a.TurnSpeed = 0;
            aim.Pace *= GameMath.Clamp((StableMath.Cos(turn) - 0.35) / 0.5);
            a.Speed += GameMath.Clamp(aim.Pace - a.Speed, -2.4 * Fixed, (a.Flight != null ? 3 : 1.4) * Fixed);
            if (a.Speed < 0.02 && aim.Pace == 0) a.Speed = 0;
        }

        /// <summary>Two with something between them take room when they turn round. Neither may be swung into a wall or into somebody.</summary>
        private bool CanTurn(Agent a, double yaw)
        {
            if (a.IsGhost || a.M.IsSolemn || Math.Abs(a.TurnSpeed) < 0.01 || !IsTogether(a, a.M.Legs[a.Leg])) return true;
            double middle = a.M.Behind;
            foreach (Agent o in _shown)
            {
                if ((o != a && o.Leader != a) || !o.IsShown) continue;
                GroundPoint p = GroundPoint.FromLocal(a.CX, a.CZ, yaw, -o.M.Right * a.Spread, middle - o.M.Behind);
                if (_solids.IsBlocked(p.X, p.Z, 0.25) && !_solids.IsBlocked(o.X, o.Z, 0.25)) return false;
                foreach (Agent n in _shown) if (n.IsShown && n != a && n.Leader != a && IsCloser(o, p, n.X, n.Z)) return false;
                if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (IsCloser(o, p, _now.Others[i].X, _now.Others[i].Z)) return false;
            }
            return true;

            bool IsCloser(Agent o, GroundPoint p, double x, double z) { double after = p.DistanceTo(x, z); return after < 0.48 && after < GameMath.Distance(o.X, o.Z, x, z); }
        }

        private void Move(Agent a, in Aim aim)
        {
            double push = StableMath.Hypot(aim.AsideX, aim.AsideZ), most = aim.Hurry ? 1.5 : 0.5, limit = push > most ? most / push : 1, ease = Math.Min(1, Fixed * 12);
            a.AsideX += (aim.AsideX * limit - a.AsideX) * ease; a.AsideZ += (aim.AsideZ * limit - a.AsideZ) * ease;
            double mx = (StableMath.Sin(a.Yaw) * a.Speed + a.AsideX) * Fixed, mz = (StableMath.Cos(a.Yaw) * a.Speed + a.AsideZ) * Fixed;
            if (Math.Abs(mx) + Math.Abs(mz) > 1e-5)
            {
                double x = a.CX, z = a.CZ;
                a.Bend -= GameMath.Clamp(a.Bend, -1.5 * Fixed, 1.5 * Fixed);
                bool moved = TryBent(a, mx, mz, a.Bend);
                for (double more = 0.12; !moved && more < 3.7; more += 0.12)
                {
                    if (TryBent(a, mx, mz, a.Bend + more * a.Side)) { moved = true; break; }
                    if (TryBent(a, mx, mz, a.Bend - more * a.Side)) { a.Side = -a.Side; moved = true; }
                }
                if (!moved) { a.Bend = 0; a.Speed = Math.Max(0, a.Speed - 3 * Fixed); }
                else Progress(a, x, z);
                Stand(a);
                a.Y = _solids.GroundHeight(a.X, a.Z);
            }
            else if (IsTogether(a, a.M.Legs[a.Leg])) Stand(a);
            if (aim.Pace > 0.2 && a.Speed < 0.12) a.Held += Fixed; else if (a.Speed > 0.3) a.Held = 0;
        }

        /// <summary>How far they have come along their way: as far as the nearest point of it that lies ahead.</summary>
        private static void Progress(Agent a, double x, double z)
        {
            CrowdWay way = a.Flight ?? a.M.Legs[a.Leg].Way;
            if (a.HasArrived || a.S >= way.Length) return;
            double most = 2 * GameMath.Distance(a.CX, a.CZ, x, z) + 1e-4, best = a.S, least = double.PositiveInfinity;
            for (int i = 0; i <= 4; i++)
            {
                double s = Math.Min(way.Length, a.S + most * i / 4);
                double d = way.At(s, out _).DistanceTo(a.CX, a.CZ);
                if (d < least - 1e-6) { least = d; best = s; }
            }
            a.S = best;
        }

        private bool TryBent(Agent a, double mx, double mz, double bend)
        {
            if (Math.Abs(bend) > 1.85) return false;
            double k = 1 - Math.Abs(bend) * 0.25, s = StableMath.Sin(bend) * k, c = StableMath.Cos(bend) * k, x = a.CX + mx * c + mz * s, z = a.CZ + mz * c - mx * s;
            if (IsCrowded(a, x, z) || IsAtCoffin(a, x, z) || IsInto(x, z, a.CX, a.CZ) || (IsTogether(a, a.M.Legs[a.Leg]) && IsWall(a, x - a.CX, z - a.CZ))) return false;
            a.CX = x; a.CZ = z; a.Bend = bend;
            return true;
        }

        /// <summary>From free ground against a wall, or from close to a wall right up to it.</summary>
        private bool IsInto(double x, double z, double fromX, double fromZ) => _solids.IsBlocked(x, z, Body) && (!_solids.IsBlocked(fromX, fromZ, Body) || (_solids.IsBlocked(x, z, 0.23) && !_solids.IsBlocked(fromX, fromZ, 0.23)));

        /// <summary>One of those who go as one body would be pushed into something.</summary>
        private bool IsWall(Agent a, double dx, double dz)
        {
            foreach (Agent o in _shown)
                if ((o == a || o.Leader == a) && o.IsShown && _solids.IsBlocked(o.X + dx, o.Z + dz, 0.3) && (!_solids.IsBlocked(o.X, o.Z, 0.3) || (_solids.IsBlocked(o.X + dx, o.Z + dz, 0.23) && !_solids.IsBlocked(o.X, o.Z, 0.23)))) return true;
            return false;
        }

        /// <param name="door">Whoever waits before this door, further back than they are, does not count: the first goes first.</param>
        private bool IsCrowded(Agent a, double x, double z, int door = -1)
        {
            double body = IsTogether(a, a.M.Legs[a.Leg]) ? a.M.Body : 0.29;
            foreach (Agent o in _shown)
            {
                if (o == a || !o.IsShown || (o.Leader == a && IsLed(o)) || (a.M.IsSolemn && !o.M.IsSolemn && IsTogether(a, a.M.Legs[a.Leg])) || (door >= 0 && IsBehindInLine(a, o, door))) continue;
                if (IsNearer(a, x, z, o.X, o.Z, body + 0.29)) return true;
            }
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (IsNearer(a, x, z, _now.Others[i].X, _now.Others[i].Z, body + 0.26)) return true;
            return false;
        }

        private static bool IsBehindInLine(Agent a, Agent o, int door)
        {
            CrowdWay mine = a.Flight ?? a.M.Legs[a.Leg].Way, other = o.Flight ?? o.M.Legs[o.Leg].Way;
            return other.To == door && (other.Length - o.S > mine.Length - a.S || (other.Length - o.S == mine.Length - a.S && o.M.Id > a.M.Id));
        }

        private static bool IsNearer(Agent a, double x, double z, double ox, double oz, double limit)
        {
            double dx = x - ox, dz = z - oz, after = dx * dx + dz * dz;
            if (after >= limit * limit) return false;
            dx = a.CX - ox; dz = a.CZ - oz;
            return after < dx * dx + dz * dz;
        }
    }
}

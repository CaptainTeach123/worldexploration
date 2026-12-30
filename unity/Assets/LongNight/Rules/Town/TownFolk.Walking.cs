#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>A cart on two wheels behind whoever pulls it. The client follows the same rule, so nobody has to send where it is.</summary>
    public static class HandCart
    {
        /// <summary>From the hands to the axle, and the room that it takes.</summary>
        public const double Shaft = 1.55, Radius = 0.75;

        /// <summary>The axle is drawn along behind the hands and never slides sideways.</summary>
        public static GroundPoint Follow(GroundPoint axle, double x, double z)
        {
            double dx = axle.X - x, dz = axle.Z - z, d = StableMath.Hypot(dx, dz);
            return d < 1e-6 ? new GroundPoint(x, z - Shaft) : new GroundPoint(x + dx / d * Shaft, z + dz / d * Shaft);
        }
    }

    // How people walk: they turn before they go, ease in and out of every stop, keep right, and never touch each other.
    internal sealed partial class TownFolk
    {
        /// <summary>Two people are never nearer than this, from middle to middle.</summary>
        internal const double Apart = 0.6;
        private const double Elbow = 0.85, LookAhead = 2.6;

        /// <summary>What somebody means to do this tick, before others get in the way.</summary>
        private struct Intent
        {
            public double Facing, Pace;
            /// <summary>Metres left to the goal.</summary>
            public double Left;
            public double AsideX, AsideZ;
            /// <summary>A traveller does not wait, so people step smartly out of the way.</summary>
            public bool Hurry;
        }

        private void Travel(Walker w, double dt, ServerPlayer? visitor, double near)
        {
            Townsperson n = w.N;
            Stop? stop = w.Goal;
            GroundPoint to = stop?.At ?? w.Table.Home!.Step;
            double left = to.DistanceTo(n.X, n.Z);
            bool isTalking = n.TalkUntil > _now;
            var intent = new Intent { Facing = n.Yaw, Left = left };
            if (isTalking && near < 9)
            {
                ServerPlayer? company = Find(n.TalkTo) ?? visitor;
                if (company != null) intent.Facing = GameMath.Heading(company.Body.X - n.X, company.Body.Z - n.Z);
            }
            else
            {
                if (w.NeedsPath && !FindWay(w, to)) { Wait(w, dt, near); return; }
                // The last step is still taken: somebody who stopped dead here would be seen to stumble.
                if (!Arrive(w, stop, to, left)) Follow(w, to, ref intent);
            }
            double wanted = intent.Pace;
            GiveWay(w, near, ref intent);
            TurnAndPace(n, dt, ref intent);
            Move(w, dt, intent);
            if (!isTalking && w.Phase == Phase.Walking) NoticeHeld(w, dt, wanted);
        }

        private void Wait(Walker w, double dt, double near)
        {
            var intent = new Intent { Facing = w.N.Yaw };
            GiveWay(w, near, ref intent);
            TurnAndPace(w.N, dt, ref intent);
            Move(w, dt, intent);
        }

        /// <summary>One search in a tick is enough for everybody.</summary>
        private bool FindWay(Walker w, GroundPoint to)
        {
            if (_hasSearched) return false;
            _hasSearched = true;
            bool isHeld = w.HeldTotal > 0;
            if (isHeld)
            {
                _grid.ClearMarks();
                foreach (Walker o in _walkers) if (o != w && !o.N.Indoors && o.N.Speed < 0.2) _grid.Mark(o.N.X, o.N.Z);
            }
            w.NeedsPath = !_grid.TryFind(w.N.X, w.N.Z, to, w.Path, isHeld);
            w.At = 0; w.Held = 0; w.LastX = w.N.X; w.LastZ = w.N.Z;
            if (w.NeedsPath) { w.HeldTotal += 1; if (w.HeldTotal > 4) GiveUp(w); }
            return !w.NeedsPath;
        }

        private bool Arrive(Walker w, Stop? stop, GroundPoint to, double left)
        {
            Townsperson n = w.N;
            bool isTaken = left < 2.2 && IsTakenBut(w, to, 0.7);
            // A traveller who stands on the very spot must not keep a shop shut or a lamp dark. The work is done from beside them.
            bool isBeside = stop != null && left < 1.25 && IsStoodOn(to);
            if (left > 0.16 && !(isTaken && left < 1.5) && !isBeside) return false;
            if (stop == null)
            {
                // Their own door. Somebody else may be in it.
                HouseDoor home = w.Table.Home!;
                if (_doorUser[home.Number] >= 0 || isTaken) return false;
                _doorUser[home.Number] = w.Index; _doorShutsAt[home.Number] = double.PositiveInfinity;
                Change(State.Doors.Set(home.Number, true));
                w.Phase = Phase.GoingIn; w.Time = w.Waited = 0;
                return true;
            }
            // Whoever comes to take over waits a step away until the place is free.
            if (isTaken) return false;
            w.Phase = Phase.Busy; w.Time = 0; w.HasDone = false; n.FacingWhenIdle = stop.Yaw;
            return true;
        }

        private void Follow(Walker w, GroundPoint to, ref Intent intent)
        {
            Townsperson n = w.N;
            var here = new GroundPoint(n.X, n.Z);
            while (w.At < w.Path.Count - 1)
            {
                double d = w.Path[w.At].DistanceTo(here);
                if (d < 0.25 || (d < 1.3 && _grid.IsClean(here, w.Path[w.At + 1]))) w.At++; else break;
            }
            GroundPoint next = w.At < w.Path.Count ? w.Path[w.At] : to;
            intent.Facing = GameMath.Heading(next.X - n.X, next.Z - n.Z);
            double speed = w.Now.Speed * (0.94 + w.Index * 37 % 11 * 0.012) * (_world.Weather == Weather.Rain || _world.Weather == Weather.Storm ? 1.12 : 1);
            intent.Pace = Math.Min(speed, Math.Sqrt(2 * 1.1 * Math.Max(0, intent.Left - 0.08)) + 0.08);
            // Wait a step away from a place that is still taken, and from a door that a traveller stands before.
            if (intent.Left < 1.9 && (IsTakenBut(w, to, 0.7) || (w.Goal == null && IsStoodOn(to)))) intent.Pace = intent.Left > 1.45 ? Math.Min(intent.Pace, 0.4) : 0;
        }

        /// <summary>Goes round whoever stands or comes towards them, slows down behind others, and steps aside for travellers.</summary>
        private void GiveWay(Walker w, double near, ref Intent intent)
        {
            Townsperson n = w.N;
            double fx = StableMath.Sin(n.Yaw), fz = StableMath.Cos(n.Yaw);
            foreach (Walker o in _walkers)
            {
                if (o == w || o.N.Indoors) continue;
                double vx = StableMath.Sin(o.N.Yaw) * o.N.Speed, vz = StableMath.Cos(o.N.Yaw) * o.N.Speed;
                Avoid(w, o.N.X, o.N.Z, vx, vz, Elbow, false, fx, fz, ref intent);
                if (o.Prop == TownProp.Handcart) Avoid(w, o.Cart.X, o.Cart.Z, vx, vz, Elbow + HandCart.Radius * 0.6, false, fx, fz, ref intent);
            }
            if (near > LookAhead + 0.5) return;
            foreach (ServerPlayer p in _players)
                if (p.Health > 0) Avoid(w, p.Body.X, p.Body.Z, p.Body.VelocityX, p.Body.VelocityZ, 0.8, true, fx, fz, ref intent);
        }

        private void Avoid(Walker w, double x, double z, double vx, double vz, double room, bool isPlayer, double fx, double fz, ref Intent intent)
        {
            Townsperson n = w.N;
            double dx = x - n.X, dz = z - n.Z;
            if (Math.Abs(dx) > LookAhead || Math.Abs(dz) > LookAhead) return;
            double d = StableMath.Hypot(dx, dz);
            if (d > LookAhead || d < 1e-4) return;
            double ahead = dx * fx + dz * fz;
            // Facing (fx, fz), the right hand is at (-fz, fx).
            double right = -dx * fz + dz * fx;
            if (intent.Pace > 0 && ahead > 0 && Math.Abs(right) < room + 0.25 && intent.Left > d - 0.5)
            {
                double closing = n.Speed - (vx * fx + vz * fz);
                if (closing > 0.1 || d < 1.1)
                {
                    // Past them on the side where there is more room, and on the right when it makes no difference.
                    int side = right > 0.12 ? -1 : right < -0.12 ? 1 : 1;
                    if (w.SideUntil > _now) side = w.Side;
                    else
                    {
                        if (!HasRoom(n, fx, fz, side) && HasRoom(n, fx, fz, -side)) side = -side;
                        w.Side = side; w.SideUntil = _now + 0.8;
                    }
                    double k = GameMath.Clamp((LookAhead - d) / 1.5) * GameMath.Clamp((room + 0.35 - Math.Abs(right)) / 0.5);
                    // Yaw grows towards the left hand, because +X is on the left of +Z here.
                    intent.Facing -= side * 0.95 * k;
                    if (d < 1.25) intent.Pace *= GameMath.Clamp((d - 0.5) / 0.75, 0.25);
                }
            }
            if (d >= room) return;
            intent.Hurry |= isPlayer;
            double push = (room - d) * (isPlayer ? 4.5 : 1.6) / d;
            intent.AsideX -= dx * push; intent.AsideZ -= dz * push;
        }

        private bool HasRoom(Townsperson n, double fx, double fz, int side) => _grid.IsOpen(n.X + fx * 1.1 - fz * side * 0.8, n.Z + fz * 1.1 + fx * side * 0.8);

        /// <summary>Turns first. The feet follow once the body faces the way it means to go.</summary>
        private static void TurnAndPace(Townsperson n, double dt, ref Intent intent)
        {
            double turn = GameMath.WrapAngle(intent.Facing - n.Yaw), rate = Math.Abs(turn) < 0.02 ? 0 : GameMath.Clamp(turn * 3.8, -2.8, 2.8);
            n.TurnSpeed += (rate - n.TurnSpeed) * Math.Min(1, dt * 9);
            n.Yaw = GameMath.WrapAngle(n.Yaw + n.TurnSpeed * dt);
            intent.Pace *= GameMath.Clamp((StableMath.Cos(turn) - 0.35) / 0.5);
            n.Speed += GameMath.Clamp(intent.Pace - n.Speed, -2.2 * dt, 1.4 * dt);
            if (n.Speed < 0.02 && intent.Pace == 0) n.Speed = 0;
        }

        private void Move(Walker w, double dt, in Intent intent)
        {
            Townsperson n = w.N;
            double push = StableMath.Hypot(intent.AsideX, intent.AsideZ), most = intent.Hurry ? 1.5 : 0.5, limit = push > most ? most / push : 1;
            // Nobody is shoved. They shift their weight first.
            double ease = Math.Min(1, dt * 12);
            w.AsideX += (intent.AsideX * limit - w.AsideX) * ease; w.AsideZ += (intent.AsideZ * limit - w.AsideZ) * ease;
            double mx = (StableMath.Sin(n.Yaw) * n.Speed + w.AsideX) * dt, mz = (StableMath.Cos(n.Yaw) * n.Speed + w.AsideZ) * dt;
            if (Math.Abs(mx) + Math.Abs(mz) < 1e-5) return;
            // Round a post or along a wall: the smallest turn that works, from the turn that worked last time. Without
            // that memory a step along a wall takes turns with a step into it, and people tremble as they go.
            w.Bend -= GameMath.Clamp(w.Bend, -1.5 * dt, 1.5 * dt);
            if (TryBent(w, mx, mz, w.Bend)) return;
            for (double more = BendStep; more < MostBend * 2; more += BendStep)
            {
                if (TryBent(w, mx, mz, w.Bend + more * w.Side)) return;
                if (TryBent(w, mx, mz, w.Bend - more * w.Side)) { w.Side = -w.Side; return; }
            }
            w.Bend = 0;
            n.Speed = Math.Max(0, n.Speed - 3 * dt);
        }

        private const double BendStep = 0.12, MostBend = 1.85;

        /// <summary>The same step, turned by an angle and shorter the more it is turned.</summary>
        private bool TryBent(Walker w, double mx, double mz, double bend)
        {
            if (Math.Abs(bend) > MostBend) return false;
            double k = 1 - Math.Abs(bend) * 0.25, s = StableMath.Sin(bend) * k, c = StableMath.Cos(bend) * k;
            if (!TryStep(w, w.N.X + mx * c + mz * s, w.N.Z + mz * c - mx * s)) return false;
            w.Bend = bend;
            return true;
        }

        private bool TryStep(Walker w, double x, double z)
        {
            Townsperson n = w.N;
            if (IsCrowded(w, x, z)) return false;
            // Somebody already pressed against a wall may always move away, or they would never get free.
            if (_physics.IsBlocked(x, z, TownGrid.Body) && !_physics.IsBlocked(n.X, n.Z, TownGrid.Body)) return false;
            n.X = x; n.Z = z; n.Y = _physics.GroundHeight(x, z);
            return true;
        }

        /// <summary>A step to here would bring them too close to somebody, and closer than they are now.</summary>
        private bool IsCrowded(Walker w, double x, double z)
        {
            Townsperson n = w.N;
            foreach (Walker o in _walkers)
            {
                if (o == w || o.N.Indoors) continue;
                if (IsNearer(n, x, z, o.N.X, o.N.Z, Apart) || (o.Prop == TownProp.Handcart && IsNearer(n, x, z, o.Cart.X, o.Cart.Z, Apart * 0.5 + HandCart.Radius))) return true;
            }
            return false;
        }

        /// <summary>For as long as somebody in a doorway waits for a traveller to move. Then they squeeze past, or a shop would never open.</summary>
        private const double Patience = 5;

        /// <summary>A traveller stands where the next step through a door would go, and it is still polite to wait.</summary>
        private bool IsBarred(Walker w, double x, double z, double room)
        {
            if (w.Waited > Patience) return false;
            foreach (ServerPlayer p in _players)
                if (p.IsHere && IsNearer(w.N, x, z, p.Body.X, p.Body.Z, room)) { w.Waited += _dt; return true; }
            return false;
        }

        private static bool IsNearer(Townsperson n, double x, double z, double ox, double oz, double limit)
        {
            double dx = x - ox, dz = z - oz, after = dx * dx + dz * dz;
            if (after >= limit * limit) return false;
            dx = n.X - ox; dz = n.Z - oz;
            return after < dx * dx + dz * dz;
        }

        /// <summary>Whoever gets no further looks for another way, and in the end leaves that errand undone.</summary>
        private void NoticeHeld(Walker w, double dt, double wanted)
        {
            Townsperson n = w.N;
            w.Held += dt;
            if (wanted < 0.1) { w.Held = Math.Max(0, w.Held - dt); w.Waited += dt; if (w.Waited > 9 && w.Goal != null && (w.Now.Loops || w.Now.MustFinish)) GiveUp(w); return; }
            if (w.Held < 1.5) return;
            bool hasMoved = GameMath.Distance(n.X, n.Z, w.LastX, w.LastZ) > 0.45;
            w.LastX = n.X; w.LastZ = n.Z; w.Held = 0;
            if (hasMoved) { w.HeldTotal = Math.Max(0, w.HeldTotal - 0.5); return; }
            w.HeldTotal += 1; w.NeedsPath = true; w.SideUntil = 0;
            if (w.HeldTotal > 7 && w.Goal != null) GiveUp(w);
        }

        private void GiveUp(Walker w)
        {
            w.HeldTotal = 0;
            Duty d = w.Now;
            if (w.Goal == null || (!d.Loops && !d.MustFinish && w.Stop == d.Stops.Count - 1)) { w.NeedsPath = true; return; }
            NextStop(w);
        }

        private bool IsTakenBut(Walker w, GroundPoint p, double room)
        {
            foreach (Walker o in _walkers) if (o != w && !o.N.Indoors && p.DistanceTo(o.N.X, o.N.Z) < room) return true;
            return false;
        }

        private bool IsStoodOn(GroundPoint p, double within = 0.9)
        {
            foreach (ServerPlayer o in _players) if (o.IsHere && p.DistanceTo(o.Body.X, o.Body.Z) < within) return true;
            return false;
        }

        private void Pull(Walker w)
        {
            bool pulls = w.Prop == TownProp.Handcart;
            // It stands behind whoever takes it up.
            if (pulls && !w.HasCart) w.Cart = new GroundPoint(w.N.X - StableMath.Sin(w.N.Yaw) * HandCart.Shaft, w.N.Z - StableMath.Cos(w.N.Yaw) * HandCart.Shaft);
            w.HasCart = pulls;
            if (pulls) w.Cart = HandCart.Follow(w.Cart, w.N.X, w.N.Z);
        }
    }
}

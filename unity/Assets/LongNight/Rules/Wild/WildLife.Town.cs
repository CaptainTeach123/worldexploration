#nullable enable
using System;

namespace LongNight.Rules
{
    // Those who live in the city with the people: pigeons in the square, three dogs, five cats, and the hens of South row.
    public sealed partial class WildLife
    {
        private readonly struct Haunt
        {
            public readonly AnimalKind Kind; public readonly double X, Z; public readonly int Count;
            public Haunt(AnimalKind kind, double x, double z, int count) { Kind = kind; X = x; Z = z; Count = count; }
        }

        /// <summary>Each has a place of its own, unlike the wild ones, so that one learns where the cat sits.</summary>
        private static readonly Haunt[] Haunts =
        {
            new Haunt(AnimalKind.Pigeon, 5.5, -17, 9), new Haunt(AnimalKind.Pigeon, -6, 9.5, 8), new Haunt(AnimalKind.Pigeon, 12, 8, 7),
            new Haunt(AnimalKind.Dog, 20, -10.5, 1), new Haunt(AnimalKind.Dog, -2.6, -64, 1), new Haunt(AnimalKind.Dog, 66, -2, 1),
            new Haunt(AnimalKind.Cat, 4.7, -82, 1), new Haunt(AnimalKind.Cat, -67.5, -6.3, 1), new Haunt(AnimalKind.Cat, 63.2, 0.3, 1), new Haunt(AnimalKind.Cat, -25, -10, 1), new Haunt(AnimalKind.Cat, -4.4, -44.2, 1),
            new Haunt(AnimalKind.Hen, -14, 95.5, 4), new Haunt(AnimalKind.Hen, 24, 96, 4),
        };

        private SolidIndex? _solids;

        private void Haunted(double from)
        {
            if (GameMath.Distance(_now.X, _now.Z, 0, 0) > Gravehaven.WallRadius + Outer) return;
            Hour h = Hour.At(_now.Seconds, _now.Cycle);
            for (int i = 0; i < Haunts.Length; i++)
            {
                Haunt a = Haunts[i];
                // The same place for the whole day, except for those who go in at night.
                long place = -1 - i - (long)_now.Day * 64;
                double d = GameMath.Distance(a.X, a.Z, _now.X, _now.Z);
                if (d < from || d > Outer || !IsAbout(a.Kind, h) || _now.Weather == Weather.Storm || IsKnown(place)) continue;
                double x = a.X, z = a.Z;
                if (a.Kind != AnimalKind.Cat && !IsOpen(ref x, ref z, 0.5)) continue;
                var dice = new Dice(Mix(_seed, i, 977, _now.Day));
                Settle(place, a.Kind, x, z, a.Count, ref dice, from == 0);
            }
        }

        private bool IsCurfew { get { Hour h = Hour.At(_now.Seconds, _now.Cycle); return h.Part == DayPart.Dusk && h.Share < 0.35; } }

        /// <summary>Pigeons and hens go in at dusk, dogs soon after the curfew. The cats are the only ones awake at night.</summary>
        private bool IsAbout(AnimalKind kind, Hour h)
        {
            if (_now.Weather == Weather.Storm) return false;
            switch (kind)
            {
                case AnimalKind.Pigeon: return h.Part == DayPart.Day || (h.Part == DayPart.Dawn && h.Share > 0.3) || (h.Part == DayPart.Dusk && h.Share < 0.15);
                case AnimalKind.Hen: return h.Part == DayPart.Day || (h.Part == DayPart.Dawn && h.Share > 0.2) || (h.Part == DayPart.Dusk && h.Share < 0.1);
                case AnimalKind.Dog: return h.Part != DayPart.Night;
                default: return true;
            }
        }

        // --- Pigeons ---

        /// <summary>All of them go up together when somebody runs or comes close, and come down again where they were once it is quiet.</summary>
        private void StepFlock(ref Group q, double d)
        {
            q.Up = Math.Max(0, q.Up - Fixed);
            double loud = _now.Alarm ? 4 : _now.Speed > 4.5 ? 2.1 : _now.Speed < 0.3 ? 0.35 : _now.Crouched ? 0.5 : 1;
            if (d >= 4.2 * loud || _now.Speed <= 0.3 || q.Up >= 3) return;
            // What is heard of them is their wings.
            if (q.Up <= 0) _calls.Add(new AnimalCall(AnimalKind.Pigeon, q.X, q.Y + 0.5, q.Z));
            q.Up = q.Up <= 0 ? 8 + Chance(q.Count) * 4 : 3;
        }

        private void StepPigeon(ref Animal b)
        {
            double up = b.IsLeaving ? 9 : _groups[b.Group].Up;
            double ground = _physics.GroundHeight(b.X, b.Z);
            if (up > 0 || b.Act == AnimalAct.Fly)
            {
                if (b.Act != AnimalAct.Fly)
                {
                    // Not quite all in the same moment.
                    if (b.Timer > 0.35) b.Timer = b.Id % 7 * 0.05;
                    if (b.Timer > 0) return;
                    Play(ref b, AnimalAct.Fly); b.Speed = 1.5;
                }
                bool lands = up <= 0;
                if (b.IsLeaving) Steer(ref b, 9, 2.4, 8);
                else if (lands) { b.GoalX = b.HomeX; b.GoalZ = b.HomeZ; double left = GameMath.Distance(b.X, b.Z, b.HomeX, b.HomeZ); Steer(ref b, GameMath.Clamp(left * 1.3, 0.7, 6.5), 4.5, 9); }
                else
                {
                    // Round the square in one wide circle, each on a slightly different one.
                    double a = GameMath.Heading(b.X, b.Z) + 0.75, r = 13 + b.Id % 5 * 1.3;
                    b.GoalX = StableMath.Sin(a) * r; b.GoalZ = StableMath.Cos(a) * r - 3; Steer(ref b, 7.2, 3.2, 9);
                }
                double want = ground + (b.IsLeaving ? 14 : lands ? Math.Min(6, GameMath.Distance(b.X, b.Z, b.HomeX, b.HomeZ) * 0.55) : 6.5 + b.Id % 4 * 0.6);
                b.Y += GameMath.Clamp((want - b.Y) * 1.9, -3.2, 4.2) * Fixed;
                Advance(ref b, false);
                if (lands && !b.IsLeaving && GameMath.Distance(b.X, b.Z, b.HomeX, b.HomeZ) < 0.35 && b.Y < ground + 0.25) { b.Speed = 0; b.Y = ground; Play(ref b, AnimalAct.Rest); b.Timer = 0.4 + Chance(b.Id); }
                return;
            }
            // Always on foot, a few steps and a peck, and never far from the others.
            if (b.Act == AnimalAct.Walk) { Steer(ref b, 0.45, 5, 3); if (!Advance(ref b, true) || b.Timer < 0 || Arrived(b, 0.1)) { b.Speed = 0; Play(ref b, AnimalAct.Feed); b.Timer = 0.7 + Chance(b.Id) * 1.6; } return; }
            b.Speed = 0;
            if (b.Timer > 0) return;
            if (Chance(b.Id) < 0.45) { Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : AnimalAct.Feed); b.Timer = 0.6 + Chance(b.Id + 1) * 2; }
            else if (Wander(ref b, 1.6, 0.2)) { Play(ref b, AnimalAct.Walk); b.Timer = 3; }
            else b.Timer = 0.4;
        }

        // --- Hens ---

        private void StepHen(ref Animal b)
        {
            double d = GameMath.Distance(b.X, b.Z, _now.X, _now.Z);
            if (!b.IsLeaving && d < 2.2 && _now.Speed > 0.4 && b.Act != AnimalAct.Run)
            {
                double a = GameMath.Heading(b.X - _now.X, b.Z - _now.Z) + (Chance(b.Id) - 0.5), x = b.X + StableMath.Sin(a) * 3, z = b.Z + StableMath.Cos(a) * 3;
                if (!_physics.IsBlocked(x, z, 0.3)) { b.GoalX = x; b.GoalZ = z; b.Timer = 1.8; Play(ref b, AnimalAct.Run); }
            }
            if (b.Act == AnimalAct.Run || b.IsLeaving)
            {
                Play(ref b, AnimalAct.Run); Steer(ref b, 2.6, 7, 9);
                if (!Advance(ref b, true)) { if (b.IsLeaving) Deflect(ref b); else b.Timer = 0; }
                if (!b.IsLeaving && (b.Timer <= 0 || Arrived(b, 0.3))) { b.Speed = 0; Play(ref b, AnimalAct.Rest); b.Timer = 1; }
                return;
            }
            if (b.Act == AnimalAct.Walk) { Steer(ref b, 0.35, 4, 2); if (!Advance(ref b, true) || b.Timer < 0 || Arrived(b, 0.1)) { b.Speed = 0; Play(ref b, AnimalAct.Feed); b.Timer = 1 + Chance(b.Id) * 2; } return; }
            b.Speed = 0;
            if (b.Timer > 0) return;
            if (Chance(b.Id) < 0.5) { Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : AnimalAct.Feed); b.Timer = 0.8 + Chance(b.Id + 1) * 2; }
            else if (Wander(ref b, 3.2, 0.3)) { Play(ref b, AnimalAct.Walk); b.Timer = 6; }
            else b.Timer = 0.6;
        }

        // --- Dogs ---

        /// <summary>
        /// They have a door that they hope for something from. Each of them follows a stranger once a day, for twenty seconds, and then remembers
        /// that nobody ever has anything. At the curfew they sit down and howl.
        /// </summary>
        private void StepDog(ref Animal b)
        {
            double d = GameMath.Distance(b.X, b.Z, _now.X, _now.Z);
            if (b.IsLeaving)
            {
                if (b.Timer > -0.4) { b.Speed = 0; Play(ref b, AnimalAct.Alert); return; }
                Play(ref b, AnimalAct.Run); Steer(ref b, 6.2, 3.4, 8);
                if (!Advance(ref b, true)) Deflect(ref b);
                return;
            }
            if (d < 1.3 && _now.Speed > 0.3)
            {
                // Aside, and never between somebody's legs.
                double off = GameMath.Heading(b.X - _now.X, b.Z - _now.Z), by = Math.Min(_now.Speed + 0.6, 6) * Fixed, x = b.X + StableMath.Sin(off) * by, z = b.Z + StableMath.Cos(off) * by;
                for (int i = 1; i < 6 && _physics.IsBlocked(x, z, 0.25); i++) { double a = off + (i % 2 == 0 ? -1 : 1) * i * 0.4; x = b.X + StableMath.Sin(a) * by; z = b.Z + StableMath.Cos(a) * by; }
                if (!_physics.IsBlocked(x, z, 0.25)) { b.X = x; b.Z = z; b.Y = _physics.GroundHeight(x, z); }
                Play(ref b, AnimalAct.Walk); b.Speed = 1; b.Timer = 0.2; b.GoalX = b.X; b.GoalZ = b.Z;
                return;
            }
            if (IsCurfew) { b.Speed = Math.Max(0, b.Speed - 4 * Fixed); if (b.Speed > 0) Advance(ref b, true); else Play(ref b, AnimalAct.Alert); return; }
            if (b.Follows > 0)
            {
                b.Follows -= Fixed;
                double yaw = GameMath.Heading(_now.X - b.X, _now.Z - b.Z);
                if (d > 14 || b.Follows <= 0) { b.Follows = 0; b.HomeX = b.X; b.HomeZ = b.Z; b.Timer = 3; b.Speed = 0; Play(ref b, AnimalAct.Rest); return; }
                if (d < 2.1) { b.Speed = Math.Max(0, b.Speed - 6 * Fixed); b.Yaw = GameMath.WrapAngle(b.Yaw + GameMath.Clamp(GameMath.WrapAngle(yaw - b.Yaw) * 3, -3, 3) * Fixed); if (b.Speed > 0.05) Advance(ref b, true); else { b.Speed = 0; Play(ref b, AnimalAct.Rest); } return; }
                b.GoalX = _now.X; b.GoalZ = _now.Z;
                Play(ref b, d > 4.5 ? AnimalAct.Run : AnimalAct.Walk); Steer(ref b, GameMath.Clamp((d - 1.7) * 1.2, 0.4, 4.6), 3.6, 6);
                if (!Advance(ref b, true)) { b.Follows -= Fixed * 6; b.Speed = 0; Play(ref b, AnimalAct.Rest); }
                return;
            }
            if (!b.HasFollowed && d < 5.5 && _now.Speed > 0.5 && _now.Speed < 4.6 && _physics.IsOpenWay(b.X, b.Z, _now.X, _now.Z)) { b.HasFollowed = true; b.Follows = 20; return; }
            if (b.Act == AnimalAct.Walk)
            {
                Steer(ref b, 1.1, 2.4, 2);
                // Nobody likes to be run into, a dog least of all.
                if (d < 1.2 || !Advance(ref b, true) || b.Timer < 0 || Arrived(b, 0.3)) { b.Speed = 0; Play(ref b, AnimalAct.Feed); b.Timer = 1.5 + Chance(b.Id) * 3; }
                return;
            }
            b.Speed = 0;
            if (b.Timer > 0) return;
            if (Chance(b.Id) < 0.4) { Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : AnimalAct.Feed); b.Timer = 2 + Chance(b.Id + 1) * 6; }
            else if (Wander(ref b, 6.5, 0.45)) { Play(ref b, AnimalAct.Walk); b.Timer = 14; }
            else b.Timer = 1;
        }

        // --- Cats ---

        /// <summary>On top of whatever low thing stands where it lives, or beside it on the ground.</summary>
        private void Perch(ref Animal b)
        {
            _solids ??= new SolidIndex(_map);
            double ground = _physics.GroundHeight(b.X, b.Z), top = 0;
            foreach (Solid s in _solids.Near(b.X, b.Z).Walls) if (s.Overlaps(b.X, b.Z, 0) && s.Top - ground < 1.5) top = Math.Max(top, s.Top - ground);
            if (top <= 0.1) { double x = b.X, z = b.Z; if (IsOpen(ref x, ref z, 0.25)) { b.X = x; b.Z = z; } }
            b.Y = _physics.GroundHeight(b.X, b.Z) + Math.Max(0, top); b.HomeX = b.X; b.HomeZ = b.Z; b.HomeY = b.Y;
        }

        /// <summary>It sits, washes and looks. It goes only when somebody wants something of it, and then for good.</summary>
        private void StepCat(ref Animal b)
        {
            if (b.IsLeaving)
            {
                if (b.Timer > -0.15) { Play(ref b, AnimalAct.Alert); return; }
                Play(ref b, AnimalAct.Run); Steer(ref b, 6.5, 5, 14);
                double floor = _physics.GroundHeight(b.X, b.Z), y = b.Y;
                bool isUp = y > floor + 0.05;
                if (!Advance(ref b, !isUp)) Deflect(ref b);
                b.Y = Math.Max(_physics.GroundHeight(b.X, b.Z), isUp ? y - (1.2 + b.ActTime * 6) * Fixed : 0);
                return;
            }
            if (b.Timer > 0) return;
            Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : Chance(b.Id) < 0.4 ? AnimalAct.Feed : AnimalAct.Rest);
            b.Timer = 3 + Chance(b.Id + 1) * 9;
        }
    }
}

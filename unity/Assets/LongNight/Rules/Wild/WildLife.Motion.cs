#nullable enable
using System;

namespace LongNight.Rules
{
    // How each kind moves. All of it is simple steering, eased so that nothing starts or stops at a stroke.
    public sealed partial class WildLife
    {
        private void Bear(int g, ref Dice dice, bool isBeginning)
        {
            int free = -1;
            for (int i = 0; i < Most && free < 0; i++) if (_animals[i].Size <= 0) free = i;
            if (free < 0) return;
            ref Group q = ref _groups[g];
            double a = dice.Next() * GameMath.Tau, r = Math.Sqrt(dice.Next()) * (q.Kind == AnimalKind.Deer ? 6 : q.Kind == AnimalKind.Crow ? 3.2 : 1.6);
            var b = new Animal
            {
                Id = ++_lastId, Kind = q.Kind, Group = g, X = q.X + StableMath.Sin(a) * r, Z = q.Z + StableMath.Cos(a) * r, Yaw = dice.Next() * GameMath.Tau - Math.PI,
                Size = 0.85 + dice.Next() * 0.3, IsVisible = true, Timer = dice.Next() * 5, Phase = dice.Next() * GameMath.Tau,
            };
            switch (q.Kind)
            {
                case AnimalKind.Rat: b.X = q.X; b.Z = q.Z; b.IsVisible = false; break;
                case AnimalKind.Moth: b.X = q.X; b.Z = q.Z; b.Act = AnimalAct.Fly; b.Size = isBeginning ? b.Size : 0.01; break;
                case AnimalKind.Bat:
                    b.Act = AnimalAct.Fly;
                    // Out of the dark, high up and far away, unless they were here already.
                    if (!isBeginning) { double from = GameMath.Heading(q.X - _now.X, q.Z - _now.Z); b.X = _now.X + StableMath.Sin(from) * (Hidden + 8 + r); b.Z = _now.Z + StableMath.Cos(from) * (Hidden + 8 + r); }
                    break;
                case AnimalKind.Cat: b.X = q.X; b.Z = q.Z; break;
                default: if (_physics.IsBlocked(b.X, b.Z, 0.35)) { b.X = q.X; b.Z = q.Z; } break;
            }
            b.HomeX = b.GoalX = b.X; b.HomeZ = b.GoalZ = b.Z;
            b.Y = b.HomeY = _physics.GroundHeight(b.X, b.Z);
            if (q.Kind == AnimalKind.Cat) Perch(ref b);
            if (q.Kind == AnimalKind.Bat) { b.HomeX = q.X; b.HomeZ = q.Z; b.Y += 9; }
            if (q.Kind == AnimalKind.Moth) b.Y += 3.6;
            if (q.Kind == AnimalKind.Moth) StepMoth(ref b);
            _animals[free] = b;
        }

        /// <summary>The whole group starts at once, each in a slightly different direction.</summary>
        private void Alarm(int g)
        {
            double away = GameMath.Heading(_groups[g].X - _now.X, _groups[g].Z - _now.Z);
            for (int i = 0; i < Most; i++)
            {
                ref Animal b = ref _animals[i];
                if (b.Size <= 0 || b.Group != g) continue;
                double a = away + (Chance(i) - 0.5) * 1.3;
                b.IsLeaving = true; b.Timer = Chance(i + 100) * 0.45;
                b.GoalX = b.X + StableMath.Sin(a) * 140; b.GoalZ = b.Z + StableMath.Cos(a) * 140;
            }
        }

        private void StepAnimal(ref Animal b)
        {
            b.ActTime += Fixed; b.Timer -= Fixed; b.Phase += Fixed;
            switch (b.Kind)
            {
                case AnimalKind.Crow: StepCrow(ref b); break;
                case AnimalKind.Rat: StepRat(ref b); break;
                case AnimalKind.Deer: StepDeer(ref b); break;
                case AnimalKind.Moth: StepMoth(ref b); break;
                case AnimalKind.Frog: StepFrog(ref b); break;
                case AnimalKind.Bat: StepBat(ref b); break;
                case AnimalKind.Pigeon: StepPigeon(ref b); break;
                case AnimalKind.Dog: StepDog(ref b); break;
                case AnimalKind.Cat: StepCat(ref b); break;
                case AnimalKind.Hen: StepHen(ref b); break;
            }
            // Gone, once nobody can see it go.
            if (b.IsLeaving && GameMath.Distance(b.X, b.Z, _now.X, _now.Z) > Hidden + 6) b.Size = 0;
        }

        private static void Play(ref Animal b, AnimalAct act) { if (b.Act == act) return; b.Act = act; b.ActTime = 0; }

        private void StepCrow(ref Animal b)
        {
            if (b.IsLeaving)
            {
                if (b.Timer > 0) { Play(ref b, AnimalAct.Alert); return; }
                Play(ref b, AnimalAct.Fly);
                Steer(ref b, 9, 2.2, 7);
                b.Y += Math.Min(1, b.ActTime * 2) * 2.8 * Fixed + StableMath.Sin(b.Phase * 7) * 0.006;
                Advance(ref b, false);
                return;
            }
            // Peck, look up, two hops to one side, and peck again.
            if (b.Act == AnimalAct.Hop) { Steer(ref b, 0.9, 6, 8); if (!Advance(ref b, true) || b.Timer < 0 || Arrived(b, 0.12)) { b.Speed = 0; Play(ref b, AnimalAct.Rest); b.Timer = 0.6 + Chance(b.Id) * 2; } return; }
            b.Speed = 0;
            if (b.Timer > 0) return;
            double roll = Chance(b.Id);
            if (roll < 0.55) { Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : AnimalAct.Feed); b.Timer = 1 + Chance(b.Id + 1) * 3; }
            else if (Wander(ref b, 2.6, 0.25)) { Play(ref b, AnimalAct.Hop); b.Timer = 1.4; }
            else b.Timer = 0.5;
        }

        private void StepDeer(ref Animal b)
        {
            if (b.IsLeaving)
            {
                if (b.Timer > -0.35) { b.Speed = 0; Play(ref b, AnimalAct.Alert); return; }
                Play(ref b, AnimalAct.Run);
                Steer(ref b, 9.5, 3, 9);
                if (!Advance(ref b, true)) Deflect(ref b);
                return;
            }
            // Heads come up when somebody is close to being too close.
            double d = GameMath.Distance(b.X, b.Z, _now.X, _now.Z);
            if (d < 27 && _now.Speed > 0.5) { b.Speed = 0; Play(ref b, AnimalAct.Alert); b.Timer = 2.5; return; }
            if (b.Act == AnimalAct.Walk) { Steer(ref b, 0.9, 1.6, 1.4); if (!Advance(ref b, true) || Arrived(b, 0.3)) { b.Speed = 0; Play(ref b, AnimalAct.Feed); b.Timer = 4 + Chance(b.Id) * 6; } return; }
            b.Speed = 0;
            if (b.Timer > 0) return;
            if (Chance(b.Id) < 0.5) { Play(ref b, b.Act == AnimalAct.Feed ? AnimalAct.Rest : AnimalAct.Feed); b.Timer = 3 + Chance(b.Id + 1) * 6; }
            else if (Wander(ref b, 7, 0.8)) Play(ref b, AnimalAct.Walk);
            else b.Timer = 1;
        }

        /// <summary>From under one thing to under the next, close to the ground and never slowly.</summary>
        private void StepRat(ref Animal b)
        {
            if (!b.IsVisible)
            {
                if (b.IsLeaving) { b.Size = 0; return; }
                if (b.Timer > 0) return;
                b.Timer = 1.5 + Chance(b.Id) * 7;
                if (!NextHole(ref b)) return;
                b.IsVisible = true; b.Speed = 0;
                Play(ref b, AnimalAct.Run);
                return;
            }
            // Halfway it may stop to smell the air, unless somebody has frightened it.
            if (b.Act == AnimalAct.Alert) { b.Speed = 0; if (b.Timer < 0 || b.IsLeaving) { Play(ref b, AnimalAct.Run); b.Timer = 6; } return; }
            Steer(ref b, b.IsLeaving ? 4.4 : 3, 9, 12);
            Advance(ref b, false);
            if (Arrived(b, 0.2)) { b.IsVisible = false; b.Speed = 0; b.HomeX = b.X = b.GoalX; b.HomeZ = b.Z = b.GoalZ; b.Timer = 2 + Chance(b.Id) * 9; }
            else if (!b.IsLeaving && b.Timer < 0 && Chance(b.Id) < 0.02) { Play(ref b, AnimalAct.Alert); b.Timer = 0.5 + Chance(b.Id) * 1.2; }
        }

        private bool NextHole(ref Animal b)
        {
            var placed = _map.SettledIn(Chunk.At(b.X, b.Z));
            if (placed.Count == 0) return false;
            int first = (int)(Chance(b.Id) * placed.Count);
            for (int i = 0; i < placed.Count; i++)
            {
                Placement p = placed[(first + i) % placed.Count];
                double d = GameMath.Distance(p.X, p.Z, b.X, b.Z);
                if (d < 2.5 || d > 13 || !IsRatHole(p.Kind) || !IsRunOpen(b.X, b.Z, p.X, p.Z, d)) continue;
                b.GoalX = p.X; b.GoalZ = p.Z; b.Yaw = GameMath.Heading(p.X - b.X, p.Z - b.Z);
                return true;
            }
            return false;
        }

        /// <summary>Nothing stands between two holes, apart from the holes.</summary>
        private bool IsRunOpen(double ax, double az, double bx, double bz, double d)
        {
            for (double t = 1.2; t < d - 1.2; t += 0.35) if (_physics.IsBlocked(ax + (bx - ax) * t / d, az + (bz - az) * t / d, 0.12)) return false;
            return true;
        }

        private void StepFrog(ref Animal b)
        {
            if (b.Act == AnimalAct.Hop)
            {
                Advance(ref b, false);
                double t = b.ActTime / 0.42;
                b.Y = _physics.GroundHeight(b.X, b.Z) + Math.Max(0, StableMath.Sin(Math.Min(1, t) * Math.PI)) * 0.28;
                if (t < 1) return;
                b.Speed = 0;
                Play(ref b, AnimalAct.Rest);
                // Under water nobody sees it any more.
                if (_map.Terrain.IsInRiver(b.X, b.Z)) { b.IsVisible = false; if (b.IsLeaving) b.Size = 0; else b.Timer = 6; return; }
                b.Timer = b.IsLeaving ? 0.12 : 2 + Chance(b.Id) * 8;
                return;
            }
            if (b.Timer > 0) return;
            double yaw = b.IsLeaving ? ToWater(b) : GameMath.Heading(b.HomeX - b.X, b.HomeZ - b.Z) + (Chance(b.Id) - 0.5) * 3;
            double x = b.X + StableMath.Sin(yaw) * 0.7, z = b.Z + StableMath.Cos(yaw) * 0.7;
            if (_physics.IsBlocked(x, z, 0.1) && !_map.Terrain.IsInRiver(x, z)) { b.Timer = 0.4; if (b.IsLeaving) b.Phase += 1; return; }
            b.Yaw = GameMath.WrapAngle(yaw); b.Speed = b.IsLeaving ? 2.6 : 1.5; b.IsVisible = true;
            Play(ref b, AnimalAct.Hop);
        }

        private double ToWater(in Animal b)
        {
            double d = _map.Terrain.RiverDistance(b.X, b.Z), dx = _map.Terrain.RiverDistance(b.X + 0.5, b.Z) - d, dz = _map.Terrain.RiverDistance(b.X, b.Z + 0.5) - d;
            return GameMath.Heading(-dx, -dz);
        }

        private void StepMoth(ref Animal b)
        {
            // They come out of nowhere because they are nothing, and go the same way.
            b.Size = b.IsLeaving ? b.Size - Fixed * 0.7 : Math.Min(1, b.Size + Fixed * 0.5);
            double s = b.Id * 1.7, t = b.Phase * (1.6 + b.Id % 5 * 0.23), r = 0.35 + 0.3 * StableMath.Sin(t * 0.7 + s);
            double x = _groups[b.Group].X + StableMath.Sin(t + s) * r + StableMath.Sin(t * 3.1) * 0.08, z = _groups[b.Group].Z + StableMath.Cos(t * 1.13 + s) * r;
            b.Yaw = GameMath.Heading(x - b.X, z - b.Z); b.Speed = GameMath.Distance(x, z, b.X, b.Z) / Fixed;
            b.X = x; b.Z = z; b.Y = b.HomeY + 3.55 + StableMath.Sin(t * 1.9 + s) * 0.32;
        }

        private void StepBat(ref Animal b)
        {
            Play(ref b, AnimalAct.Fly);
            if (!b.IsLeaving)
            {
                double s = b.Id * 2.1, t = b.Phase * 0.55;
                b.GoalX = b.HomeX + StableMath.Sin(t + s) * 11 + StableMath.Sin(t * 2.7) * 4; b.GoalZ = b.HomeZ + StableMath.Sin(t * 0.8 + s * 2) * 11;
            }
            Steer(ref b, 7.5, 3.2, 6);
            // It looks ahead, or it would fly into a rising hill.
            double ground = Math.Max(_physics.GroundHeight(b.X, b.Z), _physics.GroundHeight(b.X + StableMath.Sin(b.Yaw) * 8, b.Z + StableMath.Cos(b.Yaw) * 8));
            double want = ground + (b.IsLeaving ? 16 : 6.5 + StableMath.Sin(b.Phase * 1.9 + b.Id) * 1.8);
            // Quick, broken beats of the wing.
            b.Y += GameMath.Clamp((want - b.Y) * 1.6, -5, 9) * Fixed + StableMath.Sin(b.Phase * 21) * 0.018;
            Advance(ref b, false);
        }

        // --- Steering ---

        private static bool Arrived(in Animal b, double within) => GameMath.Distance(b.X, b.Z, b.GoalX, b.GoalZ) < within;

        private static void Steer(ref Animal b, double speed, double turn, double hurry)
        {
            double to = GameMath.WrapAngle(GameMath.Heading(b.GoalX - b.X, b.GoalZ - b.Z) - b.Yaw);
            b.Yaw = GameMath.WrapAngle(b.Yaw + GameMath.Clamp(to * 4, -turn, turn) * Fixed);
            b.Speed += GameMath.Clamp(speed * GameMath.Clamp(StableMath.Cos(to) + 0.35, 0.25) - b.Speed, -hurry * 2 * Fixed, hurry * Fixed);
        }

        /// <summary>Goes where it looks. False when something solid is in the way of a creature that walks.</summary>
        private bool Advance(ref Animal b, bool minds)
        {
            double x = b.X + StableMath.Sin(b.Yaw) * b.Speed * Fixed, z = b.Z + StableMath.Cos(b.Yaw) * b.Speed * Fixed;
            if (minds && _physics.IsBlocked(x, z, 0.3) && !_physics.IsBlocked(b.X, b.Z, 0.3)) return false;
            b.X = x; b.Z = z;
            if (b.Act != AnimalAct.Fly) b.Y = _physics.GroundHeight(x, z);
            return true;
        }

        /// <summary>Round whatever a fleeing animal ran up against.</summary>
        private void Deflect(ref Animal b)
        {
            for (int i = 1; i <= 6; i++)
            {
                double a = b.Yaw + (i % 2 == 0 ? -1 : 1) * i * 0.35;
                if (_physics.IsBlocked(b.X + StableMath.Sin(a) * 1.2, b.Z + StableMath.Cos(a) * 1.2, 0.3)) continue;
                b.GoalX = b.X + StableMath.Sin(a) * 140; b.GoalZ = b.Z + StableMath.Cos(a) * 140;
                b.Yaw = GameMath.WrapAngle(b.Yaw + GameMath.WrapAngle(a - b.Yaw) * 0.35);
                return;
            }
            b.Yaw = GameMath.WrapAngle(b.Yaw + 0.2);
        }

        private bool Wander(ref Animal b, double around, double room)
        {
            double a = Chance(b.Id) * GameMath.Tau, r = around * (0.3 + 0.7 * Chance(b.Id + 7)), x = b.HomeX + StableMath.Sin(a) * r, z = b.HomeZ + StableMath.Cos(a) * r;
            if (_physics.IsBlocked(x, z, room) || !_physics.IsOpenWay(b.X, b.Z, x, z)) return false;
            b.GoalX = x; b.GoalZ = z;
            return true;
        }
    }
}

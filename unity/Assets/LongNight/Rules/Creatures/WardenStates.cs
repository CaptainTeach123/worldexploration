#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The Wychwood Warden: a guardian of one place. Its drive is anger, raised by fire, felled wood and loud
    /// trespass on its ground. It never hunts anyone beyond its border.
    /// </summary>
    internal static class WardenStates
    {
        /// <summary>Above most other states. It sleeps by day, and fire on its ground makes it angry.</summary>
        private static readonly State<Beast> Rule = new State<Beast>("rule", tick: (b, dt) =>
        {
            if (b.World.Phase == DayPhase.Day) return Rooted;
            NearFire? fire = b.World.FireNear(b.X, b.Z, 60);
            if (fire != null && b.Home.Contains(fire.Value.X, fire.Value.Z)) b.Drive = GameMath.Clamp(b.Drive + dt * 0.035);
            return null;
        });

        public static readonly State<Beast> Rooted = new State<Beast>("rooted", Rule,
            b => { b.Play("rooted"); b.Speed = 0; b.Target = 0; },
            (b, dt) =>
            {
                if (b.World.Phase == DayPhase.Day) { b.Drive = Math.Max(0, b.Drive - dt * 0.004); return null; }
                Prey? p = NearestTrespasser(b);
                if (p == null) { b.Drive = Math.Max(0, b.Drive - dt * 0.01); return null; }
                b.Drive = GameMath.Clamp(b.Drive + dt * (p.Speed > 4.5 ? 0.006 : 0.0015) * b.World.Menace);
                if (b.Drive <= 0.35 || b.DistanceTo(p) >= 70) return null;
                b.Target = p.Id;
                return Watch;
            });

        public static readonly State<Beast> Watch = new State<Beast>("watch", Rule,
            b => { b.Play("watch"); b.Sound("groan", 4, 1); },
            (b, dt) =>
            {
                Prey? p = NearestTrespasser(b);
                if (p == null) return Rooted;
                b.Target = p.Id; b.Speed = 0; b.Face(p, dt, 1.2);
                // Standing still calms it.
                b.Drive = GameMath.Clamp(b.Drive + dt * (p.Speed < 0.3 ? -0.03 : 0.012));
                if (b.Drive < 0.2) return Rooted;
                return b.Drive > 0.6 && b.States.Time > 3 ? Walk : null;
            });

        public static readonly State<Beast> Walk = new State<Beast>("walk", Rule,
            b => { b.Play("walk"); b.Timer = 0; b.World.ReportClimax(); },
            (b, dt) =>
            {
                Prey? p = NearestTrespasser(b);
                if (p == null) { b.Drive -= dt * 0.08; return b.Drive < 0.3 ? Rooted : null; }
                b.Target = p.Id; b.Drive = Math.Max(0, b.Drive - dt * 0.006);
                if (b.Drive < 0.25) return Watch;
                b.MoveTo(p, 2.7, dt, 3, 1.8);
                // The timer counts metres here: one footfall for each stride.
                b.Timer += b.Speed * dt;
                if (b.Timer > 2.6) { b.Timer = 0; b.Sound("stomp", 0, 1); }
                return b.DistanceTo(p) < 5 && b.AngleTo(p) < 0.6 ? Slam : null;
            });

        /// <summary>Nothing interrupts it once it has begun.</summary>
        public static readonly State<Beast> Slam = new State<Beast>("slam", null,
            b => { b.Play("slam"); b.Flag = false; b.Speed = 0; },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p != null && b.States.Time < 0.7) b.Face(p, dt, 2);
                if (!b.Flag && b.States.Time > 1.15) { b.Flag = true; b.Sound("stomp", 0, 1.6); b.World.Strike(b, new Blow(5.6, 0.9, 52, unstoppable: true)); }
                return b.States.Time > 2.3 ? Walk : null;
            });

        /// <summary>Somebody remembered the rowan.</summary>
        public static readonly State<Beast> Appeased = new State<Beast>("appeased", null,
            b => { b.Play("bow"); b.Drive = 0; b.Target = 0; b.Speed = 0; b.Sound("groan", 4, 0.5); },
            (b, dt) => b.States.Time > 150 || b.World.Phase == DayPhase.Day ? Rooted : null);

        private static Prey? NearestTrespasser(Beast b)
        {
            Prey? best = null;
            double nearest = double.PositiveInfinity;
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                double d = b.DistanceTo(prey[i]);
                if (prey[i].IsOpen && d < nearest && b.Home.Contains(prey[i].X, prey[i].Z)) { best = prey[i]; nearest = d; }
            }
            return best;
        }
    }
}

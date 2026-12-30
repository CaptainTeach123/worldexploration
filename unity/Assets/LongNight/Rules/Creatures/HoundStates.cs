#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>The Hollow Hound: a stalker. It chooses the isolated, waits, commits once, then melts away.</summary>
    internal static class HoundStates
    {
        private enum Approach { Freeze, Close, BackOff, Shadow }

        /// <summary>Above every other state. Dawn and the loss of its prey come before anything else.</summary>
        private static readonly State<Beast> Wild = new State<Beast>("wild", tick: (b, dt) =>
        {
            if (b.World.Phase == DayPhase.Day) return Fade;
            if (b.Target == 0) return null;
            Prey? p = b.FindPrey();
            if (p != null && p.IsOpen) return null;
            b.Target = 0;
            return Prowl;
        });

        public static readonly State<Beast> Prowl = new State<Beast>("prowl", Wild,
            b => { b.Play("walk"); b.Goal = null; b.Timer = 0; b.Drive = Math.Min(b.Drive, 0.3); },
            (b, dt) =>
            {
                if (b.Goal == null || b.MoveTo(b.Goal.Value, 3.1, dt) || b.States.Time > b.Timer) { b.Goal = b.Roam(40); b.Timer = b.States.Time + 14; }
                b.Sense(dt);
                Memory.Trace? m = b.Memory.Surest();
                if (m == null) return null;
                if (m.Awareness > 0.35) { b.Target = m.Id; return Stalk; }
                if (m.Awareness > 0.12) b.Goal = new GroundPoint(m.X, m.Z);
                return null;
            });

        public static readonly State<Beast> Stalk = new State<Beast>("stalk", Wild,
            b => { b.Timer = 0; if (!b.Flag) { b.Flag = true; b.Sound("howl", 1, 1); } },
            (b, dt) =>
            {
                b.Sense(dt);
                Prey? p = b.FindPrey();
                if (p == null) return Prowl;
                Memory.Trace? m = b.Memory.Of(p.Id);
                double d = b.DistanceTo(p);
                if (m == null || (d > 95 && b.World.Now - m.Time > 14)) { b.Target = 0; b.Flag = false; return Prowl; }
                b.Drive = GameMath.Clamp(b.Drive + NerveRate(b, p) * dt);
                b.Timer -= dt;
                Approach approach = ChooseApproach(b, p, d);
                if (approach == Approach.Freeze)
                {
                    b.Play("stare"); b.Speed = 0; b.Face(p, dt);
                    if (b.Timer < 0) { b.Timer = 9 + b.World.Random.Next() * 9; b.Sound("growl", 0.8, 0.5); }
                }
                else Shadow(b, p, approach, dt);
                return b.Drive >= 1 && d < 34 && b.World.MayAttack ? Charge : null;
            });

        public static readonly State<Beast> Charge = new State<Beast>("charge", Wild,
            b => { b.Play("run"); b.World.ReportClimax(); b.Sound("growl", 0.8, 1); },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p == null) return Prowl;
                if (b.World.FireNear(b.X, b.Z, 6) != null || b.States.Time > 9) return Retreat;
                b.MoveTo(p, 7.6, dt, 1.7, 9);
                return b.DistanceTo(p) < 2.6 && b.AngleTo(p) < 0.7 ? Bite : null;
            });

        public static readonly State<Beast> Bite = new State<Beast>("bite", Wild,
            b => { b.Play("bite"); b.Flag = false; b.Speed = 0; },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                double t = b.States.Time;
                // It keeps pace while it gathers itself, so that walking on is no defence. A dodge still is.
                if (p != null && t < 0.3) { b.Face(p, dt, 8); if (b.DistanceTo(p) > 1.5) b.MoveTo(p, Math.Min(5, 2 + p.Speed), dt, 1.4, 8); }
                if (t > 0.3 && t < 0.5) b.MoveTo(b.X + StableMath.Sin(b.Yaw) * 3, b.Z + StableMath.Cos(b.Yaw) * 3, 6.5, dt, 0);
                if (!b.Flag && t > 0.38) { b.Flag = true; b.Sound("bite", 0.8, 1); if (!b.World.Strike(b, new Blow(2.3, 0.9, 20))) return Reel; }
                if (t <= 0.95) return null;
                b.Drive -= 0.28;
                return b.Drive > 0.35 && b.World.Random.Next() < 0.65 ? Circle : Retreat;
            });

        public static readonly State<Beast> Circle = new State<Beast>("circle", Wild,
            b => { b.Play("walk"); b.Timer = 1.1 + b.World.Random.Next() * 1.3; },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p == null) return Prowl;
                double a = GameMath.Heading(b.X - p.X, b.Z - p.Z) + (b.Id % 2 != 0 ? 0.5 : -0.5);
                b.MoveTo(p.X + StableMath.Sin(a) * 5, p.Z + StableMath.Cos(a) * 5, 3.8, dt, 0.4);
                return b.States.Time > b.Timer ? Charge : null;
            });

        /// <summary>Thrown back by a parry or a heavy blow.</summary>
        public static readonly State<Beast> Reel = new State<Beast>("reel", null,
            b => { b.Play("reel"); b.Speed = 0; b.Drive -= 0.3; },
            (b, dt) => b.States.Time <= 1.3 ? null : b.Drive > 0.4 ? Circle : Retreat);

        public static readonly State<Beast> Retreat = new State<Beast>("retreat", Wild,
            b => { b.Play("run"); b.Drive = Math.Min(b.Drive, 0.35); },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                double a = p != null ? GameMath.Heading(b.X - p.X, b.Z - p.Z) : b.Yaw;
                b.MoveTo(b.X + StableMath.Sin(a) * 12, b.Z + StableMath.Cos(a) * 12, 7, dt, 0.5);
                if (b.States.Time <= 5) return null;
                return b.Health < b.Species.Health * 0.35 ? Fade : Stalk;
            });

        /// <summary>Goes home and is gone.</summary>
        public static readonly State<Beast> Fade = new State<Beast>("fade", null,
            b => { b.Play("run"); b.Target = 0; b.Flag = false; },
            (b, dt) =>
            {
                b.MoveTo(b.Home.X, b.Home.Z, 6.5, dt, 4);
                if (b.States.Time > 7) { b.Asleep = true; b.Hidden = true; }
                return null;
            });

        /// <summary>Rises while the hunted player looks weak, and falls while they look dangerous.</summary>
        private static double NerveRate(Beast b, Prey p)
        {
            double alone = p.Party == 1 ? 0.45 : GameMath.Clamp((p.Apart - 8) / 18);
            double rate = 0.012 + alone * 0.05 + (1 - p.Health) * 0.05 + (p.Speed > 4.5 ? 0.02 : 0);
            if (p.Light > 0.5) rate *= 0.45;
            if (b.World.FireNear(p.X, p.Z, 11) != null) rate = -0.05;
            else if (p.Party > 1 && p.Apart < 7) rate = -0.012;
            return rate * (rate > 0 ? 0.4 + b.World.Menace : 1);
        }

        private static Approach ChooseApproach(Beast b, Prey p, double d)
        {
            var choice = new BestChoice<Approach>(0.01, Approach.Shadow);
            choice.Offer(Approach.Freeze, b.IsWatchedBy(p) && d < 30 ? 0.7 : 0);
            choice.Offer(Approach.Close, GameMath.Clamp((d - 24) / 20));
            choice.Offer(Approach.BackOff, GameMath.Clamp((15 - d) / 6));
            choice.Offer(Approach.Shadow, 0.35);
            return choice.Value;
        }

        /// <summary>Follows from behind and to one side.</summary>
        private static void Shadow(Beast b, Prey p, Approach approach, double dt)
        {
            double side = (b.Id % 2 != 0 ? 1 : -1) * 0.7, a = p.Yaw + Math.PI + side, r = approach == Approach.Close ? 18 : approach == Approach.BackOff ? 26 : 20;
            b.Play("walk");
            b.MoveTo(p.X + StableMath.Sin(a) * r, p.Z + StableMath.Cos(a) * r, approach == Approach.Close ? 5.2 : Math.Max(2.2, Math.Min(p.Speed + 0.4, 5.6)), dt, 1.5);
            if (b.Speed < 0.2) { b.Play("stare"); b.Face(p, dt); }
        }
    }
}

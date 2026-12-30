#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// A stalker. It chooses whoever lags behind and waits for its nerve. Silver opens it, iron hardly does. It will
    /// not come to a fire, and one that is lit under its nose throws it.
    /// </summary>
    internal sealed class HollowHound : Species
    {
        public HollowHound() : base(CreatureKind.Hound, "The Hollow Hound", 1400, 0.55, 1.2, new Senses(46, 4.2, 1.5, 0.4))
        {
            Company = new[] { 2.9, 5.8, 8.6 };
            Walk = 3.1; Run = 6.6; Keep = 4.6; Spin = 6; Pace = new[] { 1.0, 0.75, 0.5 }; Footing = 11;
            Cry = Voice("hound_cry", "howl", 1); HurtCry = Voice("hound_hurt", "growl", 1.35);
        }

        internal override State<Beast> AfterTurn => Fight.Wide;

        public override double HurtBy(Beast beast, WeaponId weapon, bool silvered) => silvered ? 1.25 : 0.45;

        internal override double Favours(Prey p) => p.Party > 1 ? GameMath.Clamp((p.Apart - 5) / 12) * 14 : 0;

        internal override Barrier? Bars(Beast b, Prey p)
        {
            NearFire? f = b.World.FireNear(p.X, p.Z, 7.5);
            return f == null ? (Barrier?)null : new Barrier(f.Value.X, f.Value.Z, 8.5);
        }

        internal override void Live(Beast b, double dt)
        {
            if (!b.HasMet || b.World.Now <= b.BareAgain || b.IsHeld || b.States.Current == Fight.Wide || b.World.FireNear(b.X, b.Z, 5) == null) return;
            b.BareAgain = b.World.Now + 14;
            Fight.Stun(b, Fight.Reel, 2.2, 1.3);
        }

        internal override void BeginStalk(Beast b)
        {
            b.Timer = 0;
            if (!b.Flag) { b.Flag = true; b.Sound("howl", 1, 1); }
        }

        internal override State<Beast>? Stalk(Beast b, double dt)
        {
            b.Sense(dt);
            Prey? p = b.FindPrey();
            if (p == null || !p.IsOpen) { b.Target = 0; return Fight.Seek; }
            double d = b.DistanceTo(p);
            if (b.Memory.Of(p.Id) == null && d > 45) { b.Target = 0; b.Flag = false; return Fight.Seek; }
            b.Drive = GameMath.Clamp(b.Drive + Nerve(b, p) * dt);
            b.Timer -= dt;
            b.Kept = b.Drive == 0 ? b.Kept + dt : 0;
            if (b.Kept > Patience) return Fight.Leave;
            if (b.IsWatchedBy(p) && d < 30 && d > 12)
            {
                b.Play("stare"); b.Speed = 0; b.Face(p, dt);
                if (b.Timer < 0) { b.Timer = b.World.Random.Range(7, 15); b.Sound("growl", 0.8, 0.6); }
            }
            else Shadow(b, p, d, dt);
            return b.Drive >= 1 && d < 34 ? Fight.Close : null;
        }

        /// <summary>Follows from behind and to one side.</summary>
        private static void Shadow(Beast b, Prey p, double d, double dt)
        {
            double a = p.Yaw + Math.PI + b.Side * 0.7, r = d < 14 ? 24 : 18;
            b.Play(b.Speed > 4.5 ? "run" : "walk");
            b.MoveTo(p.X + StableMath.Sin(a) * r, p.Z + StableMath.Cos(a) * r, d > 30 ? 6 : Math.Max(2.4, Math.Min(p.Speed + 0.6, 5.8)), dt, 1.5);
            if (b.Speed < 0.2) { b.Play("stare"); b.Face(p, dt); }
        }

        /// <summary>Rises while the hunted look weak and falls while they look dangerous. In the end it always comes.</summary>
        private static double Nerve(Beast b, Prey p)
        {
            if (b.World.FireNear(p.X, p.Z, 11) != null) return -0.03;
            double alone = p.Party == 1 ? 0.7 : GameMath.Clamp((p.Apart - 6) / 14);
            return (0.018 + alone * 0.035 + (1 - p.Health) * 0.04 + (p.Speed > 4.5 ? 0.02 : 0)) * (p.Light > 0.5 ? 0.7 : 1);
        }
    }
}

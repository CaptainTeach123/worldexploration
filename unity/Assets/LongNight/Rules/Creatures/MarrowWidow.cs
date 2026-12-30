#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>A drowner who keeps to the river. While she is wet, a blade only parts water. Salt and fire dry her.</summary>
    internal sealed class MarrowWidow : Species
    {
        private const double DryFromSalt = 24, DryFromFire = 6, WetFor = 24;

        public MarrowWidow() : base(CreatureKind.Marrow, "The Marrow Widow", 950, 0.7, 3.2, new Senses(44, 6.2, 1.4, 0.5))
        {
            Company = new[] { 2.6, 4.9, 7.2 };
            Walk = 2; Run = 5; Keep = 3.6; Spin = 3.2; Pace = new[] { 1.4, 1.1, 0.8 }; Footing = 9;
            Cry = Voice("marrow_cry", "groan", 1.5); HurtCry = Voice("marrow_hurt", "shriek", 0.75);
        }

        internal override State<Beast> AfterTurn => Fight.Wide;

        public override double HurtBy(Beast beast, WeaponId weapon, bool silvered) => beast.IsBare ? 1.25 : 0.5;

        internal override bool Follows(Beast b, Prey p) => b.Home.Reaches(p.X, p.Z, 40);

        internal override void Live(Beast b, double dt)
        {
            if (!b.HasMet || b.States.Current == Fight.Leave || b.States.Current == Fight.Turn) return;
            // Once dry, she steps over salt until the river has had her back for a while.
            Ward? salt = b.World.Now > b.BareAgain ? b.World.WardNear(b.X, b.Z) : null;
            if (salt != null)
            {
                b.World.Spend(salt.Value);
                b.BareUntil = b.World.Now + DryFromSalt; b.BareAgain = b.BareUntil + WetFor;
                Fight.Stun(b, Fight.Reel, 2.6, 1.3);
            }
            else if (b.World.FireNear(b.X, b.Z, 6) != null) b.BareUntil = Math.Max(b.BareUntil, b.World.Now + DryFromFire);
        }

        /// <summary>Dried out, she has no water to send.</summary>
        internal override bool Refuses(Beast b, Move m) => m.Douses && b.IsBare;

        internal override void BeginStalk(Beast b) { b.Hidden = false; b.Sound("voice_closer", 2, 1, 0.6); }

        internal override State<Beast>? Stalk(Beast b, double dt)
        {
            Prey? p = Fight.Nearest(b);
            if (p == null) return Fight.Seek;
            b.Target = p.Id;
            double d = b.DistanceTo(p);
            b.Play("walk");
            b.MoveTo(p, d > 24 ? Run : 2.6, dt, 3, 4);
            return d < 17 ? Fight.Close : null;
        }
    }
}

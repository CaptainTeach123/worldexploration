#nullable enable
namespace LongNight.Rules
{
    /// <summary>A judge. He finds people by the light they carry, and once in each manner must kneel when the hour is rung.</summary>
    internal sealed class AntleredSaint : Species
    {
        public AntleredSaint() : base(CreatureKind.Saint, "The Antlered Saint", 1650, 0.9, 4.4, new Senses(56, 6.2, 1, 0.7))
        {
            Company = new[] { 2.3, 4.4, 6.5 };
            Walk = 2; Run = 4.8; Keep = 4.2; Spin = 2.6; Pace = new[] { 1.1, 0.9, 0.65 }; Footing = 8;
            Cry = Voice("saint_cry", "bell", 0.55); HurtCry = Voice("saint_hurt", "groan", 1.6);
        }

        public override double HurtBy(Beast beast, WeaponId weapon, bool silvered) => 0.85;

        internal override double Favours(Prey p) => p.HasLamp ? 6 : 0;

        /// <summary>Whoever carries no light is hard to aim at.</summary>
        internal override double Aim(Beast b, Prey p) => p.HasLamp || b.World.FireNear(p.X, p.Z, 7) != null ? 1 : 0.45;

        internal override string? Answer(Beast b, ItemId item)
        {
            if (item != ItemId.Bell) return null;
            if (b.States.Current == Fight.Turn) return "He does not hear it.";
            if (b.HasMet && b.BowedIn >= b.Manner) return "He has knelt to that hour already.";
            b.BowedIn = b.Manner; b.Flag = true;
            Fight.Stun(b, Fight.Bow, 5.5, 1.5);
            return "The hour is rung. He kneels.";
        }

        internal override void BeginStalk(Beast b) { b.Timer = 0; b.Play("walk"); }

        internal override State<Beast>? Stalk(Beast b, double dt)
        {
            Prey? p = Fight.Nearest(b);
            if (p == null) return Fight.Seek;
            b.Target = p.Id;
            double d = b.DistanceTo(p);
            b.Timer -= dt;
            if (b.Timer < 0) { b.Timer = 5; b.Sound("bell", 4, 0.5, 0.75); }
            b.Play("walk");
            b.MoveTo(p, d > 26 ? Run : 2.4, dt, 5, 2.6);
            return d < 14 ? Fight.Close : null;
        }
    }
}

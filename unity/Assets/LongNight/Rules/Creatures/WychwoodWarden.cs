#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// A guardian. It answers to a rowan sprig once in each manner, hates an axe, and will not leave its ground.
    /// Whoever strikes it while it bows has broken the promise.
    /// </summary>
    internal sealed class WychwoodWarden : Species
    {
        public WychwoodWarden() : base(CreatureKind.Warden, "The Wychwood Warden", 1850, 1.3, 5.5, new Senses(46, 6.2, 0.9, 0.5))
        {
            Company = new[] { 2.3, 3.8, 5.2 };
            Walk = 2.3; Run = 4.6; Keep = 4.4; Spin = 1.9; Pace = new[] { 1.8, 1.5, 1.2 }; Footing = 7;
            Cry = Voice("warden_cry", "groan", 0.75); HurtCry = Voice("warden_hurt", "groan", 1.3);
        }

        public override double HurtBy(Beast beast, WeaponId weapon, bool silvered) => weapon == WeaponId.Axe ? 1.15 : 0.82;

        internal override bool Follows(Beast b, Prey p) => b.Home.Contains(p.X, p.Z);

        internal override string? Answer(Beast b, ItemId item)
        {
            if (item != ItemId.Rowan) return null;
            if (b.States.Current == Fight.Turn) return "It does not see you. It sees fire.";
            if (b.HasMet && b.BowedIn >= b.Manner) return "It has heard that promise already.";
            b.BowedIn = b.Manner; b.Flag = false;
            b.Sound("groan", 4, 0.5, 0.9);
            Fight.Stun(b, Fight.Bow, 6, 1.6);
            return "It bows its head. The wood goes quiet.";
        }

        internal override void BeginStalk(Beast b) { b.Play("stare"); b.Speed = 0; b.Timer = 3.5; b.Sound("groan", 4, 1); }

        internal override State<Beast>? Stalk(Beast b, double dt)
        {
            Prey? p = Fight.Nearest(b);
            if (p == null) return Fight.Seek;
            b.Target = p.Id;
            double d = b.DistanceTo(p);
            b.Timer -= dt;
            if (b.Timer > 0) { b.Face(p, dt, 1.4); return null; }
            b.Play("walk");
            b.MoveTo(p, d > 22 ? Run : 3, dt, 5, 2.4);
            // Drive counts metres here: one footfall for each stride.
            b.Drive += b.Speed * dt;
            if (b.Drive > 2.6) { b.Drive = 0; b.Sound("stomp", 0, 0.8); }
            return d < 13 ? Fight.Close : null;
        }
    }
}

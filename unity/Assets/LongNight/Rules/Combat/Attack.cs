#nullable enable
namespace LongNight.Rules
{
    /// <summary>One attack. Times are in seconds, and animation is driven by the same numbers.</summary>
    public sealed class Attack
    {
        internal Attack(double windup, double active, double recover, double damage, double reach, double arc, double lunge, double stagger, double stamina)
        {
            Windup = windup; Active = active; Recover = recover; Damage = damage; Reach = reach; Arc = arc; Lunge = lunge; Stagger = stagger; Stamina = stamina;
        }

        public double Windup { get; }
        /// <summary>How long the blow can land.</summary>
        public double Active { get; }
        public double Recover { get; }
        public double Damage { get; }
        public double Reach { get; }
        /// <summary>Half of the arc, in radians.</summary>
        public double Arc { get; }
        public double Lunge { get; }
        public double Stagger { get; }
        public double Stamina { get; }

        public double Length => Windup + Active + Recover;
        public bool Lands(double time) => time >= Windup && time <= Windup + Active;
    }
}

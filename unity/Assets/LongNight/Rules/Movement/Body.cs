#nullable enable
namespace LongNight.Rules
{
    /// <summary>What a player is doing.</summary>
    public enum ActionId { Move, Block, Light1, Light2, Heavy, Dodge, Stagger, Down, Dead }

    /// <summary>
    /// Everything that the predicted step reads and writes. Keep it flat, because the client copies it to replay
    /// commands.
    /// </summary>
    public sealed class Body
    {
        /// <summary>Position of the feet.</summary>
        public double X, Y, Z;
        public double VelocityX, VelocityY, VelocityZ;
        public double Stamina = Rules.Stamina.Max;
        /// <summary>Seconds until stamina returns.</summary>
        public double StaminaDelay;
        public ActionId Action;
        /// <summary>Seconds since the action began.</summary>
        public double ActionTime;
        /// <summary>Direction of a dodge.</summary>
        public double DodgeX, DodgeZ = 1;
        public double Yaw;
        public bool Grounded = true;
        /// <summary>Buttons of the last command, to tell a press from a hold.</summary>
        public Buttons Held;
        public WeaponId Weapon;
        /// <summary>Set by the server and copied to the client, so that both step alike.</summary>
        public CallingId Calling;
        public bool Hungry;

        public Body() { }

        public Body(double x, double y, double z, double yaw) { X = x; Y = y; Z = z; Yaw = yaw; }

        public Body Copy() => (Body)MemberwiseClone();

        /// <summary>Speed over the ground.</summary>
        public double Speed => StableMath.Hypot(VelocityX, VelocityZ);

        internal void Begin(ActionId action) { Action = action; ActionTime = 0; }
    }
}

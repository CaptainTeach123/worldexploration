#nullable enable
namespace LongNight.Rules
{
    /// <summary>What a player is doing.</summary>
    public enum ActionId
    {
        Move, Block, Light1, Light2, Heavy, Dodge, Stagger, Down, Dead,
        /// <summary>Pulled off their feet by a net.</summary>
        Drag,
        /// <summary>A Professor heals somebody.</summary>
        Cast,
        /// <summary>She becomes the shadow of herself, or comes back out of it.</summary>
        TurnShadow, TurnLight,
        /// <summary>The thrust that answers a parry. See <see cref="Fencing"/>.</summary>
        Riposte,
        /// <summary>A Veteran raises the arm and shoots the hook. See <see cref="Grapple"/>.</summary>
        Hook,
        /// <summary>The hook has taken hold of something too heavy to come, and it pulls him to it.</summary>
        Haul,
    }

    /// <summary>What trophies change in how a body moves and breathes. They travel in the body, so that both sides step alike.</summary>
    [System.Flags]
    public enum Boons
    {
        None = 0,
        /// <summary>Running costs no breath.</summary>
        Fleet = 1,
        /// <summary>Breath returns twice as fast.</summary>
        Warm = 2,
    }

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
        /// <summary>Direction of a dodge, the velocity of whatever drags them, or the place to which their own hook hauls them.</summary>
        public double DodgeX, DodgeZ = 1;
        public double Yaw;
        public bool Grounded = true;
        /// <summary>Buttons of the last command, to tell a press from a hold.</summary>
        public Buttons Held;
        public WeaponId Weapon;
        /// <summary>Set by the server and copied to the client, so that both step alike.</summary>
        public CallingId Calling;
        public bool Hungry;
        public Boons Boons;
        /// <summary>Only a Professor has one. It changes at the end of the act that changes it.</summary>
        public AuraKind Aura;
        /// <summary>How fast strokes run. Set by the server alone. The step does not ask for it yet, and 1 is the usual pace.</summary>
        public double Tempo = 1;
        /// <summary>Seconds for which a crowd has held them although they wanted to go. See <see cref="Bodies.HemmedTime"/>.</summary>
        public double Hemmed;
        /// <summary>Seconds for which the next light stroke still answers a parry.</summary>
        public double Riposte;
        /// <summary>Where the hook is while it flies, and in which direction. <see cref="HookOut"/> counts the metres, and is 0 when it hangs at the arm.</summary>
        public double HookX, HookY, HookZ, HookYaw, HookOut;
        /// <summary>The foe that it has hold of, or 0.</summary>
        public int HookHolds;

        public Body() { }

        public Body(double x, double y, double z, double yaw) { X = x; Y = y; Z = z; Yaw = yaw; }

        public Body Copy() => (Body)MemberwiseClone();

        /// <summary>Speed over the ground.</summary>
        public double Speed => StableMath.Hypot(VelocityX, VelocityZ);

        internal void Begin(ActionId action) { Action = action; ActionTime = 0; }
    }
}

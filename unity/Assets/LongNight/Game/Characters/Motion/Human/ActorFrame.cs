#nullable enable
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>What a character does at this moment, as the server says it.</summary>
    public struct ActorFrame
    {
        public Vector3 Place;
        /// <summary>Radians about +Y, 0 towards +Z and positive to the right.</summary>
        public float Yaw;
        public Vector3 Velocity;
        public string Act;
        public float ActTime;
        public string? Weapon;
        /// <summary>What somebody of the town carries, by the names of LongNight.Rules.TownProp.</summary>
        public string? Prop;
        public bool Lantern, Alert, Talking, Crouching;
        public float Health;
        /// <summary>How far she is the shadow of herself, 0 to 1. It changes how she stands and walks. Only the Professor has one.</summary>
        public float Shade;
        public Vector3 LookAt;
        /// <summary>A small sign over whatever they do, such as a nod to somebody who goes by, and the seconds since it began. A name of LongNight.Rules.Pastime.</summary>
        public string? Sign; public float SignTime;
        public Carriage Carriage;
        public bool HasLookAt;
        /// <summary>The hook of a Veteran is out, and something hangs on it.</summary>
        public bool HookOut, HookTaut;
        /// <summary>How much of a crowd he is walking into, 0 to 1.</summary>
        public float Press;
        /// <summary>Cloth is worked out more simply.</summary>
        public bool Plain;
        /// <summary>Too small on the screen for a sleeve to be seen in a coat: elbows, hands and weapons are no longer kept clear of the clothes.</summary>
        public bool Loose;
        /// <summary>In the distance feet, hands and cloth are left out.</summary>
        public bool Far;
    }

    /// <summary>Anything that turns the state of a character into bones.</summary>
    public interface IFigure
    {
        Solver Bones { get; }
        /// <summary>Turn of the whole body in the world. It differs from the yaw of the state in a roll.</summary>
        float Facing { get; }
        void Update(in ActorFrame f, float dt, IGround? ground);
        /// <summary>A blow has landed from this direction in the world, with a strength from 0 to 1.</summary>
        void Hurt(Vector3 from, float strength);
        /// <summary>Drops everything that carries over from the frame before.</summary>
        void Forget();
        Cloth Cloth { get; }
    }

    /// <summary>Place and turn of something that is held, in the space of the character.</summary>
    public struct Held
    {
        public Vector3 Place;
        public Quaternion Turn;
        public bool Shown;
        /// <summary>Lies in the world and no longer follows the body.</summary>
        public bool Loose;
    }
}

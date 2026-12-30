#nullable enable
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Anybody or anything that the server has told about, apart from the player.</summary>
    public sealed class Remote
    {
        internal readonly PoseTrack Track = new PoseTrack();
        internal long SeenAt = -1;

        internal Remote(int id) => Id = id;

        public int Id { get; }
        /// <summary>The newest state. Its position is ahead of what is drawn: use <see cref="Pose"/>.</summary>
        public EntityState State { get; internal set; }
        /// <summary>Where to draw it now.</summary>
        public DrawnPose Pose { get; internal set; }
        /// <summary>Speed of what is drawn, so that legs match what the eye sees.</summary>
        public double VelocityX { get; internal set; }
        public double VelocityZ { get; internal set; }
        /// <summary>Local time in seconds at which the present act began.</summary>
        public double ActBegan { get; internal set; }
        /// <summary>How far it is drawn at the time of the player and not in the past, from 0 to 1. See <see cref="ClientSession"/>.</summary>
        public double Nearness { get; internal set; }
        /// <summary>What the last snapshot moved it by at that time, and still has to fade.</summary>
        internal double OffX, OffZ;
        public bool IsNew { get; internal set; } = true;
    }
}

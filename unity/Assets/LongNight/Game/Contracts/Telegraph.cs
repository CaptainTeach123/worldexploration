#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
    public enum TelegraphForm { Circle, Ring, Cone, Line }

    /// <summary>The ground that a coming blow will strike, exactly as the server will test it.</summary>
    public struct TelegraphShape
    {
        public TelegraphForm form;
        public Vector3 at;
        /// <summary>Degrees about +Y. Cones and lines point this way from <see cref="at"/>.</summary>
        public float yaw;
        /// <summary>Outer radius, or the length of a line.</summary>
        public float radius;
        /// <summary>Safe inner radius of a ring.</summary>
        public float inner;
        /// <summary>Half the angle of a cone, in degrees.</summary>
        public float halfAngle;
        /// <summary>Full width of a line.</summary>
        public float width;
        /// <summary>Seconds since the warning began, and seconds from then until the blow.</summary>
        public float elapsed, duration;
        /// <summary>"shadow", "frost", "water", "candle" or "leaves"</summary>
        public string style;
    }

    public interface ITelegraphView
    {
        void Show(int id, in TelegraphShape s);
        void Clear(int id);
    }
}

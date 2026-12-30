#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
    public interface IWorldView
    {
        /// <summary>The point the camera looks at. Everything near it must be loaded and detailed.</summary>
        void SetFocus(Vector3 p);
        void SetTime(float cycle01, bool night, string weather, float wetness, bool gateOpen);
        /// <summary>1 when the player stands under a roof, 0 outside.</summary>
        void SetIndoor(float k);
        /// <summary>Height of the ground at a point, and what it is made of.</summary>
        float Surface(Vector3 p, out string kind);
        bool Ready { get; }
    }

    /// <summary>Optional. A world view that also draws lasting marks on the ground implements this as well.</summary>
    public interface IDecalView
    {
        /// <param name="kind">"blood", "scorch", "salt", "frost", "claw"</param>
        void Mark(string kind, Vector3 at, Vector3 along, float size, float seconds);
    }
}

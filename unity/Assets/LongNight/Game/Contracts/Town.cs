#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
    /// <summary>
    /// Optional. A world view that shows how the town keeps its hours implements this as well. Called for a house or a lamp
    /// when the server has told something new about it. Positions are those of the house and of the lamp post.
    /// </summary>
    public interface ITownView
    {
        void ShowHouse(Vector3 at, bool windowsLit, bool shuttersOpen, bool doorOpen, bool hearthLit);
        void ShowLamp(Vector3 at, bool burns);
        /// <summary>In every frame. 1 silences the world before a beast arrives, and whatever can fly or run has gone.</summary>
        void Hush(float k);
    }
}

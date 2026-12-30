#nullable enable
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>The motion system uses the vectors of .NET, so that it runs without the engine. Both spaces are the same.</summary>
    internal static class Convert
    {
        public static Vector3 ToUnity(this System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Quaternion ToUnity(this System.Numerics.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W);
        public static System.Numerics.Vector3 ToMotion(this Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        public static System.Numerics.Quaternion ToMotion(this Quaternion q) => new System.Numerics.Quaternion(q.x, q.y, q.z, q.w);
    }
}

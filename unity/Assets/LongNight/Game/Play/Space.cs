#nullable enable
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Between the space of the rules and that of the scene. Everything goes through <see cref="UnitySpace"/>.</summary>
    internal static class Space
    {
        public static Vector3 Point(double x, double y, double z) => new Vector3((float)UnitySpace.X(x), (float)y, (float)z);
        public static Vector3 Point(in DrawnPose p) => Point(p.X, p.Y, p.Z);
        public static float Yaw(double yaw) => (float)UnitySpace.ToUnityYaw(yaw);
        /// <summary>The direction on the ground of a yaw of the rules.</summary>
        public static Vector3 Heading(double yaw) => Point(StableMath.Sin(yaw), 0, StableMath.Cos(yaw));
        public static GroundPoint Ground(Vector3 p) => new GroundPoint(UnitySpace.X(p.x), p.z);
        /// <summary>The yaw of the rules of a direction in the scene.</summary>
        public static double ToRulesYaw(float unityYaw) => UnitySpace.FromUnityYaw(unityYaw);
    }
}

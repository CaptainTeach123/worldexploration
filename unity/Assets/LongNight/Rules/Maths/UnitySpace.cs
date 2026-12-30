#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// The only conversion between the rules and Unity.
    /// <para>
    /// The rules keep the browser version's right-handed space, so that both agree number for number. Unity is
    /// left-handed: x and yaw change sign, y and z stay. Everything that passes a position, a direction or a
    /// yaw between the rules and a scene goes through here. The conversion is its own inverse apart from the
    /// change between radians and degrees.
    /// </para>
    /// </summary>
    public static class UnitySpace
    {
        private const double DegreesPerRadian = 180 / Math.PI;

        /// <summary>X of a position, a velocity or a direction, either way.</summary>
        public static double X(double x) => -x;

        /// <summary>A rules yaw in radians as a Unity rotation about Y, in degrees.</summary>
        public static double ToUnityYaw(double radians) => -radians * DegreesPerRadian;

        /// <summary>A Unity rotation about Y, in degrees, as a rules yaw in radians.</summary>
        public static double FromUnityYaw(double degrees) => -degrees / DegreesPerRadian;
    }
}

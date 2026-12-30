#nullable enable
using System;
using System.Runtime.InteropServices;

namespace LongNight.World.Data
{
    /// <summary>One tree or rock as it lies in World/trees.bytes, 28 bytes long.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct StandingTree
    {
        public const int Stride = 28;

        public float x, y, z;
        /// <summary>Degrees about +Y.</summary>
        public float yaw;
        public float scale, scaleY;
        public ushort mesh, tint;
    }
}

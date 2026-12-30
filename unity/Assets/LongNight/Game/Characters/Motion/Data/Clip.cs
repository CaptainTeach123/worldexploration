#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// How the feet meet the ground in a clip that holds one cycle of a gait. The left foot lands at 0. Moments are
    /// shares of the cycle, and those above 1 have passed into the next one.
    /// </summary>
    public readonly struct Gait
    {
        /// <summary>Speed at which a planted foot stands still, in hip heights per second. For the hound, in metres.</summary>
        public readonly float Speed;
        /// <summary>Direction of travel in radians from straight ahead, positive to the right.</summary>
        public readonly float Heading;
        public readonly float LeftOff, RightOn, RightOff;
        public Gait(float speed, float heading, float leftOff, float rightOn, float rightOff) { Speed = speed; Heading = heading; LeftOff = leftOff; RightOn = rightOn; RightOff = rightOff; }
    }

    public sealed class Clip
    {
        public readonly string Name;
        public readonly int Frames, Joints;
        public readonly bool Loop;
        public readonly float Seconds;
        public readonly Gait Gait;
        private readonly Vector3[] _hips;
        private readonly Quaternion[] _turns;

        internal Clip(string name, bool loop, float fps, Gait gait, Vector3[] hips, Quaternion[] turns)
        {
            Name = name; Loop = loop; Gait = gait; _hips = hips; _turns = turns; Frames = hips.Length; Joints = turns.Length / hips.Length; Seconds = (Frames - 1) / fps;
        }

        /// <summary>Clips that loop wrap around, and others hold their ends.</summary>
        public void Sample(float time, Pose into)
        {
            float share = time / Seconds, x = (Loop ? Turn.Repeat(share) : Turn.Clamp(share)) * (Frames - 1);
            int f = Math.Min(Frames - 2, (int)x); float k = x - f;
            int a = f * Joints, b = a + Joints;
            for (int j = 0; j < Joints; j++) { into.Q[j] = _turns[a + j]; Turn.Blend(ref into.Q[j], _turns[b + j], k); }
            into.Hip = Vector3.Lerp(_hips[f], _hips[f + 1], k);
        }
    }

    /// <summary>All motion clips of one skeleton. Written by tools/unity/characters.py as motion.bytes.</summary>
    public sealed class ClipSet
    {
        public readonly string[] Joints;
        private readonly Dictionary<string, Clip> _clips = new Dictionary<string, Clip>();
        private ClipSet(string[] joints) { Joints = joints; }

        public IReadOnlyDictionary<string, Clip> All => _clips;
        public Clip this[string name] => _clips.TryGetValue(name, out Clip? c) ? c : throw new InvalidDataException($"There is no motion clip {name}.");

        /// <summary>The sets for people and for the hound.</summary>
        public static ClipSet[] ReadAll(byte[] file)
        {
            using var r = new BinaryReader(new MemoryStream(file));
            if (r.ReadByte() != 'L' || r.ReadByte() != 'N' || r.ReadByte() != 'M' || r.ReadByte() != 'O' || r.ReadUInt32() != 1) throw new InvalidDataException("motion.bytes is damaged or from another version. Run tools/unity/characters.py again.");
            var sets = new ClipSet[r.ReadUInt32()];
            for (int s = 0; s < sets.Length; s++)
            {
                var joints = new string[r.ReadUInt32()];
                for (int j = 0; j < joints.Length; j++) joints[j] = Text(r);
                var set = sets[s] = new ClipSet(joints);
                for (uint left = r.ReadUInt32(); left > 0; left--) { Clip c = ReadClip(r, joints.Length); set._clips[c.Name] = c; }
            }
            return sets;
        }

        private static string Text(BinaryReader r) => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));

        private static Clip ReadClip(BinaryReader r, int joints)
        {
            string name = Text(r); int frames = (int)r.ReadUInt32(); bool loop = r.ReadUInt32() != 0; float fps = r.ReadSingle();
            var gait = new Gait(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var hips = new Vector3[frames]; var turns = new Quaternion[frames * joints];
            for (int f = 0; f < frames; f++) hips[f] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < turns.Length; i++) turns[i] = Quaternion.Normalize(new Quaternion(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16()));
            return new Clip(name, loop, fps, gait, hips, turns);
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using LongNight.Rules;

namespace LongNight.Motion
{
    /// <summary>One bone at rest, in the space of the character.</summary>
    public readonly struct Joint
    {
        public readonly string Name;
        public readonly int Parent;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public Joint(string name, int parent, Vector3 position, Quaternion rotation) { Name = name; Parent = parent; Position = position; Rotation = rotation; }
    }

    /// <summary>A run of bones that hang from a joint and swing.</summary>
    public sealed class ChainInfo
    {
        public string Group = "";
        public int[] Joints = Array.Empty<int>();
        /// <summary>From the last bone to the free end.</summary>
        public Vector3 Tip;
        public float Stiff, Drag, Heavy, Radius;
        /// <summary>How far the cloth hangs below its last bone.</summary>
        public float Below;
        /// <summary>Place within a ring of chains, or -1.</summary>
        public int Loop = -1;
        /// <summary>The ring is a coat that stands open in front: its last chain does not hold on to the first.</summary>
        public bool Open;
    }

    /// <summary>Outline of the body at one height: half of its width, and its reach ahead and behind.</summary>
    public readonly struct Slice
    {
        public readonly float Y, Side, Front, Back;
        /// <summary>The furthest that anything on the back stands out: a collar, a hood or a pleat.</summary>
        public readonly float Rear;
        public Slice(float y, float side, float front, float back, float rear = 0) { Y = y; Side = side; Front = front; Back = back; Rear = Math.Min(back, rear); }
    }

    /// <summary>The body of one kind of character at rest. Written by tools/unity/characters.py as rigs.json.</summary>
    public sealed class Skeleton
    {
        public readonly string Name;
        public readonly float Height;
        public readonly Joint[] Joints;
        public readonly ChainInfo[] Chains;
        public readonly Slice[] Shape;
        /// <summary>Length of the sole behind the ankle and ahead of the ball, and half of its width.</summary>
        public readonly Vector3 Sole;
        /// <summary>Radius of the thigh, the shin, the upper arm and the forearm, with the clothes on them.</summary>
        public readonly Vector4 Limbs;
        /// <summary>Left and right thigh, left and right shin: how far their middle lies from the bone in x and z at rest, and their radius.</summary>
        public readonly Vector3[] Legs;
        /// <summary>The outermost points of the skin in the frame of the bone that carries them: how low a body lies, whichever way it fell. Only for those who lie on more than their back or belly.</summary>
        public (int Joint, Vector3 At)[] Hull = Array.Empty<(int, Vector3)>();
        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();

        private Skeleton(string name, float height, Joint[] joints, ChainInfo[] chains, Slice[] shape, Vector3 sole, Vector4 limbs, Vector3[] legs)
        {
            Name = name; Height = height; Joints = joints; Chains = chains; Shape = shape; Sole = sole; Limbs = limbs; Legs = legs;
            for (int i = 0; i < joints.Length; i++) _index[joints[i].Name] = i;
        }

        /// <summary>Height of the hips at rest. Motion clips measure in it.</summary>
        public float HipHeight => Joints[0].Position.Y;
        public int Of(string name) => _index.TryGetValue(name, out int i) ? i : throw new InvalidDataException($"The skeleton of {Name} has no joint {name}. Run tools/unity/characters.py again.");

        public static Dictionary<string, Skeleton> ReadAll(string json)
        {
            JsonValue file = JsonValue.Parse(json) ?? throw new InvalidDataException("rigs.json is not valid. Run tools/unity/characters.py again.");
            var all = new Dictionary<string, Skeleton>();
            foreach (KeyValuePair<string, JsonValue> c in file.Fields) all[c.Key] = Read(c.Key, c.Value);
            return all;
        }

        private static Skeleton Read(string name, JsonValue v)
        {
            JsonValue Need(JsonValue from, string field) => from[field] ?? throw new InvalidDataException($"rigs.json: {name} has no {field}.");
            IReadOnlyList<JsonValue> list = Need(v, "joints").Items;
            var joints = new Joint[list.Count];
            for (int i = 0; i < joints.Length; i++)
            {
                IReadOnlyList<JsonValue> j = list[i].Items;
                joints[i] = new Joint(j[0].AsText!, (int)F(j[1]), new Vector3(F(j[2]), F(j[3]), F(j[4])), Quaternion.Normalize(new Quaternion(F(j[5]), F(j[6]), F(j[7]), F(j[8]))));
            }
            IReadOnlyList<JsonValue> hang = Need(v, "chains").Items;
            var chains = new ChainInfo[hang.Count];
            for (int i = 0; i < chains.Length; i++)
            {
                JsonValue c = hang[i]; IReadOnlyList<JsonValue> ids = Need(c, "joints").Items, tip = Need(c, "tip").Items;
                var info = new ChainInfo { Group = Need(c, "group").AsText!, Joints = new int[ids.Count], Tip = new Vector3(F(tip[0]), F(tip[1]), F(tip[2])), Stiff = F(Need(c, "stiff")), Drag = F(Need(c, "drag")), Heavy = F(Need(c, "heavy")), Radius = F(Need(c, "radius")), Below = c["below"]?.AsNumber is double under ? (float)under : 0, Loop = c["loop"]?.AsNumber is double l ? (int)l : -1, Open = c["open"]?.AsBool == true };
                for (int k = 0; k < ids.Count; k++) info.Joints[k] = (int)F(ids[k]);
                chains[i] = info;
            }
            IReadOnlyList<JsonValue> outline = v["shape"]?.Items ?? Array.Empty<JsonValue>();
            var shape = new Slice[outline.Count];
            for (int i = 0; i < shape.Length; i++) { IReadOnlyList<JsonValue> s = outline[i].Items; shape[i] = new Slice(F(s[0]), F(s[1]), F(s[2]), F(s[3]), s.Count > 4 ? F(s[4]) : 0); }
            IReadOnlyList<JsonValue>? foot = v["foot"]?.Items, limbs = v["limbs"]?.Items, thick = v["legs"]?.Items; float height = F(Need(v, "height"));
            var legs = new Vector3[4]; for (int i = 0; i < 4; i++) legs[i] = thick == null ? new Vector3(0, 0, (i < 2 ? 0.055f : 0.045f) * height) : new Vector3(F(thick[i].Items[0]), F(thick[i].Items[1]), F(thick[i].Items[2]));
            IReadOnlyList<JsonValue> skin = v["hull"]?.Items ?? Array.Empty<JsonValue>(); var hull = new (int, Vector3)[skin.Count]; for (int i = 0; i < hull.Length; i++) { IReadOnlyList<JsonValue> h = skin[i].Items; hull[i] = ((int)F(h[0]), new Vector3(F(h[1]), F(h[2]), F(h[3]))); }
            return new Skeleton(name, height, joints, chains, shape, foot == null ? Vector3.Zero : new Vector3(F(foot[0]), F(foot[1]), F(foot[2])),
                limbs == null ? new Vector4(0.055f, 0.045f, 0.045f, 0.034f) * height : new Vector4(F(limbs[0]), F(limbs[1]), F(limbs[2]), F(limbs[3])), legs) { Hull = hull };
        }

        private static float F(JsonValue v) => (float)(v.AsNumber ?? throw new InvalidDataException("rigs.json holds text where a number belongs."));
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion.Tests
{
    /// <summary>Follows points of a figure through the world and remembers the worst that it sees.</summary>
    public sealed class Watch
    {
        public float Slide, Float, Sink, Jump, Depth; public string SlideAt = "", FloatAt = "", JumpAt = "", DepthAt = "";
        private readonly Dictionary<string, (Vector3 A, Vector3 B, int N)> _points = new(); private readonly Dictionary<string, float> _seen = new(); private readonly Dictionary<Feet.Foot, Vector3> _held = new();

        public static Vector3 World(Stage s, Vector3 own) => s.Now.Place + Vector3.Transform(own, Turn.Yaw(s.Figure.Facing));
        private static string When(Stage s) => $"{s.Now.Act} {s.Now.ActTime:0.00} at {s.Time:0.00}";

        /// <summary>A foot that carries weight stands still, and on the ground.</summary>
        public void Feet(Stage s)
        {
            if (s.Figure is not Humanoid h) return;
            foreach ((Feet.Foot f, string side) in new[] { (h.Feet.Left, "Left"), (h.Feet.Right, "Right") })
            {
                Vector3 toe = World(s, h.Bones.P[h.Bones.Rig.Of(side + "ToeBase")]);
                if (!f.Planted || f.Step < 1 || f.Contact < 0.97f) { _held.Remove(f); continue; }
                if (!_held.TryGetValue(f, out Vector3 at)) { _held[f] = toe; continue; }
                float d = Turn.Length(toe.X - at.X, toe.Z - at.Z); if (d > Slide) { Slide = d; SlideAt = side + " " + When(s); }
                float sole = h.Feet.Sole(f); if (Math.Abs(sole) > Float) { Float = Math.Abs(sole); FloatAt = side + " " + When(s); }
            }
        }

        /// <summary>No joint changes its speed at once. Speeds are measured against the character, in metres per second.</summary>
        public void Smooth(Stage s, float dt, params string[] joints)
        {
            Skeleton k = s.Figure.Bones.Rig; if (s.Time < 0.3f) return;
            foreach (string j in joints)
            {
                Vector3 p = Vector3.Transform(s.Figure.Bones.P[k.Of(j)], Turn.Yaw(s.Figure.Facing - s.Now.Yaw)); (Vector3 a, Vector3 b, int n) = _points.TryGetValue(j, out var q) && s.Time - _seen[j] < dt * 1.5f ? q : default;
                if (n >= 2) { float v = ((p - b) - (b - a)).Length() / dt / k.Height; if (v > Jump) { Jump = v; JumpAt = j + " " + When(s); } }
                _points[j] = (b, p, n + 1); _seen[j] = s.Time;
            }
        }

        /// <summary>How deep the weapon lies in the trunk, the head or the legs of the one who holds it, counted from a hand's breadth beyond the grip.</summary>
        public void Blade(Stage s, Grip g, string note = "")
        {
            var h = (Humanoid)s.Figure; if (!h.Weapon.Shown || h.Weapon.Loose || s.Time < 0.3f) return; Vector3 aim = Vector3.Transform(Vector3.UnitY, h.Weapon.Turn); float size = h.Stature / 1.86f;
            for (int i = 0; i < Body.LeftArm; i++) for (int end = 0; end < 2; end++)
            {
                float length = (end == 0 ? g.Tip : g.Butt) * size; if (length < 0.15f * size) continue; Vector3 d = end == 0 ? aim : -aim;
                float deep = h.Solids.Parts[i].Depth(h.Weapon.Place + d * 0.13f * size, h.Weapon.Place + d * length, 0, out _); if (deep > Depth) { Depth = deep; DepthAt = $"part {i} {(end == 0 ? "blade" : "butt")} {note} {When(s)}"; }
            }
        }
    }
}

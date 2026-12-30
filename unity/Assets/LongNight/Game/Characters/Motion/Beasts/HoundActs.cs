#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Hollow Hound: quick, low, and always from the side. Its keys use the channels of <see cref="Key"/> for
    /// another body, in metres and radians: the trunk, the pelvis, the chest, the neck, the head, the tail and the forepaws.
    /// </summary>
    internal static class HoundActs
    {
        private static readonly Dictionary<string, Blow> All = new Dictionary<string, Blow>();
        private static readonly Dictionary<string, Track> Tracks = new Dictionary<string, Track>();
        static HoundActs() { Snap("hound_snap", 1); Snap("hound_worry", -1); Snap("bite", 1); Pounce(); Howl(); Course(); Hollow(); Turn(); Reel(); Fall(); Bow(); }

        public static Track? Of(string act)
        {
            if (!All.TryGetValue(act, out Blow? b)) return null;
            // Several hounds are worked out at the same time, each on a thread of its own.
            lock (Tracks)
            {
                if (Tracks.TryGetValue(act, out Track? t)) return t;
                System.Numerics.Vector3 v = BeastTimes.Of(act); return Tracks[act] = new Track(b, v.X, v.Y, v.Z);
            }
        }
        public static IEnumerable<string> Acts => All.Keys;
        public static void Refresh() { lock (Tracks) Tracks.Clear(); }

        // Forward bends are positive, and so are turns to the right. The body is measured from where it stands at rest.
        private static Key Body(this Key k, float x, float y, float z) => k.Hips(x, y, z);
        private static Key Pelvis(this Key k, float bend, float turn = 0, float tilt = 0) => k.Hip(bend, turn, tilt);
        private static Key Neck(this Key k, float bend, float turn = 0, float tilt = 0) => k.Right(bend, turn, tilt);
        /// <summary>Tail up, tail aside, and how wide the ribs heave.</summary>
        private static Key Tail(this Key k, float up, float side = 0, float ribs = 0) => k.Left(up, side, ribs);
        /// <summary>How high both forepaws are lifted, and how far ahead they reach.</summary>
        private static Key Paws(this Key k, float left, float right, float aheadLeft = 0, float aheadRight = 0) => k.Raise(left, right).Elbows(aheadLeft, aheadRight);
        private static Blow New(string name, float ease = 0.16f, float strain = 0) => All[name] = new Blow(name) { Ease = ease, Strain = strain };

        /// <summary>Head low and one shoulder forward, drawn back like a spring, and then all neck.</summary>
        private static void Snap(string name, float s)
        {
            Blow b = New(name, 0.14f, 0.7f); b.Lands = 1.2f;
            b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0.05f, 0).Neck(0.3f, 0).Head(-0.1f, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.55f).Body(-0.10f * s, -0.22f, -0.20f).Pelvis(0.12f, 0.35f * s, 0.10f * s).Chest(0.10f, -0.45f * s, 0.14f * s).Neck(0.75f, 0.70f * s, 0.3f * s).Head(-0.55f, 0.35f * s, 0.5f * s).Tail(0.9f, 0.5f * s);
            b.At(0.86f).Still().Body(-0.12f * s, -0.26f, -0.26f).Pelvis(0.15f, 0.42f * s, 0.12f * s).Chest(0.12f, -0.55f * s, 0.16f * s).Neck(0.82f, 0.85f * s, 0.35f * s).Head(-0.62f, 0.45f * s, 0.6f * s).Paws(0, 0);
            b.At(1.2f).Body(0.04f * s, -0.02f, 0.34f).Pelvis(-0.18f, -0.1f * s).Chest(-0.10f, 0.10f * s, -0.08f * s).Neck(0.10f, -0.15f * s, -0.2f * s).Head(-0.10f, -0.1f * s, -0.5f * s).Tail(1.1f).Paws(0.18f, 0.06f, 0.20f, 0.05f);
            b.At(1.9f).Body(0.08f * s, -0.10f, 0.32f).Pelvis(-0.05f, -0.25f * s).Chest(0.05f, 0.3f * s, -0.12f * s).Neck(0.45f, -0.6f * s, -0.4f * s).Head(0.1f, -0.5f * s, -0.7f * s).Paws(0, 0);
            b.At(2.3f).Still().Body(0.05f * s, -0.12f, 0.24f).Neck(0.55f, -0.7f * s, -0.3f * s).Head(0.05f, -0.4f * s, -0.4f * s).Tail(0.5f);
            b.At(3).Body(0, -0.05f, 0).Pelvis(0).Chest(0.05f, 0).Neck(0.35f, 0).Head(-0.1f, 0).Tail(0.2f);
        }

        /// <summary>Hindquarters down until the belly touches, a long tremble, and it is in the air.</summary>
        private static void Pounce()
        {
            Blow b = New("hound_pounce", 0.18f, 1.2f); b.Lands = 1.7f;
            b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f, 0).Head(-0.1f, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.45f).Body(0, -0.36f, -0.26f).Pelvis(-0.22f).Chest(0.30f, 0).Neck(0.40f).Head(-0.45f, 0).Tail(1.1f);
            b.At(0.9f).Still().Body(0, -0.42f, -0.34f).Pelvis(-0.28f).Chest(0.36f, 0).Neck(0.45f).Head(-0.5f, 0).Tail(1.35f);
            b.At(1.15f).Body(0, 0.20f, 0.10f).Pelvis(-0.55f).Chest(-0.20f, 0).Neck(0.05f).Head(0.05f, 0).Tail(0.2f).Paws(0.42f, 0.38f, 0.42f, 0.36f);
            b.At(1.6f).Body(0, 0.24f, 0.16f).Pelvis(0.02f).Chest(-0.10f, 0).Neck(0.10f).Head(0.2f, 0).Tail(0.7f).Paws(0.30f, 0.26f, 0.48f, 0.42f);
            b.At(2.0f).Body(0, -0.16f, 0.06f).Pelvis(0.34f).Chest(0.10f, 0).Neck(0.6f).Head(0.25f, 0).Tail(1.0f).Paws(0, 0);
            b.At(2.3f).Body(0, -0.26f, -0.04f).Pelvis(0.12f, 0.25f).Chest(0.10f, -0.2f).Neck(0.65f, 0.5f).Head(0, 0.4f, 0.4f).Tail(0.5f, 0.5f);
            b.At(2.6f).Still().Body(0, -0.18f, 0).Pelvis(0.05f, 0.1f).Neck(0.6f, -0.4f).Head(-0.1f, -0.3f, -0.2f); b.At(3).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f).Head(-0.1f, 0).Tail(0.2f);
        }

        /// <summary>Sinks, breathes in with all of its ribs, and turns its throat to the sky.</summary>
        private static void Howl()
        {
            Blow b = New("hound_howl", 0.25f, 0.8f); b.Lands = 1.1f;
            b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f).Head(-0.1f, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.3f).Still().Body(0, -0.24f, -0.06f).Pelvis(0.12f).Chest(0.18f, 0).Neck(0.95f).Head(0.35f, 0).Tail(-0.1f, 0, 0.4f);
            b.At(0.85f).Still().Body(0, -0.10f, -0.20f).Pelvis(-0.42f).Chest(-0.22f, 0).Neck(-0.70f).Head(-0.75f, 0).Tail(0.9f, 0, 1);
            b.At(1.1f).Body(0, -0.04f, -0.10f).Pelvis(-0.36f).Chest(-0.24f, 0).Neck(-0.85f).Head(-0.85f, 0, 0.15f).Tail(1.2f, 0, 0.2f);
            b.At(2.1f).Still().Body(0, -0.06f, -0.10f).Pelvis(-0.32f).Neck(-0.75f, 0.1f).Head(-0.8f, 0.1f, -0.15f); b.At(3).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.35f).Head(-0.1f, 0).Tail(0.2f);
        }

        /// <summary>Side on and flat to the ground, one paw raking, and then it runs straight through them.</summary>
        private static void Course()
        {
            Blow b = New("hound_course", 0.18f, 0.6f); b.Lands = 1.5f;
            b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f).Head(-0.1f, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.35f).Body(0.05f, -0.20f, -0.14f).Pelvis(0.05f, -0.55f).Chest(0.12f, 0.5f).Neck(0.70f, 0.4f).Head(-0.35f, 0.1f).Tail(1.3f).Paws(0.22f, 0, 0.18f);
            b.At(0.55f).Paws(0, 0, -0.14f).Body(0.05f, -0.26f, -0.18f); b.At(0.72f).Paws(0.20f, 0, 0.18f); b.At(0.9f).Still().Body(0.05f, -0.32f, -0.28f).Pelvis(-0.10f, -0.35f).Chest(0.25f, 0.35f).Neck(0.60f, 0.25f).Head(-0.45f, 0).Tail(1.45f).Paws(0, 0, -0.10f);
            b.At(1.1f).Body(0, -0.02f, 0.05f).Pelvis(-0.1f).Chest(0, 0).Neck(0.55f).Head(-0.35f, 0).Tail(0.3f).Paws(0, 0); b.At(1.9f).Body(0, -0.02f, 0.05f).Neck(0.35f).Head(-0.1f, 0);
            b.At(2.4f).Still().Body(0, -0.20f, -0.12f).Pelvis(-0.2f).Chest(0.15f, 0).Neck(0.35f).Head(-0.2f, 0).Tail(1.0f); b.At(3).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f).Head(-0.1f, 0).Tail(0.2f);
        }

        /// <summary>It stands up on its hind legs, the ribs open, and there is nothing in them.</summary>
        private static void Hollow()
        {
            Blow b = New("hound_hollow", 0.25f, 1.6f); b.Lands = 1.05f;
            b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.3f).Head(-0.1f, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.25f).Still().Body(0, -0.24f, 0).Pelvis(0.15f).Chest(0.2f, 0).Neck(0.9f).Head(0.4f, 0).Tail(-0.1f, 0, 0.5f);
            b.At(0.85f).Still().Body(0, -0.02f, -0.24f).Pelvis(-0.95f).Chest(-0.25f, 0).Neck(0.55f).Head(0.55f, 0, 0.3f).Tail(0.8f, 0, 1.6f).Paws(0.86f, 0.80f, 0.16f, 0.12f);
            b.At(1.05f).Body(0, 0.0f, -0.22f).Pelvis(-1.0f).Chest(-0.32f, 0).Neck(-0.25f).Head(-0.3f, 0, -0.3f).Tail(1.2f, 0, 1.8f).Paws(0.95f, 0.98f, 0.26f, 0.28f);
            b.At(1.9f).Still().Body(0, -0.02f, -0.22f).Pelvis(-0.92f).Neck(-0.15f, 0.2f).Head(-0.2f, 0.2f, 0.3f).Paws(0.86f, 0.9f, 0.2f, 0.2f);
            b.At(2.35f).Body(0, -0.24f, 0.02f).Pelvis(0.15f).Chest(0.15f, 0).Neck(0.8f).Head(0.2f, 0).Tail(0.3f, 0, 0.3f).Paws(0, 0); b.At(3).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0.35f).Head(-0.1f, 0).Tail(0.2f, 0, 0);
        }

        private static void Turn()
        {
            Blow b = New("turn", 0.2f, 1.8f); b.At(0).Body(0, -0.1f, -0.05f).Pelvis(0).Chest(0, 0).Neck(0.4f).Head(0, 0).Tail(0.3f).Paws(0, 0);
            b.At(0.3f).Body(0, -0.30f, -0.15f).Pelvis(0.1f, 0.3f).Chest(0.2f, -0.4f, 0.2f).Neck(0.9f, 0.6f).Head(0.4f, 0.5f, 0.5f).Tail(0, 0.5f, 1); b.At(0.55f).Pelvis(0.1f, -0.3f).Chest(0.2f, 0.4f, -0.2f).Neck(0.9f, -0.6f).Head(0.4f, -0.5f, -0.5f).Tail(0, -0.5f, 1); b.At(0.8f).Pelvis(0.1f, 0.2f).Chest(0.2f, -0.3f, 0.15f).Neck(0.8f, 0.4f).Head(0.2f, 0.3f, 0.4f);
            b.At(1.6f).Body(0, 0.02f, -0.12f).Pelvis(-0.34f).Chest(-0.2f, 0).Neck(-0.35f).Head(-0.4f, 0).Tail(1.3f, 0, 1.4f); b.At(2.3f).Still().Pelvis(-0.30f).Neck(-0.25f, 0.2f).Head(-0.35f, 0.1f, 0.2f); b.At(3).Body(0, -0.08f, 0).Pelvis(0).Chest(0, 0).Neck(0.35f).Head(-0.1f, 0).Tail(0.3f, 0, 0.3f);
        }

        private static void Reel()
        {
            Blow b = New("reel", 0.1f); b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0, 0).Head(0, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.4f).Body(0.12f, -0.10f, -0.28f).Pelvis(-0.30f, 0.3f, 0.2f).Chest(-0.2f, 0.5f, 0.25f).Neck(-0.4f, 0.9f, 0.4f).Head(-0.3f, 0.6f, 0.5f).Tail(-0.2f, -0.6f).Paws(0.30f, 0.10f, 0.05f, -0.05f); b.At(0.9f).Body(0.08f, -0.34f, -0.18f).Pelvis(0.05f, 0.15f, 0.15f).Chest(0.2f, 0.2f, 0.2f).Neck(0.9f, 0.3f).Head(0.3f, 0.2f, 0.3f).Paws(0, 0);
            b.At(1.3f).Neck(0.85f, -0.5f, -0.2f).Head(0.2f, -0.5f, -0.4f); b.At(1.7f).Neck(0.85f, 0.45f, 0.2f).Head(0.2f, 0.5f, 0.4f); b.At(2.2f).Still().Body(0.03f, -0.30f, -0.10f).Neck(0.8f, 0).Head(0.1f, 0); b.At(3).Body(0, -0.06f, 0).Pelvis(0).Chest(0, 0).Neck(0.35f).Head(-0.1f, 0).Tail(0.2f);
        }

        private static void Bow() { Blow b = New("bow", 0.4f); b.At(0).Body(0, -0.05f, 0).Neck(0.3f).Head(0, 0).Tail(0).Paws(0, 0); b.At(1).Still().Body(0, -0.40f, 0).Pelvis(0.05f).Chest(0.1f, 0).Neck(1.0f).Head(0.2f, 0); b.At(3).Still().Body(0, -0.41f, 0); }

        /// <summary>Its legs give way in front first, and it comes to lie on its side.</summary>
        private static void Fall()
        {
            Blow b = New("dead", 0.12f); b.At(0).Body(0, -0.05f, 0).Pelvis(0).Chest(0, 0).Neck(0, 0).Head(0, 0).Tail(0.2f).Paws(0, 0);
            b.At(0.45f).Body(0, 0.02f, -0.14f).Pelvis(-0.35f).Chest(-0.2f, 0).Neck(-0.6f, 0.3f).Head(-0.7f, 0.2f).Tail(0.6f); b.At(1.0f).Body(0.05f, -0.45f, 0).Pelvis(0.25f, 0, 0.2f).Chest(0.2f, 0, 0.2f).Neck(0.8f, 0.2f).Head(0.4f, 0, 0.3f).Tail(0);
            b.At(2.0f).Body(0.20f, -0.76f, 0.02f).Pelvis(0.03f, 0.1f, 1.25f).Chest(0.05f, 0.1f, 0.15f).Neck(0.35f, 0.1f, 0.1f).Head(0.2f, 0.1f, 0.2f).Tail(-0.3f, 0.4f); b.At(2.4f).Still().Body(0.22f, -0.79f, 0.02f).Pelvis(0.02f, 0.1f, 1.38f).Neck(0.45f, 0.1f, 0.1f);
        }
    }
}

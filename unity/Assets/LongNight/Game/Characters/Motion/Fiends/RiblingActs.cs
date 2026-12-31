#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Ribling moves on the body of a hound, and like none: it does not breathe, it does not sway, and it stops in the
    /// middle of a stride. Written with the channels of <see cref="HoundActs"/>.
    /// </summary>
    internal static class RiblingActs
    {
        private static readonly Dictionary<string, Blow> All = new Dictionary<string, Blow>();
        private static readonly Dictionary<string, Track> Tracks = new Dictionary<string, Track>();
        /// <summary>So many deaths there are.</summary>
        public const int Deaths = 4;

        static RiblingActs() { Nip("ribling_nip", 1); Nip("ribling_worry", -1); Spring(); Tilt(); Press(); Spent(); Reel(); Stumble(); Thrown(); Tumble(); Fold(); Crawl(); Burst(); Burn(); Rolls(); Shudders(); Rises(); }

        public static Track? Of(string act)
        {
            if (!All.TryGetValue(act, out Blow? b)) return null;
            lock (Tracks)
            {
                if (Tracks.TryGetValue(act, out Track? t)) return t;
                System.Numerics.Vector3 v = BeastTimes.Of("ribling", act); return Tracks[act] = new Track(b, v.X, v.Y, v.Z);
            }
        }
        public static IEnumerable<string> Acts => All.Keys;
        public static void Refresh() { lock (Tracks) Tracks.Clear(); }

        /// <summary>It stands as if it had been put there. Nothing of it moves.</summary>
        public static bool IsStill(string act) => act == "still" || act == "stare" || act == "tilt" || act == "in";
        /// <summary>How low it goes: flat when it creeps, and higher when it runs.</summary>
        public static float Low(string act) => act == "creep" ? 0.95f : act == "stare" ? 0.8f : act == "still" || act == "in" ? 0.6f : act == "dart" ? 0.45f : act == "run" ? 0.15f : 0;
        /// <summary>How far its legs have let go of the ground, from 0 to 1.</summary>
        public static float Limp(string act, float time)
        {
            if (act == "thrown") return Turn.Smooth(0, 0.07f, time) * Turn.Smooth(1.0f, 0.62f, time);
            if (act == "thrown_down") return Turn.Smooth(1.0f, 0.62f, time);
            if (act == "dead_down_1" || act == "dead_down_2") return 1;
            if (act == "dead_2") return Turn.Smooth(0, 0.14f, time);
            if (act == "dead_3") return Turn.Smooth(1.5f, 2.3f, time);
            if (act == "burn") return Turn.Smooth(0.98f, 1.25f, time);
            return act.StartsWith("dead", System.StringComparison.Ordinal) ? Turn.Smooth(0.05f, 0.4f, time) : 0;
        }

        /// <summary>The same act for one that lies on its flank already, as it lies in the middle of <see cref="Thrown"/>. What is not named here begins from there by itself.</summary>
        public static string FromTheGround(string act) => act switch { "thrown" => "thrown_down", "dead_1" or "dead_3" => "dead_down_1", "dead_2" or "dead_4" => "dead_down_2", _ => act };
        /// <summary>How its legs lie when it is dead: spread out from under the belly, or drawn in above a back that lies on the ground. Each from 0 to 1.</summary>
        public static void Lies(string act, float time, out float splay, out float curl)
        {
            splay = act == "dead_3" ? Turn.Smooth(1.3f, 2.2f, time) : act == "dead_down_2" ? Turn.Smooth(0.35f, 1.1f, time) : 0; curl = act == "dead_2" ? Turn.Smooth(0.25f, 0.9f, time) : 0;
        }

        private static Key Body(this Key k, float x, float y, float z) => k.Hips(x, y, z);
        private static Key Pelvis(this Key k, float bend, float turn = 0, float tilt = 0) => k.Hip(bend, turn, tilt);
        private static Key Neck(this Key k, float bend, float turn = 0, float tilt = 0) => k.Right(bend, turn, tilt);
        private static Key Tail(this Key k, float up, float side = 0, float ribs = 0) => k.Left(up, side, ribs);
        private static Key Paws(this Key k, float left, float right, float aheadLeft = 0, float aheadRight = 0) => k.Raise(left, right).Elbows(aheadLeft, aheadRight);
        private static Blow New(string name, float ease = 0.1f, float strain = 0) => All[name] = new Blow(name) { Ease = ease, Strain = strain };
        private static Key Rest(this Key k) => k.Body(0, -0.12f, 0).Pelvis(0).Chest(0.05f, 0).Neck(0.35f).Head(-0.15f, 0).Tail(0.2f).Paws(0, 0);

        /// <summary>Head and ribs hang. So every blow ends, and so it is spent, and in between it does not stand up again.</summary>
        private static Key Worn(this Key k) => k.Body(0, -0.26f, -0.06f).Pelvis(0.10f, 0, 0.06f).Chest(0.26f, 0).Neck(0.85f, 0.10f).Head(0.30f, 0, 0.12f).Tail(-0.3f, 0.2f, 0.1f).Paws(0, 0);

        /// <summary>The head goes back until it nearly lies on the ribs. It is there for a long time, and then it is not.</summary>
        private static void Nip(string name, float s)
        {
            Blow b = New(name, 0.1f, 1.1f); b.Lands = 1.2f;
            b.At(0).Rest();
            b.At(0.3f).Still().Body(-0.10f * s, -0.30f, -0.26f).Pelvis(0.05f, 0.4f * s, 0.12f * s).Chest(-0.12f, -0.5f * s, 0.2f * s).Neck(-0.55f, 0.75f * s, 0.4f * s).Head(-0.85f, 0.4f * s, 0.7f * s).Tail(1.2f, 0.4f * s, 0.6f);
            b.At(0.84f).Still().Body(-0.11f * s, -0.33f, -0.30f).Neck(-0.62f, 0.85f * s, 0.45f * s).Head(-0.95f, 0.45f * s, 0.8f * s);
            b.At(1.2f).Body(0.04f * s, -0.06f, 0.42f).Pelvis(-0.2f, -0.1f * s).Chest(0.05f, 0.1f * s).Neck(0.35f, -0.1f * s, -0.2f * s).Head(-0.05f, -0.1f * s, -0.6f * s).Tail(1.3f).Paws(0.16f, 0.05f, 0.24f, 0.05f);
            // It shakes what it has caught.
            b.At(1.6f).Neck(0.4f, 0.55f * s, 0.3f * s).Head(0, 0.4f * s, 0.6f * s).Paws(0, 0); b.At(1.95f).Neck(0.4f, -0.55f * s, -0.3f * s).Head(0, -0.4f * s, -0.6f * s); b.At(2.2f).Still().Body(0, -0.16f, 0.2f).Neck(0.55f, 0.2f * s).Head(0, 0.1f * s);
            b.At(3).Worn();
        }

        private static void Spring()
        {
            Blow b = New("ribling_spring", 0.12f, 1.4f); b.Lands = 1.7f;
            b.At(0).Rest();
            b.At(0.35f).Still().Body(0, -0.44f, -0.30f).Pelvis(-0.2f).Chest(0.34f, 0).Neck(0.35f).Head(-0.6f, 0, 0.3f).Tail(1.4f, 0, 0.6f); b.At(0.88f).Still().Body(0, -0.48f, -0.40f).Pelvis(-0.28f).Chest(0.4f, 0).Head(-0.65f, 0, -0.3f);
            b.At(1.12f).Body(0, 0.26f, 0.10f).Pelvis(-0.6f).Chest(-0.25f, 0).Neck(0).Head(0.05f, 0).Tail(0.2f).Paws(0.5f, 0.45f, 0.45f, 0.38f); b.At(1.6f).Body(0, 0.28f, 0.16f).Pelvis(0.05f).Neck(0.1f).Head(0.25f, 0).Paws(0.34f, 0.3f, 0.5f, 0.45f);
            b.At(2.0f).Body(0, -0.22f, 0.06f).Pelvis(0.34f).Chest(0.1f, 0).Neck(0.6f).Head(0.2f, 0).Tail(1).Paws(0, 0); b.At(2.35f).Still().Body(0, -0.3f, -0.04f).Pelvis(0.1f, 0.2f).Neck(0.6f, 0.4f).Head(0, 0.3f, 0.3f); b.At(3).Worn();
        }

        /// <summary>All of them at once, to the same side, as at a word that nobody else has heard.</summary>
        private static void Tilt() { Blow b = New("tilt", 0.12f); b.At(0).Rest(); b.At(0.4f).Still().Body(0, -0.12f, 0).Neck(0.1f, 0, 0.35f).Head(-0.2f, 0, 0.75f); b.At(3).Still(); }

        /// <summary>The skull against somebody's hip, and all four feet behind it.</summary>
        private static void Press()
        {
            Blow b = New("press", 0.16f, 0.6f); b.At(0).Rest(); b.At(0.6f).Body(0.02f, -0.16f, -0.12f).Pelvis(-0.14f, 0.1f).Chest(0.18f, -0.1f).Neck(0.35f, 0.15f, 0.2f).Head(0.45f, 0.1f, 0.35f).Tail(0.9f, 0.3f, 0.4f); b.At(1.6f).Body(-0.02f, -0.18f, -0.09f).Neck(0.4f, -0.15f, -0.2f).Head(0.45f, -0.1f, -0.35f); b.At(3).Still().Body(0.01f, -0.17f, -0.11f).Neck(0.38f, 0.1f, 0.1f).Head(0.45f, 0, 0.1f);
        }

        /// <summary>It has struck. Its head hangs between its forelegs, and its ribs go in and out, the only breath that it ever draws.</summary>
        private static void Spent()
        {
            Blow b = New("spent", 0.22f); b.At(0).Worn();
            b.At(0.5f).Body(0, -0.20f, -0.05f).Chest(0.16f, 0).Neck(0.76f, 0.05f).Head(0.24f, 0, 0.08f).Tail(-0.2f, 0.2f, 0.6f); b.Again(1, 0);
        }

        private static void Reel()
        {
            Blow b = New("reel", 0.14f); b.At(0).Rest(); b.At(0.9f).Body(0.14f, -0.14f, -0.26f).Pelvis(-0.2f, 0.3f, 0.3f).Chest(-0.1f, 0.35f, 0.35f).Neck(-0.3f, 0.7f, 0.5f).Head(-0.2f, 0.7f, 0.7f).Tail(-0.2f, -0.6f).Paws(0.26f, 0.05f, 0, -0.05f);
            b.At(2.0f).Body(0.08f, -0.36f, -0.16f).Pelvis(0.05f, 0.1f, 0.15f).Chest(0.2f, 0.2f, 0.2f).Neck(0.8f, 0.2f).Head(0.2f, 0.2f, 0.3f).Paws(0, 0); b.At(3).Rest();
        }

        private static void Stumble() { Blow b = New("stumble", 0.14f); b.At(0).Rest(); b.At(0.8f).Body(0.18f, -0.28f, 0).Pelvis(0.1f, 0, 0.45f).Chest(0.1f, 0.2f, 0.5f).Neck(0.2f, -0.3f, -0.4f).Head(0, 0, -0.5f).Tail(0.4f, 0.8f).Paws(0.2f, 0); b.At(1.5f).Body(0.06f, -0.3f, 0).Pelvis(0, 0, 0.1f).Chest(0.1f, 0).Paws(0, 0); b.At(3).Rest(); }

        /// <summary>Off its feet, over its back, a moment on its side, and up again with its head where its tail was.</summary>
        private static void Thrown()
        {
            Blow b = New("thrown", 0.08f); b.At(0).Rest(); b.At(0.45f).Body(0.05f, 0.02f, -0.1f).Pelvis(-0.3f, 0.3f, 1.2f).Chest(-0.2f, 0.2f, 0.4f).Neck(-0.4f, 0.4f, 0.3f).Head(-0.5f, 0.2f, 0.4f).Tail(1, 0.6f); b.At(0.7f).Body(0.10f, -0.45f, -0.05f).Pelvis(0.1f, 0.5f, 2.6f).Chest(0.25f, 0.1f, 0.3f).Neck(0.6f, 0.2f).Head(0.4f, 0, 0.3f);
            b.At(1.0f).Body(0.12f, -0.72f, 0).Pelvis(0.05f, 0.7f, 4.9f).Chest(0.1f, 0, 0.1f).Neck(0.2f).Head(0.1f, 0.2f); b.At(1.8f).Still().Body(0.12f, -0.74f, 0).Pelvis(0.05f, 0.7f, 5.0f); b.At(2.4f).Body(0.02f, -0.34f, 0.05f).Pelvis(0.15f, 0.3f, 6.1f).Chest(0.2f, 0).Neck(0.8f, -0.4f).Head(0.1f, -0.3f, -0.4f); b.At(3).Body(0, -0.12f, 0).Pelvis(0, 0, 6.2832f).Chest(0.05f, 0).Neck(0.35f).Head(-0.15f, 0).Tail(0.2f);
        }

        /// <summary>Cut down in its run: the forelegs go, and the rest of it comes over them.</summary>
        private static void Tumble()
        {
            Blow b = New("dead_1", 0.08f); b.At(0).Rest(); b.At(0.55f).Body(0, -0.4f, 0.2f).Pelvis(0.7f, 0.1f, 0.2f).Chest(0.3f, 0, 0.2f).Neck(0.9f, 0.3f).Head(0.6f, 0.2f, 0.3f).Tail(1.2f); b.At(1.0f).Body(0.1f, -0.5f, 0.34f).Pelvis(0.5f, 0.3f, 1.1f).Chest(0.2f, 0.1f, 0.4f).Neck(0.6f, 0.5f).Head(0.3f, 0.3f);
            b.At(2).Body(0.18f, -0.76f, 0.36f).Pelvis(0.04f, 0.4f, 1.45f).Chest(0.05f, 0.1f, 0.12f).Neck(0.3f, 0.2f).Head(0.2f, 0.2f, 0.1f).Tail(-0.2f, 0.4f); b.At(2.4f).Still();
        }

        /// <summary>Thrown back and over, and it stays on its back with its legs drawn in, as a beetle does.</summary>
        private static void Fold()
        {
            Blow b = New("dead_2", 0.08f); b.At(0).Rest(); b.At(0.45f).Body(0, 0.10f, -0.3f).Pelvis(-0.8f, 0.2f, 0.5f).Chest(-0.4f, 0.2f, 0.2f).Neck(-0.8f, 0.4f).Head(-0.8f, 0.2f).Tail(1.3f, 0.3f, 1.4f); b.At(1).Body(-0.1f, -0.5f, -0.4f).Pelvis(-0.3f, 0.2f, 1.9f).Chest(0.5f, 0, 0.2f).Neck(0.9f).Head(0.6f, 0, 0.3f);
            b.At(2).Body(0, -0.77f, -0.42f).Pelvis(0.05f, 0.15f, 2.95f).Chest(0.15f, 0.2f, 0.15f).Neck(-0.35f, 0.5f).Head(-0.5f, 0.4f, 0.4f).Tail(0.1f, 0.6f, 0); b.At(2.4f).Still();
        }

        /// <summary>It goes a little way on its forelegs, towards the others, and then no further. It lies on its belly.</summary>
        private static void Crawl()
        {
            Blow b = New("dead_3", 0.08f); b.At(0).Rest(); b.At(0.25f).Body(0, -0.60f, 0).Pelvis(-0.5f, 0, 0.2f).Chest(0.2f, 0).Neck(0.2f).Head(-0.3f, 0).Paws(0, 0.1f, 0, 0.2f); b.At(0.5f).Body(0, -0.64f, 0.1f).Neck(0.4f, 0.3f).Head(-0.2f, 0.2f, 0.2f).Paws(0.12f, 0, 0.25f, 0); b.At(0.75f).Body(0.02f, -0.63f, 0.2f).Neck(0.3f, -0.2f).Head(-0.3f, -0.2f, -0.2f).Paws(0, 0.12f, 0, 0.25f); b.At(1.0f).Still().Body(0.02f, -0.66f, 0.26f).Neck(-0.1f).Head(-0.6f, 0, 0.3f).Paws(0, 0);
            b.At(2).Body(0.04f, -0.76f, 0.40f).Pelvis(0, 0.35f, 0.10f).Chest(0.05f, -0.45f, -0.08f).Neck(0.25f, -0.4f).Head(0.05f, -0.3f, 0.35f).Tail(-0.2f, 0.3f); b.At(2.4f).Still();
        }

        /// <summary>Everything in it lets go at once, and it drops where it stands, towards the blow, with the head thrown back over the spine.</summary>
        private static void Burst()
        {
            Blow b = New("dead_4", 0.05f, 2); b.At(0).Rest(); b.At(0.4f).Still().Body(0, 0.02f, -0.06f).Pelvis(-0.45f).Chest(-0.45f, 0).Neck(-0.7f, 0, 0.3f).Head(-0.8f, 0, 0.6f).Tail(1.4f, 0, 2.4f); b.At(0.9f).Chest(-0.5f, 0.2f).Neck(-0.8f, 0.3f).Tail(1.5f, 0.3f, 2.8f);
            b.At(1.5f).Body(0, -0.66f, -0.1f).Pelvis(-0.1f, -0.2f, -0.9f).Chest(-0.45f, -0.2f, -0.2f).Neck(-0.6f, -0.2f).Head(-0.5f, 0, 0.2f).Tail(1.0f, 0.2f, 1); b.At(2).Body(-0.16f, -0.77f, -0.16f).Pelvis(-0.05f, -0.5f, -1.5f).Chest(-0.6f, -0.25f, -0.1f).Neck(-0.75f, -0.1f).Head(-0.7f, 0, 0).Tail(1.1f, 0.2f, 0); b.At(2.4f).Still();
        }

        private static Key Lying(this Key k) => k.Body(0.12f, -0.74f, 0).Pelvis(0.05f, 0.7f, -1.2832f).Chest(0.1f, 0, 0.1f).Neck(0.2f).Head(0.1f, 0.2f).Tail(0.2f).Paws(0, 0);

        /// <summary>Struck while it lies: once more over its back, and up again.</summary>
        private static void Rolls()
        {
            Blow b = New("thrown_down", 0.25f); b.At(0).Lying(); b.At(0.6f).Body(0.05f, -0.52f, -0.05f).Pelvis(0.1f, 0.6f, -3.6f).Chest(0.3f, 0.1f, 0.2f).Neck(0.6f, 0.2f).Head(0.4f, 0, 0.3f); b.At(1.2f).Body(0.12f, -0.74f, 0).Pelvis(0.05f, 0.7f, -7.4f).Chest(0.1f, 0, 0.1f).Neck(0.2f).Head(0.1f, 0.2f); b.At(1.8f).Still().Body(0.12f, -0.74f, 0).Pelvis(0.05f, 0.7f, -7.56f);
            b.At(2.4f).Body(0.02f, -0.34f, 0.05f).Pelvis(0.15f, 0.3f, -6.47f).Chest(0.2f, 0).Neck(0.8f, -0.4f).Head(0.1f, -0.3f, -0.4f); b.At(3).Body(0, -0.12f, 0).Pelvis(0, 0, -6.2832f).Chest(0.05f, 0).Neck(0.35f).Head(-0.15f, 0).Tail(0.2f);
        }

        /// <summary>Slain while it lies on its side: it stretches from the snout to the tail, and draws itself together.</summary>
        private static void Shudders()
        {
            Blow b = New("dead_down_1", 0.25f); b.At(0).Lying(); b.At(0.6f).Body(0.10f, -0.70f, 0).Pelvis(-0.3f, 0.7f, -1.2f).Chest(-0.5f, 0, 0.1f).Neck(-0.7f, 0.1f).Head(-0.6f, 0.1f).Tail(1.1f, 0.2f); b.At(1.0f).Chest(-0.55f, 0, 0.15f).Neck(-0.75f, -0.1f).Head(-0.6f, 0, 0.2f);
            b.At(2).Body(0.12f, -0.76f, 0).Pelvis(0.25f, 0.8f, -1.45f).Chest(0.5f, 0.1f, 0).Neck(0.8f, 0.1f).Head(0.7f, 0, 0.2f).Tail(-0.2f, 0.5f); b.At(2.4f).Still();
        }

        /// <summary>Slain while it lies on its side: it gets as far as its belly, and there its strength ends.</summary>
        private static void Rises()
        {
            Blow b = New("dead_down_2", 0.25f); b.At(0).Lying(); b.At(0.7f).Body(0.04f, -0.60f, 0.05f).Pelvis(0, 0.5f, -0.45f).Chest(-0.2f, -0.1f, -0.1f).Neck(-0.3f, 0.4f).Head(-0.5f, 0.3f, 0.2f).Tail(0.8f, -0.3f); b.At(1.0f).Still().Pelvis(0, 0.4f, -0.25f).Neck(-0.4f, 0.2f);
            b.At(2).Body(0.02f, -0.76f, 0.1f).Pelvis(0, 0.3f, -0.12f).Chest(0.05f, -0.3f, 0).Neck(0.3f, 0.5f).Head(0.1f, 0.4f, -0.4f).Tail(-0.2f, 0.4f); b.At(2.4f).Still();
        }

        /// <summary>The sun: up on its hind legs with an open mouth, and the light comes through the ribs.</summary>
        private static void Burn()
        {
            Blow b = New("burn", 0.1f, 3); b.At(0).Rest(); b.At(0.35f).Body(0, -0.05f, -0.2f).Pelvis(-0.9f).Chest(-0.3f, 0).Neck(-0.6f).Head(-0.6f, 0, 0.3f).Tail(1, 0, 1.8f).Paws(0.8f, 0.7f, 0.2f, 0.1f); b.At(0.9f).Pelvis(-1.0f, 0.2f).Neck(-0.7f, 0.4f).Head(-0.7f, 0.3f, -0.4f).Paws(0.9f, 0.6f, 0.1f, 0.3f); b.At(1.5f).Pelvis(-0.95f, -0.2f).Neck(-0.7f, -0.4f).Paws(0.6f, 0.9f, 0.3f, 0.1f); b.At(2.3f).Body(0.1f, -0.6f, 0).Pelvis(0.05f, 0.1f, 1.3f).Chest(0.2f, 0).Neck(0.7f).Head(0.5f, 0).Paws(0, 0); b.At(3).Body(0.14f, -0.76f, 0).Pelvis(0.03f, 0.1f, 1.45f).Chest(0.3f, 0).Neck(0.6f).Head(0.5f, 0).Tail(-0.1f);
        }
    }
}

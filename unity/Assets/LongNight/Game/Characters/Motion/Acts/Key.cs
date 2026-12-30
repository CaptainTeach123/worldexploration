#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// One key pose of the whole body. Lengths are shares of the height of the body, in the space of the
    /// character: x to the right, y up from the ground, z ahead. Angles are in radians: bend forward, turn to the
    /// right, tilt to the left. What a key does not name stays as in the key before.
    /// </summary>
    public sealed class Key
    {
        internal const int HipsAt = 0, HipTurn = 3, ChestTurn = 6, HeadTurn = 9, RightAt = 12, AimAt = 15, LeftAt = 18, LeftHold = 21, GripAt = 22, ElbowAt = 23, RaiseAt = 25, Channels = 27;
        internal readonly float[] V = new float[Channels];
        internal float Time;
        internal bool IsStill;

        internal Key(Key? before, float time) { Time = time; before?.V.CopyTo(V, 0); }
        private Key Set(int at, float x, float y, float z) { V[at] = x; V[at + 1] = y; V[at + 2] = z; return this; }

        /// <summary>The body comes to rest here for an instant, as at the top of a swing.</summary>
        public Key Still() { IsStill = true; return this; }
        /// <summary>Hips away from their place at rest.</summary>
        public Key Hips(float x, float y, float z) => Set(HipsAt, x, y, z);
        public Key Hip(float bend, float turn, float tilt = 0) => Set(HipTurn, bend, turn, tilt);
        /// <summary>Chest against the character, not against the hips.</summary>
        public Key Chest(float bend, float turn, float tilt = 0) => Set(ChestTurn, bend, turn, tilt);
        /// <summary>Head against the character.</summary>
        public Key Head(float bend, float turn, float tilt = 0) => Set(HeadTurn, bend, turn, tilt);
        public Key Right(float x, float y, float z) => Set(RightAt, x, y, z);
        /// <summary>From the grip of the weapon to its point.</summary>
        public Key Aim(float x, float y, float z) { Vector3 v = Vector3.Normalize(new Vector3(x, y, z)); return Set(AimAt, v.X, v.Y, v.Z); }
        /// <summary>The left hand goes to a place of its own.</summary>
        public Key Left(float x, float y, float z) { V[LeftHold] = 0; return Set(LeftAt, x, y, z); }
        /// <summary>The left hand holds the weapon, so many metres from the right one towards the point.</summary>
        public Key Both(float along) { V[LeftHold] = 1; V[GripAt] = along; return this; }
        /// <summary>How far the elbows are lifted and spread, from 0 at rest to 1 as with wings.</summary>
        public Key Elbows(float right, float left) { V[ElbowAt] = right; V[ElbowAt + 1] = left; return this; }
        /// <summary>Lifts a foot off the ground, as before a stamp.</summary>
        public Key Raise(float left, float right) { V[RaiseAt] = left; V[RaiseAt + 1] = right; return this; }
        /// <summary>The same pose seen in a mirror. Only for bodies without a weapon.</summary>
        public Key Mirror()
        {
            for (int i = 0; i < 3; i++) (V[RightAt + i], V[LeftAt + i]) = (V[LeftAt + i], V[RightAt + i]);
            (V[ElbowAt], V[ElbowAt + 1]) = (V[ElbowAt + 1], V[ElbowAt]); (V[RaiseAt], V[RaiseAt + 1]) = (V[RaiseAt + 1], V[RaiseAt]);
            V[RightAt] = -V[RightAt]; V[LeftAt] = -V[LeftAt]; V[HipsAt] = -V[HipsAt]; foreach (int t in new[] { HipTurn, ChestTurn, HeadTurn }) { V[t + 1] = -V[t + 1]; V[t + 2] = -V[t + 2]; }
            return this;
        }
    }

    /// <summary>From this moment a foot belongs somewhere else.</summary>
    public readonly struct Footwork
    {
        public readonly float Time; public readonly bool Left; public readonly Vector2 To; public readonly float Turn;
        /// <summary>The foot stays where it stands, however far the body goes.</summary>
        public readonly bool Stays;
        public Footwork(float time, bool left) { Time = time; Left = left; To = default; Turn = 0; Stays = true; }
        public Footwork(float time, bool left, Vector2 to, float turn) { Time = time; Left = left; To = to; Turn = turn; Stays = false; }
    }

    /// <summary>
    /// A movement as key poses. Key times are counted in parts of the blow and not in seconds: 0 to 1 is the
    /// warning, 1 to 2 the time in which the server counts a hit, and 2 to 3 the recovery. So a blow lands on time
    /// whatever its numbers are.
    /// </summary>
    public sealed class Blow
    {
        public readonly string Name;
        internal readonly List<Key> Keys = new List<Key>();
        internal readonly List<Footwork> Steps = new List<Footwork>();
        /// <summary>The moment at which the weapon meets its target.</summary>
        public float Lands = 1.35f;
        /// <summary>Seconds in which the body gives itself over to this movement.</summary>
        public float Ease = 0.12f;
        /// <summary>How much the body trembles while it holds its strength back.</summary>
        public float Strain;
        public Blow(string name) { Name = name; }

        public Key At(float time) { var k = new Key(Keys.Count > 0 ? Keys[Keys.Count - 1] : null, time); Keys.Add(k); return k; }
        /// <summary>Goes back to an earlier key.</summary>
        public Key Again(float time, int key) { var k = new Key(Keys[key], time); Keys.Add(k); return k; }
        public Blow Foot(float time, bool left, float x, float z, float turn = 0) { Steps.Add(new Footwork(time, left, new Vector2(x, z), turn)); return this; }
        /// <summary>From now on the foot holds its place in the world, until it is sent somewhere again.</summary>
        public Blow Stay(float time, bool left) { Steps.Add(new Footwork(time, left)); return this; }
        /// <summary>Between these moments the legs run under the blow, as in a fleche.</summary>
        public float RunsFrom = 9, RunsTo = 9;
        /// <summary>Until when the last pose is held.</summary>
        public float Lasts = 2.72f;
        /// <summary>
        /// Share of the way into the last pose by which the body swings past it before it settles there. Nothing that
        /// is heavy stops dead.
        /// </summary>
        public float Settle = 0.1f;

        /// <summary>
        /// Puts the whole body behind a blow that was written for the arms. The hips go <paramref name="back"/> while it
        /// is raised, and then <paramref name="drive"/> ahead and <paramref name="drop"/> down with it. The hands go
        /// along, so that the arms keep their shape, and the leading foot steps further out to catch the weight.
        /// The lengths were taken from recorded blows, where the hips cross a quarter of the height of the body.
        /// </summary>
        /// <param name="twist">Widens the turn of hips and chest away from the target and past it.</param>
        public Blow Weight(float drop, float drive, float back = 0, float twist = 0)
        {
            foreach (Key k in Keys)
            {
                float t = k.Time, raised = Turn.Smooth(0.1f, 0.6f, t) * Turn.Smooth(0.95f, 0.8f, t), down = Turn.Smooth(0.8f, 1.3f, t) * (1 - 0.75f * Turn.Smooth(2.4f, 3, t)), wide = 1 + twist * Math.Max(raised, Turn.Smooth(1.6f, 2, t) * Turn.Smooth(3, 2.4f, t));
                var by = new Vector3(0, -drop * down + 0.12f * drop * raised, drive * down - back * raised);
                foreach (int c in new[] { Key.HipsAt, Key.RightAt, Key.LeftAt }) { k.V[c] += by.X; k.V[c + 1] += by.Y; k.V[c + 2] += by.Z; }
                k.V[Key.HipTurn + 1] *= wide; k.V[Key.ChestTurn + 1] *= wide;
            }
            for (int i = 0; i < Steps.Count; i++) { Footwork f = Steps[i]; if (f.Time < 0.25f || f.Stays) continue; float z = f.To.Y > 0.1f ? f.To.Y + drive * 1.15f : f.To.Y < 0 ? f.To.Y - drive * 0.3f : f.To.Y; Steps[i] = new Footwork(f.Time, f.Left, new Vector2(f.To.X * (1 + drive * 1.2f), z), f.Turn); }
            return this;
        }

        public Blow Stance(float leftX, float leftZ, float leftTurn, float rightX, float rightZ, float rightTurn) => Foot(-1, true, leftX, leftZ, leftTurn).Foot(-1, false, rightX, rightZ, rightTurn);
    }

    /// <summary>A <see cref="Blow"/> laid out in seconds. Curves pass smoothly through every key and stop only where a key is still.</summary>
    public sealed class Track
    {
        public readonly Blow Blow;
        public readonly float Warn, Active, Recover;
        private readonly float[] _time; private readonly float[][] _value, _slope;

        public Track(Blow blow, float warn, float active, float recover)
        {
            Blow = blow; Warn = warn; Active = active; Recover = recover; List<Key> keys = Settled(blow); int n = keys.Count; _time = new float[n]; _value = new float[n][]; _slope = new float[n][];
            for (int i = 0; i < n; i++) { _time[i] = Seconds(keys[i].Time); if (i > 0 && _time[i] <= _time[i - 1]) _time[i] = _time[i - 1] + 1e-3f; _value[i] = keys[i].V; _slope[i] = new float[Key.Channels]; }
            for (int i = 1; i < n - 1; i++)
            {
                if (keys[i].IsStill) continue;
                float h0 = _time[i] - _time[i - 1], h1 = _time[i + 1] - _time[i];
                for (int c = 0; c < Key.Channels; c++)
                {
                    float a = (_value[i][c] - _value[i - 1][c]) / h0, b = (_value[i + 1][c] - _value[i][c]) / h1;
                    // A channel that turns back does so at its key, so that nothing swings past what was written.
                    _slope[i][c] = a * b <= 0 ? 0 : (h0 + h1) * 3 / ((2 * h1 + h0) / a + (h1 + 2 * h0) / b);
                }
            }
        }

        /// <summary>
        /// The end of a blow is held. It swings a little past its last pose, comes back to it, and stays there until the
        /// recovery is nearly over. The way home falls into the time after the blow, when nothing else has begun.
        /// </summary>
        private static List<Key> Settled(Blow blow)
        {
            var keys = new List<Key>(blow.Keys); int end = -1; for (int i = 1; i < keys.Count - 1; i++) if (keys[i].IsStill && keys[i].Time >= 1.75f && keys[i].Time <= 2.45f) end = i;
            if (end < 0 || blow.Settle <= 0) return keys;
            Key at = keys[end], from = keys[end - 1], home = keys[end + 1]; bool last = end + 2 == keys.Count; var past = new Key(at, at.Time) { IsStill = true };
            for (int c = 0; c < Key.LeftHold; c++) past.V[c] += (at.V[c] - from.V[c]) * blow.Settle * (at.Time - from.Time < 0.45f ? 2 : 1);
            keys[end] = past; keys.Insert(end + 1, new Key(at, at.Time + 0.2f) { IsStill = true }); if (!last) return keys;
            var held = new Key(at, Math.Max(at.Time + 0.3f, blow.Lasts)) { IsStill = true }; for (int c = 0; c < Key.LeftHold; c++) held.V[c] += (home.V[c] - at.V[c]) * 0.06f;
            keys.Insert(end + 2, held); keys[keys.Count - 1] = new Key(home, blow.Lasts + 0.75f) { IsStill = home.IsStill }; return keys;
        }

        public float Length => Warn + Active + Recover;
        public float Seconds(float part) => part < 0 ? 0 : part <= 1 ? part * Warn : part <= 2 ? Warn + (part - 1) * Active : part <= 3 ? Warn + Active + (part - 2) * Recover : Length + (part - 3) * Tail;
        /// <summary>Seconds for each part beyond the recovery.</summary>
        private const float Tail = 0.4f;
        /// <summary>Seconds until the weapon meets its target.</summary>
        public float Hit => Seconds(Blow.Lands);

        public void Sample(float t, float[] into)
        {
            int n = _time.Length, i = 0;
            if (t <= _time[0]) { _value[0].CopyTo(into, 0); return; }
            if (t >= _time[n - 1]) { _value[n - 1].CopyTo(into, 0); return; }
            while (t > _time[i + 1]) i++;
            float h = _time[i + 1] - _time[i], u = (t - _time[i]) / h, u2 = u * u, u3 = u2 * u, a = 2 * u3 - 3 * u2 + 1, b = (u3 - 2 * u2 + u) * h, c = 1 - a, d = (u3 - u2) * h;
            float[] v0 = _value[i], v1 = _value[i + 1], s0 = _slope[i], s1 = _slope[i + 1];
            for (int k = 0; k < Key.Channels; k++) into[k] = a * v0[k] + b * s0[k] + c * v1[k] + d * s1[k];
        }

        /// <summary>The place that a foot has at a moment, in body heights, and its turn.</summary>
        public Vector3 Foot(float t, bool left)
        {
            Vector3 at = Vector3.Zero;
            foreach (Footwork s in Blow.Steps) if (s.Left == left && !s.Stays && (s.Time <= 0 || t >= Seconds(s.Time))) at = new Vector3(s.To.X, s.To.Y, s.Turn);
            return at;
        }

        public bool Stays(float t, bool left)
        {
            bool stays = false; foreach (Footwork s in Blow.Steps) if (s.Left == left && (s.Time <= 0 || t >= Seconds(s.Time))) stays = s.Stays;
            return stays;
        }
        public bool Runs(float t) => Blow.RunsFrom < 9 && t >= Seconds(Blow.RunsFrom) && t < Seconds(Blow.RunsTo);
    }
}

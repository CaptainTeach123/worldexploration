#nullable enable
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace LongNight.Detail
{
    /// <summary>
    /// Crows that sit until somebody comes too close, and rats that run along the walls at night. Both only decorate: they know
    /// the player and the silence before a beast, and the rules know nothing of them. Every body is a few rigid parts, drawn
    /// as instances with one call for each part. Makes no garbage after it was made.
    /// </summary>
    public sealed class Critters
    {
        private const float Reach = 48, Startle = 6.5f, Return = 24;

        [StructLayout(LayoutKind.Sequential)]
        private struct Part { public Matrix4x4 objectToWorld, prevObjectToWorld; }

        private sealed class Batch
        {
            public Mesh Mesh = null!;
            public Material Material = null!;
            public readonly Part[] Parts;
            public int Count;
            public Batch(int most) => Parts = new Part[most];
            public void Add(in Matrix4x4 now, in Matrix4x4 before) { if (Count < Parts.Length) Parts[Count++] = new Part { objectToWorld = now, prevObjectToWorld = before }; }
        }

        private enum Doing { Sits, Flies, Gone }

        private struct Crow
        {
            public Vector3 Perch, At, Before, Speed;
            public float Yaw, YawBefore, Beat, BeatBefore, Time, Own;
            public Doing Doing;
        }

        private struct Rat { public Vector3 Home, Along; public float Place, Goal, Before, Wait, Own, Facing; public bool Hidden; }

        private readonly Crow[] _crows;
        private readonly Rat[] _rats;
        private readonly Batch _sit = new Batch(64), _body = new Batch(64), _wing = new Batch(128), _rat = new Batch(48), _tail = new Batch(48);
        private readonly Random _random = new Random(77);

        /// <summary>A startled flock, once for each. The sound of wings belongs here.</summary>
        public event Action<Vector3>? CrowsRose;

        public Critters(DetailFile file, CritterLook look)
        {
            Set(_sit, look.crowSitting, look.feathers); Set(_body, look.crowFlying, look.feathers); Set(_wing, look.crowWing, look.feathers);
            Set(_rat, look.rat, look.fur); Set(_tail, look.ratTail, look.fur);
            int crows = 0, rats = 0;
            foreach (LivingEntry e in file.living) { if (e.kind == "crow") crows++; else if (e.kind == "rat") rats++; }
            _crows = new Crow[crows];
            _rats = new Rat[rats];
            crows = rats = 0;
            foreach (LivingEntry e in file.living)
            {
                if (e.kind == "crow")
                {
                    Vector3 at = DetailFile.Point(e.position);
                    _crows[crows++] = new Crow { Perch = at, At = at, Before = at, Yaw = e.yaw, YawBefore = e.yaw, Own = Next() };
                }
                else if (e.kind == "rat") _rats[rats++] = new Rat { Home = DetailFile.Point(e.position), Along = Quaternion.Euler(0, e.yaw, 0) * Vector3.right, Own = Next(), Wait = Next() * 9, Hidden = true, Goal = 2.6f, Place = 2.6f, Before = 2.6f };
            }
        }

        private static void Set(Batch b, Mesh mesh, Material material) { b.Mesh = mesh; b.Material = material; }
        private float Next() => (float)_random.NextDouble();

        /// <param name="night">1 at night, when crows sleep elsewhere and rats come out.</param>
        /// <param name="hush">1 before a beast arrives. Everything that can leave has left.</param>
        public void Draw(Vector3 player, float night, float hush, float time, float dt, Camera? camera)
        {
            _sit.Count = _body.Count = _wing.Count = _rat.Count = _tail.Count = 0;
            if (dt > 0) dt = Mathf.Min(dt, 0.1f);
            for (int i = 0; i < _crows.Length; i++) Step(ref _crows[i], player, night, hush, time, dt);
            for (int i = 0; i < _rats.Length; i++) Step(ref _rats[i], player, night, hush, time, dt);
            var around = new Bounds(player, new Vector3(Reach * 2.4f, 60, Reach * 2.4f));
            Draw(_sit, around, camera); Draw(_body, around, camera); Draw(_wing, around, camera); Draw(_rat, around, camera); Draw(_tail, around, camera);
        }

        private static void Draw(Batch b, in Bounds around, Camera? camera)
        {
            if (b.Count == 0 || b.Mesh == null) return;
            var p = new RenderParams(b.Material) { worldBounds = around, camera = camera, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, motionVectorMode = MotionVectorGenerationMode.Object };
            Graphics.RenderMeshInstanced(p, b.Mesh, 0, b.Parts, b.Count);
        }

        private void Step(ref Crow c, Vector3 player, float night, float hush, float time, float dt)
        {
            float away = Flat(c.Perch, player);
            if (away > Reach * Reach) { if (c.Doing != Doing.Sits || c.At != c.Perch) { c.At = c.Before = c.Perch; c.Doing = Doing.Sits; } return; }
            switch (c.Doing)
            {
                case Doing.Sits:
                    // Perches are empty at night, and nobody sees them come or go: it happens beyond the light.
                    if (night > 0.6f || hush > 0.5f)
                    {
                        if (hush > 0.5f || away < 14 * 14) Rise(ref c, player); else { c.Doing = Doing.Gone; return; }
                        break;
                    }
                    if (away < Startle * Startle * (0.7f + 0.6f * c.Own)) { Rise(ref c, player); break; }
                    // Looks about in quick turns, and pecks.
                    float beat = Mathf.Floor(time * (0.5f + c.Own * 0.4f) + c.Own * 9), turn = c.Yaw + Mathf.Sin(beat * 12.9898f + c.Own * 78) * 38;
                    float peck = Mathf.Max(0, Mathf.Sin(time * 1.3f + c.Own * 40) - 0.93f) * 9;
                    c.YawBefore = Mathf.LerpAngle(c.YawBefore, turn, 1 - Mathf.Exp(-14 * dt));
                    Matrix4x4 m = Matrix4x4.TRS(c.Perch, Quaternion.Euler(peck * 38, c.YawBefore, 0), Vector3.one * (0.92f + 0.16f * c.Own));
                    _sit.Add(m, m);
                    return;
                case Doing.Gone:
                    c.Time -= dt;
                    if (c.Time < 0 && night < 0.4f && hush < 0.2f && away > Return * Return)
                    {
                        c.Doing = Doing.Sits; c.At = c.Before = c.Perch;
                    }
                    return;
            }
            // In the air: up and away in a wide curve, beating fast at first and then slowly.
            c.Time += dt;
            c.Before = c.At;
            float yawBefore = c.Yaw;
            float lift = Mathf.Lerp(3.4f, 1.1f, Mathf.InverseLerp(0, 2.5f, c.Time));
            c.Yaw += (c.Own - 0.5f) * 70 * dt;
            Vector3 along = Quaternion.Euler(0, c.Yaw, 0) * Vector3.forward * Mathf.Lerp(2.5f, 8.5f, Mathf.InverseLerp(0, 1.6f, c.Time));
            c.Speed = Vector3.Lerp(c.Speed, new Vector3(along.x, lift, along.z), 1 - Mathf.Exp(-5 * dt));
            c.At += c.Speed * dt;
            c.BeatBefore = c.Beat;
            c.Beat += dt * Mathf.Lerp(34, 19, Mathf.InverseLerp(0, 2, c.Time));
            float bank = (c.Own - 0.5f) * -30;
            Matrix4x4 now = Matrix4x4.TRS(c.At, Quaternion.Euler(-14, c.Yaw, bank), Vector3.one), old = Matrix4x4.TRS(c.Before, Quaternion.Euler(-14, yawBefore, bank), Vector3.one);
            _body.Add(now, old);
            for (int s = -1; s <= 1; s += 2)
            {
                var side = new Vector3(s, 1, 1);
                _wing.Add(now * Wing(s, c.Beat, side), old * Wing(s, c.BeatBefore, side));
            }
            if (c.Time > 7) { c.Doing = Doing.Gone; c.Time = 14 + Next() * 26; }
        }

        private static Matrix4x4 Wing(int s, float beat, Vector3 side) => Matrix4x4.TRS(new Vector3(s * 0.035f, 0.045f, 0.02f), Quaternion.Euler(0, 0, s * (Mathf.Sin(beat) * 46 + 8)), side);

        private void Rise(ref Crow c, Vector3 player)
        {
            c.Doing = Doing.Flies; c.Time = -0.12f * c.Own; c.Beat = c.Own * 6;
            Vector3 from = c.Perch - player; from.y = 0;
            c.Yaw = (from.sqrMagnitude > 0.01f ? Quaternion.LookRotation(from).eulerAngles.y : c.Own * 360) + (c.Own - 0.5f) * 90;
            c.Speed = Vector3.up * 2.5f;
            CrowsRose?.Invoke(c.Perch);
        }

        private void Step(ref Rat r, Vector3 player, float night, float hush, float time, float dt)
        {
            if (Flat(r.Home, player) > Reach * Reach) return;
            Vector3 at = r.Home + r.Along * r.Place;
            bool scared = Flat(at, player) < 16 || hush > 0.3f || night < 0.35f;
            r.Before = r.Place;
            if (r.Hidden)
            {
                r.Wait -= dt;
                if (r.Wait < 0 && !scared) { r.Hidden = false; r.Goal = Next() * 3 - 1.5f; }
                return;
            }
            // From hole to hole along the wall, with stops to listen.
            if (scared) r.Goal = r.Place < 0 ? -2.6f : 2.6f;
            float step = (scared ? 4.2f : 1.9f) * dt, d = r.Goal - r.Place;
            if (Mathf.Abs(d) > 0.02f) { if (!(r.Wait > 0) || scared) { r.Place += Mathf.Clamp(d, -step, step); r.Facing = d; } else r.Wait -= dt; }
            else
            {
                if (Mathf.Abs(r.Place) > 2.5f) { r.Hidden = true; r.Wait = 4 + Next() * 22; return; }
                r.Wait = 0.4f + Next() * 1.8f; r.Goal = Next() < 0.35f ? (Next() < 0.5f ? -2.6f : 2.6f) : Next() * 4.4f - 2.2f;
            }
            float run = Mathf.Abs(r.Place - r.Before) / Mathf.Max(dt, 1e-4f), yaw = Quaternion.LookRotation(r.Along * (r.Facing < 0 ? -1 : 1)).eulerAngles.y, bob = Mathf.Sin(time * 38 + r.Own * 9) * 0.006f * Mathf.Clamp01(run);
            // It slips into its hole instead of vanishing.
            float size = Mathf.Clamp01((2.62f - Mathf.Abs(r.Place)) * 7) * (0.85f + 0.3f * r.Own);
            Matrix4x4 now = Matrix4x4.TRS(r.Home + r.Along * r.Place + Vector3.up * (0.004f + Mathf.Abs(bob)), Quaternion.Euler(run > 0.1f ? 0 : -10 - 6 * Mathf.Sin(time * 5 + r.Own * 40), yaw, 0), Vector3.one * size);
            Matrix4x4 old = Matrix4x4.TRS(r.Home + r.Along * r.Before + Vector3.up * 0.004f, Quaternion.Euler(0, yaw, 0), Vector3.one * size);
            _rat.Add(now, old);
            Matrix4x4 tail = Matrix4x4.TRS(new Vector3(0, 0.025f, -0.085f), Quaternion.Euler(0, Mathf.Sin(time * 7 + r.Own * 20) * (12 + 10 * Mathf.Clamp01(run)), 0), Vector3.one);
            _tail.Add(now * tail, old * tail);
        }

        private static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return x * x + z * z; }
    }

    /// <summary>Meshes and materials of the animals, set by the builder of the scene.</summary>
    [Serializable]
    public sealed class CritterLook
    {
        public Mesh crowSitting = null!, crowFlying = null!, crowWing = null!, rat = null!, ratTail = null!;
        public Material feathers = null!, fur = null!;
    }
}

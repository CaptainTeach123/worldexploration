#nullable enable
using System;
using System.Runtime.InteropServices;
using LongNight.Rules;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.Detail
{
    /// <summary>
    /// Draws the small animals that <see cref="WildLife"/> keeps near the player. Every body is a few rigid parts that turn
    /// about their own origins, drawn as instances with one call for each kind of part. Makes no garbage after it was made.
    /// Moths belong to the lamps and are drawn by <see cref="SmallLife"/>.
    /// </summary>
    public sealed class Critters
    {
        private enum Limb { CrowSitting, CrowFlying, Wing, Rat, RatTail, Deer, DeerHead, DeerLeg, Frog, PigeonSitting, PigeonFlying, PigeonWing, Hen, DogBody, DogHead, DogLeg, DogTail, CatSitting, CatRunning, CatLeg }

        private const int Limbs = 20, PartsOfOne = 8;

        [StructLayout(LayoutKind.Sequential)]
        private struct Part { public Matrix4x4 objectToWorld, prevObjectToWorld; }

        private sealed class Batch
        {
            public Mesh? Mesh;
            public readonly Part[] Parts = new Part[96];
            public int Count;
        }

        /// <summary>What the last frame drew of one animal, for its motion vectors.</summary>
        private struct Past { public int Id, Frame; public float Gait; }

        private readonly Batch[] _batches = new Batch[Limbs];
        private readonly Material _material;
        private Past[] _past = Array.Empty<Past>();
        private Matrix4x4[] _before = Array.Empty<Matrix4x4>();
        private int _slot, _part, _frame;
        private bool _known;

        public Critters(CritterLook look)
        {
            _material = look.material;
            Mesh?[] meshes = { look.crowSitting, look.crowFlying, look.crowWing, look.rat, look.ratTail, look.deer, look.deerHead, look.deerLeg, look.frog, look.pigeonSitting, look.pigeonFlying, look.pigeonWing, look.hen, look.dogBody, look.dogHead, look.dogLeg, look.dogTail, look.catSitting, look.catRunning, look.catLeg };
            for (int i = 0; i < Limbs; i++) _batches[i] = new Batch { Mesh = meshes[i] };
        }

        public void Draw(WildLife life, Vector3 focus, float dt, Camera? camera)
        {
            if (_past.Length < life.Count) { _past = new Past[life.Count]; _before = new Matrix4x4[life.Count * PartsOfOne]; }
            foreach (Batch b in _batches) b.Count = 0;
            _frame++;
            for (int i = 0; i < life.Count; i++)
            {
                Animal a = life.Shown(i);
                if (a.Size <= 0 || !a.IsVisible) continue;
                ref Past past = ref _past[i];
                _known = past.Id == a.Id && past.Frame == _frame - 1;
                if (past.Id != a.Id) past = new Past { Id = a.Id, Gait = a.Id * 0.7f };
                past.Frame = _frame;
                past.Gait += dt * (float)a.Speed;
                _slot = i * PartsOfOne; _part = 0;
                Pose(a, past.Gait);
            }
            var around = new Bounds(focus, new Vector3(130, 70, 130));
            foreach (Batch b in _batches)
            {
                if (b.Count == 0 || b.Mesh == null) continue;
                var p = new RenderParams(_material) { worldBounds = around, camera = camera, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, motionVectorMode = MotionVectorGenerationMode.Object, renderingLayerMask = DrawLayers.People };
                Graphics.RenderMeshInstanced(p, b.Mesh, 0, b.Parts, b.Count);
            }
        }

        private void Add(Limb limb, in Matrix4x4 now)
        {
            Batch b = _batches[(int)limb];
            int at = _slot + _part++;
            if (b.Count < b.Parts.Length) b.Parts[b.Count++] = new Part { objectToWorld = now, prevObjectToWorld = _known ? _before[at] : now };
            _before[at] = now;
        }

        private static Matrix4x4 Joint(float x, float y, float z, float pitch, float yaw = 0, float roll = 0) => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), Vector3.one);

        private void Pose(in Animal a, float gait)
        {
            var at = new Vector3((float)UnitySpace.X(a.X), (float)a.Y, (float)a.Z);
            float yaw = (float)UnitySpace.ToUnityYaw(a.Yaw), t = (float)a.ActTime, own = a.Id * 2.39f, size = (float)a.Size;
            // Birds and small beasts look about in quick turns with rests between them.
            float glance = Mathf.Sin(Mathf.Floor(t * 1.7f + own) * 12.9898f + own) * 34;
            switch (a.Kind)
            {
                case AnimalKind.Crow:
                    if (a.Act == AnimalAct.Fly) { Bird(at, yaw, size, t * Mathf.Lerp(30, 17, Mathf.Clamp01(t / 2)) + own, 46); break; }
                    float peck = a.Act == AnimalAct.Feed ? Mathf.Max(0, Mathf.Sin(t * 5.2f + own)) * 46 : a.Act == AnimalAct.Alert ? -9 : 0, hop = a.Act == AnimalAct.Hop || a.Act == AnimalAct.Walk ? Mathf.Abs(Mathf.Sin(gait * 9)) * 0.045f : 0;
                    Add(Limb.CrowSitting, Matrix4x4.TRS(at + Vector3.up * hop, Quaternion.Euler(peck, yaw + (a.Act == AnimalAct.Rest ? glance : 0), 0), Vector3.one * size));
                    break;
                case AnimalKind.Pigeon:
                    if (a.Act == AnimalAct.Fly) { Bird(at, yaw, size, t * Mathf.Lerp(48, 30, Mathf.Clamp01(t / 1.5f)) + own, 58, Limb.PigeonFlying, Limb.PigeonWing, 0.026f); break; }
                    // The head goes with every step, so the whole bird rocks a little.
                    float pick = a.Act == AnimalAct.Feed ? Mathf.Max(0, Mathf.Sin(t * 7.5f + own)) * 48 : a.Act == AnimalAct.Walk ? Mathf.Sin(gait * 38) * 5 : 0;
                    Add(Limb.PigeonSitting, Matrix4x4.TRS(at, Quaternion.Euler(pick, yaw + (a.Act == AnimalAct.Rest ? glance : 0), 0), Vector3.one * size));
                    break;
                case AnimalKind.Hen:
                    float scratch = a.Act == AnimalAct.Feed ? Mathf.Max(0, Mathf.Sin(t * 5.8f + own)) * 44 : a.Act == AnimalAct.Run ? -8 + Mathf.Sin(gait * 20) * 7 : a.Act == AnimalAct.Walk ? Mathf.Sin(gait * 17) * 4 : 0;
                    Add(Limb.Hen, Matrix4x4.TRS(at + Vector3.up * (a.Act == AnimalAct.Run ? Mathf.Abs(Mathf.Sin(gait * 10)) * 0.03f : 0), Quaternion.Euler(scratch, yaw + (a.Act == AnimalAct.Rest ? glance : 0), a.Act == AnimalAct.Run ? Mathf.Sin(gait * 10) * 6 : 0), Vector3.one * size));
                    break;
                case AnimalKind.Dog: Dog(a, at, yaw, size * 0.94f, gait, t, own); break;
                case AnimalKind.Cat:
                    if (a.Act != AnimalAct.Run) { float wash = a.Act == AnimalAct.Feed ? 9 + Mathf.Sin(t * 6 + own) * 4 : 0; Add(Limb.CatSitting, Matrix4x4.TRS(at, Quaternion.Euler(wash, yaw + (a.Act == AnimalAct.Rest ? glance * 0.35f : 0), 0), Vector3.one * size)); break; }
                    Matrix4x4 cat = Matrix4x4.TRS(at + Vector3.up * Mathf.Abs(Mathf.Sin(gait * 5)) * 0.05f, Quaternion.Euler(Mathf.Sin(gait * 10) * 8, yaw, 0), Vector3.one * size);
                    Add(Limb.CatRunning, cat); Add(Limb.CatLeg, cat * Joint(0, 0.165f, 0.14f, Mathf.Sin(gait * 10) * 48)); Add(Limb.CatLeg, cat * Joint(0, 0.165f, -0.15f, Mathf.Sin(gait * 10 + 2.4f) * 48));
                    break;
                case AnimalKind.Bat: Bird(at, yaw, size * 0.42f, t * 41 + own, 62); break;
                case AnimalKind.Rat:
                    float run = Mathf.Clamp01((float)a.Speed * 0.6f);
                    // Upright to sniff when it stops.
                    Matrix4x4 rat = Matrix4x4.TRS(at + Vector3.up * (Mathf.Abs(Mathf.Sin(gait * 24)) * 0.008f * run), Quaternion.Euler(a.Act == AnimalAct.Alert ? -34 : Mathf.Sin(gait * 24) * 4 * run, yaw, 0), Vector3.one * (size * 1.15f));
                    Add(Limb.Rat, rat);
                    Add(Limb.RatTail, rat * Joint(0, 0.03f, -0.09f, 0, Mathf.Sin(gait * 12 + t * 2 + own) * (10 + 16 * run)));
                    break;
                case AnimalKind.Deer: Deer(a, at, yaw, size, gait, t, own); break;
                case AnimalKind.Frog:
                    float breath = 1 + 0.05f * Mathf.Sin(t * 7 + own), leap = a.Act == AnimalAct.Hop ? -24 : 0;
                    Add(Limb.Frog, Matrix4x4.TRS(at, Quaternion.Euler(leap, yaw, 0), new Vector3(size * breath, size, size * (a.Act == AnimalAct.Hop ? 1.25f : 1))));
                    break;
            }
        }

        private void Bird(Vector3 at, float yaw, float size, float beat, float reach, Limb trunk = Limb.CrowFlying, Limb wing = Limb.Wing, float shoulder = 0.035f)
        {
            Matrix4x4 body = Matrix4x4.TRS(at + Vector3.up * (Mathf.Sin(beat + 0.6f) * -0.02f), Quaternion.Euler(-10, yaw, 0), Vector3.one * size);
            Add(trunk, body);
            for (int s = -1; s <= 1; s += 2) Add(wing, body * Matrix4x4.TRS(new Vector3(s * shoulder, shoulder * 1.2f, 0.02f), Quaternion.Euler(0, 0, s * (Mathf.Sin(beat) * reach + 8)), new Vector3(s, 1, 1)));
        }

        /// <summary>It trots with opposite legs together. At rest it sits when there is something to wait for, and at the curfew it howls.</summary>
        private void Dog(in Animal a, Vector3 at, float yaw, float size, float gait, float t, float own)
        {
            bool runs = a.Act == AnimalAct.Run, howls = a.Act == AnimalAct.Alert, sits = howls || (a.Act == AnimalAct.Rest && t > 1.2f);
            float moving = Mathf.Clamp01((float)a.Speed * 1.2f), phase = gait / (runs ? 1.35f : 0.78f) * Mathf.PI * 2, swing = moving * (runs ? 38 : 26), rise = runs ? Mathf.Abs(Mathf.Sin(phase * 0.5f)) * 0.07f : Mathf.Abs(Mathf.Sin(phase)) * 0.012f * moving, sit = sits ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - (howls ? 0 : 1.2f)) * 1.6f)) : 0;
            // Sitting is a turn about the forefeet: the back slopes, and the hind legs fold under it.
            Matrix4x4 body = Matrix4x4.TRS(at + Vector3.up * (rise - 0.115f * sit), Quaternion.Euler(-34 * sit + (runs ? Mathf.Sin(phase) * 4 : 0), yaw, 0), Vector3.one * size) * Matrix4x4.Translate(new Vector3(0, 0, 0.10f * sit));
            Add(Limb.DogBody, body);
            float howl = howls ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(t * 0.9f + own) * 2.2f)) : 0, head = a.Act == AnimalAct.Feed ? 62 + Mathf.Sin(t * 5 + own) * 5 : 34 * sit - 58 * howl + (runs ? 14 : 0), look = a.Act == AnimalAct.Rest ? Mathf.Sin(Mathf.Floor(t * 0.9f + own) * 5.3f) * 32 : a.Act == AnimalAct.Feed ? Mathf.Sin(t * 1.7f + own) * 16 : 0;
            Add(Limb.DogHead, body * Joint(0, 0.60f, 0.30f, head, look));
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float side = i % 2 == 0 ? -1 : 1, beat = runs ? phase + (front ? 0 : 2.4f) + side * 0.3f : phase + (front == side > 0 ? 0 : Mathf.PI), rest = front ? 34 * sit : -46 * sit;
                Add(Limb.DogLeg, body * Joint(side * 0.078f, front ? 0.375f + 0.02f * sit : 0.375f + 0.09f * sit, front ? 0.25f : -0.28f + 0.06f * sit, Mathf.Sin(beat) * swing + rest));
            }
            Add(Limb.DogTail, body * Joint(0, 0.56f, -0.40f, runs ? -46 : 10 * sit, Mathf.Sin(t * (a.Act == AnimalAct.Walk ? 5 : 2.4f) + own) * (a.Act == AnimalAct.Rest || a.Act == AnimalAct.Walk ? 16 : 5)));
        }

        private void Deer(in Animal a, Vector3 at, float yaw, float size, float gait, float t, float own)
        {
            // A stride covers 1.5 m at a walk and 2.6 m at a gallop, so that hooves keep up with the ground.
            bool gallop = a.Speed > 3.2;
            float phase = gait / (gallop ? 2.6f : 1.5f) * Mathf.PI * 2, moving = Mathf.Clamp01((float)a.Speed), swing = moving * (gallop ? 40 : 24), rise = gallop ? Mathf.Abs(Mathf.Sin(phase * 0.5f)) * 0.16f : Mathf.Abs(Mathf.Sin(phase)) * 0.02f * moving;
            Matrix4x4 body = Matrix4x4.TRS(at + Vector3.up * rise, Quaternion.Euler(gallop ? Mathf.Sin(phase) * 6 : 0, yaw, 0), Vector3.one * size);
            Add(Limb.Deer, body);
            float ease = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.4f)), head = a.Act == AnimalAct.Feed ? Mathf.Lerp(10, 96, ease) + Mathf.Sin(t * 3 + own) * 3 : a.Act == AnimalAct.Alert ? -12 : gallop ? 24 : 6, look = a.Act == AnimalAct.Alert || a.Act == AnimalAct.Rest ? Mathf.Sin(Mathf.Floor(t * 0.7f + own) * 5.3f) * 30 : 0;
            Add(Limb.DeerHead, body * Joint(0, 1.02f, 0.46f, head, look));
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float side = i % 2 == 0 ? -1 : 1, beat = gallop ? phase + (front ? 0 : 2.2f) + side * 0.35f : phase + (front ? 0 : Mathf.PI) + (side > 0 ? Mathf.PI : 0);
                Add(Limb.DeerLeg, body * Joint(side * 0.12f, 0.80f, front ? 0.36f : -0.38f, Mathf.Sin(beat) * swing));
            }
        }
    }

    /// <summary>Meshes and the material of the animals, set by the builder of the scene.</summary>
    [Serializable]
    public sealed class CritterLook
    {
        public Mesh crowSitting = null!, crowFlying = null!, crowWing = null!, rat = null!, ratTail = null!, deer = null!, deerHead = null!, deerLeg = null!, frog = null!;
        public Mesh pigeonSitting = null!, pigeonFlying = null!, pigeonWing = null!, hen = null!, dogBody = null!, dogHead = null!, dogLeg = null!, dogTail = null!, catSitting = null!, catRunning = null!, catLeg = null!;
        public Material material = null!;
    }
}

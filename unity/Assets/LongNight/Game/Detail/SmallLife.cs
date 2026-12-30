#nullable enable
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LongNight.Detail
{
    /// <summary>
    /// Smoke, drips, moths, flies, blown leaves, motes and drifting mist. Shaders/SmallLife.shader works out every position from
    /// the clock, so each kind costs one draw call and nothing in between. The list of places near the player is written again
    /// only after they have walked some metres.
    /// </summary>
    public sealed class SmallLife : IDisposable
    {
        /// <summary>Metres within which places are drawn, and the walk after which they are chosen again.</summary>
        private const float Reach = 46, Stride = 6;
        private const int Most = 384, Motes = 110, Mists = 26;

        // As in the shader.
        private const int Smoke = 0, Drip = 1, Moth = 2, Leaf = 3, Fly = 4, Wisp = 5, Splash = 6, Mote = 7, Mist = 8;

        [StructLayout(LayoutKind.Sequential)]
        private struct Emitter { public Vector3 position; public float size, seed; public Vector3 spare; }

        private sealed class Kind
        {
            public int Number, Each, First, Count;
            public Emitter[] All = Array.Empty<Emitter>();
            /// <summary>True for places that rest, such as chimneys above a cold hearth.</summary>
            public bool[] Rests = Array.Empty<bool>();
            public readonly MaterialPropertyBlock Values = new MaterialPropertyBlock();
        }

        private static readonly int s_emitters = Shader.PropertyToID("_Emitters"), s_first = Shader.PropertyToID("_First"), s_kind = Shader.PropertyToID("_Kind"), s_each = Shader.PropertyToID("_Each"), s_focus = Shader.PropertyToID("_Focus");

        private readonly Material _material;
        private readonly GraphicsBuffer _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Most, 32);
        private readonly Emitter[] _near = new Emitter[Most];
        private readonly Kind[] _kinds;
        private readonly Kind _motes = new Kind { Number = Mote, Each = 1, Count = Motes }, _mists = new Kind { Number = Mist, Each = 1, Count = Mists };
        private Vector3 _chosenAt = new Vector3(float.MaxValue, 0, 0);

        public SmallLife(DetailFile file, Material material)
        {
            _material = material;
            _kinds = new[]
            {
                Read(file, "smoke", Smoke, 14), Read(file, "drip", Drip, 3), Read(file, "moth", Moth, 5), Read(file, "eddy", Leaf, 9),
                Read(file, "fly", Fly, 8), Read(file, "candle", Wisp, 3), Read(file, "runnel", Splash, 9),
            };
        }

        private static Kind Read(DetailFile file, string name, int number, int each)
        {
            int n = 0;
            foreach (LivingEntry e in file.living) if (e.kind == name) n++;
            var kind = new Kind { Number = number, Each = each, All = new Emitter[n], Rests = new bool[n] };
            n = 0;
            foreach (LivingEntry e in file.living)
            {
                if (e.kind != name) continue;
                kind.All[n] = new Emitter { position = DetailFile.Point(e.position), size = e.size, seed = Mathf.Repeat(n * 0.618034f + number * 0.37f, 1) };
                n++;
            }
            return kind;
        }

        /// <summary>Moths come only to lamps that burn.</summary>
        public void TellLamp(Vector3 lamp, bool burns)
        {
            Kind moths = _kinds[2];
            for (int i = 0; i < moths.All.Length; i++)
            {
                Vector3 to = moths.All[i].position - lamp;
                if (to.x * to.x + to.z * to.z > 1.5f || moths.Rests[i] == !burns) continue;
                moths.Rests[i] = !burns;
                _chosenAt = new Vector3(float.MaxValue, 0, 0);
            }
        }

        /// <summary>The server says whether a hearth burns in the house at a place. Its chimney smokes accordingly.</summary>
        public void TellHearth(Vector3 house, bool burns)
        {
            Kind smoke = _kinds[0];
            for (int i = 0; i < smoke.All.Length; i++)
            {
                Vector3 to = smoke.All[i].position - house;
                // Chimneys stand on the ridge. Braziers in the street are lower and no concern of a house.
                if (to.y < 6 || to.x * to.x + to.z * to.z > 30 || smoke.Rests[i] == !burns) continue;
                smoke.Rests[i] = !burns;
                _chosenAt = new Vector3(float.MaxValue, 0, 0);
            }
        }

        /// <param name="ground">The point on the ground under the player.</param>
        public void Draw(Vector3 ground, Camera? camera)
        {
            if ((ground - _chosenAt).sqrMagnitude > Stride * Stride) Choose(ground);
            var focus = new Vector4(ground.x, ground.y, ground.z, Reach);
            foreach (Kind k in _kinds) if (k.Count > 0) Draw(k, focus, camera);
            Draw(_mists, focus, camera);
            Draw(_motes, focus, camera);
        }

        private void Draw(Kind k, Vector4 focus, Camera? camera)
        {
            k.Values.SetBuffer(s_emitters, _buffer);
            k.Values.SetInteger(s_first, k.First);
            k.Values.SetInteger(s_kind, k.Number);
            k.Values.SetInteger(s_each, k.Each);
            k.Values.SetVector(s_focus, focus);
            var p = new RenderParams(_material) { matProps = k.Values, camera = camera, worldBounds = new Bounds(focus, new Vector3(Reach * 2.4f, 90, Reach * 2.4f)) };
            Graphics.RenderPrimitives(p, MeshTopology.Triangles, 6, k.Count * k.Each);
        }

        private void Choose(Vector3 ground)
        {
            _chosenAt = ground;
            int n = 0;
            const float far = (Reach + Stride) * (Reach + Stride);
            foreach (Kind k in _kinds)
            {
                k.First = n;
                for (int i = 0; i < k.All.Length; i++)
                {
                    if (k.Rests[i]) continue;
                    Emitter e = k.All[i];
                    float x = e.position.x - ground.x, z = e.position.z - ground.z;
                    if (x * x + z * z < far && n < Most) _near[n++] = e;
                }
                k.Count = n - k.First;
            }
            if (n > 0) _buffer.SetData(_near, 0, 0, n);
        }

        public void Dispose() => _buffer.Dispose();
    }
}

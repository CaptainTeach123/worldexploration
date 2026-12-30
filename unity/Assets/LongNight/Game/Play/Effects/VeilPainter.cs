#nullable enable
using LongNight.Session;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace LongNight.Play
{
    public enum VeilStyle { Shadow, Frost, Candle, Water, Leaves, Roots }

    /// <summary>
    /// Paints one mark: a colour with cover, laid over the ground, and a light of its own along the edge. The edge is there
    /// from the first moment at full size. What gathers inside it tells the time that is left.
    /// </summary>
    [BurstCompile(FloatPrecision.Medium, FloatMode.Fast)]
    internal struct VeilPainter : IJobParallelFor
    {
        public Veil veil;
        public VeilStyle style;
        public int size;
        /// <summary>Half the side of the picture in metres.</summary>
        public float reach;
        /// <summary>0 when the warning begins, 1 when the blow lands.</summary>
        public float progress;
        public float time;
        /// <summary>A flash as it lands, from 1 to 0.</summary>
        public float flash;
        /// <summary>Share of its strength, for coming and going.</summary>
        public float strength;
        public bool path;
        /// <summary>Tiling noise of 256 by 256, one byte each.</summary>
        [ReadOnly] public NativeArray<byte> noise;
        /// <summary>Where the mark lies, so that the noise belongs to the ground and not to the mark.</summary>
        public float2 origin;

        [WriteOnly, NativeDisableParallelForRestriction] public NativeArray<Color32> cover;
        [WriteOnly, NativeDisableParallelForRestriction] public NativeArray<Color32> light;

        public void Execute(int row)
        {
            float z = ((row + 0.5f) / size * 2 - 1) * reach;
            for (int column = 0; column < size; column++)
            {
                float x = ((column + 0.5f) / size * 2 - 1) * reach;
                Paint(x, z, out float4 c, out float3 l);
                int at = row * size + column;
                cover[at] = Pack(c);
                light[at] = Pack(new float4(l, 1));
            }
        }

        private void Paint(float x, float z, out float4 c, out float3 l)
        {
            c = 0; l = 0;
            float edge = veil.Edge(x, z);
            if (edge > 0.6f) return;
            float texel = reach * 2 / size;
            float2 at = new float2(x, z) + origin;
            float slow = Noise(at * 0.55f + time * 0.03f), fine = Noise(at * 2.3f - time * 0.05f);
            float inside = math.saturate(0.5f - edge / math.max(texel, 0.03f));
            // The edge is worn like everything here, but never broken.
            float worn = 0.62f + 0.38f * math.smoothstep(0.3f, 0.7f, fine), line = math.exp(-math.square(edge / math.max(0.055f * (0.7f + worn * 0.6f), texel * 0.8f))) * worn;
            float along = veil.Along(x, z);
            // It gathers from the beast outwards, with a front that is torn and not a clean curve.
            float front = progress * 1.25f - along - (slow - 0.5f) * 0.22f;
            float filled = math.saturate(front * 5) * inside, gather = math.exp(-math.square(front * 7)) * inside * math.step(progress, 0.999f);
            float near = math.exp(math.min(edge, 0) * 1.3f) * inside;
            // In the last quarter everything draws together.
            float last = math.smoothstep(0.72f, 1, progress);
            float quiet = path ? 0.55f : 1;

            switch (style)
            {
                case VeilStyle.Frost:
                {
                    float crystal = math.saturate((math.abs(fine - 0.5f) * -9 + 1.4f) + (slow - 0.45f) * 1.5f);
                    c = new float4(0.72f, 0.82f, 0.92f, inside * (0.10f + filled * (0.42f + 0.5f * crystal)) * quiet);
                    l = new float3(0.42f, 0.66f, 0.95f) * (line * 0.75f + gather * 0.4f * crystal + filled * crystal * (0.05f + last * 0.22f));
                    break;
                }
                case VeilStyle.Candle:
                {
                    // Small flames stand along the edge and, one after another, all over the ground.
                    float2 cell = Nearest(at * 1.25f, out float seed);
                    float waver = 0.72f + 0.28f * math.sin(time * (8 + seed * 5) + seed * 40), point = math.exp(-math.lengthsq(cell) * 85), halo = math.exp(-math.lengthsq(cell) * 9);
                    c = new float4(0.05f, 0.028f, 0.012f, inside * (0.20f + 0.4f * filled) * quiet);
                    l = new float3(1.0f, 0.52f, 0.17f) * (line * 0.62f + near * 0.06f + filled * waver * (point * 1.3f + halo * (0.16f + last * 0.3f)) + gather * 0.12f);
                    break;
                }
                case VeilStyle.Water:
                {
                    float ripple = math.sin(along * 34 - time * 7 + slow * 9), glint = math.saturate(ripple * 1.8f - 1.05f) * (0.4f + fine);
                    c = new float4(0.012f, 0.02f, 0.024f, inside * (0.32f + 0.6f * filled) * quiet);
                    l = new float3(0.30f, 0.52f, 0.56f) * (line * 0.75f + filled * glint * (0.35f + last * 0.6f) + gather * 0.16f);
                    break;
                }
                case VeilStyle.Leaves:
                {
                    // Single leaves, stirred round and turned over by something that is not wind.
                    float2 stirred = at * 3.4f + new float2(math.sin(time * 2.1f + at.y * 2), math.cos(time * 1.8f + at.x * 2)) * 0.22f * (0.3f + progress);
                    float2 cell = Nearest(stirred, out float seed);
                    math.sincos(seed * 6.283f + time * (seed - 0.5f) * 2 * progress, out float sn, out float cs);
                    float2 own = new float2(cell.x * cs - cell.y * sn, cell.x * sn + cell.y * cs);
                    float leaf = math.saturate((0.40f - math.length(own * new float2(1, 2.4f))) * 14);
                    c = new float4(math.lerp(new float3(0.07f, 0.04f, 0.02f), new float3(0.34f, 0.17f, 0.05f), seed), inside * (0.12f + filled * (0.22f + 0.7f * leaf)) * quiet);
                    c.xyz *= 0.35f + 0.65f * leaf;
                    l = new float3(0.62f, 0.52f, 0.36f) * (line * 0.6f + gather * leaf * 0.45f + filled * leaf * (0.02f + last * 0.2f));
                    break;
                }
                case VeilStyle.Roots:
                {
                    float crack = math.exp(-math.abs(slow - 0.5f) * 42) + math.exp(-math.abs(fine - 0.5f) * 30) * 0.6f;
                    c = new float4(0.03f, 0.022f, 0.014f, inside * (0.2f + filled * (0.3f + 0.7f * math.saturate(crack))) * quiet);
                    l = new float3(0.46f, 0.50f, 0.26f) * (line * 0.7f + filled * crack * (0.10f + last * 0.5f) + gather * (0.08f + 0.5f * math.saturate(crack)));
                    break;
                }
                default:
                {
                    float smoke = math.smoothstep(0.25f, 0.75f, slow * 0.6f + fine * 0.4f + progress * 0.4f);
                    c = new float4(0.004f, 0.004f, 0.007f, inside * (0.32f + 0.62f * filled * (0.55f + 0.45f * smoke)) * quiet);
                    l = new float3(0.50f, 0.47f, 0.62f) * (line * 0.75f + gather * 0.14f * smoke) + new float3(0.6f, 0.04f, 0.02f) * math.exp(math.min(edge, 0) * 5) * inside * last * 0.3f;
                    break;
                }
            }
            c.w *= strength;
            l = l * (strength * (1 + last * 0.5f) * quiet) + l * flash * 2.5f + new float3(0.5f, 0.5f, 0.48f) * flash * filled * 0.5f;
        }

        private float Noise(float2 p)
        {
            p *= 16;
            int2 i = (int2)math.floor(p);
            float2 f = p - i;
            f = f * f * (3 - 2 * f);
            return math.lerp(math.lerp(Tap(i.x, i.y), Tap(i.x + 1, i.y), f.x), math.lerp(Tap(i.x, i.y + 1), Tap(i.x + 1, i.y + 1), f.x), f.y);
        }

        /// <summary>From a point to the nearest of scattered middles, one in each square, and a number that belongs to it.</summary>
        private float2 Nearest(float2 p, out float seed)
        {
            int2 at = (int2)math.floor(p);
            float2 best = 9;
            seed = 0;
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    int2 i = at + new int2(x, y);
                    uint h = Mix((uint)i.x * 374761393u + (uint)i.y * 668265263u);
                    float a = (h & 0xffff) / 65535f, b = (h >> 16) / 65535f;
                    float2 to = p - (i + new float2(a, b));
                    if (math.lengthsq(to) >= math.lengthsq(best)) continue;
                    best = to; seed = math.frac(a * 7.3f + b * 3.1f);
                }
            return best;
        }

        private static uint Mix(uint h)
        {
            h = (h ^ (h >> 15)) * 2246822519u;
            h = (h ^ (h >> 13)) * 3266489917u;
            return h ^ (h >> 16);
        }

        private float Tap(int x, int y) => noise[(y & 255) * 256 + (x & 255)] * (1 / 255f);

        private static Color32 Pack(float4 c)
        {
            c = math.saturate(c);
            // The textures are read as sRGB.
            c.xyz = math.sqrt(c.xyz);
            return new Color32((byte)(c.x * 255 + 0.5f), (byte)(c.y * 255 + 0.5f), (byte)(c.z * 255 + 0.5f), (byte)(c.w * 255 + 0.5f));
        }
    }
}

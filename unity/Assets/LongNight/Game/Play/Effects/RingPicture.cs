#nullable enable
using LongNight.Rules;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>What a ring looks like: a colour with cover, and a light of its own.</summary>
    internal sealed class RingPicture
    {
        private const float AuraReach = 5.7f, ChoiceReach = 0.95f;
        private static RingPicture? s_mending, s_leaves, s_shadow, s_smoke, s_choice;

        /// <summary>The edge of a mending aura: a wreath of leaves with a soft light among them.</summary>
        public static RingPicture Mending => Kept(s_mending) ? s_mending! : s_mending = Paint(512, AuraReach, 11, (x, y, r, a, n) => (Clear, Gold(Line(r, Edge - 0.1f, 0.05f) * Worn(n) * 0.16f + Line(r, Edge - 0.18f, 0.34f) * Worn(n) * 0.13f + Wash(r) * 0.03f)), 150, Edge - 0.5f, Edge + 0.06f);
        /// <summary>Single leaves within it, which turn the other way.</summary>
        public static RingPicture Leaves => Kept(s_leaves) ? s_leaves! : s_leaves = Paint(512, AuraReach, 23, (x, y, r, a, n) => (Clear, Black), 46, 1.2f, Edge - 0.6f);
        /// <summary>The edge of the shadow: smoke that thickens outwards and is torn off, with violet light in the tears.</summary>
        public static RingPicture Shadow => Kept(s_shadow) ? s_shadow! : s_shadow = Paint(256, AuraReach, 37, (x, y, r, a, n) =>
        {
            float torn = Edge + (n - 0.62f) * 0.5f, inside = Mathf.Clamp01((torn - r) * 5), k = Mathf.Clamp01(r / Edge), thick = Mathf.Lerp(0.3f, 0.95f, k * k);
            return (new Color(0.004f, 0.002f, 0.009f, inside * thick * (0.6f + 0.4f * n)), Violet(Line(r, torn, 0.11f) * Mathf.Clamp01(n * 3.2f - 1.05f) * 0.42f + inside * k * k * Mathf.Clamp01(n * 3 - 1.7f) * 0.14f));
        });
        /// <summary>Tongues of smoke that crawl round and round inside.</summary>
        public static RingPicture Smoke => Kept(s_smoke) ? s_smoke! : s_smoke = Paint(256, AuraReach, 41, (x, y, r, a, n) =>
        {
            // Bent by the noise until nobody could count them.
            float bend = n * 7 + Mathf.PerlinNoise(x * 0.45f + 70, y * 0.45f + 12) * 8, arm = Mathf.Sin(a * 3 + r * 1.3f + bend) * 0.5f + 0.5f, inside = Mathf.Clamp01((Edge - 0.35f - r) * 1.6f) * Mathf.Clamp01(r * 0.9f);
            return (new Color(0.006f, 0.003f, 0.012f, inside * (0.15f + 0.7f * arm)), Violet(inside * Mathf.Pow(arm, 9) * n * n * 0.16f));
        });
        /// <summary>Round the feet of whoever a spell would go to.</summary>
        public static RingPicture Choice => Kept(s_choice) ? s_choice! : s_choice = Paint(256, ChoiceReach, 5, (x, y, r, a, n) =>
        {
            float quarter = Mathf.Abs(Mathf.Sin(a * 2)), line = Line(r, 0.7f, 0.022f) * Mathf.Clamp01(quarter * 4 - 0.9f), inner = Line(r, 0.6f, 0.013f), point = Mathf.Clamp01((0.085f - Mathf.Abs(r - 0.72f) - (1 - Mathf.Cos(a * 4)) * 0.12f) * 22);
            float k = Mathf.Max(line, Mathf.Max(inner * 0.6f, point));
            return (new Color(0.02f, 0.03f, 0.01f, Mathf.Clamp01(Mathf.Max(k, Line(r, 0.66f, 0.12f) * 0.5f))), Gold(k * 0.85f));
        });

        private const float Edge = (float)Healing.AuraRadius;
        private static readonly Color Clear = new Color(0.03f, 0.05f, 0.012f, 0), Black = new Color(0, 0, 0, 1);

        /// <summary>The pictures are gone when the editor has stopped the game, though the name of them stays.</summary>
        private static bool Kept(RingPicture? p) => p != null && p.Cover != null;

        private RingPicture(Texture2D cover, Texture2D light, float reach) { Cover = cover; Light = light; Reach = reach; }

        public Texture2D Cover { get; }
        public Texture2D Light { get; }
        /// <summary>Half its side, in metres.</summary>
        public float Reach { get; }

        /// <summary>Paints them all, so that it happens behind the black and not in a fight.</summary>
        public static void Prepare() { _ = Mending; _ = Leaves; _ = Shadow; _ = Smoke; _ = Choice; }

        private static float Line(float r, float at, float width) { float d = (r - at) / width; return Mathf.Exp(-d * d); }
        private static float Worn(float n) => 0.35f + 0.65f * Mathf.Clamp01(n * 2.4f - 0.5f);
        private static float Wash(float r) => r > Edge ? 0 : Mathf.Exp((r - Edge) * 1.6f);
        private static Color Gold(float k) => new Color(0.86f * k, 0.98f * k, 0.36f * k, 1);
        private static Color Violet(float k) => new Color(0.52f * k, 0.22f * k, 1.0f * k, 1);

        private delegate (Color Cover, Color Light) Dot(float x, float y, float r, float a, float noise);

        /// <param name="leaves">How many leaves are strewn over it, between two distances from the middle.</param>
        private static RingPicture Paint(int size, float reach, int seed, Dot dot, int leaves = 0, float from = 0, float to = 0)
        {
            var cover = new Color[size * size];
            var light = new Color[size * size];
            float scale = reach * 2 / size;
            for (int row = 0; row < size; row++)
                for (int column = 0; column < size; column++)
                {
                    float x = (column + 0.5f) * scale - reach, y = (row + 0.5f) * scale - reach, r = Mathf.Sqrt(x * x + y * y);
                    if (r > reach) { cover[row * size + column] = Clear; light[row * size + column] = Black; continue; }
                    float n = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.9f + seed, y * 0.9f + 40) * 0.65f + Mathf.PerlinNoise(x * 2.7f + 9, y * 2.7f + seed) * 0.35f);
                    (cover[row * size + column], light[row * size + column]) = dot(x, y, r, Mathf.Atan2(y, x), n);
                }
            var random = new System.Random(seed);
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < leaves; i++)
            {
                float angle = (i + Between(0, 0.8f)) / leaves * Mathf.PI * 2, r = Between(from, to), turn = Between(0, 6.283f), length = Between(0.13f, 0.26f);
                Leaf(cover, light, size, scale, reach, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, turn, length, Color.Lerp(new Color(0.07f, 0.17f, 0.03f), new Color(0.30f, 0.27f, 0.05f), Between(0, 1)));
            }
            return new RingPicture(Keep(cover, size), Keep(light, size), reach);
        }

        private static void Leaf(Color[] cover, Color[] light, int size, float scale, float reach, Vector2 at, float turn, float length, Color tone)
        {
            int middleX = (int)((at.x + reach) / scale), middleY = (int)((at.y + reach) / scale), far = Mathf.CeilToInt(length / scale) + 1;
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            for (int row = Mathf.Max(0, middleY - far); row <= Mathf.Min(size - 1, middleY + far); row++)
                for (int column = Mathf.Max(0, middleX - far); column <= Mathf.Min(size - 1, middleX + far); column++)
                {
                    float x = (column + 0.5f) * scale - reach - at.x, y = (row + 0.5f) * scale - reach - at.y, along = (x * c + y * s) / length, across = Mathf.Abs(y * c - x * s);
                    if (along < -1 || along > 1) continue;
                    float k = Mathf.Clamp01((length * 0.42f * (1 - along * along) - across) / scale + 0.5f);
                    if (k <= 0) continue;
                    int i = row * size + column;
                    // The vein stays darker than the blade.
                    Color blade = tone * (across < scale * 0.7f ? 0.6f : 1); blade.a = 0.92f;
                    cover[i] = Color.Lerp(cover[i], blade, k);
                    light[i] += new Color(tone.r * 0.8f, tone.g * 0.8f, tone.b * 0.8f, 0) * k;
                }
        }

        /// <summary>Written as the eye sees it, because the textures are read as sRGB.</summary>
        private static Texture2D Keep(Color[] linear, int size)
        {
            var dots = new Color32[linear.Length];
            for (int i = 0; i < dots.Length; i++)
            {
                Color c = linear[i];
                dots[i] = new Color(Mathf.Sqrt(Mathf.Clamp01(c.r)), Mathf.Sqrt(Mathf.Clamp01(c.g)), Mathf.Sqrt(Mathf.Clamp01(c.b)), Mathf.Clamp01(c.a));
            }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = "Ring", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(dots);
            t.Apply(true, true);
            return t;
        }
    }
}

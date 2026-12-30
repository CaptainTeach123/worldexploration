#nullable enable
namespace LongNight.Motion
{
    /// <summary>
    /// What the Professor does with her hands: the healing spell, and the change of her aura in both directions. Also
    /// how she stands while she is the shadow of herself. Key times run from 0 to 1 over the whole act, and the lengths
    /// are in shares of the body as in <see cref="SwordBlows"/>. Her belly reaches 0.13 ahead, so no hand goes nearer.
    /// </summary>
    public static class Arts
    {
        public const string Cast = "cast", TurnShadow = "turn_shadow", TurnLight = "turn_light";
        /// <summary>Seconds of each act, as the rules have them.</summary>
        public const float CastSeconds = 0.9f, TurnSeconds = 1.5f;
        /// <summary>The share of the spell at which the light leaves her hands, and that of the change at which the shadow breaks out of her.</summary>
        public const float Leaves = 0.55f, Breaks = 0.52f;

        private static readonly Track Gives = Lay(Give(), CastSeconds), Falls = Lay(Fall(), TurnSeconds), Returns = Lay(Return(), TurnSeconds);
        /// <summary>The stance of the shadow. It goes round for ever.</summary>
        internal static readonly Track Stance = Lay(Lurk(), 4.6f);
        private static Track Lay(Blow b, float seconds) => new Track(b, seconds, 0.1f, 0.1f);

        public static Track? Of(string act) => act switch { Cast => Gives, TurnShadow => Falls, TurnLight => Returns, _ => null };

        /// <summary>Light is gathered in both hands before the breast, taken to the heart, and given away.</summary>
        private static Blow Give()
        {
            var b = new Blow(Cast) { Ease = 0.12f, Settle = 0, Strain = 0.25f }.Stance(-0.075f, 0.02f, -0.1f, 0.075f, -0.03f, 0.25f).Foot(0.42f, false, 0.07f, 0.13f, 0.05f);
            b.At(0).Hips(0, -0.01f, 0).Hip(0.02f, 0.05f).Chest(0.10f, 0.1f).Head(0.20f, 0).Right(0.16f, 0.60f, 0.20f).Aim(0.25f, 0.9f, 0.3f).Left(-0.16f, 0.60f, 0.20f).Elbows(0.4f, 0.4f);
            b.At(0.20f).Hips(0, -0.035f, -0.015f).Hip(0.08f, 0.1f).Chest(0.30f, 0.2f).Head(0.50f, 0.1f).Right(0.075f, 0.63f, 0.25f).Left(-0.055f, 0.61f, 0.25f).Elbows(0.6f, 0.6f);
            b.At(0.38f).Still().Hips(0.01f, -0.045f, -0.03f).Hip(0.06f, 0.15f).Chest(0.16f, 0.35f, -0.04f).Head(0.30f, 0.15f, 0.06f).Right(0.075f, 0.74f, 0.21f).Aim(0.1f, 0.98f, 0.1f).Left(-0.035f, 0.72f, 0.21f).Elbows(0.8f, 0.8f);
            b.At(0.60f).Still().Hips(0, -0.03f, 0.05f).Hip(0.10f, -0.1f).Chest(0.14f, -0.15f, 0.03f).Head(-0.05f, 0, -0.05f).Right(0.13f, 0.83f, 0.42f).Aim(0.35f, 0.85f, 0.4f).Left(-0.15f, 0.80f, 0.40f).Elbows(0.35f, 0.35f);
            b.At(0.80f).Hips(0, -0.02f, 0.04f).Chest(0.08f, -0.05f).Head(0, 0, -0.08f).Right(0.22f, 0.77f, 0.36f).Left(-0.23f, 0.75f, 0.35f);
            b.At(1).Still().Hips(0, -0.01f, 0.02f).Hip(0.03f, 0).Chest(0.05f, 0).Head(0.04f, 0, -0.04f).Right(0.21f, 0.62f, 0.22f).Left(-0.21f, 0.61f, 0.22f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <summary>She doubles over as if something climbed up inside her. It breaks out, throws her open, and what comes down again is no longer she.</summary>
        private static Blow Fall()
        {
            var b = new Blow(TurnShadow) { Ease = 0.10f, Settle = 0, Strain = 1 }.Stance(-0.075f, 0.02f, -0.1f, 0.075f, -0.02f, 0.2f).Foot(0.46f, true, -0.115f, 0.06f, -0.25f).Foot(0.60f, false, 0.125f, -0.05f, 0.35f);
            b.At(0).Hips(0, 0, 0).Chest(0.05f, 0).Head(0.05f, 0).Right(0.19f, 0.55f, 0.10f).Aim(0.2f, -0.3f, 0.9f).Left(-0.19f, 0.55f, 0.10f).Elbows(0.2f, 0.2f);
            b.At(0.09f).Hips(0, 0.005f, -0.02f).Hip(0.02f, 0).Chest(-0.10f, 0.05f).Head(-0.20f, 0.05f).Right(0.12f, 0.66f, 0.22f).Left(-0.12f, 0.65f, 0.22f).Elbows(0.6f, 0.6f);
            b.At(0.24f).Hips(0, -0.07f, -0.06f).Hip(0.30f, 0.05f).Chest(0.85f, 0.08f, 0.05f).Head(1.05f, 0, 0.06f).Right(0.040f, 0.50f, 0.22f).Aim(0.75f, 0.1f, 0.65f).Left(-0.055f, 0.47f, 0.23f).Elbows(0.3f, 0.3f);
            b.At(0.44f).Still().Hips(0.01f, -0.120f, -0.095f).Hip(0.52f, -0.05f).Chest(1.38f, -0.10f, -0.05f).Head(1.50f, -0.05f, -0.08f).Right(0.020f, 0.37f, 0.22f).Left(-0.070f, 0.34f, 0.23f).Elbows(0.15f, 0.15f);
            b.At(0.56f).Hips(0, -0.01f, 0.03f).Hip(-0.02f, 0).Chest(-0.05f, 0, 0.03f).Head(-0.25f, 0, 0.05f).Right(0.26f, 0.80f, 0.20f).Aim(0.65f, 0.75f, 0).Left(-0.27f, 0.82f, 0.18f).Elbows(0.8f, 0.8f);
            b.At(0.68f).Still().Hips(0, 0.022f, 0.055f).Hip(-0.16f, 0.03f).Chest(-0.48f, 0.05f).Head(-0.85f, 0, 0.05f).Right(0.39f, 0.95f, -0.03f).Left(-0.39f, 0.98f, -0.05f).Elbows(1, 1);
            b.At(0.78f).Hips(0, 0.018f, 0.05f).Chest(-0.44f, -0.03f).Head(-0.78f, 0.1f, -0.08f).Right(0.38f, 0.99f, 0.01f).Left(-0.38f, 0.95f, 0);
            Key k = b.At(1); Lurks(k).Still(); return b;
        }

        /// <summary>The shadow leaves with one long breath. She sags, comes to, and puts her hat straight.</summary>
        private static Blow Return()
        {
            var b = new Blow(TurnLight) { Ease = 0.12f, Settle = 0, Strain = 0 }.Stance(-0.115f, 0.06f, -0.25f, 0.125f, -0.05f, 0.35f).Foot(0.50f, true, -0.075f, 0.02f, -0.1f).Foot(0.68f, false, 0.075f, -0.02f, 0.2f);
            Lurks(b.At(0)).Aim(0.2f, -0.2f, 0.95f);
            b.At(0.14f).Hips(0, -0.005f, 0.01f).Hip(0, 0).Chest(-0.12f, 0, 0).Head(-0.42f, 0, 0).Right(0.24f, 0.62f, 0.12f).Left(-0.24f, 0.62f, 0.12f).Elbows(0.7f, 0.7f);
            b.At(0.40f).Still().Hips(0, -0.065f, -0.035f).Hip(0.16f, 0).Chest(0.62f, 0.04f, 0.04f).Head(0.80f, 0.05f, 0.08f).Right(0.13f, 0.46f, 0.24f).Left(-0.13f, 0.45f, 0.25f).Elbows(0.1f, 0.1f);
            b.At(0.50f).Hips(0, -0.060f, -0.03f).Chest(0.56f, 0.02f, 0.02f).Head(0.72f, 0, 0.04f);
            b.At(0.68f).Hips(0.01f, -0.01f, 0).Hip(0.02f, 0).Chest(0.06f, -0.08f, 0.02f).Head(0.16f, 0, 0.10f).Right(0.135f, 0.93f, 0.15f).Aim(0.45f, 0.85f, -0.25f).Left(-0.18f, 0.53f, 0.11f).Elbows(0.9f, 0.1f);
            b.At(0.74f).Still().Head(0.18f, 0, 0.14f).Right(0.125f, 0.94f, 0.145f);
            b.At(0.82f).Still().Chest(0.02f, -0.06f).Head(0, 0, -0.03f).Right(0.135f, 0.965f, 0.135f);
            b.At(1).Still().Hips(0, 0, 0).Hip(0, 0).Chest(0.03f, 0).Head(0, 0).Right(0.20f, 0.58f, 0.11f).Aim(0.2f, -0.1f, 0.95f).Left(-0.19f, 0.54f, 0.09f).Elbows(0.3f, 0.1f);
            return b;
        }

        /// <summary>Bent over what she holds down, the face up and ahead under the brim, and both hands hooked before her.</summary>
        private static Key Lurks(Key k) => k.Hips(0, -0.100f, -0.060f).Hip(0.26f, 0).Chest(0.88f, 0, 0).Head(-0.02f, 0, 0.12f).Right(0.255f, 0.555f, 0.325f).Aim(0.25f, -0.05f, 0.97f).Left(-0.240f, 0.610f, 0.340f).Elbows(1, 1);

        private static Blow Lurk()
        {
            var b = new Blow("lurk") { Settle = 0 }.Stance(-0.115f, 0.06f, -0.25f, 0.125f, -0.05f, 0.35f);
            Lurks(b.At(0)).Still();
            b.At(0.28f).Still().Hips(0.014f, -0.086f, -0.045f).Chest(0.78f, 0.08f, 0.04f).Head(-0.08f, 0.12f, 0.02f).Right(0.265f, 0.625f, 0.300f).Left(-0.225f, 0.560f, 0.365f);
            b.At(0.52f).Still().Hips(-0.004f, -0.106f, -0.060f).Chest(0.93f, 0, 0).Head(0.04f, -0.14f, 0.20f).Right(0.235f, 0.530f, 0.350f).Left(-0.260f, 0.630f, 0.310f);
            b.At(0.76f).Still().Hips(-0.014f, -0.090f, -0.047f).Chest(0.80f, -0.08f, -0.04f).Head(-0.08f, 0.05f, 0.16f).Right(0.240f, 0.590f, 0.345f).Left(-0.250f, 0.575f, 0.325f);
            b.Again(1, 0).Still(); return b;
        }
    }
}

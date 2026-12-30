#nullable enable
namespace LongNight.Motion
{
    /// <summary>What a Veteran does with the launcher that hangs where his left forearm was. The hand is the end of the launcher, without the hook.</summary>
    internal static class HookBlows
    {
        /// <summary>
        /// He stands on guard with the other side ahead, so the shot comes like a blow with the back hand: the heel turns, the
        /// hips and the shoulder follow, and the blade goes back out of the way. Then the kick throws arm and shoulder up and back.
        /// </summary>
        public static Blow Shot()
        {
            var b = new Blow("hook shot") { Settle = 0 }.Stance(RapierBlows.BackX - 0.03f, RapierBlows.BackZ, -0.35f, 0.055f, 0.12f, 0.25f); b.Ease = 0.1f; b.Lands = 1;
            b.At(0).Hips(0, -0.055f, 0).Hip(0.02f, -0.45f).Chest(0.04f, -0.70f).Head(0, 0).Right(0.055f, 0.69f, 0.29f).Aim(-0.05f, 0.12f, 0.99f).Left(-0.17f, 0.60f, 0.02f).Elbows(0.25f, 0.25f);
            b.At(0.30f).Hips(0, -0.075f, -0.015f).Hip(0.02f, -0.25f).Chest(0.02f, -0.45f).Right(0.13f, 0.66f, 0.19f).Aim(0.10f, 0.10f, 0.98f).Left(-0.16f, 0.66f, 0.08f);
            b.At(0.72f).Hips(0, -0.07f, 0.035f).Hip(0.06f, 0.30f).Chest(0.11f, 0.52f, 0.03f).Head(0.05f, 0.05f, 0.10f).Right(0.19f, 0.60f, 0.05f).Aim(0.32f, -0.22f, 0.92f).Left(-0.045f, 0.79f, 0.46f).Elbows(0.3f, 0.35f);
            b.At(0.97f).Still().Hips(0, -0.072f, 0.04f).Chest(0.12f, 0.56f, 0.03f).Left(-0.04f, 0.79f, 0.48f);
            b.At(1.9f).Still().Hips(0, -0.06f, -0.035f).Hip(-0.02f, 0.18f).Chest(-0.10f, 0.26f, -0.02f).Head(0.02f, 0).Left(-0.07f, 0.865f, 0.30f);
            b.At(2.6f).Hips(0, -0.075f, -0.01f).Hip(0.02f, 0.25f).Chest(0.03f, 0.42f).Left(-0.055f, 0.78f, 0.40f);
            b.At(3.0f).Still().Hips(0, -0.075f, -0.015f).Chest(0.02f, 0.42f).Head(0, 0).Left(-0.055f, 0.77f, 0.41f);
            return b;
        }

        /// <summary>The chain snatches the arm out straight, the head comes late, and the rest of him flies behind it.</summary>
        public static Blow Hauled()
        {
            var b = new Blow("hauled") { Settle = 0 }.Stance(-0.07f, 0.10f, 0, 0.09f, -0.16f, 0.7f); b.Ease = 0.08f;
            b.At(0).Hips(0, -0.06f, 0).Hip(0.02f, 0.3f).Chest(-0.04f, 0.45f).Head(0, 0).Right(0.19f, 0.62f, 0.02f).Aim(0.35f, -0.25f, 0.90f).Left(-0.07f, 0.79f, 0.40f).Elbows(0.3f, 0.3f);
            b.At(0.8f).Hips(0, -0.04f, 0.04f).Hip(0.42f, 0.42f).Chest(0.66f, 0.95f, 0.08f).Head(-0.25f, 0.10f).Right(0.24f, 0.60f, -0.10f).Aim(0.50f, -0.10f, 0.85f).Left(-0.03f, 0.80f, 0.62f).Elbows(0.4f, 0.05f);
            b.At(1.9f).Hips(0, 0.01f, 0.03f).Hip(0.60f, 0.40f).Chest(0.98f, 0.90f, 0.10f).Head(0.25f, 0.05f).Right(0.27f, 0.62f, -0.16f).Aim(0.62f, 0.05f, 0.78f);
            b.At(3.0f).Still().Hip(0.52f, 0.36f).Chest(0.86f, 0.85f, 0.08f).Right(0.26f, 0.60f, -0.13f);
            return b;
        }
    }
}

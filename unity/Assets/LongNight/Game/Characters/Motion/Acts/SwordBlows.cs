#nullable enable
namespace LongNight.Motion
{
    /// <summary>
    /// Blows with the arming sword. A person is 1 high here: hips at 0.59, shoulders at 0.80 and 0.12 to each side,
    /// the crown at 1. The arm with the hand reaches 0.32. Every path keeps the blade clear of the one who swings it.
    /// </summary>
    internal static class SwordBlows
    {
        /// <summary>Down from the right shoulder to the left hip, on a step of the right foot.</summary>
        public static Blow ShoulderCut()
        {
            var b = new Blow("sword shoulder cut").Stance(-0.08f, 0.10f, -0.1f, 0.09f, -0.12f, 0.5f).Foot(0.5f, false, 0.09f, 0.17f, 0.1f).Foot(0.5f, true, -0.09f, -0.10f, -0.45f);
            b.At(0).Hips(0, -0.02f, 0).Hip(0, 0.15f).Chest(0.02f, 0.25f).Right(0.10f, 0.72f, 0.15f).Aim(0.1f, 0.75f, 0.6f).Left(-0.15f, 0.68f, 0.14f).Elbows(0.2f, 0.2f);
            b.At(0.55f).Still().Hips(0.02f, -0.025f, -0.05f).Hip(-0.02f, 0.5f).Chest(-0.10f, 0.95f, -0.12f).Right(0.20f, 0.96f, -0.11f).Aim(0.25f, 0.45f, -0.85f).Left(-0.12f, 0.76f, 0.24f).Elbows(0.9f, 0.5f);
            b.At(0.92f).Hips(0.01f, -0.035f, 0.01f).Hip(0, 0.15f).Chest(0.04f, 0.45f, -0.04f).Right(0.24f, 0.90f, 0.09f).Aim(0.75f, 0.62f, 0.1f).Left(-0.18f, 0.68f, 0.16f).Elbows(0.6f, 0.3f);
            b.At(1.35f).Hips(0, -0.055f, 0.05f).Hip(0.06f, -0.2f).Chest(0.22f, -0.22f, 0.06f).Right(0.06f, 0.72f, 0.29f).Aim(-0.05f, 0f, 1).Left(-0.22f, 0.64f, 0.0f).Elbows(0.3f, 0.2f);
            b.At(2.0f).Hips(-0.01f, -0.065f, 0.06f).Hip(0.08f, -0.4f).Chest(0.30f, -0.68f, 0.08f).Right(-0.15f, 0.57f, 0.22f).Aim(-0.88f, -0.32f, 0.32f).Left(-0.22f, 0.62f, -0.10f);
            b.At(2.3f).Still().Hips(-0.01f, -0.06f, 0.055f).Hip(0.06f, -0.45f).Chest(0.28f, -0.82f, 0.08f).Right(-0.20f, 0.55f, 0.14f).Aim(-0.88f, -0.36f, -0.28f);
            b.At(3.0f).Hips(0, -0.03f, 0.02f).Hip(0.02f, -0.2f).Chest(0.10f, -0.4f).Right(-0.10f, 0.62f, 0.20f).Aim(-0.75f, 0.35f, 0.55f).Left(-0.17f, 0.64f, 0.05f);
            return b.Weight(0.045f, 0.06f, 0.02f, 0.18f);
        }

        /// <summary>Level, from far behind the right side.</summary>
        public static Blow WideCut()
        {
            var b = new Blow("sword wide cut").Stance(-0.08f, 0.11f, 0, 0.10f, -0.11f, 0.6f).Foot(0.5f, false, 0.12f, 0.16f, -0.1f).Foot(0.5f, true, -0.09f, -0.08f, -0.6f);
            b.At(0).Hips(0, -0.02f, 0).Hip(0, 0.2f).Chest(0.02f, 0.3f).Right(0.14f, 0.68f, 0.14f).Aim(0.35f, 0.55f, 0.75f).Left(-0.15f, 0.68f, 0.14f).Elbows(0.2f, 0.2f);
            b.At(0.55f).Still().Hips(0.03f, -0.045f, -0.04f).Hip(0, 0.65f).Chest(0.05f, 1.15f, -0.05f).Right(0.27f, 0.73f, -0.12f).Aim(0.42f, 0.18f, -0.9f).Left(-0.08f, 0.74f, 0.24f).Elbows(0.7f, 0.5f);
            b.At(0.92f).Hips(0.01f, -0.05f, 0.01f).Hip(0.02f, 0.2f).Chest(0.10f, 0.55f).Right(0.27f, 0.72f, 0.10f).Aim(0.95f, 0.08f, 0.1f).Left(-0.18f, 0.68f, 0.14f);
            b.At(1.35f).Hips(0, -0.06f, 0.04f).Hip(0.05f, -0.2f).Chest(0.16f, -0.15f, 0.03f).Right(0.08f, 0.70f, 0.29f).Aim(0, -0.04f, 1).Left(-0.24f, 0.66f, -0.02f).Elbows(0.4f, 0.4f);
            b.At(2.0f).Hips(-0.02f, -0.06f, 0.05f).Hip(0.05f, -0.5f).Chest(0.17f, -0.72f, 0.02f).Right(-0.14f, 0.67f, 0.24f).Aim(-0.95f, 0.02f, 0.28f).Left(-0.24f, 0.68f, -0.13f);
            b.At(2.3f).Still().Hip(0.04f, -0.55f).Chest(0.14f, -0.92f).Right(-0.21f, 0.68f, 0.14f).Aim(-0.85f, 0.08f, -0.5f);
            b.At(3.0f).Hips(0, -0.03f, 0.02f).Hip(0.02f, -0.2f).Chest(0.06f, -0.4f).Right(-0.08f, 0.66f, 0.20f).Aim(-0.7f, 0.35f, 0.6f).Left(-0.17f, 0.64f, 0.05f);
            return b.Weight(0.05f, 0.05f, 0.015f, 0.12f);
        }

        /// <summary>Back across from the left, level, as the hand comes home.</summary>
        public static Blow Backhand()
        {
            var b = new Blow("sword backhand").Stance(-0.09f, -0.08f, -0.4f, 0.10f, 0.15f, 0).Foot(0.45f, true, -0.09f, 0.18f, 0.1f).Foot(0.45f, false, 0.11f, -0.08f, 0.6f); b.Ease = 0.1f;
            b.At(0).Hips(-0.01f, -0.045f, 0.03f).Hip(0.05f, -0.4f).Chest(0.18f, -0.75f).Right(-0.18f, 0.62f, 0.16f).Aim(-0.9f, 0, -0.2f).Left(-0.24f, 0.60f, -0.08f).Elbows(0.3f, 0.2f);
            b.At(0.5f).Still().Hips(-0.02f, -0.05f, -0.02f).Hip(0.02f, -0.6f).Chest(0.02f, -1.05f, 0.05f).Right(-0.19f, 0.80f, 0.13f).Aim(-0.62f, 0.35f, -0.72f).Left(-0.25f, 0.56f, -0.10f).Elbows(0.6f, 0.2f);
            b.At(0.92f).Hips(-0.01f, -0.05f, 0.02f).Hip(0.02f, -0.2f).Chest(0.08f, -0.5f).Right(-0.08f, 0.77f, 0.26f).Aim(-0.92f, 0.18f, 0.35f).Left(-0.25f, 0.60f, -0.06f);
            b.At(1.35f).Hips(0, -0.055f, 0.05f).Hip(0.04f, 0.1f).Chest(0.12f, 0.12f, -0.03f).Right(0.10f, 0.74f, 0.31f).Aim(0.02f, 0.02f, 1).Left(-0.20f, 0.62f, 0.06f).Elbows(0.4f, 0.3f);
            b.At(2.0f).Hips(0.02f, -0.05f, 0.05f).Hip(0.02f, 0.4f).Chest(0.08f, 0.68f, -0.05f).Right(0.28f, 0.75f, 0.14f).Aim(0.92f, 0.14f, 0.3f).Left(-0.15f, 0.68f, 0.18f);
            b.At(2.3f).Still().Hip(0, 0.45f).Chest(0.05f, 0.88f, -0.05f).Right(0.31f, 0.77f, 0.03f).Aim(0.85f, 0.25f, -0.48f).Left(-0.13f, 0.70f, 0.22f);
            b.At(3.0f).Hips(0, -0.03f, 0.01f).Hip(0, 0.2f).Chest(0.02f, 0.4f).Right(0.17f, 0.68f, 0.15f).Aim(0.35f, 0.55f, 0.75f).Left(-0.15f, 0.67f, 0.14f);
            return b.Weight(0.035f, 0.055f, 0.01f, 0.12f);
        }

        /// <summary>Up from the left hip and out over the right shoulder.</summary>
        public static Blow RisingCut()
        {
            var b = new Blow("sword rising cut").Stance(-0.09f, -0.08f, -0.4f, 0.10f, 0.15f, 0).Foot(0.45f, true, -0.09f, 0.18f, 0.1f).Foot(0.45f, false, 0.11f, -0.08f, 0.6f); b.Ease = 0.1f;
            b.At(0).Hips(-0.01f, -0.05f, 0.03f).Hip(0.05f, -0.4f).Chest(0.22f, -0.75f).Right(-0.18f, 0.58f, 0.16f).Aim(-0.9f, -0.2f, -0.2f).Left(-0.24f, 0.60f, -0.08f).Elbows(0.2f, 0.2f);
            b.At(0.5f).Still().Hips(-0.02f, -0.09f, 0).Hip(0.12f, -0.6f).Chest(0.36f, -1.0f, 0.1f).Right(-0.20f, 0.50f, 0.15f).Aim(-0.70f, -0.35f, -0.62f).Left(-0.24f, 0.66f, -0.10f);
            b.At(0.92f).Hips(-0.01f, -0.08f, 0.03f).Hip(0.08f, -0.25f).Chest(0.26f, -0.5f, 0.05f).Right(-0.09f, 0.50f, 0.27f).Aim(-0.68f, -0.52f, 0.52f);
            b.At(1.35f).Hips(0, -0.04f, 0.05f).Hip(0, 0.1f).Chest(0.08f, 0.05f, -0.04f).Right(0.09f, 0.68f, 0.32f).Aim(0, 0.12f, 1).Left(-0.22f, 0.62f, 0).Elbows(0.4f, 0.3f);
            b.At(2.0f).Hips(0.02f, -0.01f, 0.04f).Hip(-0.06f, 0.35f).Chest(-0.12f, 0.6f, -0.1f).Right(0.26f, 0.97f, 0.13f).Aim(0.5f, 0.82f, 0.25f).Left(-0.18f, 0.62f, 0.12f).Elbows(0.8f, 0.3f);
            b.At(2.3f).Still().Hip(-0.06f, 0.4f).Chest(-0.14f, 0.75f, -0.1f).Right(0.27f, 1.02f, 0.02f).Aim(0.42f, 0.78f, -0.45f);
            b.At(3.0f).Hips(0, -0.03f, 0.01f).Hip(0, 0.2f).Chest(0.02f, 0.35f).Right(0.17f, 0.74f, 0.14f).Aim(0.3f, 0.75f, 0.55f).Left(-0.15f, 0.67f, 0.14f).Elbows(0.3f, 0.2f);
            return b.Weight(0.02f, 0.06f, 0.01f, 0.12f);
        }

        /// <summary>Overhead in both hands, with the whole weight behind it.</summary>
        public static Blow Cleave()
        {
            var b = new Blow("sword cleave").Stance(-0.09f, 0.12f, -0.05f, 0.10f, -0.13f, 0.5f).Foot(0.12f, false, 0.11f, -0.18f, 0.55f).Foot(0.5f, false, 0.09f, 0.22f, 0.05f).Foot(0.92f, true, -0.10f, -0.14f, -0.5f);
            b.Ease = 0.16f; b.Strain = 0.6f;
            b.At(0).Hips(0, -0.025f, 0).Hip(0, 0.15f).Chest(0.02f, 0.2f).Right(0.07f, 0.70f, 0.17f).Aim(0, 0.75f, 0.65f).Both(-0.08f).Elbows(0.2f, 0.2f);
            b.At(0.25f).Hips(0.01f, -0.055f, -0.02f).Hip(0.04f, 0.25f).Chest(0.10f, 0.35f).Right(0.14f, 0.70f, 0.13f).Aim(0.15f, 0.9f, 0.3f).Elbows(0.3f, 0.3f);
            b.At(0.62f).Hips(0.01f, 0.0f, -0.07f).Hip(-0.10f, 0.3f).Chest(-0.30f, 0.35f, -0.04f).Right(0.09f, 1.07f, 0.02f).Aim(0.12f, 0.45f, -0.88f).Elbows(1, 1);
            b.At(0.80f).Still().Hips(0.01f, 0.01f, -0.085f).Hip(-0.12f, 0.3f).Chest(-0.38f, 0.32f, -0.04f).Right(0.08f, 1.09f, -0.01f).Aim(0.12f, 0.18f, -0.97f);
            b.At(0.94f).Hips(0, -0.02f, 0.0f).Hip(0, 0.1f).Chest(0.02f, 0.12f).Right(0.05f, 1.06f, 0.17f).Aim(0.03f, 0.98f, 0.15f).Elbows(0.7f, 0.7f);
            b.At(1.4f).Hips(0, -0.09f, 0.08f).Hip(0.16f, -0.05f).Chest(0.46f, -0.08f).Right(0.02f, 0.70f, 0.33f).Aim(0, -0.10f, 0.99f).Elbows(0.3f, 0.3f);
            b.At(2.0f).Hips(0, -0.125f, 0.085f).Hip(0.22f, -0.1f).Chest(0.66f, -0.12f).Right(0.0f, 0.50f, 0.30f).Aim(-0.02f, -0.50f, 0.86f).Elbows(0.1f, 0.1f);
            b.At(2.28f).Still().Hips(0, -0.13f, 0.08f).Chest(0.70f, -0.12f).Right(0.0f, 0.47f, 0.28f).Aim(-0.03f, -0.52f, 0.85f);
            b.At(3.0f).Hips(0, -0.05f, 0.03f).Hip(0.05f, 0).Chest(0.20f, 0.05f).Right(0.05f, 0.60f, 0.22f).Aim(-0.05f, 0.35f, 0.93f).Elbows(0.2f, 0.2f);
            return b.Weight(0.07f, 0.09f, 0.03f, 0.1f);
        }

        /// <summary>A half turn of the whole body, low and level, in both hands.</summary>
        public static Blow Reap()
        {
            var b = new Blow("sword reap").Stance(-0.09f, 0.12f, 0, 0.10f, -0.13f, 0.6f).Foot(0.12f, false, 0.13f, -0.16f, 0.8f).Foot(0.5f, false, 0.12f, 0.20f, -0.2f).Foot(0.92f, true, -0.12f, -0.10f, -0.8f);
            b.Ease = 0.16f; b.Strain = 0.6f;
            b.At(0).Hips(0, -0.025f, 0).Hip(0, 0.2f).Chest(0.02f, 0.25f).Right(0.09f, 0.69f, 0.17f).Aim(0.1f, 0.75f, 0.65f).Both(-0.08f).Elbows(0.2f, 0.2f);
            b.At(0.6f).Hips(0.04f, -0.08f, -0.05f).Hip(0.04f, 0.75f).Chest(0.14f, 1.3f, -0.08f).Right(0.25f, 0.68f, -0.13f).Aim(0.30f, 0.28f, -0.9f).Elbows(0.7f, 0.2f);
            b.At(0.80f).Still().Hips(0.045f, -0.09f, -0.06f).Hip(0.04f, 0.82f).Chest(0.16f, 1.42f, -0.08f).Right(0.24f, 0.69f, -0.17f).Aim(0.10f, 0.25f, -0.96f);
            b.At(0.94f).Hips(0.02f, -0.09f, 0).Hip(0.05f, 0.35f).Chest(0.18f, 0.75f).Right(0.27f, 0.67f, 0.08f).Aim(0.95f, 0.02f, 0.12f).Elbows(0.5f, 0.3f);
            b.At(1.4f).Hips(0, -0.095f, 0.05f).Hip(0.08f, -0.2f).Chest(0.24f, -0.1f, 0.05f).Right(0.06f, 0.66f, 0.31f).Aim(-0.05f, -0.06f, 1).Elbows(0.4f, 0.4f);
            b.At(2.0f).Hips(-0.03f, -0.09f, 0.05f).Hip(0.06f, -0.65f).Chest(0.22f, -0.95f, 0.05f).Right(-0.16f, 0.68f, 0.21f).Aim(-0.95f, 0.05f, 0.05f).Elbows(0.4f, 0.4f);
            b.At(2.28f).Still().Hip(0.05f, -0.7f).Chest(0.18f, -1.15f).Right(-0.22f, 0.71f, 0.10f).Aim(-0.72f, 0.18f, -0.68f);
            b.At(3.0f).Hips(0, -0.05f, 0.03f).Hip(0.03f, -0.2f).Chest(0.10f, -0.4f).Right(-0.05f, 0.66f, 0.21f).Aim(-0.6f, 0.5f, 0.65f).Elbows(0.2f, 0.2f);
            return b.Weight(0.07f, 0.06f, 0.02f, 0.05f);
        }
    }
}

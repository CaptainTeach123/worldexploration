#nullable enable
namespace LongNight.Motion
{
    /// <summary>Quick work with the long knife, close to the body and always on the move. See <see cref="SwordBlows"/> for the scale.</summary>
    internal static class KnifeBlows
    {
        public static Blow Slash()
        {
            var b = new Blow("knife slash").Stance(-0.08f, 0.10f, 0, 0.09f, -0.11f, 0.5f).Foot(0.3f, false, 0.09f, 0.16f, 0.05f).Foot(0.4f, true, -0.09f, -0.10f, -0.5f); b.Ease = 0.08f;
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.2f).Chest(0.08f, 0.3f).Right(0.12f, 0.72f, 0.14f).Aim(0.1f, 0.6f, 0.75f).Left(-0.13f, 0.72f, 0.17f).Elbows(0.3f, 0.3f);
            b.At(0.55f).Still().Hips(0.02f, -0.05f, -0.03f).Hip(0, 0.5f).Chest(0.02f, 0.9f, -0.08f).Right(0.26f, 0.84f, -0.05f).Aim(0.62f, 0.45f, -0.6f).Left(-0.12f, 0.74f, 0.20f).Elbows(0.8f, 0.4f);
            b.At(1.35f).Hips(0, -0.07f, 0.05f).Hip(0.08f, -0.15f).Chest(0.24f, -0.2f, 0.04f).Right(0.03f, 0.72f, 0.31f).Aim(-0.1f, 0, 1).Left(-0.18f, 0.70f, 0.06f).Elbows(0.3f, 0.3f);
            b.At(2.1f).Hips(-0.01f, -0.07f, 0.05f).Hip(0.08f, -0.4f).Chest(0.26f, -0.75f, 0.06f).Right(-0.19f, 0.63f, 0.20f).Aim(-0.95f, -0.12f, 0.2f).Left(-0.21f, 0.68f, -0.05f);
            b.At(2.4f).Still().Chest(0.24f, -0.85f, 0.06f).Right(-0.22f, 0.62f, 0.14f).Aim(-0.95f, -0.15f, -0.25f);
            b.At(3.0f).Hips(0, -0.05f, 0.02f).Hip(0.04f, -0.2f).Chest(0.14f, -0.4f).Right(-0.10f, 0.67f, 0.20f).Aim(-0.7f, 0.3f, 0.65f).Left(-0.18f, 0.68f, 0.08f);
            return b.Weight(0.04f, 0.06f, 0.02f, 0.2f);
        }

        public static Blow Jab()
        {
            var b = new Blow("knife jab").Stance(-0.08f, 0.10f, 0, 0.09f, -0.11f, 0.5f).Foot(0.25f, false, 0.07f, 0.20f, 0.05f).Foot(0.4f, true, -0.09f, -0.10f, -0.6f); b.Ease = 0.08f;
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.25f).Chest(0.08f, 0.35f).Right(0.13f, 0.68f, 0.12f).Aim(0, 0.35f, 0.94f).Left(-0.13f, 0.72f, 0.17f).Elbows(0.2f, 0.3f);
            b.At(0.55f).Still().Hips(0.01f, -0.06f, -0.04f).Hip(0.02f, 0.6f).Chest(0.10f, 0.95f, -0.04f).Right(0.21f, 0.66f, -0.09f).Aim(-0.12f, 0.12f, 0.98f).Left(-0.09f, 0.75f, 0.24f).Elbows(0.3f, 0.4f);
            b.At(0.95f).Hips(0, -0.07f, 0.01f).Hip(0.06f, 0.2f).Chest(0.18f, 0.3f).Right(0.16f, 0.68f, 0.04f).Aim(-0.08f, 0.08f, 1).Left(-0.13f, 0.70f, 0.14f);
            b.At(1.35f).Hips(0, -0.09f, 0.08f).Hip(0.12f, -0.4f).Chest(0.30f, -0.65f, 0.04f).Right(0.03f, 0.74f, 0.38f).Aim(-0.02f, 0.03f, 1).Left(-0.18f, 0.62f, -0.08f).Elbows(0.3f, 0.2f);
            b.At(1.8f).Still().Hips(0, -0.09f, 0.085f).Chest(0.31f, -0.68f, 0.04f).Right(0.02f, 0.74f, 0.385f);
            b.At(2.5f).Hips(0, -0.06f, 0.03f).Hip(0.05f, 0).Chest(0.14f, 0.05f).Right(0.12f, 0.69f, 0.18f).Aim(0, 0.25f, 0.97f).Left(-0.15f, 0.70f, 0.12f);
            b.At(3.0f).Still().Hips(0, -0.045f, 0).Hip(0.02f, 0.2f).Chest(0.08f, 0.3f).Right(0.12f, 0.70f, 0.14f).Aim(0, 0.45f, 0.9f);
            return b.Weight(0.04f, 0.09f, 0.03f, 0.15f);
        }

        public static Blow Rip()
        {
            var b = new Blow("knife rip").Stance(-0.09f, -0.08f, -0.4f, 0.09f, 0.15f, 0).Foot(0.3f, true, -0.09f, 0.18f, 0.1f).Foot(0.4f, false, 0.10f, -0.08f, 0.6f); b.Ease = 0.08f;
            b.At(0).Hips(-0.01f, -0.06f, 0.03f).Hip(0.06f, -0.4f).Chest(0.22f, -0.75f).Right(-0.19f, 0.62f, 0.17f).Aim(-0.95f, -0.1f, -0.1f).Left(-0.21f, 0.66f, -0.05f).Elbows(0.3f, 0.2f);
            b.At(0.5f).Still().Hips(-0.02f, -0.09f, 0).Hip(0.10f, -0.55f).Chest(0.30f, -1.0f, 0.08f).Right(-0.23f, 0.55f, 0.15f).Aim(-0.85f, -0.35f, -0.3f).Left(-0.22f, 0.68f, -0.08f);
            b.At(1.35f).Hips(0, -0.05f, 0.06f).Hip(0.02f, 0.1f).Chest(0.12f, 0.1f, -0.03f).Right(0.09f, 0.75f, 0.33f).Aim(0.05f, 0.25f, 0.97f).Left(-0.18f, 0.66f, 0.05f).Elbows(0.5f, 0.3f);
            b.At(2.1f).Hips(0.02f, -0.02f, 0.05f).Hip(-0.02f, 0.4f).Chest(-0.05f, 0.7f, -0.08f).Right(0.27f, 0.93f, 0.12f).Aim(0.7f, 0.6f, 0.2f).Left(-0.14f, 0.70f, 0.18f).Elbows(0.8f, 0.3f);
            b.At(2.4f).Still().Chest(-0.06f, 0.8f, -0.08f).Right(0.28f, 0.95f, 0.04f).Aim(0.72f, 0.55f, -0.3f);
            b.At(3.0f).Hips(0, -0.045f, 0.01f).Hip(0.02f, 0.2f).Chest(0.06f, 0.35f).Right(0.15f, 0.74f, 0.14f).Aim(0.25f, 0.6f, 0.7f).Left(-0.14f, 0.70f, 0.15f).Elbows(0.3f, 0.3f);
            return b.Weight(0.02f, 0.06f, 0.01f, 0.15f);
        }

        /// <summary>Both hands on the hilt, down from above, and the whole body after it.</summary>
        public static Blow Plunge()
        {
            var b = new Blow("knife plunge").Stance(-0.08f, 0.11f, 0, 0.10f, -0.13f, 0.5f).Foot(0.10f, false, 0.10f, -0.18f, 0.6f).Foot(0.5f, false, 0.08f, 0.24f, 0.05f).Foot(0.92f, true, -0.09f, -0.15f, -0.5f); b.Ease = 0.14f; b.Strain = 0.5f;
            b.At(0).Hips(0, -0.05f, 0).Hip(0.02f, 0.2f).Chest(0.08f, 0.25f).Right(0.09f, 0.72f, 0.17f).Aim(0, 0.6f, 0.8f).Both(-0.05f).Elbows(0.3f, 0.3f);
            b.At(0.7f).Still().Hips(0.01f, 0.005f, -0.08f).Hip(-0.10f, 0.35f).Chest(-0.28f, 0.45f, -0.05f).Right(0.09f, 1.05f, 0.07f).Aim(0, 0.12f, 0.99f).Elbows(1, 1);
            b.At(0.94f).Hips(0, -0.04f, 0.02f).Hip(0.02f, 0.1f).Chest(0.10f, 0.15f).Right(0.06f, 0.98f, 0.22f).Aim(0, -0.35f, 0.94f).Elbows(0.8f, 0.8f);
            b.At(1.4f).Hips(0, -0.12f, 0.09f).Hip(0.20f, -0.05f).Chest(0.56f, -0.08f).Right(0.03f, 0.68f, 0.36f).Aim(0, -0.55f, 0.84f).Elbows(0.4f, 0.4f);
            b.At(2.0f).Still().Hips(0, -0.15f, 0.09f).Hip(0.26f, -0.08f).Chest(0.72f, -0.10f).Right(0.02f, 0.52f, 0.35f).Aim(0, -0.66f, 0.75f);
            b.At(3.0f).Hips(0, -0.06f, 0.03f).Hip(0.06f, 0).Chest(0.20f, 0.1f).Right(0.07f, 0.64f, 0.23f).Aim(0, 0.2f, 0.98f).Elbows(0.3f, 0.3f);
            return b.Weight(0.05f, 0.09f, 0.03f, 0.1f);
        }
    }
}

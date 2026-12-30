#nullable enable
namespace LongNight.Motion
{
    /// <summary>Blows with the woodsman's axe: slower to rise than the sword, and all weight once they fall. See <see cref="SwordBlows"/> for the scale.</summary>
    internal static class AxeBlows
    {
        public static Blow Hew()
        {
            var b = new Blow("axe hew").Stance(-0.09f, 0.11f, 0, 0.10f, -0.12f, 0.5f).Foot(0.55f, false, 0.10f, 0.18f, 0.05f).Foot(0.7f, true, -0.10f, -0.10f, -0.5f); b.Ease = 0.14f; b.Strain = 0.3f;
            b.At(0).Hips(0, -0.03f, 0).Hip(0, 0.2f).Chest(0.04f, 0.3f).Right(0.12f, 0.68f, 0.15f).Aim(0.15f, 0.85f, 0.45f).Left(-0.14f, 0.67f, 0.15f).Elbows(0.2f, 0.2f);
            b.At(0.62f).Still().Hips(0.03f, -0.015f, -0.07f).Hip(-0.06f, 0.6f).Chest(-0.20f, 1.05f, -0.16f).Right(0.21f, 1.02f, -0.09f).Aim(0.20f, 0.62f, -0.75f).Left(-0.10f, 0.78f, 0.25f).Elbows(1, 0.6f);
            b.At(0.95f).Hips(0.01f, -0.04f, 0.01f).Hip(0, 0.2f).Chest(0.06f, 0.5f, -0.06f).Right(0.24f, 0.97f, 0.11f).Aim(0.52f, 0.82f, 0.2f).Left(-0.18f, 0.70f, 0.12f).Elbows(0.7f, 0.3f);
            b.At(1.4f).Hips(0, -0.09f, 0.07f).Hip(0.12f, -0.2f).Chest(0.36f, -0.25f, 0.08f).Right(0.04f, 0.68f, 0.31f).Aim(-0.12f, -0.08f, 0.98f).Left(-0.23f, 0.62f, -0.04f).Elbows(0.2f, 0.2f);
            b.At(2.0f).Hips(-0.01f, -0.12f, 0.08f).Hip(0.16f, -0.45f).Chest(0.52f, -0.62f, 0.1f).Right(-0.13f, 0.48f, 0.25f).Aim(-0.72f, -0.52f, 0.45f).Left(-0.23f, 0.60f, -0.12f);
            b.At(2.32f).Still().Hips(-0.01f, -0.12f, 0.075f).Chest(0.54f, -0.74f, 0.1f).Right(-0.18f, 0.45f, 0.20f).Aim(-0.84f, -0.5f, 0.1f);
            b.At(3.0f).Hips(0, -0.05f, 0.03f).Hip(0.04f, -0.2f).Chest(0.18f, -0.35f).Right(-0.07f, 0.58f, 0.21f).Aim(-0.7f, 0.25f, 0.65f).Left(-0.17f, 0.64f, 0.04f);
            return b.Weight(0.05f, 0.07f, 0.03f, 0.15f);
        }

        /// <summary>From the side into the waist, as into a trunk.</summary>
        public static Blow Fell()
        {
            var b = new Blow("axe fell").Stance(-0.10f, 0.12f, 0.1f, 0.11f, -0.11f, 0.7f).Foot(0.6f, true, -0.11f, 0.15f, -0.4f).Foot(0.75f, false, 0.12f, -0.04f, 0.2f); b.Ease = 0.14f; b.Strain = 0.3f;
            b.At(0).Hips(0, -0.03f, 0).Hip(0, 0.2f).Chest(0.04f, 0.3f).Right(0.13f, 0.66f, 0.15f).Aim(0.35f, 0.75f, 0.55f).Both(-0.18f).Elbows(0.2f, 0.2f);
            b.At(0.62f).Still().Hips(0.04f, -0.05f, -0.05f).Hip(0, 0.8f).Chest(0.02f, 1.35f, -0.1f).Right(0.26f, 0.79f, -0.14f).Aim(0.45f, 0.5f, -0.74f).Elbows(0.9f, 0.4f);
            b.At(0.95f).Hips(0.02f, -0.07f, 0).Hip(0.04f, 0.3f).Chest(0.14f, 0.65f).Right(0.27f, 0.72f, 0.09f).Aim(0.95f, 0.2f, 0.15f).Elbows(0.5f, 0.3f);
            b.At(1.4f).Hips(0, -0.09f, 0.05f).Hip(0.08f, -0.15f).Chest(0.26f, -0.12f, 0.04f).Right(0.07f, 0.63f, 0.31f).Aim(0, -0.08f, 1).Elbows(0.3f, 0.3f);
            b.At(2.0f).Hips(-0.03f, -0.09f, 0.05f).Hip(0.08f, -0.6f).Chest(0.26f, -0.85f, 0.05f).Right(-0.15f, 0.61f, 0.22f).Aim(-0.94f, -0.08f, 0.2f);
            b.At(2.32f).Still().Hip(0.06f, -0.65f).Chest(0.22f, -1.02f).Right(-0.21f, 0.63f, 0.12f).Aim(-0.82f, 0.05f, -0.55f);
            b.At(3.0f).Hips(0, -0.05f, 0.03f).Hip(0.03f, -0.2f).Chest(0.10f, -0.35f).Right(-0.05f, 0.62f, 0.21f).Aim(-0.6f, 0.45f, 0.65f);
            return b.Weight(0.06f, 0.06f, 0.02f, 0.08f);
        }

        public static Blow Return()
        {
            var b = new Blow("axe return").Stance(-0.10f, -0.08f, -0.4f, 0.10f, 0.16f, 0).Foot(0.5f, true, -0.10f, 0.18f, 0.1f).Foot(0.65f, false, 0.11f, -0.08f, 0.6f); b.Ease = 0.13f; b.Strain = 0.3f;
            b.At(0).Hips(-0.01f, -0.09f, 0.05f).Hip(0.1f, -0.45f).Chest(0.36f, -0.75f).Right(-0.18f, 0.55f, 0.17f).Aim(-0.9f, -0.25f, -0.05f).Both(-0.18f).Elbows(0.3f, 0.2f);
            b.At(0.58f).Still().Hips(-0.035f, -0.05f, -0.03f).Hip(0, -0.7f).Chest(0.0f, -1.15f, 0.1f).Right(-0.18f, 0.84f, 0.12f).Aim(-0.55f, 0.58f, -0.6f).Elbows(0.6f, 0.8f);
            b.At(0.95f).Hips(-0.01f, -0.06f, 0.02f).Hip(0.04f, -0.25f).Chest(0.10f, -0.5f).Right(-0.07f, 0.78f, 0.27f).Aim(-0.85f, 0.35f, 0.4f).Elbows(0.4f, 0.5f);
            b.At(1.4f).Hips(0, -0.085f, 0.06f).Hip(0.08f, 0.1f).Chest(0.24f, 0.15f, -0.05f).Right(0.11f, 0.68f, 0.30f).Aim(0.05f, -0.05f, 1).Elbows(0.3f, 0.3f);
            b.At(2.0f).Hips(0.03f, -0.08f, 0.05f).Hip(0.06f, 0.5f).Chest(0.20f, 0.75f, -0.06f).Right(0.27f, 0.64f, 0.15f).Aim(0.94f, -0.12f, 0.3f);
            b.At(2.32f).Still().Hip(0.04f, 0.55f).Chest(0.16f, 0.92f, -0.06f).Right(0.30f, 0.65f, 0.05f).Aim(0.95f, 0.05f, -0.32f);
            b.At(3.0f).Hips(0, -0.04f, 0.01f).Hip(0, 0.2f).Chest(0.06f, 0.4f).Right(0.16f, 0.66f, 0.15f).Aim(0.4f, 0.65f, 0.65f);
            return b.Weight(0.05f, 0.06f, 0.02f, 0.1f);
        }

        /// <summary>The axe goes all the way round behind the back and comes down with both feet under it.</summary>
        public static Blow Split()
        {
            var b = new Blow("axe split").Stance(-0.10f, 0.12f, 0, 0.11f, -0.13f, 0.5f).Foot(0.10f, false, 0.12f, -0.20f, 0.6f).Foot(0.5f, false, 0.12f, 0.20f, 0.1f).Foot(0.92f, true, -0.12f, 0.02f, -0.2f);
            b.Ease = 0.18f; b.Strain = 1;
            b.At(0).Hips(0, -0.03f, 0).Hip(0, 0.15f).Chest(0.05f, 0.2f).Right(0.09f, 0.66f, 0.18f).Aim(0, 0.8f, 0.6f).Both(-0.18f).Elbows(0.2f, 0.2f);
            b.At(0.28f).Hips(0.02f, -0.09f, 0).Hip(0.1f, 0.35f).Chest(0.22f, 0.55f).Right(0.20f, 0.60f, 0.12f).Aim(0.55f, 0.35f, 0.6f).Elbows(0.3f, 0.2f);
            b.At(0.62f).Hips(0.01f, 0.01f, -0.09f).Hip(-0.14f, 0.3f).Chest(-0.40f, 0.35f, -0.05f).Right(0.09f, 1.09f, 0.0f).Aim(0.12f, 0.35f, -0.92f).Both(-0.2f).Elbows(1, 1);
            b.At(0.82f).Still().Hips(0.01f, 0.02f, -0.105f).Hip(-0.17f, 0.28f).Chest(-0.50f, 0.3f, -0.05f).Right(0.08f, 1.10f, -0.05f).Aim(0.10f, -0.12f, -0.99f);
            b.At(0.94f).Hips(0, 0, 0.0f).Hip(0, 0.1f).Chest(0, 0.1f).Right(0.05f, 1.08f, 0.16f).Aim(0.02f, 0.98f, 0.12f).Elbows(0.7f, 0.7f);
            b.At(1.4f).Hips(0, -0.12f, 0.08f).Hip(0.22f, 0).Chest(0.62f, -0.05f).Right(0.02f, 0.63f, 0.34f).Aim(0, -0.22f, 0.97f).Elbows(0.3f, 0.3f);
            b.At(2.0f).Hips(0, -0.18f, 0.07f).Hip(0.32f, -0.05f).Chest(0.88f, -0.08f).Right(0.0f, 0.38f, 0.32f).Aim(0, -0.55f, 0.84f).Elbows(0.1f, 0.1f);
            b.At(2.35f).Still().Hips(0, -0.18f, 0.065f).Chest(0.90f, -0.08f).Right(0.0f, 0.36f, 0.31f).Aim(0, -0.55f, 0.84f);
            b.At(3.0f).Hips(0, -0.07f, 0.03f).Hip(0.08f, 0).Chest(0.28f, 0.05f).Right(0.04f, 0.54f, 0.25f).Aim(-0.05f, 0.15f, 0.98f).Elbows(0.2f, 0.2f);
            return b.Weight(0.08f, 0.10f, 0.03f, 0.1f);
        }

        /// <summary>A long low circle that takes everything in front with it.</summary>
        public static Blow Harvest()
        {
            var b = new Blow("axe harvest").Stance(-0.10f, 0.12f, 0, 0.11f, -0.13f, 0.6f).Foot(0.10f, false, 0.14f, -0.15f, 0.9f).Foot(0.5f, false, 0.13f, 0.20f, -0.2f).Foot(0.92f, true, -0.13f, -0.08f, -0.8f);
            b.Ease = 0.18f; b.Strain = 1;
            b.At(0).Hips(0, -0.03f, 0).Hip(0, 0.2f).Chest(0.05f, 0.25f).Right(0.10f, 0.66f, 0.17f).Aim(0.1f, 0.8f, 0.6f).Both(-0.18f).Elbows(0.2f, 0.2f);
            b.At(0.6f).Hips(0.05f, -0.10f, -0.05f).Hip(0.06f, 0.85f).Chest(0.20f, 1.4f, -0.12f).Right(0.25f, 0.62f, -0.15f).Aim(0.30f, 0.15f, -0.94f).Elbows(0.7f, 0.2f);
            b.At(0.82f).Still().Hips(0.055f, -0.11f, -0.06f).Hip(0.06f, 0.92f).Chest(0.22f, 1.5f, -0.12f).Right(0.23f, 0.63f, -0.19f).Aim(0.05f, 0.12f, -0.99f);
            b.At(0.94f).Hips(0.02f, -0.11f, 0).Hip(0.08f, 0.4f).Chest(0.24f, 0.8f).Right(0.28f, 0.60f, 0.08f).Aim(0.97f, 0, 0.15f).Elbows(0.4f, 0.3f);
            b.At(1.4f).Hips(0, -0.12f, 0.06f).Hip(0.12f, -0.2f).Chest(0.34f, -0.1f, 0.05f).Right(0.05f, 0.58f, 0.32f).Aim(-0.05f, -0.10f, 1).Elbows(0.3f, 0.3f);
            b.At(2.0f).Hips(-0.03f, -0.11f, 0.05f).Hip(0.10f, -0.7f).Chest(0.30f, -1.0f, 0.06f).Right(-0.17f, 0.62f, 0.21f).Aim(-0.96f, 0.05f, 0.05f);
            b.At(2.35f).Still().Hip(0.08f, -0.78f).Chest(0.24f, -1.22f).Right(-0.22f, 0.67f, 0.10f).Aim(-0.70f, 0.22f, -0.68f);
            b.At(3.0f).Hips(0, -0.05f, 0.03f).Hip(0.04f, -0.2f).Chest(0.12f, -0.4f).Right(-0.05f, 0.62f, 0.21f).Aim(-0.6f, 0.45f, 0.65f);
            return b.Weight(0.07f, 0.07f, 0.02f, 0.04f);
        }
    }
}

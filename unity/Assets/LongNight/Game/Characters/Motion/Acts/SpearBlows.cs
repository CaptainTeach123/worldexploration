#nullable enable
namespace LongNight.Motion
{
    /// <summary>
    /// The boar spear, held in both hands and sent home by one. The shaft runs past the right side of the body, and the left hand lets
    /// it slide. See <see cref="SwordBlows"/> for the scale.
    /// </summary>
    internal static class SpearBlows
    {
        private static Blow Thrust(string name, float from, float to, float up, bool leadLeft)
        {
            var b = new Blow(name);
            if (leadLeft) b.Stance(-0.09f, 0.12f, 0, 0.11f, -0.13f, 0.7f).Foot(0.45f, true, -0.08f, 0.24f, 0).Foot(1.2f, false, 0.11f, -0.06f, 0.7f);
            else b.Stance(-0.08f, 0.14f, 0, 0.11f, -0.10f, 0.7f).Foot(0.4f, true, -0.08f, 0.26f, 0).Foot(1.2f, false, 0.11f, -0.04f, 0.7f);
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.62f).Chest(0.06f, 0.92f).Right(0.15f, from + 0.02f, 0.02f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f).Elbows(0.4f, 0.1f);
            b.At(0.6f).Still().Hips(0.01f, -0.07f, -0.075f).Hip(0.02f, 0.65f).Chest(0.02f, 1.05f, -0.06f).Right(0.19f, from, -0.16f).Aim(-0.10f, up * 0.4f, 0.99f).Both(0.55f).Elbows(0.6f, 0.2f);
            b.At(1.0f).Hips(0, -0.09f, 0.02f).Hip(0.06f, 0.45f).Chest(0.14f, 0.55f).Right(0.175f, Turn.Mix(from, to, 0.55f), 0.05f).Aim(-0.08f, up * 0.8f, 0.99f).Both(0.36f);
            b.At(1.4f).Hips(0, -0.105f, 0.09f).Hip(0.10f, -0.15f).Chest(0.26f, -0.05f, 0.03f).Right(0.155f, to - 0.05f, 0.31f).Aim(-0.09f, up, 0.99f).Left(-0.13f, 0.60f, 0.19f).Elbows(0.25f, 0.3f);
            b.At(1.9f).Still().Hips(0, -0.11f, 0.10f).Hip(0.10f, -0.22f).Chest(0.28f, -0.14f, 0.03f).Right(0.155f, to - 0.05f, 0.335f).Left(-0.17f, 0.62f, 0.13f);
            b.At(2.55f).Hips(0, -0.07f, 0.02f).Hip(0.04f, 0.5f).Chest(0.12f, 0.75f).Right(0.16f, from + 0.01f, 0.02f).Aim(-0.09f, 0.06f, 0.99f).Both(0.42f);
            b.At(3.0f).Still().Hips(0, -0.045f, 0).Hip(0.02f, 0.62f).Chest(0.06f, 0.92f).Right(0.15f, from + 0.02f, 0.01f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f);
            return b.Weight(0.05f, 0.08f, 0.035f, 0.1f);
        }

        public static Blow Mid() => Thrust("spear thrust", 0.60f, 0.70f, 0.02f, true);
        /// <summary>At the throat of something taller.</summary>
        public static Blow High() => Thrust("spear high thrust", 0.63f, 0.80f, 0.16f, true);
        public static Blow Again() => Thrust("spear second thrust", 0.62f, 0.74f, 0.04f, false);
        public static Blow Low() => Thrust("spear low thrust", 0.64f, 0.62f, -0.14f, false);

        /// <summary>Everything into one long lunge. The left hand lets go, and the spear flies as far as one arm and the whole body can send it.</summary>
        public static Blow Lunge()
        {
            var b = new Blow("spear lunge").Stance(-0.09f, 0.13f, 0, 0.12f, -0.14f, 0.8f).Foot(0.10f, false, 0.13f, -0.22f, 0.9f).Foot(0.5f, true, -0.07f, 0.32f, 0).Foot(1.5f, false, 0.12f, -0.18f, 0.7f); b.Ease = 0.16f; b.Strain = 0.8f;
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.62f).Chest(0.06f, 0.92f).Right(0.15f, 0.62f, 0.02f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f).Elbows(0.4f, 0.1f);
            b.At(0.62f).Hips(0.02f, -0.12f, -0.12f).Hip(0.02f, 0.8f).Chest(0.02f, 1.2f, -0.12f).Right(0.20f, 0.60f, -0.18f).Aim(-0.08f, 0.02f, 1).Both(0.62f).Elbows(0.7f, 0.2f);
            b.At(0.80f).Still().Hips(0.02f, -0.13f, -0.135f).Hip(0.02f, 0.85f).Chest(0.0f, 1.28f, -0.14f).Right(0.20f, 0.60f, -0.20f).Both(0.62f);
            b.At(1.05f).Hips(0, -0.12f, 0.02f).Hip(0.08f, 0.5f).Chest(0.18f, 0.6f).Right(0.18f, 0.65f, 0.05f).Aim(-0.06f, 0.03f, 1).Both(0.40f);
            b.At(1.4f).Hips(0, -0.15f, 0.12f).Hip(0.14f, -0.25f).Chest(0.36f, -0.30f, 0.04f).Right(0.16f, 0.60f, 0.38f).Aim(-0.09f, 0.05f, 1).Left(-0.20f, 0.60f, 0.10f).Elbows(0.2f, 0.4f);
            b.At(2.0f).Still().Hips(0, -0.165f, 0.13f).Hip(0.15f, -0.4f).Chest(0.38f, -0.50f, 0.06f).Right(0.16f, 0.59f, 0.41f).Left(-0.30f, 0.62f, -0.14f);
            b.At(2.6f).Hips(0, -0.10f, 0.04f).Hip(0.06f, 0.35f).Chest(0.18f, 0.45f).Right(0.16f, 0.62f, 0.04f).Aim(-0.09f, 0.06f, 0.99f).Both(0.42f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, 0.62f).Chest(0.06f, 0.92f).Right(0.15f, 0.62f, 0.01f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f);
            return b.Weight(0.05f, 0.10f, 0.03f, 0.05f);
        }

        /// <summary>From over the shoulder down into what lies before the feet.</summary>
        public static Blow Pin()
        {
            var b = new Blow("spear pin").Stance(-0.09f, 0.13f, 0, 0.12f, -0.14f, 0.8f).Foot(0.10f, false, 0.13f, -0.20f, 0.9f).Foot(0.5f, true, -0.08f, 0.28f, 0).Foot(1.4f, false, 0.12f, -0.12f, 0.7f); b.Ease = 0.18f; b.Strain = 0.8f;
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.62f).Chest(0.06f, 0.92f).Right(0.15f, 0.62f, 0.02f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f).Elbows(0.4f, 0.1f);
            b.At(0.62f).Hips(0.02f, 0.0f, -0.10f).Hip(-0.08f, 0.7f).Chest(-0.24f, 1.0f, -0.1f).Right(0.20f, 0.99f, -0.08f).Aim(-0.08f, -0.12f, 0.99f).Both(0.50f).Elbows(1, 0.8f);
            b.At(0.80f).Still().Hips(0.02f, 0.01f, -0.11f).Hip(-0.10f, 0.72f).Chest(-0.30f, 1.05f, -0.1f).Right(0.20f, 1.02f, -0.10f).Aim(-0.08f, -0.16f, 0.98f);
            b.At(1.05f).Hips(0, -0.06f, 0.02f).Hip(0.06f, 0.4f).Chest(0.14f, 0.5f).Right(0.18f, 0.96f, 0.08f).Aim(-0.07f, -0.30f, 0.95f).Both(0.34f).Elbows(0.8f, 0.5f);
            b.At(1.4f).Hips(0, -0.13f, 0.10f).Hip(0.18f, 0.05f).Chest(0.52f, 0.42f).Right(0.14f, 0.78f, 0.20f).Aim(-0.04f, -0.42f, 0.9f).Both(0.14f).Elbows(0.6f, 0.2f);
            b.At(2.0f).Still().Hips(0, -0.16f, 0.10f).Hip(0.22f, 0).Chest(0.62f, 0.38f).Right(0.135f, 0.70f, 0.22f).Aim(-0.04f, -0.45f, 0.89f).Both(0.12f);
            b.At(2.75f).Hips(0, -0.10f, 0.03f).Hip(0.10f, 0.3f).Chest(0.28f, 0.6f).Right(0.16f, 0.66f, 0.03f).Aim(-0.06f, -0.22f, 0.97f).Both(0.38f).Elbows(0.4f, 0.1f);
            b.At(3.4f).Still().Hips(0, -0.05f, 0).Hip(0.02f, 0.62f).Chest(0.08f, 0.92f).Right(0.15f, 0.62f, 0.01f).Aim(-0.09f, 0.1f, 0.99f).Both(0.48f).Elbows(0.4f, 0.1f);
            return b.Weight(0.05f, 0.09f, 0.03f, 0.05f);
        }
    }

    /// <summary>The crossbow: shoulder, breathe out, loose. Then a foot in the stirrup, both hands on the string, and the back draws it.</summary>
    internal static class CrossbowBlows
    {
        public static Blow Shot(bool careful)
        {
            var b = new Blow(careful ? "crossbow aimed shot" : "crossbow shot") { Settle = 0 }.Stance(-0.10f, 0.15f, 0.05f, 0.12f, -0.15f, 0.8f).Foot(2.16f, false, 0.07f, 0.19f, 0.1f).Foot(2.16f, true, -0.10f, -0.06f, -0.3f).Foot(2.84f, false, 0.11f, -0.12f, 0.8f).Foot(2.90f, true, -0.09f, 0.10f, 0); b.Lands = 1; b.Ease = 0.16f;
            float low = careful ? -0.10f : -0.055f;
            b.At(0).Hips(0, -0.03f, 0).Hip(0, 0.4f).Chest(0.06f, 0.5f).Right(0.13f, 0.70f, 0.10f).Aim(-0.25f, 0.1f, 0.96f).Both(0.25f).Elbows(0.3f, 0.1f);
            b.At(0.7f).Hips(0, low, 0.015f).Hip(0.05f, 0.45f).Chest(0.16f, 0.5f, -0.04f).Head(0.06f, 0, -0.12f).Right(0.118f, 0.80f + low * 0.7f, 0.168f).Aim(-0.02f, 0.02f, 1).Elbows(0.85f, 0.1f);
            b.At(1.0f).Still();
            b.At(1.95f).Hips(0, low + 0.008f, -0.035f).Hip(0, 0.5f).Chest(-0.08f, 0.66f, -0.04f).Head(-0.08f, 0, -0.1f).Right(0.115f, 0.825f + low * 0.7f, 0.055f).Aim(-0.02f, 0.30f, 0.95f);
            b.At(2.08f).Still().Hips(0, low, 0).Chest(0.06f, 0.55f, -0.04f).Head(0, 0).Right(0.105f, 0.80f + low * 0.7f, 0.11f).Aim(-0.02f, 0.05f, 1);
            // The bow goes down on its nose, and the foot into the stirrup.
            b.At(2.30f).Still().Hips(-0.02f, -0.10f, -0.05f).Hip(0.34f, 0.05f).Chest(0.98f, 0.06f).Head(0.62f, 0).Right(0.075f, 0.395f, 0.265f).Aim(0, -0.98f, 0.14f).Both(0.34f).Elbows(0.3f, 0.3f);
            b.At(2.44f).Still().Hips(-0.02f, -0.115f, -0.05f).Chest(1.04f, 0.04f).Both(0.42f);
            b.At(2.62f).Hips(-0.02f, -0.06f, -0.055f).Hip(0.16f, 0.05f).Chest(0.52f, 0.05f).Both(0.12f).Elbows(0.6f, 0.7f);
            b.At(2.68f).Still().Hips(-0.02f, -0.052f, -0.06f).Chest(0.44f, 0.05f).Both(0.07f);
            b.At(2.80f).Hips(0, -0.05f, 0).Hip(0.06f, 0.25f).Chest(0.28f, 0.3f).Head(0.35f, 0).Right(0.12f, 0.56f, 0.18f).Aim(-0.30f, -0.45f, 0.84f).Both(0.28f).Elbows(0.3f, 0.2f);
            b.At(3.0f).Hips(0, -0.03f, 0).Hip(0, 0.4f).Chest(0.08f, 0.5f).Head(0, 0).Right(0.13f, 0.68f, 0.11f).Aim(-0.28f, -0.05f, 0.95f).Both(0.25f);
            return b;
        }
    }
}

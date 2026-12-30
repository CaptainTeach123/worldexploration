#nullable enable
namespace LongNight.Motion
{
    /// <summary>
    /// The rapier, with the right foot and the right shoulder ahead. The point leaves first, then the arm, then the foot, and
    /// what is left of the other arm goes back as a weight against it. See <see cref="SwordBlows"/> for the scale.
    /// </summary>
    internal static class RapierBlows
    {
        /// <summary>A thrust with a lunge: the front foot goes far out, and the back one stays.</summary>
        public static Blow Lunge()
        {
            var b = new Blow("rapier lunge").Stance(-0.06f, -0.13f, -1.1f, 0.05f, 0.12f, 0.05f).Foot(0.45f, false, 0.05f, 0.27f, 0); b.Ease = 0.08f;
            b.At(0).Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            b.At(0.5f).Still().Hips(0, -0.07f, -0.045f).Hip(0.02f, -0.20f).Chest(0.02f, -0.25f).Right(0.15f, 0.70f, 0.06f).Aim(-0.06f, 0.04f, 1).Left(-0.25f, 0.74f, 0.05f).Elbows(0.45f, 0.5f);
            b.At(1.35f).Hips(0, -0.095f, 0.10f).Hip(0.10f, -0.60f).Chest(0.22f, -1.00f, 0.03f).Right(0.03f, 0.75f, 0.47f).Aim(-0.01f, 0.01f, 1).Left(-0.24f, 0.66f, -0.22f).Elbows(0.2f, 0.4f);
            b.At(1.85f).Still().Hips(0, -0.10f, 0.105f).Chest(0.23f, -1.03f, 0.03f).Right(0.025f, 0.75f, 0.475f);
            b.At(2.5f).Hips(0, -0.08f, 0.03f).Hip(0.05f, -0.45f).Chest(0.10f, -0.65f).Right(0.07f, 0.72f, 0.28f).Aim(-0.05f, 0.10f, 0.99f).Left(-0.25f, 0.70f, -0.08f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            return b.Weight(0.03f, 0.08f, 0.02f, 0.05f);
        }

        /// <summary>Again, out of the lunge, before the other knows that it is over. Only the arm goes back.</summary>
        public static Blow Remise()
        {
            var b = new Blow("rapier remise").Stance(-0.06f, -0.13f, -1.1f, 0.05f, 0.25f, 0).Foot(0.6f, false, 0.05f, 0.31f, 0); b.Ease = 0.07f;
            b.At(0).Hips(0, -0.11f, 0.08f).Hip(0.08f, -0.50f).Chest(0.18f, -0.80f).Right(0.05f, 0.73f, 0.36f).Aim(-0.03f, 0.04f, 1).Left(-0.24f, 0.67f, -0.18f).Elbows(0.3f, 0.4f);
            b.At(0.72f).Still().Hips(0, -0.11f, 0.05f).Hip(0.07f, -0.35f).Chest(0.12f, -0.45f).Right(0.12f, 0.72f, 0.20f).Aim(-0.05f, 0.10f, 0.99f).Left(-0.25f, 0.70f, -0.08f).Elbows(0.45f, 0.4f);
            b.At(1.35f).Hips(0, -0.12f, 0.11f).Hip(0.11f, -0.62f).Chest(0.24f, -1.03f, 0.03f).Right(0.02f, 0.78f, 0.48f).Aim(0, 0.06f, 1).Left(-0.23f, 0.65f, -0.23f).Elbows(0.2f, 0.4f);
            b.At(1.85f).Still().Right(0.015f, 0.78f, 0.485f);
            b.At(2.5f).Hips(0, -0.08f, 0.03f).Hip(0.05f, -0.45f).Chest(0.10f, -0.65f).Right(0.07f, 0.72f, 0.28f).Aim(-0.05f, 0.10f, 0.99f).Left(-0.25f, 0.70f, -0.08f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            return b.Weight(0.02f, 0.06f, 0.01f, 0.05f);
        }

        /// <summary>A fleche: the whole body falls ahead behind the point, and the back foot has to overtake it.</summary>
        public static Blow Fleche()
        {
            var b = new Blow("rapier fleche").Stance(-0.06f, -0.14f, -1.1f, 0.05f, 0.13f, 0.05f).Foot(0.15f, true, -0.07f, -0.20f, -1.1f).Foot(1.05f, true, -0.05f, 0.34f, -0.1f).Foot(1.5f, false, 0.06f, 0.05f, 0.2f); b.Ease = 0.14f; b.Strain = 0.6f; b.Settle = 0;
            b.At(0).Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            b.At(0.6f).Hips(0.01f, -0.11f, -0.10f).Hip(0.04f, 0.05f).Chest(0.03f, 0.15f, -0.05f).Right(0.20f, 0.70f, -0.06f).Aim(-0.10f, 0.03f, 0.99f).Left(-0.20f, 0.74f, 0.18f).Elbows(0.6f, 0.4f);
            b.At(0.78f).Still().Hips(0.01f, -0.12f, -0.115f).Chest(0.02f, 0.22f, -0.06f).Right(0.205f, 0.70f, -0.08f);
            b.At(1.05f).Hips(0, -0.09f, 0.03f).Hip(0.14f, -0.35f).Chest(0.24f, -0.50f).Right(0.10f, 0.76f, 0.24f).Aim(-0.04f, 0.02f, 1).Left(-0.25f, 0.70f, -0.02f).Elbows(0.3f, 0.4f);
            b.At(1.40f).Hips(0, -0.07f, 0.13f).Hip(0.26f, -0.60f).Chest(0.48f, -1.02f, 0.05f).Right(0.02f, 0.76f, 0.50f).Aim(0, -0.02f, 1).Left(-0.24f, 0.72f, -0.24f).Elbows(0.15f, 0.5f);
            b.At(1.95f).Still().Hips(0, -0.09f, 0.125f).Hip(0.24f, -0.55f).Chest(0.44f, -0.98f, 0.05f).Right(0.02f, 0.745f, 0.485f);
            b.At(2.5f).Hips(0, -0.10f, 0.05f).Hip(0.10f, -0.40f).Chest(0.20f, -0.60f).Right(0.07f, 0.70f, 0.28f).Aim(-0.05f, 0.08f, 0.99f).Left(-0.25f, 0.70f, -0.10f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            return b.Weight(0.03f, 0.08f, 0.03f, 0.05f);
        }

        /// <summary>The answer to a parry. The blade is where the blow was turned aside, and goes from there straight home.</summary>
        public static Blow Riposte()
        {
            var b = new Blow("rapier riposte").Stance(-0.06f, -0.13f, -1.1f, 0.05f, 0.16f, 0.05f).Foot(0.9f, false, 0.05f, 0.29f, 0); b.Ease = 0.05f; b.Lands = 1.4f;
            b.At(0).Hips(0, -0.09f, -0.02f).Hip(0.03f, -0.30f).Chest(0.05f, -0.35f).Right(0.04f, 0.76f, 0.22f).Aim(-0.22f, 0.40f, 0.89f).Left(-0.24f, 0.72f, 0.02f).Elbows(0.5f, 0.5f);
            b.At(1.0f).Hips(0, -0.095f, 0.0f).Hip(0.04f, -0.34f).Chest(0.07f, -0.42f).Right(0.045f, 0.765f, 0.245f).Aim(-0.17f, 0.32f, 0.93f).Left(-0.25f, 0.70f, -0.08f).Elbows(0.3f, 0.4f);
            b.At(1.45f).Hips(0, -0.12f, 0.11f).Hip(0.11f, -0.62f).Chest(0.25f, -1.05f, 0.03f).Right(0.02f, 0.77f, 0.485f).Aim(0, 0.03f, 1).Left(-0.23f, 0.65f, -0.24f).Elbows(0.2f, 0.4f);
            b.At(1.95f).Still().Right(0.015f, 0.77f, 0.49f);
            b.At(2.5f).Hips(0, -0.08f, 0.03f).Hip(0.05f, -0.45f).Chest(0.10f, -0.65f).Right(0.07f, 0.72f, 0.28f).Aim(-0.05f, 0.10f, 0.99f).Left(-0.25f, 0.70f, -0.08f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, -0.35f).Chest(0.05f, -0.50f).Right(0.08f, 0.70f, 0.21f).Aim(-0.05f, 0.14f, 0.99f).Left(-0.24f, 0.72f, -0.02f).Elbows(0.3f, 0.5f);
            return b.Weight(0.02f, 0.07f, 0.01f, 0.05f);
        }
    }

    /// <summary>What a Veteran does with the launcher that hangs where his left forearm was. Only the trunk and that arm are written.</summary>
    internal static class HookBlows
    {
        /// <summary>Up, a look along it, and the kick of it in the shoulder.</summary>
        public static Blow Shot()
        {
            var b = new Blow("hook shot") { Settle = 0 }.Stance(-0.05f, 0.15f, 0, 0.09f, -0.13f, 0.8f); b.Ease = 0.1f; b.Lands = 1;
            b.At(0).Hips(0, -0.04f, 0).Hip(0.02f, 0.2f).Chest(0.05f, 0.3f).Left(-0.20f, 0.66f, 0.14f).Elbows(0.3f, 0.3f);
            b.At(0.65f).Hips(0, -0.06f, 0.02f).Hip(0.04f, 0.50f).Chest(0.10f, 0.85f, 0.03f).Head(0.02f, 0, 0.08f).Left(-0.09f, 0.81f, 0.46f).Elbows(0.3f, 0.35f);
            b.At(1.0f).Still().Left(-0.085f, 0.81f, 0.47f);
            b.At(1.6f).Hips(0, -0.055f, -0.035f).Chest(-0.06f, 0.70f, 0.03f).Left(-0.12f, 0.85f, 0.32f);
            b.At(2.2f).Hips(0, -0.06f, 0).Chest(0.05f, 0.80f).Left(-0.10f, 0.80f, 0.37f);
            b.At(3.0f).Still().Hips(0, -0.05f, 0).Hip(0.02f, 0.35f).Chest(0.05f, 0.55f).Head(0, 0).Left(-0.13f, 0.76f, 0.33f);
            return b;
        }

        /// <summary>The arm is pulled straight, and the rest of him hangs behind it.</summary>
        public static Blow Hauled()
        {
            var b = new Blow("hauled") { Settle = 0 }.Stance(-0.07f, 0.10f, 0, 0.09f, -0.16f, 0.7f); b.Ease = 0.08f;
            b.At(0).Hips(0, -0.06f, 0).Hip(0.04f, 0.5f).Chest(0.05f, 0.8f).Left(-0.10f, 0.80f, 0.40f).Elbows(0.3f, 0.3f);
            b.At(1.0f).Hips(0, -0.10f, 0.05f).Hip(0.22f, 0.45f).Chest(0.50f, 0.95f, 0.06f).Head(-0.10f, 0).Left(-0.05f, 0.78f, 0.52f).Elbows(0.2f, 0.15f);
            b.At(3.0f).Still().Hips(0, -0.09f, 0.05f).Chest(0.46f, 0.90f, 0.04f).Left(-0.05f, 0.79f, 0.52f);
            return b;
        }
    }
}

#nullable enable
namespace LongNight.Motion
{
    /// <summary>
    /// The rapier, side on, with the right foot and the right shoulder ahead. The hand never goes back before a thrust. The point
    /// drops into the line, the arm is stretched, and only then does the body follow it. The rules carry him ahead while he
    /// thrusts, so the hips stay over their place here, and the back foot keeps its own in the world. Hands that are to be
    /// straight are written further away than the arm can reach. See <see cref="SwordBlows"/> for the scale.
    /// </summary>
    internal static class RapierBlows
    {
        /// <summary>Where the feet stand on guard: heels in one line, the front foot ahead and the back one across.</summary>
        internal const float BackX = -0.045f, BackZ = -0.125f, BackTurn = -1.25f, FrontX = 0.035f, FrontZ = 0.13f;
        /// <summary>How far the trunk is turned away on guard.</summary>
        internal const float Side = -0.72f;

        private static Blow OnGuard(string name) => new Blow(name).Stance(BackX, BackZ, BackTurn, FrontX, FrontZ, 0);
        private static Key Guard(Key k) => k.Hips(0, -0.055f, 0).Hip(0.02f, -0.45f).Chest(0.04f, Side).Head(0, 0).Right(0.055f, 0.695f, 0.30f).Aim(-0.05f, 0.12f, 0.99f).Left(-0.17f, 0.60f, 0.01f).Elbows(0.25f, 0.25f);
        /// <summary>On the way home, with the weight between the feet again and the arm half bent.</summary>
        private static Key Home(Key k) => k.Hips(0, -0.075f, 0.005f).Hip(0.03f, -0.50f).Chest(0.06f, -0.78f).Head(0, 0).Right(0.05f, 0.67f, 0.34f).Aim(-0.03f, 0.09f, 1).Left(-0.17f, 0.60f, -0.04f).Elbows(0.2f, 0.25f);

        /// <summary>A thrust with a lunge: the front foot goes far out, and the back one stays.</summary>
        public static Blow Lunge()
        {
            var b = OnGuard("rapier lunge").Stay(0, true).Foot(0.62f, false, 0.03f, 0.37f).Stay(1.9f, false).Foot(2.0f, true, BackX, BackZ - 0.01f, BackTurn).Foot(3, false, FrontX, FrontZ); b.Ease = 0.08f; b.Settle = 0.04f;
            Guard(b.At(0));
            b.At(0.72f).Still().Hips(0, -0.07f, -0.012f).Right(0.055f, 0.655f, 0.28f).Aim(-0.02f, 0.02f, 1);
            b.At(1.25f).Hips(0, -0.10f, 0.0f).Hip(0.05f, -0.60f).Chest(0.06f, -0.92f, -0.08f).Right(0.025f, 0.72f, 0.72f).Aim(0, 0.0f, 1).Left(-0.20f, 0.50f, -0.06f).Elbows(0.1f, 0.2f);
            b.At(1.5f).Hips(0, -0.125f, 0.02f).Hip(0.10f, -0.72f).Chest(0.10f, -1.10f, -0.20f).Right(0.02f, 0.71f, 0.76f).Aim(0, -0.01f, 1).Left(-0.20f, 0.47f, -0.17f).Elbows(0, 0.1f);
            b.At(1.9f).Still().Hips(0, -0.14f, 0.02f).Chest(0.11f, -1.14f, -0.23f).Right(0.02f, 0.70f, 0.76f).Left(-0.19f, 0.47f, -0.27f);
            Home(b.At(3.0f)).Still();
            return b;
        }

        /// <summary>Again, out of the lunge, before the other knows that it is over. The elbow gives a little and the point is there once more.</summary>
        public static Blow Remise()
        {
            var b = new Blow("rapier remise").Stance(BackX, BackZ - 0.02f, BackTurn, FrontX, 0.16f, 0).Stay(0, true).Foot(0.75f, false, 0.03f, 0.30f).Stay(1.9f, false).Foot(2.0f, true, BackX, BackZ, BackTurn).Foot(3, false, FrontX, FrontZ); b.Ease = 0.07f; b.Settle = 0.04f;
            b.At(0).Hips(0, -0.10f, 0.01f).Hip(0.06f, -0.60f).Chest(0.08f, -0.92f, -0.08f).Head(0, 0).Right(0.04f, 0.69f, 0.42f).Aim(-0.03f, 0.05f, 1).Left(-0.19f, 0.49f, -0.18f).Elbows(0.2f, 0.2f);
            b.At(0.64f).Still().Hips(0, -0.095f, 0.0f).Chest(0.10f, -0.82f).Right(0.065f, 0.655f, 0.335f).Aim(-0.06f, 0.07f, 1).Elbows(0.3f, 0.2f);
            b.At(1.3f).Hips(0, -0.125f, 0.03f).Hip(0.11f, -0.72f).Chest(0.10f, -1.12f, -0.22f).Right(0.015f, 0.74f, 0.62f).Aim(0, 0.05f, 1).Left(-0.20f, 0.47f, -0.28f).Elbows(0, 0.1f);
            b.At(1.9f).Still().Hips(0, -0.13f, 0.03f).Chest(0.11f, -1.14f, -0.24f).Right(0.015f, 0.73f, 0.63f).Left(-0.19f, 0.47f, -0.31f);
            Home(b.At(3.0f)).Still();
            return b;
        }

        /// <summary>
        /// A fleche. The weight sinks into the front leg and the arm is stretched, long before anything else happens. Then the
        /// whole body falls after the point, the back leg overtakes, and he has to run out of it.
        /// </summary>
        public static Blow Fleche()
        {
            var b = OnGuard("rapier fleche"); b.Ease = 0.12f; b.Strain = 0.5f; b.Settle = 0; b.RunsFrom = 0.66f; b.RunsTo = 2.12f; b.Lands = 1.3f;
            Guard(b.At(0));
            b.At(0.38f).Hips(0, -0.105f, -0.045f).Hip(0.02f, -0.35f).Chest(-0.02f, -0.52f, -0.03f).Right(0.075f, 0.635f, 0.235f).Aim(-0.05f, 0.16f, 0.98f).Left(-0.15f, 0.62f, 0.10f).Elbows(0.4f, 0.3f);
            b.At(0.75f).Still().Hips(0, -0.115f, -0.05f).Right(0.078f, 0.62f, 0.22f).Aim(-0.05f, 0.09f, 0.99f);
            b.At(1.02f).Hips(0, -0.09f, 0.04f).Hip(0.16f, -0.60f).Chest(0.18f, -0.95f, -0.22f).Head(0.05f, 0).Right(0.03f, 0.70f, 0.74f).Aim(0, 0.01f, 1).Left(-0.20f, 0.48f, -0.11f).Elbows(0.1f, 0.2f);
            b.At(1.3f).Hips(0, -0.05f, 0.06f).Hip(0.38f, -0.60f, -0.20f).Chest(0.34f, -1.10f, -0.64f).Head(0.10f, 0).Right(0.02f, 0.71f, 0.76f).Aim(0, -0.02f, 1).Left(-0.19f, 0.52f, -0.32f).Elbows(0, 0.1f);
            b.At(1.95f).Still().Hips(0, -0.06f, 0.05f).Hip(0.26f, -0.55f, -0.12f).Chest(0.26f, -1.05f, -0.48f).Right(0.02f, 0.705f, 0.74f);
            b.At(2.5f).Hips(0, -0.10f, -0.02f).Hip(0.05f, -0.45f).Chest(0.02f, -0.75f, 0.03f).Right(0.05f, 0.67f, 0.42f).Aim(-0.03f, 0.07f, 1).Left(-0.20f, 0.50f, -0.08f).Elbows(0.2f, 0.25f);
            Home(b.At(3.0f)).Still();
            return b;
        }

        /// <summary>The answer to a parry. The blade is still where the blow was turned aside, and goes from there straight home.</summary>
        public static Blow Riposte()
        {
            var b = OnGuard("rapier riposte").Stay(0, true).Foot(0.5f, false, 0.03f, 0.37f).Stay(1.9f, false).Foot(2.05f, true, BackX, BackZ - 0.01f, BackTurn).Foot(3, false, FrontX, FrontZ); b.Ease = 0.05f; b.Lands = 1.4f; b.Settle = 0.04f;
            b.At(0).Hips(0, -0.075f, -0.02f).Hip(0.02f, -0.42f).Chest(0.02f, -0.66f).Head(0, 0).Right(0.03f, 0.725f, 0.28f).Aim(-0.20f, 0.50f, 0.84f).Left(-0.17f, 0.60f, 0.01f).Elbows(0.3f, 0.25f);
            b.At(1.0f).Hips(0, -0.08f, 0.0f).Hip(0.04f, -0.50f).Chest(0.05f, -0.78f, -0.04f).Right(0.035f, 0.72f, 0.36f).Aim(-0.12f, 0.30f, 0.95f).Left(-0.19f, 0.54f, 0).Elbows(0.2f, 0.2f);
            b.At(1.45f).Hips(0, -0.105f, 0.02f).Hip(0.11f, -0.72f).Chest(0.10f, -1.12f, -0.21f).Right(0.015f, 0.72f, 0.62f).Aim(0, 0.02f, 1).Left(-0.20f, 0.47f, -0.15f).Elbows(0, 0.1f);
            b.At(1.95f).Still().Hips(0, -0.115f, 0.02f).Chest(0.11f, -1.15f, -0.24f).Right(0.015f, 0.71f, 0.63f).Left(-0.19f, 0.47f, -0.26f);
            Home(b.At(3.0f)).Still();
            return b;
        }
    }
}

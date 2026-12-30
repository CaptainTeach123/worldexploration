#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Antlered Saint: ceremony. He never hurries and never corrects himself, and every blow ends in a pose that
    /// could stand over a church door. His crook stays in the right hand. Arms reach 0.31.
    /// </summary>
    internal static class SaintActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(); all["saint_crook"] = Crook(); all["saint_antlers"] = Antlers(); all["saint_candles"] = Candles(); all["saint_snow"] = Snow(); all["saint_judgement"] = Judgement();
            all["saint_procession"] = Procession(); all["saint_kneel"] = Kneel(); all["turn"] = Turn(); all["reel"] = Reel(); all["bow"] = Bow(); all["dead"] = Fall();
        }

        private static Blow Base(string name) => new Blow(name) { Ease = 0.4f }.Stance(-0.10f, 0.05f, -0.2f, 0.10f, -0.04f, 0.3f);

        /// <summary>One hand on the crook, the other raised to bless.</summary>
        private static Blow Idle()
        {
            Blow b = Base("saint idle");
            b.At(0).Still().Hips(0, -0.01f, 0).Hip(0, 0).Chest(0.06f, 0).Head(0.12f, 0.06f, 0.05f).Right(0.24f, 0.66f, 0.17f).Aim(0.03f, 1, 0.03f).Left(-0.16f, 0.74f, 0.22f).Elbows(0.4f, 0.3f);
            b.At(0.5f).Still().Hips(0.008f, -0.004f, 0).Chest(0.02f, 0.04f).Head(0.08f, -0.08f, -0.05f).Right(0.24f, 0.67f, 0.165f).Left(-0.17f, 0.79f, 0.21f); b.Again(1, 0).Still(); return b;
        }

        /// <summary>The crook drawn back level, far behind, and driven out along the ground.</summary>
        private static Blow Crook()
        {
            Blow b = Base("saint crook"); b.Strain = 0.5f; b.Lands = 1.25f; b.Foot(0.1f, false, 0.12f, -0.16f, 0.7f).Foot(0.72f, true, -0.09f, 0.24f, 0);
            b.At(0).Hips(0, -0.02f, 0).Hip(0, 0.2f).Chest(0.05f, 0.3f).Head(0.05f, 0).Right(0.24f, 0.64f, 0.14f).Aim(0, 0.95f, 0.3f).Left(-0.12f, 0.70f, 0.24f).Elbows(0.5f, 0.3f);
            b.At(0.6f).Hips(0.03f, -0.06f, -0.08f).Hip(0, 0.7f).Chest(0.0f, 1.2f, -0.12f).Head(0.05f, 0).Right(0.27f, 0.72f, -0.20f).Aim(-0.10f, 0.05f, 0.99f).Both(1.0f).Elbows(0.9f, 0.3f);
            b.At(0.84f).Still().Hips(0.035f, -0.07f, -0.10f).Hip(0, 0.78f).Chest(-0.02f, 1.35f, -0.14f).Right(0.27f, 0.73f, -0.23f);
            b.At(1.25f).Hips(0, -0.10f, 0.11f).Hip(0.14f, 0.05f).Chest(0.36f, -0.2f, 0.04f).Right(0.13f, 0.66f, 0.28f).Aim(-0.04f, -0.05f, 1).Both(0.35f).Elbows(0.4f, 0.2f);
            b.At(2.0f).Still().Hips(0, -0.11f, 0.12f).Chest(0.40f, -0.28f, 0.04f).Right(0.12f, 0.65f, 0.30f).Aim(-0.04f, -0.07f, 1).Both(0.30f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0.1f).Chest(0.06f, 0.1f).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 0.98f, 0.15f).Left(-0.16f, 0.70f, 0.20f).Elbows(0.4f, 0.3f);
            return b;
        }

        /// <summary>The head goes down and to one side, and the whole crown of candles comes round.</summary>
        private static Blow Antlers()
        {
            Blow b = Base("saint antlers"); b.Strain = 0.5f; b.Foot(0.1f, false, 0.15f, -0.12f, 0.6f).Foot(0.8f, false, 0.14f, 0.12f, -0.1f).Foot(0.1f, true, -0.13f, 0.10f, 0);
            b.At(0).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.08f, 0.05f).Head(0.1f, 0).Right(0.24f, 0.64f, 0.15f).Aim(0.05f, 0.98f, 0.1f).Left(-0.18f, 0.68f, 0.2f).Elbows(0.4f, 0.4f);
            b.At(0.55f).Hips(0.04f, -0.11f, -0.03f).Hip(0.10f, 0.6f).Chest(0.50f, 1.10f, -0.30f).Head(0.8f, 1.3f, -0.5f).Right(0.30f, 0.56f, -0.06f).Aim(0.35f, 0.90f, -0.25f).Left(-0.24f, 0.56f, 0.24f).Elbows(0.6f, 0.8f);
            b.At(0.86f).Still().Hips(0.05f, -0.13f, -0.04f).Hip(0.12f, 0.7f).Chest(0.55f, 1.30f, -0.34f).Head(0.9f, 1.55f, -0.6f).Right(0.30f, 0.54f, -0.10f);
            b.At(1.35f).Hips(0, -0.13f, 0.06f).Hip(0.22f, -0.1f).Chest(0.85f, -0.1f).Head(1.25f, -0.1f, 0.1f).Right(0.30f, 0.52f, 0.14f).Aim(0.30f, 0.93f, 0.2f).Left(-0.28f, 0.52f, 0.10f);
            b.At(2.0f).Hips(-0.05f, -0.10f, 0.05f).Hip(0.10f, -0.6f).Chest(0.45f, -1.05f, 0.28f).Head(0.65f, -1.4f, 0.45f).Right(0.22f, 0.56f, 0.24f).Aim(0.10f, 0.95f, 0.3f).Left(-0.24f, 0.60f, -0.14f);
            b.At(2.35f).Still().Chest(0.35f, -1.2f, 0.28f).Head(0.45f, -1.55f, 0.4f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.08f, 0).Head(0.1f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.17f, 0.70f, 0.2f).Elbows(0.4f, 0.3f);
            return b;
        }

        /// <summary>The empty hand lifts a light that is not there, higher than the antlers.</summary>
        private static Blow Candles()
        {
            Blow b = Base("saint candles"); b.Strain = 0.4f; b.Lands = 1.1f;
            b.At(0).Hips(0, -0.02f, 0).Chest(0.10f, 0).Head(0.1f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.12f, 0.56f, 0.24f).Elbows(0.4f, 0.2f);
            b.At(0.3f).Hips(0, -0.07f, 0.01f).Hip(0.05f, 0).Chest(0.35f, 0.15f).Head(0.5f, -0.1f).Left(-0.04f, 0.50f, 0.28f);
            b.At(0.86f).Still().Hips(0, 0.02f, -0.03f).Hip(-0.05f, 0).Chest(-0.20f, -0.15f, -0.08f).Head(-0.5f, -0.2f).Right(0.28f, 0.66f, 0.10f).Aim(0.10f, 0.99f, -0.05f).Left(-0.20f, 1.08f, 0.10f).Elbows(0.5f, 0.6f);
            b.At(1.1f).Hips(0, -0.04f, 0.02f).Chest(0.18f, 0.15f).Head(0.2f, 0).Left(-0.18f, 0.62f, 0.30f).Elbows(0.5f, 0.3f);
            b.At(2.0f).Still().Hips(0, -0.05f, 0.02f).Chest(0.24f, 0.18f).Left(-0.18f, 0.54f, 0.30f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.06f, 0).Head(0.1f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.16f, 0.72f, 0.21f);
            return b;
        }

        /// <summary>The sleeve gathers the cold from behind him and throws it ahead.</summary>
        private static Blow Snow()
        {
            Blow b = Base("saint snow"); b.Strain = 0.6f; b.Lands = 1.2f; b.Foot(0.1f, true, -0.13f, -0.10f, -0.6f).Foot(0.8f, true, -0.12f, 0.16f, 0);
            b.At(0).Hips(0, -0.02f, 0).Chest(0.08f, 0).Head(0.1f, 0).Right(0.24f, 0.65f, 0.15f).Aim(0.03f, 1, 0.05f).Left(-0.14f, 0.70f, 0.22f).Elbows(0.4f, 0.4f);
            b.At(0.5f).Hips(-0.03f, -0.07f, -0.04f).Hip(0, -0.6f).Chest(0.10f, -1.05f, 0.15f).Head(0.1f, 0).Right(0.12f, 0.62f, 0.30f).Aim(0.10f, 0.97f, 0.2f).Left(-0.33f, 0.62f, -0.14f).Elbows(0.4f, 0.8f);
            b.At(0.86f).Still().Hips(-0.05f, -0.07f, -0.06f).Hip(-0.04f, -0.72f).Chest(-0.08f, -1.35f, 0.28f).Right(0.08f, 0.64f, 0.31f).Left(-0.24f, 0.98f, -0.20f).Elbows(0.4f, 1);
            b.At(1.2f).Hips(0, -0.10f, 0.08f).Hip(0.12f, 0.1f).Chest(0.36f, 0.25f, -0.05f).Right(0.28f, 0.60f, 0.05f).Aim(0.15f, 0.98f, -0.05f).Left(-0.06f, 0.66f, 0.37f).Elbows(0.5f, 0.5f);
            b.At(1.9f).Still().Hips(0.02f, -0.10f, 0.08f).Chest(0.34f, 0.55f, -0.08f).Right(0.30f, 0.62f, -0.02f).Left(0.08f, 0.62f, 0.35f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.06f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.16f, 0.72f, 0.21f).Elbows(0.4f, 0.3f);
            return b;
        }

        /// <summary>He lifts the crook in both hands and waits. There is time to hear the bell, and to kneel.</summary>
        private static Blow Judgement()
        {
            Blow b = Base("saint judgement"); b.Strain = 0.35f; b.Lands = 1.1f; b.Foot(0.05f, true, -0.14f, 0.02f, -0.4f).Foot(0.12f, false, 0.14f, 0.02f, 0.4f);
            b.At(0).Hips(0, -0.02f, 0).Chest(0.10f, 0).Head(0.1f, 0).Right(0.20f, 0.64f, 0.18f).Aim(0.02f, 1, 0).Both(-0.35f).Elbows(0.5f, 0.5f);
            b.At(0.16f).Hips(0, -0.09f, 0.01f).Hip(0.08f, 0).Chest(0.40f, 0).Head(0.7f, 0).Right(0.07f, 0.62f, 0.26f).Aim(0, 1, 0.05f);
            b.At(0.42f).Hips(0, 0.03f, -0.02f).Hip(-0.05f, 0).Chest(-0.18f, 0).Head(-0.35f, 0).Right(0.05f, 1.06f, 0.10f).Aim(0, 1, 0.02f).Elbows(1, 1);
            b.At(0.93f).Still().Hips(0, 0.045f, -0.03f).Chest(-0.26f, 0).Head(-0.5f, 0).Right(0.05f, 1.09f, 0.08f).Aim(0, 1, -0.06f);
            b.At(1.1f).Hips(0, -0.10f, 0.04f).Hip(0.1f, 0).Chest(0.36f, 0).Head(0.3f, 0).Right(0.05f, 0.62f, 0.26f).Aim(0, 1, 0.02f).Elbows(0.6f, 0.6f);
            b.At(2.2f).Still().Hips(0, -0.12f, 0.04f).Chest(0.44f, 0).Head(0.5f, 0).Right(0.05f, 0.60f, 0.26f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.06f, 0).Head(0.1f, 0).Right(0.22f, 0.65f, 0.17f).Aim(0.03f, 1, 0.03f).Left(-0.16f, 0.72f, 0.21f).Elbows(0.4f, 0.3f);
            return b;
        }

        /// <summary>Arms wide with the sleeves hanging, a cross with antlers.</summary>
        private static Blow Procession()
        {
            Blow b = Base("saint procession"); b.Strain = 0.4f; b.Lands = 1.1f;
            b.At(0).Hips(0, -0.02f, 0).Chest(0.10f, 0).Head(0.2f, 0).Right(0.20f, 0.62f, 0.2f).Aim(0.02f, 1, 0.03f).Left(-0.18f, 0.62f, 0.2f).Elbows(0.5f, 0.5f);
            b.At(0.25f).Hips(0, -0.06f, 0.01f).Chest(0.35f, 0).Head(0.6f, 0).Right(0.10f, 0.66f, 0.25f).Left(-0.08f, 0.70f, 0.25f);
            b.At(0.88f).Still().Hips(0, 0.02f, -0.02f).Hip(-0.04f, 0).Chest(-0.15f, 0).Head(-0.25f, 0).Right(0.40f, 0.86f, 0.0f).Aim(0.16f, 0.98f, 0.0f).Left(-0.42f, 0.87f, 0.0f).Elbows(0.9f, 0.9f);
            b.At(1.1f).Hips(0, -0.05f, 0.02f).Chest(0.12f, 0).Head(0.1f, 0).Right(0.34f, 0.60f, 0.16f).Aim(0.08f, 1, 0.05f).Left(-0.36f, 0.58f, 0.16f).Elbows(0.6f, 0.6f);
            b.At(3).Hips(0, -0.03f, 0).Hip(0, 0).Chest(0.10f, 0).Right(0.23f, 0.64f, 0.17f).Aim(0.03f, 1, 0.05f).Left(-0.18f, 0.68f, 0.2f).Elbows(0.4f, 0.3f);
            return b;
        }

        /// <summary>The highest reach, and then a saint on his knees. The ground does not forgive it.</summary>
        private static Blow Kneel()
        {
            Blow b = Base("saint kneels"); b.Strain = 0.7f; b.Lands = 1.15f; b.Foot(0.86f, false, 0.11f, -0.26f, 0.2f).Foot(0.86f, true, -0.12f, 0.16f, 0);
            b.At(0).Hips(0, -0.03f, 0).Chest(0.10f, 0).Head(0.1f, 0).Right(0.22f, 0.64f, 0.18f).Aim(0.02f, 1, 0.05f).Both(-0.35f).Elbows(0.5f, 0.5f);
            b.At(0.6f).Hips(0, 0.03f, -0.04f).Hip(-0.06f, 0).Chest(-0.28f, 0).Head(-0.4f, 0).Right(0.06f, 1.06f, 0.06f).Aim(0, 0.75f, -0.66f).Elbows(1, 1);
            b.At(0.86f).Still().Hips(0, 0.04f, -0.05f).Chest(-0.36f, 0).Head(-0.5f, 0).Right(0.06f, 1.08f, 0.02f).Aim(0, 0.62f, -0.78f);
            b.At(1.15f).Hips(0, -0.33f, 0.03f).Hip(0.18f, 0).Chest(0.62f, 0).Head(0.7f, 0).Right(0.05f, 0.42f, 0.34f).Aim(0, 0.35f, 0.94f).Elbows(0.4f, 0.4f);
            b.At(2.3f).Still().Hips(0, -0.35f, 0.03f).Chest(0.72f, 0).Head(0.8f, 0).Right(0.05f, 0.38f, 0.33f).Aim(0, 0.32f, 0.95f);
            b.At(3).Hips(0, -0.04f, 0).Hip(0, 0).Chest(0.10f, 0).Head(0.1f, 0).Right(0.23f, 0.64f, 0.17f).Aim(0.03f, 0.98f, 0.18f).Left(-0.17f, 0.68f, 0.2f).Elbows(0.4f, 0.3f);
            return b;
        }

        private static Blow Turn()
        {
            Blow b = Base("saint turns"); b.Strain = 0.6f;
            b.At(0).Hips(0, -0.02f, 0).Chest(0.15f, 0).Head(0.3f, 0).Right(0.23f, 0.64f, 0.17f).Aim(0.03f, 1, 0.05f).Left(-0.12f, 0.66f, 0.24f).Elbows(0.4f, 0.4f);
            b.At(0.5f).Still().Hips(0, -0.22f, 0).Hip(0.12f, 0).Chest(0.60f, 0).Head(1.0f, 0).Right(0.20f, 0.46f, 0.22f).Aim(0, 0.98f, 0.15f).Left(-0.02f, 0.62f, 0.24f);
            b.At(1.0f).Chest(0.58f, 0.08f, 0.05f).Head(1.0f, 0.1f, 0.15f); b.At(1.7f).Hips(0, 0.04f, -0.02f).Hip(-0.05f, 0).Chest(-0.22f, 0).Head(-0.35f, 0).Right(0.32f, 0.78f, 0.05f).Aim(0.08f, 1, 0).Left(-0.34f, 0.96f, 0.02f).Elbows(0.8f, 0.9f);
            b.At(2.4f).Still().Chest(-0.24f, 0).Left(-0.32f, 0.99f, 0.02f);
            b.At(3).Hips(0, -0.02f, 0).Hip(0, 0).Chest(0.06f, 0).Head(0.1f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.16f, 0.72f, 0.21f).Elbows(0.4f, 0.3f);
            return b;
        }

        private static Blow Reel()
        {
            Blow b = Base("saint reels"); b.Ease = 0.18f; b.Foot(0.1f, false, 0.13f, -0.2f, 0.5f);
            b.At(0).Hips(0, -0.02f, 0).Chest(0, 0).Head(0, 0).Right(0.24f, 0.64f, 0.14f).Aim(0.1f, 1, 0).Left(-0.18f, 0.7f, 0.18f).Elbows(0.6f, 0.6f);
            b.At(0.5f).Hips(0.02f, -0.05f, -0.10f).Hip(-0.15f, 0.2f).Chest(-0.42f, 0.4f, -0.2f).Head(-0.6f, 0.4f, -0.4f).Right(0.30f, 0.60f, -0.04f).Aim(0.30f, 0.95f, -0.1f).Left(-0.32f, 0.88f, 0.12f).Elbows(0.7f, 1);
            b.At(1.3f).Hips(0, -0.20f, 0).Hip(0.15f, 0).Chest(0.62f, 0.1f, -0.1f).Head(0.9f, 0.1f, 0.2f).Right(0.20f, 0.52f, 0.24f).Aim(-0.05f, 0.98f, 0.15f).Left(0.0f, 0.60f, 0.26f).Elbows(0.6f, 0.4f);
            b.At(2.3f).Still().Hips(0, -0.21f, 0).Chest(0.66f, 0.05f, -0.1f); b.At(3).Hips(0, -0.03f, 0).Hip(0, 0).Chest(0.10f, 0).Head(0.1f, 0).Right(0.24f, 0.64f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.16f, 0.70f, 0.21f).Elbows(0.4f, 0.3f);
            return b;
        }

        private static Blow Bow()
        {
            Blow b = Base("saint bows"); b.At(0).Hips(0, -0.02f, 0).Chest(0.1f, 0).Head(0.2f, 0).Right(0.24f, 0.65f, 0.16f).Aim(0.03f, 1, 0.05f).Left(-0.16f, 0.72f, 0.21f).Elbows(0.4f, 0.3f);
            b.At(1).Still().Hips(0, -0.05f, 0).Hip(0.1f, 0).Chest(0.55f, 0).Head(1.0f, 0).Right(0.24f, 0.60f, 0.20f).Left(-0.02f, 0.60f, 0.26f); b.At(3).Still().Chest(0.57f, 0); return b;
        }

        /// <summary>To his knees, and then the crown is too heavy.</summary>
        private static Blow Fall()
        {
            Blow b = Base("saint falls"); b.Ease = 0.3f; b.Foot(0.5f, false, 0.10f, -0.28f, 0.1f).Foot(0.5f, true, -0.10f, -0.24f, -0.1f);
            b.At(0).Hips(0, -0.02f, 0).Chest(-0.1f, 0).Head(-0.2f, 0).Right(0.24f, 0.64f, 0.14f).Aim(0.05f, 1, 0.03f).Left(-0.2f, 0.7f, 0.18f).Elbows(0.5f, 0.6f);
            b.At(0.6f).Hips(0, 0.01f, -0.04f).Chest(-0.35f, 0).Head(-0.8f, 0).Right(0.32f, 0.72f, 0.04f).Aim(0.14f, 0.99f, 0).Left(-0.34f, 0.92f, 0.04f).Elbows(0.7f, 1);
            b.At(1.3f).Still().Hips(0, -0.37f, 0).Hip(0.05f, 0).Chest(0.20f, 0).Head(0.3f, 0).Right(0.26f, 0.42f, 0.20f).Aim(0.02f, 1, 0.05f).Left(-0.20f, 0.36f, 0.22f).Elbows(0.3f, 0.3f);
            b.At(2.3f).Still().Hips(0, -0.44f, 0.05f).Hip(0.6f, 0).Chest(1.35f, 0.1f, 0.06f).Head(1.7f, 0.2f, 0.2f).Right(0.32f, 0.07f, 0.36f).Aim(0.5f, 0.06f, 0.86f).Left(-0.24f, 0.05f, 0.44f);
            return b;
        }
    }
}

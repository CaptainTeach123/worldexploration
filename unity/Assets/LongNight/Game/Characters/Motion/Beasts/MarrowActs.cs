#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Marrow Widow: slow and long in the arm. She sways as if she stood in running water. Her hands move first
    /// and her body follows them, the other way round from anything alive. Arms reach 0.38.
    /// </summary>
    internal static class MarrowActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(); all["marrow_comb"] = Comb(false); all["marrow_back"] = Comb(true); all["marrow_cast"] = Cast(); all["marrow_wring"] = Wring(); all["marrow_flood"] = Flood(); all["marrow_well"] = Well();
            all["marrow_undertow"] = Undertow(); all["turn"] = Turn(); all["reel"] = Reel(); all["bow"] = Bow(); all["dead"] = Dissolve();
        }

        private static Blow Base(string name) => new Blow(name) { Ease = 0.4f }.Stance(-0.06f, 0.05f, -0.1f, 0.06f, -0.03f, 0.2f);

        /// <summary>Wrings her hair out, over and over, with her head on one side.</summary>
        private static Blow Idle()
        {
            Blow b = Base("widow idle");
            b.At(0).Still().Hips(0, -0.03f, 0).Hip(0.05f, 0, 0.04f).Chest(0.22f, 0.10f, 0.08f).Head(0.05f, 0.1f, 0.35f).Right(0.13f, 0.60f, 0.22f).Left(-0.10f, 0.68f, 0.20f).Elbows(0.6f, 0.6f);
            b.At(0.33f).Still().Hips(0.02f, -0.025f, 0).Hip(0.05f, 0, -0.05f).Chest(0.18f, -0.12f, -0.06f).Head(0.1f, 0, 0.1f).Right(0.08f, 0.70f, 0.21f).Left(-0.14f, 0.58f, 0.21f);
            b.At(0.66f).Still().Hips(-0.02f, -0.035f, 0).Hip(0.05f, 0, 0.03f).Chest(0.26f, 0.02f, 0.05f).Head(0.1f, -0.15f, -0.25f).Right(0.12f, 0.55f, 0.22f).Left(-0.09f, 0.64f, 0.22f);
            b.Again(1, 0).Still(); return b;
        }

        /// <summary>Ten long nails drawn through the air, and later drawn back again.</summary>
        private static Blow Comb(bool back)
        {
            Blow b = Base(back ? "widow combs back" : "widow combs"); b.Strain = back ? 0.9f : 0.5f; int first = b.Keys.Count;
            b.At(0).Hips(0, -0.03f, 0).Hip(0.04f, 0.1f).Chest(0.18f, 0.1f).Head(0, 0, 0.1f).Right(0.20f, 0.56f, 0.20f).Left(-0.20f, 0.56f, 0.18f).Elbows(0.5f, 0.5f);
            b.At(0.6f).Hips(0.04f, -0.05f, -0.04f).Hip(0, 0.6f, -0.05f).Chest(0.0f, 1.2f, -0.25f).Head(0.05f, 0.1f, -0.3f).Right(0.34f, 1.00f, -0.19f).Left(-0.12f, 0.62f, 0.24f).Elbows(1, 0.4f);
            b.At(0.86f).Still().Hips(0.05f, -0.06f, -0.05f).Hip(0, 0.68f, -0.05f).Chest(-0.04f, 1.38f, -0.28f).Right(0.32f, 1.04f, -0.24f).Left(-0.10f, 0.64f, 0.26f);
            b.At(0.94f).Hips(0.01f, -0.07f, 0.01f).Hip(0.05f, 0.2f).Chest(0.20f, 0.55f, -0.05f).Right(0.42f, 0.80f, 0.12f).Left(-0.22f, 0.54f, 0.12f).Elbows(0.7f, 0.5f);
            b.At(1.4f).Hips(-0.01f, -0.09f, 0.05f).Hip(0.10f, -0.15f).Chest(0.36f, -0.2f, 0.10f).Head(0.1f, 0, 0.2f).Right(0.12f, 0.60f, 0.42f).Left(-0.32f, 0.54f, 0.02f).Elbows(0.3f, 0.6f);
            b.At(2.0f).Hips(-0.05f, -0.08f, 0.05f).Hip(0.08f, -0.55f).Chest(0.34f, -1.0f, 0.18f).Right(-0.24f, 0.50f, 0.30f).Left(-0.32f, 0.60f, -0.16f);
            b.At(2.35f).Still().Hip(0.08f, -0.6f).Chest(0.30f, -1.2f, 0.18f).Right(-0.32f, 0.52f, 0.18f).Left(-0.30f, 0.62f, -0.20f);
            b.At(3).Hips(0, -0.04f, 0.01f).Hip(0.05f, -0.1f).Chest(0.20f, -0.2f).Head(0, 0, 0.1f).Right(0.12f, 0.58f, 0.22f).Left(-0.24f, 0.56f, 0.10f).Elbows(0.5f, 0.5f);
            if (back) { for (int i = first; i < b.Keys.Count; i++) b.Keys[i].Mirror(); b.Keys[first].Chest(0.28f, -0.8f, 0.1f).Right(-0.24f, 0.52f, 0.22f).Left(-0.30f, 0.62f, -0.12f); }
            return b;
        }

        /// <summary>An arm far behind her, as if it held a net, and then all of it thrown forward along the ground.</summary>
        private static Blow Cast()
        {
            Blow b = Base("widow casts"); b.Strain = 0.6f; b.Lands = 1.2f;
            b.At(0).Hips(0, -0.03f, 0).Hip(0.04f, 0.1f).Chest(0.15f, 0.2f).Right(0.20f, 0.56f, 0.18f).Left(-0.18f, 0.58f, 0.2f).Elbows(0.5f, 0.5f);
            b.At(0.4f).Hips(0.03f, -0.07f, -0.02f).Hip(0.02f, 0.6f).Chest(0.20f, 1.1f, -0.15f).Head(0, 0.1f).Right(0.36f, 0.42f, -0.20f).Left(-0.05f, 0.66f, 0.34f).Elbows(0.5f, 0.6f);
            b.At(0.84f).Still().Hips(0.05f, -0.06f, -0.08f).Hip(-0.04f, 0.75f).Chest(-0.12f, 1.45f, -0.32f).Right(0.24f, 0.92f, -0.36f).Left(-0.02f, 0.80f, 0.38f).Elbows(1, 0.7f);
            b.At(1.12f).Hips(0, -0.12f, 0.09f).Hip(0.20f, -0.1f).Chest(0.55f, -0.25f, 0.05f).Head(-0.2f, 0).Right(0.06f, 0.72f, 0.46f).Left(-0.30f, 0.52f, 0.0f).Elbows(0.5f, 0.5f);
            b.At(1.9f).Still().Hips(0, -0.14f, 0.10f).Hip(0.22f, -0.15f).Chest(0.62f, -0.4f, 0.06f).Right(0.02f, 0.56f, 0.47f).Left(-0.32f, 0.54f, -0.06f);
            // She draws the line in, hand over hand.
            b.At(2.4f).Hips(0, -0.06f, -0.02f).Hip(0.05f, 0.2f).Chest(0.20f, 0.35f).Right(0.20f, 0.60f, 0.10f).Left(-0.10f, 0.66f, 0.38f);
            b.At(3).Hips(0, -0.05f, -0.02f).Hip(0.05f, -0.1f).Chest(0.22f, -0.2f).Right(0.12f, 0.66f, 0.36f).Left(-0.20f, 0.60f, 0.10f);
            return b;
        }

        /// <summary>Both hands wide, and then closed on one throat.</summary>
        private static Blow Wring()
        {
            Blow b = Base("widow wrings"); b.Strain = 1; b.Lands = 1.3f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0.18f, 0).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.6f, 0.6f);
            b.At(0.84f).Still().Hips(0, 0.0f, -0.06f).Hip(-0.08f, 0).Chest(-0.22f, 0).Head(0.35f, 0, 0.3f).Right(0.40f, 0.98f, 0.06f).Left(-0.40f, 0.98f, 0.06f).Elbows(1, 1);
            b.At(0.94f).Hips(0, -0.05f, 0.02f).Hip(0.08f, 0).Chest(0.20f, 0).Right(0.30f, 0.80f, 0.30f).Left(-0.30f, 0.80f, 0.30f);
            b.At(1.3f).Hips(0, -0.10f, 0.08f).Hip(0.18f, 0).Chest(0.48f, 0).Head(0.1f, 0, 0.4f).Right(0.045f, 0.62f, 0.42f).Left(-0.045f, 0.62f, 0.42f).Elbows(0.8f, 0.8f);
            b.At(1.8f).Hips(0, -0.11f, 0.08f).Chest(0.52f, 0.25f, 0.1f).Right(0.07f, 0.55f, 0.41f).Left(-0.05f, 0.65f, 0.40f);
            b.At(2.3f).Still().Hips(0, -0.10f, 0.07f).Chest(0.50f, -0.25f, -0.1f).Head(0.1f, 0, -0.2f).Right(0.05f, 0.65f, 0.40f).Left(-0.07f, 0.54f, 0.41f);
            b.At(3).Hips(0, -0.03f, 0).Hip(0.05f, 0).Chest(0.20f, 0).Head(0, 0, 0.1f).Right(0.18f, 0.57f, 0.22f).Left(-0.18f, 0.57f, 0.22f).Elbows(0.6f, 0.6f);
            return b;
        }

        /// <summary>Palms up from the ground, and the river stands up with them.</summary>
        private static Blow Flood()
        {
            Blow b = Base("widow raises the river"); b.Strain = 0.9f; b.Lands = 1.2f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0.18f, 0).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.5f, 0.5f);
            b.At(0.26f).Still().Hips(0, -0.20f, 0.02f).Hip(0.25f, 0).Chest(0.78f, 0).Head(0.4f, 0).Right(0.24f, 0.16f, 0.34f).Left(-0.24f, 0.16f, 0.34f).Elbows(0.3f, 0.3f);
            b.At(0.86f).Still().Hips(0, 0.02f, -0.07f).Hip(-0.12f, 0).Chest(-0.36f, 0).Head(-0.45f, 0).Right(0.25f, 1.13f, 0.02f).Left(-0.25f, 1.13f, 0.02f).Elbows(0.8f, 0.8f);
            b.At(1.12f).Hips(0, -0.07f, 0.07f).Hip(0.12f, 0).Chest(0.42f, 0).Head(0, 0).Right(0.18f, 0.80f, 0.41f).Left(-0.18f, 0.80f, 0.41f).Elbows(0.6f, 0.6f);
            b.At(1.9f).Still().Hips(0, -0.09f, 0.08f).Chest(0.50f, 0).Right(0.20f, 0.72f, 0.42f).Left(-0.20f, 0.72f, 0.42f);
            b.At(3).Hips(0, -0.03f, 0).Hip(0.05f, 0).Chest(0.18f, 0).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.5f, 0.5f);
            return b;
        }

        /// <summary>Arms wide, the head back, and her hair falls open.</summary>
        private static Blow Well()
        {
            Blow b = Base("widow opens the well"); b.Strain = 0.8f; b.Lands = 1.1f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0.18f, 0).Right(0.18f, 0.58f, 0.2f).Left(-0.18f, 0.58f, 0.2f).Elbows(0.6f, 0.6f);
            b.At(0.3f).Hips(0, -0.09f, 0.01f).Hip(0.1f, 0).Chest(0.45f, 0).Head(0.4f, 0).Right(-0.08f, 0.70f, 0.20f).Left(0.08f, 0.72f, 0.24f).Elbows(1, 1);
            b.At(0.86f).Still().Hips(0, -0.01f, -0.05f).Hip(-0.08f, 0).Chest(-0.30f, 0).Head(-0.6f, 0).Right(0.46f, 0.88f, -0.04f).Left(-0.46f, 0.88f, -0.04f).Elbows(0.9f, 0.9f);
            b.At(1.3f).Hips(0, -0.03f, -0.03f).Chest(-0.12f, 0).Right(0.47f, 0.72f, 0.05f).Left(-0.47f, 0.72f, 0.05f);
            b.At(2.2f).Still().Hips(0, -0.05f, 0).Hip(0, 0).Chest(0.05f, 0).Head(-0.2f, 0).Right(0.42f, 0.62f, 0.12f).Left(-0.42f, 0.62f, 0.12f);
            b.At(3).Hips(0, -0.03f, 0).Hip(0.05f, 0).Chest(0.18f, 0).Head(0, 0, 0.1f).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.5f, 0.5f);
            return b;
        }

        /// <summary>She grows until she stands over everything, and then drops as if the ground had let go.</summary>
        private static Blow Undertow()
        {
            Blow b = Base("widow undertow"); b.Strain = 1.6f; b.Lands = 1.2f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0.18f, 0).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.6f, 0.6f);
            b.At(0.7f).Hips(0, 0.13f, -0.02f).Hip(0, 0).Chest(-0.10f, 0).Head(0.4f, 0).Right(0.32f, 1.08f, 0.04f).Left(-0.32f, 1.08f, 0.04f).Elbows(1, 1);
            b.At(0.88f).Still().Hips(0, 0.15f, -0.03f).Chest(-0.18f, 0).Head(0.45f, 0).Right(0.26f, 1.14f, 0.0f).Left(-0.26f, 1.14f, 0.0f);
            b.At(1.12f).Hips(0, -0.28f, 0.04f).Hip(0.25f, 0).Chest(0.80f, 0).Head(0.3f, 0).Right(0.36f, 0.12f, 0.24f).Left(-0.36f, 0.12f, 0.24f).Elbows(0.4f, 0.4f);
            b.At(2.2f).Still().Hips(0, -0.31f, 0.03f).Hip(0.28f, 0).Chest(0.88f, 0).Right(0.38f, 0.07f, 0.24f).Left(-0.38f, 0.07f, 0.24f);
            b.At(3).Hips(0, -0.05f, 0).Hip(0.05f, 0).Chest(0.22f, 0).Head(0, 0, 0.1f).Right(0.20f, 0.54f, 0.2f).Left(-0.20f, 0.54f, 0.2f).Elbows(0.6f, 0.6f);
            return b;
        }

        private static Blow Turn()
        {
            Blow b = Base("widow turns"); b.Strain = 2;
            b.At(0).Hips(0, -0.05f, 0).Chest(0.3f, 0).Right(0.18f, 0.6f, 0.2f).Left(-0.18f, 0.6f, 0.2f).Elbows(0.6f, 0.6f);
            b.At(0.5f).Still().Hips(0, -0.16f, 0.02f).Hip(0.2f, 0).Chest(0.75f, 0.2f).Head(0.6f, 0).Right(0.10f, 0.72f, 0.24f).Left(-0.10f, 0.72f, 0.24f).Elbows(1, 1);
            b.At(1.0f).Chest(0.70f, -0.25f); b.At(1.6f).Hips(0, 0.06f, -0.06f).Hip(-0.12f, 0).Chest(-0.50f, 0).Head(-0.7f, 0, 0.3f).Right(0.38f, 0.98f, -0.10f).Left(-0.38f, 0.98f, -0.10f);
            b.At(2.35f).Still().Hips(0, 0.06f, -0.06f).Chest(-0.52f, 0.1f).Head(-0.6f, 0.1f, -0.4f).Right(0.42f, 0.86f, -0.12f).Left(-0.42f, 0.86f, -0.12f);
            b.At(3).Hips(0, -0.03f, 0).Hip(0.05f, 0).Chest(0.18f, 0).Head(0, 0, 0.1f).Right(0.20f, 0.56f, 0.2f).Left(-0.20f, 0.56f, 0.2f).Elbows(0.6f, 0.6f);
            return b;
        }

        private static Blow Reel()
        {
            Blow b = Base("widow reels"); b.Ease = 0.16f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0.1f, 0).Right(0.22f, 0.6f, 0.16f).Left(-0.22f, 0.6f, 0.16f).Elbows(0.7f, 0.7f);
            b.At(0.45f).Hips(0, -0.04f, -0.10f).Hip(-0.2f, -0.2f).Chest(-0.55f, -0.4f, 0.25f).Head(-0.6f, 0, 0.5f).Right(0.30f, 0.98f, 0.10f).Left(-0.40f, 0.80f, -0.10f).Elbows(1, 1);
            b.At(1.3f).Hips(0, -0.20f, -0.02f).Hip(0.2f, 0).Chest(0.80f, 0.1f, 0.1f).Head(0.6f, 0).Right(0.06f, 0.70f, 0.24f).Left(-0.04f, 0.76f, 0.24f).Elbows(0.9f, 0.9f);
            b.At(2.3f).Still().Hips(0, -0.21f, -0.02f).Chest(0.85f, -0.15f, 0.1f); b.At(3).Hips(0, -0.04f, 0).Hip(0.05f, 0).Chest(0.24f, 0).Head(0, 0).Right(0.18f, 0.56f, 0.2f).Left(-0.18f, 0.56f, 0.2f).Elbows(0.6f, 0.6f);
            return b;
        }

        private static Blow Bow()
        {
            Blow b = Base("widow bows"); b.At(0).Hips(0, -0.03f, 0).Chest(0.2f, 0).Right(0.18f, 0.56f, 0.2f).Left(-0.18f, 0.56f, 0.2f).Elbows(0.4f, 0.4f);
            b.At(1).Still().Hips(0, -0.24f, 0).Hip(0.2f, 0).Chest(0.78f, 0).Head(0.6f, 0).Right(0.06f, 0.52f, 0.28f).Left(-0.06f, 0.52f, 0.28f); b.At(3).Still().Chest(0.80f, 0); return b;
        }

        /// <summary>She pours herself back into the river.</summary>
        private static Blow Dissolve()
        {
            Blow b = Base("widow falls"); b.Ease = 0.25f;
            b.At(0).Hips(0, -0.03f, 0).Chest(0, 0).Right(0.22f, 0.6f, 0.16f).Left(-0.22f, 0.6f, 0.16f).Elbows(0.7f, 0.7f);
            b.At(0.6f).Hips(0, 0.05f, -0.05f).Hip(-0.15f, 0).Chest(-0.55f, 0.1f).Head(-0.9f, 0).Right(0.30f, 1.08f, 0.04f).Left(-0.34f, 1.02f, 0.02f).Elbows(1, 1);
            b.At(1.3f).Hips(0, -0.24f, 0).Hip(0.15f, 0).Chest(0.55f, 0.1f, 0.1f).Head(0.5f, 0, 0.3f).Right(0.18f, 0.56f, 0.30f).Left(-0.20f, 0.40f, 0.28f).Elbows(0.6f, 0.6f);
            b.At(2.3f).Still().Hips(0, -0.46f, 0.02f).Hip(0.6f, 0).Chest(1.35f, 0.15f, 0.12f).Head(0.7f, 0.3f, 0.2f).Right(0.24f, 0.05f, 0.40f).Left(-0.22f, 0.05f, 0.42f).Elbows(0.3f, 0.3f);
            return b;
        }
    }
}

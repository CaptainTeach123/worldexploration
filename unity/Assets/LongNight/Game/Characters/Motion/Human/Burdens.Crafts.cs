#nullable enable
using LongNight.Rules;

namespace LongNight.Motion
{
    // What traders do in their shops. Lengths are shares of the height of a body: a counter stands at 0.55, a shelf at 0.8.
    internal static partial class Works
    {
        private static void Crafts()
        {
            Knead(); Oven(); Stack(); Weigh(); Write(); Drip(); Tap(); Stoke(); Dip(); Stir(); Bundle(); Browse(); Pay(); Seated();
        }

        private static void Knead()
        {
            // The heels of both hands, with the whole back behind them. Then the dough is folded over and turned.
            Blow b = New(Shopwork.Knead, 2.6f).Stance(-0.08f, 0.05f, 0, 0.09f, -0.07f, 0.4f);
            b.At(0).Hips(0, -0.015f, -0.01f).Hip(0.10f, 0).Chest(0.30f, 0).Head(0.35f, 0).Right(0.05f, 0.56f, 0.20f).Left(-0.05f, 0.56f, 0.20f).Elbows(0.3f, 0.3f);
            b.At(0.22f).Hips(0, -0.035f, 0.03f).Hip(0.16f, 0).Chest(0.46f, 0.04f).Right(0.045f, 0.535f, 0.31f).Left(-0.045f, 0.535f, 0.31f); b.At(0.32f).Still().Hips(0, -0.04f, 0.035f);
            b.At(0.46f).Hips(0, -0.015f, -0.005f).Chest(0.30f, -0.06f).Right(0.07f, 0.60f, 0.24f).Left(-0.05f, 0.55f, 0.20f); b.At(0.58f).Right(-0.01f, 0.575f, 0.25f).Chest(0.32f, 0.10f);
            b.At(0.78f).Hips(0, -0.035f, 0.03f).Hip(0.16f, 0).Chest(0.46f, -0.04f).Right(0.03f, 0.535f, 0.30f).Left(-0.06f, 0.535f, 0.31f); b.Again(1, 0);
        }

        private static void Oven()
        {
            // The peel goes in with a long push, a jerk leaves the loaf, and she looks after it with a hand against the heat.
            Blow b = New(Shopwork.Oven, 6.4f).Stance(-0.07f, 0.09f, -0.2f, 0.10f, -0.09f, 0.5f);
            b.At(0).Hips(0, -0.01f, -0.03f).Hip(0.04f, 0.2f).Chest(0.10f, 0.25f).Head(0.10f, -0.2f).Right(0.14f, 0.56f, 0.06f).Left(-0.02f, 0.58f, 0.22f).Elbows(0.6f, 0.3f);
            b.At(0.18f).Hips(0, -0.035f, 0.04f).Hip(0.14f, 0.05f).Chest(0.34f, 0.10f).Head(0.05f, 0).Right(0.09f, 0.56f, 0.24f).Left(-0.02f, 0.565f, 0.33f); b.At(0.24f).Still().Hips(0, -0.04f, 0.045f);
            b.At(0.28f).Hips(0, -0.02f, -0.01f).Chest(0.20f, 0.20f).Right(0.12f, 0.57f, 0.12f).Left(-0.02f, 0.575f, 0.26f); b.At(0.42f).Hips(0, 0, -0.02f).Hip(0.02f, 0.1f).Chest(0.06f, 0.15f).Right(0.15f, 0.55f, 0.05f).Left(-0.03f, 0.57f, 0.20f);
            b.At(0.55f).Hips(0, -0.05f, 0.01f).Hip(0.14f, 0).Chest(0.30f, -0.08f).Head(0.10f, 0.05f).Left(-0.05f, 0.80f, 0.22f).Right(0.15f, 0.54f, 0.08f).Elbows(0.4f, 0.7f); b.At(0.82f).Still().Head(0.05f, -0.1f); b.Again(1, 0);
        }

        private static void Stack()
        {
            // From the counter to the shelf, a little further along each time, and each thing is turned until it faces the room.
            Blow b = New(Shopwork.Stack, 5.2f).Stance(-0.07f, 0.04f, 0, 0.08f, -0.05f, 0.3f);
            b.At(0).Still().Hips(0, -0.02f, 0).Hip(0.06f, 0).Chest(0.24f, 0.10f).Head(0.25f, 0).Right(0.08f, 0.52f, 0.22f).Left(-0.08f, 0.52f, 0.22f).Elbows(0.3f, 0.3f);
            b.At(0.20f).Hips(0, 0.004f, 0.01f).Hip(0, 0).Chest(0, 0.05f).Head(-0.12f, 0.1f).Right(0.09f, 0.82f, 0.25f).Left(-0.06f, 0.80f, 0.25f).Elbows(0.6f, 0.5f); b.At(0.28f).Still().Right(0.08f, 0.82f, 0.28f).Left(-0.05f, 0.81f, 0.28f);
            b.At(0.36f).Right(0.10f, 0.83f, 0.27f).Left(-0.04f, 0.82f, 0.28f); b.At(0.48f).Hips(0, -0.004f, -0.01f).Chest(-0.02f, 0).Head(-0.05f, -0.1f).Right(0.15f, 0.56f, 0.12f).Left(-0.15f, 0.55f, 0.12f).Elbows(0.2f, 0.2f);
            b.At(0.66f).Still().Head(-0.08f, 0.15f); b.At(0.82f).Hips(0, -0.02f, 0).Hip(0.06f, 0).Chest(0.22f, 0.10f).Head(0.25f, 0.05f).Right(0.10f, 0.54f, 0.20f).Left(-0.08f, 0.53f, 0.20f); b.Again(1, 0).Still();
        }

        private static void Weigh()
        {
            // One hand holds the beam at the height of the eyes. The other adds a little, and takes a little away.
            Blow b = New(Shopwork.Weigh, 7.2f); b.At(0).Still().Hips(0.008f, -0.008f, 0).Hip(0.04f, 0).Chest(0.10f, 0.05f).Head(0.02f, -0.08f).Left(-0.05f, 0.83f, 0.23f).Right(0.09f, 0.56f, 0.20f).Elbows(0.3f, 0.7f);
            b.At(0.16f).Right(0.06f, 0.70f, 0.25f).Head(0.10f, -0.05f); b.At(0.24f).Still().Right(0.055f, 0.69f, 0.255f); b.At(0.38f).Still().Right(0.10f, 0.57f, 0.20f).Head(-0.02f, -0.12f).Left(-0.05f, 0.835f, 0.23f);
            b.At(0.55f).Still().Head(-0.03f, -0.02f, 0.06f); b.At(0.66f).Right(0.06f, 0.69f, 0.25f).Head(0.08f, -0.05f); b.At(0.74f).Still().Right(0.08f, 0.66f, 0.22f); b.Again(1, 0).Still();
        }

        private static void Write()
        {
            Blow b = New(Shopwork.Write, 6.0f); b.At(0).Still().Hips(-0.006f, -0.02f, 0.01f).Hip(0.10f, 0).Chest(0.34f, 0.06f).Head(0.38f, 0.06f).Left(-0.12f, 0.565f, 0.24f).Right(0.03f, 0.575f, 0.26f).Elbows(0.4f, 0.4f);
            for (int i = 1; i <= 7; i++) b.At(0.07f * i).Right(0.03f + 0.012f * i, 0.575f + (i % 2 == 0 ? 0.004f : 0), 0.262f - (i % 2) * 0.006f);
            b.At(0.56f).Right(0.17f, 0.60f, 0.23f).Head(0.30f, 0.25f); b.At(0.62f).Still().Right(0.17f, 0.585f, 0.235f); b.At(0.72f).Right(0.05f, 0.62f, 0.24f).Head(0.05f, 0.0f).Chest(0.26f, 0); b.At(0.88f).Still().Right(0.03f, 0.63f, 0.23f).Head(0.0f, -0.10f); b.Again(1, 0).Still();
        }

        private static void Drip()
        {
            // Bent to the glass, waiting for one drop. A finger taps the copper, and she straightens with a sigh.
            Blow b = New(Shopwork.Drip, 8.6f); b.At(0).Still().Hips(0, -0.05f, -0.01f).Hip(0.20f, 0).Chest(0.36f, 0.05f).Head(0.05f, 0.1f).Right(0.12f, 0.54f, 0.21f).Left(-0.12f, 0.54f, 0.21f).Elbows(0.3f, 0.3f);
            b.At(0.34f).Still().Hips(0.004f, -0.055f, 0).Head(0.02f, 0.16f); b.At(0.42f).Right(0.03f, 0.74f, 0.29f).Elbows(0.6f, 0.3f); b.At(0.45f).Right(0.03f, 0.73f, 0.305f); b.At(0.48f).Right(0.03f, 0.74f, 0.29f); b.At(0.51f).Right(0.03f, 0.73f, 0.305f);
            b.At(0.66f).Hips(0, -0.004f, -0.01f).Hip(0, 0).Chest(-0.02f, 0).Head(0.10f, 0).Right(0.14f, 0.55f, 0.08f).Left(-0.05f, 0.62f, 0.17f); b.At(0.80f).Still().Chest(0.02f, 0).Head(0.18f, 0.05f); b.Again(1, 0).Still();
        }

        private static void Tap()
        {
            // The mug is held low under the tap, slowly raised as it fills, and lifted to the light.
            Blow b = New(Shopwork.Tap, 6.8f).Stance(-0.08f, 0.07f, 0, 0.09f, -0.06f, 0.4f); b.At(0).Hips(0, -0.09f, -0.02f).Hip(0.28f, 0.05f).Chest(0.52f, 0.05f).Head(0.30f, 0).Left(-0.03f, 0.40f, 0.28f).Right(0.05f, 0.47f, 0.28f).Elbows(0.4f, 0.3f);
            b.At(0.08f).Right(0.03f, 0.47f, 0.29f); b.At(0.45f).Still().Hips(0, -0.085f, -0.02f).Left(-0.03f, 0.415f, 0.285f); b.At(0.52f).Right(0.06f, 0.48f, 0.27f);
            b.At(0.68f).Hips(0, 0, 0).Hip(0, 0).Chest(-0.02f, -0.05f).Head(-0.10f, -0.15f).Left(-0.08f, 0.82f, 0.22f).Right(0.15f, 0.54f, 0.10f).Elbows(0.2f, 0.7f); b.At(0.80f).Still().Left(-0.07f, 0.83f, 0.22f); b.Again(1, 0);
        }

        private static void Stoke()
        {
            // A log from the pile, laid and not thrown, and then the iron goes between the embers.
            Blow b = New(Shopwork.Stoke, 6.2f).Stance(-0.09f, 0.08f, 0, 0.10f, -0.07f, 0.5f); b.At(0).Hips(0, -0.05f, -0.02f).Hip(0.18f, 0.1f).Chest(0.42f, 0.15f).Head(0.10f, -0.1f).Right(0.12f, 0.48f, 0.22f).Left(-0.02f, 0.46f, 0.26f).Elbows(0.4f, 0.3f);
            b.At(0.16f).Hips(0, -0.075f, 0.02f).Chest(0.56f, 0.05f).Right(0.07f, 0.40f, 0.33f).Left(-0.05f, 0.42f, 0.31f); b.At(0.24f).Still().Right(0.09f, 0.40f, 0.32f); b.At(0.34f).Hips(0, -0.04f, -0.01f).Chest(0.36f, 0.12f).Right(0.13f, 0.52f, 0.20f);
            for (int i = 0; i < 3; i++) { b.At(0.44f + i * 0.14f).Hips(0, -0.055f, 0.02f).Chest(0.46f, 0).Right(0.06f, 0.44f, 0.33f); b.At(0.51f + i * 0.14f).Hips(0, -0.045f, -0.005f).Chest(0.40f, 0.08f).Right(0.09f, 0.47f, 0.25f); }
            b.Again(1, 0);
        }

        private static void Dip()
        {
            // A rod of wicks: down until the hands almost touch the tallow, up, and a long wait while it runs off.
            Blow b = New(Shopwork.Dip, 7.0f).Stance(-0.08f, 0.04f, 0, 0.09f, -0.04f, 0.3f); b.At(0).Still().Hips(0, 0, 0).Chest(0.02f, 0).Head(0.12f, 0).Right(0.12f, 0.78f, 0.27f).Left(-0.12f, 0.78f, 0.27f).Elbows(0.6f, 0.6f);
            b.At(0.18f).Hips(0, -0.05f, 0.01f).Hip(0.16f, 0).Chest(0.34f, 0).Head(0.34f, 0).Right(0.12f, 0.55f, 0.30f).Left(-0.12f, 0.55f, 0.30f).Elbows(0.3f, 0.3f); b.At(0.26f).Still().Right(0.12f, 0.545f, 0.30f).Left(-0.12f, 0.545f, 0.30f);
            b.At(0.48f).Hips(0, 0, 0).Hip(0, 0).Chest(0.02f, 0).Head(0.10f, 0).Right(0.12f, 0.79f, 0.28f).Left(-0.12f, 0.79f, 0.28f).Elbows(0.6f, 0.6f); b.At(0.72f).Still().Head(0.16f, 0.15f).Hips(0.006f, 0, 0); b.At(0.86f).Still().Head(0.14f, -0.12f); b.Again(1, 0).Still();
        }

        private static void Stir()
        {
            Blow b = New(Shopwork.Stir, 3.4f).Stance(-0.09f, 0.05f, 0, 0.10f, -0.05f, 0.4f); b.At(0).Hips(0, -0.02f, 0.01f).Hip(0.10f, 0).Chest(0.28f, 0.10f).Head(0.35f, 0).Right(0.10f, 0.64f, 0.27f).Left(0.03f, 0.73f, 0.24f).Elbows(0.5f, 0.5f);
            b.At(0.25f).Hips(0.012f, -0.025f, 0.02f).Chest(0.34f, 0).Right(0.02f, 0.64f, 0.33f).Left(0.0f, 0.73f, 0.28f); b.At(0.5f).Hips(0, -0.02f, 0.01f).Chest(0.30f, -0.12f).Right(-0.05f, 0.64f, 0.27f).Left(-0.04f, 0.73f, 0.25f); b.At(0.75f).Hips(-0.012f, -0.018f, 0).Chest(0.24f, 0).Right(0.03f, 0.64f, 0.21f).Left(0.0f, 0.73f, 0.20f); b.Again(1, 0);
        }

        private static void Bundle()
        {
            // A cord round the wood, pulled tight against the knee, and a knot.
            Blow b = New(Shopwork.Bundle, 5.4f).Stance(-0.09f, 0.08f, 0, 0.10f, -0.05f, 0.4f); b.At(0).Hips(0, -0.10f, -0.03f).Hip(0.25f, 0).Chest(0.52f, 0).Head(0.40f, 0).Right(0.10f, 0.38f, 0.26f).Left(-0.10f, 0.38f, 0.26f).Elbows(0.4f, 0.4f);
            b.At(0.20f).Right(-0.02f, 0.40f, 0.30f).Left(0.02f, 0.37f, 0.28f); b.At(0.34f).Hips(0, -0.09f, -0.04f).Chest(0.44f, 0).Right(0.17f, 0.45f, 0.20f).Left(-0.17f, 0.45f, 0.20f).Elbows(0.7f, 0.7f); b.At(0.46f).Still().Chest(0.42f, 0).Right(0.19f, 0.46f, 0.18f).Left(-0.19f, 0.46f, 0.18f);
            b.At(0.60f).Hips(0, -0.10f, -0.03f).Chest(0.52f, 0).Right(0.02f, 0.40f, 0.28f).Left(-0.02f, 0.40f, 0.28f).Elbows(0.4f, 0.4f); b.At(0.70f).Right(-0.01f, 0.41f, 0.29f).Left(0.01f, 0.40f, 0.27f); b.At(0.80f).Right(0.06f, 0.42f, 0.26f).Left(-0.06f, 0.42f, 0.26f); b.Again(1, 0);
        }

        private static void Browse()
        {
            // Something is taken up, turned to the light, thought about, and put back. The other hand feels for the purse.
            Blow b = New(Shopwork.Browse, 9.0f); b.At(0).Still().Hips(0.012f, 0, 0).Chest(0.04f, 0.05f).Head(0.10f, 0.2f).Right(0.15f, 0.54f, 0.08f).Left(-0.12f, 0.60f, 0.12f).Elbows(0.1f, 0.4f); b.At(0.14f).Chest(0.14f, 0).Head(0.12f, 0.05f).Right(0.06f, 0.68f, 0.30f).Elbows(0.4f, 0.4f);
            b.At(0.20f).Still().Right(0.05f, 0.68f, 0.31f); b.At(0.34f).Hips(-0.008f, 0, 0).Chest(0.02f, 0).Head(0.28f, 0).Right(0.03f, 0.72f, 0.18f).Elbows(0.5f, 0.4f); b.At(0.46f).Still().Head(0.24f, -0.05f, 0.08f).Right(0.035f, 0.735f, 0.18f); b.At(0.58f).Still().Head(0.26f, 0.05f, -0.05f);
            b.At(0.70f).Chest(0.14f, 0).Head(0.12f, 0.05f).Right(0.06f, 0.68f, 0.30f); b.At(0.84f).Still().Hips(0.012f, 0, 0).Chest(0.03f, -0.1f).Head(0.02f, -0.3f).Right(0.15f, 0.55f, 0.09f).Elbows(0.1f, 0.4f); b.Again(1, 0).Still();
        }

        private static void Pay()
        {
            // Coin by coin out of the left hand on to the counter, and a last one that is hard to let go.
            Blow b = New(Shopwork.Pay, 5.6f); b.At(0).Still().Hips(0, -0.006f, 0).Chest(0.12f, 0).Head(0.40f, -0.05f).Left(-0.04f, 0.63f, 0.17f).Right(0.03f, 0.65f, 0.17f).Elbows(0.3f, 0.3f);
            for (int i = 0; i < 3; i++) { b.At(0.10f + i * 0.18f).Chest(0.20f, -0.04f).Head(0.32f, 0).Right(0.05f + i * 0.015f, 0.575f, 0.31f); b.At(0.19f + i * 0.18f).Chest(0.13f, 0).Head(0.40f, -0.05f).Right(0.015f, 0.65f, 0.175f); }
            b.At(0.68f).Chest(0.20f, 0).Head(0.10f, 0).Right(0.06f, 0.58f, 0.31f); b.At(0.86f).Still().Right(0.065f, 0.575f, 0.315f).Head(0.02f, 0.05f); b.Again(1, 0);
        }

        private static void Seated()
        {
            // On a stool with the feet well out: the mug goes from the knee to the mouth and back, and for a long time nowhere.
            Blow b = New(Shopwork.Seated, 13).Stance(-0.09f, 0.17f, -0.1f, 0.09f, 0.15f, 0.1f); b.At(0).Still().Hips(0, -0.245f, -0.06f).Hip(0.02f, 0).Chest(0.26f, 0.05f).Head(0.10f, 0).Right(0.10f, 0.44f, 0.20f).Left(-0.10f, 0.36f, 0.16f).Elbows(0.3f, 0.3f);
            b.At(0.14f).Chest(0.10f, 0).Head(-0.06f, 0).Right(0.05f, 0.62f, 0.14f).Elbows(0.7f, 0.3f); b.At(0.19f).Chest(0.04f, 0).Head(-0.30f, 0).Right(0.045f, 0.66f, 0.13f); b.At(0.26f).Still().Head(-0.34f, 0); b.At(0.34f).Chest(0.20f, 0).Head(0.05f, 0.1f).Right(0.10f, 0.46f, 0.20f).Elbows(0.3f, 0.3f);
            b.At(0.55f).Still().Chest(0.30f, -0.05f).Head(0.22f, -0.25f); b.At(0.70f).Still().Chest(0.27f, 0.08f).Head(0.02f, 0.35f); b.At(0.84f).Still().Chest(0.32f, 0).Head(0.30f, 0); b.Again(1, 0).Still();
        }
    }
}

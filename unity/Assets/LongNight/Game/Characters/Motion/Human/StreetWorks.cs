#nullable enable
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Motion
{
    /// <summary>
    /// What people do in the streets when they are not at work: they meet, haggle, wait, lean, beg, cough and cross themselves.
    /// Whatever two do together is written twice, once for each of them, over the same length: while one speaks the other
    /// listens, and then they change over. Those run at the same rate for everybody, so that they stay together.
    /// </summary>
    internal static partial class Works
    {
        private static readonly HashSet<string> Shared = new HashSet<string>();
        /// <summary>Two or more do this together, so nobody does it a little faster than the others.</summary>
        public static bool KeepsTime(string name) => Shared.Contains(name);
        private static Blow Pair(string name, float seconds) { Shared.Add(name); return New(name, seconds); }

        /// <summary>Hands where they hang by themselves.</summary>
        private static Key Loose(this Key k) => k.Hips(0.008f, 0, 0).Hip(0, 0).Chest(0.02f, 0).Head(0, 0).Right(0.165f, 0.53f, 0.045f).Left(-0.165f, 0.53f, 0.045f).Elbows(0, 0);

        private static void Streets()
        {
            Greet(); Hail(); Converse(); Haggle(); Whisper(); Comfort(); Handing(); Lean(); Sit(); Beg(); Cough(); Cross(); LookUp(); Wait(); Shrug();
            Stretch(); Yawn(); RubHands(); StampFeet(); Point(); Weep(); Scratch(); Swat(); Coins(); Peer(); Slops(); CallOut(); Toll(); Cense();
            Scrub(); Hang(); Chop(); Nail(); Saw(); Hoist(); Applaud();
        }

        // --- With somebody ---

        private static void Greet()
        {
            Blow b = Pair(Pastime.Greet, 3); b.At(0).Still().Loose(); b.At(0.16f).Chest(0.03f, 0).Head(-0.08f, 0).Right(0.12f, 0.60f, 0.14f).Elbows(0.2f, 0);
            b.At(0.32f).Still().Hips(0, -0.006f, 0).Chest(0.20f, 0).Head(0.34f, 0).Right(0.03f, 0.72f, 0.14f).Elbows(0.3f, 0); b.At(0.48f).Still().Chest(0.17f, 0).Head(0.28f, 0.04f); b.At(0.70f).Chest(0.02f, 0).Head(-0.03f, 0.05f).Right(0.13f, 0.58f, 0.12f).Elbows(0.1f, 0); b.Again(1, 0).Still();
        }

        private static void Hail()
        {
            Blow b = New(Pastime.Hail, 3.4f); b.At(0).Still().Loose(); b.At(0.20f).Chest(-0.04f, 0.10f).Head(-0.10f, 0).Right(0.20f, 0.98f, 0.12f).Elbows(0.5f, 0); b.At(0.29f).Right(0.25f, 1.00f, 0.10f); b.At(0.37f).Right(0.18f, 1.01f, 0.13f); b.At(0.45f).Right(0.25f, 1.00f, 0.10f); b.At(0.53f).Still().Right(0.20f, 0.97f, 0.12f); b.At(0.78f).Still().Loose(); b.Again(1, 0).Still();
        }

        /// <summary>One tells something with both hands, the other nods, doubts it and shakes the head. After half of the time they change over.</summary>
        private static void Converse()
        {
            const float Long = 11;
            void Tells(Blow b, float t)
            {
                b.At(t).Still().Hips(0.006f, -0.004f, 0).Chest(0.06f, 0.05f).Head(0, 0).Right(0.10f, 0.60f, 0.17f).Left(-0.12f, 0.57f, 0.13f).Elbows(0.2f, 0.1f); b.At(t + 0.07f).Chest(0.10f, -0.08f).Head(0.05f, 0.08f).Right(0.13f, 0.70f, 0.27f).Elbows(0.3f, 0.1f); b.At(t + 0.12f).Right(0.17f, 0.67f, 0.25f); b.At(t + 0.17f).Chest(0.06f, 0.06f).Head(-0.03f, -0.05f, 0.06f).Right(0.09f, 0.69f, 0.24f).Left(-0.12f, 0.68f, 0.24f).Elbows(0.3f, 0.3f);
                b.At(t + 0.24f).Still().Right(0.21f, 0.66f, 0.21f).Left(-0.21f, 0.66f, 0.21f).Head(0.04f, 0.05f, -0.05f); b.At(t + 0.31f).Chest(0.12f, 0).Right(0.05f, 0.68f, 0.25f).Left(-0.05f, 0.62f, 0.21f); b.At(t + 0.35f).Right(0.05f, 0.64f, 0.25f); b.At(t + 0.39f).Right(0.05f, 0.68f, 0.25f); b.At(t + 0.44f).Still().Chest(0.03f, 0).Head(0, 0).Right(0.12f, 0.58f, 0.13f).Left(-0.14f, 0.56f, 0.10f).Elbows(0.1f, 0.1f);
            }
            void Hears(Blow b, float t, bool doubts)
            {
                b.At(t).Still().Hips(-0.010f, -0.002f, 0).Hip(0, -0.04f, -0.03f).Chest(0.02f, -0.05f).Head(0.03f, 0, 0.08f).Right(-0.055f, 0.690f, 0.140f).Left(0.060f, 0.665f, 0.170f).Elbows(0.35f, 0.35f); b.At(t + 0.10f).Head(0.20f, 0, 0.06f); b.At(t + 0.13f).Head(0.04f, 0, 0.06f); b.At(t + 0.16f).Head(0.17f, 0, 0.05f); b.At(t + 0.20f).Still().Head(0.03f, 0.03f, 0.03f);
                if (doubts) { b.At(t + 0.27f).Chest(-0.02f, 0).Head(0, 0.28f); b.At(t + 0.30f).Head(0, -0.26f); b.At(t + 0.33f).Head(0, 0.22f); b.At(t + 0.37f).Still().Head(0.04f, 0); } else { b.At(t + 0.29f).Hips(0.010f, 0, 0).Chest(0.05f, 0.06f).Head(-0.05f, 0.18f); b.At(t + 0.36f).Still().Head(0.12f, 0, -0.05f); }
                b.At(t + 0.44f).Still().Chest(0.03f, 0).Head(0, 0).Hip(0, 0).Right(0.10f, 0.60f, 0.15f).Left(-0.10f, 0.58f, 0.14f).Elbows(0.2f, 0.2f);
            }
            Blow a = Pair(Pastime.Converse, Long); Tells(a, 0); Hears(a, 0.5f, true); a.Again(1, 0).Still(); Blow c = Pair(Pastime.Answer, Long); Hears(c, 0, false); Tells(c, 0.5f); c.Again(1, 0).Still();
        }

        /// <summary>Three offers, three answers: the thing held up, a finger for the price, hands thrown up, and at last a slap of the palm.</summary>
        private static void Haggle()
        {
            const float Long = 13;
            Blow b = Pair(Pastime.Haggle, Long).Stance(-0.08f, 0.05f, 0, 0.09f, -0.05f, 0.4f); b.At(0).Still().Hips(0, -0.006f, 0.008f).Chest(0.08f, 0).Head(0.10f, 0).Right(0.10f, 0.62f, 0.18f).Left(-0.12f, 0.60f, 0.17f).Elbows(0.2f, 0.2f);
            b.At(0.06f).Chest(0.14f, -0.12f).Right(0.04f, 0.76f, 0.30f).Elbows(0.4f, 0.2f); b.At(0.15f).Still().Right(0.03f, 0.77f, 0.30f).Head(0.02f, 0); b.At(0.23f).Still().Chest(0.02f, 0.05f).Right(-0.055f, 0.69f, 0.145f).Left(0.06f, 0.665f, 0.17f).Elbows(0.35f, 0.35f); b.At(0.30f).Head(0, 0.25f); b.At(0.33f).Head(0, -0.22f); b.At(0.36f).Head(0, 0.2f); b.At(0.41f).Still().Head(-0.06f, 0);
            b.At(0.48f).Chest(-0.06f, 0).Head(-0.14f, 0, 0.10f).Right(0.25f, 0.74f, 0.16f).Left(-0.25f, 0.74f, 0.16f).Elbows(0.5f, 0.5f); b.At(0.56f).Still().Right(0.26f, 0.72f, 0.15f).Left(-0.26f, 0.72f, 0.15f); b.At(0.64f).Still().Chest(0.06f, 0).Head(0.06f, 0).Right(0.12f, 0.60f, 0.14f).Left(-0.12f, 0.60f, 0.14f).Elbows(0.2f, 0.2f); b.At(0.74f).Chest(0.10f, 0.15f).Right(0.15f, 0.80f, 0.20f).Elbows(0.6f, 0.2f);
            b.At(0.79f).Hips(0, -0.012f, 0.015f).Chest(0.16f, -0.15f).Head(0.14f, 0).Right(0.035f, 0.655f, 0.33f).Elbows(0.3f, 0.2f); b.At(0.88f).Still().Right(0.035f, 0.645f, 0.33f); b.Again(1, 0).Still();
            Blow c = Pair(Pastime.Bargain, Long).Stance(-0.08f, -0.04f, -0.3f, 0.09f, 0.05f, 0.1f); c.At(0).Still().Hips(0, 0, -0.004f).Chest(-0.02f, 0).Head(0.02f, 0).Right(0.13f, 0.605f, 0.08f).Left(-0.13f, 0.605f, 0.08f).Elbows(0.75f, 0.75f); b = c;
            b.At(0.12f).Still().Chest(0.12f, 0).Head(0.32f, 0.05f); b.At(0.22f).Chest(0.10f, -0.10f).Head(0, 0).Right(0.04f, 0.78f, 0.28f).Elbows(0.4f, 0.6f); b.At(0.26f).Right(0.04f, 0.73f, 0.28f); b.At(0.30f).Right(0.04f, 0.79f, 0.28f); b.At(0.40f).Still().Right(0.04f, 0.78f, 0.27f).Head(0.05f, 0, 0.08f); b.At(0.48f).Still().Chest(0, 0.12f).Head(-0.02f, 0.30f).Right(-0.055f, 0.69f, 0.145f).Left(0.06f, 0.665f, 0.17f).Elbows(0.35f, 0.35f);
            b.At(0.58f).Head(0, 0.35f); b.At(0.66f).Still().Chest(0.03f, 0).Head(0.02f, 0).Right(0.08f, 0.71f, 0.22f).Left(-0.12f, 0.60f, 0.14f).Elbows(0.3f, 0.2f); b.At(0.73f).Still().Right(0.10f, 0.72f, 0.24f).Head(0.10f, 0); b.At(0.79f).Hips(0, -0.010f, 0.015f).Chest(0.14f, -0.12f).Right(0.035f, 0.625f, 0.33f).Head(0.10f, 0); b.At(0.88f).Still().Right(0.035f, 0.635f, 0.33f).Head(0.24f, 0); b.Again(1, 0).Still();
        }

        private static void Whisper()
        {
            const float Long = 10;
            Blow b = Pair(Pastime.Whisper, Long); b.At(0).Still().Hips(0.010f, 0, 0.01f).Chest(0.10f, 0.10f).Head(0.02f, 0.55f).Right(0.12f, 0.58f, 0.12f).Left(-0.10f, 0.58f, 0.13f).Elbows(0.1f, 0.2f); b.At(0.10f).Still().Head(0.02f, -0.55f); b.At(0.20f).Hips(0, -0.01f, 0.03f).Hip(0.06f, 0).Chest(0.24f, 0.10f, -0.05f).Head(0.10f, 0.05f, -0.10f).Left(-0.035f, 0.895f, 0.150f).Elbows(0.1f, 0.6f); b.At(0.42f).Still().Head(0.13f, 0.05f, -0.08f); b.At(0.60f).Still().Head(0.09f, 0, -0.12f);
            b.At(0.72f).Still().Hips(0, 0, 0).Hip(0, 0).Chest(0.02f, 0).Head(-0.02f, 0).Left(-0.12f, 0.58f, 0.13f).Elbows(0.1f, 0.1f); b.At(0.84f).Head(0.18f, 0); b.Again(1, 0).Still();
            b = Pair(Pastime.Overhear, Long); b.At(0).Still().Hips(-0.008f, 0, 0).Chest(0.02f, 0).Head(0, 0.1f).Right(0.03f, 0.60f, 0.165f).Left(-0.03f, 0.59f, 0.165f).Elbows(0.2f, 0.2f); b.At(0.20f).Still().Hips(0, -0.006f, 0.02f).Chest(0.16f, 0.20f, 0.06f).Head(0.10f, 0.45f, 0.10f); b.At(0.44f).Head(0.20f, 0.42f, 0.10f); b.At(0.48f).Head(0.08f, 0.42f, 0.10f); b.At(0.60f).Still().Chest(0.15f, 0.2f, 0.05f);
            b.At(0.70f).Chest(-0.10f, 0).Head(-0.10f, 0).Right(0.030f, 0.855f, 0.160f).Elbows(0.4f, 0.2f); b.At(0.82f).Still().Head(-0.05f, 0.1f).Right(0.030f, 0.860f, 0.155f); b.Again(1, 0).Still();
        }

        private static void Comfort()
        {
            Blow b = Pair(Pastime.Comfort, 9); b.At(0).Still().Hips(0, -0.004f, 0.015f).Chest(0.12f, -0.06f).Head(0.16f, 0, 0.10f).Right(0.075f, 0.775f, 0.315f).Left(-0.11f, 0.60f, 0.16f).Elbows(0.3f, 0.1f); b.At(0.22f).Right(0.075f, 0.795f, 0.300f); b.At(0.28f).Right(0.075f, 0.772f, 0.318f); b.At(0.42f).Right(0.075f, 0.795f, 0.300f); b.At(0.48f).Still().Right(0.075f, 0.772f, 0.318f).Head(0.20f, 0, 0.06f); b.At(0.70f).Head(0.14f, 0.05f, 0.12f); b.At(0.78f).Right(0.075f, 0.79f, 0.305f); b.Again(1, 0).Still();
        }

        /// <summary>One holds something out, and the other takes it and puts it away.</summary>
        private static void Handing()
        {
            Blow b = Pair(Pastime.Give, 5); b.At(0).Still().Loose(); b.At(0.14f).Chest(0.10f, 0.2f).Head(0.30f, 0.15f).Right(0.09f, 0.59f, 0.12f).Elbows(0.3f, 0); b.At(0.32f).Hips(0, -0.006f, 0.012f).Chest(0.14f, -0.12f).Head(0.06f, 0).Right(0.035f, 0.675f, 0.33f); b.At(0.54f).Still().Right(0.035f, 0.665f, 0.33f).Head(0.12f, 0); b.At(0.72f).Still().Loose(); b.Again(1, 0).Still();
            b = Pair(Pastime.Take, 5); b.At(0).Still().Loose(); b.At(0.26f).Still().Loose().Head(0.10f, 0); b.At(0.42f).Hips(0, -0.006f, 0.012f).Chest(0.14f, -0.10f).Head(0.18f, 0).Right(0.035f, 0.645f, 0.32f).Elbows(0.2f, 0); b.At(0.54f).Still(); b.At(0.70f).Chest(0.04f, 0.1f).Head(0.30f, 0.1f).Right(0.06f, 0.66f, 0.15f).Elbows(0.3f, 0); b.At(0.86f).Still().Head(0.24f, 0).Right(0.05f, 0.62f, 0.14f); b.Again(1, 0).Still();
        }

        // --- Alone ---

        /// <summary>The back against a wall behind them, one foot drawn up. The wall stands 0.46 m behind the middle of whoever leans.</summary>
        private static void Lean()
        {
            Blow b = New(Pastime.Lean, 14).Stance(-0.055f, 0.13f, -0.15f, 0.06f, 0.055f, 0.2f); b.At(0).Still().Hips(0.004f, -0.020f, -0.085f).Hip(-0.17f, 0.04f).Chest(-0.20f, 0.04f).Head(0.04f, 0.10f).Right(-0.050f, 0.665f, 0.040f).Left(0.060f, 0.640f, 0.070f).Elbows(0.3f, 0.3f); b.At(0.24f).Still().Head(0.05f, 0.42f); b.At(0.44f).Still().Chest(-0.19f, -0.04f).Head(0.02f, -0.36f);
            b.At(0.56f).Still().Head(0.32f, -0.05f); b.At(0.74f).Still().Head(-0.05f, 0.05f).Chest(-0.21f, 0); b.Again(1, 0).Still();
        }

        /// <summary>On a bench or a step. The seat begins behind the heels, about as high as the knee.</summary>
        private static void Sit()
        {
            Blow b = New(Pastime.Sit, 16).Stance(-0.075f, 0.055f, -0.15f, 0.075f, 0.075f, 0.2f); b.At(0).Still().Hips(0, -0.238f, -0.175f).Hip(0.05f, 0).Chest(0.26f, 0.03f).Head(0.14f, 0.05f).Right(0.080f, 0.430f, 0.065f).Left(-0.080f, 0.430f, 0.060f).Elbows(0.35f, 0.35f); b.At(0.20f).Still().Head(0.05f, 0.40f); b.At(0.38f).Still().Chest(0.34f, -0.03f).Head(0.34f, 0); b.At(0.50f).Still().Chest(0.30f, 0).Head(0.02f, -0.35f);
            b.At(0.62f).Chest(0.16f, 0.05f).Head(0.02f, 0).Right(0.05f, 0.56f, 0.03f); b.At(0.70f).Still().Head(0.18f, 0.1f).Right(0.040f, 0.655f, -0.005f); b.At(0.82f).Still().Chest(0.28f, 0).Right(0.080f, 0.430f, 0.065f); b.Again(1, 0).Still();
        }

        /// <summary>On the ground with the knees drawn up, a hand held out to whoever goes by.</summary>
        private static void Beg()
        {
            Blow b = New(Pastime.Beg, 12).Stance(-0.085f, 0.17f, -0.2f, 0.085f, 0.14f, 0.3f); b.At(0).Still().Hips(0, -0.455f, -0.09f).Hip(-0.10f, 0).Chest(0.20f, 0).Head(0.30f, 0).Right(0.095f, 0.275f, 0.185f).Left(-0.05f, 0.235f, 0.120f).Elbows(0.2f, 0.4f); b.At(0.14f).Chest(0.12f, -0.10f).Head(-0.24f, -0.1f).Right(0.075f, 0.345f, 0.275f); b.At(0.20f).Right(0.075f, 0.330f, 0.275f); b.At(0.26f).Right(0.075f, 0.350f, 0.275f); b.At(0.36f).Still().Head(-0.28f, 0.15f);
            b.At(0.50f).Still().Chest(0.24f, 0).Head(0.42f, 0).Right(0.095f, 0.265f, 0.170f); b.At(0.66f).Chest(0.16f, 0.08f).Head(-0.10f, 0.35f).Right(0.110f, 0.325f, 0.250f); b.At(0.76f).Still().Right(0.110f, 0.315f, 0.250f); b.Again(1, 0).Still();
        }

        private static void Cough()
        {
            Blow b = New(Pastime.Cough, 6.5f); b.At(0).Still().Loose(); b.At(0.12f).Chest(-0.03f, 0).Head(-0.08f, 0).Right(0.10f, 0.72f, 0.14f).Elbows(0.6f, 0); b.At(0.18f).Hips(0, -0.012f, 0).Chest(0.30f, 0.14f).Head(0.40f, 0.18f).Right(-0.045f, 0.805f, 0.135f).Elbows(0.95f, 0.1f);
            for (int i = 0; i < 3; i++) { b.At(0.22f + i * 0.075f).Hips(0, -0.026f, -0.012f).Chest(0.48f, 0.14f).Head(0.58f, 0.18f).Right(-0.045f, 0.775f, 0.150f); b.At(0.255f + i * 0.075f).Hips(0, -0.012f, 0).Chest(0.32f, 0.14f).Head(0.42f, 0.18f).Right(-0.045f, 0.800f, 0.138f); }
            b.At(0.56f).Still().Chest(0.20f, 0.05f).Head(0.26f, 0).Right(0.03f, 0.74f, 0.13f).Elbows(0.4f, 0).Left(-0.12f, 0.56f, 0.10f); b.At(0.72f).Still().Chest(0.08f, 0).Head(0.10f, -0.1f); b.At(0.84f).Loose(); b.Again(1, 0).Still();
        }

        /// <summary>Forehead, breast, and from one shoulder to the other, with the head bowed after it.</summary>
        private static void Cross()
        {
            Blow b = New(Pastime.Cross, 5.6f); b.At(0).Still().Loose(); b.At(0.12f).Head(0.10f, 0).Chest(0.04f, 0).Right(0.030f, 0.945f, 0.150f).Elbows(0.6f, 0); b.At(0.18f).Still(); b.At(0.29f).Still().Head(0.22f, 0).Right(0.015f, 0.690f, 0.155f).Elbows(0.3f, 0); b.At(0.40f).Still().Right(-0.080f, 0.785f, 0.125f).Elbows(0.5f, 0); b.At(0.51f).Still().Right(0.085f, 0.785f, 0.125f).Elbows(0.5f, 0);
            b.At(0.62f).Still().Hips(0, -0.006f, 0).Chest(0.14f, 0).Head(0.48f, 0).Right(0.022f, 0.735f, 0.160f).Left(-0.022f, 0.725f, 0.160f).Elbows(0.2f, 0.2f); b.At(0.82f).Still().Chest(0.16f, 0).Head(0.52f, 0); b.Again(1, 0).Still();
        }

        private static void LookUp()
        {
            Blow b = New(Pastime.LookUp, 7); b.At(0).Still().Loose(); b.At(0.12f).Hips(0, 0, -0.008f).Chest(-0.10f, 0.05f).Head(-0.48f, 0.10f); b.At(0.24f).Right(0.050f, 0.955f, 0.150f).Elbows(0.9f, 0); b.At(0.46f).Still().Chest(-0.14f, 0.05f).Head(-0.58f, 0.15f); b.At(0.62f).Still().Head(-0.52f, -0.20f); b.At(0.76f).Right(0.03f, 0.70f, 0.15f).Elbows(0.3f, 0).Head(-0.10f, 0); b.At(0.86f).Still().Head(0.16f, 0); b.Again(1, 0).Still();
        }

        /// <summary>For somebody who is late: weight from one leg to the other, a look down the street, a look at the sky.</summary>
        private static void Wait()
        {
            Blow b = New(Pastime.Wait, 9); b.At(0).Still().Hips(0.018f, -0.004f, 0).Hip(0, 0.08f, 0.05f).Chest(0, 0.05f, -0.03f).Head(0, 0.55f).Right(0.13f, 0.605f, 0.08f).Left(-0.165f, 0.53f, 0.045f).Elbows(0.75f, 0); b.At(0.20f).Still().Head(-0.03f, 0.70f); b.At(0.34f).Still().Hips(-0.018f, -0.004f, 0).Hip(0, -0.08f, -0.05f).Chest(0, -0.08f, 0.03f).Head(0, -0.60f); b.At(0.50f).Still().Head(-0.03f, -0.72f);
            b.At(0.62f).Hips(-0.010f, 0, 0).Chest(-0.05f, 0).Head(-0.32f, 0).Right(-0.055f, 0.69f, 0.140f).Left(0.06f, 0.665f, 0.170f).Elbows(0.35f, 0.35f); b.At(0.82f).Still().Chest(0.03f, 0).Head(0.16f, 0.1f); b.Again(1, 0).Still();
        }

        private static void Shrug()
        {
            Blow b = New(Pastime.Shrug, 2.6f); b.At(0).Still().Loose(); b.At(0.24f).Chest(-0.05f, 0).Head(-0.03f, 0.05f, 0.16f).Right(0.215f, 0.680f, 0.150f).Left(-0.215f, 0.680f, 0.150f).Elbows(0.7f, 0.7f); b.At(0.44f).Still().Right(0.22f, 0.67f, 0.15f).Left(-0.22f, 0.67f, 0.15f); b.At(0.72f).Head(0.10f, 0.25f); b.At(0.78f).Loose(); b.Again(1, 0).Still();
        }

        private static void Stretch()
        {
            Blow b = New(Pastime.Stretch, 7); b.At(0).Still().Loose(); b.At(0.12f).Chest(0.10f, 0).Head(0.10f, 0).Right(0.10f, 0.70f, 0.12f).Left(-0.10f, 0.70f, 0.12f).Elbows(0.7f, 0.7f); b.At(0.30f).Hips(0, 0.010f, 0.012f).Chest(-0.24f, 0).Head(-0.36f, 0).Right(0.17f, 1.10f, 0.02f).Left(-0.17f, 1.10f, 0.02f).Elbows(0.8f, 0.8f); b.At(0.42f).Still().Chest(-0.27f, 0.10f, 0.08f).Right(0.15f, 1.13f, 0).Left(-0.19f, 1.09f, 0); b.At(0.50f).Still().Chest(-0.25f, -0.10f, -0.08f).Right(0.19f, 1.09f, 0).Left(-0.15f, 1.13f, 0);
            b.At(0.66f).Hips(0, -0.006f, 0).Chest(0.06f, 0).Head(0.08f, 0).Right(0.060f, 0.600f, -0.105f).Left(-0.060f, 0.600f, -0.105f).Elbows(0.8f, 0.8f); b.At(0.76f).Still().Hips(0, 0, 0.022f).Chest(-0.16f, 0).Head(-0.08f, 0); b.At(0.88f).Loose(); b.Again(1, 0).Still();
        }

        private static void Yawn()
        {
            Blow b = New(Pastime.Yawn, 6); b.At(0).Still().Loose(); b.At(0.20f).Chest(-0.10f, 0).Head(-0.30f, 0.05f).Right(0.030f, 0.880f, 0.160f).Elbows(0.5f, 0); b.At(0.46f).Still().Chest(-0.14f, 0).Head(-0.38f, 0.08f).Right(0.030f, 0.890f, 0.150f); b.At(0.60f).Chest(0.10f, 0).Head(0.22f, 0).Right(0.05f, 0.80f, 0.16f); b.At(0.68f).Head(0.10f, 0.20f).Right(0.030f, 0.920f, 0.145f); b.At(0.76f).Still().Right(0.040f, 0.915f, 0.145f); b.At(0.90f).Loose(); b.Again(1, 0).Still();
        }

        private static void RubHands()
        {
            Blow b = New(Pastime.RubHands, 5); b.At(0).Still().Hips(0, -0.008f, 0).Chest(0.14f, 0).Head(0.12f, 0).Right(0.022f, 0.690f, 0.195f).Left(-0.022f, 0.690f, 0.180f).Elbows(0.3f, 0.3f); for (int i = 0; i < 4; i++) { b.At(0.08f + i * 0.11f).Right(0.022f, 0.690f, 0.165f).Left(-0.022f, 0.690f, 0.210f); b.At(0.135f + i * 0.11f).Right(0.022f, 0.690f, 0.210f).Left(-0.022f, 0.690f, 0.165f); }
            b.At(0.60f).Chest(0.20f, 0).Head(0.32f, 0).Right(0.026f, 0.845f, 0.165f).Left(-0.026f, 0.845f, 0.165f).Elbows(0.4f, 0.4f); b.At(0.82f).Still().Head(0.28f, 0); b.Again(1, 0).Still();
        }

        private static void StampFeet()
        {
            Blow b = New(Pastime.Stamp, 2.4f); b.At(0).Hips(-0.012f, -0.012f, 0).Chest(0.12f, 0).Head(0.08f, 0).Right(-0.070f, 0.690f, 0.120f).Left(0.070f, 0.665f, 0.150f).Elbows(0.3f, 0.3f); b.At(0.18f).Hips(-0.016f, -0.004f, 0).Raise(0, 0.040f); b.At(0.30f).Hips(-0.004f, -0.018f, 0).Raise(0, 0); b.At(0.50f).Hips(0.012f, -0.010f, 0).Head(0.05f, 0.15f); b.At(0.68f).Hips(0.016f, -0.004f, 0).Raise(0.040f, 0); b.At(0.80f).Hips(0.004f, -0.018f, 0).Raise(0, 0); b.Again(1, 0);
        }

        private static void Point()
        {
            Blow b = New(Pastime.Point, 5); b.At(0).Still().Loose(); b.At(0.18f).Chest(0.02f, -0.10f).Head(-0.03f, 0.05f).Right(0.120f, 0.830f, 0.330f).Elbows(0.3f, 0); b.At(0.26f).Right(0.125f, 0.845f, 0.340f); b.At(0.42f).Still().Right(0.120f, 0.840f, 0.340f).Head(-0.02f, 0.45f); b.At(0.56f).Still().Head(-0.03f, 0).Right(0.110f, 0.845f, 0.340f); b.At(0.76f).Loose(); b.Again(1, 0).Still();
        }

        private static void Weep()
        {
            Blow b = Pair(Pastime.Weep, 9); b.At(0).Still().Hips(0, -0.014f, 0).Hip(0.04f, 0).Chest(0.28f, 0).Head(0.55f, 0).Right(0.034f, 0.835f, 0.165f).Left(-0.034f, 0.835f, 0.165f).Elbows(0.3f, 0.3f); for (int i = 0; i < 5; i++) { b.At(0.06f + i * 0.09f).Chest(0.23f, 0).Head(0.50f, 0); b.At(0.10f + i * 0.09f).Hips(0, -0.020f, 0).Chest(0.30f, 0).Head(0.57f, 0); }
            b.At(0.62f).Still().Chest(0.18f, 0).Head(0.32f, 0).Right(0.045f, 0.905f, 0.150f); b.At(0.70f).Right(0.020f, 0.910f, 0.150f); b.At(0.80f).Still().Chest(0.22f, 0).Right(0.04f, 0.80f, 0.16f); b.Again(1, 0).Still();
        }

        private static void Scratch()
        {
            Blow b = New(Pastime.Scratch, 5); b.At(0).Still().Loose(); b.At(0.16f).Chest(0.06f, 0.05f).Head(0.16f, -0.12f, -0.14f).Right(0.075f, 0.930f, 0.015f).Elbows(1, 0); for (int i = 0; i < 4; i++) { b.At(0.21f + i * 0.08f).Right(0.075f, 0.905f, 0.010f); b.At(0.25f + i * 0.08f).Right(0.075f, 0.935f, 0.018f); } b.At(0.62f).Still().Head(0.05f, 0.1f); b.At(0.80f).Loose(); b.Again(1, 0).Still();
        }

        private static void Swat()
        {
            Blow b = New(Pastime.Swat, 4); b.At(0).Still().Loose(); b.At(0.14f).Head(-0.10f, 0.35f).Right(0.12f, 0.84f, 0.12f).Elbows(0.5f, 0); b.At(0.20f).Chest(-0.05f, 0.1f).Head(-0.12f, 0.10f, 0.12f).Right(0.03f, 0.93f, 0.25f); b.At(0.27f).Right(0.19f, 0.96f, 0.19f); b.At(0.34f).Right(0.05f, 0.90f, 0.26f).Head(0, -0.25f); b.At(0.42f).Still().Right(0.17f, 0.80f, 0.20f); b.At(0.60f).Head(0.05f, -0.45f).Loose().Head(0.02f, -0.40f); b.At(0.82f).Still().Head(0, 0.1f); b.Again(1, 0).Still();
        }

        /// <summary>From the palm of one hand into the other, and then once more because it was too little.</summary>
        private static void Coins()
        {
            Blow b = New(Pastime.CountCoins, 7); b.At(0).Still().Hips(0, -0.004f, 0).Chest(0.14f, 0).Head(0.46f, -0.05f).Left(-0.035f, 0.675f, 0.185f).Right(0.030f, 0.700f, 0.185f).Elbows(0.3f, 0.2f); for (int i = 0; i < 5; i++) { b.At(0.06f + i * 0.11f).Right(0.050f, 0.720f, 0.190f); b.At(0.10f + i * 0.11f).Right(-0.018f, 0.700f, 0.192f); }
            b.At(0.68f).Still().Head(0.10f, 0.30f).Left(-0.030f, 0.670f, 0.150f).Right(0.010f, 0.680f, 0.155f); b.At(0.84f).Still().Head(0.08f, -0.35f); b.Again(1, 0).Still();
        }

        private static void Peer()
        {
            Blow b = New(Pastime.Peer, 6); b.At(0).Still().Hips(0, -0.010f, 0).Chest(0.06f, 0).Head(0, 0).Right(0.095f, 0.780f, 0.205f).Left(-0.12f, 0.57f, 0.09f).Elbows(0.4f, 0); b.At(0.20f).Hips(0.030f, -0.022f, 0.012f).Hip(0.05f, 0, -0.06f).Chest(0.18f, 0.12f, -0.20f).Head(0.05f, 0.40f, -0.16f); b.At(0.42f).Still().Head(0.02f, 0.60f, -0.14f); b.At(0.58f).Still().Head(0.05f, 0.10f, -0.14f); b.At(0.74f).Hips(-0.010f, 0, -0.010f).Hip(0, 0).Chest(-0.02f, 0).Head(-0.03f, 0); b.Again(1, 0).Still();
        }

        private static void Slops()
        {
            Blow b = New(Pastime.Slops, 4.5f).Stance(-0.09f, 0.07f, 0, 0.10f, -0.06f, 0.4f); b.At(0).Still().Hips(0, -0.010f, 0).Chest(0.10f, 0.10f).Head(0.16f, 0).Right(0.10f, 0.57f, 0.17f).Left(-0.10f, 0.57f, 0.19f).Elbows(0.2f, 0.2f); b.At(0.26f).Still().Hips(0.010f, -0.030f, -0.020f).Chest(0.16f, 0.62f).Head(0.05f, 0.1f).Right(0.20f, 0.52f, 0.02f).Left(0.01f, 0.54f, 0.14f); b.At(0.42f).Hips(0, -0.010f, 0.030f).Chest(0.08f, -0.25f).Right(0.06f, 0.74f, 0.32f).Left(-0.12f, 0.68f, 0.28f);
            b.At(0.50f).Still().Right(0.05f, 0.78f, 0.32f).Left(-0.12f, 0.72f, 0.28f); b.At(0.70f).Still().Hips(0, 0, 0).Chest(0.05f, 0).Head(0, 0.35f).Right(0.11f, 0.57f, 0.14f).Left(-0.12f, 0.56f, 0.13f); b.At(0.86f).Head(0, -0.3f); b.Again(1, 0).Still();
        }

        private static void CallOut()
        {
            Blow b = New(Pastime.CallOut, 6); b.At(0).Still().Loose(); b.At(0.12f).Chest(-0.06f, 0.05f).Head(-0.10f, 0.35f).Right(0.055f, 0.880f, 0.165f).Left(-0.055f, 0.880f, 0.165f).Elbows(0.6f, 0.6f); b.At(0.24f).Still().Hips(0, 0.002f, 0.010f).Chest(0.02f, 0.05f).Head(-0.06f, 0.35f); b.At(0.40f).Still().Head(-0.10f, -0.35f).Chest(-0.04f, -0.05f); b.At(0.54f).Chest(0.03f, 0).Right(0.14f, 0.62f, 0.12f).Left(-0.14f, 0.60f, 0.10f).Elbows(0.2f, 0.2f); b.At(0.66f).Still().Right(0.13f, 0.605f, 0.08f).Elbows(0.7f, 0).Left(-0.165f, 0.53f, 0.045f).Head(0, 0.4f); b.At(0.86f).Still().Head(0, -0.2f); b.Again(1, 0).Still();
        }

        // --- For the dead ---

        private static void Toll()
        {
            Blow b = New(Pastime.Toll, 2.6f); b.At(0).Still().Chest(0.04f, 0.06f).Head(0.14f, 0).Right(0.095f, 0.700f, 0.235f).Elbows(0.3f, 0).Left(-0.03f, 0.60f, 0.155f); b.At(0.16f).Right(0.110f, 0.760f, 0.225f); b.At(0.28f).Right(0.090f, 0.660f, 0.260f); b.At(0.40f).Right(0.105f, 0.735f, 0.230f); b.At(0.52f).Still().Right(0.092f, 0.672f, 0.255f); b.Again(1, 0).Still();
        }

        private static void Cense()
        {
            Blow b = New(Pastime.Cense, 2.9f); b.At(0).Chest(0.06f, 0.10f).Head(0.10f, 0).Left(-0.090f, 0.685f, 0.180f).Right(0.03f, 0.62f, 0.15f).Elbows(0.2f, 0.4f); b.At(0.28f).Still().Chest(0.06f, 0.20f).Left(-0.110f, 0.725f, 0.120f); b.At(0.55f).Chest(0.10f, 0).Left(-0.080f, 0.670f, 0.225f); b.At(0.78f).Still().Chest(0.04f, -0.06f).Left(-0.075f, 0.755f, 0.275f); b.Again(1, 0);
        }

        // --- Work before the door ---

        private static void Scrub()
        {
            // On the knees, with the weight on one hand and a brush in the other.
            Blow b = New(Pastime.Scrub, 1.5f).Stance(-0.07f, -0.23f, 0, 0.07f, -0.21f, 0); b.At(0).Hips(0, -0.265f, -0.04f).Hip(0.62f, 0).Chest(1.18f, 0.05f).Head(0.95f, 0).Right(0.10f, 0.030f, 0.30f).Left(-0.105f, 0.030f, 0.235f).Elbows(0.3f, 0.2f); b.At(0.45f).Hips(0, -0.262f, -0.012f).Chest(1.24f, -0.08f).Right(0.060f, 0.030f, 0.400f); b.At(0.55f).Right(0.030f, 0.030f, 0.395f); b.Again(1, 0);
        }

        private static void Hang()
        {
            Blow b = New(Pastime.HangWashing, 8); b.At(0).Still().Hips(0, -0.10f, -0.04f).Hip(0.2f, 0).Chest(0.62f, 0.1f).Head(0.6f, 0).Right(0.10f, 0.36f, 0.27f).Left(-0.08f, 0.36f, 0.27f).Elbows(0.3f, 0.3f); b.At(0.18f).Hips(0, 0, 0).Hip(0, 0).Chest(0.05f, 0).Head(0, 0).Right(0.12f, 0.70f, 0.24f).Left(-0.12f, 0.70f, 0.24f); b.At(0.24f).Right(0.14f, 0.78f, 0.28f).Left(-0.14f, 0.78f, 0.28f); b.At(0.28f).Right(0.14f, 0.66f, 0.27f).Left(-0.14f, 0.66f, 0.27f); b.At(0.42f).Still().Hips(0, 0.008f, 0.010f).Chest(-0.08f, 0).Head(-0.30f, 0).Right(0.13f, 1.00f, 0.20f).Left(-0.13f, 1.00f, 0.20f).Elbows(0.6f, 0.6f);
            b.At(0.58f).Still().Chest(-0.08f, 0.18f).Right(0.16f, 1.01f, 0.18f).Left(0.02f, 1.00f, 0.22f); b.At(0.72f).Still().Chest(-0.08f, -0.18f).Right(-0.02f, 1.00f, 0.22f).Left(-0.16f, 1.01f, 0.18f); b.At(0.84f).Chest(0.05f, 0).Head(-0.05f, 0).Right(0.15f, 0.75f, 0.2f).Left(-0.15f, 0.75f, 0.2f).Elbows(0.2f, 0.2f); b.Again(1, 0).Still();
        }

        private static void Chop()
        {
            Blow b = New(Pastime.Chop, 2.8f).Stance(-0.10f, 0.04f, -0.2f, 0.10f, -0.02f, 0.2f); b.At(0).Still().Hips(0, -0.050f, -0.030f).Hip(0.20f, 0).Chest(0.62f, 0).Head(0.50f, 0).Right(0.030f, 0.440f, 0.300f).Left(-0.030f, 0.420f, 0.260f).Elbows(0.2f, 0.2f); b.At(0.20f).Hips(0, -0.010f, -0.010f).Hip(0.04f, 0).Chest(0.20f, 0.10f).Right(0.09f, 0.78f, 0.26f).Left(-0.02f, 0.70f, 0.22f).Elbows(0.6f, 0.4f); b.At(0.44f).Still().Hips(0, 0.010f, 0.010f).Hip(0, 0).Chest(-0.14f, 0.05f).Head(0, 0).Right(0.06f, 1.02f, 0.02f).Left(-0.04f, 0.98f, 0.06f).Elbows(1, 0.9f);
            b.At(0.58f).Hips(0, -0.060f, -0.025f).Hip(0.24f, 0).Chest(0.66f, 0).Head(0.52f, 0).Right(0.030f, 0.42f, 0.30f).Left(-0.030f, 0.40f, 0.26f).Elbows(0.2f, 0.2f); b.At(0.63f).Still().Right(0.030f, 0.435f, 0.30f).Left(-0.030f, 0.415f, 0.26f); b.Again(1, 0).Still();
        }

        private static void Nail()
        {
            Blow b = New(Pastime.Nail, 1.25f); b.At(0).Still().Hips(0, -0.030f, 0.010f).Hip(0.10f, 0).Chest(0.40f, 0).Head(0.52f, -0.08f).Right(0.030f, 0.575f, 0.280f).Left(-0.050f, 0.545f, 0.270f).Elbows(0.3f, 0.2f); b.At(0.42f).Still().Chest(0.34f, 0.12f).Right(0.095f, 0.745f, 0.220f).Elbows(0.6f, 0.2f); b.At(0.62f).Chest(0.41f, 0).Right(0.030f, 0.570f, 0.280f).Elbows(0.3f, 0.2f); b.At(0.70f).Right(0.030f, 0.590f, 0.280f); b.Again(1, 0).Still();
        }

        private static void Saw()
        {
            Blow b = New(Pastime.Saw, 1.7f).Stance(-0.10f, 0.10f, -0.1f, 0.09f, -0.10f, 0.4f); b.At(0).Hips(0, -0.035f, -0.018f).Hip(0.12f, 0.1f).Chest(0.52f, 0.18f).Head(0.50f, 0).Right(0.070f, 0.560f, 0.160f).Left(-0.090f, 0.475f, 0.270f).Elbows(0.3f, 0.1f); b.At(0.42f).Hips(0, -0.045f, 0.012f).Chest(0.58f, -0.06f).Right(0.060f, 0.480f, 0.320f); b.Again(1, 0);
        }

        /// <summary>A board against a window: held with one hand and hit with the other, above the head.</summary>
        private static void Hoist()
        {
            Blow b = New(Pastime.BoardUp, 5); b.At(0).Still().Hips(0, 0, 0.010f).Chest(-0.04f, 0).Head(-0.22f, 0.05f).Left(-0.110f, 0.900f, 0.260f).Right(0.060f, 0.880f, 0.255f).Elbows(0.6f, 0.6f); for (int i = 0; i < 4; i++) { b.At(0.10f + i * 0.13f).Still().Chest(-0.06f, 0.12f).Right(0.130f, 0.960f, 0.150f).Elbows(0.9f, 0.6f); b.At(0.16f + i * 0.13f).Chest(-0.02f, -0.02f).Right(0.060f, 0.885f, 0.262f).Elbows(0.6f, 0.6f); }
            b.At(0.68f).Still().Right(0.060f, 0.880f, 0.250f); b.At(0.82f).Still().Chest(-0.10f, 0).Head(-0.10f, 0.2f).Right(0.12f, 0.64f, 0.14f).Elbows(0.2f, 0.6f); b.Again(1, 0).Still();
        }

        private static void Applaud()
        {
            Blow b = New(Pastime.Jeer, 4); b.At(0).Still().Chest(0.05f, 0).Head(-0.03f, 0).Right(0.13f, 0.64f, 0.16f).Left(-0.13f, 0.62f, 0.15f).Elbows(0.3f, 0.3f); b.At(0.18f).Hips(0, 0.004f, 0.015f).Chest(-0.04f, -0.12f).Head(-0.08f, 0).Right(0.12f, 1.00f, 0.18f).Elbows(0.7f, 0.3f); b.At(0.30f).Right(0.13f, 0.90f, 0.24f); b.At(0.40f).Right(0.12f, 1.01f, 0.18f); b.At(0.52f).Still().Right(0.13f, 0.88f, 0.25f); b.At(0.70f).Chest(0.02f, 0.25f).Head(0, 0.6f).Right(0.12f, 0.64f, 0.16f).Elbows(0.3f, 0.3f); b.At(0.84f).Still(); b.Again(1, 0).Still();
        }
    }
}

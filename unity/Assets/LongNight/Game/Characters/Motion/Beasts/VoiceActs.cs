#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Borrowed Voice: it has watched people, and gets them nearly right. It holds quite still, moves all at
    /// once, and stops too early or too late. Its head never stops looking. Arms reach 0.41.
    /// </summary>
    internal static class VoiceActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(); all["beckon"] = Beckon(); all["voice_rend"] = Rend(); all["rend"] = Rend(); all["voice_wait"] = Wait(); all["voice_cry"] = Cry(false); all["voice_names"] = Cry(true); all["voice_again"] = Cry(true);
            all["voice_behind"] = Behind(); all["voice_choir"] = Choir(); all["reveal"] = Reveal(); all["turn"] = Turn(); all["reel"] = Reel(); all["bared"] = Reel(); all["bow"] = Reel(); all["vanish"] = Vanish(); all["dead"] = Fall();
        }

        private static Blow Base(string name) => new Blow(name) { Ease = 0.18f }.Stance(-0.05f, 0.02f, 0, 0.05f, -0.03f, 0.1f);

        private static Blow Idle()
        {
            Blow b = Base("voice idle"); b.Ease = 0.4f;
            b.At(0).Still().Hips(0, 0, 0).Hip(0.04f, 0).Chest(0.20f, 0.05f).Head(0, 0, 0.45f).Right(0.17f, 0.47f, 0.07f).Left(-0.16f, 0.46f, 0.09f).Elbows(0.2f, 0.2f);
            b.At(0.44f).Still(); b.At(0.48f).Still().Head(0, 0.1f, -0.4f).Chest(0.22f, 0.02f); b.At(0.93f).Still(); b.Again(1, 0).Still(); return b;
        }

        /// <summary>It asks you to come closer, slowly, with one long hand.</summary>
        private static Blow Beckon()
        {
            Blow b = Base("voice beckons"); b.Ease = 0.6f;
            b.At(0).Still().Hips(0, 0, 0).Chest(0.10f, -0.1f).Head(0, 0, 0.3f).Right(0.14f, 0.72f, 0.36f).Left(-0.15f, 0.47f, 0.06f).Elbows(0.3f, 0.2f);
            b.At(0.45f).Still().Right(0.12f, 0.76f, 0.22f).Chest(0.06f, -0.05f); b.At(0.55f).Still().Head(0, 0, 0.35f); b.Again(1, 0).Still(); return b;
        }

        private static Blow Rend()
        {
            Blow b = Base("voice rends"); b.Strain = 0.4f;
            b.At(0).Chest(0.2f, 0.1f).Hip(0.05f, 0.1f).Head(0, 0, 0.3f).Right(0.20f, 0.55f, 0.12f).Left(-0.18f, 0.55f, 0.14f).Elbows(0.5f, 0.5f);
            b.At(0.5f).Hips(0.03f, 0.02f, -0.05f).Hip(-0.05f, 0.5f).Chest(-0.12f, 1.0f, -0.25f).Head(0.1f, 0, -0.5f).Right(0.30f, 1.10f, -0.12f).Left(-0.12f, 0.66f, 0.30f).Elbows(1, 0.6f);
            b.At(0.86f).Still().Hips(0.03f, 0.025f, -0.06f).Chest(-0.16f, 1.12f, -0.28f).Right(0.29f, 1.13f, -0.16f);
            b.At(1.35f).Hips(0, -0.07f, 0.09f).Hip(0.15f, -0.2f).Chest(0.50f, -0.3f, 0.08f).Head(-0.1f, 0, 0.2f).Right(0.07f, 0.64f, 0.45f).Left(-0.28f, 0.56f, -0.04f).Elbows(0.4f, 0.5f);
            b.At(2.0f).Hips(-0.02f, -0.09f, 0.09f).Chest(0.60f, -0.85f, 0.12f).Right(-0.20f, 0.42f, 0.32f).Left(-0.30f, 0.60f, -0.14f);
            b.At(2.35f).Still().Chest(0.58f, -0.95f, 0.12f).Right(-0.25f, 0.40f, 0.24f);
            b.At(3).Hips(0, 0, 0).Hip(0.04f, 0).Chest(0.20f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.50f, 0.12f).Left(-0.17f, 0.50f, 0.10f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <summary>The other hand goes up, and stays, and stays. People flinch before it falls.</summary>
        private static Blow Wait()
        {
            Blow b = Base("voice waits"); b.Strain = 0.15f;
            b.At(0).Chest(0.45f, -0.6f).Hip(0.1f, -0.2f).Head(0, 0, 0.4f).Right(-0.10f, 0.45f, 0.26f).Left(-0.24f, 0.62f, -0.05f).Elbows(0.4f, 0.6f);
            b.At(0.34f).Still().Hips(-0.03f, 0.02f, -0.05f).Hip(-0.05f, -0.5f).Chest(-0.14f, -1.05f, 0.25f).Head(0.1f, 0, 0.55f).Right(0.14f, 0.66f, 0.30f).Left(-0.29f, 1.12f, -0.13f).Elbows(0.6f, 1);
            b.At(0.62f).Still(); b.At(0.66f).Still().Head(0.1f, 0, -0.5f); b.At(0.9f).Still().Left(-0.28f, 1.14f, -0.16f).Chest(-0.17f, -1.10f, 0.26f);
            b.At(1.35f).Hips(0, -0.08f, 0.10f).Hip(0.16f, 0.2f).Chest(0.54f, 0.3f, -0.08f).Head(-0.1f, 0, -0.2f).Left(-0.07f, 0.62f, 0.46f).Right(0.28f, 0.56f, -0.04f).Elbows(0.5f, 0.4f);
            b.At(2.0f).Chest(0.62f, 0.9f, -0.12f).Left(0.22f, 0.40f, 0.32f).Right(0.30f, 0.60f, -0.14f); b.At(2.35f).Still().Chest(0.60f, 1.0f, -0.12f).Left(0.26f, 0.38f, 0.25f);
            b.At(3).Hips(0, 0, 0).Hip(0.04f, 0).Chest(0.20f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.50f, 0.10f).Left(-0.17f, 0.50f, 0.12f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <param name="round">Turned to the sky, for a cry that goes out on all sides.</param>
        private static Blow Cry(bool round)
        {
            Blow b = Base(round ? "voice calls the names" : "voice cries"); b.Strain = 0.7f; b.Lands = 1.1f;
            b.At(0).Chest(0.2f, 0).Head(0, 0, 0.3f).Right(0.16f, 0.52f, 0.12f).Left(-0.16f, 0.52f, 0.12f).Elbows(0.4f, 0.4f);
            b.At(0.35f).Hips(0, -0.06f, 0.02f).Hip(0.1f, 0).Chest(0.70f, 0).Head(0.6f, 0, 0).Right(0.05f, 0.70f, 0.18f).Left(-0.05f, 0.70f, 0.18f).Elbows(0.9f, 0.9f);
            b.At(0.86f).Still().Hips(0, 0.05f, -0.07f).Hip(-0.12f, 0).Chest(-0.48f, 0).Head(-0.5f, 0, 0).Right(0.42f, 0.80f, -0.16f).Left(-0.42f, 0.80f, -0.16f).Elbows(0.8f, 0.8f);
            b.At(1.1f).Hips(0, round ? 0.03f : -0.06f, round ? -0.03f : 0.09f).Hip(round ? -0.05f : 0.16f, 0).Chest(round ? -0.30f : 0.62f, 0).Head(round ? -0.9f : -0.55f, 0, 0).Right(0.44f, round ? 0.94f : 0.58f, round ? 0.02f : -0.14f).Left(-0.44f, round ? 0.94f : 0.58f, round ? 0.02f : -0.14f);
            b.At(2.1f).Still().Chest(round ? -0.34f : 0.68f, 0, 0.05f).Head(round ? -0.95f : -0.6f, 0.05f, 0.15f);
            b.At(3).Hips(0, 0, 0).Hip(0.04f, 0).Chest(0.22f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.48f, 0.09f).Left(-0.16f, 0.48f, 0.09f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <summary>It is behind them, with a hand on each side of their head.</summary>
        private static Blow Behind()
        {
            Blow b = Base("voice behind"); b.Strain = 0.5f; b.Lands = 1.3f;
            b.At(0).Chest(0.3f, 0).Head(0.2f, 0, 0.3f).Right(0.14f, 0.55f, 0.18f).Left(-0.14f, 0.55f, 0.18f).Elbows(0.6f, 0.6f);
            b.At(0.55f).Hips(0, 0.04f, 0).Chest(0.34f, 0).Head(0.6f, 0, 0.5f).Right(0.36f, 0.98f, 0.24f).Left(-0.36f, 0.98f, 0.24f).Elbows(1, 1);
            b.At(0.9f).Still().Hips(0, 0.05f, 0).Chest(0.38f, 0).Head(0.7f, 0, -0.4f).Right(0.38f, 1.02f, 0.22f).Left(-0.38f, 1.02f, 0.22f);
            b.At(1.3f).Hips(0, -0.05f, 0.03f).Chest(0.60f, 0).Head(0.4f, 0, 0).Right(0.05f, 0.70f, 0.36f).Left(-0.05f, 0.70f, 0.36f).Elbows(0.9f, 0.9f);
            b.At(2.2f).Still().Hips(0, -0.07f, 0.03f).Chest(0.66f, 0.15f).Right(0.07f, 0.60f, 0.35f).Left(-0.05f, 0.66f, 0.35f);
            b.At(3).Hips(0, 0, 0).Chest(0.20f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.48f, 0.09f).Left(-0.16f, 0.48f, 0.09f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <summary>It conducts.</summary>
        private static Blow Choir()
        {
            Blow b = Base("voice choir"); b.Strain = 0.3f; b.Lands = 1.05f;
            b.At(0).Chest(0.2f, 0).Head(0, 0, 0.2f).Right(0.14f, 0.56f, 0.2f).Left(-0.14f, 0.56f, 0.2f).Elbows(0.6f, 0.6f);
            b.At(0.3f).Hips(0, -0.03f, 0).Chest(0.36f, 0).Head(0.4f, 0).Right(0.04f, 0.68f, 0.26f).Left(-0.04f, 0.68f, 0.26f).Elbows(0.9f, 0.9f);
            b.At(0.88f).Still().Hips(0, 0.05f, -0.03f).Chest(-0.22f, 0).Head(-0.4f, 0, 0.3f).Right(0.46f, 0.95f, 0.06f).Left(-0.46f, 0.95f, 0.06f).Elbows(1, 1);
            b.At(1.05f).Hips(0, 0.0f, 0).Chest(0.10f, 0).Right(0.42f, 0.68f, 0.18f).Left(-0.46f, 0.92f, 0.10f);
            b.At(1.5f).Chest(0.02f, 0.2f).Right(0.44f, 0.94f, 0.10f).Left(-0.42f, 0.66f, 0.18f); b.At(1.9f).Chest(0.02f, -0.2f).Right(0.42f, 0.68f, 0.18f).Left(-0.44f, 0.92f, 0.10f);
            b.At(2.2f).Still().Chest(0.15f, 0).Head(0.1f, 0, 0.4f).Right(0.36f, 0.62f, 0.16f).Left(-0.36f, 0.62f, 0.16f);
            b.At(3).Hips(0, 0, 0).Chest(0.20f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.48f, 0.09f).Left(-0.16f, 0.48f, 0.09f).Elbows(0.3f, 0.3f);
            return b;
        }

        /// <summary>The shape of a traveller comes apart, and what is inside stands up.</summary>
        private static Blow Reveal()
        {
            Blow b = Base("voice reveals itself"); b.Strain = 2.4f;
            b.At(0).Still().Chest(0.12f, 0).Head(0, 0, 0.2f).Right(0.13f, 0.62f, 0.24f).Left(-0.15f, 0.47f, 0.06f).Elbows(0.3f, 0.3f);
            b.At(0.5f).Still().Hips(0, -0.18f, 0.02f).Hip(0.2f, 0).Chest(1.0f, 0.1f).Head(0.8f, 0, 0.3f).Right(0.02f, 0.60f, 0.22f).Left(-0.02f, 0.62f, 0.22f).Elbows(1, 1);
            b.At(1.0f).Chest(0.96f, -0.15f); b.At(2.0f).Hips(0, 0.05f, -0.06f).Hip(-0.12f, 0).Chest(-0.45f, 0).Head(-0.7f, 0, 0).Right(0.38f, 0.70f, -0.18f).Left(-0.38f, 0.70f, -0.18f);
            b.At(3).Still().Hips(0, 0.02f, -0.02f).Chest(0.05f, 0).Head(0, 0, 0.6f).Right(0.30f, 0.60f, 0.02f).Left(-0.30f, 0.60f, 0.02f).Elbows(0.7f, 0.7f);
            return b;
        }

        private static Blow Turn() { Blow b = Reveal(); b.Keys[0].Chest(0.3f, 0.2f).Right(0.2f, 0.6f, 0.2f).Left(-0.2f, 0.6f, 0.2f); return b; }

        private static Blow Reel()
        {
            Blow b = Base("voice reels"); b.Ease = 0.1f; b.Strain = 1.2f;
            b.At(0).Chest(0, 0).Right(0.22f, 0.6f, 0.1f).Left(-0.22f, 0.6f, 0.1f).Elbows(0.8f, 0.8f);
            b.At(0.3f).Hips(0, 0, -0.12f).Hip(-0.25f, 0).Chest(-0.75f, 0.3f, -0.3f).Head(-0.8f, 0, -0.6f).Right(0.40f, 0.95f, 0.05f).Left(-0.44f, 0.72f, -0.10f).Elbows(1, 1);
            b.At(1.1f).Hips(0, -0.14f, 0).Hip(0.2f, 0).Chest(0.85f, -0.2f, 0.15f).Head(0.6f, 0, 0.5f).Right(0.04f, 0.78f, 0.16f).Left(-0.05f, 0.80f, 0.16f);
            b.At(2.2f).Still().Hips(0, -0.16f, 0).Chest(0.95f, 0.2f, -0.1f).Head(0.7f, 0, -0.5f); b.At(3).Hips(0, 0, 0).Hip(0.04f, 0).Chest(0.25f, 0).Head(0, 0, 0.4f).Right(0.16f, 0.50f, 0.10f).Left(-0.16f, 0.50f, 0.10f).Elbows(0.3f, 0.3f);
            return b;
        }

        private static Blow Vanish()
        {
            Blow b = Base("voice vanishes"); b.At(0).Chest(0.2f, 0).Head(0, 0, 0.3f).Right(0.18f, 0.5f, 0.1f).Left(-0.18f, 0.5f, 0.1f).Elbows(0.4f, 0.4f);
            b.At(1).Still().Hips(0, 0.03f, -0.05f).Chest(0.45f, 0.5f, 0.2f).Head(0.6f, 0.3f, 0.5f).Right(-0.12f, 0.66f, 0.18f).Left(0.12f, 0.66f, 0.20f).Elbows(0.8f, 0.8f); b.At(3).Still(); return b;
        }

        private static Blow Fall()
        {
            Blow b = Base("voice falls"); b.Ease = 0.14f; b.Strain = 0.8f;
            b.At(0).Chest(0, 0).Right(0.22f, 0.6f, 0.1f).Left(-0.22f, 0.6f, 0.1f).Elbows(0.8f, 0.8f);
            b.At(0.4f).Hips(0, 0.04f, -0.08f).Hip(-0.2f, 0).Chest(-0.7f, 0).Head(-1, 0).Right(0.44f, 0.98f, -0.05f).Left(-0.44f, 0.98f, -0.05f).Elbows(1, 1);
            b.At(1.2f).Hips(0, -0.30f, 0).Hip(0.2f, 0).Chest(0.70f, 0.2f, 0.1f).Head(0.6f, 0, 0.4f).Right(0.16f, 0.36f, 0.28f).Left(-0.22f, 0.40f, 0.22f).Elbows(0.5f, 0.5f);
            b.At(2.2f).Still().Hips(0, -0.47f, 0.03f).Hip(0.75f, 0.1f).Chest(1.45f, 0.25f, 0.12f).Head(0.8f, 0.4f, 0.3f).Right(0.30f, 0.03f, 0.42f).Left(-0.24f, 0.03f, 0.45f).Elbows(0.2f, 0.2f);
            return b;
        }
    }
}

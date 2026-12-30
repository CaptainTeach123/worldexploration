#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Wychwood Warden: vast, and patient. Everything starts in the hips, arrives late in the hands, and goes on
    /// for a while after it has landed. Shoulders stand at 0.80 for every body here, and its arms reach 0.44.
    /// </summary>
    internal static class WardenActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(); all["rooted"] = Rooted(); all["warden_slam"] = Slam(0); all["warden_hold"] = Slam(1); all["warden_quake"] = Slam(2); all["slam"] = Slam(0);
            all["warden_sweep"] = Sweep(); all["warden_roots"] = Stamp(false); all["warden_furrow"] = Stamp(true); all["warden_reproach"] = Reproach(); all["turn"] = Wrath(); all["reel"] = Reel(); all["bow"] = Bow(); all["dead"] = Fall();
        }

        private static Blow Base(string name) => new Blow(name) { Ease = 0.35f }.Stance(-0.13f, 0.06f, -0.2f, 0.13f, -0.05f, 0.3f);

        /// <summary>Leaning over its own fists, and slowly looking from side to side.</summary>
        private static Blow Idle()
        {
            Blow b = Base("warden idle");
            b.At(0).Still().Hips(0, -0.05f, -0.02f).Hip(0.10f, 0.05f).Chest(0.30f, 0.05f).Head(0.10f, 0.15f).Right(0.27f, 0.40f, 0.13f).Left(-0.27f, 0.42f, 0.09f).Elbows(0.6f, 0.6f);
            b.At(0.5f).Still().Hips(0.015f, -0.035f, -0.02f).Chest(0.24f, -0.06f, 0.03f).Head(0.06f, -0.2f).Right(0.28f, 0.43f, 0.10f).Left(-0.27f, 0.41f, 0.13f);
            b.Again(1, 0).Still(); return b;
        }

        /// <summary>Asleep on its feet, and nothing but a tree.</summary>
        private static Blow Rooted()
        {
            Blow b = Base("warden rooted");
            b.At(0).Still().Hips(0, -0.02f, 0).Hip(0.04f, 0).Chest(0.36f, 0, 0.04f).Head(0.45f, 0.1f).Right(0.20f, 0.40f, 0.10f).Left(-0.21f, 0.39f, 0.08f).Elbows(0.2f, 0.2f);
            b.At(0.5f).Still().Hips(0, -0.016f, 0).Chest(0.34f, 0, 0.04f); b.Again(1, 0).Still(); return b;
        }

        /// <param name="kind">0 falls at once, 1 waits at the top, 2 shakes the ground all round.</param>
        private static Blow Slam(int kind)
        {
            Blow b = Base(kind == 0 ? "warden slam" : kind == 1 ? "warden held blow" : "warden quake"); b.Strain = kind == 1 ? 1.6f : 0.8f; b.Lands = 1.2f; float w = kind == 2 ? 0.07f : 0, top = kind == 1 ? 0.42f : 0.62f;
            b.Foot(0.08f, false, 0.16f, -0.12f, 0.35f).Foot(0.86f, false, 0.15f, 0.10f, 0.1f);
            b.At(0).Hips(0, -0.06f, -0.02f).Hip(0.10f, 0).Chest(0.34f, 0).Head(0, 0).Right(0.27f, 0.42f, 0.16f).Left(-0.27f, 0.42f, 0.16f).Elbows(0.6f, 0.6f);
            b.At(0.16f).Hips(0, -0.13f, 0).Hip(0.16f, 0).Chest(0.52f, 0).Head(0.2f, 0).Right(0.25f, 0.36f, 0.22f).Left(-0.25f, 0.36f, 0.22f);
            b.At(top).Hips(0, 0.0f, -0.08f).Hip(-0.14f, 0).Chest(-0.30f, 0).Head(-0.25f, 0).Right(0.17f + w, 1.17f, 0.02f).Left(-0.17f - w, 1.17f, 0.02f).Elbows(1, 1);
            b.At(0.84f).Still().Hips(0, 0.015f, -0.10f).Hip(-0.18f, 0).Chest(-0.42f, 0).Head(-0.1f, 0).Right(0.15f + w, 1.20f, -0.05f).Left(-0.15f - w, 1.20f, -0.05f);
            b.At(0.94f).Hips(0, -0.06f, 0.02f).Hip(0.05f, 0).Chest(0.15f, 0).Head(0.1f, 0).Right(0.14f + w, 1.05f, 0.27f).Left(-0.14f - w, 1.05f, 0.27f).Elbows(0.7f, 0.7f);
            b.At(1.12f).Hips(0, -0.20f, 0.08f).Hip(0.40f, 0).Chest(0.95f, 0).Head(0.3f, 0).Right(0.13f + w, 0.12f, 0.46f).Left(-0.13f - w, 0.12f, 0.46f).Elbows(0.3f, 0.3f);
            b.At(1.8f).Still().Hips(0, -0.23f, 0.07f).Hip(0.42f, 0).Chest(1.02f, 0).Right(0.14f + w, 0.07f, 0.45f).Left(-0.14f - w, 0.07f, 0.45f);
            b.At(2.35f).Still().Hips(0, -0.21f, 0.06f).Chest(0.95f, 0.04f).Head(0.1f, 0.1f).Right(0.15f + w, 0.08f, 0.43f).Left(-0.15f - w, 0.08f, 0.42f);
            b.At(3.0f).Hips(0, -0.07f, -0.01f).Hip(0.12f, 0).Chest(0.36f, 0).Head(0, 0).Right(0.26f, 0.38f, 0.20f).Left(-0.26f, 0.40f, 0.18f).Elbows(0.6f, 0.6f);
            return b;
        }

        /// <summary>The right arm goes back until the chest shows its side, and comes round at the height of a man.</summary>
        private static Blow Sweep()
        {
            Blow b = Base("warden sweep"); b.Strain = 0.8f; b.Foot(0.1f, false, 0.20f, -0.16f, 0.7f).Foot(0.85f, false, 0.17f, 0.12f, -0.1f).Foot(0.1f, true, -0.12f, 0.12f, 0);
            b.At(0).Hips(0, -0.06f, -0.02f).Hip(0.08f, 0.1f).Chest(0.28f, 0.1f).Head(0, 0).Right(0.29f, 0.42f, 0.12f).Left(-0.27f, 0.42f, 0.14f).Elbows(0.6f, 0.6f);
            b.At(0.62f).Hips(0.05f, -0.10f, -0.05f).Hip(0.04f, 0.75f).Chest(0.10f, 1.25f, -0.18f).Head(0.05f, 0.1f).Right(0.42f, 0.86f, -0.28f).Left(-0.10f, 0.62f, 0.34f).Elbows(1, 0.6f);
            b.At(0.84f).Still().Hips(0.06f, -0.12f, -0.06f).Hip(0.04f, 0.85f).Chest(0.12f, 1.42f, -0.20f).Right(0.38f, 0.88f, -0.35f).Left(-0.08f, 0.64f, 0.35f);
            b.At(0.94f).Hips(0.02f, -0.13f, 0.02f).Hip(0.10f, 0.25f).Chest(0.26f, 0.6f, -0.05f).Right(0.52f, 0.55f, 0.15f).Left(-0.24f, 0.56f, 0.18f).Elbows(0.7f, 0.5f);
            b.At(1.4f).Hips(-0.01f, -0.14f, 0.06f).Hip(0.14f, -0.15f).Chest(0.36f, -0.15f, 0.06f).Right(0.12f, 0.42f, 0.50f).Left(-0.36f, 0.56f, 0.02f).Elbows(0.4f, 0.6f);
            b.At(2.0f).Hips(-0.05f, -0.12f, 0.06f).Hip(0.10f, -0.7f).Chest(0.30f, -1.05f, 0.10f).Head(0.1f, -0.2f).Right(-0.28f, 0.52f, 0.34f).Left(-0.36f, 0.62f, -0.20f);
            b.At(2.3f).Still().Hip(0.10f, -0.78f).Chest(0.28f, -1.22f, 0.10f).Right(-0.36f, 0.58f, 0.22f).Left(-0.34f, 0.62f, -0.24f);
            b.At(3.0f).Hips(0, -0.06f, 0).Hip(0.10f, -0.1f).Chest(0.32f, -0.2f).Head(0, 0).Right(0.22f, 0.42f, 0.24f).Left(-0.29f, 0.46f, 0.06f).Elbows(0.6f, 0.6f);
            return b;
        }

        /// <summary>One knee as high as the chest, both arms out for balance, and all of it into the ground.</summary>
        private static Blow Stamp(bool left)
        {
            Blow b = Base("warden stamp"); b.Strain = 0.6f; b.Lands = 1.15f; if (left) b.Foot(0.9f, true, -0.12f, 0.20f, 0); else b.Foot(0.9f, false, 0.12f, 0.20f, 0);
            Key K(float t) => b.At(t); float s = left ? -1 : 1;
            K(0).Hips(0, -0.06f, -0.02f).Hip(0.08f, 0).Chest(0.28f, 0).Right(0.27f, 0.42f, 0.14f).Left(-0.27f, 0.42f, 0.14f).Elbows(0.6f, 0.6f).Raise(0, 0);
            K(0.6f).Hips(-0.075f * s, 0.01f, -0.06f).Hip(-0.15f, 0.15f * s, 0.16f * s).Chest(-0.06f, 0.35f * s, 0.12f * s).Head(0.2f, 0).Right(0.46f, 0.86f, 0.10f).Left(-0.46f, 0.86f, 0.10f).Elbows(1, 1); Lift(b, left, 0.30f);
            K(0.84f).Still().Hips(-0.085f * s, 0.02f, -0.075f).Hip(-0.2f, 0.18f * s, 0.18f * s).Chest(-0.12f, 0.4f * s, 0.14f * s).Right(0.44f, 0.97f, 0.02f).Left(-0.44f, 0.97f, 0.02f); Lift(b, left, 0.36f);
            K(0.95f).Hips(0, -0.06f, 0.03f).Hip(0.1f, 0).Chest(0.30f, 0.05f * s).Right(0.44f, 0.66f, 0.18f).Left(-0.44f, 0.66f, 0.18f); Lift(b, left, 0.10f);
            K(1.1f).Hips(0.03f * s, -0.15f, 0.07f).Hip(0.26f, -0.1f * s).Chest(0.62f, -0.15f * s).Head(0.25f, 0).Right(0.38f, 0.40f, 0.22f).Left(-0.38f, 0.40f, 0.22f).Elbows(0.6f, 0.6f).Raise(0, 0);
            K(1.9f).Still().Hips(0.03f * s, -0.17f, 0.07f).Chest(0.70f, -0.18f * s).Right(0.36f, 0.32f, 0.22f).Left(-0.36f, 0.32f, 0.22f);
            K(3).Hips(0, -0.06f, -0.01f).Hip(0.10f, 0).Chest(0.32f, 0).Head(0, 0).Right(0.27f, 0.42f, 0.15f).Left(-0.27f, 0.42f, 0.13f);
            return b;
        }
        private static void Lift(Blow b, bool left, float h) => b.Keys[b.Keys.Count - 1].Raise(left ? h : 0, left ? 0 : h);

        /// <summary>It opens itself to the sky, wider than any tree, and the stones come down.</summary>
        private static Blow Reproach()
        {
            Blow b = Base("warden reproach"); b.Strain = 1.2f; b.Lands = 1.1f; b.Foot(0.1f, true, -0.19f, 0.02f, -0.45f).Foot(0.2f, false, 0.19f, 0.02f, 0.45f);
            b.At(0).Hips(0, -0.06f, 0).Hip(0.10f, 0).Chest(0.40f, 0).Right(0.24f, 0.42f, 0.18f).Left(-0.24f, 0.42f, 0.18f).Elbows(0.6f, 0.6f);
            b.At(0.22f).Hips(0, -0.14f, 0.02f).Hip(0.25f, 0).Chest(0.80f, 0).Head(0.5f, 0).Right(-0.02f, 0.46f, 0.30f).Left(0.02f, 0.46f, 0.32f).Elbows(0.7f, 0.7f);
            b.At(0.7f).Hips(0, -0.01f, -0.04f).Hip(-0.1f, 0).Chest(-0.25f, 0).Head(-0.5f, 0).Right(0.52f, 0.96f, 0.02f).Left(-0.52f, 0.96f, 0.02f).Elbows(1, 1);
            b.At(1.0f).Still().Hips(0, 0.0f, -0.05f).Hip(-0.14f, 0).Chest(-0.36f, 0).Head(-0.65f, 0).Right(0.47f, 1.09f, -0.02f).Left(-0.47f, 1.09f, -0.02f);
            b.At(1.3f).Hips(0, -0.10f, 0.02f).Hip(0.1f, 0).Chest(0.34f, 0).Head(0, 0).Right(0.40f, 0.52f, 0.28f).Left(-0.40f, 0.52f, 0.28f);
            b.At(2.2f).Still().Hips(0, -0.12f, 0.02f).Chest(0.42f, 0).Right(0.36f, 0.44f, 0.27f).Left(-0.36f, 0.44f, 0.27f);
            b.At(3).Hips(0, -0.06f, 0).Hip(0.10f, 0).Chest(0.32f, 0).Right(0.27f, 0.42f, 0.14f).Left(-0.27f, 0.42f, 0.14f).Elbows(0.6f, 0.6f);
            return b;
        }

        /// <summary>Between two manners: it folds up, shakes, and stands taller than before.</summary>
        private static Blow Wrath()
        {
            Blow b = Base("warden wrath"); b.Strain = 2.2f;
            b.At(0).Hips(0, -0.08f, 0).Hip(0.15f, 0).Chest(0.45f, 0).Right(0.25f, 0.42f, 0.18f).Left(-0.25f, 0.42f, 0.18f).Elbows(0.6f, 0.6f);
            b.At(0.45f).Still().Hips(0, -0.25f, 0.02f).Hip(0.45f, 0).Chest(1.10f, 0).Head(0.6f, 0).Right(-0.06f, 0.32f, 0.36f).Left(0.06f, 0.33f, 0.40f).Elbows(0.8f, 0.8f);
            b.At(0.9f).Hips(0, -0.24f, 0.02f).Chest(1.05f, 0.1f);
            b.At(1.6f).Hips(0, 0.02f, -0.05f).Hip(-0.15f, 0).Chest(-0.40f, 0).Head(-0.5f, 0).Right(0.50f, 0.72f, -0.10f).Left(-0.50f, 0.72f, -0.10f).Elbows(1, 1);
            b.At(2.3f).Still().Hips(0, 0.02f, -0.05f).Chest(-0.44f, 0.08f).Head(-0.55f, 0.2f).Right(0.52f, 0.66f, -0.08f).Left(-0.52f, 0.66f, -0.08f);
            b.At(3).Hips(0, -0.06f, 0).Hip(0.10f, 0).Chest(0.32f, 0).Head(0, 0).Right(0.27f, 0.42f, 0.14f).Left(-0.27f, 0.42f, 0.14f).Elbows(0.6f, 0.6f);
            return b;
        }

        private static Blow Reel()
        {
            Blow b = Base("warden reel"); b.Ease = 0.2f; b.Foot(0.15f, false, 0.16f, -0.22f, 0.5f);
            b.At(0).Hips(0, -0.06f, 0).Chest(0.2f, 0).Right(0.27f, 0.46f, 0.12f).Left(-0.27f, 0.46f, 0.12f).Elbows(0.7f, 0.7f);
            b.At(0.55f).Hips(0.03f, -0.06f, -0.12f).Hip(-0.2f, 0.3f).Chest(-0.42f, 0.55f, -0.2f).Head(-0.5f, 0.3f).Right(0.42f, 0.78f, -0.22f).Left(-0.30f, 0.90f, 0.20f).Elbows(1, 1);
            b.At(1.3f).Hips(0.02f, -0.22f, -0.04f).Hip(0.30f, 0.1f).Chest(0.85f, 0.15f, -0.1f).Head(0.5f, 0).Right(0.30f, 0.12f, 0.26f).Left(-0.22f, 0.30f, 0.32f).Elbows(0.6f, 0.6f);
            b.At(2.3f).Still().Hips(0.02f, -0.24f, -0.03f).Chest(0.92f, 0.1f, -0.1f).Right(0.30f, 0.07f, 0.26f).Left(-0.20f, 0.28f, 0.33f);
            b.At(3).Hips(0, -0.08f, 0).Hip(0.10f, 0).Chest(0.36f, 0).Head(0, 0).Right(0.27f, 0.40f, 0.16f).Left(-0.27f, 0.40f, 0.14f);
            return b;
        }

        /// <summary>Down on one knee, with its brow to whoever kept the promise.</summary>
        private static Blow Bow()
        {
            Blow b = Base("warden bow"); b.Ease = 0.5f; b.Foot(0.1f, false, 0.14f, -0.30f, 0.2f).Foot(0.1f, true, -0.13f, 0.14f, 0);
            b.At(0).Hips(0, -0.06f, 0).Chest(0.3f, 0).Right(0.27f, 0.44f, 0.14f).Left(-0.27f, 0.44f, 0.14f).Elbows(0.6f, 0.6f);
            b.At(1).Still().Hips(0, -0.36f, -0.05f).Hip(0.18f, 0).Chest(0.72f, 0).Head(0.55f, 0).Right(0.24f, 0.08f, 0.24f).Left(-0.18f, 0.32f, 0.28f).Elbows(0.4f, 0.4f);
            b.At(2.4f).Still().Hips(0, -0.365f, -0.05f).Chest(0.78f, 0); b.At(3).Still().Hips(0, -0.36f, -0.05f).Chest(0.74f, 0);
            return b;
        }

        private static Blow Fall()
        {
            Blow b = Base("warden falls"); b.Ease = 0.25f; b.Foot(0.2f, false, 0.15f, -0.20f, 0.5f);
            b.At(0).Hips(0, -0.06f, 0).Chest(0.1f, 0).Right(0.27f, 0.5f, 0.12f).Left(-0.27f, 0.5f, 0.12f).Elbows(0.8f, 0.8f);
            b.At(0.6f).Hips(0, -0.02f, -0.08f).Hip(-0.2f, 0).Chest(-0.5f, 0.1f).Head(-0.8f, 0).Right(0.46f, 0.95f, 0).Left(-0.46f, 0.98f, 0.02f).Elbows(1, 1);
            b.At(1.12f).Still().Hips(0, -0.36f, -0.05f).Hip(0.1f, 0).Chest(0.35f, 0.1f).Head(0.4f, 0).Right(0.34f, 0.32f, 0.16f).Left(-0.34f, 0.32f, 0.18f).Elbows(0.4f, 0.4f);
            b.At(1.9f).Hips(0, -0.40f, 0.0f).Hip(0.55f, 0).Chest(1.15f, 0.12f, 0.05f).Head(0.6f, 0.2f).Right(0.30f, 0.06f, 0.42f).Left(-0.28f, 0.06f, 0.44f);
            b.At(2.3f).Still().Hips(0, -0.44f, 0.02f).Hip(0.75f, 0).Chest(1.45f, 0.15f, 0.08f).Head(0.8f, 0.3f).Right(0.36f, 0.04f, 0.42f).Left(-0.33f, 0.04f, 0.46f);
            return b;
        }
    }
}

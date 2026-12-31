#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// The Murmur: somebody one used to know. It stands with hanging arms and a head that is a little too heavy, and when it
    /// walks the arms do not swing. It has forgotten what they are for, until it remembers. Its falls are those of people.
    /// </summary>
    internal static class MurmurActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(); all["still"] = Idle(); all["stare"] = Stare(); all["tilt"] = Tilt(); all["press"] = Press(); all["spent"] = Spent(); all["murmur_grasp"] = Grasp(); all["murmur_whisper"] = Whisper();
            all["reel"] = Reel(); all["stumble"] = Reel(); all["out"] = Out(); all["in"] = In(); all["burn"] = Burn();
        }

        private static Blow Base(string name, float ease = 0.18f) => new Blow(name) { Ease = ease }.Stance(-0.055f, 0.02f, 0, 0.055f, -0.03f, 0.05f);
        private static Key Hang(this Key k) => k.Hips(0, 0, 0).Hip(0.03f, 0).Chest(0.14f, 0).Head(0.10f, 0, 0.12f).Right(0.13f, 0.41f, 0.05f).Left(-0.13f, 0.40f, 0.04f).Elbows(0, 0);

        /// <summary>Folded over its own arms. So every blow ends, and so it is spent, and in between it does not stand up again.</summary>
        private static Key Worn(this Key k) => k.Hips(0.01f, -0.07f, -0.03f).Hip(0.18f, 0).Chest(0.78f, 0.05f, 0.05f).Head(0.70f, 0, 0.15f).Right(0.12f, 0.33f, 0.20f).Left(-0.12f, 0.32f, 0.19f).Elbows(0, 0);

        private static Blow Idle() { Blow b = Base("murmur stands", 0.3f); b.At(0).Still().Hang(); b.At(1).Still(); return b; }
        /// <summary>It has raised its face.</summary>
        private static Blow Stare() { Blow b = Base("murmur looks", 0.1f); b.At(0).Still().Hang().Chest(0.05f, 0).Head(-0.18f, 0, 0.05f); b.At(1).Still(); return b; }
        private static Blow Tilt() { Blow b = Base("murmur listens", 0.09f); b.At(0).Still().Hang().Chest(0.08f, 0, 0.06f).Head(0.02f, 0, 0.75f); b.At(1).Still(); return b; }

        /// <summary>Both palms on somebody's chest, and the whole of a dead man's weight behind them.</summary>
        private static Blow Press()
        {
            Blow b = Base("murmur presses", 0.2f); b.At(0).Hips(0, -0.03f, 0.04f).Hip(0.18f, 0.1f).Chest(0.42f, 0.12f).Head(0.10f, 0, 0.35f).Right(0.09f, 0.70f, 0.30f).Left(-0.10f, 0.66f, 0.31f).Elbows(0.5f, 0.6f);
            b.At(0.5f).Hips(0, -0.045f, 0.05f).Hip(0.2f, -0.1f).Chest(0.46f, -0.14f).Head(0.05f, 0.1f, 0.15f).Right(0.10f, 0.66f, 0.31f).Left(-0.09f, 0.71f, 0.30f); b.Again(1, 0); return b;
        }

        /// <summary>Folded over its own arms, which hang down before it, and it sways.</summary>
        private static Blow Spent()
        {
            Blow b = Base("murmur is spent", 0.28f); b.At(0).Worn();
            b.At(0.5f).Hips(-0.01f, -0.06f, -0.03f).Chest(0.72f, -0.05f, -0.05f).Head(0.64f, 0, -0.05f).Right(0.12f, 0.35f, 0.18f).Left(-0.12f, 0.34f, 0.18f); b.Again(1, 0); return b;
        }

        private static Blow Grasp()
        {
            Blow b = Base("murmur grasps"); b.Strain = 0.6f;
            b.At(0).Hang(); b.At(0.35f).Still().Hips(0, 0.01f, -0.04f).Hip(-0.08f, 0).Chest(-0.12f, 0.1f).Head(-0.15f, 0, 0.5f).Right(0.24f, 0.84f, 0.14f).Left(-0.24f, 0.80f, 0.16f).Elbows(0.9f, 0.9f); b.At(0.85f).Still().Hips(0, 0.02f, -0.06f).Chest(-0.18f, 0.12f).Right(0.27f, 0.89f, 0.08f).Left(-0.27f, 0.85f, 0.10f);
            b.At(1.25f).Hips(0, -0.06f, 0.10f).Hip(0.18f, 0).Chest(0.5f, 0).Head(0.1f, 0, 0.1f).Right(0.05f, 0.72f, 0.40f).Left(-0.05f, 0.68f, 0.41f).Elbows(0.6f, 0.6f); b.At(2.1f).Still().Hips(0, -0.08f, 0.07f).Chest(0.62f, -0.1f).Head(0.35f, 0, -0.2f).Right(0.03f, 0.58f, 0.27f).Left(-0.03f, 0.55f, 0.27f);
            b.At(3).Worn(); return b;
        }

        /// <summary>It leans in as one does to tell somebody a secret, with a hand beside its mouth.</summary>
        private static Blow Whisper()
        {
            Blow b = Base("murmur whispers"); b.Lands = 1.05f;
            b.At(0).Hang(); b.At(0.4f).Still().Hips(0.02f, -0.02f, 0.05f).Hip(0.15f, 0).Chest(0.40f, -0.25f, 0.1f).Head(0.25f, -0.35f, -0.35f).Right(0.09f, 0.77f, 0.15f).Left(-0.14f, 0.42f, 0.10f).Elbows(0.5f, 0.1f); b.At(0.95f).Still().Hips(0.02f, -0.03f, 0.08f).Chest(0.46f, -0.28f, 0.12f).Head(0.3f, -0.4f, -0.45f);
            b.At(1.1f).Head(0.2f, -0.35f, -0.5f).Right(0.08f, 0.76f, 0.19f); b.At(2.1f).Still().Head(0.22f, -0.3f, -0.4f); b.At(3).Worn(); return b;
        }

        private static Blow Reel()
        {
            Blow b = Base("murmur reels", 0.06f); b.At(0).Hang(); b.At(0.6f).Hips(0.02f, -0.03f, -0.09f).Hip(-0.2f, 0.2f).Chest(-0.4f, 0.5f, 0.2f).Head(-0.5f, 0.4f, 0.4f).Right(0.28f, 0.62f, -0.08f).Left(-0.26f, 0.72f, 0.12f).Elbows(0.6f, 0.7f); b.At(1.6f).Hips(0, -0.09f, 0).Hip(0.15f, 0).Chest(0.6f, 0.2f).Head(0.6f, 0.1f, 0.2f).Right(0.10f, 0.50f, 0.18f).Left(-0.08f, 0.52f, 0.18f); b.At(3).Hang(); return b;
        }

        /// <summary>It draws itself together, and there is no more of it.</summary>
        private static Blow Out() { Blow b = Base("murmur goes out", 0.05f); b.At(0).Hang(); b.At(1).Still().Hips(0, -0.10f, 0).Chest(0.7f, 0.3f).Head(1, 0.2f, 0.2f).Right(-0.02f, 0.60f, 0.14f).Left(0.02f, 0.62f, 0.15f).Elbows(0.7f, 0.7f); b.At(3).Still(); return b; }
        private static Blow In() { Blow b = Base("murmur stands there", 0); b.At(0).Still().Hang().Head(0.6f, 0, 0.1f); b.At(1.2f).Still().Hang().Head(-0.02f, 0, 0.1f); b.At(3).Still(); return b; }

        private static Blow Burn()
        {
            Blow b = Base("murmur burns", 0.12f); b.Strain = 3; b.At(0).Hang(); b.At(0.3f).Hips(0, 0.02f, -0.05f).Hip(-0.12f, 0).Chest(-0.5f, 0).Head(-0.7f, 0, 0.2f).Right(0.30f, 0.95f, 0.02f).Left(-0.30f, 0.98f, 0.02f).Elbows(1, 1); b.At(1).Chest(-0.55f, 0.2f).Head(-0.8f, 0.2f, -0.3f).Right(0.24f, 1.0f, 0.10f);
            b.At(2).Hips(0, -0.28f, 0).Hip(0.1f, 0).Chest(0.3f, 0).Head(-0.4f, 0, 0.2f).Right(0.20f, 0.62f, 0.28f).Left(-0.22f, 0.60f, 0.26f); b.At(3).Hips(0, -0.33f, -0.05f).Hip(0.6f, 0).Chest(1.3f, 0.1f).Head(1, 0, 0.2f).Right(0.18f, 0.06f, 0.34f).Left(-0.16f, 0.05f, 0.34f).Elbows(0.2f, 0.2f); return b;
        }
    }

    /// <summary>The Reeve: he has a manor, a staff and a list. He is in no hurry, and he does not stop for a blow. The staff stays in his right hand.</summary>
    internal static class ReeveActs
    {
        public static void Add(Dictionary<string, Blow> all)
        {
            all["idle"] = Idle(0); all["still"] = Idle(0); all["stare"] = Idle(-0.25f); all["tilt"] = Idle(0.6f); all["press"] = Idle(0); all["spent"] = Spent(); all["reeve_crook"] = Crook(); all["reeve_part"] = Part(); all["reel"] = Reel(); all["stumble"] = Reel(); all["burn"] = Kneel(true); all["dead_1"] = Kneel(false); all["dead_2"] = Topple(); all["dead"] = Kneel(false);
        }

        private static Blow Base(string name, float ease = 0.25f) => new Blow(name) { Ease = ease }.Stance(-0.08f, 0.04f, -0.1f, 0.08f, -0.03f, 0.2f);
        private static Key Stand(this Key k) => k.Hips(0, 0, 0).Hip(0, 0).Chest(0.10f, 0.05f).Head(0.2f, 0, 0.08f).Right(0.24f, 0.64f, 0.16f).Aim(0.03f, 1, 0.03f).Left(-0.14f, 0.47f, 0.06f).Elbows(0.4f, 0.1f);

        /// <summary>Bent over the staff, with both hands on it and the head nearly down to them. So every blow of his ends.</summary>
        private static Key Worn(this Key k) => k.Hips(0, -0.10f, -0.02f).Hip(0.15f, 0).Chest(0.80f, 0.05f).Head(0.60f, 0, 0.1f).Right(0.08f, 0.62f, 0.36f).Aim(0.03f, 1, 0.03f).Left(0.00f, 0.70f, 0.36f).Elbows(0.7f, 0.6f);

        private static Blow Idle(float tilt)
        {
            Blow b = Base("reeve counts", 0.4f); b.At(0).Still().Stand().Head(0.15f, -0.35f, 0.1f + tilt).Left(-0.12f, 0.60f, 0.20f); b.At(0.3f).Still().Head(0.15f, -0.1f, 0.1f + tilt).Left(-0.10f, 0.63f, 0.21f); b.At(0.6f).Still().Head(0.15f, 0.2f, 0.1f + tilt).Left(-0.12f, 0.60f, 0.20f); b.At(0.8f).Still().Head(0.3f, 0.4f, 0.2f + tilt); b.Again(1, 0).Still(); return b;
        }

        /// <summary>He leans on the staff like an old man, for as long as an old man would.</summary>
        private static Blow Spent()
        {
            Blow b = Base("reeve is spent", 0.3f); b.At(0).Worn();
            b.At(0.5f).Hips(0, -0.09f, -0.02f).Chest(0.72f, 0.04f).Head(0.52f, 0, 0.05f); b.Again(1, 0); return b;
        }

        private static Blow Crook()
        {
            Blow b = Base("reeve's crook"); b.Strain = 0.5f; b.At(0).Stand(); b.At(0.6f).Hips(0.02f, 0.01f, -0.05f).Hip(-0.05f, 0.5f).Chest(-0.1f, 0.95f, -0.15f).Head(0.1f, 0, 0.2f).Right(0.36f, 0.86f, -0.14f).Aim(0.7f, 0.5f, -0.5f).Left(-0.05f, 0.62f, 0.26f).Elbows(0.9f, 0.5f); b.At(0.88f).Still().Chest(-0.12f, 1.05f, -0.18f).Right(0.36f, 0.88f, -0.18f);
            b.At(1.3f).Hips(0, -0.05f, 0.08f).Hip(0.12f, -0.2f).Chest(0.35f, -0.3f).Head(0, 0, 0).Right(0.10f, 0.58f, 0.38f).Aim(-0.3f, 0.05f, 1).Left(-0.24f, 0.60f, 0.02f); b.At(2).Hips(-0.02f, -0.06f, 0.07f).Chest(0.38f, -0.85f).Right(-0.18f, 0.50f, 0.28f).Aim(-1, 0, 0.3f); b.At(2.35f).Still().Chest(0.36f, -0.95f).Right(-0.22f, 0.50f, 0.22f); b.At(3).Worn(); return b;
        }

        /// <summary>He lifts the staff in both hands and sets it down between them.</summary>
        private static Blow Part()
        {
            Blow b = Base("the Parting"); b.Strain = 0.8f; b.Lands = 1.1f; b.At(0).Stand(); b.At(0.45f).Hips(0, 0.03f, -0.05f).Hip(-0.08f, 0).Chest(-0.25f, 0).Head(-0.2f, 0, 0).Right(0.10f, 1.06f, 0.10f).Aim(0, 0.95f, -0.3f).Left(-0.08f, 0.96f, 0.14f).Elbows(1, 1); b.At(0.9f).Still().Hips(0, 0.04f, -0.06f).Chest(-0.32f, 0).Right(0.10f, 1.10f, 0.05f).Aim(0, 0.8f, -0.6f);
            b.At(1.1f).Hips(0, -0.12f, 0.12f).Hip(0.2f, 0).Chest(0.7f, 0).Head(0.1f, 0, 0).Right(0.05f, 0.42f, 0.38f).Aim(0, -0.15f, 1).Left(-0.07f, 0.44f, 0.32f).Elbows(0.6f, 0.6f); b.At(2.2f).Still().Chest(0.74f, 0).Head(-0.3f, 0, 0.15f); b.At(3).Worn(); return b;
        }

        private static Blow Reel()
        {
            Blow b = Base("reeve reels", 0.08f); b.Strain = 0.6f; b.At(0).Stand(); b.At(0.35f).Hips(0.03f, -0.02f, -0.14f).Hip(-0.2f, 0.2f).Chest(-0.5f, 0.4f, -0.2f).Head(-0.6f, 0.2f, -0.4f).Right(0.40f, 0.80f, 0.0f).Aim(0.5f, 0.9f, 0.2f).Left(-0.36f, 0.84f, 0.05f).Elbows(1, 1); b.At(1.2f).Still().Hips(0, -0.13f, 0).Hip(0.2f, 0).Chest(0.85f, 0.1f).Head(0.6f, 0, 0.3f).Right(0.22f, 0.52f, 0.24f).Aim(0, 1, 0.1f).Left(-0.12f, 0.10f, 0.30f).Elbows(0.6f, 0.2f); b.At(2.3f).Still().Head(0.2f, 0.2f, 0.3f); b.At(3).Stand(); return b;
        }

        /// <summary>Down on his knees, one hand still out towards the nearest of them, and the staff goes last.</summary>
        private static Blow Kneel(bool burns)
        {
            Blow b = Base(burns ? "reeve burns" : "reeve kneels", 0.12f); b.Strain = burns ? 2.5f : 0.8f; b.At(0).Stand(); b.At(0.5f).Hips(0, -0.04f, 0.08f).Hip(0.1f, 0).Chest(0.1f, 0.2f).Head(-0.3f, 0, 0.1f).Left(-0.08f, 0.80f, 0.40f).Elbows(0.5f, 0.6f); b.At(1.2f).Hips(0, burns ? -0.1f : -0.28f, 0.02f).Chest(0.3f, 0.1f).Head(-0.4f, 0, 0.2f).Right(0.20f, 0.52f, 0.24f).Left(-0.08f, 0.66f, 0.42f); b.At(1.7f).Still().Hips(0, burns ? -0.12f : -0.30f, 0.02f).Chest(0.35f, 0.1f).Head(-0.3f, 0, 0.35f);
            b.At(2.5f).Hips(0, burns ? -0.16f : -0.37f, 0.02f).Hip(burns ? 0.3f : 0.7f, 0).Chest(1.35f, 0.2f, 0.1f).Head(1, 0.3f, 0.2f).Right(0.32f, 0.05f, 0.30f).Aim(0.4f, 0.02f, 1).Left(-0.18f, 0.03f, 0.44f).Elbows(0.2f, 0.2f); b.At(3).Still(); return b;
        }

        /// <summary>He goes over backwards, all of a piece, like something that was never more than set up.</summary>
        private static Blow Topple()
        {
            Blow b = Base("reeve topples", 0.1f); b.Strain = 0.4f; b.At(0).Stand(); b.At(0.5f).Still().Hips(0, 0.01f, -0.06f).Hip(-0.12f, 0).Chest(-0.2f, 0.1f).Head(-0.5f, 0, 0.3f).Right(0.30f, 0.80f, 0.05f).Aim(0.4f, 1, 0).Left(-0.30f, 0.84f, 0.05f).Elbows(0.8f, 0.8f); b.At(1.3f).Hips(0, -0.20f, -0.20f).Hip(-0.8f, 0).Chest(-1.0f, 0).Head(-1.0f, 0, 0.1f).Right(0.40f, 0.50f, -0.25f).Left(-0.40f, 0.50f, -0.25f);
            b.At(2).Hips(0, -0.40f, -0.26f).Hip(-1.45f, 0).Chest(-1.55f, 0).Head(-1.5f, 0.3f, 0).Right(0.42f, 0.05f, -0.45f).Aim(1, 0.02f, -0.3f).Left(-0.42f, 0.05f, -0.45f).Elbows(0.3f, 0.3f); b.At(2.4f).Still(); return b;
        }
    }
}

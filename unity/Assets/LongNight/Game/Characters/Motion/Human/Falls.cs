#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>A movement that plays once.</summary>
    internal sealed class Single
    {
        public readonly string Clip; public readonly float From, To, Seconds, Ease;
        /// <summary>Stays in its last pose, finishes after its act has ended, or leaves the ground.</summary>
        public readonly bool Hold, Tail, Free;
        /// <summary>Is broken off by whoever walks on.</summary>
        public bool IsIdle => Clip.StartsWith("gather", System.StringComparison.Ordinal) || Clip == "pick_up";
        /// <summary>Lies on the back at the end, which decides how they get up again.</summary>
        public bool OnBack;
        /// <summary>Share of the time in which half of the clip has passed. Below a half the body goes down fast and then comes to rest.</summary>
        public float Half = 0.5f;
        public Single(string clip, float from, float to, float seconds, float ease, bool hold = false, bool tail = false, bool free = false) { Clip = clip; From = from; To = to; Seconds = seconds; Ease = ease; Hold = hold; Tail = tail; Free = free; }

        /// <summary>The moment of the clip that belongs to a time.</summary>
        public float At(float time)
        {
            float u = Turn.Clamp(time / Seconds); if (Half != 0.5f) u = u / ((1 / Half - 2) * (1 - u) + 1);
            return Turn.Mix(From, To, u);
        }

        public static Single? Of(string act, int count) => act switch
        {
            "roll" => Roll, "drag" => Drag, "gather" => Gathers[(count & 0x7fffffff) % Gathers.Length], "kneel" => Kneel, "revive" => Kneel, "cook" => Kneel, _ => null,
        };
        public static bool IsFall(string act) => act == "down" || act == "thrown" || IsDead(act);
        /// <summary>There may be a number behind it, for one of several deaths.</summary>
        public static bool IsDead(string act) => act.StartsWith("dead", System.StringComparison.Ordinal);
        /// <summary>The same in another time.</summary>
        public Single In(float seconds) => new Single(Clip, From, To, seconds, Ease, Hold, Tail, Free) { OnBack = OnBack, Half = Half };

        public static readonly Single Roll = new Single("roll", 0.48f, 1.53f, 0.56f, 0.1f, tail: true, free: true);
        /// <summary>From lying on the belly, and from lying on the back.</summary>
        public static readonly Single GetUp = new Single("kneel", 1.66f, 0, 1.25f, 0.45f, tail: true) { Half = 0.55f }, SitUp = new Single("getup_back", 0.1f, 3.1f, 1.7f, 0.42f, tail: true) { Half = 0.55f };
        private static readonly Single Kneel = new Single("kneel", 0, 1.66f, 0.8f, 0.3f, hold: true);
        private static readonly Single Drag = new Single("fall", 0.1f, 1.9f, 0.6f, 0.12f, hold: true, free: true), DragOnBack = new Single("fall_back", 0.3f, 1.5f, 0.6f, 0.12f, hold: true, free: true) { OnBack = true };
        private static readonly Single[] Gathers = { new Single("gather", 0.4f, 7, 4.4f, 0.3f, tail: true), new Single("gather_squat", 0, 4, 2.9f, 0.3f, tail: true), new Single("gather_pull", 0, 3.5f, 2.8f, 0.3f, tail: true), new Single("pick_up", 0, 3.1f, 2.3f, 0.3f, tail: true) };

        private static Single Fall(string clip, float from, float to, float seconds, bool back, float half = 0.44f) => new Single(clip, from, to, seconds, 0.13f, hold: true, free: true) { OnBack = back, Half = half };
        /// <summary>By the side of the blow: from ahead, from behind, and from either side.</summary>
        private static readonly Single[] Ahead = { Fall("fall_back", 0.02f, 1.55f, 1.15f, true), Fall("fall_open", 0.35f, 2.1f, 1.35f, true, 0.5f), Fall("fall_belly", 0.25f, 2.4f, 1.75f, false) };
        private static readonly Single[] Behind = { Fall("fall_shot", 0.55f, 2, 1.15f, false), Fall("fall", 0.1f, 3.23f, 1.7f, false, 0.42f) };
        private static readonly Single[] Aside = { Fall("fall_turn", 0.6f, 2.9f, 1.6f, true, 0.5f), Fall("fall_belly", 0.45f, 2.4f, 1.6f, false) };
        private static readonly Single Thrown = Fall("fall_thrown", 0.1f, 2, 1.25f, true, 0.42f);

        /// <param name="from">The side that the blow came from, in the space of the character.</param>
        public static Single FallFrom(Vector3 from, float strength, int count)
        {
            float way = Math.Abs((float)Math.Atan2(from.X, from.Z)); int n = count & 0x7fffffff;
            if (way < 0.9f) return strength > 0.85f ? Thrown : Ahead[n % Ahead.Length];
            return way > 2.2f ? Behind[n % Behind.Length] : Aside[n % Aside.Length];
        }
        /// <summary>Four for a shade from every side, so that two with different numbers never die alike.</summary>
        private static readonly Single[] ShadeAhead = { Ahead[0], Ahead[1], Ahead[2], Thrown }, ShadeHard = { Thrown, Ahead[1], Ahead[0], Ahead[2] }, ShadeBehind = { Behind[0], Behind[1], Aside[0], Ahead[2] }, ShadeAside = { Aside[0], Aside[1], Ahead[1], Behind[1] };
        /// <param name="number">Which of its deaths, from 1.</param>
        public static Single DeathOfShade(Vector3 from, float strength, int number)
        {
            float way = Math.Abs((float)Math.Atan2(from.X, from.Z)); Single[] all = way > 2.2f ? ShadeBehind : way >= 0.9f ? ShadeAside : strength > 0.85f ? ShadeHard : ShadeAhead; return all[(number - 1 & 0x7fffffff) % all.Length];
        }
        /// <summary>Knocked off its feet, and up again before anybody would believe it.</summary>
        private static readonly Dictionary<Single, Single> Quick = new Dictionary<Single, Single>();
        public static Single Quickly(Single s, float seconds) { lock (Quick) return Quick.TryGetValue(s, out Single? q) ? q : Quick[s] = s.In(seconds); }
        public static Single DragFrom(bool onBack) => onBack ? DragOnBack : Drag;
    }

    /// <summary>
    /// What a hard blow does to somebody who keeps their feet: thrown back from the hips, the head late behind the
    /// chest, an arm flung out, and a foot that has to catch it all. It lies over whatever else the body does.
    /// </summary>
    internal struct Reel
    {
        public const float Length = 0.85f;
        /// <summary>Seconds since the blow, or less than nothing.</summary>
        public float Time; public float Strength; public Vector3 Away; public float Side;

        /// <summary>How far the body is thrown at a moment, from 0 to 1. It is there within two frames, hangs, comes back, and swings a little past.</summary>
        public static float Curve(float t)
        {
            if (t <= 0 || t >= Length) return 0; if (t < 0.075f) return Turn.Smooth(0, 0.075f, t); if (t < 0.17f) return Turn.Mix(1, 0.93f, (t - 0.075f) / 0.095f);
            return t < 0.56f ? Turn.Mix(0.93f, -0.10f, Turn.Smooth(0.17f, 0.56f, t)) : Turn.Mix(-0.10f, 0, Turn.Smooth(0.56f, Length, t));
        }
    }
}

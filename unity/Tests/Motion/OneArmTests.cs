using System;
using System.Collections.Generic;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>A body whose left arm ends in a launcher: what it does with it, and what it does without a second hand.</summary>
    [Parallelizable(ParallelScope.All)]
    public class OneArmTests
    {
        private static Vector3 P(Stage s, string joint) => s.Figure.Bones.P[s.Figure.Bones.Rig.Of(joint)];
        /// <summary>The points of the claws: 0.2 m before the muzzle, and before that of the borrowed launcher 0.13 m.</summary>
        private static Vector3 Claws(Humanoid h) => h.Muzzle + Along(h) * (h.BringsLauncher ? 0.2f : 0.13f);
        private static Vector3 Along(Humanoid h) => Vector3.Transform(Vector3.UnitY, h.HookArm.Turn);
        private static Vector3 Trunk(Stage s, Vector3 axis) { Skeleton k = s.Figure.Bones.Rig; int j = k.Of("Spine"); return Vector3.Transform(axis, s.Figure.Bones.R[j] * Quaternion.Conjugate(k.Joints[j].Rotation)); }

        /// <summary>Everything in one go, and one thing in the middle of the other.</summary>
        [TestCase("rapier")] [TestCase("sword")] [TestCase("axe")] [TestCase("knife")] [TestCase(null)]
        public void NothingPops(string weapon)
        {
            const float Dt = 1 / 120f; var w = new Watch(); var s = new Stage("veteran", weapon);
            s.Run("on lantern, wait 1, go 1.7@0 1, go 3.4@0 0.7, on alert, light1, light2, heavy, wait 0.2, block 0.4, light1, act hook 0.5, on hook, wait 0.2, on taut, wait 0.4, off hook, off taut, wait 0.4, light1 0.2, wait 1.6, "
                + "act hook 0.4, on hook, act haul 0.5 14, off hook, dodge@0, wait 0.3, act hook 0.35, on hook, act haul 0.4 14, off hook, heavy 0.5, stagger, wait 0.4, go 3.4@0 0.3, go 5.7@0 0.5, on press 0.6, go 5.7@0 0.4, on press, go 5.7@0 0.5, light1, off press, go 3.4@90 0.5, "
                + "face 0, strafe 1.7@90 0.6, strafe 1.7@-90 0.6, block 0.4, wait 0.5, off alert, wait 8, act gather 1.4, wait 0.6, act revive 2, wait 1.5, down 1.4, wait 2, on crouch, go 1.3@0 1, off crouch, wait 1, dodge@180, wait 1, dead 2", Dt, q => w.Smooth(q, Dt, "Hips", "Spine", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg"));
            TestContext.WriteLine($"{w.Jump:0.00} heights per second: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(16f), w.JumpAt);
        }

        /// <summary>The drum is a thing of iron that everybody sees. It turns with the arm and never over it at once.</summary>
        [Test]
        public void TheLauncherNeverTurnsOverAtOnce()
        {
            const float Dt = 1 / 120f; Quaternion last = default; float most = 0; string at = "";
            new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, on hook, wait 0.4, off hook, wait 1.5, light1, light2, heavy, block 0.5, riposte, go 5.7@0 1, on press, go 3.4@0 0.8, off press, off alert, wait 7, go 1.7@0 2, act revive 2, wait 1", Dt, s =>
            {
                Quaternion q = ((Humanoid)s.Figure).HookArm.Turn; if (s.Time > 0.2f) { float a = Turn.Angle(q * Quaternion.Conjugate(last)).Length() / Dt; if (a > most) { most = a; at = $"{s.Now.Act} {s.Now.ActTime:0.00} at {s.Time:0.00}"; } } last = q;
            });
            TestContext.WriteLine($"{most:0.0} radians per second, {at}"); Assert.That(most, Is.LessThan(45), at); // An arm that is thrown back in a tenth of a second reaches 41.
        }

        /// <summary>
        /// On top when the arm points ahead, outside when it hangs, in the launcher and in the bone below it alike. The fist
        /// goes round with the crank that is seen.
        /// </summary>
        [Test]
        public void TheDrumLiesOnTopOrOutside()
        {
            float worst = 0, off = 0, turn = 0; string at = ""; int guard = 0, shot = 0, taut = 0, haul = 0, wound = 0; Vector3 last = default;
            new Stage("veteran", "rapier").Run("on lantern, wait 1, on alert, wait 1.5, block 1, act hook 0.5, on hook, on taut, wait 0.6, off taut, off hook, wait 2, act hook 0.5, on hook, act haul 0.8 15, off hook, wait 1", 1 / 120f, s =>
            {
                var h = (Humanoid)s.Figure; Skeleton k = h.Bones.Rig; int f = k.Of("LeftForeArm"); string act = s.Now.Act; float t = s.Now.ActTime; Vector3 along = Along(h), drum = Vector3.Transform(Vector3.UnitZ, h.HookArm.Turn);
                if (act == "haul" && t > 0.15f) turn = Math.Max(turn, MathF.Abs(Round(Vector3.Transform(last, Turn.Arc(_before, along)), drum, along)) * 120); last = drum; _before = along;
                if (h.Winds > 0.97f) { wound++; Vector3 hand = h.Bones.At(k.Of("RightHand"), new Vector3(0, 0.047f, 0.016f) * h.Stature), crank = h.CrankAt; off = Math.Max(off, (hand - crank).Length()); }
                bool steady = act == "hook" ? t is > 0.24f and < 0.3f : act == "haul" ? t > 0.15f : act == "block" ? t > 0.5f : s.Now.HookTaut ? t > 0.3f : s.Time is > 0.6f and < 1 or > 2 and < 2.5f; if (!steady) return;
                if (act == "hook") shot++; else if (act == "haul") haul++; else if (s.Now.HookTaut) taut++; else guard++;
                Vector3 want = new Vector3(-0.6f, 0.8f, 0); want = Vector3.Normalize(want - along * Vector3.Dot(want, along)); Vector3 bone = Vector3.Transform(Vector3.UnitZ, h.Bones.R[f] * Quaternion.Conjugate(k.Joints[f].Rotation)); bone = Vector3.Normalize(bone - along * Vector3.Dot(bone, along));
                foreach (Vector3 seen in new[] { drum, bone }) { float a = MathF.Abs(Round(seen, want, along)) * 180 / MathF.PI; if (a > worst) { worst = a; at = $"{act} {t:0.00} at {s.Time:0.00}"; } }
            });
            TestContext.WriteLine($"at most {worst:0.0} degrees off, {at}; turns at {turn:0.0} radians per second in the haul; the fist {off:0.000} m from the middle of the crank");
            Assert.That(Math.Min(Math.Min(guard, shot), Math.Min(taut, Math.Min(haul, wound))), Is.GreaterThan(5)); Assert.That(worst, Is.LessThan(10), at); Assert.That(turn, Is.LessThan(8)); Assert.That(off, Is.LessThan(0.09f));
        }
        private Vector3 _before;
        private static float Round(Vector3 a, Vector3 b, Vector3 about) => MathF.Atan2(Vector3.Dot(Vector3.Cross(a, b), about), Vector3.Dot(a, b));

        /// <summary>He is pulled, and does not run: both feet hang behind him and clear of the ground, whatever the frame rate.</summary>
        [TestCase(30)] [TestCase(60)] [TestCase(144)]
        public void HisLegsTrailBehindTheHook(int fps)
        {
            float low = 9, ahead = -9, swing = 0, down = 0; Vector3 left = default;
            new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, on hook, act haul 0.8 15, off hook, wait 1", 1f / fps, s =>
            {
                var h = (Humanoid)s.Figure; if (s.Now.Act != "haul" || s.Now.ActTime < 0.17f) { down = Math.Min(h.Feet.Left.Contact, h.Feet.Right.Contact); return; }
                foreach (string side in new[] { "Left", "Right" }) ahead = Math.Max(ahead, P(s, side + "Foot").Z - P(s, "Hips").Z); low = Math.Min(low, Math.Min(h.Feet.Sole(h.Feet.Left), h.Feet.Sole(h.Feet.Right)));
                Vector3 foot = P(s, "LeftFoot") - P(s, "Hips"); if (left != default) swing = Math.Max(swing, (foot - left).Length() * fps); left = foot;
            });
            TestContext.WriteLine($"{fps}: soles at least {low:0.00} m up, ankles at least {-ahead:0.00} m behind the hips, a foot moves at {swing:0.0} m/s at most"); Assert.That(low, Is.GreaterThan(0.1f)); Assert.That(ahead, Is.LessThan(-0.15f)); Assert.That(down, Is.GreaterThan(0.9f), "he stands again");
        }

        private static IEnumerable<string> Tasks { get { foreach (string s in Works.Names) yield return s; foreach (string s in Pastimes.Names) if (s != Pastime.Beg) yield return s; /* Only beggars of the town sit on the ground with a bowl. */ yield return "gather"; yield return "revive"; yield return "kneel"; yield return "cook"; } }

        /// <summary>No work of any kind puts the launcher where a hand would have to close.</summary>
        [TestCaseSource(nameof(Tasks))]
        public void OneHandDoesTheWork(string act)
        {
            float most = 0, right = 0; Vector3 first = default; bool has = false; string at = "";
            new Stage("veteran").Run($"on lantern, wait 1, act {act} 3", 1 / 60f, s =>
            {
                if (s.Now.Act != act || s.Now.ActTime < 0.9f) return; var h = (Humanoid)s.Figure; Assert.That(h.IsInBothHands, Is.False); Assert.That(h.HookArm.Shown);
                // The iron hangs or lies on a knee: it is never lifted before the breast, and never goes into the ground.
                Vector3 end = Claws(h); Assert.That(end.Y, Is.GreaterThan(0.02f), $"in the ground at {s.Now.ActTime:0.00}"); float up = (end.Y - P(s, "LeftArm").Y) / h.Stature; if (up > most) { most = up; at = $"{s.Now.ActTime:0.00}"; }
                Vector3 hand = P(s, "RightHand"); if (!has) { first = hand; has = true; } right = Math.Max(right, (hand - first).Length());
            });
            Assert.That(most, Is.LessThan(0.02f), at); if (act == "revive" || act == "cook") Assert.That(right, Is.GreaterThan(0.05f), "his hand is at work");
        }

        [Test]
        public void ThingsAreCarriedInTheRightHand([Values(TownProp.Basket, TownProp.Buckets, TownProp.Crate, TownProp.Barrel, TownProp.Bread, TownProp.Mug, TownProp.Book, TownProp.Flowers, TownProp.WatchLight)] string prop)
        {
            new Stage("veteran").Run($"prop {prop}, wait 1, go 1.7@0 1.5, wait 0.5", 1 / 60f, s =>
            {
                if (s.Time < 0.8f) return; var h = (Humanoid)s.Figure; Vector3 left = P(s, "LeftHand"), right = P(s, "RightHand"); int held = 0;
                foreach (Held t in new[] { h.Prop, h.Other }) if (t.Shown) { held++; Assert.That((t.Place - left).Length(), Is.GreaterThan((t.Place - right).Length()), $"{prop} at {s.Time:0.00}"); }
                if (prop != TownProp.WatchLight) Assert.That(held, Is.EqualTo(1), prop); else Assert.That(h.Lantern.Shown);
            });
        }

        /// <summary>The lamp is at the belt whatever he does, and burns outside of his legs and off the ground.</summary>
        [Test]
        public void TheLampHangsAtTheBelt()
        {
            float worst = 0, deep = 0; string at = "", where = "";
            new Stage("veteran", "rapier").Run("on lantern, wait 1, go 1.7@0 2, go 3.4@0 1.5, go 5.7@0 1.5, on alert, wait 0.6, light1, light2, heavy, block 0.6, act hook 0.5, on hook, act haul 0.5 14, off hook, wait 1.6, face 0, strafe 1.7@90 1, dodge@0, wait 0.6, off alert, act gather 3, wait 1, act revive 2, wait 1", 1 / 60f, s =>
            {
                if (s.Time < 0.5f) return; var h = (Humanoid)s.Figure; Assert.That(h.Lantern.Shown); float off = (h.Lantern.Place - P(s, "Hips")).Length() / h.Stature; if (off > worst) { worst = off; at = $"{s.Now.Act} {s.Now.ActTime:0.00}"; }
                if (s.Now.Act == "dodge" || s.Now.Act == "gather" || s.Now.Act == "revive") return; Vector3 flame = h.Lantern.Place - Vector3.Transform(Vector3.UnitY, h.Lantern.Turn) * 0.3f; Assert.That(flame.Y, Is.GreaterThan(0.1f), $"{s.Now.Act} {s.Now.ActTime:0.00}");
                for (int i = Body.LeftThigh; i <= Body.RightShin; i++) { float d = h.Solids.Parts[i].Depth(flame, flame, 0, out _); if (d > deep) { deep = d; where = $"part {i} {s.Now.Act} {s.Now.ActTime:0.00} at {s.Time:0.00}"; } }
            });
            TestContext.WriteLine($"{worst:0.00} from the hips in {at}, {deep:0.000} m deep: {where}"); Assert.That(worst, Is.LessThan(0.16f), at); Assert.That(deep, Is.LessThan(0.03f), where);
        }

        // --- The hook ------------------------------------------------------------------------------------------------

        [Test]
        public void TheShotKicksAndTheChainIsHeld()
        {
            float before = 0, kicked = 0, straight = 0, back = 0, slack = 0;
            new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, on hook, wait 0.3, on taut, wait 0.6, off taut, off hook, wait 0.2", 1 / 120f, s =>
            {
                var h = (Humanoid)s.Figure; Vector3 along = Along(h); float reach = ((h.HookArm.Place + along * 0.3f).Z - P(s, "Hips").Z) / h.Stature, lean = MathF.Atan2(Trunk(s, Vector3.UnitY).Z, Trunk(s, Vector3.UnitY).Y);
                if (s.Now.Act == "hook") { if (s.Now.ActTime < 0.301f) { before = reach; if (s.Now.ActTime > 0.28f) Assert.That(along.Z, Is.GreaterThan(0.95f), "he aims"); } else if (s.Now.ActTime < 0.4f) kicked = Math.Max(kicked, before - reach); }
                if (s.Now.HookOut && !s.Now.HookTaut && s.Now.Act == "move" && s.Now.ActTime > 0.15f) slack = lean;
                if (s.Now.HookTaut && s.Now.ActTime > 0.65f) { straight = along.Z; back = lean; }
            });
            Assert.That(kicked, Is.GreaterThan(0.05f), "the launcher kicks"); Assert.That(straight, Is.GreaterThan(0.85f), "the arm follows the chain"); Assert.That(back, Is.LessThan(slack - 0.1f), "he leans against it");
        }

        [Test]
        public void HeWindsTheChainInUntilSomethingElseMatters()
        {
            float turns = 0; int seen = 0; float far = 0; var s = new Stage("veteran", "rapier");
            void Look(Stage q)
            {
                var h = (Humanoid)q.Figure; if (h.Winds < 0.95f) return; seen++; Vector3 hand = h.Bones.At(h.Bones.Rig.Of("RightHand"), new Vector3(0, 0.047f, 0.016f) * h.Stature), crank = h.CrankAt; far = Math.Max(far, (hand - crank).Length());
                Assert.That(Vector3.Transform(Vector3.UnitY, h.Weapon.Turn).Z, Is.GreaterThan(0.6f), "the point still looks ahead"); turns += 1 / 120f;
            }
            s.Run("on alert, wait 1, act hook 0.5, on hook, wait 0.4, off hook, wait 2.2", 1 / 120f, Look); Assert.That(seen, Is.GreaterThan(60)); Assert.That(turns, Is.InRange(0.5f, 1.3f)); Assert.That(far, Is.LessThan(0.16f), "the fist is on the crank"); Assert.That(((Humanoid)s.Figure).Winds, Is.LessThan(0.05f), "and it ends");
            s.Run("act hook 0.5, on hook, wait 0.4, off hook, wait 0.6", 1 / 120f); Assert.That(((Humanoid)s.Figure).Winds, Is.GreaterThan(0.9f)); s.Run("light1 0.2", 1 / 120f); Assert.That(((Humanoid)s.Figure).Winds, Is.LessThan(0.1f), "a thrust does not wait for it");
        }

        [Test]
        public void HeFliesBehindTheHook()
        {
            float lean = 0, low = 1, lands = 0; new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, on hook, act haul 0.7 14, off hook, wait 1", 1 / 120f, s =>
            {
                var h = (Humanoid)s.Figure; if (s.Now.Act == "haul" && s.Now.ActTime > 0.3f) { lean = Math.Max(lean, MathF.Atan2(Trunk(s, Vector3.UnitY).Z, Trunk(s, Vector3.UnitY).Y)); Assert.That(Along(h).Z, Is.GreaterThan(0.85f)); Assert.That(h.Feet.Left.Planted || h.Feet.Right.Planted, Is.False, "nobody can plant a foot at that speed"); }
                if (s.Now.Act == "move" && s.Time > 2.2f) { low = Math.Min(low, P(s, "Hips").Y / h.Bones.Rig.HipHeight); lands = h.Feet.Left.Contact * h.Feet.Right.Contact; }
            });
            Assert.That(lean, Is.GreaterThan(0.5f)); Assert.That(low, Is.LessThan(0.92f), "he catches himself"); Assert.That(lands, Is.GreaterThan(0.95f));
        }

        // --- His walk, and other bodies ------------------------------------------------------------------------------

        [Test]
        public void HeLimpsALittle()
        {
            (float Short, float Lean) Walk(string kind)
            {
                float left = 0, right = 0, over = 0, other = 0; new Stage(kind).Run("wait 0.5, go 1.7@0 6", 1 / 120f, s =>
                {
                    if (s.Time < 2) return; var h = (Humanoid)s.Figure; bool l = h.Feet.Left.Planted, r = h.Feet.Right.Planted; float side = Trunk(s, Vector3.UnitY).X; if (l && !r) { left++; over = Math.Min(over, side); } if (r && !l) { right++; other = Math.Max(other, side); }
                });
                return (left / right, -over);
            }
            (float Short, float Lean) his = Walk("veteran"), theirs = Walk("hunter"); TestContext.WriteLine($"alone on the left leg {his.Short:0.00} of the time on the right one, others {theirs.Short:0.00}; leans {his.Lean:0.000}, others {theirs.Lean:0.000}");
            Assert.That(his.Short, Is.InRange(0.6f, theirs.Short - 0.08f)); Assert.That(his.Lean, Is.InRange(theirs.Lean + 0.03f, theirs.Lean + 0.16f), "slight");
        }

        [TestCase("go 1.7@0 3")] [TestCase("go 3.4@0 3")] [TestCase("go 5.7@0 3")] [TestCase("on press, go 3.4@0 3")] [TestCase("on press, go 5.7@0 3")] [TestCase("light1, light2, wait 0.4, light1, wait 1")] [TestCase("block 0.3, riposte, wait 1")] [TestCase("act hook 0.5, on hook, wait 0.2, on taut, wait 0.5, off hook, off taut, wait 2")]
        public void FeetThatCarryWeightStandStill(string script)
        {
            foreach (float fps in new[] { 30f, 60f, 144f }) { var w = new Watch(); new Stage("veteran", "rapier").Run("on alert, wait 1, " + script, 1 / fps, w.Feet); Assert.That(w.Slide, Is.LessThan(0.046f), $"{fps}: slides, {w.SlideAt}"); Assert.That(w.Float, Is.LessThan(0.042f), $"{fps}: floats, {w.FloatAt}"); }
        }

        [TestCase("go 5.7@0 1.2")] [TestCase("go 3.4@0 1.2")]
        public void ThroughACrowdTheIronGoesFirst(string way)
        {
            float free = 0, pressed = 0, lower = 0, high = 0; new Stage("veteran", "rapier").Run($"on alert, wait 0.5, {way}, on press, {way}", 1 / 60f, s =>
            {
                var h = (Humanoid)s.Figure; float ahead = (P(s, "LeftArm").Z - P(s, "RightArm").Z) / h.Stature, hips = P(s, "Hips").Y; float c = MathF.Cos(s.Now.Yaw); Assert.That(c, Is.GreaterThan(0.99f));
                if (s.Now.Press == 0) { free = ahead; high = Math.Max(high, hips); } else if (s.Now.Press > 0 && ahead > pressed) { pressed = ahead; lower = high - hips; }
            });
            Assert.That(pressed, Is.GreaterThan(0.12f), "the left shoulder leads"); Assert.That(pressed, Is.GreaterThan(free + 0.08f));
        }

        [Test]
        public void MovesWithoutGarbage()
        {
            var s = new Stage("veteran", "rapier"); s.Run("on alert, on lantern, wait 1, light1, block 0.3, act hook 0.5, on hook, wait 0.3, off hook, wait 0.8, act haul 0.3 14, wait 1", 1 / 60f); ActorFrame f = s.Now; long before = 0;
            for (int i = 0; i < 1800; i++) { if (i == 900) before = GC.GetAllocatedBytesForCurrentThread(); // What is made once does not count.
                f.Act = i % 300 < 30 ? "light1" : i % 300 < 60 ? "hook" : i % 300 < 90 ? "haul" : "move"; f.ActTime = i % 30 / 60f; f.HookOut = i % 300 is > 45 and < 150; f.HookTaut = i % 300 is > 60 and < 130; f.Press = i % 100 / 100f; f.Velocity = new Vector3(0, 0, i % 300 > 200 ? 1.7f : 0); f.Place += f.Velocity / 60; s.Figure.Update(f, 1 / 60f, null); }
            Assert.That((GC.GetAllocatedBytesForCurrentThread() - before) / 900, Is.LessThan(8));
        }
    }
}

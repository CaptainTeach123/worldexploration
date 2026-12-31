using System;
using System.Collections.Generic;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>What a fencing master would look at: which foot, which knee, how straight an arm, and what moves first.</summary>
    [Parallelizable(ParallelScope.All)]
    public class FencingTests
    {
        /// <summary>One moment of a fencer. Lengths in shares of his height, angles in degrees, ahead along his own way.</summary>
        private struct Seen { public float T, Elbow, Front, Back, Knee, Hips, FootOut, BackMoved, Point, Hand, Lean, Turned, Apart; public bool FrontDown, BackDown; public Vector3 Aim; }

        private static float Bend(Vector3 a, Vector3 b, Vector3 c) => 180 - MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(a - b), Vector3.Normalize(c - b)), -1, 1)) * 57.29578f;

        private static List<Seen> Watch(string script, string act, string kind = "veteran", float fps = 240, int seed = 1)
        {
            var all = new List<Seen>(); float back0 = float.NaN, front0 = 0;
            new Stage(kind, "rapier", seed).Run(script, 1 / fps, s =>
            {
                if (s.Now.Act != act) return; var h = (Humanoid)s.Figure; Skeleton k = h.Bones.Rig; Vector3 P(string j) => h.Bones.P[k.Of(j)]; float tall = h.Stature, z = s.Now.Place.Z; int chest = k.Of("Spine");
                Quaternion by = h.Bones.R[chest] * Quaternion.Conjugate(k.Joints[chest].Rotation); Vector3 up = Vector3.Transform(Vector3.UnitY, by), face = Vector3.Transform(Vector3.UnitZ, by), aim = Vector3.Transform(Vector3.UnitY, h.Weapon.Turn);
                if (float.IsNaN(back0)) { back0 = P("LeftToeBase").Z + z; front0 = P("RightToeBase").Z + z; }
                all.Add(new Seen { T = s.Now.ActTime, Elbow = Bend(P("RightArm"), P("RightForeArm"), P("RightHand")), Front = Bend(P("RightUpLeg"), P("RightLeg"), P("RightFoot")), Back = Bend(P("LeftUpLeg"), P("LeftLeg"), P("LeftFoot")), Knee = (P("RightLeg").Z - P("RightFoot").Z) / tall, Hips = P("Hips").Y / k.HipHeight,
                    FootOut = (P("RightToeBase").Z + z - front0) / tall, BackMoved = MathF.Abs(P("LeftToeBase").Z + z - back0) / tall, Point = (h.Weapon.Place.Y + aim.Y) / tall, Hand = (h.Weapon.Place.Z - P("RightArm").Z) / tall, Lean = MathF.Atan2(up.Z, up.Y), Turned = MathF.Atan2(face.X, face.Z), Apart = (P("RightFoot").Z - P("LeftFoot").Z) / tall,
                    FrontDown = h.Feet.Right.Planted && h.Feet.Right.Step >= 1, BackDown = h.Feet.Left.Planted && h.Feet.Left.Step >= 1, Aim = aim });
            });
            return all;
        }
        private static Seen First(List<Seen> all, Predicate<Seen> p, string what) { int i = all.FindIndex(p); Assert.That(i, Is.GreaterThanOrEqualTo(0), what); return all[i]; }

        [Test]
        public void OnGuardHeStandsSideOnWithTheWeightOnBothLegs()
        {
            List<Seen> all = Watch("on alert, wait 2", "move"); foreach (Seen s in all) if (s.T > 1.6f)
            {
                Assert.That(s.Turned, Is.InRange(-1.0f, -0.5f), "side on"); Assert.That(MathF.Abs(s.Lean), Is.LessThan(0.12f), "upright"); Assert.That(s.Front, Is.InRange(25, 90)); Assert.That(s.Back, Is.InRange(25, 90)); Assert.That(s.Hips, Is.InRange(0.85f, 0.97f));
                Assert.That(s.Aim.Z, Is.GreaterThan(0.95f), "the point looks at whoever comes"); Assert.That(s.Hand, Is.GreaterThan(0.17f), "the blade arm ahead"); Assert.That(s.Apart, Is.InRange(0.18f, 0.32f));
            }
        }

        /// <summary>Hand before foot is the first thing that anybody is taught.</summary>
        [TestCase("light1", "")] [TestCase("light2", "light1, ")] [TestCase("riposte", "block 0.4, ")] [TestCase("heavy", "")]
        public void TheArmIsStraightBeforeTheFootLands(string act, string before)
        {
            foreach (string kind in new[] { "veteran", "soldier", "professor" })
            {
                List<Seen> all = Watch($"on alert, wait 1, {before}{act}", act, kind); Attack a = Arsenal.AttackOf("rapier", act);
                Seen straight = First(all, s => s.Elbow < 15, "the arm is never straight"), out1 = act == "heavy" ? First(all, s => s.BackMoved > 0.10f, "the back foot never sets out") : First(all, s => s.FootOut > 0.10f, "the front foot never goes out");
                Assert.That(straight.T, Is.LessThan(a.Windup + a.Active * 0.75), $"{kind}: straight at {straight.T:0.000}"); if (act != "heavy" && act != "light2") Assert.That(straight.T, Is.LessThan(First(all, s => s.T > out1.T && s.FrontDown, "it never lands").T), kind);
                // The arm is not drawn back for a thrust. What it gives before a fleche is less than a hand's breadth.
                float hand = all[0].Hand; foreach (Seen s in all) if (s.T < straight.T) Assert.That(s.Hand, Is.GreaterThan(hand - (act == "light2" ? 0.12f : 0.06f)), $"{kind} at {s.T:0.000}");
                foreach (Seen s in all) if (s.T > a.Windup && s.T < a.Windup + a.Active) { Assert.That(s.Aim.Z, Is.GreaterThan(0.9f), $"{kind}: out of the line at {s.T:0.000}"); }
            }
        }

        [Test]
        public void ALungeStandsAsItShould()
        {
            foreach (string kind in new[] { "veteran", "soldier", "professor" })
            {
                List<Seen> all = Watch("on alert, wait 1, light1", "light1", kind); Attack a = Arsenal.AttackOf("rapier", "light1");
                foreach (Seen s in all) if (s.T < a.Windup + a.Active * 0.6) Assert.That(s.BackMoved, Is.LessThan(0.03f), $"{kind}: the back foot stays, {s.T:0.000}");
                float straightest = 180, deepest = 1, apart = 0; foreach (Seen s in all) if (s.T > a.Windup && s.T < a.Windup + a.Active + 0.06) { straightest = Math.Min(straightest, s.Back); deepest = Math.Min(deepest, s.Hips); apart = Math.Max(apart, s.Apart); }
                Assert.That(straightest, Is.LessThan(12), $"{kind}: the back leg is straight"); Assert.That(deepest, Is.InRange(0.62f, 0.85f), $"{kind}: neither standing nor sitting"); Assert.That(apart, Is.InRange(0.5f, 0.85f), kind);
                // Once the weight has come over it, the front knee stands above the foot and not beyond the toes.
                foreach (Seen s in all) if (s.T > a.Windup + a.Active + 0.09 && s.FrontDown) Assert.That(s.Knee, Is.InRange(-0.09f, 0.10f), $"{kind} at {s.T:0.000}");
                Assert.That(all[^1].BackDown, $"{kind}: he recovers ahead, with the back foot under him again");
            }
        }

        [Test]
        public void AFlecheOvertakesItself()
        {
            List<Seen> all = Watch("on alert, wait 1, heavy", "heavy"); Attack a = Arsenal.AttackOf("rapier", "heavy"); float lean = 0, passes = 1; foreach (Seen s in all) if (s.T > a.Windup && s.T < a.Windup + a.Active) { lean = Math.Max(lean, s.Lean); passes = Math.Min(passes, s.Apart); }
            Assert.That(lean, Is.GreaterThan(0.5f), "the body falls after the point"); Assert.That(passes, Is.LessThan(-0.1f), "the back leg goes past the other");
        }

        /// <summary>Small steps: whichever way he goes, one foot never passes the other, and both keep the ground.</summary>
        [TestCase(0)] [TestCase(180)] [TestCase(90)] [TestCase(-90)] [TestCase(45)] [TestCase(-135)]
        public void FeetNeverCrossOnGuard(int way)
        {
            foreach (string guard in new[] { "", "block" }) foreach (float fps in new[] { 30f, 60f, 144f })
            {
                float closest = 1; var w = new Watch(); int steps = 0; bool was = true;
                new Stage("veteran", "rapier").Run($"on alert, face 0, wait 1, strafe {(guard == "" ? 1.7f : 1.5f).ToString(System.Globalization.CultureInfo.InvariantCulture)}@{way} {(guard == "" ? "2" : "0.4, block 1.6")}, wait 0.6", 1 / fps, s =>
                {
                    w.Feet(s); if (s.Time < 1.1f) return; var h = (Humanoid)s.Figure; Skeleton k = h.Bones.Rig; closest = Math.Min(closest, (h.Bones.P[k.Of("RightFoot")].Z - h.Bones.P[k.Of("LeftFoot")].Z) / h.Stature); bool down = h.Feet.Right.Step >= 1; if (down && !was) steps++; was = down;
                });
                Assert.That(closest, Is.GreaterThan(0.03f), $"{guard} {way} at {fps}"); Assert.That(steps, Is.InRange(3, 9), $"{guard} {way} at {fps}: steps of the front foot"); Assert.That(w.Slide, Is.LessThan(0.046f), w.SlideAt); Assert.That(w.Float, Is.LessThan(0.042f), w.FloatAt);
            }
        }

        /// <summary>The point goes round and the hand hardly moves. Two parries in a row are not the same.</summary>
        [Test]
        public void AParryIsATurnOfTheWrist()
        {
            var sides = new HashSet<int>();
            for (int seed = 0; seed < 2; seed++)
            {
                Vector3 hand0 = default, tip0 = default; float hand = 0, tip = 0, side = 0; bool has = false;
                new Stage("veteran", "rapier", seed).Run("on alert, wait 1, block 0.3", 1 / 240f, s =>
                {
                    var h = (Humanoid)s.Figure; Vector3 at = h.Weapon.Place, aim = Vector3.Transform(Vector3.UnitY, h.Weapon.Turn); if (s.Now.Act != "block") { hand0 = at; tip0 = at + aim; return; } has = true;
                    if (s.Now.ActTime > Fencing.ParryTime * 0.6) return; hand = Math.Max(hand, (at - hand0).Length()); tip = Math.Max(tip, (at + aim - tip0).Length()); if (MathF.Abs(aim.X) > MathF.Abs(side)) side = aim.X;
                });
                Assert.That(has); Assert.That(tip, Is.GreaterThan(0.6f), "the point"); Assert.That(tip, Is.GreaterThan(hand * 3), $"hand {hand:0.00}, point {tip:0.00}"); sides.Add(Math.Sign(side));
            }
            Assert.That(sides.Count, Is.EqualTo(2), "to the one side and to the other");
        }

        [Test]
        public void ARiposteLeavesFromWhereItParried()
        {
            for (int seed = 0; seed < 2; seed++)
            {
                Vector3 last = default; float jump = 0; new Stage("veteran", "rapier", seed).Run("on alert, wait 1, block 0.3, riposte", 1 / 240f, s => { Vector3 tip = ((Humanoid)s.Figure).Weapon.Place + Vector3.Transform(Vector3.UnitY, ((Humanoid)s.Figure).Weapon.Turn); if (s.Now.Act == "riposte" && s.Now.ActTime < 0.02f) jump = Math.Max(jump, (tip - last).Length()); last = tip; });
                Assert.That(jump, Is.LessThan(0.12f), "in one 240th of a second");
            }
        }
    }
}

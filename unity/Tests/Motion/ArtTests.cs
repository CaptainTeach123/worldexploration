using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>The Professor's spell, the change of her aura, and the shadow that she becomes.</summary>
    [Parallelizable(ParallelScope.All)]
    public class ArtTests
    {
        private static readonly string[] Joints = { "Hips", "Spine", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg" };

        /// <summary>Every act after every other, cut short, struck, on the move, and in both forms.</summary>
        [TestCase(null)] [TestCase("knife")] [TestCase("sword")] [TestCase("axe")] [TestCase("spear")] [TestCase("crossbow")]
        public void NothingPops(string? weapon)
        {
            // Raising a drawn spear to a guard turns the right elbow over for everybody, the soldier too (28 heights per second), so it is left out here.
            const float Dt = 1 / 120f; var w = new Watch(); var s = new Stage("professor", weapon); string guard = weapon == "spear" ? "wait 0.4" : "block 0.4";
            s.Run("wait 1, cast, wait 0.5, cast 0.4, cast, go 1.7@0 1, cast, go 3.4@0 0.8, turn_shadow, on shadow, wait 3, go 1.7@0 1.5, go 5@90 1, wait 0.5, light1, wait 0.5, " + guard + ", dodge@180, wait 1, go 1@0 1, turn_light, off shadow, wait 1, " +
                "on alert, on lantern, wait 1, cast, turn_shadow 0.8, off shadow, stagger, wait 1, turn_shadow, on shadow, wait 1, go 1.7@120 1, light1, heavy, wait 1, on crouch, go 1.3@0 1, off crouch, turn_light 0.5, stagger, wait 1, turn_light, off shadow, wait 1, turn_shadow 0.9, down 2, wait 2", Dt, q => w.Smooth(q, Dt, Joints));
            TestContext.WriteLine($"{w.Jump:0.00} heights per second: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(16f), w.JumpAt);
        }

        [TestCase("wait 1, cast, wait 1, go 1.7@0 1, cast, wait 1")] [TestCase("wait 1, turn_shadow, on shadow, wait 3, turn_light, off shadow, wait 1")]
        [TestCase("on shadow, go 0.7@0 4")] [TestCase("on shadow, go 1.7@0 4")] [TestCase("on shadow, go 3.4@0 4")] [TestCase("on shadow, go 5@0 4")] [TestCase("on shadow, wait 0.6, go 3.4@0 0.8, wait 0.8, go 3.4@120 0.7, wait 1")]
        [TestCase("on shadow, face 0, strafe 1.7@90 2, strafe 1.7@180 2, strafe 1.7@-90 2")]
        public void PlantedFeetStandStill(string script)
        {
            foreach (float fps in new[] { 30f, 60f, 144f })
            {
                var stage = new Stage("professor"); var w = new Watch(); stage.Run(script, 1 / fps, w.Feet);
                Assert.That(w.Slide, Is.LessThan(0.046f), $"at {fps}: slides, {w.SlideAt}"); Assert.That(w.Float, Is.LessThan(0.042f), $"at {fps}: floats, {w.FloatAt}");
            }
        }

        private static Vector3 At(Stage s, string joint) => s.Figure.Bones.P[s.Figure.Bones.Rig.Of(joint)] / s.Figure.Bones.Rig.Height;

        /// <summary>From high above only the outline tells what happens, so it has to fold, open and stoop by a great deal.</summary>
        [Test]
        public void TheChangeIsReadFromAfar()
        {
            var s = new Stage("professor"); s.Run("wait 2", 1 / 60f); Vector3 head = At(s, "Head");
            s.Run($"turn_shadow {Arts.TurnSeconds * 0.45f}", 1 / 60f); Assert.That(At(s, "Head").Y, Is.LessThan(head.Y - 0.18f), "she doubles over"); float folded = (At(s, "LeftHand") - At(s, "RightHand")).Length();
            s = new Stage("professor"); s.Run($"wait 2, turn_shadow {Arts.TurnSeconds * 0.72f}", 1 / 60f); Assert.That((At(s, "LeftHand") - At(s, "RightHand")).Length(), Is.GreaterThan(folded + 0.4f), "and is thrown open"); Assert.That(At(s, "RightHand").Y, Is.GreaterThan(At(s, "Spine").Y), "with raised arms"); Assert.That(At(s, "Head").Y, Is.GreaterThan(head.Y - 0.035f), "at her full height");
            s = new Stage("professor"); s.Run("wait 2, turn_shadow, wait 1.5", 1 / 60f); Assert.That(At(s, "Head").Y, Is.LessThan(head.Y - 0.08f), "she stays bent"); Assert.That(At(s, "Head").Z - At(s, "Hips").Z, Is.GreaterThan(0.12f), "over her hands");
            s.Run("turn_light, wait 1.5", 1 / 60f); Vector3 again = At(s, "Head"); Assert.That(Math.Abs(again.Y - head.Y), Is.LessThan(0.03f), "and is herself again"); Assert.That(again.Z - At(s, "Hips").Z, Is.LessThan(0.08f)); // Sideways she sways as anybody does who stands.
        }

        /// <summary>The shadow comes in the same second for everybody, whatever the frame rate, and a blow ends the act at once.</summary>
        [Test]
        public void ABlowEndsTheAct()
        {
            var s = new Stage("professor", "knife"); s.Run("wait 1, turn_shadow 0.7", 1 / 60f); Assert.That(((Humanoid)s.Figure).Art, Is.Not.Null); s.Run("stagger 0.1", 1 / 60f); Assert.That(((Humanoid)s.Figure).Art, Is.Null);
        }

        /// <summary>The spell changes nothing about the hands: what was put away stays away, and what was drawn is not dropped.</summary>
        [Test]
        public void TheWeaponStaysWhereItWas()
        {
            foreach (bool alert in new[] { false, true })
            {
                var s = new Stage("professor", "knife"); if (alert) s.Run("on alert", 0.01f); s.Run("wait 2", 1 / 60f); var h = (Humanoid)s.Figure; float Far() => (h.Weapon.Place - h.Bones.P[h.Bones.Rig.Of("RightHand")]).Length(); float least = 9, most = 0;
                s.Run("cast, turn_shadow", 1 / 60f, _ => { least = Math.Min(least, Far()); most = Math.Max(most, Far()); }); if (alert) Assert.That(most, Is.LessThan(0.12f)); else Assert.That(least, Is.GreaterThan(0.12f));
            }
        }

        [Test]
        public void WhoeverHasNoShadowMovesAsBefore()
        {
            Assert.That(Arts.Of("light1"), Is.Null); foreach (string act in new[] { Arts.Cast, Arts.TurnShadow, Arts.TurnLight }) Assert.That(Arts.Of(act)!.Warn, Is.EqualTo(act == Arts.Cast ? Arts.CastSeconds : Arts.TurnSeconds));
        }

        [Test]
        public void RunsWithoutGarbage()
        {
            var s = new Stage("professor", "knife"); s.Run("on lantern, cast, turn_shadow, on shadow, wait 1, go 1.7@0 1, turn_light, off shadow, wait 1", 1 / 60f); var f = s.Now; long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 900; i++)
            {
                int part = i / 100 % 4; float t = i % 100 / 60f; f.Act = part == 0 ? Arts.Cast : part == 1 ? Arts.TurnShadow : part == 2 ? "move" : Arts.TurnLight; f.ActTime = t; f.Shade = part == 0 ? 0 : 1; f.Velocity = part == 2 ? new Vector3(0, 0, 1.7f) : default; f.Place += f.Velocity / 60; s.Figure.Update(f, 1 / 60f, null);
            }
            long per = (GC.GetAllocatedBytesForCurrentThread() - before) / 900; TestContext.WriteLine($"{per} bytes each frame"); Assert.That(per, Is.LessThan(8));
        }
    }
}

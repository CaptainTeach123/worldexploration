using System;
using System.Numerics;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>One hand on a rapier, and a launcher where the other was. He wears the body of the hunter until he has his own.</summary>
    [Parallelizable(ParallelScope.All)]
    public class VeteranTests
    {
        [Test]
        public void HeHasABodyAndAStyleOfHisOwn()
        {
            Assert.That(Style.Has("veteran")); var h = (Humanoid)Library.Make("veteran");
            Assert.That(h.HasHook); Assert.That(((Humanoid)Library.Make("hunter")).HasHook, Is.False);
            Assert.That(h.Bones.Rig.Name, Is.EqualTo(Library.Rigs.ContainsKey("veteran") ? "veteran" : "hunter"));
        }

        /// <summary>What the left hand of others would hold is held by nobody.</summary>
        [Test]
        public void NothingIsHeldInTwoHands()
        {
            foreach (string weapon in new[] { "rapier", "sword", "axe", "knife" })
                new Stage("veteran", weapon).Run("on alert, wait 1, light1, light2, heavy, wait 0.5, block 1, wait 0.5", 1 / 60f, s => Assert.That(((Humanoid)s.Figure).IsInBothHands, Is.False, $"{weapon}, {s.Now.Act}"));
        }

        [Test]
        public void TheLauncherPointsAheadWhenItIsShot()
        {
            float level = 0, high = 0, kick = 0; string at = ""; var before = new Vector3(); bool has = false;
            new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, act haul 0.6, wait 0.5, go 5.7@0 1", 1 / 60f, s =>
            {
                var h = (Humanoid)s.Figure; Assert.That(h.HookArm.Shown); Vector3 along = Vector3.Transform(Vector3.UnitY, h.HookArm.Turn); Assert.That(float.IsFinite(along.X + h.HookArm.Place.Y));
                if (s.Now.Act == "hook" && Math.Abs(s.Now.ActTime - 0.3f) < 0.01f) { level = along.Z; high = h.HookArm.Place.Y / h.Stature; }
                if (s.Now.Act == "haul" && s.Now.ActTime > 0.3f) Assert.That(along.Z, Is.GreaterThan(0.85f));
                // It never jumps from one place to another.
                float pace = (h.HookArm.Place - before).Length() * 60; if (has && s.Time > 0.1f && pace > kick) { kick = pace; at = $"{s.Now.Act} {s.Now.ActTime:0.00}"; } before = h.HookArm.Place; has = true;
            });
            TestContext.Out.WriteLine($"ahead {level:0.00}, at {high:0.00} of his height, fastest {kick:0.0} m/s in {at}");
            Assert.That(level, Is.GreaterThan(0.93f)); Assert.That(high, Is.InRange(0.62f, 0.85f)); Assert.That(kick, Is.LessThan(10));
        }

        [Test]
        public void TheRapierIsHeldWithTheRightFootAhead()
        {
            new Stage("veteran", "rapier").Run("on alert, wait 2", 1 / 60f, s =>
            {
                if (s.Time < 1.8f) return; var h = (Humanoid)s.Figure; Vector3 left = h.Bones.P[h.Bones.Rig.Of("LeftFoot")], right = h.Bones.P[h.Bones.Rig.Of("RightFoot")];
                Assert.That(right.Z - left.Z, Is.GreaterThan(0.25f)); Assert.That(Vector3.Transform(Vector3.UnitY, h.Weapon.Turn).Z, Is.GreaterThan(0.9f), "the point looks at whoever comes");
            });
        }
    }
}

using System;
using System.Numerics;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>One hand on a rapier, and a launcher where the other was, on a body of his own.</summary>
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

        /// <summary>The recorded motion and the fingers know the bones of all people by the same names in the same order. What only he has comes after them.</summary>
        [Test]
        public void HisBonesAreThoseOfOthersAndTheIronComesAfter()
        {
            Joint[] his = Library.Rigs["veteran"].Joints, theirs = Library.Rigs["soldier"].Joints; for (int i = 0; i < 28; i++) Assert.That(his[i].Name, Is.EqualTo(theirs[i].Name));
            foreach (string iron in new[] { "LeftForeArmCrank", "LeftForeArmMuzzle" }) { int j = Library.Rigs["veteran"].Of(iron); Assert.That(j, Is.GreaterThan(27)); Assert.That(his[his[j].Parent].Name, Is.EqualTo("LeftForeArm")); }
            Assert.That(((Humanoid)Library.Make("veteran")).BringsLauncher); Assert.That(((Humanoid)Library.Make("hunter")).BringsLauncher, Is.False);
        }

        /// <summary>Whoever hangs the grapnel into the bone of the muzzle and whoever asks for its place get the same, and it looks where he shoots.</summary>
        [Test]
        public void TheGrapnelSitsInTheMuzzle()
        {
            new Stage("veteran", "rapier").Run("wait 0.5, go 1.7@0 1, on alert, wait 1, act hook 0.5, on hook, wait 0.5, off hook, wait 1", 1 / 60f, s =>
            {
                var h = (Humanoid)s.Figure; int j = h.Bones.Rig.Of("LeftForeArmMuzzle"); Assert.That((h.Bones.P[j] - h.Muzzle).Length(), Is.LessThan(0.002f), s.Now.Act);
                Vector3 bone = Vector3.Transform(Vector3.UnitY, h.Bones.R[j]), aims = Vector3.Transform(Vector3.UnitY, h.HookArm.Turn); Assert.That(Vector3.Dot(bone, aims), Is.GreaterThan(0.999f)); Assert.That((h.Muzzle - h.HookArm.Place).Length(), Is.InRange(0.3f, 0.4f));
            });
        }

        /// <summary>The crank that is seen goes round with the fist, and stands still while nobody winds.</summary>
        [Test]
        public void TheCrankTurnsWithTheFist()
        {
            float round = 0, idle = 0, off = 0; Quaternion last = default; bool has = false;
            new Stage("veteran", "rapier").Run("on alert, wait 1, act hook 0.5, on hook, wait 0.4, off hook, wait 2.2", 1 / 120f, s =>
            {
                var h = (Humanoid)s.Figure; int j = h.Bones.Rig.Of("LeftForeArmCrank"); Quaternion on = Quaternion.Conjugate(h.HookArm.Turn) * h.Bones.R[j]; float a = has ? Turn.Angle(on * Quaternion.Conjugate(last)).Length() : 0; last = on; has = true; if (h.Winds > 0.01f) round += a; else idle += a;
                if (h.Winds < 0.97f) return; Vector3 grip = h.Bones.At(j, new Vector3(0.048f, 0.054f, 0)), hand = h.Bones.At(h.Bones.Rig.Of("RightHand"), new Vector3(0, 0.047f, 0.016f) * h.Stature); off = Math.Max(off, (hand - grip).Length());
            });
            TestContext.Out.WriteLine($"{round / Turn.Tau:0.0} times round, the fist {off:0.000} m from the grip"); Assert.That(round, Is.GreaterThan(Turn.Tau)); Assert.That(idle, Is.LessThan(0.02f)); Assert.That(off, Is.LessThan(0.075f));
        }

        /// <summary>The sheath hangs under an arm that is as thick as a thigh. Its middle never lies inside the barrel or the drum while he stands, runs or waits on guard.</summary>
        [Test]
        public void TheSheathHangsClearOfTheIron()
        {
            foreach (string script in new[] { "wait 2", "go 3.4@0 3", "go 5.7@0 3", "on alert, wait 3" })
            {
                int inside = 0, all = 0; new Stage("veteran", "rapier").Run("wait 1, " + script, 1 / 60f, s =>
                {
                    var h = (Humanoid)s.Figure; if (!h.Sheath.Shown || s.Time < 1.8f) return; all++; Vector3 along = Vector3.Transform(Vector3.UnitY, h.HookArm.Turn), aim = Vector3.Transform(Vector3.UnitY, h.Sheath.Turn), a = h.Sheath.Place + aim * 0.05f, b = h.Sheath.Place + aim * 1.04f;
                    if (new Capsule(h.Muzzle, h.Muzzle - along * 0.15f, 0.045f).Depth(a, b, 0, out _) > 0 || new Capsule(h.Muzzle - along * 0.22f, h.Muzzle - along * 0.28f, 0.075f).Depth(a, b, 0, out _) > 0) inside++;
                });
                TestContext.Out.WriteLine($"{script}: {inside} of {all}"); Assert.That(all, Is.GreaterThan(60)); Assert.That(inside, Is.LessThan(all * 0.06f), script);
            }
        }

        /// <summary>His coat stands open in front: the two edges do not hold on to each other, and a raised knee comes out between them.</summary>
        [Test]
        public void HisCoatStandsOpen()
        {
            ChainInfo[] coat = Library.Rigs["veteran"].Chains; Assert.That(coat.Length, Is.EqualTo(10)); foreach (ChainInfo c in coat) Assert.That(c.Open);
            float apart = 0; new Stage("veteran", "rapier").Run("on alert, wait 1, light1, wait 0.3", 1 / 60f, s => { Solver b = s.Figure.Bones; Vector3 l = b.At(coat[0].Joints[^1], coat[0].Tip), r = b.At(coat[^1].Joints[^1], coat[^1].Tip); if (s.Now.Act == "light1") apart = Math.Max(apart, (l - r).Length()); });
            TestContext.Out.WriteLine($"{apart:0.00} m apart in a lunge"); Assert.That(apart, Is.GreaterThan(0.45f));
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

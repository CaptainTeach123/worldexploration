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

        /// <summary>Points on the hilt of a rapier: pommel, grip, both arms of the cross and the rings before it.</summary>
        private static readonly Vector3[] Hilt = { new(0, -0.12f, 0), new(0, -0.09f, 0), new(0, -0.05f, 0), new(0, -0.01f, 0), new(0, 0.03f, 0), new(0.11f, 0.045f, 0), new(-0.11f, 0.045f, 0), new(0.05f, 0.045f, 0), new(-0.05f, 0.045f, 0), new(0, 0.07f, 0.045f), new(0, 0.07f, -0.045f) };

        /// <summary>How far a rapier or its sheath is from the barrel and the drum, from the pommel to the point. Less than nothing is inside.</summary>
        private static float FromTheIron(Humanoid h, in Held thing, bool hilt)
        {
            Vector3 along = Vector3.Transform(Vector3.UnitY, h.HookArm.Turn), aim = Vector3.Transform(Vector3.UnitY, thing.Turn); float least = 9;
            foreach (Capsule c in new[] { new Capsule(h.Muzzle, h.Muzzle - along * 0.17f, 0.045f), new Capsule(h.Muzzle - along * 0.21f, h.Muzzle - along * 0.32f, 0.095f) })
            {
                least = Math.Min(least, -c.Depth(thing.Place + aim * 0.05f, thing.Place + aim * 1.03f, 0, out _));
                if (hilt) foreach (Vector3 p in Hilt) { Vector3 q = thing.Place + Vector3.Transform(p, thing.Turn); least = Math.Min(least, -c.Depth(q, q, 0, out _)); }
            }
            return least;
        }

        /// <summary>Hilt and sheath hang under an arm that is as thick as a thigh. No part of them ever lies inside the barrel or the drum, whatever he does.</summary>
        [Test]
        public void TheHiltAndTheSheathHangClearOfTheIron()
        {
            foreach (string script in new[] { "wait 2", "go 1.7@0 3", "go 2.4@0 3", "go 3.4@0 3", "go 4.4@0 3", "go 5.7@0 3", "act gather 3", "on crouch, go 1.3@0 3", "on crouch, wait 2", "strafe 1.7@90 2", "strafe 1.7@-90 2", "act revive 3", "act gather 1, go 5.7@0 2, act gather 2", "on alert, wait 3" })
            {
                int all = 0; float least = 9, when = 0; new Stage("veteran", "rapier").Run("wait 1, " + script, 1 / 60f, s =>
                {
                    var h = (Humanoid)s.Figure; if (!h.Sheath.Shown || s.Time < 1.02f) return; all++; float near = Math.Min(FromTheIron(h, h.Sheath, false), (h.Weapon.Place - h.Sheath.Place).Length() < 0.02f ? FromTheIron(h, h.Weapon, true) : 9); if (near < least) { least = near; when = s.Time; }
                });
                TestContext.Out.WriteLine($"{script}: {least * 100:0.0} cm at {when:0.00}"); Assert.That(all, Is.GreaterThan(60)); Assert.That(least, Is.GreaterThan(0.005f), script);
            }
        }

        /// <summary>He winds with the fist that holds the rapier. On its way to the crank, round with it and back, neither blade nor hilt goes through the launcher.</summary>
        [Test]
        public void TheBladeGoesPastTheIronWhileHeWinds()
        {
            foreach (string script in new[] { "wait 1.4, act hook 0.5, on hook, wait 0.4, off hook, wait 2", "wait 1, act hook 0.5, on hook, on taut, wait 0.6, off taut, off hook, wait 2", "wait 1, act hook 0.5, on hook, act haul 0.8 15, off hook, wait 2" })
            {
                int wound = 0; float least = 9, when = 0; new Stage("veteran", "rapier").Run("on alert, " + script, 1 / 60f, s =>
                {
                    var h = (Humanoid)s.Figure; if (s.Now.Act != "move" || s.Now.HookOut || s.Time < 1.6f) return; if (h.Winds > 0.5f) wound++; float near = FromTheIron(h, h.Weapon, true); if (near < least) { least = near; when = s.Time; }
                });
                TestContext.Out.WriteLine($"{script}: {least * 100:0.0} cm at {when:0.00}"); Assert.That(wound, Is.GreaterThan(35)); Assert.That(least, Is.GreaterThan(0.01f), script);
            }
        }

        /// <summary>Whoever lies has the sheath beside the leg and not in it.</summary>
        [Test]
        public void TheSheathLiesBesideTheLegs()
        {
            foreach (string kind in new[] { "veteran", "soldier" }) foreach (string weapon in new[] { "rapier", "sword" }) foreach (string script in new[] { "dead 5", "down 5", "hurt 0.9@180, dead 5", "hurt 0.9@90, down 5", "hurt 0.9@0, down 5" })
            {
                float least = 9; int all = 0; new Stage(kind, weapon).Run("wait 1, " + script, 1 / 60f, s =>
                {
                    var h = (Humanoid)s.Figure; if (s.Now.ActTime < 2 || s.Now.Act == "move") return; Assert.That(h.Sheath.Shown); all++; Solver b = h.Bones; Vector3 a = h.Sheath.Place, z = a + Vector3.Transform(Vector3.UnitY, h.Sheath.Turn) * (weapon == "rapier" ? 1.04f : 0.93f);
                    foreach (string side in new[] { "Left", "Right" }) foreach ((string from, string to) in new[] { ("UpLeg", "Leg"), ("Leg", "Foot") }) least = Math.Min(least, -new Capsule(b.P[b.Rig.Of(side + from)], b.P[b.Rig.Of(side + to)], 0).Depth(a, z, 0, out _));
                });
                TestContext.Out.WriteLine($"{kind}, {weapon}, {script}: {least * 100:0} cm from the bones"); Assert.That(all, Is.GreaterThan(60)); Assert.That(least, Is.GreaterThan(0.11f), $"{kind}, {weapon}, {script}");
            }
        }

        /// <summary>The sheath lags behind whoever gets up. The blade in it has to lag with it, and neither goes into the earth.</summary>
        [Test]
        public void TheBladeStaysInItsSheathOnTheWayUp()
        {
            foreach (string kind in new[] { "veteran", "soldier" }) foreach (string weapon in new[] { "rapier", "sword", "knife" }) foreach (string fall in new[] { "", "hurt 0.9@180, ", "hurt 0.9@0, ", "hurt 0.9@90, " }) foreach (string rise in new[] { "down 3, wait 1.5", "down 3, act revive 1.5", "down 3, go 5.7@0 1.5", "down 3, act drag 1, wait 1", "thrown 1.2, wait 1.5", "dead 4" })
            {
                float open = 0, off = 0, low = 9; int all = 0; new Stage(kind, weapon).Run("wait 1, " + fall + rise, 1 / 60f, s =>
                {
                    var h = (Humanoid)s.Figure; if (!h.Sheath.Shown || h.Weapon.Loose) return; all++;
                    open = Math.Max(open, Turn.Angle(h.Weapon.Turn * Quaternion.Conjugate(h.Sheath.Turn)).Length() * 180 / Turn.Pi); off = Math.Max(off, (h.Weapon.Place - h.Sheath.Place).Length());
                    low = Math.Min(low, h.Sheath.Place.Y + Vector3.Transform(Vector3.UnitY, h.Sheath.Turn).Y * Arsenal.GripOf(weapon)!.Tip * h.Stature / 1.86f);
                });
                string where = $"{kind}, {weapon}, {fall}{rise}: {open:0.0} degrees, {off * 100:0.0} cm, point {low * 100:0} cm above the ground"; Assert.That(all, Is.GreaterThan(60), where); Assert.That(open, Is.LessThan(0.5f), where); Assert.That(off, Is.LessThan(0.005f), where); Assert.That(low, Is.GreaterThan(0), where);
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

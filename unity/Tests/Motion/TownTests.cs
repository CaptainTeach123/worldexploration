using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>People of the town at their work, and the many ways in which somebody falls.</summary>
    [Parallelizable(ParallelScope.All)]
    public class TownTests
    {
        private static readonly string[] Joints = { "Hips", "Spine", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg" };
        private static IEnumerable<string> Props => TownProp.All;
        private static string FolderOfGear => Path.Combine(Library.Root, "unity/Assets/LongNight/Art/Characters/Gear");

        /// <summary>Whatever the rules may name is drawn as something. A name without a movement would stand there with idle hands.</summary>
        [Test]
        public void EveryActMovesAndEveryPropIsShown()
        {
            var still = new HashSet<string> { Pastime.Stand, Pastime.Talk };
            foreach (string act in Pastime.All.Concat(Shopwork.All)) if (!still.Contains(act))
            {
                var s = new Stage("townsman", null, 3); s.Run("wait 1.5", 1 / 60f); Vector3 l = s.Figure.Bones.P[s.Figure.Bones.Rig.Of("LeftHand")], r = s.Figure.Bones.P[s.Figure.Bones.Rig.Of("RightHand")]; float most = 0;
                s.Run($"act {act} 4", 1 / 60f, q => { Solver b = q.Figure.Bones; most = Math.Max(most, (b.P[b.Rig.Of("LeftHand")] - l).Length() + (b.P[b.Rig.Of("RightHand")] - r).Length()); }); Assert.That(most, Is.GreaterThan(0.12f), act);
            }
            foreach (string prop in Props)
            {
                if (TownProp.IsShare(prop)) continue;
                var s = new Stage("townsman", null, 3); s.Run($"prop {prop}, wait 1", 1 / 60f); var h = (Humanoid)s.Figure; string mesh = h.PropAsWeapon && h.Weapon.Shown ? prop : h.Prop.Shown ? h.PropName : h.Lantern.Shown ? h.LanternName : "";
                Assert.That(mesh, Is.Not.Empty, prop); if (mesh != "lantern") Assert.That(File.Exists(Path.Combine(FolderOfGear, mesh + ".lnm")), Is.True, mesh); if (h.Other.Shown) Assert.That(File.Exists(Path.Combine(FolderOfGear, h.OtherName + ".lnm")), Is.True, h.OtherName);
            }
        }

        [TestCaseSource(nameof(Props))]
        public void WorkIsSmooth(string prop)
        {
            const float Dt = 1 / 120f; var w = new Watch(); string script = $"prop {prop}, go 1.1@0 1"; foreach (string act in Pastime.All.Concat(Shopwork.All)) script += $", act {act} 1.6, go 1.1@{act.Length * 40} 0.7";
            new Stage("townswoman", null, 4).Run(script, Dt, q => { w.Smooth(q, Dt, Joints); foreach (Vector3 p in q.Figure.Bones.P) Assert.That(float.IsFinite(p.X + p.Y + p.Z), q.Now.Act); });
            TestContext.WriteLine($"{prop}: {w.Jump:0.00} {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(9f), w.JumpAt);
        }

        /// <summary>A blow from ahead throws somebody on the back or doubles them up, and one from behind throws them on the face.</summary>
        [TestCase(0, 1f, true)] [TestCase(180, 0.6f, false)]
        public void FallsFollowTheBlow(int from, float strength, bool back)
        {
            for (int seed = 1; seed < 4; seed++)
            {
                var s = new Stage("soldier", "sword", seed); s.Run($"wait 0.6, hurt {strength.ToString(System.Globalization.CultureInfo.InvariantCulture)}@{from}, dead 4", 1 / 60f); Solver b = s.Figure.Bones; Vector3 face = Vector3.Transform(Vector3.UnitZ, b.R[b.Rig.Of("Spine")] * Quaternion.Conjugate(b.Rig.Joints[b.Rig.Of("Spine")].Rotation));
                Assert.That(b.P[b.Rig.Of("Head")].Y, Is.LessThan(0.45f), "it lies"); Assert.That(face.Y, back ? Is.GreaterThan(0.2f) : Is.LessThan(0.2f), $"seed {seed}");
            }
        }

        /// <summary>Both the news of a blow and the act that follows from it may come first.</summary>
        [Test]
        public void ABlowThatIsToldLateStillDecides()
        {
            var s = new Stage("soldier", "sword"); s.Run("wait 0.6, dead 0.05, hurt 0.6@180, dead 4", 1 / 60f); Solver b = s.Figure.Bones; Assert.That(b.P[b.Rig.Of("Head")].Y, Is.LessThan(0.45f)); Vector3 face = Vector3.Transform(Vector3.UnitZ, b.R[b.Rig.Of("Spine")] * Quaternion.Conjugate(b.Rig.Joints[b.Rig.Of("Spine")].Rotation)); Assert.That(face.Y, Is.LessThan(0.2f));
        }

        /// <summary>A stagger must be seen from high above, and leave the body where it was.</summary>
        [Test]
        public void StaggersThrowTheBody([Values(0, 90, 180, 270)] int from)
        {
            var s = new Stage("soldier", "sword"); s.Run("on alert, wait 1", 1 / 60f); Solver b = s.Figure.Bones; int head = b.Rig.Of("Head"); Vector3 before = b.P[head]; float most = 0; s.Run($"hurt 0.8@{from}, stagger", 1 / 60f, q => most = Math.Max(most, Turn.Length(b.P[head].X - before.X, b.P[head].Z - before.Z))); s.Run("wait 1", 1 / 60f);
            TestContext.WriteLine($"{most:0.00} m"); Assert.That(most, Is.GreaterThan(0.20f)); Assert.That((b.P[head] - before).Length(), Is.LessThan(0.12f));
        }

        [Test]
        public void HatsStayOnTheirHeads()
        {
            var s = new Stage("soldier", "sword"); Skeleton k = s.Figure.Bones.Rig; int hat = k.Of("Hat_0"), head = k.Of("Head"); Quaternion rest = Quaternion.Normalize(Quaternion.Conjugate(k.Joints[head].Rotation) * k.Joints[hat].Rotation); float most = 0;
            s.Run("on alert, wait 1, light1, light2, heavy, dodge@0, go 5.7@0 1, go 5.7@180 1, hurt 1@0, stagger, wait 1", 1 / 60f, q => { Solver b = q.Figure.Bones; most = Math.Max(most, Turn.Angle(Quaternion.Normalize(Quaternion.Conjugate(b.R[head] * rest) * b.R[hat])).Length()); }); Assert.That(most, Is.LessThan(0.12f));
        }

        [Test]
        public void WorkMakesNoGarbage()
        {
            foreach (string prop in new[] { "broom", "buckets", "crate", "book", "handcart" })
            {
                var s = new Stage("townsman", null, 3); s.Run($"prop {prop}, go 1@0 1, act sweep 2, act pour 2", 1 / 60f); ActorFrame f = s.Now; long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 400; i++) { f.ActTime += 1 / 60f; s.Figure.Update(f, 1 / 60f, null); }
                Assert.That((GC.GetAllocatedBytesForCurrentThread() - before) / 400, Is.LessThan(8), prop);
            }
        }
    }
}

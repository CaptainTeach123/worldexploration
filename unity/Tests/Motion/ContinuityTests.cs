using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class ContinuityTests
    {
        private static readonly string[] Joints = { "Hips", "Spine", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg" };

        // A hand that hits the ground stops within a frame or two, so a limit below that would forbid the blow itself. A joint that turns over measures 20 and more.
        /// <summary>Everything a player can do, one after the other and in the middle of each other.</summary>
        [TestCase("sword")] [TestCase("axe")] [TestCase("knife")] [TestCase("spear")] [TestCase("crossbow")] [TestCase("rapier")] [TestCase(null)]
        public void NothingPops(string? weapon)
        {
            const float Dt = 1 / 120f; var w = new Watch(); var s = new Stage("soldier", weapon);
            s.Run("wait 1, go 3.4@0 0.7, light1, light2, go 3.4@0 0.3, dodge@0, light1, block 0.4, light1 0.2, dodge@90, heavy 0.4, stagger, wait 0.6, on lantern, go 1.7@180 0.8, heavy, go 5.7@0 0.6, dodge@180, wait 1, on talk, wait 1, off talk, down 1.4, wait 2, on crouch, go 1.3@0 1, off crouch, wait 9, light1, dead 2", Dt, q => w.Smooth(q, Dt, Joints));
            TestContext.WriteLine($"{w.Jump:0.00} heights per second: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(16f), w.JumpAt);
        }

        /// <summary>A pack begins many acts in one frame, each on a thread of its own.</summary>
        [Test, NonParallelizable]
        public void ManyHoundsMayLookUpTheirActsAtOnce()
        {
            string[] acts = HoundActs.Acts.ToArray();
            for (int round = 0; round < 2000; round++)
            {
                HoundActs.Refresh();
                var found = new Track?[64];
                // Without the lock two of them each make the same one, and write it at the same time.
                Parallel.For(0, found.Length, i => found[i] = HoundActs.Of(acts[(i / 8 + round) % acts.Length]));
                for (int i = 0; i < found.Length; i++) Assert.That(found[i], Is.Not.Null.And.SameAs(found[i / 8 * 8]));
            }
        }

        private static IEnumerable<string> Beasts => new[] { "warden", "marrow", "saint", "voice" };

        [TestCaseSource(nameof(Beasts))]
        public void BeastsNeverPop(string kind)
        {
            const float Dt = 1 / 120f; var w = new Watch(); string script = "act stare 1, go 2@0 1.5"; foreach (string act in BeastActs.ActsOf(kind)) if (!BeastTimes.IsLoop(act) && act != "dead") script += $", act {act}, go 2@{act.Length * 30} 0.6"; script += ", act dead";
            new Stage(kind).Run(script, Dt, q => w.Smooth(q, Dt, Joints)); TestContext.WriteLine($"{w.Jump:0.00}: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(14f), w.JumpAt); // The Voice tears with its claws within an eighth of a second.
        }

        [Test]
        public void TheHoundNeverPops()
        {
            const float Dt = 1 / 120f; var w = new Watch(); string script = "act stare 1, act walk 1.5 1.2, act run 1.5 6.6"; foreach (string act in new[] { "hound_snap", "hound_worry", "hound_pounce", "hound_howl", "hound_course", "hound_hollow", "turn", "reel" }) script += $", act {act}, act walk 0.6 3";
            // Paws are left out while it runs somebody down at 26 m/s, where a planted paw starts and stops within one frame.
            new Stage("hound").Run(script + ", act dead", Dt, q => { w.Smooth(q, Dt, "Pelvis", "Chest", "Head"); if (q.Now.Act != "hound_course" && q.Now.Velocity.Length() < 9) w.Smooth(q, Dt, "ForePawL", "ForePawR", "HindPawL", "HindPawR", "ForeLowerL", "HindShinL"); }); TestContext.WriteLine($"{w.Jump:0.00}: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(28f), w.JumpAt);
        }

        [TestCase("act walk 4 1.2")] [TestCase("act walk 4 3")] [TestCase("act run 4 6.6")]
        public void PawsHoldTheGround(string script)
        {
            var s = new Stage("hound"); var held = new Dictionary<string, Vector3>(); float worst = 0; Skeleton k = Library.Rigs["hound"];
            s.Run(script, 1 / 60f, q => { if (q.Time < 1) return; foreach (string paw in new[] { "ForePawL", "ForePawR", "HindPawL", "HindPawR" }) { Vector3 p = Watch.World(q, q.Figure.Bones.P[k.Of(paw)]); if (p.Y > 0.030f) { held.Remove(paw); continue; } if (held.TryGetValue(paw, out Vector3 at)) worst = Math.Max(worst, Turn.Length(p.X - at.X, p.Z - at.Z)); else held[paw] = p; } });
            Assert.That(worst, Is.LessThan(0.06f));
        }

        /// <summary>A warning must be read from high above: the body leaves its outline long before the blow.</summary>
        [TestCaseSource(nameof(Beasts))]
        public void WarningsAreLarge(string kind)
        {
            foreach (string act in BeastActs.ActsOf(kind))
            {
                if (!act.StartsWith(kind + "_")) continue; var s = new Stage(kind); s.Run("act stare 1", 1 / 60f); Skeleton k = s.Figure.Bones.Rig; int l = k.Of("LeftHand"), r = k.Of("RightHand"), h = k.Of("Head"); Vector3 l0 = s.Figure.Bones.P[l], r0 = s.Figure.Bones.P[r], h0 = s.Figure.Bones.P[h]; float most = 0, warn = BeastTimes.Of(act).X;
                s.Run($"act {act} {warn * 0.86f:0.000}", 1 / 60f, q => { Solver b = q.Figure.Bones; most = Math.Max(most, (b.P[l] - l0).Length() + (b.P[r] - r0).Length() + (b.P[h] - h0).Length()); });
                TestContext.WriteLine($"{act}: {most / k.Height:0.00}"); Assert.That(most / k.Height, Is.GreaterThan(0.45f), act);
            }
        }

        /// <summary>The same second looks alike at every frame rate.</summary>
        [Test]
        public void FrameRateDoesNotMatter()
        {
            Vector3[] End(float fps) { var s = new Stage("soldier", "sword"); s.Run("wait 1, go 3.4@0 1.2, light1 0.4", 1 / fps); return (Vector3[])s.Figure.Bones.P.Clone(); }
            Vector3[] a = End(30), b = End(120); Skeleton k = Library.Rigs["soldier"]; foreach (string j in new[] { "Hips", "Head", "RightHand", "LeftHand" }) Assert.That((a[k.Of(j)] - b[k.Of(j)]).Length(), Is.LessThan(0.16f), j);
        }

        [Test]
        public void ClothStaysOnTheBody()
        {
            foreach (string kind in new[] { "soldier", "merchant", "farmer", "cook", "professor", "veteran", "hunter", "townswoman", "voice", "marrow", "saint" })
            {
                var s = new Stage(kind, null); float worst = 0; Skeleton k = Library.Rigs[kind]; s.Run("wait 1, go 5.7@0 1.5, go 5.7@180 1, wait 1, dodge@90, wait 1", 1 / 60f, q => { Solver b = q.Figure.Bones; foreach (ChainInfo c in k.Chains) foreach (int j in c.Joints) { Assert.That(float.IsFinite(b.P[j].X + b.R[j].W), kind); worst = Math.Max(worst, (b.P[j] - b.P[0]).Length() - (k.Joints[j].Position - k.Joints[0].Position).Length()); } });
                TestContext.WriteLine($"{kind}: {worst / k.Height:0.00}"); Assert.That(worst / k.Height, Is.LessThan(0.3f), kind);
            }
        }

        /// <summary>Cloth comes to rest on whoever lies or kneels. Between a body and the ground it once jumped about for ever.</summary>
        [Test]
        public void ClothComesToRest()
        {
            foreach (string kind in new[] { "veteran", "soldier", "merchant", "farmer", "cook", "professor", "hunter", "townswoman", "townsman", "guard" })
                foreach (string script in new[] { "dead 6", "down 6", "hurt 0.9@180, dead 6", "hurt 0.9@90, down 6", "hurt 0.9@0, down 6", "act revive 6", "act cook 6" })
                {
                    var s = new Stage(kind, kind == "veteran" ? "rapier" : "sword"); Skeleton k = Library.Rigs[kind]; Vector3[]? before = null; float lies = 0, still = 0, most = 0, sum = 0; int n = 0;
                    s.Run("wait 1, " + script, 1 / 60f, q =>
                    {
                        // Counted from the moment at which the body has come to lie: a fall takes between one and a half and two seconds.
                        Vector3[] p = q.Figure.Bones.P; if (q.Now.Act != "move" && before != null) { float body = 0; foreach (string j in new[] { "Hips", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot" }) body = Math.Max(body, (p[k.Of(j)] - before[k.Of(j)]).Length() * 60); still = body < 0.1f ? still + 1 / 60f : 0; if (still > 0 && lies == 0) lies = q.Time; if (still == 0) lies = 0; }
                        if (still > 2) { float fast = 0; foreach (ChainInfo c in k.Chains) if (c.Heavy > 0 && c.Loop >= 0 && k.Joints[c.Joints[0]].Parent == 0) foreach (int j in c.Joints) fast = Math.Max(fast, (p[j] - before![j]).Length() * 60); most = Math.Max(most, fast); sum += fast; n++; }
                        before = (Vector3[])p.Clone();
                    });
                    TestContext.WriteLine($"{kind}, {script}: {sum / Math.Max(1, n):0.000} m/s, at most {most:0.000}, over {n} frames"); Assert.That(n, Is.GreaterThan(60), $"{kind}, {script}: the body itself never lay still"); Assert.That(most, Is.LessThan(0.1f), $"{kind}, {script}");
                }
        }

        [Test]
        public void RunsWithoutGarbage()
        {
            var s = new Stage("soldier", "sword"); s.Run("on alert, on lantern, wait 1, go 3.4@0 1, light1, wait 1", 1 / 60f); var f = s.Now; f.Act = "move"; long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 600; i++) { f.Place += new Vector3(0, 0, 0.028f); f.Velocity = new Vector3(0, 0, 1.7f); f.ActTime += 1 / 60f; s.Figure.Update(f, 1 / 60f, null); }
            long per = (GC.GetAllocatedBytesForCurrentThread() - before) / 600; TestContext.WriteLine($"{per} bytes each frame"); Assert.That(per, Is.LessThan(8)); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 2000; i++) { f.Place += new Vector3(0, 0, 0.028f); s.Figure.Update(f, 1 / 60f, null); } TestContext.WriteLine($"{clock.Elapsed.TotalMilliseconds / 2000 * 1000:0} microseconds each frame");
        }
    }
}

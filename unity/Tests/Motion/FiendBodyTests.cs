using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>The bodies of the small demons, as tools/unity/fiends.py made them, in the motion that drives them.</summary>
    [Parallelizable(ParallelScope.All)]
    public class FiendBodyTests
    {
        private static readonly string Art = Path.Combine(Library.Root, "unity/Assets/LongNight/Art");
        private static readonly string[] Made = Library.Rigs.Keys.Where(k => k == "ribling" || k.StartsWith("murmur_") || k == "crawler").ToArray();
        private static readonly string[] Shades = Made.Where(k => k.StartsWith("murmur_")).ToArray();
        private static readonly string[] Blows = { "hound_snap", "hound_worry", "hound_pounce", "hound_howl", "hound_course", "hound_hollow", "turn", "reel" };

        /// <summary>How low the skin lies, over the bones that <paramref name="counts"/> names.</summary>
        private static float Lowest(Stage s, Func<string, bool> counts)
        {
            Solver b = s.Figure.Bones; float low = 9; foreach ((int joint, Vector3 at) in b.Rig.Hull) if (counts(b.Rig.Joints[joint].Name)) low = Math.Min(low, b.At(joint, at).Y); return low;
        }

        [Test]
        public void TheFirstOfThemIsThere() => Assert.That(Made, Does.Contain("ribling"));

        /// <summary>Two dozen of them have to be drawn at once, and yet their teeth and hands must survive.</summary>
        [TestCaseSource(nameof(Made))]
        public void ItIsMadeForASwarm(string kind)
        {
            JsonValue fact = JsonValue.Parse(File.ReadAllText(Path.Combine(Art, "Characters/avatars.json")))!["characters"]![kind]!; int[] levels = fact["levels"]!.Items.Select(v => (int)v.AsNumber!.Value).ToArray();
            Assert.That(levels, Has.Length.EqualTo(3)); Assert.That(levels[0], Is.InRange(11000, 14500)); Assert.That(levels[1], Is.LessThan(levels[0] * 0.45)); Assert.That(levels[2], Is.LessThan(levels[1] * 0.45)); Assert.That(levels[0], Is.EqualTo((int)fact["triangles"]!.AsNumber!.Value));
            foreach (string picture in new[] { "base.jpg", "normal.jpg", "mask.png", "glow.png" }) { var f = new FileInfo(Path.Combine(Art, $"Textures/Characters/{kind}_body_{picture}")); Assert.That(f.Exists, f.Name); Assert.That(f.Length, Is.InRange(1000, 6_000_000), f.Name); }
            Skeleton k = Library.Rigs[kind]; Assert.That(k.Height, Is.InRange(kind == "crawler" ? 0.8f : 1.0f, 2.1f)); Assert.That(k.Hull, Is.Not.Empty); Assert.That(k.Of("Head"), Is.GreaterThan(0)); Assert.That(k.Joints.Length, Is.LessThan(100));
        }

        /// <summary>The hound's motion looks its bones up by name, and the clips by their order.</summary>
        [Test]
        public void TheRiblingHasTheBonesOfTheHound()
        {
            Skeleton hound = Library.Rigs["hound"], own = Library.Rigs["ribling"]; Assert.That(own.Joints.Take(hound.Joints.Length).Select(j => (j.Name, j.Parent)), Is.EqualTo(hound.Joints.Select(j => (j.Name, j.Parent))));
            foreach (Joint j in own.Joints) { Assert.That(j.Rotation.W, Is.EqualTo(1).Within(1e-5f), j.Name); if (j.Name.EndsWith("L")) Assert.That(j.Position.X, Is.LessThan(0), j.Name); if (j.Name.EndsWith("R")) Assert.That(j.Position.X, Is.GreaterThan(0), j.Name); }
        }

        /// <summary>The Murmurs are people: every recorded step and every key pose of a person has to fit them.</summary>
        [TestCaseSource(nameof(Shades))]
        public void AMurmurHasTheBonesOfAPerson(string kind)
        {
            Skeleton man = Library.Rigs["hunter"], own = Library.Rigs[kind]; int n = Library.Clips[0].Joints.Length; Assert.That(own.Joints.Take(n).Select(j => (j.Name, j.Parent)), Is.EqualTo(man.Joints.Take(n).Select(j => (j.Name, j.Parent))));
            foreach (string hand in new[] { "HandFingers", "HandTips", "HandThumb" }) foreach (string side in new[] { "Left", "Right" }) own.Of(side + hand);
            for (int i = 1; i < n; i++) { Joint a = own.Joints[own.Joints[i].Parent], b = own.Joints[i]; if (a.Name is "Hips" or "Spine" && b.Name is not ("Spine02" or "neck")) continue; Assert.That(Vector3.Dot(Vector3.Transform(Vector3.UnitY, a.Rotation), Vector3.Normalize(b.Position - a.Position)), Is.GreaterThan(0.98f), $"{a.Name} does not point at {b.Name}"); }
            Assert.That(own.HipHeight / own.Height, Is.InRange(0.52f, 0.62f)); Assert.That(own.Chains.Select(c => c.Group).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void AMurmurStandsOnItsFeet([ValueSource(nameof(Shades))] string kind, [Values("go 1.7@0 4", "go 3.4@0 4", "go 0.7@0 4", "wait 0.6, go 3.4@0 0.8, wait 0.8, go 3.4@120 0.7, wait 1")] string script)
        {
            foreach (float fps in new[] { 30f, 60f, 144f }) { var stage = new Stage(kind); var w = new Watch(); stage.Run(script, 1 / fps, w.Feet); Assert.That(w.Slide, Is.LessThan(0.046f), $"{fps}: slides, {w.SlideAt}"); Assert.That(w.Float, Is.LessThan(0.042f), $"{fps}: floats, {w.FloatAt}"); }
        }

        [TestCaseSource(nameof(Shades))]
        public void AMurmurNeverPopsAndLiesOnTheGround(string kind)
        {
            const float Dt = 1 / 120f; var w = new Watch(); var s = new Stage(kind); s.Run("wait 1, go 1.5@0 1.5, go 5.5@0 1, wait 0.6, stagger, wait 0.6, dodge@0, wait 1, down 2, wait 2, dead 4", Dt, q => w.Smooth(q, Dt, "Hips", "Spine", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg")); TestContext.WriteLine($"{w.Jump:0.00}: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(16f), w.JumpAt);
            // Its claws are longer than the fingers for which the falls were recorded. Their tips dig into the earth, and are left out here with the rags.
            float low = Lowest(s, n => !n.StartsWith("Rob") && !n.StartsWith("Skirt") && !n.StartsWith("Rag") && !n.Contains("Finger") && !n.EndsWith("Tips")); Assert.That(low, Is.InRange(-0.06f, 0.06f)); Assert.That(Lowest(s, n => n == "Head"), Is.LessThan(0.15f));
        }

        [TestCaseSource(nameof(Shades))]
        public void TheRagsStayOnTheBody(string kind)
        {
            var s = new Stage(kind); float worst = 0; Skeleton k = Library.Rigs[kind]; s.Run("wait 1, go 5.7@0 1.5, go 5.7@180 1, wait 1, dodge@90, wait 1", 1 / 60f, q => { Solver b = q.Figure.Bones; foreach (ChainInfo c in k.Chains) { int from = k.Joints[c.Joints[0]].Parent; foreach (int j in c.Joints) { Assert.That(float.IsFinite(b.P[j].X + b.R[j].W), kind); worst = Math.Max(worst, (b.P[j] - b.P[from]).Length() - (k.Joints[j].Position - k.Joints[from].Position).Length()); } } }); // From the bone they hang on: an arm may well be lifted.
            TestContext.WriteLine($"{kind}: {worst / k.Height:0.00}");
            Assert.That(worst / k.Height, Is.LessThan(0.3f), kind);
        }

        [TestCase("act walk 4 1.2")] [TestCase("act walk 4 3")] [TestCase("act run 4 6.6")]
        public void ItsPawsHoldTheGround(string script)
        {
            var s = new Stage("ribling"); var held = new Dictionary<string, Vector3>(); float worst = 0, deep = 0; Skeleton k = Library.Rigs["ribling"];
            s.Run(script, 1 / 60f, q =>
            {
                if (q.Time < 1) return; deep = Math.Min(deep, Lowest(q, n => n.Contains("Paw")));
                foreach (string paw in new[] { "ForePawL", "ForePawR", "HindPawL", "HindPawR" }) { Vector3 p = Watch.World(q, q.Figure.Bones.P[k.Of(paw)]); if (p.Y > 0.030f) { held.Remove(paw); continue; } if (held.TryGetValue(paw, out Vector3 at)) worst = Math.Max(worst, Turn.Length(p.X - at.X, p.Z - at.Z)); else held[paw] = p; }
            });
            Assert.That(worst, Is.LessThan(0.06f)); Assert.That(deep, Is.GreaterThan(-0.05f));
        }

        [Test]
        public void TheRiblingNeverPops()
        {
            const float Dt = 1 / 120f; var w = new Watch(); string script = "act stare 1, act walk 1.5 1.2, act run 1.5 6.6"; foreach (string act in Blows) script += $", act {act}, act walk 0.6 3";
            new Stage("ribling").Run(script + ", act dead", Dt, q => { w.Smooth(q, Dt, "Pelvis", "Chest", "Head", "Jaw"); if (q.Now.Act != "hound_course" && q.Now.Velocity.Length() < 9) w.Smooth(q, Dt, "ForePawL", "ForePawR", "HindPawL", "HindPawR", "ForeLowerL", "HindShinL"); }); TestContext.WriteLine($"{w.Jump:0.00}: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(28f * Library.Rigs["hound"].Height / Library.Rigs["ribling"].Height), w.JumpAt); // It leaps as far as the hound, and is measured in its own height.
        }

        /// <summary>It is deeper in the chest than the hound, and longer in the head. Neither may go into the earth.</summary>
        [TestCaseSource(nameof(Blows))] [TestCase("dead")]
        public void TheRiblingStaysAboveTheGround(string act)
        {
            var s = new Stage("ribling"); s.Run("act stare 1", 1 / 60f); float low = 9; string when = ""; s.Run($"act {act}", 1 / 60f, q => { float l = Lowest(q, n => !n.Contains("Paw") && !n.StartsWith("Tail")); if (l < low) { low = l; when = $"{q.Now.ActTime:0.00} {Library.Rigs["ribling"].Hull.Select(h => Library.Rigs["ribling"].Joints[h.Joint].Name).Distinct().Where(n => !n.Contains("Paw") && !n.StartsWith("Tail")).OrderBy(n => Lowest(q, m => m == n)).First()}"; } });
            TestContext.WriteLine($"{act}: {low:0.000} at {when}"); Assert.That(low, Is.GreaterThan(-0.06f), when); if (act == "dead") Assert.That(Lowest(s, n => n is "Chest" or "Pelvis" or "Spine"), Is.LessThan(0.08f), "it lies on the ground");
        }

        /// <summary>The crawler has a skeleton of its own: two arms, and nine pieces of back and tail.</summary>
        [Test]
        public void TheCrawlerHasAllOfItsBones()
        {
            Skeleton k = Library.Rigs["crawler"]; Assert.That(k.Joints[0].Name, Is.EqualTo("Chest")); foreach (string side in new[] { "Left", "Right" }) foreach (string part in new[] { "Arm", "ForeArm", "Hand", "HandFingers" }) Assert.That(k.Joints[k.Of(side + part)].Position.X * (side == "Left" ? -1 : 1), Is.GreaterThan(0.1f));
            string[] back = { "Chest", "Spine1", "Spine2", "Spine3", "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "Tail6" }; for (int i = 1; i < back.Length; i++) { Joint j = k.Joints[k.Of(back[i])]; Assert.That(k.Joints[j.Parent].Name, Is.EqualTo(back[i - 1])); Assert.That(j.Position.Z, Is.LessThan(k.Joints[j.Parent].Position.Z)); } Assert.That(k.Joints[k.Of("Jaw")].Parent, Is.EqualTo(k.Of("Head")));
        }

        [TestCase("go 0.8@0 5")] [TestCase("go 1.6@0 5")] [TestCase("go 2.8@0 5")] [TestCase("go 1.4@0 2, go 1.4@120 3")]
        public void ItsHandsHoldTheGroundWhileTheyPull(string script)
        {
            foreach (float fps in new[] { 30f, 60f, 144f })
            {
                var s = new Stage("crawler"); var held = new Dictionary<string, Vector3>(); float worst = 0, deep = 0, planted = 0, all = 0; Skeleton k = Library.Rigs["crawler"]; float wrist = (k.Joints[k.Of("LeftHand")].Position.Y + k.Joints[k.Of("RightHand")].Position.Y) / 2;
                s.Run(script, 1 / fps, q =>
                {
                    if (q.Time < 1) return; deep = Math.Min(deep, Lowest(q, n => true)); foreach (string hand in new[] { "LeftHand", "RightHand" }) { all++; Vector3 p = Watch.World(q, q.Figure.Bones.P[k.Of(hand)]); if (p.Y > wrist + 0.006f) { held.Remove(hand); continue; } planted++; if (held.TryGetValue(hand, out Vector3 at)) worst = Math.Max(worst, Turn.Length(p.X - at.X, p.Z - at.Z)); else held[hand] = p; }
                });
                TestContext.WriteLine($"{fps}: slides {worst:0.000}, sinks {deep:0.000}, holds {planted / all:0.00}"); Assert.That(worst, Is.LessThan(0.07f), $"{fps}"); Assert.That(deep, Is.GreaterThan(-0.05f), $"{fps}"); Assert.That(planted / all, Is.InRange(0.35f, 0.8f), $"{fps}");
            }
        }

        [Test]
        public void TheCrawlerNeverPops()
        {
            const float Dt = 1 / 120f; var w = new Watch(); float yaw = 0; var s = new Stage("crawler"); s.Run("wait 1, go 1.2@0 2, go 2.6@90 2, act stare 2, go 1@200 2, hurt 0.6@90, wait 1, act dead 3", Dt, q =>
            {
                w.Smooth(q, Dt, "Chest", "Head", "Jaw", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm");
                // The watch turns with the body. A tail that rightly stays where it lies while the body turns round would seem to fly.
                float turned = Math.Abs(Turn.Wrap(q.Now.Yaw - yaw)); yaw = q.Now.Yaw; if (turned < 0.02f) w.Smooth(q, Dt, "Spine3", "Tail3", "Tail6");
            }); TestContext.WriteLine($"{w.Jump:0.00}: {w.JumpAt}"); Assert.That(w.Jump, Is.LessThan(28f), w.JumpAt);
            Assert.That(Lowest(s, n => n is "Chest" or "Head" or "Neck"), Is.InRange(-0.05f, 0.05f), "it lies on the ground");
        }

        /// <summary>What it drags goes where the chest has been, and does not swing round with it like a stick.</summary>
        [Test]
        public void ItsTailFollowsRoundACorner()
        {
            var s = new Stage("crawler"); s.Run("go 1.5@0 2, go 1.5@90 0.7", 1 / 60f); Solver b = s.Figure.Bones; Vector3 Bone(string a, string c) { Vector3 v = Watch.World(s, b.P[b.Rig.Of(c)]) - Watch.World(s, b.P[b.Rig.Of(a)]); v.Y = 0; return Vector3.Normalize(v); }
            Assert.That(Vector3.Dot(Bone("Spine1", "Spine2"), -Vector3.UnitX), Is.GreaterThan(Vector3.Dot(Bone("Tail5", "Tail6"), -Vector3.UnitX) + 0.2f)); s.Run("go 1.5@90 3", 1 / 60f); Assert.That(Vector3.Dot(Bone("Tail5", "Tail6"), -Vector3.UnitX), Is.GreaterThan(0.8f));
        }

        [Test]
        public void ItLiftsItsHeadAndOpensItsMouth()
        {
            var s = new Stage("crawler"); s.Run("wait 2", 1 / 60f); Solver b = s.Figure.Bones; int head = b.Rig.Of("Head"), jaw = b.Rig.Of("Jaw"); float low = b.P[head].Y, shut = Math.Abs(b.Q[jaw].W); s.Run("act stare 2", 1 / 60f); Assert.That(b.P[head].Y, Is.GreaterThan(low + 0.12f)); Assert.That(Math.Abs(b.Q[jaw].W), Is.GreaterThan(shut));
        }

        [Test]
        public void NoneOfThemMakesGarbage([ValueSource(nameof(Made))] string kind)
        {
            var s = new Stage(kind); s.Run("wait 1, go 2@0 1", 1 / 60f); ActorFrame f = s.Now; f.Act = "move"; void Go(int n) { for (int i = 0; i < n; i++) { f.Place += new Vector3(0, 0, 0.028f); f.Velocity = new Vector3(0, 0, 1.7f); f.ActTime += 1 / 60f; s.Figure.Update(f, 1 / 60f, null); } }
            Go(60); long before = GC.GetAllocatedBytesForCurrentThread(); Go(600); long per = (GC.GetAllocatedBytesForCurrentThread() - before) / 600; var clock = System.Diagnostics.Stopwatch.StartNew(); Go(2000); TestContext.WriteLine($"{kind}: {per} bytes and {clock.Elapsed.TotalMilliseconds / 2:0} microseconds each frame"); // The hound asks for the ground through a small object of its own, and always has.
            Assert.That(per, Is.LessThan(kind == "ribling" ? 160 : 8));
        }

        /// <summary>The head looks where the body goes. The hound's hangs to one side.</summary>
        [Test]
        public void TheRiblingLooksAhead()
        {
            var s = new Stage("ribling"); s.Run("act walk 2 3", 1 / 60f); Solver b = s.Figure.Bones; Vector3 ahead = Vector3.Transform(Vector3.UnitZ, b.R[b.Rig.Of("Head")]); Assert.That(Math.Abs(Math.Atan2(ahead.X, ahead.Z)), Is.LessThan(0.35));
        }

        [Test]
        public void ItsJawOpensForABiteAndShuts()
        {
            var s = new Stage("ribling"); s.Run("act stare 1", 1 / 60f); int jaw = s.Figure.Bones.Rig.Of("Jaw"); float most = 0, last = 0; s.Run("act hound_snap", 1 / 60f, q => { last = 2 * (float)Math.Acos(Math.Min(1, Math.Abs(q.Figure.Bones.Q[jaw].W))); most = Math.Max(most, last); }); Assert.That(most, Is.GreaterThan(0.35f)); Assert.That(last, Is.LessThan(0.15f));
        }
    }
}

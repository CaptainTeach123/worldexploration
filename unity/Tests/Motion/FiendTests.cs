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
    public class FiendTests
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
            Skeleton k = Library.Rigs[kind]; Assert.That(k.Height, Is.InRange(1.0f, 2.1f)); Assert.That(k.Hull, Is.Not.Empty); Assert.That(k.Of("Head"), Is.GreaterThan(0)); Assert.That(k.Joints.Length, Is.LessThan(100));
        }

        /// <summary>The hound's motion looks its bones up by name, and the clips by their order.</summary>
        [Test]
        public void TheRiblingHasTheBonesOfTheHound()
        {
            Skeleton hound = Library.Rigs["hound"], own = Library.Rigs["ribling"]; Assert.That(own.Joints.Take(hound.Joints.Length).Select(j => (j.Name, j.Parent)), Is.EqualTo(hound.Joints.Select(j => (j.Name, j.Parent))));
            foreach (Joint j in own.Joints) { Assert.That(j.Rotation.W, Is.EqualTo(1).Within(1e-5f), j.Name); if (j.Name.EndsWith("L")) Assert.That(j.Position.X, Is.LessThan(0), j.Name); if (j.Name.EndsWith("R")) Assert.That(j.Position.X, Is.GreaterThan(0), j.Name); }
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

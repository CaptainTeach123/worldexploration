using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class FeetTests
    {
        [TestCase("go 1.7@0 4")] [TestCase("go 3.4@0 4")] [TestCase("go 5.7@0 4")] [TestCase("go 0.7@0 4")] [TestCase("go 2.4@0 4")] [TestCase("go 4.4@0 4")]
        [TestCase("wait 0.6, go 3.4@0 0.8, wait 0.8, go 3.4@120 0.7, wait 1")] [TestCase("wait 0.5, go 1.7@0 1, go 5.7@0 1.5, go 1.7@0 1, wait 1")] [TestCase("wait 0.5, face 90, wait 1, face -100, wait 1.5")]
        [TestCase("face 0, strafe 1.7@90 2, strafe 1.7@-90 2")] [TestCase("face 0, strafe 1.7@180 2, strafe 1.7@135 2")] [TestCase("face 0, strafe 1.5@0 1, strafe 1.5@45 1, strafe 1.5@90 1, strafe 1.5@135 1, strafe 1.5@180 1, strafe 1.5@-135 1, strafe 1.5@-90 1, strafe 1.5@-45 1")]
        public void PlantedFeetStandStill(string script)
        {
            foreach (string kind in new[] { "soldier", "merchant", "farmer", "cook", "professor", "hunter", "veteran", "townsman", "townswoman", "guard" }) foreach (float fps in new[] { 30f, 60f, 144f })
            {
                var stage = new Stage(kind); var w = new Watch(); stage.Run(script, 1 / fps, w.Feet);
                Assert.That(w.Slide, Is.LessThan(0.046f), $"{kind} at {fps}: slides, {w.SlideAt}"); Assert.That(w.Float, Is.LessThan(0.042f), $"{kind} at {fps}: floats, {w.FloatAt}");
            }
        }

        [TestCase(0.3f)] [TestCase(-0.3f)]
        public void FeetFollowASlope(float slope)
        {
            var hill = new Hill { Slope = slope }; var stage = new Stage("soldier", null, 1, hill); var w = new Watch(); float worst = 0; string at = "";
            stage.Run("wait 1, go 1.7@0 2, go 3.4@0 2, wait 1", 1 / 60f, s =>
            {
                w.Feet(s); var h = (Humanoid)s.Figure; if (s.Time < 0.5f) return; foreach (Feet.Foot f in new[] { h.Feet.Left, h.Feet.Right }) if (f.Planted && f.Step >= 1 && f.Contact > 0.97f)
                {
                    // The sole follows the hill under its own foot.
                    float own = h.Feet.Sole(f), z = Watch.World(s, h.Bones.P[h.Bones.Rig.Of(f == h.Feet.Left ? "LeftToeBase" : "RightToeBase")]).Z, want = hill.Height(0, z, 0) - s.Now.Place.Y, off = System.Math.Abs(own - want); if (off > worst) { worst = off; at = $"{s.Now.Act} {s.Time:0.00}"; }
                }
            });
            Assert.That(worst, Is.LessThan(0.09f), at); Assert.That(w.Slide, Is.LessThan(0.05f), w.SlideAt);
        }

        [TestCase("warden", "go 2.3@0 5")] [TestCase("saint", "go 2@0 5")] [TestCase("warden", "face 0, strafe 1.4@90 4")] [TestCase("saint", "face 0, strafe 1.2@90 4")]
        public void HeavyBeastsStandOnTheirFeet(string kind, string script)
        {
            var stage = new Stage(kind); var w = new Watch(); stage.Run(script, 1 / 60f, w.Feet); Assert.That(w.Slide / stage.Figure.Bones.Rig.Height, Is.LessThan(0.03f), w.SlideAt);
        }
    }
}

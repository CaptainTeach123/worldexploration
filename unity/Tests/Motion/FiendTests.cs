using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>How demons move, answer a blow and die, on the bodies that they have now.</summary>
    public sealed class FiendTests
    {
        private const float Dt = 1 / 60f;
        private static readonly string[] Kinds = Names.Fiends.All.Select(k => k.Name()).ToArray();
        private static int DeathsOf(string kind) => kind == "reeve" ? 2 : kind == "murmur" ? 7 : 4;
        private static Vector3[] Pose(Stage s) => s.Figure.Bones.P.Take(s.Figure.Bones.Core).ToArray();
        private static float Apart(Vector3[] a, Vector3[] b) => a.Zip(b, (x, y) => (x - y).Length()).Max();

        [Test]
        public void EveryDemonHasABodyNowAndTakesItsOwnWhenThereIsOne()
        {
            foreach (string k in Kinds)
            {
                Assert.That(FiendForm.Is(k), k);
                for (int look = 0; look < 6; look++)
                {
                    string body = FiendForm.Of(k).Body(look, Library.Rigs.ContainsKey, out bool isOwn);
                    Assert.That(Library.Rigs, Does.ContainKey(body)); if (!isOwn) Assert.That(FiendForm.TryEyes(body, out _), $"{body} has no eyes");
                    Assert.That(FiendForm.Of(k).Body(look, n => n == k, out isOwn), Is.EqualTo(k)); Assert.That(isOwn);
                }
            }
        }

        /// <summary>Riblings and shades wear their own bodies, both shades are about, and what is drawn is as large as what the rules push about.</summary>
        [Test]
        public void TheSmallOnesWearTheirOwnBodies()
        {
            var worn = new HashSet<string>();
            foreach (string k in new[] { "ribling", "murmur" }) for (int id = 0; id < 8; id++)
            {
                FiendForm form = FiendForm.Of(k); string body = form.Body(id, Library.Rigs.ContainsKey, out bool isOwn); worn.Add(body); Assert.That(isOwn, body); Assert.That(FiendForm.TryEyes(body, out _), body);
                Names.Fiends.TryParse(k, out FiendKind kind); FiendNature n = FiendNature.Of(kind); Skeleton rig = Library.Rigs[body]; Assert.That(rig.Height * form.OwnSize / n.Height, Is.InRange(0.95, 1.3), body);
                float side = 0; Solver b = Library.Make(k, id).Bones; foreach ((int joint, Vector3 at) in rig.Hull) if (rig.Joints[joint].Name is "Chest" or "Pelvis" or "Spine" or "Hips" or "Spine01" or "Spine02") side = Math.Max(side, Math.Abs((rig.Joints[joint].Position + at).X) * form.OwnSize); Assert.That(side, Is.LessThan(n.Radius + 0.02), body);
            }
            Assert.That(worn, Is.EquivalentTo(new[] { "ribling", "murmur_shroud", "murmur_drowned" }));
        }

        /// <summary>Every act that the rules send has something of its own, or is a way of walking.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void EveryBlowIsLargeAndLandsOnTime(string kind)
        {
            Names.Fiends.TryParse(kind, out FiendKind k);
            foreach (Move m in FiendMoves.Of(k))
            {
                var s = new Stage(kind, null, 0); s.Run("act still 0.5", Dt); Vector3[] before = Pose(s);
                Vector3 times = BeastTimes.Of(m.Id);
                Assert.That((times.X, times.Y, times.Z), Is.EqualTo(((float)m.Windup, (float)m.Active, (float)m.Recover)), m.Id + " has other times in the table of motions");
                float most = 0; s.Run($"act {m.Id} {m.Windup}", Dt, q => most = Math.Max(most, Apart(before, Pose(q))));
                Assert.That(most / s.Figure.Bones.Rig.Height, Is.GreaterThan(0.1f), m.Id);
            }
        }

        [Test]
        public void TheyStandTrulyStill()
        {
            foreach ((string kind, string act) in new[] { ("ribling", "still"), ("ribling", "stare"), ("murmur", "still"), ("murmur", "stare") })
            {
                var s = new Stage(kind, null, 0); s.Run($"act {act} 1.5", Dt); Vector3[] before = Pose(s);
                float most = 0; s.Run($"act {act} 3", Dt, q => most = Math.Max(most, Apart(before, Pose(q))));
                Assert.That(most, Is.LessThan(0.012f), $"{kind} {act}");
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void ALightBlowIsAnsweredFromTheSideItCameFrom(string kind)
        {
            var ways = new List<Vector3>();
            for (int side = 0; side < 4; side++)
            {
                var s = new Stage(kind, null, 0); s.Run("act still 0.8", Dt); int head = s.Figure.Bones.Rig.Of("Head"); Vector3 before = s.Figure.Bones.P[head];
                Vector3 most = Vector3.Zero; int first = -1, n = 0;
                s.Figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw(side * Turn.Pi / 2 + s.Now.Yaw)), 0.6f);
                s.Run("act still 0.4", Dt, q => { n++; Vector3 d = q.Figure.Bones.P[head] - before; if (first < 0 && d.Length() > 0.008f) first = n; if (d.Length() > most.Length()) most = d; });
                Assert.That(most.Length() / s.Figure.Bones.Rig.Height, Is.GreaterThan(kind == "reeve" ? 0.015f : 0.025f), $"{kind} from side {side}"); Assert.That(first, Is.InRange(1, 4), "in the frame in which it lands, or hardly later");
                ways.Add(Vector3.Normalize(most));
            }
            Assert.That(Vector3.Dot(ways[0], ways[2]), Is.LessThan(0.3f), $"{kind}: from ahead and from behind"); Assert.That(Vector3.Dot(ways[1], ways[3]), Is.LessThan(0.3f), $"{kind}: from the left and from the right");
        }

        /// <summary>Struck, thrown and slain from four sides: nothing goes through the ground, nothing jumps, and they end lying down, each in its own way.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void TheyAreThrownAndDieWithoutAJumpAndOnTheGround(string kind)
        {
            var ends = new List<Vector3[]>();
            string[] acts = Enumerable.Range(1, DeathsOf(kind)).Select(i => "dead_" + i).Concat(kind == "reeve" ? new[] { "reel" } : new[] { "thrown", "stumble", "reel" }).Append("burn").ToArray();
            foreach (string act in acts)
            {
                for (int side = 0; side < 4; side++)
                {
                    var s = new Stage(kind, null, 0); var w = new Watch(); Skeleton rig = s.Figure.Bones.Rig;
                    s.Run(side % 2 == 0 ? "act still 0.6" : "act run 0.6 4", Dt, q => w.Smooth(q, Dt, "Head"));
                    s.Figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw(side * Turn.Pi / 2 + s.Now.Yaw)), 0.9f);
                    float low = 9; string which = ""; float seconds = act.StartsWith("dead") ? 3.4f : act == "thrown" ? (kind == "murmur" ? 1.45f : 1.05f) : act == "burn" ? (kind == "reeve" ? 2.6f : 1.6f) : act == "stumble" ? 0.3f : kind == "reeve" ? 2 : 0.5f;
                    s.Run($"act {act} {seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}", Dt, q => { w.Smooth(q, Dt, "Head"); for (int j = 0; j < rig.Joints.Length; j++) { Vector3 p = q.Figure.Bones.P[j]; Assert.That(float.IsFinite(p.X + p.Y + p.Z), act); if (p.Y < low) { low = p.Y; which = rig.Joints[j].Name + " at " + q.Now.ActTime; } } });
                    Assert.That(low / rig.Height, Is.GreaterThan(-0.06f), $"{kind} {act} from side {side}: {which} is {low:F2} m under the ground");
                    // The same limit as for the beasts.
                    Assert.That(w.Jump, Is.LessThan(14), $"{kind} {act} from side {side} jumps: {w.JumpAt}");
                    if (!act.StartsWith("dead")) { s.Run("act still 0.5", Dt, q => w.Smooth(q, Dt, "Head")); Assert.That(w.Jump, Is.LessThan(14), $"{kind} after {act}: {w.JumpAt}"); continue; }
                    float head = s.Figure.Bones.P[rig.Of("Head")].Y;
                    Assert.That(head / rig.Height, Is.LessThan(0.45f), $"{kind} {act} does not lie");
                    if (side == 0) ends.Add(Pose(s));
                }
            }
            // How they lie in the end is what is seen of them the longest. On average every joint is somewhere else.
            for (int i = 0; i < ends.Count; i++) for (int k = 0; k < i; k++)
            {
                float mean = ends[i].Zip(ends[k], (x, y) => (x - y).Length()).Average() / Library.Make(kind, 0).Bones.Rig.Height; TestContext.Out.WriteLine($"{kind} {k + 1} and {i + 1}: {mean:F2}");
                Assert.That(mean, Is.GreaterThan(kind == "ribling" ? 0.3f : 0.04f), $"{kind}: deaths {k + 1} and {i + 1} end alike"); Assert.That(Apart(ends[i], ends[k]) / Library.Make(kind, 0).Bones.Rig.Height, Is.GreaterThan(kind == "ribling" ? 0.6f : 0.06f), $"{kind}: deaths {k + 1} and {i + 1} look alike");
            }
        }

        /// <summary>It falls away from the blow: struck from the left it lies on the other side than struck from the right.</summary>
        [Test]
        public void ARiblingFallsAwayFromTheBlow([Values("thrown", "dead_1", "dead_3", "dead_4")] string act)
        {
            float Lies(int side) { var s = new Stage("ribling", null, 0); s.Run("act still 0.6", Dt); s.Figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw(side * Turn.Pi / 2 + s.Now.Yaw)), 0.9f); s.Run($"act {act} {(act == "thrown" ? "0.5" : "3")}", Dt); Solver b = s.Figure.Bones; return Vector3.Transform(Vector3.UnitY, b.R[b.Rig.Of("Pelvis")]).X; }
            float right = Lies(1), left = Lies(3); Assert.That(left, Is.EqualTo(-right).Within(0.12f)); Assert.That(Math.Abs(right), Is.GreaterThan(act == "dead_3" ? 0.05f : 0.6f));
        }

        /// <summary>
        /// Slain, burnt, struck and thrown again while it lies there. Whatever begins, begins from the ground: neither the head nor
        /// a paw or a hand is anywhere else in the next frame. Metres at the size at which they are drawn. The falls of a shade are
        /// recordings, played fast, in which a hand may well fly further than that later on, so with them only the beginning counts.
        /// </summary>
        [Test]
        public void WhateverBeginsOnTheGroundBeginsFromThere([Values("ribling", "murmur")] string kind, [Values(0.25f, 0.35f, 0.6f, 0.9f)] float lies, [Values(0, 1, 2, 3)] int side)
        {
            string[] ends = kind == "ribling" ? new[] { "Head", "Pelvis", "ForePawL", "ForePawR", "HindPawL", "HindPawR" } : new[] { "Head", "Hips", "LeftHand", "RightHand", "LeftFoot", "RightFoot" };
            foreach (string act in new[] { "dead_1", "dead_2", "dead_3", "dead_4", "thrown", "reel", "burn" })
            {
                var s = new Stage(kind, null, side); Skeleton rig = s.Figure.Bones.Rig; float size = FiendForm.Of(kind).OwnSize, most = 0; string when = ""; Vector3 from = Vector3.Transform(Vector3.UnitZ, Turn.Yaw(side * Turn.Pi / 2));
                s.Run("act still 0.6", Dt); s.Figure.Hurt(from, 0.9f);
                Vector3[] was = null!; int own = 0; string before = "";
                void See(Stage q) { Vector3[] now = ends.Select(e => Watch.World(q, q.Figure.Bones.P[rig.Of(e)])).ToArray(); own = q.Now.Act == before ? own + 1 : 0; before = q.Now.Act; if (was != null) for (int i = 0; i < now.Length; i++) if ((now[i] - was[i]).Length() * size is float d && d > most && q.Now.Act != "still" && (kind == "ribling" || own < 12)) { most = d; when = $"{ends[i]} {q.Now.Act} {q.Now.ActTime:0.00}"; } was = now; }
                s.Run($"act thrown {lies.ToString(System.Globalization.CultureInfo.InvariantCulture)}", Dt, See); float throws = most; string at = when; most = 0;
                // The same act begins again, as when it is thrown twice.
                if (act != "thrown") { s.Figure.Hurt(-from, 0.9f); s.Run($"act {act} 1.2", Dt, See); } else { s.Figure.Hurt(-from, 0.9f); s.Run("act thrown 1", Dt, See); }
                TestContext.Out.WriteLine($"{act}: {most * 100:F0} cm a frame, {when}; the throw itself {throws * 100:F0}, {at}");
                Assert.That(most, Is.LessThan(0.3f), $"{kind}, {act} after {lies} s on the ground, from side {side}: {when}");
            }
        }

        /// <summary>The next to die takes another number (FiendShow.DeathOf), and another number is another death, from every side and by light and heavy blows.</summary>
        [Test]
        public void NoTwoShadesInARowDieAlike([Values(0, 1, 2, 3)] int side, [Values(0.5f, 0.95f)] float strength)
        {
            var falls = new List<string>();
            for (int d = 1; d <= 7; d++) { var s = new Stage("murmur", null, 0); s.Run("act still 0.5", Dt); s.Figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw(side * Turn.Pi / 2 + s.Now.Yaw)), strength); s.Run($"act dead_{d} 0.3", Dt); falls.Add(((Humanoid)s.Figure).Playing.Name); }
            Assert.That(falls, Is.Unique);
        }

        /// <summary>Under a third of its strength a small one sinks over one leg as it goes. Its feet stay on the ground.</summary>
        [TestCase("ribling")] [TestCase("murmur")]
        public void WhoeverIsNearlyDoneForLimps(string kind)
        {
            (float Sinks, float Low) Walk(float health)
            {
                var s = new Stage(kind, null, 0); s.Run("act run 0.5 1.6", Dt); ActorFrame f = s.Now; f.Act = "run"; f.Velocity = new Vector3(0, 0, 1.6f); f.Yaw = 0; f.Health = health; s.Now = f;
                Solver b = s.Figure.Bones; float high = -9, down = 9, low = 9;
                for (int i = 0; i < 300; i++)
                {
                    f.Place += f.Velocity * Dt; f.ActTime += Dt; s.Figure.Update(f, Dt, null); if (i < 90) continue;
                    high = Math.Max(high, b.P[0].Y); down = Math.Min(down, b.P[0].Y);
                    for (int j = 0; j < b.Core; j++) low = Math.Min(low, b.P[j].Y);
                }
                return ((high - down) / b.Rig.Height, low / b.Rig.Height);
            }
            (float Sinks, float Low) whole = Walk(1), hurt = Walk(0.2f);
            TestContext.Out.WriteLine($"{kind}: whole {whole}, hurt {hurt}");
            Assert.That(hurt.Sinks, Is.GreaterThan(whole.Sinks + 0.02f)); Assert.That(hurt.Low, Is.GreaterThan(-0.03f));
        }

        /// <summary>
        /// Whoever has struck hangs its head, lower than when it stands there, and keeps it so until it is itself again: it does
        /// not stand up between the blow and that, nor while it drags itself along. And nothing jumps, whatever comes next.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void WhoeverHasStruckHangsItsHeadUntilItIsItselfAgain(string kind)
        {
            Names.Fiends.TryParse(kind, out FiendKind k); var c = System.Globalization.CultureInfo.InvariantCulture;
            foreach (Move m in FiendMoves.Of(k)) foreach (float pause in new[] { 1, 0.7f }) foreach (string next in new[] { "act creep 0.6 0.9", "act run 0.6 4", "act press 0.6 0.5", "act reel 0.5", "act stumble 0.3" })
            {
                var s = new Stage(kind, kind == "reeve" ? "crook" : null, 0); var w = new Watch(); int head = s.Figure.Bones.Rig.Of("Head"); string what = $"{m.Id} at {pause}, then {next}";
                float Head() => s.Figure.Bones.P[head].Y; float tall = s.Figure.Bones.Rig.Height;
                s.Run("act still 0.8", Dt); float stands = Head(), least = 99, rises = 0, highest = 0;
                float over = (float)(m.Windup + m.Active + m.Recover * pause);
                s.Run($"act {m.Id} {over.ToString(c)}", Dt, q => { if (q.Now.ActTime < over - 0.45f) return; w.Smooth(q, Dt, "Head"); least = Math.Min(least, Head()); rises = Math.Max(rises, Head() - least); });
                s.Run("act spent 0.7", Dt, q => { w.Smooth(q, Dt, "Head"); least = Math.Min(least, Head()); rises = Math.Max(rises, Head() - least); if (q.Now.ActTime > 0.3f) highest = Math.Max(highest, Head()); });
                s.Run("act spent 0.6 0.9", Dt, q => { w.Smooth(q, Dt, "Head"); w.Feet(q); highest = Math.Max(highest, Head()); });
                Assert.That(rises / tall, Is.LessThan(0.05f), $"{what}: it stands up before it is spent"); Assert.That((stands - highest) / tall, Is.GreaterThan(0.035f), $"{what}: nothing hangs");
                s.Run(next, Dt, q => w.Smooth(q, Dt, "Head")); Assert.That(w.Jump, Is.LessThan(14), $"{what}: {w.JumpAt}"); Assert.That(w.Slide, Is.LessThan(0.02f), $"{what}: {w.SlideAt}");
            }
        }

        /// <summary>They walk while they press, or their feet would slide under whoever is pushed.</summary>
        [Test]
        public void TheirFeetGoAlongWhileTheyPress()
        {
            var s = new Stage("murmur", null, 0); s.Now.Yaw = 0; float moved = 0; Vector3 was = default;
            var f = s.Now; f.Act = "press"; f.Velocity = new Vector3(0, 0, 0.9f);
            int foot = s.Figure.Bones.Rig.Of("LeftFoot");
            for (int i = 0; i < 180; i++) { f.Place += f.Velocity * Dt; f.ActTime += Dt; s.Figure.Update(f, Dt, null); Vector3 p = s.Figure.Bones.P[foot]; if (i > 60) moved = Math.Max(moved, Math.Abs(p.Z - was.Z)); if (i == 60) was = p; }
            Assert.That(moved, Is.GreaterThan(0.15f));
        }

        [Test]
        public void TwelveDieAtOnceWithoutGarbage()
        {
            var all = Enumerable.Range(0, 12).Select(i => new Stage(Kinds[i % 2], null, i)).ToArray();
            foreach (Stage s in all) s.Run("act still 0.5, act dead_1 1, act still 0.2, act dead_2 1, act still 0.2, act dead_3 1, act still 0.2, act dead_4 1, act still 0.3", Dt);
            var frames = all.Select((s, i) => { ActorFrame f = s.Now; f.Act = "dead_" + (1 + i % 4); f.ActTime = 0; return f; }).ToArray();
            for (int i = 0; i < 12; i++) all[i].Figure.Update(frames[i], Dt, null);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 120; t++) for (int i = 0; i < 12; i++) { frames[i].ActTime += Dt; all[i].Figure.Update(frames[i], Dt, null); }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(2048));
        }

        /// <summary>What 24 of them cost, for the budget: bones to be written, and time to work them out.</summary>
        [Test]
        public void WhatTwentyFourOfThemCost()
        {
            var all = Enumerable.Range(0, 24).Select(i => new Stage(i < 14 ? "ribling" : i < 23 ? "murmur" : "reeve", null, i)).ToArray();
            foreach (Stage s in all) s.Run("act run 0.5 4", Dt);
            int bones = all.Sum(s => s.Figure.Bones.Rig.Joints.Length);
            var frames = all.Select(s => { ActorFrame f = s.Now; f.Act = "run"; f.Velocity = new Vector3(0, 0, 4); return f; }).ToArray();
            void Go(int n) { for (int t = 0; t < n; t++) for (int i = 0; i < 24; i++) { frames[i].Place += frames[i].Velocity * Dt; frames[i].ActTime += Dt; all[i].Figure.Update(frames[i], Dt, null); } }
            Go(200); long before = GC.GetAllocatedBytesForCurrentThread(); Go(100); Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(256), "garbage in a frame"); var clock = System.Diagnostics.Stopwatch.StartNew(); Go(300); double ms = clock.Elapsed.TotalMilliseconds / 300;
            TestContext.Out.WriteLine($"{bones} bones, {ms:F2} ms in all for one frame on one core");
            Assert.That(bones, Is.LessThan(1200)); Assert.That(ms, Is.LessThan(6));
        }
    }
}

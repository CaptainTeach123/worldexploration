using System;
using System.Collections.Generic;
using System.Numerics;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class BlowTests
    {
        private static IEnumerable<object[]> Every()
        {
            foreach (string weapon in Arsenal.Weapons) if (weapon != "crook") foreach (string act in new[] { "light1", "light2", "heavy" }) for (int n = 0; n < Arsenal.Variations(weapon, act); n++) yield return new object[] { weapon, act, n };
            yield return new object[] { "rapier", "riposte", 0 };
        }

        private static void Strike(string kind, string weapon, string act, int n, float fps, Action<Stage> each)
        {
            // The number of the variation follows from the seed and the acts before it.
            for (int seed = 0; seed < 4; seed++)
            {
                int hits = 0; var probe = new Stage(kind, weapon, seed); probe.Run($"on alert, wait 0.8, {act}, wait 0.6", 1 / fps, s => { if (((Humanoid)s.Figure).Blow == Arsenal.Of(weapon, act, n)) hits++; }); if (hits == 0) continue;
                new Stage(kind, weapon, seed).Run($"on alert, wait 0.8, {act}, wait 0.6", 1 / fps, each); return;
            }
            Assert.Fail("The variation never came up");
        }

        [TestCaseSource(nameof(Every))]
        public void LandsWhileTheServerCountsIt(string weapon, string act, int n)
        {
            if (weapon == "crossbow") Assert.Pass("A bolt needs no swing");
            Attack a = Arsenal.AttackOf(weapon, act); Grip g = Arsenal.GripOf(weapon)!; float best = 0, at = -1, fastest = 0, fastAt = -1; Vector3 before = default; bool has = false;
            Strike("soldier", weapon, act, n, 240, s =>
            {
                var h = (Humanoid)s.Figure; if (s.Now.Act != act) { has = false; return; } Vector3 tip = h.Weapon.Place + Vector3.Transform(Vector3.UnitY, h.Weapon.Turn) * g.Tip;
                float reach = tip.Z - Math.Abs(tip.X) * 0.5f; if (reach > best) { best = reach; at = s.Now.ActTime; }
                if (has && s.Now.ActTime > a.Windup * 0.6 && s.Now.ActTime < a.Windup + a.Active + 0.08) { float v = (tip - before).Length() * 240; if (v > fastest) { fastest = v; fastAt = s.Now.ActTime; } } before = tip; has = true;
            });
            TestContext.WriteLine($"reach {best:0.00} m at {at:0.000}, fastest {fastest:0.0} m/s at {fastAt:0.000}, window {a.Windup:0.00} to {a.Windup + a.Active:0.00}");
            Assert.That(at, Is.InRange(a.Windup - 0.012, a.Windup + a.Active + 0.012 + (weapon == "spear" ? 0.2 : 0)), "the furthest reach ahead"); Assert.That(best, Is.GreaterThan(0.75 * a.Reach * 0.58), "reach"); Assert.That(fastest, Is.GreaterThan(weapon == "spear" ? 5 : 9), "a blow must whip");
            Assert.That(fastAt, Is.InRange(a.Windup * 0.85, a.Windup + a.Active + 0.045), "the fastest moment");
        }

        [TestCaseSource(nameof(Every))]
        public void WeaponStaysOutsideTheBody(string weapon, string act, int n)
        {
            foreach (string kind in new[] { "soldier", "merchant", "farmer", "cook", "professor", "veteran" }) { var w = new Watch(); Strike(kind, weapon, act, n, 60, s => w.Blade(s, Arsenal.GripOf(weapon)!, kind)); Assert.That(w.Depth, Is.LessThan(0.03f), w.DepthAt); }
        }

        [Test]
        public void WeaponStaysOutsideTheBodyOnTheRoad([Values("sword", "knife", "axe", "spear", "crossbow", "rapier")] string weapon)
        {
            foreach (string kind in new[] { "soldier", "cook", "professor", "veteran" })
            {
                var w = new Watch(); new Stage(kind, weapon).Run("wait 1, go 1.7@0 2, go 5.7@0 2, on alert, go 3.4@90 2, wait 1, block 1, light1, light2, wait 1, face 0, block 0.5, wait 1, off alert, wait 8, go 3.4@0 1", 1 / 60f, s => w.Blade(s, Arsenal.GripOf(weapon)!, kind));
                Assert.That(w.Depth, Is.LessThan(weapon == "crossbow" ? 0.055f : 0.045f), w.DepthAt); // A bow is wide, and goes by the head when it is drawn on the run.
            }
        }

        [Test]
        public void HandsStayOnTheirWeapon()
        {
            float worst = 0; string at = ""; new Stage("soldier", "spear").Run("on alert, wait 1, light1, light2, heavy, wait 1, block 1, go 3.4@0 1, wait 1", 1 / 60f, s =>
            {
                var h = (Humanoid)s.Figure; if (!h.IsInBothHands || s.Time < 1 || s.Now.ActTime < 0.15f || s.Now.Act == "move" && s.Now.Velocity.Length() > 0.5f) return; int j = h.Bones.Rig.Of("LeftHand"); Vector3 palm = h.Bones.At(j, new Vector3(0, 0.047f, 0.016f) * h.Stature), aim = Vector3.Transform(Vector3.UnitY, h.Weapon.Turn), d = palm - h.Weapon.Place; float off = (d - aim * Vector3.Dot(d, aim)).Length(); if (off > worst) { worst = off; at = $"{s.Now.Act} {s.Now.ActTime:0.00}"; }
            });
            Assert.That(worst, Is.LessThan(0.17f), at);
        }
    }
}

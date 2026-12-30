using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The promises that every blow of every beast keeps.</summary>
    public sealed class MoveTests
    {
        [Test]
        public void GiveWarningInProportionAndLeaveAnOpening()
        {
            foreach (CreatureKind k in Names.Creatures.All)
            {
                IReadOnlyList<Move> own = Moves.Of(k);
                Assert.That(own.Count, Is.InRange(6, 7), k.Name());
                Assert.That(own.Count(m => m.Manner == 0 && m.Weight > 0), Is.GreaterThanOrEqualTo(3), k.Name());
                foreach (int manner in new[] { 1, 2 }) Assert.That(own.Any(m => m.Manner == manner), $"{k.Name()} learns nothing in manner {manner}");
            }
            foreach (Move m in Moves.All)
            {
                Assert.That(m.Windup, Is.GreaterThanOrEqualTo(Moves.LeastWarning), m.Id);
                if (m.Damage >= 50) Assert.That(m.Windup, Is.GreaterThanOrEqualTo(1.1), m.Id);
                Assert.That(m.Windup - m.Commit, Is.GreaterThanOrEqualTo(0.3), m.Id);
                Assert.That(m.Recover, Is.GreaterThanOrEqualTo(0.55), m.Id);
                Assert.That(m.Damage, Is.LessThan(100), "nothing kills from full health");
                if (m.Next != null) Assert.That(Moves.TryGet(m.Next, out _), m.Next);
                Assert.That(Regex.IsMatch(m.Id, "^[a-z]+_[a-z]+$") && m.Title.Length > 0 && m.Cue.Name == m.Id + "_tell" && m.Land.Name == m.Id + "_land", m.Id);
                // What cannot be dodged can be escaped on foot, or answered by whoever read the journal.
                if (!m.CanDodge && !m.CanBlock) Assert.That(m.SparesKneeling && m.Shape.Extent / Moving.Sprint < m.Windup - 0.3, m.Id);
            }
        }

        [Test]
        public void StrikeExactlyTheGroundThatIsMarked()
        {
            foreach (Move m in Moves.All)
            {
                var points = m.Shape.Kind == ShapeKind.Falls ? new[] { new GroundPoint(10, 20), new GroundPoint(15, 20) } : null;
                var at = new Mark(10, 20, 0.7, points);
                double reach = m.Shape.Extent + 1;
                int inside = 0, outside = 0;
                for (int i = 0; i < 400; i++)
                {
                    double a = i * 2.399, r = reach * Math.Sqrt((i + 0.5) / 400), x = 10 + Math.Sin(a) * r, z = 20 + Math.Cos(a) * r, first = -1;
                    for (double t = -0.1; t <= m.Lasts + 0.1; t += 0.005)
                        if (m.Shape.Covers(at, t, m.Active, x, z)) { first = t; break; }
                    if (first < 0) { outside++; if (!m.Shape.Runs) Assert.That(m.Shape.Threatens(at, x, z), Is.False, $"{m.Id} is marked where it does not strike"); continue; }
                    inside++;
                    Assert.That(m.Shape.Threatens(at, x, z), $"{m.Id} strikes outside its mark");
                    Assert.That(first, Is.EqualTo(m.Shape.Reaches(at, x, z)).Within(0.02), m.Id);
                }
                Assert.That(inside, Is.GreaterThan(5), m.Id);
                Assert.That(outside, Is.GreaterThan(5), m.Id);
            }
        }

        /// <summary>Health, or breath from a blow that takes no health.</summary>
        private static double Lost(ServerPlayer p, Move m) => m.Damage > 0 ? 100 - p.Health : Stamina.Max - p.Body.Stamina;

        [Test]
        public void LandOnTimeAndNowhereElseInTheGame()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound);
            b.Freeze();
            ServerPlayer p = s.Player(a);
            double x0 = p.Body.X, z0 = p.Body.Z;
            foreach (Move m in Moves.All)
            {
                foreach ((double x, double z, bool struck) in new[] { (x0, z0, true), (x0 + m.Shape.Extent + 0.6, z0, false) })
                {
                    // One that has the player in its middle, seen from the origin.
                    double ahead = m.Shape.Kind == ShapeKind.Circle ? m.Shape.Ahead : m.Shape.Kind == ShapeKind.Ring ? (m.Shape.Inner + m.Shape.Radius) / 2 : m.Shape.Kind == ShapeKind.Falls ? 0 : Math.Min(2, m.Shape.Extent * 0.6);
                    s.Telegraphs.ToList().ForEach(t => ((ICreatureWorld)s).Hush(b));
                    Telegraph blow = ((ICreatureWorld)s).Announce(b, m, x0, z0 - ahead, 0, m.Shape.Kind == ShapeKind.Falls ? new[] { new GroundPoint(x0, z0), new GroundPoint(x0 + 1, z0) } : null);
                    double began = s.Now, hurt = -1;
                    for (int i = 0; i < (m.Windup + m.Lasts + 0.2) * Simulation.TickRate; i++)
                    {
                        Hunt.FaceUp(p, b); p.Body.X = x; p.Body.Z = z; p.LanternLit = true;
                        s.Tick();
                        if (hurt < 0 && Lost(p, m) > 0) hurt = s.Now - began;
                    }
                    Assert.That(hurt >= 0, Is.EqualTo(struck), $"{m.Id} at {x - x0}");
                    if (struck) Assert.That(hurt, Is.GreaterThanOrEqualTo(m.Windup - 1e-6), m.Id);
                    Assert.That(s.Telegraphs, Has.No.Member(blow), "it is over");
                }
            }
        }

        [Test]
        public void CanBeDodgedParriedAndBlockedOnlyWhereTheTableSaysSo()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound, 3);
            b.Freeze();
            ServerPlayer p = s.Player(a);
            double Taken(Move m, ActionId action, double time) { Hunt.FaceUp(p, b, action, time); s.Hit(b, p, m); return Lost(p, m); }
            foreach (Move m in Moves.All)
            {
                double bare = Taken(m, ActionId.Move, 1);
                Assert.That(bare, Is.GreaterThan(0), m.Id);
                Assert.That(Taken(m, ActionId.Dodge, 0.15) == 0, Is.EqualTo(m.CanDodge), m.Id);
                Assert.That(Taken(m, ActionId.Block, 1) < bare * 0.5, Is.EqualTo(m.CanBlock), m.Id);
                Assert.That(Taken(m, ActionId.Block, 0.1) == 0, Is.EqualTo(m.CanBlock && m.CanParry), m.Id);
                b.Freeze();
            }
        }

        [Test]
        public void JudgementPassesOverWhoeverKneelsWithoutALight()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Saint, 3);
            b.Freeze();
            ServerPlayer p = s.Player(a);
            Hunt.FaceUp(p, b); p.LanternLit = false; p.Held = Buttons.Crouch;
            s.Hit(b, p, Moves.Get("saint_judgement"));
            Assert.That(p.Health, Is.EqualTo(100));
            p.LanternLit = true;
            s.Hit(b, p, Moves.Get("saint_judgement"));
            Assert.That(p.Health, Is.LessThan(100));
        }

        [Test]
        public void StopTurningWhenTheyAreCommittedAndAreSentWithEverythingThatIsDrawn()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Warden, 5);
            ServerPlayer p = s.Player(a);
            Move m = Moves.Get("warden_sweep");
            b.States.Go(Fight.Close); b.States.Go(Fight.Act); Fight.Begin(b, m); s.Run(0.1);
            TelegraphState t = a.Snapshot.Telegraphs.Single();
            Assert.That((t.Move, t.By, t.IsSet), Is.EqualTo((m, b.Id, false)));
            Assert.That(t.LandsAtMs - a.Snapshot.TimeMs, Is.InRange(1000, 1200));
            Assert.That(t.Progress(a.Snapshot.TimeMs), Is.InRange(0.03, 0.12));
            Assert.That(a.Find(e => e.Id == b.Id).Animation, Is.EqualTo(m.Id));
            Assert.That(a.Events.OfType<SoundEvent>().Any(e => e.Cue == m.Cue.Name && e.Sound == m.Cue.Like));
            s.Run(m.Commit);
            double yaw = b.Yaw;
            Assert.That(a.Snapshot.Telegraphs.Single().IsSet);
            p.Body.X += 3; s.Run(m.Windup - m.Commit - 0.2);
            Assert.That(b.Yaw, Is.EqualTo(yaw));
        }

        [Test]
        public void EverySoundThatTheRulesMakeIsListed()
        {
            var used = new HashSet<string>();
            string rules = Path.Combine(Fixture.Repository, "unity", "Assets", "LongNight", "Rules");
            foreach (string file in Directory.GetFiles(rules, "*.cs", SearchOption.AllDirectories))
                foreach (Match call in Regex.Matches(File.ReadAllText(file), @"(?:PlaySound|\.Sound)\((.*)"))
                    foreach (Match name in Regex.Matches(call.Groups[1].Value.Split(',')[0], "\"([a-z_]+)\"")) used.Add(name.Groups[1].Value);
            foreach (Move m in Moves.All) { used.Add(m.Cue.Like); used.Add(m.Land.Like); }
            foreach (CreatureKind k in Names.Creatures.All) { used.Add(Species.Of(k).Cry.Like); used.Add(Species.Of(k).HurtCry.Like); foreach (SoundCue c in Omens.Of(k).Sounds) used.Add(c.Like); }
            Assert.That(used, Is.SubsetOf(Sounds.Shared));
            Assert.That(Sounds.Own.Distinct().Count(), Is.EqualTo(Sounds.Own.Count));
            Assert.That(Sounds.Own.Count, Is.EqualTo(Moves.All.Count * 2 + 5 * 2 + 5 * 3 + 5));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>What a player sees, reads and hears of a pack, as far as it can be tried without the engine.</summary>
    public sealed class PackShowTests
    {
        private static string Root()
        {
            string d = TestContext.CurrentContext.TestDirectory;
            while (!Directory.Exists(Path.Combine(d, "tools", "unity"))) d = Path.GetDirectoryName(d)!;
            return d;
        }

        [Test]
        public void TheShadesHaveEnoughToSay()
        {
            foreach (TauntMoment m in Rules.Names.Taunts.All) Assert.That(TauntBook.About(m).Count, Is.GreaterThanOrEqualTo(4), m.ToString());
            foreach (CallingId c in Rules.Names.Callings.All) Assert.That(Rules.Names.Taunts.All.Sum(m => TauntBook.About(m, c).Count), Is.GreaterThanOrEqualTo(3), c.ToString());
            Assert.That(TauntBook.All.Select(l => l.Name), Is.Unique); Assert.That(TauntBook.All.Select(l => l.Words), Is.Unique);
            // Every name says a moment, and nothing takes longer to say than it may.
            foreach ((string name, string words) in TauntBook.All)
            {
                Assert.That(System.Text.RegularExpressions.Regex.IsMatch(name, "^taunt_[a-z]+(_[a-z]+)?_[0-9]$"), name);
                Assert.That(words.Split(' ').Length, Is.LessThanOrEqualTo(15), words); Assert.That(words, Does.Not.Contain("{").And.Not.Contain("|"));
            }
            Assert.That(Rules.Names.Taunts.All.Sum(m => TauntBook.About(m).Count + Rules.Names.Callings.All.Sum(c => TauntBook.About(m, c).Count)), Is.EqualTo(TauntBook.All.Count), "no line has a name that nobody asks for");
        }

        [Test]
        public void TheListAndTheTableSayTheSame()
        {
            string[] list = File.ReadAllLines(Path.Combine(Root(), "tools", "unity", "taunts.txt")).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => string.Join("|", l.Split('|', 2).Select(p => p.Trim()))).ToArray();
            Assert.That(TauntBook.All.Select(l => l.Name + "|" + l.Words), Is.EqualTo(list), "run python tools/unity/taunts.py");
        }

        [Test]
        public void NoLineIsSaidTwiceInANightAndNobodyHearsThatOfAnotherCalling()
        {
            var book = new TauntBook(new Random(3));
            var said = new HashSet<string>();
            for (int i = 0; i < 300; i++)
            {
                TauntMoment m = Rules.Names.Taunts.All[i % Rules.Names.Taunts.All.Count];
                if (!(book.Find(m, CallingId.Cook, true) is TauntLine l)) continue;
                Assert.That(said.Add(l.Name), l.Name);
                foreach (CallingId c in Rules.Names.Callings.All) if (c != CallingId.Cook) Assert.That(l.Name, Does.Not.Contain("_" + c.Name() + "_"));
            }
            Assert.That(said.Any(n => n.Contains("_cook_"))); Assert.That(said.Count, Is.GreaterThan(48), "and in the end everything has been said");
            Assert.That(book.Find(TauntMoment.Rush, CallingId.Cook, true), Is.Null);
            book.Forget(); Assert.That(book.Find(TauntMoment.Rush, CallingId.Cook, false)!.Value.IsMine, Is.False);
        }

        private static PackEvent E(PackDeed d, int pack = 1) => new PackEvent(d, pack, 5, 6, 0, 0);

        [Test]
        public void TheMusicWaitsAndTheSilenceComesAtOnce()
        {
            var p = new PackSense(); var score = new Score(new Random(1));
            double now = 100;
            var heard = new List<(double At, Piece Piece, double Fade)>();
            void Run(double seconds, double nearest)
            {
                for (double end = now + seconds; now < end; now += 0.05)
                {
                    p.Step(nearest, 0.05);
                    if (score.Step(now, new MoodFacts { Place = "road", Night = true, Danger = p.Level, Hush = Math.Max(0.4 * (p.Press == PackPress.Stalked ? 1 : 0), p.Hush) }, out ScoreChange c) && !c.SamePiece) heard.Add((now, c.Piece, c.FadeOut));
                }
            }
            p.Tell(E(PackDeed.Stalk)); Run(12, 10); Assert.That(p.Press, Is.EqualTo(PackPress.Stalked)); Assert.That(heard.Last().Piece, Is.EqualTo(Piece.Dread));
            p.Tell(E(PackDeed.Hush)); double hushed = now; Run(1.2, 10);
            Assert.That(heard.Last().Piece, Is.EqualTo(Piece.None)); Assert.That(heard.Last().Fade, Is.EqualTo(0.15)); Assert.That(p.SinceHush, Is.EqualTo(1.2).Within(0.06)); Assert.That(p.Hush, Is.EqualTo(1));
            p.Tell(E(PackDeed.Rush)); Assert.That(p.Hush, Is.Zero, "and is over when they come"); Run(3, 3);
            Assert.That(p.Level, Is.GreaterThan(0.9)); Assert.That(heard.Last().Piece, Is.EqualTo(Piece.Hunt));
            // One pack goes and another stays.
            p.Tell(E(PackDeed.Stalk, 2)); p.Tell(E(PackDeed.Gone)); Run(0.1, 12); Assert.That(p.Press, Is.EqualTo(PackPress.Stalked));
            p.Tell(E(PackDeed.Burn, 2)); Run(12, 99); Assert.That(p.Press, Is.EqualTo(PackPress.None)); Assert.That(p.Level, Is.LessThan(0.02));
            // Whatever nobody has told the end of is forgotten.
            p.Tell(E(PackDeed.Rush)); Run(20, 99); Assert.That(p.Press, Is.EqualTo(PackPress.None));
        }

        /// <summary>In the middle of a fight with one pack the silence of another is not shown. The eyes stay lit and the music goes on.</summary>
        [Test]
        public void ASecondPackDoesNotFallSilentInTheMiddleOfAFight()
        {
            var p = new PackSense(); p.Step(5, 0.05); p.Tell(E(PackDeed.Rush)); p.Step(5, 0.05);
            p.Tell(E(PackDeed.Hush, 2)); Assert.That(p.Hush, Is.Zero); Assert.That(p.SinceHush, Is.GreaterThan(FiendShow.AllShut)); p.Step(5, 0.05); Assert.That(p.Press, Is.EqualTo(PackPress.Pressed));
            // The first has gone, and then it is heard.
            p.Tell(E(PackDeed.Gone)); p.Tell(E(PackDeed.Hush, 2)); Assert.That(p.Hush, Is.EqualTo(1)); Assert.That(p.SinceHush, Is.Zero);
        }

        /// <summary>
        /// The first pack is slain to the last while a second one stalks, over a real server. From then on the player is stalked
        /// and no longer in a fight, or the second pack would come without any dread.
        /// </summary>
        [Test]
        public void WhoeverSlaysAPackIsStalkedByTheNextAndNotStillInTheFight()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 0); var session = new ClientSession(link, new WorldMap(), new PlainPhysics(new WorldMap())); session.Join("Tester", null, CallingId.Soldier);
            var pack = new PackSense(); session.Happened += e => { if (e is PackEvent p) pack.Tell(p); }; double now = 1;
            void Run(int ticks) { for (int i = 0; i < ticks; i++) { now += Simulation.Step; link.Tick(); session.Update(now, Simulation.Step); foreach (ServerPlayer p in server.Players) p.Health = p.FullHealth; foreach (Pack k in server.Packs) if (k.Mind.Current == PackMind.Stalk) k.Nerve = 0; if (session.Snapshot == null) continue; Targets.NearestFiend(session.Remotes, session.View, 60, out double near); pack.Step(near, Simulation.Step); } }
            Run(40); session.Send(new DevMessage("road", 1240)); session.Send(new DevMessage("night")); Run(20); server.Players[0].PacksMet = 3;
            session.Send(new DevMessage("demons ribling", 3, 4)); Run(20); Assert.That(pack.Press, Is.EqualTo(PackPress.Pressed));
            session.Send(new DevMessage("demons ribling", 4, 14)); Run(2); Pack first = server.Packs[0], second = server.Packs[1]; second.Nerve = 0; second.Mind.Restart(PackMind.Stalk); Run(10); Assert.That(second.Mind.Current, Is.EqualTo(PackMind.Stalk)); Assert.That(pack.Press, Is.EqualTo(PackPress.Pressed), "the first is still here");
            foreach (Fiend f in first.Members.ToArray()) server.Land(f, new Blow { By = server.Players[0], Harm = 999, Weapon = WeaponId.Axe, Stagger = 1, Flags = BlowFlags.First });
            Run(6); Assert.That(server.Packs, Is.EqualTo(new[] { second })); Assert.That(pack.Press, Is.EqualTo(PackPress.Stalked)); Run(150); Assert.That(pack.Level, Is.LessThan(0.55));
        }

        [Test]
        public void AMarkOfADemonBeginsNoFightWithABeast()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 0);
            var session = new ClientSession(link, new WorldMap(), new PlainPhysics(new WorldMap()));
            session.Join("Tester", null, CallingId.Soldier);
            var danger = new Danger(); var pack = new PackSense(); var fell = new List<int>(); int marks = 0;
            session.Happened += e => { if (e is PackEvent p) pack.Tell(p); if (e is BeastEvent b) danger.Tell(b); if (e is FellEvent f) fell.Add(f.Id); };
            double now = 1;
            void Run(int ticks) { for (int i = 0; i < ticks; i++) { now += Simulation.Step; link.Tick(); session.Update(now, Simulation.Step); if (session.Snapshot == null) continue; if (server.Players.Count > 0) server.Players[0].Health = 100; marks += session.Snapshot.Telegraphs.Count; Remote? beast = Targets.NearestBeast(session.Remotes, session.View, 90, out double d); danger.Step(d, beast == null ? (CreatureKind?)null : CreatureKind.Hound, 0, session.Snapshot.Telegraphs.Count > 0, session.Snapshot.World.Hush, Simulation.Step); Targets.NearestFiend(session.Remotes, session.View, 60, out double near); pack.Step(near, Simulation.Step); } }
            Run(40); session.Send(new DevMessage("road", 1240)); session.Send(new DevMessage("night")); Run(20); session.Send(new DevMessage("demons ribling", 8, 4)); Run(240);
            Assert.That(marks, Is.GreaterThan(0)); Assert.That(danger.Phase, Is.Zero); Assert.That(danger.Beast, Is.Null); Assert.That(pack.Press, Is.EqualTo(PackPress.Pressed));
            // Two that fall in the same moment are both told of, and are both gone in the next snapshot.
            Fiend[] two = server.Fiends.Take(2).ToArray();
            foreach (Fiend f in two) server.Land(f, new Blow { By = server.Players[0], Harm = 999, Weapon = WeaponId.Axe, Stagger = 1, Flags = BlowFlags.First });
            Run(4); Assert.That(fell, Is.EquivalentTo(two.Select(f => f.Id))); foreach (Fiend f in two) Assert.That(session.Remotes, Does.Not.ContainKey(f.Id));
        }

        [Test]
        public void EyesGoOutOneAfterAnotherAndTogetherOnlyOnce()
        {
            int both = 0, shut = 0, n = 0;
            for (double t = 0; t < 120; t += 0.02) { int dark = Enumerable.Range(400, 8).Count(id => !FiendShow.EyesShine(id, t, 99)); n++; if (dark > 0) shut++; if (dark > 2) both++; }
            Assert.That((double)shut / n, Is.InRange(0.1, 0.5)); Assert.That((double)both / n, Is.LessThan(0.02));
            foreach (int id in Enumerable.Range(400, 8)) { Assert.That(FiendShow.EyesShine(id, 3, 0.2), Is.False); }
            Assert.That(Enumerable.Range(400, 8).Count(id => FiendShow.EyesShine(id, 3, 0.35)), Is.GreaterThan(5));
            Assert.That(FiendShow.IsBodySeen("out", 0.05)); Assert.That(FiendShow.IsBodySeen("out", 0.3), Is.False); Assert.That(FiendShow.IsBodySeen("in", 0));
        }

        [Test]
        public void NoTwoOfAKindDieTheSameWayInARow()
        {
            var random = new Random(4);
            foreach (FiendKind k in Rules.Names.Fiends.All)
            {
                int last = 0; var seen = new HashSet<string>();
                for (int i = 0; i < 300; i++)
                {
                    string act = FiendShow.DeathOf(k, random.Next(2) == 0, random.NextDouble() * 6, random.NextDouble() * 6.28, last, random.Next(1000), out int number);
                    Assert.That(number, Is.Not.EqualTo(last)); Assert.That(act, Is.EqualTo("dead_" + number)); last = number; seen.Add(act);
                }
                Assert.That(seen.Count, Is.EqualTo(FiendShow.DeathsOf(k))); Assert.That(seen.Count, Is.GreaterThanOrEqualTo(k == FiendKind.Reeve ? 2 : 3));
            }
        }
    }
}

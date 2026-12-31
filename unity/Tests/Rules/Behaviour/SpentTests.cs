using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The time in which a demon that has struck can be struck back: that there is one, for every good answer, and from the whole pack.</summary>
    public sealed class SpentTests
    {
        /// <summary>Metres along the road, in the first and in the second step of the depth.</summary>
        private const double First = 250, Second = 1240;
        /// <summary>What a demon is spent for after its recovery, in seconds, before the pause of the depth.</summary>
        private const double Spent = 1.5;

        /// <summary>One demon that goes in to strike, until its blow has landed.</summary>
        private static (GameServer, Bot, ServerPlayer, Fiend, Move) Struck(FiendKind kind, double along, uint seed = 1337)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: along, seed: seed);
            Fiend f = s.Puppets(p, kind, (0, 1.3)).Members[0];
            f.Order = new Order { Gait = Gait.Strike, Prey = p.Id };
            for (int i = 0; i < 20 * 30; i++)
            {
                p.Health = p.FullHealth; s.Tick(a);
                if (f.Blow is Telegraph t && t.HasLanded) return (s, a, p, f, t.Move);
            }
            throw new AssertionException("it never struck");
        }

        [Test]
        public void WhoeverHasStruckStandsDragsItselfAndNeitherLeansNorStrikes([Values(FiendKind.Ribling, FiendKind.Murmur)] FiendKind kind, [Values(First, Second)] double along)
        {
            (GameServer s, Bot a, ServerPlayer p, Fiend f, Move m) = Struck(kind, along);
            double pause = f.Pack.Numbers.Pause, landed = s.Now, stands = m.Active + (m.Recover + Spent * 0.6) * pause, over = m.Active + (m.Recover + Spent) * pause;
            Assert.That(f.Pack.Step, Is.EqualTo(along == First ? 1 : 2));
            f.Order = new Order { Gait = Gait.Run, Prey = p.Id, X = f.X, Z = f.Z + 20 };
            double x = 0, z = 0, went = 0; bool wasSpent = false;
            while (s.Now < landed + over - 0.1)
            {
                double beforeX = f.X, beforeZ = f.Z; s.Tick(a); double since = s.Now - landed;
                if (since < m.Active + 0.05) { x = f.X; z = f.Z; continue; }
                if (since < stands - 0.05) Assert.That(GameMath.Distance(x, z, f.X, f.Z), Is.LessThan(0.1), $"it travels after {since:F2} s");
                else went += GameMath.Distance(beforeX, beforeZ, f.X, f.Z);
                // The act changes with its next step.
                if (f.IsFree) { Assert.That(f.IsSpent); if (wasSpent) Assert.That(f.Animation, Is.EqualTo("spent")); wasSpent = true; }
                Assert.That(f.Speed, Is.LessThan(f.Nature.Creep), "slower than it creeps");
            }
            Assert.That(wasSpent); Assert.That(went, Is.GreaterThan(0.1), "in the end it drags itself along");
            s.Run(0.4); Assert.That(f.IsSpent, Is.False); Assert.That(f.Animation, Is.EqualTo("run"), "and then it is itself again");
        }

        [Test]
        public void SomebodySpentLeansOnNobodyWhateverItIsTold()
        {
            (GameServer s, Bot a, ServerPlayer p, Fiend f, Move m) = Struck(FiendKind.Ribling, Second);
            double landed = s.Now, over = m.Active + (m.Recover + Spent) * f.Pack.Numbers.Pause;
            f.Order = new Order { Gait = Gait.Press, Prey = p.Id };
            while (s.Now < landed + over - 0.1) { p.Health = p.FullHealth; s.Tick(a); Assert.That(f.Presses, Is.False); }
            for (int i = 0; i < 60 && !f.Presses; i++) s.Tick(a);
            Assert.That(f.Presses);
        }

        /// <summary>A parry and a quick stroke are the best answers. Neither may wake it sooner than doing nothing.</summary>
        [Test]
        public void NoGoodAnswerWakesItSooner([Values(FiendKind.Ribling, FiendKind.Murmur)] FiendKind kind, [Values(First, Second)] double along, [Values("left", "parried", "cut", "thrown")] string how)
        {
            for (uint seed = 1; seed <= 6; seed++)
            {
                (GameServer s, Bot a, ServerPlayer p, Fiend f, Move m) = Struck(kind, along, seed * 101);
                f.PutAt(f.X, f.Z, f.Yaw, 100); double landed = s.Now, over = m.Active + (m.Recover + Spent) * f.Pack.Numbers.Pause; bool isCut = false;
                if (how == "parried") Assert.That(((IFoe)f).Break(p));
                Assert.That(s.Turns.On(p.Id), Is.EqualTo(1), "it keeps its turn");
                Telegraph? first = s.Telegraphs.FirstOrDefault(t => !t.HasLanded);
                while (first == null && s.Now < landed + 12)
                {
                    p.Health = p.FullHealth;
                    if (!isCut && how is "cut" or "thrown" && s.Now >= landed + 0.4) { isCut = true; s.Land(f, new Blow { By = p, Harm = how == "cut" ? 33 : 45, Weapon = WeaponId.Knife, Stagger = how == "cut" ? 0.2 : 1, Flags = BlowFlags.First }); }
                    s.Tick(a); first = s.Telegraphs.FirstOrDefault(t => !t.HasLanded && t.By == f.Id);
                }
                Assert.That(first, Is.Not.Null, "it strikes again some time"); Assert.That(s.Now - landed, Is.GreaterThanOrEqualTo(over - 0.05), $"{kind} {how}");
            }
        }

        /// <summary>
        /// A whole pack with a mind of its own at somebody alone. In the first two steps the next blow lands no sooner than two
        /// light strokes with the slowest weapon take, and yet they come. Measured before: 1.4 s, and every second one after 0.75.
        /// </summary>
        [Test]
        public void BetweenTwoBlowsThereIsTimeForTwoStrokes([Values("ribling", "murmur")] string kind, [Values(First, Second)] double along)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: along);
            a.Dev("demons " + kind, 6, 5); s.Tick(a); Pack k = s.Packs.Last(); k.IsRelentless = true;
            var landings = new List<double>(); var seen = new HashSet<int>(); double leaning = 0;
            for (int i = 0; i < 60 * 30; i++)
            {
                p.Health = p.FullHealth; p.Body.Stamina = 100; s.Tick(a, i * 0.02);
                foreach (Telegraph t in s.Telegraphs) if (t.HasLanded && seen.Add(t.Id)) landings.Add(t.LandsAt);
                foreach (Fiend f in k.Members) { if (f.Presses) leaning += Simulation.Step; if (f.IsSpent) Assert.That(f.Order.Gait, Is.Not.EqualTo(Gait.Press), "whoever is spent takes up no place of those who lean"); }
            }
            double[] gaps = landings.Zip(landings.Skip(1), (x, y) => y - x).OrderBy(x => x).ToArray();
            TestContext.Out.WriteLine($"{landings.Count} blows in a minute, {gaps[0]:F2} s from one to the next at least, {gaps[gaps.Length / 2]:F2} in the middle, {leaning / 60:F2} lean at once");
            Assert.That(gaps[0], Is.GreaterThan(Turns.Keeps * k.Numbers.Pause + 0.7)); Assert.That(gaps[0], Is.GreaterThan(2));
            Assert.That(landings.Count, Is.GreaterThan(16), "they are not harmless"); Assert.That(leaning / 60, Is.GreaterThan(0.8), "and they push");
        }

        /// <summary>
        /// Eight at once in the third step of the depth, 60 fights each. With a weapon alone the Professor is worse off than
        /// the cook. Her shadow feeds on all of them, however many, and with it she is better off. The owner wants both.
        /// </summary>
        [TestCase("ribling"), TestCase("murmur")]
        public void TheProfessorIsTheWeakestWithWeaponsAndStrongAsHerShadow(string kind)
        {
            var her = Ring.Fights(kind, 8, 3, CallingId.Professor, 60); var arm = Ring.Fights(kind, 8, 3, CallingId.Professor, 60, onlyWeapons: true); var cook = Ring.Fights(kind, 8, 3, CallingId.Cook, 60);
            TestContext.Out.WriteLine($"with her shadow she wins {her.Count(f => f.Won)} and falls in {her.Count(f => f.Fell)}, with weapons alone {arm.Count(f => f.Won)} and {arm.Count(f => f.Fell)}, the cook {cook.Count(f => f.Won)} and {cook.Count(f => f.Fell)}");
            Assert.That(arm.Count(f => f.Won), Is.LessThan(cook.Count(f => f.Won))); Assert.That(her.Count(f => f.Won), Is.GreaterThan(cook.Count(f => f.Won)));
        }

        /// <summary>Two who stand too far apart to hear the same voice, and a third between them who hears both.</summary>
        [Test]
        public void AVoiceWaitsForTheOneThatSomebodyElseStillHears()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Bot b = Bot.Join(s, "B"), c = Bot.Join(s, "C"); b.Dev("road", 1240 + 45); c.Dev("road", 1240 + 90); s.Run(0.2);
            ServerPlayer far = s.Player(c);
            Pack one = s.PackOf(p, FiendKind.Murmur, 0, (0, 6)), two = s.PackOf(far, FiendKind.Murmur, 0, (0, 6));
            foreach (Pack k in new[] { one, two }) k.Mind.Go(Demons.Puppet);
            one.Chosen = p.Id; two.Chosen = far.Id;
            s.Taunts.Mourn(one); s.Taunts.Mourn(two); s.Run(0.1);
            Assert.That(b.Events.OfType<TauntEvent>().Count(), Is.EqualTo(1), "one voice at a time for whoever stands between");
            Assert.That(c.Events.OfType<TauntEvent>(), Is.Empty);
            s.Run(Taunts.LineLasts + Taunts.PauseSwarming); s.Taunts.Mourn(two); s.Run(0.1);
            Assert.That(c.Events.OfType<TauntEvent>().Count(), Is.EqualTo(1), "and then it speaks");
        }
    }
}

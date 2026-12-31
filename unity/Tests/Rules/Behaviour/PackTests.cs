using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The packs of the night: how they rise, think, take turns, are kept off, and end.</summary>
    public sealed class PackTests
    {
        private static readonly int[] Steps = { 1, 2, 3, 4 };

        /// <summary>Everything that has to hold at every moment of a night, watched while bots live through it.</summary>
        private sealed class Watch
        {
            private readonly GameServer _s;
            private readonly Dictionary<int, double> _health = new Dictionary<int, double>(), _staggered = new Dictionary<int, double>();
            private readonly HashSet<int> _known = new HashSet<int>(), _met = new HashSet<int>();
            private readonly Dictionary<int, double> _hushed = new Dictionary<int, double>();
            private readonly HashSet<int> _announced = new HashSet<int>();
            private readonly Dictionary<(int, Move), double> _marks = new Dictionary<(int, Move), double>();
            public int Rushes, Blows, Rose, Harmed;

            public Watch(GameServer s) => _s = s;

            /// <summary>After every tick.</summary>
            public void Look(IEnumerable<GameEvent> heard)
            {
                GameEvent[] events = heard.ToArray();
                Assert.That(_s.FiendCount, Is.LessThanOrEqualTo(PackDirector.MostAlive));
                foreach (Fiend f in _s.Fiends)
                {
                    Assert.That(_s.Map.IsSanctuary(f.X, f.Z), Is.False, "none of them stands on hallowed ground");
                    if (_known.Add(f.Id)) { Rose++; Assert.That(f.Pack.NearestGap(f.X, f.Z), Is.GreaterThan(54), "nothing rises near anybody"); }
                }
                foreach (Telegraph t in _s.Telegraphs)
                {
                    if (!t.IsLocal || !_announced.Add(t.Id)) continue;
                    Blows++;
                    _marks[(t.By, t.Move)] = t.LandsAt;
                    Fiend by = _s.Fiends.First(f => f.Id == t.By);
                    Assert.That(t.LandsAt - _s.Now, Is.GreaterThanOrEqualTo(0.7), "a warning is never short");
                    Assert.That(_s.Now, Is.GreaterThanOrEqualTo(by.Pack.HoldsUntil - 1e-6), "no blow is begun in the silence");
                }
                foreach (ServerPlayer p in _s.Players)
                {
                    var mine = _s.Telegraphs.Where(t => t.IsLocal && !t.HasLanded && _s.Turns.On(p.Id) > 0).ToList();
                    Assert.That(_s.Turns.On(p.Id), Is.LessThanOrEqualTo(Depth.Of(4).Turns + 2 + 2), "turns");
                    _health.TryGetValue(p.Id, out double before);
                    // Nothing but a blow takes health at night, apart from the shadow of a Professor and hunger. Each blow was announced.
                    if (p.IsUp && _health.ContainsKey(p.Id) && p.Health < before - 1e-6 && p.Body.Aura != AuraKind.Shadow && p.Food > 0)
                    {
                        Harmed++;
                        HitEvent? hit = events.OfType<HitEvent>().FirstOrDefault(h => h.Target == p.Id && h.Damage > 0);
                        Assert.That(hit, Is.Not.Null, $"{p.Name} lost {before - p.Health:F1} health without a blow");
                        Assert.That(Moves.TryGet(p.FoeBlow, out Move move) && move.Fiend != null, p.FoeBlow);
                        Assert.That(_marks.TryGetValue((hit!.By, move), out double landed) && _s.Now - landed > -0.001 && _s.Now - landed < 0.5, "and its mark lay there");
                    }
                    _health[p.Id] = p.Health;
                    if (p.StaggeredAt > 0 && _staggered.TryGetValue(p.Id, out double last) && last != p.StaggeredAt) Assert.That(p.StaggeredAt - last, Is.GreaterThanOrEqualTo(Turns.NoSecondStagger), "nobody is kept off balance");
                    _staggered[p.Id] = p.StaggeredAt;
                }
                foreach (PackEvent e in events.OfType<PackEvent>())
                {
                    if (e.Deed == PackDeed.Hush) _hushed[e.Pack] = _s.Now;
                    if (e.Deed != PackDeed.Rush) continue;
                    Rushes++;
                    Assert.That(_hushed.ContainsKey(e.Pack) && _s.Now - _hushed[e.Pack] >= PackMind.HushTime - 0.001, "silence before every rush");
                    Assert.That(_s.Now - _hushed[e.Pack], Is.LessThan(PackMind.HushTime + 0.25));
                    _hushed.Remove(e.Pack);
                }
            }
        }

        /// <summary>A night between bots and packs in one step, with everything watched.</summary>
        private static Watch Live(int step, int players, int seed, Stay stay, Temper temper, out GameServer server, double until = 1)
        {
            var random = new Random(seed);
            var s = server = new GameServer(new WorldMap(), new GameServerOptions { Seed = (uint)seed * 104729, AllowDevCommands = true });
            CallingId[] team = { CallingId.Soldier, CallingId.Farmer, CallingId.Cook, CallingId.Professor };
            var bots = team.Take(players).Select((c, i) => new NightBot(s, $"B{i}", c, temper, random) { Stay = stay }).ToList();
            for (int i = 0; i < 4; i++) s.Tick();
            for (int i = 0; i < bots.Count; i++) { RoadPoint r = s.Map.Terrain.Road.At(Night.PlaceOf(step) - i * 1.6); bots[i].Dev("tp", r.X + i % 2, r.Z); }
            bots[0].Dev("night"); s.Tick();
            foreach (NightBot b in bots) b.Prepare();
            s.Director.FallSilent();
            var watch = new Watch(s);
            while (s.Clock.Phase == DayPhase.Night && s.Clock.Time < until && !bots.TrueForAll(b => b.IsDead))
            {
                s.Tick();
                watch.Look(bots.SelectMany(b => b.Events).Distinct());
                foreach (NightBot b in bots) { b.Events.Clear(); b.Step(); }
            }
            return watch;
        }

        /// <summary>Whole nights in every step, alone and with four, careful and careless, on the road and by a fire.</summary>
        [Test]
        public void HoldToTheirRulesThroughWholeNights()
        {
            int rushes = 0, blows = 0, harmed = 0, nights = 0;
            var gate = new object();
            var cases = (from step in Steps from players in new[] { 1, 4 } from seed in Enumerable.Range(1, 3) select (step, players, seed)).ToList();
            System.Threading.Tasks.Parallel.ForEach(cases, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, c =>
            {
                Watch w = Live(c.step, c.players, c.seed * 10 + c.step, c.seed == 3 ? Stay.Camps : Stay.Walks, c.seed == 2 ? Temper.Careless : Temper.Careful, out GameServer s);
                lock (gate) { rushes += w.Rushes; blows += w.Blows; harmed += w.Harmed; nights++; }
                if (s.Clock.Phase != DayPhase.Day) return;
                // First light.
                double f = s.Now;
                Assert.That(s.Telegraphs.Where(t => t.IsLocal && !t.HasLanded), Is.Empty);
                for (int i = 0; i < 105; i++) { s.Tick(); Assert.That(s.Telegraphs.Where(t => t.IsLocal && !t.HasLanded), Is.Empty); }
                Assert.That(s.FiendCount, Is.Zero, "three and a half seconds after sunrise none is left");
            });
            TestContext.Out.WriteLine($"{nights} nights, {rushes} rushes, {blows} blows, {harmed} of them hurt somebody");
            Assert.That(rushes, Is.GreaterThan(20)); Assert.That(blows, Is.GreaterThan(200)); Assert.That(harmed, Is.GreaterThan(40));
        }

        [Test]
        public void TheSameSeedGivesTheSameNight()
        {
            string Tell(GameServer s) => string.Join(" ", s.Players.Select(p => $"{p.Body.X:R},{p.Body.Z:R},{p.Health:R}")) + string.Join(" ", s.Fiends.Select(f => $"{f.X:R},{f.Z:R},{f.Animation},{f.Health:R}")) + s.PackRandom.State;
            Live(3, 4, 5, Stay.Walks, Temper.Careful, out GameServer a, 0.75); Live(3, 4, 5, Stay.Walks, Temper.Careful, out GameServer b, 0.75);
            Assert.That(Tell(a), Is.EqualTo(Tell(b)));
        }

        [Test]
        public void BodiesGrowWithTheCompanyTheHourAndTheDepth()
        {
            // As section 4.2 of the plan has them: small ones, leaders and packs.
            (int, int, int) Of(int players, int step, int wave) { int b = PackDirector.BudgetOf(players, step, wave); var (l, p) = PackDirector.Divide(b, step); return (b - 3 * l, l, p); }
            Assert.That(Of(1, 1, 0), Is.EqualTo((4, 0, 1))); Assert.That(Of(1, 1, 2), Is.EqualTo((3, 1, 1)));
            Assert.That(Of(2, 2, 1), Is.EqualTo((6, 1, 2))); Assert.That(Of(4, 1, 1), Is.EqualTo((10, 1, 2)));
            Assert.That(Of(4, 2, 2), Is.EqualTo((14, 1, 3))); Assert.That(Of(4, 4, 2), Is.EqualTo((16, 2, 3))); Assert.That(Of(1, 4, 0), Is.EqualTo((3, 1, 1)));
            for (int n = 1; n <= 4; n++) foreach (int step in Steps) for (int w = 0; w < 3; w++) Assert.That(Of(n, step, w).Item1 + Of(n, step, w).Item2, Is.LessThanOrEqualTo(PackDirector.MostAlive));
        }

        [Test]
        public void TwoInFiveAreShadesAndTheKindsHaveTheirNumbers()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: 3500);
            for (int i = 0; i < 3; i++) Bot.Join(s, "B" + i).Dev("road", 3500);
            s.Run(0.3); a.Dev("wave", 2); s.Run(0.2);
            var kinds = s.Fiends.GroupBy(f => f.Kind).ToDictionary(g => g.Key, g => g.Count());
            Assert.That(kinds[FiendKind.Reeve], Is.EqualTo(2));
            Assert.That((double)kinds[FiendKind.Murmur] / (kinds[FiendKind.Murmur] + kinds[FiendKind.Ribling]), Is.EqualTo(0.4).Within(0.13));
            Assert.That(s.Fiends.First(f => f.Kind == FiendKind.Ribling).Health, Is.EqualTo(66).Within(1e-9));
            Assert.That(s.Fiends.First(f => f.Kind == FiendKind.Reeve).Health, Is.EqualTo(300 * 2.6 * 2).Within(1e-9));
            Assert.That(s.Packs.Count, Is.InRange(2, 3));
            Assert.That(s.Packs.Select(k => k.Temper).Distinct().Count(), Is.GreaterThan(1), "never all of one temper");
        }

        // --- Looking, and creeping ---

        [Test]
        public void StandStillWhileTheyAreLookedAtAndNotForEver()
        {
            foreach (int step in Steps)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: Night.PlaceOf(step));
                p.LanternLit = false;
                Pack k = s.Puppets(p, FiendKind.Ribling, (0, 7));
                Fiend f = k.Members[0];
                double stood = 0; bool ended = false;
                for (int i = 0; i < 120; i++)
                {
                    f.Order = new Order { Gait = Gait.Creep, Prey = p.Id, X = p.Body.X + 6, Z = p.Body.Z + 7 };
                    s.Tick(a, 0); if (i < 5) continue;
                    if (f.Speed < 0.05 && !ended) stood += Simulation.Step; else ended = true;
                }
                Assert.That(stood, Is.EqualTo(Depth.Of(step).Stands).Within(0.25), $"in step {step}");
                Assert.That(ended);
            }
            // With the back turned it comes on at once, and with a lit lantern in hand it stands longer.
            double For(double yaw, bool lamp)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                p.LanternLit = lamp; p.Oil = 100;
                Pack k = s.Puppets(p, FiendKind.Ribling, (0, 7));
                double stood = 0;
                for (int i = 0; i < 60; i++) { k.Members[0].Order = new Order { Gait = Gait.Creep, Prey = p.Id, X = p.Body.X + 6, Z = p.Body.Z + 7 }; s.Tick(a, yaw); if (k.Members[0].Speed < 0.05) stood += Simulation.Step; }
                return stood;
            }
            Assert.That(For(Math.PI, false), Is.LessThan(0.2)); Assert.That(For(0, true), Is.GreaterThan(For(0, false) * 1.3).Or.GreaterThan(1.8));
        }

        [Test]
        public void StalkRoundTheBackAndAreSeenToGoInBursts()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: 1240);
            Pack k = s.MakePack(p, PackTemper.Stalkers);
            a.Dev("demons ribling", 5, 12); s.Tick(a);
            Pack pack = s.Packs.Last(); pack.Temper = PackTemper.Stalkers; pack.Mind.Restart(PackMind.Stalk); pack.Nerve = 0;
            int stood = 0, darted = 0, behind = 0, n = 0;
            double nearest = 99;
            for (int i = 0; i < 20 * 30; i++)
            {
                pack.Nerve = Math.Min(pack.Nerve, 0.5); s.Tick(a, 0);
                if (i < 240) continue;
                foreach (Fiend f in pack.Members)
                {
                    n++; if (f.Speed < 0.1) stood++; else if (f.Speed > 5) darted++;
                    if (Math.Abs(GameMath.WrapAngle(GameMath.Heading(f.X - p.Body.X, f.Z - p.Body.Z))) > 1.4) behind++;
                    if (pack.Mind.Current == PackMind.Stalk) nearest = Math.Min(nearest, GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z));
                }
            }
            TestContext.Out.WriteLine($"standing {100 * stood / n}%, darting {100 * darted / n}%, behind {100 * behind / n}%, nearest {nearest:F1} m");
            Assert.That((double)behind / n, Is.GreaterThan(0.7)); Assert.That((double)stood / n, Is.InRange(0.4, 0.95)); Assert.That((double)darted / n, Is.InRange(0.02, 0.4)); Assert.That(nearest, Is.GreaterThan(6));
        }

        [Test]
        public void AShadeGoesOutAndStandsFurtherOnButNeverCloseToAnybody()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Murmur, (0, -8));
            Fiend f = k.Members[0];
            double z = f.Z;
            f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
            Assert.That(f.GoOut(p.Body.X, p.Body.Z), "three metres of the eight");
            Assert.That(f.GoOut(p.Body.X, p.Body.Z), Is.False, "not twice at once");
            s.Run(0.3); Assert.That(((IFoe)f).CanBeStruck, Is.False); Assert.That(f.IsSolid, Is.False);
            s.Run(0.4);
            Assert.That(f.Animation, Is.EqualTo("in")); Assert.That(Math.Abs(f.Z - z), Is.EqualTo(Fiend.OutFar).Within(0.01));
            Assert.That(f.GoOut(p.Body.X, p.Body.Z), Is.False, "it would stand within three metres");
            Assert.That(a.Heard("voice_closer"), "and not behind somebody without a sound");
        }

        // --- What keeps them off ---

        [TestCase(2.0, 7.0), TestCase(1.5, 4.0)]
        public void AFireKeepsThemOffForAsLongAsItIsFed(double wood, double metres)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(CallingId.Farmer);
            p.Pack[ItemId.Wood] = 5; a.Send(new CampMessage()); s.Run(0.2);
            Thing fire = Enumerable.Range(0, s.Things.Count).Select(i => s.Things[i]).First(t => t.IsBurning);
            a.Dev("demons ribling", 6, 11); s.Tick(a);
            Pack k = s.Packs.Last();
            double nearest = 99;
            for (int i = 0; i < 25 * 30; i++) { fire.Fuel = wood * s.Pace.FirePerWood; s.Tick(a, i * 0.01, Buttons.Crouch); foreach (Fiend f in s.Fiends) nearest = Math.Min(nearest, GameMath.Distance(f.X, f.Z, fire.X, fire.Z)); }
            Assert.That(nearest, Is.GreaterThan(metres - 0.15)); Assert.That(p.Health, Is.EqualTo(p.FullHealth));
            if (metres > 5) Assert.That(nearest, Is.LessThan(12), "they go round it");
            // And in the end they go.
            for (int i = 0; i < 60 * 30 && s.FiendCount > 0; i++) { fire.Fuel = wood * s.Pace.FirePerWood; s.Tick(a, i * 0.01, Buttons.Crouch); }
            if (metres > 5) Assert.That(s.FiendCount, Is.Zero);
        }

        [Test]
        public void SaltIsNotCrossedAndASecondShotFromBehindItSendsThemAway()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            p.Pack[ItemId.Salt] = 1; a.Send(new UseMessage(ItemId.Salt)); s.Run(0.2);
            a.Dev("demons ribling", 5, 10); s.Tick(a);
            Pack k = s.Packs.Last();
            double nearest = 99;
            for (int i = 0; i < 8 * 30; i++) { s.Tick(a, i * 0.02); foreach (Fiend f in s.Fiends) nearest = Math.Min(nearest, GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z)); }
            Assert.That(nearest, Is.GreaterThan(4.5));
            void Shot() => s.Land(k.Members[0], new Blow { By = p, Harm = 1, Weapon = WeaponId.Crossbow, Stagger = 0.1, Flags = BlowFlags.First | BlowFlags.Bolt });
            Shot(); s.Run(0.3); Assert.That(k.Mind.Current, Is.Not.EqualTo(PackMind.Leave));
            Shot(); s.Run(0.3); Assert.That(k.Mind.Current, Is.EqualTo(PackMind.Leave));
        }

        [Test]
        public void ABellLiftsEveryHeadAndThenTheyAreDeafToIt()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            p.Pack[ItemId.Bell] = 1;
            a.Dev("demons ribling", 6, 4); s.Run(0.4);
            Pack k = s.Packs.Last();
            double courage = k.Courage;
            Assert.That(s.Offer(p, ItemId.Bell, 26));
            Assert.That(k.Courage, Is.EqualTo(courage - 0.2).Within(1e-9)); Assert.That(k.HoldsUntil, Is.EqualTo(s.Now + 2.5).Within(1e-9));
            int marks = s.Telegraphs.Count;
            s.Run(2.3); Assert.That(s.Telegraphs.Count(t => t.LandsAt - t.Move.Windup > s.Now - 2.2), Is.Zero, "no new blow");
            Assert.That(s.Offer(p, ItemId.Bell, 26), Is.False);
        }

        [Test]
        public void WhoeverStrikesFromHallowedGroundIsLeftAlone()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: 200);
            a.Dev("demons ribling", 4, 9); s.Run(0.2);
            Pack k = s.Packs.Last();
            a.Dev("tp", 0, -112); s.Run(0.2);
            Assert.That(s.Map.IsSanctuary(p.Body.X, p.Body.Z));
            s.Land(k.Members[0], new Blow { By = p, Harm = 999, Weapon = WeaponId.Crossbow, Flags = BlowFlags.First | BlowFlags.Bolt });
            Assert.That((k.Slain, k.SlainBudget), Is.EqualTo((1, 0.0)), "it counts for nothing");
            Assert.That(k.Mind.Current, Is.EqualTo(PackMind.Leave));
        }

        [Test]
        public void TheyDoNotCrossABorderOfTheDepthInwards()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: 452);
            Assert.That(Depth.StepAt(p.Body.X, p.Body.Z), Is.EqualTo(2));
            a.Dev("demons ribling", 5, 7); s.Run(0.2);
            Pack k = s.Packs.Last();
            Assert.That(k.LeastStep, Is.EqualTo(2));
            var states = new HashSet<string>();
            RoadPoint inside = World.Map.Terrain.Road.At(400);
            for (int i = 0; i < 14 * 30; i++)
            {
                double yaw = GameMath.Heading(inside.X - p.Body.X, inside.Z - p.Body.Z); p.Health = 100; p.Body.Stamina = 100;
                bool there = GameMath.Distance(inside.X, inside.Z, p.Body.X, p.Body.Z) < 2;
                s.Tick(a, yaw, there ? 0 : Buttons.Sprint, there ? 0 : Math.Sin(yaw), there ? 0 : Math.Cos(yaw));
                foreach (Fiend f in s.Fiends) Assert.That(Depth.StepAt(f.X, f.Z), Is.GreaterThanOrEqualTo(2));
                states.Add(k.Mind.Current.Name);
            }
            Assert.That(states, Does.Contain("row"), "they stand there side by side and look");
        }

        /// <summary>Whoever was told of a rush is told that it has come to nothing: behind a fire, and when the last of them is slain.</summary>
        [Test]
        public void TheEndOfARushIsToldWhateverEndsIt()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(CallingId.Farmer);
            a.Dev("demons ribling", 5, 11); s.Run(0.5); Pack k = s.Packs.Last();
            PackDeed Last() => a.Events.OfType<PackEvent>().Last(e => e.Pack == k.Id && e.Deed != PackDeed.Chosen).Deed;
            Assert.That(k.Mind.Current, Is.EqualTo(PackMind.Press)); Assert.That(Last(), Is.EqualTo(PackDeed.Rush));
            p.Pack[ItemId.Salt] = 1; a.Send(new UseMessage(ItemId.Salt));
            for (int i = 0; i < 90 && k.Mind.Current == PackMind.Press; i++) { p.Health = p.FullHealth; s.Tick(a); }
            Assert.That(k.Mind.Current, Is.EqualTo(PackMind.Stalk)); s.Run(0.1); Assert.That(Last(), Is.EqualTo(PackDeed.Break));
            foreach (Fiend f in k.Members.ToArray()) s.Land(f, new Blow { By = p, Harm = 999, Weapon = WeaponId.Sword, Stagger = 1, Flags = BlowFlags.First });
            s.Run(0.2); Assert.That(s.Packs, Is.Empty); Assert.That(Last(), Is.EqualTo(PackDeed.Gone)); Assert.That(a.Events.OfType<PackEvent>().Count(e => e.Deed == PackDeed.Gone), Is.EqualTo(1));
        }

        // --- Beginning and end ---

        [Test]
        public void TheFirstPackIsGentleAndKillsNobody()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                GameServer s = new GameServer(new WorldMap(), new GameServerOptions { Seed = (uint)seed, AllowDevCommands = true });
                Bot a = Bot.Join(s, "A", null, seed % 2 == 0 ? CallingId.Professor : CallingId.Cook);
                a.Dev("road", 700); s.Run(0.3); a.Dev("gentle"); s.Run(0.1);
                ServerPlayer p = s.Player(a);
                Assert.That(s.FiendCount, Is.EqualTo(4)); Assert.That(s.Packs[0].IsGentle);
                double least = 1e9;
                for (int i = 0; i < 100 * 30 && s.Packs.Count > 0; i++) { s.Tick(a, 0); least = Math.Min(least, p.Health); }
                Assert.That(least, Is.GreaterThanOrEqualTo(Gentle.Leaves), $"seed {seed}");
                Assert.That(least, Is.LessThan(p.FullHealth), "it does strike");
                Assert.That(p.PacksMet, Is.EqualTo(1)); Assert.That(p.Encounters, Is.Zero, "the first great beast stays gentle");
                Assert.That(a.Events.OfType<CounselEvent>(), Is.Not.Empty);
            }
        }

        [Test]
        public void TheFirstSignOfAGreatBeastSendsThemAway()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            a.Dev("demons ribling", 6, 10); s.Run(0.4);
            a.Dev("summon hound", 0, 30); s.Run(1);
            foreach (Fiend f in s.Fiends) Assert.That(f.Pack.Mind.Current, Is.EqualTo(PackMind.Silent));
            int hits = a.Events.OfType<HitEvent>().Count();
            for (int i = 0; i < 30 * 30 && s.FiendCount > 0; i++) { p.Health = 100; s.Tick(a); }
            Assert.That(s.FiendCount, Is.Zero);
        }

        [Test]
        public void SunriseBurnsThemAndPaysNothing()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            a.Dev("demons ribling", 6, 4); a.Dev("demons reeve", 1, 5); s.Run(1);
            var ends = new List<PackEnd>(); s.PackEnded = ends.Add;
            s.Clock.Time = 0.9999; s.Run(0.2);
            for (int i = 0; i < 200 && s.Clock.Phase != DayPhase.Day; i++) s.Tick();
            if (s.Clock.Phase != DayPhase.Day) { s.Clock.Time = 0.1; s.Tick(); }
            double f0 = s.Now;
            Assert.That(a.Events.OfType<PackEvent>().Any(e => e.Deed == PackDeed.Burn));
            Fiend one = s.Fiends[0];
            s.Land(one, new Blow { By = p, Harm = 999, Weapon = WeaponId.Sword, Flags = BlowFlags.First });
            Assert.That(s.Fiends, Does.Contain(one), "whoever burns cannot be slain any more");
            double health = p.Health;
            for (int i = 0; i < 105; i++) { s.Tick(a); Assert.That(p.Health, Is.GreaterThanOrEqualTo(health)); }
            Assert.That(s.FiendCount, Is.Zero); Assert.That(ends.Select(e => (e.How, e.Slain)), Is.All.EqualTo((PackEnding.Burnt, 0)));
        }

        [Test]
        public void APackThatWasAboutComesAgainAfterTheGameWasClosed()
        {
            var disk = new MemoryPersistence();
            var o = new GameServerOptions { Seed = 5, AllowDevCommands = true, Persistence = disk };
            GameServer s = new GameServer(World.Map, o);
            Bot a = Bot.Join(s, "A"); a.Dev("road", 1240); a.Dev("night"); s.Run(0.5);
            s.Player(a).PacksMet = 3; a.Dev("wave", 2); s.Run(3);
            Assert.That(s.FiendCount, Is.GreaterThan(0));
            int waves = s.Player(a).Waves;
            s.SaveAll();
            GameServer t = new GameServer(World.Map, o);
            t.Restore(disk.LoadWorld());
            Bot b = Bot.Join(t, "A", a.Token);
            ServerPlayer p = t.Player(b);
            Assert.That(p.PacksMet, Is.GreaterThanOrEqualTo(3)); Assert.That(p.Waves, Is.EqualTo(waves - 1)); Assert.That(p.NextWaveAt - t.Now, Is.InRange(15, 21));
            t.Run(26); Assert.That(t.FiendCount, Is.GreaterThan(0));
        }

        // --- Struck ---

        [Test]
        public void AHeavyBlowThrowsThemButTheyCannotBeKeptFromStrikingForEver()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Murmur, (0, 1.3));
            Fiend f = k.Members[0];
            void Heavy() => s.Land(f, new Blow { By = p, Harm = 0.01, Weapon = WeaponId.Sword, Stagger = 1, Flags = BlowFlags.First | BlowFlags.Heavy });
            double last = -9, struck = -9; var gaps = new List<double>(); int landed = 0;
            for (int i = 0; i < 40 * 30; i++)
            {
                f.Order = new Order { Gait = Gait.Strike, Prey = p.Id }; p.Health = 80; p.StaggeredAt = -99;
                if (f.IsWindingUp && s.Now > struck + 1.1) { struck = s.Now; Heavy(); }
                s.Tick(a);
                if (a.Events.OfType<HitEvent>().Count(h => h.Target == p.Id) is int n && n > landed) { landed = n; if (last > 0) gaps.Add(s.Now - last); last = s.Now; }
            }
            Assert.That(landed, Is.GreaterThanOrEqualTo(5), "it still strikes");
            // One round of a Murmur, from warning to warning, takes about four seconds since it is spent after a blow, and two of three may be robbed.
            Assert.That(gaps.Max(), Is.LessThan(14));
        }

        /// <summary>Whoever lies on the ground is shoved along by the next blow. It neither staggers there nor is it thrown again before it gets up.</summary>
        [TestCase(FiendKind.Ribling)] [TestCase(FiendKind.Murmur)]
        public void NothingLiftsThemOffTheGroundToStaggerThem(FiendKind kind)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Fiend f = s.Puppets(p, kind, (0, 1.3)).Members[0]; double full = f.FullHealth;
            void Strike(double share, double stagger) => s.Land(f, new Blow { By = p, Harm = full * share, Weapon = WeaponId.Sword, Stagger = stagger, Flags = BlowFlags.First });
            Strike(0.01, 1); s.Tick(a); Assert.That(f.Animation, Is.EqualTo("thrown")); double began = f.AnimationStart;
            s.Run(0.25); double z = f.Z; Strike(0.2, 0.2); s.Tick(a); Strike(0.25, 0.2); s.Run(0.1);
            Assert.That((f.Animation, f.AnimationStart), Is.EqualTo(("thrown", began)), "two light blows that would make it reel"); Assert.That(f.Z, Is.GreaterThan(z + 0.05), "but it slides");
            Strike(0.01, 1); s.Tick(a); Assert.That(f.AnimationStart, Is.EqualTo(began), "nor is it thrown from there");
            s.Run(kind == FiendKind.Ribling ? 1 : 1.4); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free)); Strike(0.01, 1); s.Tick(a); Assert.That(f.AnimationStart, Is.GreaterThan(began), "it is when it stands again");
        }

        [Test]
        public void EveryBlowIsAnsweredAndALeaderReelsSeldom()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Reeve, (0, 1.5));
            Fiend f = k.Members[0];
            var reeled = new List<double>(); string was = "";
            for (int i = 0; i < 30 * 30; i++)
            {
                f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
                if (i % 24 == 0) s.Land(f, new Blow { By = p, Harm = 0.01, Weapon = WeaponId.Sword, Stagger = 1, Flags = BlowFlags.First | BlowFlags.Heavy });
                s.Tick(a); if (f.Animation == "reel" && was != "reel") reeled.Add(s.Now); was = f.Animation;
            }
            Assert.That(reeled.Count, Is.InRange(2, 5));
            for (int i = 1; i < reeled.Count; i++) Assert.That(reeled[i] - reeled[i - 1], Is.GreaterThan(6));
            // The dead are told of, with the side and the weight.
            Pack r = s.Puppets(p, FiendKind.Ribling, (1, 1));
            s.Land(r.Members[0], new Blow { By = p, Harm = 99, Weapon = WeaponId.Sword, Stagger = 1, Flags = BlowFlags.First | BlowFlags.Heavy }); s.Tick(a);
            FellEvent e = a.Events.OfType<FellEvent>().Single();
            Assert.That((e.By, e.Kind, e.IsHeavy, e.How), Is.EqualTo((p.Id, FiendKind.Ribling, true, HarmKind.Stroke)));
        }

        [Test]
        public void ThePartingThrowsAsideAndAGuardHolds()
        {
            double Aside(bool isGuarded)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                Pack k = s.Puppets(p, FiendKind.Reeve, (0, 5));
                double x = p.Body.X; p.Body.Yaw = 0;
                if (isGuarded) { p.Body.Action = ActionId.Block; p.Body.ActionTime = 1; }
                Move m = Moves.Get("reeve_part");
                s.Strike(k.Members[0], new Telegraph(-1, k.Members[0].Id, m, k.Members[0].X, k.Members[0].Z, Math.PI, s.Now, null));
                Assert.That(p.Health, Is.LessThan(p.FullHealth));
                for (int i = 0; i < 40; i++) s.Tick(a, 0, isGuarded ? Buttons.Block : 0);
                return Math.Abs(p.Body.X - x);
            }
            Assert.That(Aside(false), Is.InRange(3, 5.2)); Assert.That(Aside(true), Is.LessThan(1.8));
        }

        [Test]
        public void AWhisperTakesBreathAndLightAndNoHealth()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            p.LanternLit = true; p.Oil = 100;
            Pack k = s.Puppets(p, FiendKind.Murmur, (0, 1));
            p.Body.Action = ActionId.Heavy; p.Body.ActionTime = 0.1;
            s.Strike(k.Members[0], new Telegraph(-1, k.Members[0].Id, Moves.Get("murmur_whisper"), p.Body.X, p.Body.Z - 1, 0, s.Now, null));
            Assert.That((p.Health, p.Body.Stamina, p.Body.Action), Is.EqualTo((p.FullHealth, p.Calling.Breath - 20, ActionId.Heavy)));
            s.Run(0.1);
            Assert.That(a.Self.IsDim); Assert.That(a.Self.LanternLit); Assert.That(a.Events.OfType<HitEvent>().Single().Result, Is.EqualTo(HitResult.Winded));
            s.Run(8); Assert.That(a.Self.IsDim, Is.False);
        }

        /// <summary>
        /// Two who fight side by side and only look to themselves are walked apart by a pack that presses. One that does not
        /// press leaves them where they are. And two who keep together can do so.
        /// </summary>
        [Test]
        public void APackThatPressesPartsACarelessCompanyAndNotACarefulOne()
        {
            (double Apart, double Distance) Of(double keeps, bool presses)
            {
                var apart = new List<double>(); var far = new List<double>();
                for (int seed = 1; seed <= 60; seed++)
                {
                    var random = new Random(seed);
                    var s = new GameServer(World.Map, new GameServerOptions { Seed = (uint)seed * 31, AllowDevCommands = true });
                    var bots = new[] { CallingId.Soldier, CallingId.Farmer }.Select((c, i) => new NightBot(s, "B" + i, c, Temper.Careful, random) { Stay = Stay.Stands, Keeps = keeps }).ToList();
                    for (int i = 0; i < 4; i++) s.Tick();
                    for (int i = 0; i < 2; i++) { RoadPoint r = s.Map.Terrain.Road.At(1240); bots[i].Dev("tp", r.X + i * 1.5, r.Z); }
                    bots[0].Dev("night"); s.Tick(); bots.ForEach(b => b.Prepare()); s.Director.FallSilent();
                    // They cannot be slain here, or the fight would be over before anybody is anywhere.
                    s.PackOf(s.Players[seed % 2], FiendKind.Ribling, 1e6, Demons.Ring(8, 6)).MayPress = presses;
                    double time = 0, longest = 0;
                    for (int i = 0; i < 20 * 30; i++)
                    {
                        s.Tick(); foreach (NightBot b in bots) b.Step();
                        foreach (ServerPlayer p in s.Players) p.Health = p.FullHealth;
                        double d = s.Players[0].DistanceTo(s.Players[1].Body.X, s.Players[1].Body.Z);
                        longest = Math.Max(longest, d); if (d > 5) time += Simulation.Step;
                    }
                    apart.Add(time); far.Add(longest);
                }
                return (apart.Average(), far.Average());
            }
            var pressed = Of(99, true); var left = Of(99, false); var careful = Of(2.5, true);
            TestContext.Out.WriteLine($"careless: pressed {pressed.Apart:F1} s of 20 further than 5 m and up to {pressed.Distance:F1} m, not pressed {left.Apart:F1} s and {left.Distance:F1} m. Careful and pressed: {careful.Apart:F1} s, {careful.Distance:F1} m");
            Assert.That(pressed.Apart, Is.GreaterThan(left.Apart * 1.5)); Assert.That(careful.Apart, Is.LessThan(pressed.Apart * 0.5));
        }

        // --- Time and memory ---

        /// <summary>24 bodies and four players. The budget is 0.5 ms for all packs, on .NET.</summary>
        /// <summary>The shortcut for finding out what a computer bears: as many as were asked for, from anywhere, at any hour, all at one player, and none that goes away.</summary>
        [TestCase(48, 1240.0)] [TestCase(120, 1240.0)] [TestCase(120, -1.0)]
        public void ASwarmComesAndStays(int count, double along)
        {
            GameServer s = World.Server(isNew: true, hunts: true); Bot a = Bot.Join(s, "A"); if (along > 0) a.Dev("road", along); s.Clock.Time = 0.3; s.Run(0.5); ServerPlayer p = s.Player(a);
            Assert.That(s.FiendCount, Is.Zero); a.Dev("swarm", count); s.Tick();
            Assert.That(s.FiendCount, Is.EqualTo(count)); Assert.That(s.Clock.Phase, Is.EqualTo(DayPhase.Night)); Assert.That(s.Map.IsSanctuary(p.Body.X, p.Body.Z), Is.False);
            foreach (FiendKind k in Names.Fiends.All) Assert.That(s.Fiends.Any(f => f.Kind == k), k.ToString());
            int blows = 0; for (int i = 0; i < 40 * 30; i++) { p.Health = p.FullHealth; s.Tick(a, i * 0.01, Buttons.None, Math.Sin(i * 0.01), Math.Cos(i * 0.01)); blows = Math.Max(blows, s.Turns.Count); }
            Assert.That(s.FiendCount, Is.EqualTo(count)); Assert.That(s.Packs.TrueForAll(k => k.Chosen == p.Id)); Assert.That(blows, Is.InRange(1, 9), "however many there are, few strike at once");
            Assert.That(s.Fiends.Average(f => GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z)), Is.LessThan(12));
            var gaps = new List<double>(); for (int i = 0; i < s.Fiends.Count; i++) for (int k = 0; k < i; k++) if (s.Fiends[i].IsSolid && s.Fiends[k].IsSolid) gaps.Add(GameMath.Distance(s.Fiends[i].X, s.Fiends[i].Z, s.Fiends[k].X, s.Fiends[k].Z) / (s.Fiends[i].Nature.Radius + s.Fiends[k].Nature.Radius)); gaps.Sort(); TestContext.Out.WriteLine($"{count}: of touching, nearest {gaps[0]:F2}, tenth {gaps[9]:F2}, hundredth {gaps[99]:F2}, under a half {gaps.Count(g => g < 0.5)}");
            Assert.That(gaps.Count(g => g < 0.5), Is.LessThanOrEqualTo(count / 24), "more than a few that are pushed into one another at this moment"); Assert.That(gaps[count / 4], Is.GreaterThan(0.9));
            // Sent away in the middle of a blow, whichever it is.
            for (int i = 0; i < 300 && !s.Fiends.Any(f => f.IsWindingUp); i++) { p.Health = p.FullHealth; s.Tick(); } Assert.That(s.Fiends.Any(f => f.IsWindingUp)); a.Dev("peace"); s.Run(0.2); Assert.That(s.FiendCount, Is.Zero);
        }

        /// <summary>Those who touch a player are always counted, however many there are.</summary>
        [Test]
        public void ACrowdThatIsTooLargeSaysSo()
        {
            var c = new Crowd(); for (int i = 0; i < 48; i++) c.Add(new Bulk { Id = 100 - i }); Assert.That(c.IsTooMuch, Is.False); Assert.That(c[0].Id, Is.EqualTo(53));
            c.Add(new Bulk { Id = 1 }); Assert.That(c.IsTooMuch); Assert.That(c.Count, Is.EqualTo(48)); c.Clear(); Assert.That(c.IsTooMuch, Is.False);
        }

        /// <summary>Under a third of its strength a hunter goes in first, and those of another temper leave it to the others.</summary>
        [TestCase(true)] [TestCase(false)]
        public void WhoeverIsBadlyHurtIsBolderOrMoreCarefulByTheTemperOfThePack(bool goesIn)
        {
            PackTemper temper = goesIn ? PackTemper.Hunters : PackTemper.Stalkers; int hurt = 0, blows = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road(seed: seed); Pack k = s.PackOf(p, FiendKind.Ribling, 0, Demons.Ring(8, 5)); k.Temper = temper; k.IsRelentless = true;
                foreach (Fiend f in k.Members.Take(4)) ((IFoe)f).Suffer(f.FullHealth * 0.7, p, 0, HarmKind.Shadow);
                var began = new HashSet<Fiend>();
                for (int i = 0; i < 20 * 30; i++) { p.Health = p.FullHealth; k.Courage = 1; s.Tick(a); foreach (Fiend f in k.Members) if (f.Now != Fiend.State.Act) began.Remove(f); else if (began.Add(f)) { blows++; if (f.IsBadlyHurt) hurt++; } }
            }
            TestContext.Out.WriteLine($"{temper}: {hurt} of {blows} blows by the four of eight who are badly hurt"); Assert.That(blows, Is.GreaterThan(30));
            if (goesIn) Assert.That(hurt, Is.GreaterThan(blows * 0.55)); else Assert.That(hurt, Is.LessThan(blows * 0.35));
        }

        [Test]
        public void TwentyFourBodiesCostLittleAndMakeNoGarbage()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            for (int i = 0; i < 3; i++) { Bot b = Bot.Join(s, "B" + i); b.Dev("road", 1240 + i * 3); }
            s.Run(0.3); a.Dev("demons ribling", 16, 8); a.Dev("demons murmur", 8, 10); s.Run(1);
            Assert.That(s.FiendCount, Is.EqualTo(24));
            var ms = new List<double>(); var clock = new System.Diagnostics.Stopwatch();
            var step = (Action)Delegate.CreateDelegate(typeof(Action), s, typeof(GameServer).GetMethod("StepPacks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!);
            var garbage = new List<long>();
            for (int i = 0; i < 1800; i++)
            {
                foreach (ServerPlayer q in s.Players) q.Health = q.FullHealth;
                s.Tick();
                int events = s.QueuedEvents, blows = s.Telegraphs.Count;
                long before = GC.GetAllocatedBytesForCurrentThread();
                clock.Restart(); step(); ms.Add(clock.Elapsed.TotalMilliseconds);
                long made = GC.GetAllocatedBytesForCurrentThread() - before;
                // Sounds and marks are messages, and those have to be made.
                if (s.QueuedEvents == events && s.Telegraphs.Count == blows) garbage.Add(made);
            }
            ms.Sort(); garbage.Sort();
            TestContext.Out.WriteLine($"mean {ms.Average():F3} ms, 99 of 100 under {ms[ms.Count * 99 / 100]:F2}, at most {ms[^1]:F2}; {garbage.Count} ticks without news: {garbage.Average():F0} bytes, 95 of 100 under {garbage[garbage.Count * 95 / 100]}, at most {garbage[^1]}");
            Assert.That(ms.Average(), Is.LessThan(0.5)); Assert.That(garbage[garbage.Count * 95 / 100], Is.LessThanOrEqualTo(64)); Assert.That(garbage.Count, Is.GreaterThan(900));
        }
    }
}

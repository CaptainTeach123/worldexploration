using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Whom a pack wants, and what its shades say.</summary>
    public sealed class PackMindTests
    {
        private static Prey Of(Action<Prey> with)
        {
            var p = new Prey { Id = 1, Party = 4, Apart = 3, Health = 1, Breath = 100, IsLit = true, HasLamp = true, Frail = 0 };
            with(p);
            return p;
        }

        /// <summary>The examples of the design, to a hundredth.</summary>
        [Test]
        public void TheWeakAreWanted()
        {
            Assert.That(Weakness.Of(Of(_ => { })), Is.EqualTo(0), "healthy, with a lamp, beside friends");
            Assert.That(Weakness.Of(Of(p => { p.Apart = 13; p.IsLit = false; }), 1), Is.EqualTo(0.48).Within(0.005), "lagging in the dark with their back turned");
            Assert.That(Weakness.Of(Of(p => { p.Apart = 10; p.IsLit = false; p.Health = 0.6; p.IsRaising = p.IsBusy = true; })), Is.EqualTo(0.54).Within(0.005), "raising somebody alone");
            Assert.That(Weakness.Of(Of(p => { p.Party = 1; p.Apart = double.PositiveInfinity; })), Is.EqualTo(0.12).Within(0.005), "alone in the world");
            Assert.That(Weakness.Of(Of(p => { p.Party = 1; p.Health = 0.4; p.Breath = 10; p.IsLit = false; })), Is.EqualTo(0.44).Within(0.005));
            // By a fire and behind salt nobody is worth much, and a decoy is worth everything.
            Assert.That(Weakness.Of(Of(p => { p.Apart = 13; p.FireGap = 3; })), Is.EqualTo(0).Within(0.005)); Assert.That(Weakness.Of(Of(p => p.IsDecoy = true)), Is.EqualTo(1));
            // The frail: 0.86 for a Professor, 0.18 for a soldier. A healer beside friends outweighs a choice already made.
            Calling professor = Callings.Get(CallingId.Professor), soldier = Callings.Get(CallingId.Soldier), cook = Callings.Get(CallingId.Cook);
            Assert.That(Weakness.FrailtyOf(soldier.Health, soldier.Hide), Is.EqualTo(0.18).Within(0.02)); Assert.That(Weakness.FrailtyOf(cook.Health, cook.Hide), Is.EqualTo(0.43).Within(0.02));
            Assert.That(Weakness.FrailtyOf(professor.Health, professor.Hide), Is.EqualTo(0.86).Within(0.2));
            double healer = Weakness.Of(Of(p => { p.IsHealer = true; p.Frail = 0.86; p.Apart = 5; })), chosen = Weakness.Of(Of(p => { p.Frail = 0.18; p.Apart = 5; }), 0, true);
            Assert.That(healer, Is.GreaterThan(chosen));
        }

        [Test]
        public void ThePackTurnsToWhoeverStaysBehindAndShowsIt()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(CallingId.Soldier);
            Bot b = Bot.Join(s, "B", null, CallingId.Cook), c = Bot.Join(s, "C", null, CallingId.Farmer);
            void Put(Bot x, double along, bool lamp) { x.Dev("road", along); s.Run(0.1); s.Player(x).LanternLit = lamp; s.Player(x).Oil = 100; }
            Put(a, 1240, true); Put(c, 1241.5, true); Put(b, 1227, false);
            s.PackOf(p, FiendKind.Ribling, 0, Demons.Ring(6, 11));
            Pack k = s.Packs[0]; k.Mind.Restart(PackMind.Stalk); k.Chosen = p.Id; k.ChosenAt = s.Now; k.NextChoice = s.Now + 4; k.Nerve = 0;
            s.Run(1); Assert.That(k.Chosen, Is.EqualTo(p.Id), "it does not change its mind at once");
            for (int i = 0; i < 4 * 30; i++) { k.Nerve = 0; s.Tick(); }
            Assert.That(k.Chosen, Is.EqualTo(b.Id));
            Assert.That(a.Snapshot.Party.Single(m => m.Chosen).Id, Is.EqualTo(b.Id), "the company sees whom");
            Assert.That(a.Entities.Where(e => FiendNature.KindOf(e.Kind) != null).Select(e => e.Target), Is.All.EqualTo(b.Id), "and so does whoever looks at them");
            Assert.That(b.Events.OfType<PackEvent>().Any(e => e.Deed == PackDeed.Chosen && e.Player == b.Id));
        }

        [Test]
        public void StandingTogetherTakesATurnFromThemAndStandingAloneGivesThemTwo()
        {
            GameServer s = Demons.Road().Server;
            // In the first two steps there is one turn, wherever anybody stands, so that each blow can be answered.
            foreach (int step in new[] { 1, 2 }) foreach (double apart in new[] { 2, 6, 20, double.PositiveInfinity }) Assert.That(s.Turns.For(Of(p => { p.Apart = apart; p.Party = double.IsInfinity(apart) ? 1 : 4; }), step), Is.EqualTo(1));
            foreach (int step in new[] { 3, 4 })
            {
                int usual = Depth.Of(step).Turns;
                Assert.That(s.Turns.For(Of(p => p.Apart = 6), step), Is.EqualTo(usual)); Assert.That(s.Turns.For(Of(p => p.Apart = 2), step), Is.EqualTo(Math.Max(1, usual - 1)));
                Assert.That(s.Turns.For(Of(p => p.Apart = 20), step), Is.EqualTo(usual + 2)); Assert.That(s.Turns.For(Of(p => { p.Party = 1; p.Apart = double.PositiveInfinity; }), step), Is.EqualTo(2));
            }
            for (int i = 0; i < 3; i++) s.Turns.HasStruck(1);
            Assert.That(s.Turns.For(Of(p => p.Apart = 20), 3), Is.EqualTo(1), "whoever is overwhelmed gets a breath"); Assert.That(s.Turns.For(Of(p => p.Apart = 20), 4), Is.GreaterThan(1), "but not out there");
        }

        /// <summary>
        /// One voice at a time for everybody, with a pause after it, never the same matter again soon, silence before the rush,
        /// and nothing over the announced sound of a blow. Watched over many nights.
        /// </summary>
        [Test]
        public void ShadesSpeakSeldomAndNeverOverAnything()
        {
            int spoken = 0, silences = 0; var moments = new HashSet<TauntMoment>();
            for (int seed = 1; seed <= 14; seed++)
            {
                var random = new Random(seed);
                var s = new GameServer(World.Map, new GameServerOptions { Seed = (uint)seed * 911, AllowDevCommands = true });
                CallingId[] team = { CallingId.Soldier, CallingId.Professor, CallingId.Cook };
                var bots = team.Take(1 + seed % 3).Select((c, i) => new NightBot(s, "B" + i, c, seed % 2 == 0 ? Temper.Careless : Temper.Careful, random) { Stay = Stay.Walks, Keeps = seed % 4 == 0 ? 12 : 3 }).ToList();
                for (int i = 0; i < 4; i++) s.Tick();
                for (int i = 0; i < bots.Count; i++) { RoadPoint r = s.Map.Terrain.Road.At(1240 - i * 2); bots[i].Dev("tp", r.X, r.Z); }
                bots[0].Dev("night"); s.Tick(); bots.ForEach(b => b.Prepare()); s.Director.FallSilent();
                var last = new Dictionary<int, double>(); var said = new Dictionary<(int, TauntMoment), double>(); double warned = -9, hushed = -9;
                var marks = new HashSet<int>();
                while (s.Clock.Phase == DayPhase.Night && !bots.TrueForAll(b => b.IsDead))
                {
                    s.Tick();
                    foreach (NightBot b in bots)
                    {
                        foreach (GameEvent e in b.Events)
                        {
                            if (e is PackEvent { Deed: PackDeed.Hush } h) { hushed = s.Now; silences++; if (h.Player == b.Id && last.TryGetValue(b.Id, out double word)) Assert.That(s.Now - word, Is.GreaterThanOrEqualTo(Taunts.LineLasts - 0.001), "somebody still speaks into the silence"); }
                            if (!(e is TauntEvent t)) continue;
                            if (t.To == b.Id) { spoken++; moments.Add(t.Moment); Assert.That(!said.TryGetValue((b.Id, t.Moment), out double when) || s.Now - when > 25, "the same matter again"); said[(b.Id, t.Moment)] = s.Now; }
                            Assert.That(!last.TryGetValue(b.Id, out double before) || s.Now - before >= Taunts.LineLasts + Taunts.PauseSwarming - 0.001, $"two voices at once for {b.Id}: {s.Now - before}");
                            last[b.Id] = s.Now;
                            Assert.That(s.Now - hushed, Is.GreaterThan(PackMind.HushTime - 0.01), "silence before the rush");
                            Assert.That(s.Now - warned, Is.GreaterThanOrEqualTo(0.44), "over a warning");
                            Assert.That(s.Fiends.First(f => f.Id == t.Speaker).Kind, Is.EqualTo(FiendKind.Murmur));
                        }
                        b.Events.Clear();
                    }
                    foreach (Telegraph t in s.Telegraphs) if (t.IsLocal && marks.Add(t.Id)) warned = s.Now;
                    foreach (NightBot b in bots) b.Step();
                }
            }
            TestContext.Out.WriteLine($"{spoken} lines and {silences} silences in 14 nights, about {string.Join(", ", moments)}");
            Assert.That(spoken, Is.GreaterThan(30)); Assert.That(silences, Is.GreaterThan(30)); Assert.That(moments.Count, Is.GreaterThanOrEqualTo(6));
        }

        /// <summary>A line begun one second before the pack is ready. It lets the voice end first, and nobody begins another one.</summary>
        [Test]
        public void TheSilenceWaitsForTheLastWord()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            s.PackOf(p, FiendKind.Murmur, 0, Demons.Ring(4, 10));
            Pack k = s.Packs[0]; k.Nerve = 0; k.Mind.Restart(PackMind.Stalk); k.HasFeinted = true;
            void Keep() { k.Chosen = p.Id; k.NextChoice = s.Now + 9; s.Tick(); }
            for (int i = 0; i < 40 * 30 && !a.Events.OfType<TauntEvent>().Any(); i++) { k.Nerve = 0.3; Keep(); }
            Assert.That(a.Events.OfType<TauntEvent>().Any()); double spoke = s.Now;
            for (int i = 0; i < 30; i++) { k.Nerve = 0.3; Keep(); }
            a.Events.Clear(); double silent = 0;
            for (int i = 0; i < 8 * 30 && silent == 0; i++) { k.Nerve = Math.Max(k.Nerve, 1); Keep(); if (k.Mind.Current == PackMind.Hush) silent = s.Now; }
            Assert.That(silent - spoke, Is.InRange(Taunts.LineLasts - 0.001, Taunts.LineLasts + 0.5)); Assert.That(a.Events.OfType<TauntEvent>(), Is.Empty);
        }

        [Test]
        public void TheOtherHearsThatSomebodyIsSpokenTo()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Bot b = Bot.Join(s, "B"), far = Bot.Join(s, "C"); b.Dev("road", 1243); far.Dev("road", 1400); s.Run(0.2);
            s.PackOf(p, FiendKind.Murmur, 0, Demons.Ring(3, 10));
            Pack k = s.Packs[0]; k.Mind.Restart(PackMind.Stalk);
            for (int i = 0; i < 20 * 30; i++) { k.Nerve = 0.3; k.Chosen = p.Id; k.NextChoice = s.Now + 9; s.Tick(); }
            Assert.That(a.Events.OfType<TauntEvent>(), Is.Not.Empty);
            Assert.That(b.Events.OfType<TauntEvent>().Select(e => e.To), Is.EqualTo(a.Events.OfType<TauntEvent>().Select(e => e.To)));
            Assert.That(far.Events.OfType<TauntEvent>(), Is.Empty);
        }
    }
}

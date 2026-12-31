using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.Rules;
using LongNight.Sound;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class SoundTests
    {
        private static string Root()
        {
            string? d = TestContext.CurrentContext.TestDirectory;
            while (d != null && !Directory.Exists(Path.Combine(d, "tools", "unity"))) d = Path.GetDirectoryName(d);
            return d ?? throw new DirectoryNotFoundException("The repository was not found above the tests.");
        }

        private static CueTable Table() => CueTable.Parse(File.ReadAllText(Path.Combine(Root(), "unity/Assets/LongNight/Game/Sound/Resources/LongNight/cues.txt")));

        private static List<string[]> Rows(string file) => File.ReadAllLines(Path.Combine(Root(), "tools/unity", file)).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('|').Select(p => p.Trim()).ToArray()).ToList();

        [Test]
        public void EveryOrderedSoundHasALineInTheTable()
        {
            CueTable table = Table();
            List<string[]> cues = Rows("cues.txt");
            Assert.That(cues, Has.Count.LessThanOrEqualTo(80));
            foreach (string[] c in cues)
            {
                Assert.That(table.TryGet(c[0], out Cue cue), c[0]);
                Assert.That(cue.Loop, Is.EqualTo(c[3] == "loop"), c[0]);
            }
        }

        [Test]
        public void MusicIsOrderedAsItIsPlayed()
        {
            Dictionary<string, string[]> rows = Rows("music.txt").ToDictionary(r => r[0]);
            foreach (Piece p in Enum.GetValues(typeof(Piece)))
            {
                if (p == Piece.None) continue;
                PieceInfo info = PieceInfo.Of(p);
                string[] r = rows[info.Name];
                Assert.That((double.Parse(r[2]), int.Parse(r[4]), r[5] == "loop", r[1].Split(',').Length), Is.EqualTo((info.Tempo, info.Bars, info.Loop, info.Tiers)), info.Name);
                Assert.That(Table().TryGet(info.Name, out _));
            }
        }

        [Test]
        public void EveryLayerExists()
        {
            CueTable table = Table();
            foreach (KeyValuePair<string, Layer[]> r in LayerTable.All) foreach (Layer l in r.Value) Assert.That(table.TryGet(l.Cue, out _), $"{r.Key} needs {l.Cue}");
            foreach (string beast in new[] { "hound", "marrow", "warden", "voice", "saint" })
            {
                Assert.That(table.TryGet(LayerTable.Impact(beast), out _));
                Assert.That(table.TryGet(beast + "_cry", out _));
                foreach (double w in new[] { 0.75, 1.2, 2.5 }) Assert.That(table.TryGet(BeastVoices.Warning(beast, beast + "_x", w).Cue, out _));
                foreach (Layer l in BeastVoices.Blow(beast, beast + "_x", 1)) Assert.That(table.TryGet(l.Cue, out _));
            }
            foreach (string bed in Ambience.Beds) Assert.That(table.TryGet(bed, out Cue c) && c.Loop, bed);
            var layers = new List<Layer>();
            foreach (string s in new[] { "stone", "earth", "leaves", "wood", "snow", "water", "grass", "unheard of" })
            {
                Footsteps.Layers(new Footfall { Surface = s, Speed = 5, Weight = 1, Wetness = 1, Armoured = true }, layers);
                foreach (Layer l in layers) Assert.That(table.TryGet(l.Cue, out _), l.Cue);
            }
        }

        [Test]
        public void EverySoundOfTheServerBecomesSomething()
        {
            CueTable table = Table();
            foreach (Move m in Moves.All)
                foreach (SoundCue c in new[] { m.Cue, m.Land }) Check(c.Like, c.Name, m.Of);
            foreach (FiendKind k in LongNight.Rules.Names.Fiends.All) foreach (string s in new[] { "growl", "voice_lost", "voice_closer", "groan", "flesh", "swing", "branch", "parry" }) Check(s, null, k.Name());
            foreach (CreatureKind k in LongNight.Rules.Names.Creatures.All)
            {
                foreach (SoundCue c in Omens.Of(k).Sounds) Check(c.Like, c.Name, "");
                foreach (string s in new[] { "groan", "howl", "shriek", "growl", "voice_closer", "bell", "stomp", "flesh", "swing", "branch", "rain", "parry", "fire" }) { Check(s, null, k.Name()); Check(s, null, ""); }
                Check("groan", k.Name() + "_cry", k.Name()); Check("groan", k.Name() + "_hurt", k.Name());
            }
            // The Professor's own are made of several recordings, and not of the one that would stand in for them.
            foreach (string s in new[] { "spell", "turn_shadow", "turn_light" }) { Check("bell", s, ""); Assert.That(Interpreter.Read("bell", s, "", 1), Is.SameAs(LayerTable.Of(s)).And.Length.GreaterThan(1)); }
            Check("fire", "fire_out", ""); Check("flesh", "riposte", "hound"); Check("gate", null, ""); Check("gate_call", null, "");
            void Check(string sound, string? own, string beast)
            {
                Layer[] layers = Interpreter.Read(sound, own, beast, 1);
                Assert.That(layers, Is.Not.Empty);
                foreach (Layer l in layers) Assert.That(table.TryGet(l.Cue, out _), $"{sound} {own} of {beast} needs {l.Cue}");
                if (own != null && own.EndsWith("_tell")) Assert.That(layers[0].Cue, BeastVoices.IsFiend(beast) ? Does.EndWith("_warn") : (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(beast + "_warn").Or.EqualTo(beast + "_doom"));
                // A pack never warns as loudly as a great beast.
                if (own != null && own.EndsWith("_tell") && BeastVoices.IsFiend(beast)) Assert.That(layers[0].Level, Is.LessThan(0.75));
            }
        }

        private static string Art => Path.Combine(Root(), "unity/Assets/LongNight/Art/Sound");
        private static List<string> Recordings() => new[] { "*.ogg", "*.wav", "*.mp3" }.SelectMany(p => Directory.GetFiles(Art, p, SearchOption.AllDirectories)).Select(f => Path.GetFileNameWithoutExtension(f)!).ToList();

        [Test]
        public void EveryRecordingHasBeenMeasured()
        {
            Levels levels = Levels.Parse(File.ReadAllText(Path.Combine(Art, "sounds.json")));
            Assert.That(Recordings().Where(r => !levels.Decibels.ContainsKey(r)), Is.Empty);
            Assert.That(levels.Decibels.Keys.Except(Recordings()), Is.Empty);
            Assert.That(levels.Of("amb_church_1"), Is.EqualTo(Math.Pow(10, -28 / 20.0)).Within(1e-6), "a group at -15 and a trim of -13");
            Assert.That(levels.Of("something new"), Is.InRange(0.2, 0.3));
            Assert.That(() => Levels.Parse("{}"), Throws.InstanceOf<InvalidDataException>());
        }

        /// <summary>Nothing lies in the folder that the game never plays, and nothing is played that is not there.</summary>
        [Test]
        public void EveryRecordingIsReachedByTheGame()
        {
            // Lines of the Borrowed Voice and the call from the gate are named by the rules.
            string code = string.Join("\n", new[] { "Game", "Rules/Creatures", "Rules/Server" }.SelectMany(f => Directory.GetFiles(Path.Combine(Root(), "unity/Assets/LongNight", f), "*.cs", SearchOption.AllDirectories)).Select(File.ReadAllText));
            var played = new HashSet<string>(LayerTable.All.SelectMany(r => r.Value).Select(l => l.Cue).Concat(Ambience.Beds));
            foreach (Move m in Moves.All) foreach (SoundCue c in new[] { m.Cue, m.Land }) foreach (Layer l in Interpreter.Read(c.Like, c.Name, m.Beast.Name(), c.Name == m.Cue.Name ? m.Windup : 1)) played.Add(l.Cue);
            foreach (CreatureKind k in LongNight.Rules.Names.Creatures.All)
            {
                played.Add(LayerTable.Impact(k.Name()));
                foreach (SoundCue c in Omens.Of(k).Sounds) foreach (Layer l in Interpreter.Read(c.Like, c.Name, "", 1)) played.Add(l.Cue);
                foreach (Layer l in Interpreter.Read("groan", k.Name() + "_cry", k.Name(), 1)) played.Add(l.Cue);
            }
            var step = new List<Layer>();
            foreach (string surface in new[] { "stone", "earth", "leaves", "wood", "snow", "water" }) { Footsteps.Layers(new Footfall { Surface = surface, Speed = 5, Weight = 1, Wetness = 1, Armoured = true }, step); played.UnionWith(step.Select(l => l.Cue)); }
            foreach (Piece p in Enum.GetValues(typeof(Piece))) played.Add(PieceInfo.Of(p).Name);
            PersonInfo[] people = Worlds.Server().Townspeople.Select(t => t.Info).ToArray();
            foreach (CallingId c in LongNight.Rules.Names.Callings.All)
            {
                played.Add("story_" + c.Name());
                foreach (PersonInfo person in people) if (Greetings.For(person.Id, c) != null) played.Add($"say_{person.Voice}_hail_{c.Name()}");
            }
            foreach (PersonInfo person in people)
            {
                for (int i = 0; i < person.ByDay.Count; i++) played.Add($"say_{person.Voice}_d{i}");
                for (int i = 0; i < (person.ByNight?.Count ?? 0); i++) played.Add($"say_{person.Voice}_n{i}");
            }
            var have = new HashSet<string>(Recordings().Select(r => Levels.CueOf(r).Cue));
            // Each line of a shade has its own words on the screen, so the game asks for that one and never for any of its moment.
            string[] taunts = LongNight.Session.TauntBook.All.Select(l => l.Name).ToArray();
            // The Veteran came after the last session with the voices. These ten lines are written and shown, and only wait for
            // their recordings. When they have them, this list has to go: each of them must be missing, and nothing else may be.
            string[] unspoken = { "story_veteran", "say_warden_captain_hail_veteran", "say_innkeep_hail_veteran", "say_apothecary_hail_veteran", "say_smith_hail_veteran", "say_prior_hail_veteran", "taunt_stalked_veteran_1", "taunt_chosen_veteran_1", "taunt_hurt_veteran_1", "taunt_swarm_veteran_1" };
            played.UnionWith(taunts); Assert.That(unspoken.Where(c => have.Contains(c) || !played.Contains(c)), Is.Empty, "recorded by now, or never said");
            Assert.That(taunts.Except(have), Is.EquivalentTo(unspoken.Where(c => c.StartsWith("taunt_"))), "taunts without a recording");
            CueTable table = Table();
            string[] idle = have.Where(c => !played.Contains(c) && !code.Contains($"\"{c}\"")).ToArray();
            Assert.That(idle, Is.Empty, "recordings that nothing plays");
            // The sounds of the street are ordered and not made yet. The game asks for them only when there is a recording.
            Assert.That(table.Cues.Keys.Where(c => c != "say_line" && !c.StartsWith("street_") && !have.Contains(c)), Is.Empty, "cues without a recording");
            Assert.That(played.Where(c => (c.Contains("_hail_") || c.StartsWith("story_")) && !have.Contains(c)), Is.EquivalentTo(unspoken.Where(c => !c.StartsWith("taunt_"))), "greetings and stories without a recording");
        }

        [Test]
        public void TheLimiterCatchesPeaksAndLeavesTheRestAlone()
        {
            var limiter = new Limiter(48000, 2);
            var random = new Random(8);
            var quiet = new float[2048];
            for (int i = 0; i < quiet.Length; i++) quiet[i] = (float)(random.NextDouble() - 0.5);
            var data = (float[])quiet.Clone();
            limiter.Process(data);
            const int late = 72 * 2;
            for (int i = late; i < data.Length; i++) Assert.That(data[i], Is.EqualTo(quiet[i - late]), "only later");
            Assert.That(limiter.Least, Is.EqualTo(1));
            long before = 0;
            for (int block = 0; block < 60; block++)
            {
                for (int i = 0; i < data.Length / 2; i++) data[i * 2] = data[i * 2 + 1] = (float)Math.Sin(i * 0.05 * (1 + block % 7)) * (block % 5 == 0 ? 3.5f : 0.4f);
                if (block == 10) before = GC.GetAllocatedBytesForCurrentThread();
                limiter.Process(data);
                foreach (float v in data) if (!(Math.Abs(v) <= Limiter.Ceiling)) Assert.Fail($"{v}");
            }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(200), "nothing is allocated on the thread of the audio system");
            Assert.That(limiter.Least, Is.InRange(0.2f, 0.3f));
            data[0] = float.NaN; limiter.Process(data);
            limiter.Process(data);
            Assert.That(data.All(v => !float.IsNaN(v)));
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(8)]
        public void NoTakeIsHeardTwiceInARow(int count)
        {
            var takes = new Takes(count, new Random(4));
            var used = new int[count];
            int last = -1;
            for (int i = 0; i < count * 200; i++)
            {
                int t = takes.Next();
                if (count > 1) Assert.That(t, Is.Not.EqualTo(last));
                last = t; used[t]++;
            }
            Assert.That(used, Is.All.EqualTo(200));
        }

        [Test]
        public void AFaultyTableNamesItsLine() =>
            Assert.That(() => CueTable.Parse("# x\na | steps | 1 | 1 | 0 | 0 | 1 | 1 | \nb | nowhere | 1 | 1 | 0 | 0 | 1 | 1 | "), Throws.TypeOf<InvalidDataException>().With.Message.Contains("line 3"));

        [Test]
        public void TheSameMoveAlwaysSoundsTheSame()
        {
            Layer a = BeastVoices.Warning("hound", "hound_snap", 0.75), b = BeastVoices.Warning("hound", "hound_snap", 0.75), slow = BeastVoices.Warning("hound", "hound_howl", 1.7);
            Assert.That(a.Pitch, Is.EqualTo(b.Pitch));
            Assert.That(slow.Cue, Is.Not.EqualTo(a.Cue));
        }

        [Test]
        public void StepsDependOnSpeedWeightAndWater()
        {
            var quiet = new List<Layer>(); var loud = new List<Layer>(); var heavy = new List<Layer>();
            Footsteps.Layers(new Footfall { Surface = "stone", Speed = 1.3, Weight = 1, Creeping = true }, quiet);
            Footsteps.Layers(new Footfall { Surface = "stone", Speed = 5.7, Weight = 1, Wetness = 1 }, loud);
            Footsteps.Layers(new Footfall { Surface = "stone", Speed = 3, Weight = 20 }, heavy);
            Assert.That(loud[0].Level, Is.GreaterThan(quiet[0].Level * 4));
            Assert.That(loud.Any(l => l.Cue == "step_wet") && quiet.All(l => l.Cue != "step_wet"));
            Assert.That(heavy[0].Pitch, Is.LessThan(0.7));
        }

        [Test]
        public void DistanceAndWallsTakeTheirShare()
        {
            Assert.That(Hearing.Level(0, 40), Is.EqualTo(1));
            Assert.That(Hearing.Level(40, 40), Is.EqualTo(0));
            for (int d = 1; d < 40; d++) Assert.That(Hearing.Level(d, 40), Is.LessThan(Hearing.Level(d - 1, 40)));
            Assert.That(Hearing.Cutoff(5, 1), Is.LessThan(1100));
            Assert.That(Hearing.Cutoff(5, 0), Is.GreaterThan(15000));
        }
    }

    public class AmbienceTests
    {
        private static double[] Settle(MoodFacts m, Ambience? a = null) { a ??= new Ambience(); for (int i = 0; i < 1000; i++) a.Step(m, 0.05); return a.Levels; }

        [Test]
        public void EverythingFallsSilentBeforeABeast()
        {
            var a = new Ambience();
            double before = Settle(new MoodFacts { Place = "forest", Night = true, Weather = "clear" }, a).Sum();
            double after = Settle(new MoodFacts { Place = "forest", Night = true, Weather = "clear", Hush = 1 }, a).Sum();
            Assert.That(after, Is.LessThan(before * 0.1));
        }

        [Test]
        public void EachPlaceHasItsBed()
        {
            foreach (string place in new[] { "city", "square", "forest", "road", "moor", "bridge", "abbey", "church" })
                Assert.That(Settle(new MoodFacts { Place = place, Weather = "clear" }).Max(), Is.GreaterThan(0.25), place);
            Assert.That(Settle(new MoodFacts { Place = "forest", Weather = "storm" })[7], Is.GreaterThan(0.9));
        }

        [Test]
        public void NothingScatteredBreaksTheHush()
        {
            var s = new Scatter(new Random(1));
            int calm = 0, hushed = 0;
            for (int i = 0; i < 20000; i++) if (s.Step(new MoodFacts { Place = "forest", Night = true }, 0.05, out _)) calm++;
            for (int i = 0; i < 20000; i++) if (s.Step(new MoodFacts { Place = "forest", Night = true, Hush = 1 }, 0.05, out _)) hushed++;
            Assert.That(calm, Is.InRange(25, 80));
            Assert.That(hushed, Is.Zero);
        }
    }

    public class ScoreTests
    {
        private Score _score = null!;
        private List<ScoreChange> _changes = null!;
        private double _now;

        [SetUp] public void Begin() { _score = new Score(new Random(9)); _changes = new List<ScoreChange>(); _now = 100; }

        private void Run(double seconds, MoodFacts m) { for (double end = _now + seconds; _now < end; _now += 0.02) if (_score.Step(_now, m, out ScoreChange c)) { Assert.That(c.At, Is.GreaterThanOrEqualTo(_now)); _changes.Add(c); } }

        [Test]
        public void AFightGoesThroughItsTiersOnTheBar()
        {
            Run(5, new MoodFacts { Danger = 1 });
            for (int phase = 1; phase <= 3; phase++) Run(10, new MoodFacts { Danger = 1, BossPhase = phase });
            Run(40, new MoodFacts { Victory = true });
            Assert.That(_changes.Select(c => (c.Piece, c.Tier)).Take(5), Is.EqualTo(new[] { (Piece.Hunt, 0), (Piece.Boss, 0), (Piece.Boss, 1), (Piece.Boss, 2), (Piece.Victory, 0) }));
            double bar = PieceInfo.Of(Piece.Boss).Bar;
            for (int i = 2; i < 4; i++)
            {
                Assert.That(_changes[i].SamePiece);
                double bars = (_changes[i].At - _changes[1].At) / bar;
                Assert.That(bars, Is.EqualTo(Math.Round(bars)).Within(1e-6));
            }
        }

        [Test]
        public void ASweepOfDangerDoesNotMakeItFlutter()
        {
            for (int i = 0; i < 30; i++) { Run(1, new MoodFacts { Danger = 0.75 }); Run(1, new MoodFacts { Danger = 0.6 }); }
            Assert.That(_changes, Has.Count.EqualTo(1));
        }

        [Test]
        public void SilenceComesBeforeABeast()
        {
            Run(20, new MoodFacts { Danger = 0.5, Night = true });
            Assert.That(_score.Playing, Is.EqualTo(Piece.Dread));
            Run(6, new MoodFacts { Danger = 0.5, Night = true, Hush = 1 });
            Assert.That(_score.Playing, Is.EqualTo(Piece.None));
        }

        [Test]
        public void DeathIsPlayedOnce()
        {
            Run(5, new MoodFacts { Danger = 1, BossPhase = 2 });
            Run(120, new MoodFacts { Dead = true });
            Assert.That(_changes.Count(c => c.Piece == Piece.Death), Is.EqualTo(1));
            Assert.That(_score.Playing, Is.EqualTo(Piece.None));
            Run(3, new MoodFacts { Danger = 1, BossPhase = 1 });
            Assert.That(_score.Playing, Is.EqualTo(Piece.Boss));
        }

        [Test]
        public void WhatBeginsAlsoEnds()
        {
            Run(400, new MoodFacts { Place = "road" });
            ScoreChange first = _changes[0], second = _changes[1];
            Assert.That((first.Piece, second.Piece), Is.EqualTo((Piece.Explore, Piece.None)));
            Assert.That(second.At - first.At, Is.EqualTo(PieceInfo.Of(Piece.Explore).Length * 2).Within(0.1));
            Assert.That(second.FadeOut, Is.GreaterThan(3));
        }

        [Test]
        public void ExplorationRests()
        {
            double playing = 0;
            for (int i = 0; i < 1200; i++) { Run(1, new MoodFacts { Place = "road" }); if (_score.Playing != Piece.None) playing++; }
            Assert.That(playing / 1200, Is.InRange(0.3, 0.85));
        }
    }
}

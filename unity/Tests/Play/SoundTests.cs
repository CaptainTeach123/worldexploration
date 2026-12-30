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
            Assert.That(cues, Has.Count.LessThanOrEqualTo(70));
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
                foreach (SoundCue c in new[] { m.Cue, m.Land }) Check(c.Like, c.Name, m.Beast.Name());
            foreach (CreatureKind k in LongNight.Rules.Names.Creatures.All)
            {
                foreach (SoundCue c in Omens.Of(k).Sounds) Check(c.Like, c.Name, "");
                foreach (string s in new[] { "groan", "howl", "shriek", "growl", "voice_closer", "bell", "stomp", "flesh", "swing", "branch", "rain", "parry", "fire" }) { Check(s, null, k.Name()); Check(s, null, ""); }
                Check("groan", k.Name() + "_cry", k.Name()); Check("groan", k.Name() + "_hurt", k.Name());
            }
            Check("fire", "fire_out", ""); Check("flesh", "riposte", "hound"); Check("gate", null, ""); Check("gate_call", null, "");
            void Check(string sound, string? own, string beast)
            {
                Layer[] layers = Interpreter.Read(sound, own, beast, 1);
                Assert.That(layers, Is.Not.Empty);
                foreach (Layer l in layers) Assert.That(table.TryGet(l.Cue, out _), $"{sound} {own} of {beast} needs {l.Cue}");
                if (own != null && own.EndsWith("_tell")) Assert.That(layers[0].Cue, Is.EqualTo(beast + "_warn").Or.EqualTo(beast + "_doom"));
            }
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

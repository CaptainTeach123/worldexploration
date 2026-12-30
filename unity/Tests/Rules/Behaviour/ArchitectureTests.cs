using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/engine.test.ts, for the parts of the engine that the rules use, and the boundaries of this assembly.
    public sealed class ArchitectureTests
    {
        private static readonly string Rules = Path.Combine(Fixture.Repository, "unity", "Assets", "LongNight", "Rules");

        [Test]
        public void KnowsNothingOfUnity()
        {
            foreach (string file in Directory.GetFiles(Rules, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                Assert.That(text, Does.Not.Match(@"using UnityE|UnityEngine\."), file);
                Assert.That(text, Does.StartWith("#nullable enable").Or.Contain("InternalsVisibleTo"), file);
            }
            Assert.That(File.ReadAllText(Path.Combine(Rules, "LongNight.Rules.asmdef")), Does.Contain("\"noEngineReferences\": true"));
            Assert.That(typeof(GameServer).Assembly.GetReferencedAssemblies().Select(a => a.Name), Is.EqualTo(new[] { "netstandard" }));
        }

        [Test]
        public void UsesNothingThatDiffersBetweenMachines()
        {
            // The C library gives other last digits on other systems, and System.Random another sequence.
            var forbidden = new Regex(@"\bMath\.(Sin|Cos|Tan|Atan2?|Exp|Pow|Log)\(|\bMathF\.|new Random\(|DateTime\.");
            foreach (string file in Directory.GetFiles(Rules, "*.cs", SearchOption.AllDirectories)) Assert.That(forbidden.Match(Regex.Replace(File.ReadAllText(file), @"\bStableMath\.", "S.")).Value, Is.Empty, file);
        }

        [Test]
        public void ThingsStayConsistentWhenRemovedWhileCounting()
        {
            var things = new ThingList();
            for (int i = 1; i <= 50; i++) things.Add(new Thing(EntityKind.Ward, i, 0, 0) { Id = i });
            for (int i = 0; i < things.Count; i++) if (things[i].Id % 6 == 0) { things.Remove(things[i].Id); things.Remove(things[i].Id); }
            Assert.That(things.Count, Is.EqualTo(50));
            things.RemoveMarked();
            Assert.That(things.Count, Is.EqualTo(42));
            for (int i = 1; i <= 50; i++) Assert.That(things.Find(i)?.X, Is.EqualTo(i % 6 == 0 ? (double?)null : i));
        }

        [Test]
        public void RoutesAroundAWall()
        {
            static bool Wall(double x, double z) => System.Math.Abs(z - 10) < 1 && System.Math.Abs(x) < 12;
            var path = new List<GroundPoint>();
            new PathFinder().Find(0, 0, 0, 20, Wall, path);
            Assert.That(path, Is.Not.Empty);
            Assert.That(path.Any(p => Wall(p.X, p.Z)), Is.False);
            Assert.That(path[path.Count - 1].DistanceTo(0, 20), Is.LessThan(1.5));
        }

        [Test]
        public void LetsAParentStatePreEmptItsChildren()
        {
            var log = new List<string>();
            var flee = new[] { false };
            var run = new State<bool[]>("run");
            var root = new State<bool[]>("root", tick: (c, dt) => c[0] ? run : null);
            var idle = new State<bool[]>("idle", root, tick: (c, dt) => { log.Add("idle"); return null; });
            var machine = new StateMachine<bool[]>(flee, idle);
            machine.Tick(1); flee[0] = true; machine.Tick(1);
            Assert.That(machine.Current, Is.EqualTo(run));
            Assert.That(log, Is.EqualTo(new[] { "idle" }));
        }

        [Test]
        public void StreamsChunksForSeparatedPlayersNearestFirst()
        {
            var order = new List<string>();
            var streamer = new ChunkStreamer(100, c => order.Add(c.ToString()), c => { });
            streamer.Update(new[] { new GroundPoint(32, 32), new GroundPoint(5000, 32) });
            Assert.That(order.Take(2).OrderBy(c => c), Is.EqualTo(new[] { "0,0", "78,0" }));
            Assert.That(streamer.IsLoaded(new Chunk(78, 0)));
            streamer.Update(new[] { new GroundPoint(32, 32) });
            Assert.That((streamer.IsLoaded(new Chunk(78, 0)), streamer.IsLoaded(new Chunk(0, 0))), Is.EqualTo((false, true)));
            Assert.That(new ChunkStreamer(100, c => { }, c => { }).Update(new[] { new GroundPoint(0, 0) }, 2), Is.GreaterThan(0));
        }

        [Test]
        public void HardlyAllocatesBetweenSnapshots()
        {
            // Four players near waking creatures. Snapshots, sounds and new ground are allowed to allocate, so most odd ticks must be free.
            GameServer s = World.Server(new DayCycle(1, 0.5, 5000));
            var bots = Enumerable.Range(0, 4).Select(i => Bot.Join(s, $"P{i}")).ToList();
            foreach (Bot b in bots) b.Dev("road", 2600);
            s.Run(20);
            var allocated = new List<long>();
            for (int i = 0; i < 300; i++)
            {
                if (s.TickCount % 2 != 0) { s.Tick(); continue; }
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                s.Tick();
                allocated.Add(System.GC.GetAllocatedBytesForCurrentThread() - before);
            }
            allocated.Sort();
            TestContext.WriteLine($"median {allocated[allocated.Count / 2]} bytes, ninth decile {allocated[allocated.Count * 9 / 10]} bytes");
            Assert.That(allocated[allocated.Count / 2], Is.LessThanOrEqualTo(64));
        }
    }
}

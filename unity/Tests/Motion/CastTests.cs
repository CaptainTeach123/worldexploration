using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using NUnit.Framework;

namespace LongNight.Motion.Tests
{
    /// <summary>The town was once peopled by twenty-two copies of one man.</summary>
    public sealed class CastTests
    {
        [Test]
        public void EverybodyHasABodyThatExists()
        {
            foreach (KeyValuePair<int, Cast> c in Cast.Known) Assert.That(Library.Rigs.ContainsKey(c.Value.Body), $"look {c.Key}: {c.Value.Body}");
        }

        [Test]
        public void EveryLookOfTheRulesIsCast()
        {
            foreach (PersonInfo p in new GameServer(new WorldMap(), new GameServerOptions()).Townspeople.Select(t => t.Info))
                Assert.That(p.Look == 5 || p.Look == 6 || Cast.Known.ContainsKey(p.Look), $"{p.Name} has look {p.Look}, which Cast.cs does not know");
        }

        [Test]
        public void NoTwoLookAlike()
        {
            var seen = new Dictionary<(string, int, int), int>();
            foreach (KeyValuePair<int, Cast> c in Cast.Known)
                Assert.That(seen.TryAdd((c.Value.Body, c.Value.First, c.Value.Second), c.Key), $"look {c.Key} wears what somebody else wears");
        }

        [Test]
        public void WardensDifferThoughTheyShareALook()
        {
            var watch = new GameServer(new WorldMap(), new GameServerOptions()).Townspeople.Where(t => t.Info.Look == 5 || t.Info.Look == 6).ToArray();
            Assert.That(watch.Length, Is.EqualTo(6));
            Assert.That(watch.Select(t => { Cast c = Cast.Of(t.Info.Look, t.Id); return (c.First, c.Stature); }).Distinct().Count(), Is.EqualTo(6));
        }
    }
}

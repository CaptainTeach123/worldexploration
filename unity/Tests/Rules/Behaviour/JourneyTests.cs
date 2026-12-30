using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// The balance probe of tools/soak.ts: a bot walks from Gravehaven to the abbey in real game time. Run it after any
    /// change to creatures, fire, day length or territories. Some seeds end in Gravehaven, as in the browser version:
    /// a pack of wood does not outlast every night.
    /// </summary>
    public sealed class JourneyTests
    {
        [TestCase(1u, false)]
        [TestCase(2u, false)]
        [TestCase(3u, true)]
        public void ALoneTravellerReachesTheAbbey(uint seed, bool camps)
        {
            GameServer s = World.Server(seed: seed * 7919);
            Bot a = Bot.Join(s, "Bot");
            a.Dev("time", 0.001); a.Dev("tp", 0, -112); a.Dev("give wood", 12); s.Run(0.1);
            Road road = World.Map.Terrain.Road;
            double along = 55, last = 0, stuck = 0;
            int k = 0;
            for (; k < Simulation.TickRate * 60 * 80; k++)
            {
                s.Tick();
                Body me = a.Self.Body;
                if (World.Map.RegionAt(me.X, me.Z) == Region.Abbey) break;
                if (road.TryNearest(me.X, me.Z, out RoadHit hit)) along = hit.Along;
                bool second = k % 60 == 0, day = s.Clock.Phase == DayPhase.Day;
                if (s.Clock.Phase == DayPhase.Night && !a.Self.LanternLit && a.Self.Oil > 0 && second) a.Send(new LanternMessage());
                if (camps && !day && !World.Map.IsSanctuary(me.X, me.Z))
                {
                    if (second)
                    {
                        EntityState fire = a.Entities.FirstOrDefault(e => e.Kind == EntityKind.Fire);
                        if (fire.Id == 0) a.Send(new CampMessage()); else if (fire.Light < 0.3) a.Send(new InteractMessage(fire.Id));
                    }
                    a.Move(0, 0);
                    continue;
                }
                RoadPoint p = road.At(along + 9);
                double d = GameMath.Distance(p.X, p.Z, me.X, me.Z);
                a.Move((p.X - me.X) / d, (p.Z - me.Z) / d, stuck > 40 ? Buttons.Jump : Buttons.None);
                if (k % 30 == 0) { stuck = System.Math.Abs(along - last) < 0.8 ? stuck + 30 : 0; last = along; }
            }
            TestContext.WriteLine($"abbey after {k / 1800.0:F1} min, deaths {a.Events.OfType<DeathEvent>().Count(e => e.Id == a.Id)}, damage {a.Events.OfType<HitEvent>().Where(e => e.Target == a.Id).Sum(e => e.Damage)}, menace {s.Menace}, "
                + string.Join(" ", a.Events.OfType<SoundEvent>().GroupBy(e => e.Sound).Select(g => $"{g.Key}:{g.Count()}")));
            Assert.That(World.Map.RegionAt(a.Self.Body.X, a.Self.Body.Z), Is.EqualTo(Region.Abbey));
            Assert.That(k / 1800.0, Is.InRange(34, camps ? 56 : 60));
        }
    }
}

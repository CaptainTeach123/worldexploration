using System;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Death is final, cannot be cheated, and somebody new may come.</summary>
    public sealed class DeathTests
    {
        [Test]
        public void EndsTheCharacterAndTheTokenAndLeavesAGrave()
        {
            var persistence = new MemoryPersistence();
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound, 6, road: 1480, persistence: persistence);
            a.Dev("trophy marrow"); b.Freeze(); s.Run(0.2);
            ServerPlayer p = s.Player(a);
            p.Health = 10; s.Hit(b, p, Moves.Get("hound_snap")); s.Run(0.2);
            Assert.That(a.Self.TimeLeft, Is.InRange(4, 5));
            Assert.That(SaveJson.ReadCharacter(persistence.Characters[a.Token])!.DownFor, Is.Not.Null, "written down at once");
            Assert.That(a.Death, Is.Null);
            s.Run(Dying.Alone);

            DeathReport d = a.Death!;
            Assert.That((d.Name, d.Calling, d.Dawns, d.Killer, d.Blow), Is.EqualTo(("Prey", CallingId.Soldier, 0, (CreatureKind?)CreatureKind.Hound, "hound_snap")));
            Assert.That(d.Trophies.Single().Id, Is.EqualTo(TrophyId.MarrowSoldier));
            Assert.That(d.Place, Is.EqualTo("Widow Aske's Cottage"));
            Assert.That(d.Account, Is.EqualTo("The Hollow Hound took you, with a snap of the jaws, near Widow Aske's Cottage, on day 1."));
            Assert.That(s.PlayerCount, Is.Zero);
            CharacterSave left = SaveJson.ReadCharacter(persistence.Characters[a.Token])!;
            Assert.That((left.Pack[ItemId.Coin], left.Charm.Owned.Count, left.Death!.Name), Is.EqualTo((0, 0, "Prey")));

            // The token opens nothing any more, here or after a restart.
            Assert.That(Bot.Join(s, "Prey", a.Token).Death!.Name, Is.EqualTo("Prey"));
            GameServer t = World.Server(persistence: persistence);
            t.Restore(persistence.LoadWorld());
            Bot again = Bot.Join(t, "Prey", a.Token);
            Assert.That((again.Death!.Account, t.PlayerCount, t.Graves.Count), Is.EqualTo((d.Account, 0, 1)));

            // The same connection begins again as somebody new, and can read the grave.
            again.Send(new JoinMessage(Protocol.Version, "Bea", null, CallingId.Cook)); t.Tick(); t.Tick();
            Assert.That((again.Self.Body.Calling, again.Self.Trophies.Count), Is.EqualTo((CallingId.Cook, 0)));
            Assert.That(again.Token, Is.Not.EqualTo(a.Token));
            again.Dev("tp", t.Graves[0].X + 1, t.Graves[0].Z); t.Run(0.5);
            again.Send(new InteractMessage(again.Find(e => e.Kind == EntityKind.Grave).Id)); t.Run(0.2);
            Assert.That(again.Events.OfType<SayEvent>().Last().Text, Is.EqualTo("Here lies Prey, soldier, who did not see a dawn. Killed by The Hollow Hound."));
        }

        [Test]
        public void CannotBeDodgedByLeavingOrRestarting()
        {
            var persistence = new MemoryPersistence();
            GameServer s = World.Server(persistence: persistence);
            Bot a = Bot.Join(s, "Quit"), b = Bot.Join(s, "Stay");
            a.Dev("fall"); s.Run(1); a.Close(); s.Run(30);
            Assert.That(s.PlayerCount, Is.EqualTo(2));
            s.Run(31);
            Assert.That(s.PlayerCount, Is.EqualTo(1));
            Assert.That(b.Toasts.Any(t => t.Contains("is dead")));

            Bot c = Bot.Join(s, "Again"); c.Dev("fall"); s.Run(1); s.SaveAll();
            GameServer u = World.Server(persistence: persistence);
            u.Restore(persistence.LoadWorld());
            Bot d = Bot.Join(u, "Again", c.Token);
            Assert.That(d.Self.Health, Is.Zero);
            u.Run(Dying.Alone);
            Assert.That(d.Death, Is.Not.Null);
        }

        [Test]
        public void WaitsAMinuteWhileACompanionCanStillActAndNoLonger()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "A"), b = Bot.Join(s, "B");
            a.Dev("fall"); s.Run(40);
            Assert.That(a.Death, Is.Null);
            Assert.That(a.Self.TimeLeft, Is.LessThan(21));
            b.Dev("fall"); s.Run(0.3);
            Assert.That((a.Death != null, b.Death == null), Is.EqualTo((true, true)));
            s.Run(5);
            Assert.That(b.Death, Is.Not.Null);
        }

        [Test]
        public void GivesLessTimeToWhoeverFallsAgainInTheSameNight()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "A"), b = Bot.Join(s, "B");
            double Fall() { b.Dev("fall"); s.Run(0.1); return b.Self.TimeLeft!.Value; }
            double RaisedIn() { a.Send(new InteractMessage(b.Id)); int ticks = 0; while (!s.Player(b).IsUp && ticks < 600) { s.Tick(); ticks++; } return ticks * Simulation.Step; }
            Assert.That((Fall(), RaisedIn()), Is.EqualTo((59.9, Survival.ReviveTime)).Within(0.2));
            Assert.That((Fall(), RaisedIn()), Is.EqualTo((44.9, Survival.ReviveTime + Dying.LongerRaise)).Within(0.2));
            for (int i = 0; i < 4; i++) { Fall(); s.StandUp(s.Player(b), 50, s.Player(a)); }
            Assert.That(Fall(), Is.EqualTo(Dying.LeastTime).Within(0.2));
        }

        [Test]
        public void LetsANewcomerInBehindTheCompanyAndNeverIntoAFight()
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            Bot a = Bot.Join(s, "A");
            a.Dev("road", 2000); s.Run(1); a.Dev("summon hound", 0, 14);
            Beast h = s.BeastOf(CreatureKind.Hound);
            h.States.Go(Fight.Close); h.Freeze();
            Bot b = Bot.Join(s, "New", null, CallingId.Farmer);
            Assert.That((b.Id, b.Waiting != null), Is.EqualTo((0, true)));
            s.Run(2); s.Kill(h, a); s.Run(0.3);
            Assert.That(b.Id, Is.Not.Zero);
            double d = GameMath.Distance(a.Self.Body.X, a.Self.Body.Z, b.Self.Body.X, b.Self.Body.Z);
            Assert.That(d, Is.GreaterThanOrEqualTo(Dying.ArriveFrom - 0.5));
            World.Map.Terrain.Road.TryNearest(b.Self.Body.X, b.Self.Body.Z, out RoadHit at);
            Assert.That(at.Along, Is.InRange(2000 - Dying.ArriveTo - 1, 2000 - Dying.ArriveFrom));
            Assert.That(b.Self.Trophies, Is.Empty, "it was not their fight");
        }

        [Test]
        public void KeepsNoMoreGravesThanThereIsRoomFor()
        {
            GameServer s = World.Server();
            Bot keeper = Bot.Join(s, "Keeper");
            for (int i = 0; i < Dying.MostGraves + 3; i++)
            {
                Bot a = Bot.Join(s, $"N{i}");
                a.Dev("fall"); s.Player(a).DownSince = -100; s.Tick();
                Assert.That(a.Death, Is.Not.Null);
            }
            s.Run(0.2);
            Assert.That(s.Graves.Count, Is.EqualTo(Dying.MostGraves));
            Assert.That(keeper.Entities.Count(e => e.Kind == EntityKind.Grave), Is.EqualTo(Dying.MostGraves));
        }

        [Test]
        public void CountsDawnsOfTheLiving()
        {
            GameServer s = World.Server(new DayCycle(5, 1, 4));
            Bot a = Bot.Join(s, "Old");
            s.Run(25);
            Assert.That(s.Player(a).Dawns, Is.EqualTo(2));
        }
    }
}

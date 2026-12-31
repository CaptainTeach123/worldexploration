using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The Professor: her aura and its dark side, her spell, the strength that only the city gives back, and her herbs.</summary>
    public sealed class ProfessorTests
    {
        /// <summary>The world as it is played. The bare one of the browser game has no healing herbs.</summary>
        private static readonly WorldMap Played = new WorldMap();

        private static GameServer InThePlayedWorld(IPersistence? persistence = null) =>
            new GameServer(Played, new GameServerOptions { Seed = 11, AllowDevCommands = true, Hunts = false, Persistence = persistence });

        private sealed class Scene
        {
            public GameServer S = null!;
            public Bot A = null!, Other = null!;
            /// <summary>The professor, and a merchant.</summary>
            public ServerPlayer P = null!, Q = null!;

            /// <summary>Puts the other this many metres to the east of her.</summary>
            public void Apart(double distance) { Q.Body.X = P.Body.X + distance; Q.Body.Z = P.Body.Z; Q.Body.Y = S.Physics.GroundHeight(Q.Body.X, Q.Body.Z); }
            public void Cast(Bot on) => A.Send(new CastMessage(on.Id));
            public void Turn(AuraKind to) => A.Send(new AuraMessage(to));
            /// <summary>Makes one step of her body for every tick, as a client does.</summary>
            public void Run(double seconds) => S.Run(seconds, () => A.Aim(P.Body.Yaw));
            public void BecomeTheShadow() { Turn(AuraKind.Shadow); Run(Healing.TurnTime + 0.1); Assert.That(P.Body.Aura, Is.EqualTo(AuraKind.Shadow)); }
            public string LastToast => A.Toasts.LastOrDefault() ?? "";
        }

        /// <summary>A professor and a merchant on the open road by day, with nothing about.</summary>
        private static Scene Together(double apart = 2, CallingId other = CallingId.Merchant, DayCycle? cycle = null)
        {
            GameServer s = World.Server(cycle, hunts: false);
            Bot a = Bot.Join(s, "Ada", null, CallingId.Professor), o = Bot.Join(s, "Bran", null, other);
            a.Dev("road", 1240); s.Run(0.2);
            var t = new Scene { S = s, A = a, Other = o, P = s.Player(a), Q = s.Player(o) };
            t.Apart(apart); s.Run(0.2);
            return t;
        }

        /// <summary>A beast that does nothing, this far to the north of her.</summary>
        private static Beast Wake(Scene t, double distance, CreatureKind kind = CreatureKind.Hound)
        {
            t.A.Dev($"summon {kind.Name()}", 0, distance);
            Beast b = t.S.BeastOf(kind);
            b.States.Go(Fight.Close); b.Freeze();
            return b;
        }

        // --- Who she is ---

        [Test]
        public void SheIsTheWeakestOfAllInAFight()
        {
            Calling her = Callings.Get(CallingId.Professor);
            foreach (Calling c in Names.Callings.All.Where(c => c != CallingId.Professor).Select(Callings.Get))
            {
                Assert.That(her.Might, Is.LessThan(c.Might)); Assert.That(her.Health, Is.LessThan(c.Health)); Assert.That(her.Breath, Is.LessThan(c.Breath));
                Assert.That(her.Effort, Is.GreaterThan(c.Effort)); Assert.That(her.Hide, Is.GreaterThanOrEqualTo(c.Hide)); Assert.That(her.Guard, Is.GreaterThan(c.Guard)); Assert.That(her.ParryTime, Is.LessThan(c.ParryTime));
                Assert.That(c.Mana, Is.Zero);
            }
        }

        [Test]
        public void HerHealthAndBreathEndWhereHersEnd()
        {
            Scene t = Together();
            Assert.That((t.P.Health, t.A.Self.MaxHealth, t.A.Self.Body.Stamina, t.A.Self.MaxStamina), Is.EqualTo((80, 80, 85, 85)));
            Assert.That(t.Other.Entities.Single(e => e.Id == t.A.Id).Health, Is.EqualTo(1));
            t.P.Health = 70; t.P.Body.Stamina = 10; t.A.Send(new UseMessage(ItemId.Bandage)); t.Run(6);
            Assert.That((t.P.Health, t.P.Body.Stamina), Is.EqualTo((80, 85)));
        }

        // --- Mending ---

        [Test]
        public void TheAuraMendsWhoeverStandsWithinFiveMetresAndNobodyBeyond()
        {
            Scene t = Together(4.95);
            t.P.Health = t.Q.Health = 40; t.S.Run(10);
            Assert.That(t.Q.Health, Is.EqualTo(48).Within(0.05));
            Assert.That(t.P.Health, Is.EqualTo(48).Within(0.05), "herself included");
            t.Apart(5.05); t.S.Run(10);
            Assert.That(t.Q.Health, Is.EqualTo(48).Within(0.05));
            t.Q.Health = 99.9; t.Apart(1); t.S.Run(1);
            Assert.That(t.Q.Health, Is.EqualTo(100));
        }

        [Test]
        public void SeveralAurasDoNotAddUp()
        {
            Scene t = Together(2, CallingId.Professor);
            t.P.Health = t.Q.Health = 40; t.S.Run(10);
            Assert.That((t.P.Health, t.Q.Health), Is.EqualTo((48.0, 48.0)).Using<double>((a, b) => Math.Abs(a - b) < 0.05));
        }

        [Test]
        public void ItMendsSlowlyWhileABeastIsNear()
        {
            Scene t = Together();
            Beast b = Wake(t, 40);
            t.Q.Health = 40; t.S.Run(10);
            Assert.That(t.Q.Health, Is.EqualTo(42.5).Within(0.05));
            b.PutAt(t.P.Body.X, t.P.Body.Z + 60); t.Q.Health = 40; t.S.Run(10);
            Assert.That(t.Q.Health, Is.EqualTo(48).Within(0.05), "far away");
        }

        [Test]
        public void TheFallenAreNotMendedAndTheFallenAndTheAbsentMendNobody()
        {
            Scene t = Together();
            t.Other.Dev("fall"); t.S.Run(5);
            Assert.That((t.Q.Health, t.Q.IsUp), Is.EqualTo((0, false)));
            t.Q.Health = 40; t.Q.Body.Begin(ActionId.Move); t.A.Dev("fall"); t.S.Run(5);
            Assert.That(t.Q.Health, Is.EqualTo(40));
            t = Together();
            t.Q.Health = 40; t.A.Close(); t.S.Run(5);
            Assert.That(t.Q.Health, Is.EqualTo(40));
        }

        // --- The shadow ---

        [Test]
        public void TheChangeTakesAMomentAndSheStandsStillInIt()
        {
            Scene t = Together();
            t.Turn(AuraKind.Shadow);
            double x = t.P.Body.X;
            t.S.Run(1.3, () => t.A.Move(1, 0, Buttons.Sprint));
            Assert.That((t.P.Body.Action, t.P.Body.Aura), Is.EqualTo((ActionId.TurnShadow, AuraKind.Mending)));
            Assert.That(t.P.Body.X, Is.EqualTo(x).Within(0.01));
            EntityState seen = t.Other.Find(e => e.Id == t.A.Id);
            Assert.That((seen.Animation, seen.Aura), Is.EqualTo(("turn_shadow", (AuraKind?)AuraKind.Mending)));
            t.Run(0.4);
            Assert.That((t.P.Body.Action, t.A.Self.Aura, t.Other.Find(e => e.Id == t.A.Id).Aura), Is.EqualTo((ActionId.Move, (AuraKind?)AuraKind.Shadow, (AuraKind?)AuraKind.Shadow)));
            Assert.That(t.Other.Self.Aura, Is.Null);
            t.Run(Healing.TurnWait); t.Turn(AuraKind.Mending); t.Run(0.5);
            Assert.That(t.Other.Find(e => e.Id == t.A.Id).Animation, Is.EqualTo("turn_light"));
        }

        [Test]
        public void ABlowStrikesHerOutOfIt()
        {
            Scene t = Together();
            Beast b = Wake(t, 20);
            t.Turn(AuraKind.Shadow); t.Run(0.8);
            t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze(); t.Run(2);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
            t.BecomeTheShadow();
        }

        /// <summary>Surrounded by small ones she could never become the shadow, which is when she needs it. They still hurt her.</summary>
        [TestCase(FiendKind.Ribling, "ribling_nip", true)] [TestCase(FiendKind.Ribling, "ribling_spring", true)] [TestCase(FiendKind.Murmur, "murmur_grasp", true)] [TestCase(FiendKind.Reeve, "reeve_crook", false)]
        public void OnlyALeaderOrAGreatBeastStrikesHerOutOfTheChange(FiendKind kind, string blow, bool goesOn)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(CallingId.Professor);
            Fiend f = s.Puppets(p, kind, (0, 1.2)).Members[0];
            f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
            a.Send(new AuraMessage(AuraKind.Shadow)); s.Run(0.5, () => a.Aim(0));
            Assert.That(p.Body.Action, Is.EqualTo(ActionId.TurnShadow));
            for (int i = 0; i < 2; i++)
            {
                double before = p.Health;
                s.Strike(f, new Telegraph(-1 - i, f.Id, Moves.Get(blow), f.X, f.Z, Math.PI, s.Now, null) { X = f.X, Z = f.Z });
                Assert.That(p.Health, Is.LessThan(before), "it hurts all the same");
                if (!goesOn) { Assert.That(p.Body.Action, Is.Not.EqualTo(ActionId.TurnShadow)); s.Run(2, () => a.Aim(0)); Assert.That(p.Body.Aura, Is.EqualTo(AuraKind.Mending)); return; }
                Assert.That(p.Body.Action, Is.EqualTo(ActionId.TurnShadow)); s.Run(0.3, () => a.Aim(0));
            }
            s.Run(0.6, () => a.Aim(0));
            Assert.That(p.Body.Aura, Is.EqualTo(AuraKind.Shadow));
            s.Strike(f, new Telegraph(-9, f.Id, Moves.Get(blow), f.X, f.Z, Math.PI, s.Now, null) { X = f.X, Z = f.Z });
            Assert.That(p.Body.Action, Is.EqualTo(ActionId.Stagger), "as the shadow she is thrown off balance like anybody");
        }

        [Test]
        public void ItCannotBeChangedAgainAtOnce()
        {
            Scene t = Together();
            t.BecomeTheShadow(); t.Turn(AuraKind.Mending); t.Run(3);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Shadow));
            Assert.That(t.LastToast, Does.Contain("settled")); Assert.That(t.A.Self.AuraWait, Is.InRange(2.5, 3));
            t.Run(3); t.Turn(AuraKind.Mending); t.Run(1.6);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
            t.Turn(AuraKind.Shadow); t.Run(2);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
        }

        [Test]
        public void ItHarmsBeastsAndHerselfAndNobodyElse()
        {
            Scene t = Together();
            t.BecomeTheShadow();
            Beast near = Wake(t, 4);
            t.P.Health = 60; t.Q.Health = 40;
            double before = near.Health;
            t.Run(4);
            Assert.That(before - near.Health, Is.EqualTo(Healing.ShadowHarm * 4).Within(0.5));
            Assert.That(t.P.Health, Is.EqualTo(60 - Healing.ShadowCost * 4).Within(0.1));
            Assert.That(t.Q.Health, Is.EqualTo(40), "neither healed nor harmed");
            near.PutAt(t.P.Body.X, t.P.Body.Z + 5.2 + near.Species.Radius); before = near.Health; t.Run(2);
            Assert.That(near.Health, Is.EqualTo(before), "out of it");
        }

        [Test]
        public void ItLetsGoOfHerAtTwelveAndNeverKills()
        {
            Scene t = Together();
            t.BecomeTheShadow();
            Beast b = Wake(t, 4);
            t.P.Health = 15;
            double least = 100;
            t.S.Run(2.2, () => { least = Math.Min(least, t.P.Health); t.A.Aim(0); });
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.TurnLight), "by itself, although the last change was only just now");
            Assert.That(least, Is.EqualTo(Healing.ShadowLeaves).Within(1e-6));
            double left = b.Health; t.Run(0.8);
            Assert.That(b.Health, Is.EqualTo(left), "what costs nothing gives nothing");
            t.Run(1);
            Assert.That((t.P.Body.Aura, t.P.IsUp), Is.EqualTo((AuraKind.Mending, true)));
            Assert.That(t.P.Health, Is.GreaterThanOrEqualTo(Healing.ShadowLeaves));
            t.P.Health = 11; t.Run(Healing.TurnWait); t.P.Health = 11; t.Turn(AuraKind.Shadow); t.Run(2);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending)); Assert.That(t.LastToast, Does.Contain("too little left"));
        }

        /// <summary>A little healing is not a little more to pay with.</summary>
        [TestCase(0.0), TestCase(Healing.HerbHeals)]
        public void ItLetsGoOfHerAlthoughAnotherHealsHer(double herb)
        {
            Scene t = Together(2, CallingId.Professor);
            t.BecomeTheShadow();
            Beast b = Wake(t, 4);
            // A herb gives more than the shadow takes, so it matters only once she is below twelve, after a blow.
            t.P.Health = herb > 0 ? 11.9 : 12.1; t.P.Herb = herb; t.Run(0.2);
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.TurnLight));
            double left = b.Health; t.Run(1.2);
            Assert.That(b.Health, Is.EqualTo(left), "it harms nothing more");
            t.Run(0.4);
            Assert.That((t.P.Body.Aura, t.P.IsUp), Is.EqualTo((AuraKind.Mending, true)));
            Assert.That(t.P.Health, Is.GreaterThan(Healing.ShadowLeaves));
            // And it can be done again afterwards.
            t.P.Health = 60; t.Run(Healing.TurnWait); t.BecomeTheShadow(); left = b.Health; t.Run(1);
            Assert.That(b.Health, Is.LessThan(left)); Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Shadow));
        }

        [Test]
        public void ItLetsGoByItselfFromFourteenBesideAnotherProfessor()
        {
            Scene t = Together(2, CallingId.Professor);
            t.BecomeTheShadow(); t.P.Health = 14; t.Run(6);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
        }

        [Test]
        public void ItLetsGoEvenWhenABlowBreaksTheTurningBack()
        {
            Scene t = Together(2, CallingId.Professor);
            t.BecomeTheShadow();
            Beast b = Wake(t, 4);
            t.P.Health = 12.01; t.Run(0.3);
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.TurnLight));
            t.P.Health = 70; t.P.Body.Begin(ActionId.Stagger);
            double left = b.Health; t.Run(3);
            Assert.That(b.Health, Is.EqualTo(left)); Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
        }

        [Test]
        public void ABeastThatChangesItsMannerHardlyFeelsIt()
        {
            Scene t = Together();
            t.BecomeTheShadow();
            Beast b = Wake(t, 4);
            b.States.Go(Fight.Turn); t.P.Health = 60;
            double before = b.Health; t.Run(1);
            Assert.That(b.States.Current, Is.EqualTo(Fight.Turn));
            Assert.That(before - b.Health, Is.EqualTo(Healing.ShadowHarm * 0.2).Within(0.1));
        }

        [Test]
        public void ItSlaysAndTurnsBeastsAsABladeDoes()
        {
            Scene t = Together();
            t.BecomeTheShadow();
            Beast b = Wake(t, 4);
            b.Health = b.FullHealth * 0.6 + 1; t.Run(1);
            Assert.That((b.Manner, b.States.Current), Is.EqualTo((1, Fight.Turn)));
            b.Freeze(); b.Health = 1; t.Run(1);
            Assert.That(t.S.Slain, Does.Contain(CreatureKind.Hound));
            Assert.That(t.A.Self.Trophies.Single().Id, Is.EqualTo(TrophyId.HoundProfessor));
        }

        [Test]
        public void ItHuntsNothingFromBehindTheWardsOfATownAndNoFireMakesUpForIt()
        {
            Scene t = Together();
            t.BecomeTheShadow();
            t.A.Dev("tp", 0, -118); t.Run(0.2);
            Beast b = Wake(t, 3);
            b.PutAt(t.P.Body.X, t.P.Body.Z - 3); t.P.Health = 60;
            double before = b.Health; t.Run(2);
            Assert.That(b.Health, Is.EqualTo(before));
            Assert.That(t.P.Health, Is.EqualTo(57).Within(0.1), "rest inside walls does not pay for it");
        }

        [Test]
        public void WhoeverFallsAsAShadowRisesAsHerself()
        {
            Scene t = Together();
            t.BecomeTheShadow(); t.A.Dev("fall"); t.S.Run(0.2);
            Assert.That(t.P.Body.Aura, Is.EqualTo(AuraKind.Mending));
        }

        // --- The spell ---

        [Test]
        public void TheSpellHealsAnotherOrHerselfAndCostsAQuarter()
        {
            Scene t = Together(9);
            t.Q.Health = 30; t.P.Health = 30;
            t.Cast(t.Other); t.Run(0.2);
            Assert.That((t.P.Body.Action, t.P.Mana, t.Other.Find(e => e.Id == t.A.Id).Animation), Is.EqualTo((ActionId.Cast, 100.0, "cast")));
            t.Run(0.35);
            Assert.That(t.P.Mana, Is.EqualTo(75)); Assert.That(t.Q.Health, Is.LessThan(35));
            t.Run(1.6);
            Assert.That(t.Q.Health, Is.EqualTo(65).Within(0.01));
            Assert.That(t.Other.Events.OfType<CureEvent>().Select(e => (e.Kind, e.By, e.Target)), Is.EqualTo(new[] { (CureKind.Spell, t.A.Id, t.Other.Id) }));
            t.Run(1.2); double mine = t.P.Health; t.Cast(t.A); t.Run(2.1);
            Assert.That(t.P.Health - mine, Is.EqualTo(35 + 0.8 * 2.1).Within(0.1));
            Assert.That((t.P.Mana, t.A.Self.Mana, t.A.Self.MaxMana, t.Other.Self.MaxMana), Is.EqualTo((50, 50, 100, 0)));
        }

        [Test]
        public void ABlowDoesNotUndoItButBreaksTheCasting()
        {
            Scene t = Together(3);
            Beast b = Wake(t, 30);
            t.Q.Health = 60; t.Cast(t.Other); t.Run(0.6);
            t.S.Hit(b, t.Q, Moves.Get("hound_snap")); b.Freeze();
            double hurt = t.Q.Health, left = t.Q.Soothing; t.Run(1.6);
            Assert.That(left, Is.GreaterThan(30)); Assert.That(t.Q.Health, Is.EqualTo(hurt + left).Within(0.5));
            t.Run(2); t.Q.Health = 50; t.Cast(t.Other); t.Run(0.3);
            t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze(); t.Run(2);
            Assert.That(t.P.Mana, Is.EqualTo(75), "struck before it left her hands"); Assert.That(t.Q.Health, Is.LessThan(51));
        }

        /// <summary>Everything that is refused costs nothing, does nothing and says why.</summary>
        [Test]
        public void ItIsRefusedWithoutCost()
        {
            Scene t = Together(3);
            void Refused(string why, Bot? on = null)
            {
                double health = t.Q.Health, mana = t.P.Mana;
                t.A.Events.Clear(); t.A.Send(new CastMessage((on ?? t.Other).Id)); t.S.Run(0.1);
                Assert.That(t.LastToast, Does.Contain(why)); Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Move), why);
                Assert.That((t.P.Mana, t.Q.Soothing), Is.EqualTo((mana, 0.0)), why); Assert.That(t.Q.Health, Is.EqualTo(health).Within(0.2), why);
            }
            Refused("no wound"); Refused("You have no wound", t.A);
            t.Q.Health = 50; t.Apart(12.1); Refused("too far");
            t.Apart(3); t.A.Dev("mana", 24); t.S.Run(0.1); Refused("strength is spent"); t.A.Dev("mana", 100);
            t.Other.Dev("fall"); t.S.Run(0.1); Refused("fallen"); t.Q.Health = 50; t.Q.Body.Begin(ActionId.Move);
            t.A.Events.Clear(); t.A.Send(new CastMessage(424242)); t.S.Run(0.1); Assert.That(t.LastToast, Does.Contain("nobody"));
            t.Other.Events.Clear(); t.Other.Send(new CastMessage(t.Other.Id)); t.S.Run(0.1); Assert.That(t.Other.Toasts, Has.Some.Contains("no spells"));
            t.Other.Send(new AuraMessage(AuraKind.Shadow)); t.S.Run(2); Assert.That(t.Q.Body.Aura, Is.EqualTo(AuraKind.Mending));
            t.Cast(t.Other); t.Run(1.5); t.Q.Soothing = 0; Assert.That(t.P.Mana, Is.EqualTo(75));
            Refused("so soon"); t.Run(1.6); t.Q.Health = 20; t.Cast(t.Other); t.Run(1); Assert.That(t.P.Mana, Is.EqualTo(50), "after three seconds");
            t.Q.Soothing = 0; t.BecomeTheShadow(); t.Run(2); Refused("shadow heals nobody");
        }

        [Test]
        public void ItReachesTwelveMetresAndNotThroughAWall()
        {
            Scene t = Together(11.9);
            // A straight stretch of open ground, so that no trunk stands between them.
            for (double along = 900; !t.S.Physics.HasClearLine(t.P.Body.X, t.P.Body.Z, t.Q.Body.X, t.Q.Body.Z); along += 10) { t.A.Dev("road", along); t.S.Run(0.1); t.Apart(11.9); }
            t.Q.Health = 50; t.Cast(t.Other); t.Run(1);
            Assert.That(t.P.Mana, Is.EqualTo(75), t.LastToast);
            // On both sides of the wall of the city.
            t.Run(3); t.A.Dev("tp", 60, -Math.Sqrt(116.0 * 116 - 3600)); t.Other.Dev("tp", 64, -Math.Sqrt(125.0 * 125 - 4096)); t.S.Run(1);
            double mana = t.P.Mana;
            Assert.That(t.P.DistanceTo(t.Q.Body.X, t.Q.Body.Z), Is.LessThan(11.5));
            t.Q.Health = 50; t.A.Events.Clear(); t.Cast(t.Other); t.Run(1);
            Assert.That(t.LastToast, Does.Contain("cannot see")); Assert.That(t.P.Mana, Is.EqualTo(mana));
        }

        // --- Her strength ---

        [Test]
        public void OnlyComingHomeFromTheRoadGivesHerStrengthBack()
        {
            Scene t = Together();
            t.A.Dev("tp", 0, -100); t.S.Run(1); t.A.Dev("mana", 10);
            void Go(double z) { t.A.Dev("tp", 0, z); t.S.Run(1); }
            Go(-100); Assert.That(t.P.Mana, Is.EqualTo(10), "she was filled when she came in");
            Go(-125); Go(-100); Go(-175); Go(-100);
            Assert.That(t.P.Mana, Is.EqualTo(10), "in and out");
            Go(-181); Go(-125); Go(-119.5); Assert.That(t.P.Mana, Is.EqualTo(10), "not before the wall is behind her");
            Go(-100); Assert.That(t.P.Mana, Is.EqualTo(100));
            t.A.Dev("mana", 10); t.S.Run(30); Assert.That(t.P.Mana, Is.EqualTo(10), "and it does not come back by itself");
            LandPoint abbey = At(World.Map); t.A.Dev("tp", abbey.X, abbey.Z); t.S.Run(1);
            Assert.That((World.Map.IsSanctuary(t.P.Body.X, t.P.Body.Z), t.P.Mana), Is.EqualTo((true, 10)), "the abbey is no city");
        }

        private readonly struct LandPoint { public readonly double X, Z; public LandPoint(double x, double z) { X = x; Z = z; } }
        private static LandPoint At(WorldMap map) { Landmark l = map.FindLandmark("abbey")!; return new LandPoint(l.X, l.Z - 20); }

        [Test]
        public void SheWalksInThroughTheGateAndIsFilled()
        {
            Scene t = Together();
            t.A.Dev("time", 0.2); t.A.Dev("tp", 0, -185); t.S.Run(0.6); t.A.Dev("mana", 0);
            t.S.Run(30, () => t.A.Move(0, 1));
            Assert.That(World.Map.IsInsideWalls(t.P.Body.X, t.P.Body.Z), $"{t.P.Body.X}, {t.P.Body.Z}");
            Assert.That(t.P.Mana, Is.EqualTo(100)); Assert.That(t.A.Toasts, Has.Some.Contains("strength comes back"));
        }

        [Test]
        public void ManaIsSavedAndComingBackToTheGameGivesNone()
        {
            var persistence = new MemoryPersistence();
            GameServer s = World.Server(persistence: persistence, hunts: false);
            Bot a = Bot.Join(s, "Ada", null, CallingId.Professor);
            Assert.That(a.Self.Mana, Is.EqualTo(100), "a new character starts full");
            a.Dev("mana", 35); s.Run(0.6); a.Close(); s.SaveAll();
            Bot same = Bot.Join(s, "Ada", a.Token); s.Run(1);
            Assert.That(same.Self.Mana, Is.EqualTo(35), "the same evening, inside the city");
            same.Close(); s.SaveAll();
            GameServer later = World.Server(persistence: persistence, hunts: false);
            Bot back = Bot.Join(later, "Ada", a.Token, CallingId.Soldier); later.Run(1);
            Assert.That((back.Self.Mana, back.Self.Body.Calling), Is.EqualTo((35, CallingId.Professor)));
            // Whoever left the game out on the road has still earned it on coming home.
            back.Dev("tp", 0, -200); later.Run(1); back.Dev("tp", 0, -150); later.Run(1); back.Close(); later.SaveAll();
            GameServer last = World.Server(persistence: persistence, hunts: false);
            Bot home = Bot.Join(last, "Ada", a.Token); last.Run(1);
            Assert.That(home.Self.Mana, Is.EqualTo(35)); home.Dev("tp", 0, -100); last.Run(1);
            Assert.That(home.Self.Mana, Is.EqualTo(100));
        }

        [Test]
        public void OldSavesStillLoad()
        {
            CharacterSave old = SaveJson.ReadCharacter("{\"name\":\"Old\",\"hp\":95,\"weapon\":\"knife\",\"weapons\":[\"knife\"],\"inv\":{\"coin\":3},\"lore\":{},\"x\":0,\"y\":25,\"z\":-22,\"oil\":50,\"cls\":\"cook\"}")!;
            Assert.That((old.Calling, old.Health, old.HasRoamed), Is.EqualTo((CallingId.Cook, 95, false)));
            Assert.That(SaveJson.Write(old), Does.Not.Contain("mana"));
            // One from before there were callings may take up this one, with what she had, but not with more life than there is room for.
            const string token = "0123456789abcdef0123456789abcdef0123";
            var persistence = new MemoryPersistence();
            persistence.Characters[token] = "{\"name\":\"Old\",\"hp\":95,\"weapon\":\"spear\",\"weapons\":[\"spear\"],\"inv\":{\"coin\":333},\"lore\":{},\"x\":0,\"y\":25,\"z\":-22,\"oil\":50}";
            Bot a = Bot.Join(World.Server(persistence: persistence), "Old", token, CallingId.Professor);
            Assert.That((a.Self.Health, a.Self.Mana, a.Self.Pack[ItemId.Coin]), Is.EqualTo((80, 100, 333)));
            Assert.That(SaveJson.ReadCharacter("{\"name\":\"X\",\"cls\":\"professor\",\"mana\":900}")!.Mana, Is.EqualTo(100));
        }

        // --- Herbs ---

        [Test]
        public void OnlySheNoticesHealingHerbs()
        {
            Assert.That(Forage.Herbs(Played), Is.EqualTo(Played.Herbs)); Assert.That(Played.Herbs.Count, Is.InRange(25, 60)); Assert.That(World.Map.Herbs, Is.Empty);
            Assert.That(Played.Herbs.All(h => !Played.IsSanctuary(h.X, h.Z) && h.Item == ItemId.Yarrow));
            GameServer s = InThePlayedWorld();
            Bot[] all = new[] { CallingId.Professor, CallingId.Farmer, CallingId.Cook }.Select(c => Bot.Join(s, c.Name(), null, c)).ToArray();
            GatherSpot spot = Played.Herbs[0];
            foreach (Bot b in all) b.Dev("tp", spot.X + 0.5, spot.Z);
            s.Run(0.7);
            Thing herb = Enumerable.Range(0, s.Things.Count).Select(i => s.Things[i]).First(t => t.AtDawn > 0 && GameMath.Distance(t.X, t.Z, spot.X, spot.Z) < 6.1);
            foreach (Bot b in all) b.Dev("tp", herb.X + 0.5, herb.Z);
            s.Run(0.2);
            Assert.That(all.Select(b => b.Sees(e => e.Id == herb.Id)), Is.EqualTo(new[] { true, false, false }));
            all[1].Send(new InteractMessage(herb.Id)); all[2].Send(new InteractMessage(herb.Id)); s.Run(0.2);
            Assert.That(herb.Amount, Is.EqualTo(spot.Count));
            int before = all[0].Self.Pack[ItemId.Yarrow];
            all[0].Send(new InteractMessage(herb.Id)); s.Run(0.2);
            Assert.That((all[0].Self.Pack[ItemId.Yarrow], all[0].Sees(e => e.Id == herb.Id)), Is.EqualTo((before + spot.Count, false)));
        }

        [Test]
        public void HerbsGrowAgainAtDawnAndNotBeforeAndAreNotFilledUpByLoading()
        {
            var persistence = new MemoryPersistence();
            GameServer s = InThePlayedWorld(persistence);
            Bot a = Bot.Join(s, "Ada", null, CallingId.Professor);
            Thing herb = Enumerable.Range(0, s.Things.Count).Select(i => s.Things[i]).First(t => t.AtDawn > 0);
            a.Dev("tp", herb.X + 0.5, herb.Z); s.Run(0.7); a.Dev("tp", herb.X + 0.5, herb.Z); s.Run(0.1);
            a.Send(new InteractMessage(herb.Id)); s.Run(0.1);
            Assert.That(herb.Amount, Is.Zero);
            double day = s.Clock.Cycle.Length;
            a.Close(); s.SaveAll();
            GameServer again = InThePlayedWorld();
            again.Restore(persistence.LoadWorld());
            Thing same = again.Things.Find(herb.Id)!;
            Assert.That((same.AtDawn, same.Amount), Is.EqualTo((herb.AtDawn, 0)));
            int today = again.Clock.Day; double left = 0;
            while (same.Amount == 0 && left < day * 1.1) { again.Tick(); left += Simulation.Step; }
            Assert.That((same.Amount, again.Clock.Phase), Is.EqualTo((herb.AtDawn, DayPhase.Day)));
            Assert.That(left, Is.GreaterThan(day * 0.5)); Assert.That(again.Clock.Day, Is.InRange(today, today + 1));
        }

        [Test]
        public void SheCarriesSixAndOneServesEverybodyNear()
        {
            Scene t = Together(4.9);
            t.A.Dev("give yarrow", 50); t.S.Run(0.1);
            Assert.That(t.P.Pack[ItemId.Yarrow], Is.EqualTo(6));
            t.A.Send(new UseMessage(ItemId.Yarrow)); t.S.Run(0.1);
            Assert.That(t.P.Pack[ItemId.Yarrow], Is.EqualTo(6)); Assert.That(t.LastToast, Does.Contain("Nobody near you"));
            // As the shadow, so that nothing but the herb heals anybody.
            t.BecomeTheShadow(); t.P.Health = 30; t.Q.Health = 40;
            t.A.Send(new UseMessage(ItemId.Yarrow)); t.Run(4);
            Assert.That(t.Q.Health, Is.EqualTo(52.5).Within(0.2));
            Assert.That(t.P.Health, Is.EqualTo(30 + 12.5 - 6).Within(0.3));
            t.A.Send(new UseMessage(ItemId.Yarrow)); t.Run(0.1);
            Assert.That(t.P.Pack[ItemId.Yarrow], Is.EqualTo(5)); Assert.That(t.LastToast, Does.Contain("still at work"));
            t.Run(5);
            Assert.That(t.Q.Health, Is.EqualTo(65).Within(0.01));
            t.Apart(5.2); t.Q.Health = 40; t.A.Send(new UseMessage(ItemId.Yarrow)); t.Run(2);
            Assert.That(t.Q.Health, Is.EqualTo(40)); Assert.That(t.P.Pack[ItemId.Yarrow], Is.EqualTo(4));
        }

        [Test]
        public void ForOthersYarrowIsStillOnlyFood()
        {
            Scene t = Together(2);
            t.P.Health = t.Q.Health = 40; t.Other.Dev("give yarrow", 1); t.Apart(20); t.S.Run(0.1);
            t.Other.Send(new UseMessage(ItemId.Yarrow)); t.S.Run(0.1);
            Assert.That((t.Q.Health, t.Q.Herb), Is.EqualTo((52, 0)));
        }

        // --- Trophies ---

        private static Scene Wearing(TrophyId id)
        {
            Scene t = Together();
            t.A.Dev($"trophy {Trophies.Get(id).Beast.Name()}"); t.S.Run(0.2);
            Assert.That(t.A.Self.Worn, Is.EqualTo(new[] { id }));
            return t;
        }

        [Test]
        public void LeashKeepsTheLastOneHealedInTheAura()
        {
            Scene t = Wearing(TrophyId.HoundProfessor);
            t.Q.Health = 20; t.Apart(20); t.S.Run(5); Assert.That(t.Q.Health, Is.EqualTo(20));
            t.Apart(3); t.Cast(t.Other); t.Run(2.5); t.Apart(29); t.Q.Health = 20; t.S.Run(10);
            Assert.That(t.Q.Health, Is.EqualTo(28).Within(0.05));
            t.Apart(31); t.S.Run(10); Assert.That(t.Q.Health, Is.EqualTo(28).Within(0.05));
        }

        [Test]
        public void ThreadRunsOnToTheNextWound()
        {
            Scene t = Wearing(TrophyId.MarrowProfessor);
            Bot c = Bot.Join(t.S, "Cole", null, CallingId.Cook);
            ServerPlayer p = t.S.Player(c);
            t.Apart(6); p.Body.X = t.Q.Body.X + 6; p.Body.Z = t.Q.Body.Z; p.Body.Y = t.S.Physics.GroundHeight(p.Body.X, p.Body.Z); t.S.Run(0.1);
            t.Q.Health = 30; p.Health = 30; t.Cast(t.Other); t.Run(2.5);
            Assert.That((t.Q.Health, p.Health, t.P.Mana), Is.EqualTo((65.0, 47.5, 75.0)).Using<double>((x, y) => Math.Abs(x - y) < 0.05));
        }

        [Test]
        public void BriarsSlowBeastsWhileSheIsTheShadow()
        {
            Scene t = Wearing(TrophyId.WardenProfessor);
            ICreatureWorld w = t.S;
            Assert.That(w.IsMired(t.P.Body.X + 3, t.P.Body.Z), Is.False);
            t.BecomeTheShadow();
            Assert.That((w.IsMired(t.P.Body.X + 3, t.P.Body.Z), w.IsMired(t.P.Body.X + 6, t.P.Body.Z)), Is.EqualTo((true, false)));
        }

        [Test]
        public void HerNameLetsNothingTouchHerInTheChange()
        {
            Scene t = Wearing(TrophyId.VoiceProfessor);
            Beast b = Wake(t, 20);
            t.Turn(AuraKind.Shadow); t.Run(0.5); t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze();
            Assert.That((t.P.Health, t.P.Body.Action), Is.EqualTo((80, ActionId.TurnShadow)));
            t.Run(Healing.TurnWait + 1.2); t.Turn(AuraKind.Mending); t.Run(0.5);
            double before = t.P.Health; t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze();
            Assert.That(t.P.Health, Is.LessThan(before), "only at the second degree");
        }

        [Test]
        public void CandleGivesBackHalfOfWhatTheShadowTook()
        {
            Scene t = Wearing(TrophyId.SaintProfessor);
            t.BecomeTheShadow(); t.Q.Health = 40; t.Run(7);
            double took = t.P.ShadowTook;
            Assert.That(took, Is.GreaterThan(10));
            t.Turn(AuraKind.Mending); t.Run(1.6);
            Assert.That(t.Q.Health, Is.EqualTo(40 + (took + 1.5 * Healing.ShadowCost) / 2).Within(0.4));
        }

        // --- The way over the wire ---

        [Test]
        public void MessagesReadAsTheyWereWritten()
        {
            string Again(ClientMessage m) { var w = new JsonWriter(); ClientMessageJson.Write(m, w); return w.ToString(); }
            Assert.That(((CastMessage)ClientMessageJson.Read(Again(new CastMessage(7)))!).Target, Is.EqualTo(7));
            foreach (AuraKind k in new[] { AuraKind.Mending, AuraKind.Shadow }) Assert.That(((AuraMessage)ClientMessageJson.Read(Again(new AuraMessage(k)))!).To, Is.EqualTo(k));
            foreach (string bad in new[] { "{\"t\":\"cast\"}", "{\"t\":\"cast\",\"to\":-1}", "{\"t\":\"cast\",\"to\":1.5}", "{\"t\":\"cast\",\"to\":\"7\"}", "{\"t\":\"aura\"}", "{\"t\":\"aura\",\"to\":\"light\"}", "{\"t\":\"aura\",\"to\":1}", "{\"t\":\"aura\",\"to\":\"none\"}" })
                Assert.That(ClientMessageJson.Read(bad), Is.Null, bad);
        }

        [Test]
        public void SnapshotsArriveAsTheyWere()
        {
            Scene t = Together(3);
            var packers = new[] { t.A, t.Other }.Select(b => (Bot: b, In: new SnapshotPacker(), Out: new SnapshotUnpacker())).ToList();
            string Text(ServerMessage m) { var w = new JsonWriter(); ServerMessageJson.Write(m, w); return w.ToString(); }
            var auras = new HashSet<AuraKind?>(); var acts = new HashSet<string>();
            foreach ((Bot bot, SnapshotPacker p, SnapshotUnpacker u) in packers)
                bot.Arrived = m =>
                {
                    if (!(m is SnapshotMessage s)) return;
                    SnapshotMessage back = u.Unpack(p.Pack(s).Skip(4).ToArray()), read = (SnapshotMessage)ServerMessageReader.Read(Text(s))!;
                    Assert.That(Text(new SnapshotMessage(back.Tick, back.TimeMs, back.Self, Array.Empty<EntityState>(), back.World, back.Quest, back.Party, back.Telegraphs)), Is.EqualTo(Text(new SnapshotMessage(s.Tick, s.TimeMs, s.Self, Array.Empty<EntityState>(), s.World, s.Quest, s.Party, s.Telegraphs))));
                    Assert.That(Text(read), Is.EqualTo(Text(s)));
                    Assert.That((back.Self.Body.Calling, back.Self.Body.Aura, back.Self.Mana, back.Self.SpellWait, back.Self.AuraWait, back.Self.Answered), Is.EqualTo((s.Self.Body.Calling, s.Self.Body.Aura, s.Self.Mana, s.Self.SpellWait, s.Self.AuraWait, s.Self.Answered)));
                    foreach (EntityState e in s.Entities) { EntityState got = back.Entities.First(q => q.Id == e.Id); Assert.That((got.Aura, got.Calling, got.Animation), Is.EqualTo((e.Aura, e.Calling, e.Animation))); if (e.Id == t.A.Id) { auras.Add(got.Aura); acts.Add(got.Animation); } else Assert.That(got.Aura, Is.Null); }
                };
            t.Q.Health = 30; t.Cast(t.Other); t.Run(1.2); t.BecomeTheShadow(); t.Run(6); t.Turn(AuraKind.Mending); t.Run(2);
            Assert.That(auras, Is.EquivalentTo(new AuraKind?[] { AuraKind.Mending, AuraKind.Shadow })); Assert.That(acts, Is.SupersetOf(new[] { "cast", "turn_shadow", "turn_light", "move" }));
        }

        [Test]
        public void AFloodOfRequestsDoesNothingMoreThanOne()
        {
            Scene t = Together(3);
            t.Q.Health = 20;
            for (int i = 0; i < 200; i++) t.Cast(t.Other);
            t.Run(2.5);
            Assert.That((t.P.Mana, t.Q.Health < 60, t.A.Self.Answered, t.P.Asked.Count), Is.EqualTo((75, true, 200, 0)));
        }
    }
}

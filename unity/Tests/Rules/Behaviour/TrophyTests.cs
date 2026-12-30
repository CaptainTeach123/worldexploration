using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Twenty-five trophies: who gets them, how they are worn, and that each does what its text says.</summary>
    public sealed class TrophyTests
    {
        private static readonly Move Snap = Moves.Get("hound_snap"), Slam = Moves.Get("warden_slam");

        // --- The table ---

        [Test]
        public void EachHasAHistoryAndAnEffectOfItsOwn()
        {
            Assert.That(Trophies.All.Count, Is.EqualTo(25));
            Assert.That(Trophies.All.Select(t => t.Name).Distinct().Count(), Is.EqualTo(25));
            Assert.That(Trophies.All.Select(t => t.Effect).Distinct().Count(), Is.EqualTo(25));
            for (int i = 0; i < 25; i++)
            {
                Trophy t = Trophies.All[i];
                Assert.That((int)t.Id, Is.EqualTo(i));
                Assert.That(Trophies.For(t.Beast, t.Calling), Is.EqualTo(t.Id));
                Assert.That(t.Id.Name(), Is.EqualTo($"{t.Beast.Name()}_{t.Calling.Name()}"));
                Assert.That(Regex.Split(t.History, @"(?<=\.)\s").Length, Is.EqualTo(2), t.Name);
                Assert.That(t.Effect, Does.Not.Match("%|per cent"), "never a plain bonus to a number");
                Assert.That(t.Call != null, Is.EqualTo(t.Wait > 0), t.Name);
            }
        }

        // --- Getting and wearing ---

        [Test]
        public void GoToEverybodyWhoTookPartForTheirOwnCallingTheFallenIncludedAndTheAbsentNot()
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            List<Bot> bots = Names.Callings.All.Take(Simulation.MaxPlayers).Select(c => Bot.Join(s, c.Name(), null, c)).ToList();
            for (int i = 0; i < 4; i++) bots[i].Dev("road", 1500 + i);
            s.Run(2); bots[0].Dev("summon marrow", 0, 9);
            Beast b = s.BeastOf(CreatureKind.Marrow);
            b.States.Go(Fight.Close); b.Freeze();
            for (int i = 0; i < 3; i++) s.Wound(b, s.Player(bots[i]), 5, WeaponId.Sword, false, 0);
            b.Freeze(); s.Run(2);
            bots[1].Dev("fall"); bots[2].Dev("road", 4000); s.Run(0.3);
            s.Kill(b, bots[0]); s.Run(0.2);
            Assert.That(bots[0].Self.Trophies.Select(t => t.Id), Is.EqualTo(new[] { TrophyId.MarrowSoldier }));
            Assert.That((bots[1].Self.Health, bots[1].Self.Trophies.Single().Id), Is.EqualTo((0, TrophyId.MarrowMerchant)));
            Assert.That(bots[2].Self.Trophies, Is.Empty, "the farmer has gone far away");
            // The cook only stood near, but for the whole of the fight.
            Assert.That(bots[3].Self.Trophies.Single().Id, Is.EqualTo(TrophyId.MarrowCook));
            Assert.That(bots[3].Events.OfType<TrophyEvent>().Count(), Is.EqualTo(1));
            Assert.That(bots[0].Self.Worn, Is.EqualTo(new[] { TrophyId.MarrowSoldier }));
            Assert.That((s.Slain.Contains(CreatureKind.Marrow), b.Asleep, bots[0].Saw(BeastDeed.Slain)), Is.EqualTo((true, true, true)));
        }

        [Test]
        public void DeepenOnASecondKillAndPayInCoinAfterThat()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "D");
            int coin = a.Self.Pack[ItemId.Coin];
            for (int i = 0; i < 3; i++) a.Dev("trophy hound");
            s.Run(0.2);
            Assert.That((a.Self.Trophies.Single().Degree, a.Events.OfType<TrophyEvent>().Count(), a.Self.Pack[ItemId.Coin]), Is.EqualTo((2, 2, coin + 90)));
        }

        [Test]
        public void AreWornThreeAtATimeOnlyFromWhatIsOwnedAndOnlyAtRest()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound, 90);
            foreach (CreatureKind k in Names.Creatures.All) a.Dev($"trophy {k.Name()}");
            s.Run(0.3);
            TrophyId[] all = Names.Creatures.All.Select(k => Trophies.For(k, CallingId.Soldier)).ToArray();
            void Wear(params TrophyId[] worn) { a.Send(new WearMessage(worn)); s.Run(0.2); }
            Assert.That(a.Self.Worn, Is.EqualTo(all.Take(3)));
            Wear(all[4]);
            Assert.That(a.Self.Worn, Is.EqualTo(all.Take(3)), "not in the open");
            a.Dev("tp", 0, -20); s.Run(0.2); Wear(all[4], all[3]);
            Assert.That(a.Self.Worn, Is.EqualTo(new[] { all[4], all[3] }));
            Wear(all[0], all[1], all[2], all[3]); Wear(all[0], all[0]); Wear(TrophyId.HoundCook); Wear((TrophyId)77);
            Assert.That(a.Self.Worn, Is.EqualTo(new[] { all[4], all[3] }));
        }

        [Test]
        public void AreKeptInTheSaveWithTheirDegreeAndTheirSilence()
        {
            var persistence = new MemoryPersistence();
            GameServer s = World.Server(persistence: persistence);
            Bot a = Bot.Join(s, "Keep", null, CallingId.Farmer);
            a.Dev("trophy marrow"); a.Dev("trophy marrow"); a.Dev("trophy saint"); a.Send(new RiteMessage()); s.Run(1); s.SaveAll();
            GameServer t = World.Server(persistence: persistence);
            Bot b = Bot.Join(t, "Keep", a.Token);
            Assert.That(b.Self.Trophies.Select(q => (q.Id, q.Degree)), Is.EqualTo(new[] { (TrophyId.MarrowFarmer, 2), (TrophyId.SaintFarmer, 1) }));
            Assert.That(b.Self.Worn.Count, Is.EqualTo(2));
            Assert.That(b.Self.Rites.Single().Left, Is.InRange(50, 55));
        }

        // --- What each does ---

        private sealed class Scene
        {
            public GameServer S = null!;
            public Bot A = null!, Other = null!;
            public Beast B = null!;
            public ServerPlayer P = null!, Q = null!;

            public double Strike(double damage = 10) { double before = B.Health; S.Wound(B, P, damage, WeaponId.Sword, false, 0); return before - B.Health; }
            public void Hit(ServerPlayer p, Move? m = null) { S.Hit(B, p, m ?? Snap); B.Freeze(); }
            public void Rite(TrophyId? id = null) { A.Send(new RiteMessage(id)); S.Run(0.1); }
        }

        /// <summary>Somebody who wears one trophy, a merchant beside them, and a beast that does nothing.</summary>
        private static Scene Wearing(TrophyId id, CreatureKind kind = CreatureKind.Saint, double distance = 5, double apart = 2)
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            Bot a = Bot.Join(s, "A", null, Trophies.Get(id).Calling), o = Bot.Join(s, "O", null, CallingId.Merchant);
            a.Dev("road", 1240); s.Run(2); a.Dev($"trophy {Trophies.Get(id).Beast.Name()}");
            o.Dev("tp", a.Self.Body.X + apart, a.Self.Body.Z); s.Run(0.3);
            a.Dev($"summon {kind.Name()}", 0, distance);
            Beast b = s.BeastOf(kind);
            b.States.Go(Fight.Close); b.Freeze(); s.Run(0.1);
            var scene = new Scene { S = s, A = a, Other = o, B = b, P = s.Player(a), Q = s.Player(o) };
            scene.P.Health = scene.Q.Health = 100;
            return scene;
        }

        [Test]
        public void CollarTakesACompanionsBlowOnTheGuardFromAnySide()
        {
            Scene t = Wearing(TrophyId.HoundSoldier);
            Hunt.FaceUp(t.P, t.B, ActionId.Block); t.P.Body.Yaw += System.Math.PI;
            t.Hit(t.Q);
            Assert.That(t.Q.Health, Is.EqualTo(100));
            Assert.That(t.P.Health, Is.InRange(80, 99.9));
            t.P.Body.Action = ActionId.Move; t.Hit(t.Q);
            Assert.That(t.Q.Health, Is.LessThan(100));
        }

        [Test]
        public void PurseTakesTheCoinInPlaceOfTheLife()
        {
            Scene t = Wearing(TrophyId.HoundMerchant);
            t.P.Pack[ItemId.Coin] = 50; t.P.Health = 5; t.Hit(t.P);
            Assert.That((t.P.IsUp, t.P.Pack[ItemId.Coin]), Is.EqualTo((true, 0)));
            t.S.Run(1.5); t.Hit(t.P);
            Assert.That(t.P.IsUp, Is.False);
        }

        [Test]
        public void ForepawsRunWithoutBreathAndSeeWhatHides()
        {
            Scene t = Wearing(TrophyId.HoundFarmer);
            t.B.Hidden = true; t.S.Run(2, () => t.A.Move(0, -1, Buttons.Sprint));
            Assert.That(t.A.Self.Body.Stamina, Is.EqualTo(Stamina.Max));
            Assert.That(t.A.Self.Tracks!.Count, Is.EqualTo(1));
            Assert.That(t.Other.Self.Tracks, Is.Null);
        }

        [Test]
        public void KettleFeedsAllWhenOneEats()
        {
            Scene t = Wearing(TrophyId.HoundCook);
            t.A.Dev("hush"); t.Q.Health = 30; t.Q.Food = 20; t.P.Food = 20; t.A.Dev("give stew", 1);
            int before = t.P.Pack[ItemId.Stew];
            t.A.Send(new UseMessage(ItemId.Stew)); t.S.Run(0.1);
            Assert.That(t.Q.Health, Is.GreaterThan(80)); Assert.That(t.Q.Food, Is.GreaterThan(90));
            Assert.That(t.P.Pack[ItemId.Stew], Is.EqualTo(before - 1));
        }

        [Test]
        public void NetHoldsABeastInFrontAndNotAgainAtOnce()
        {
            Scene t = Wearing(TrophyId.MarrowSoldier);
            Hunt.FaceUp(t.P, t.B); t.Rite();
            Assert.That((t.B.States.Current, t.B.Timer), Is.EqualTo((Fight.Reel, 3)));
            t.B.Freeze(); t.Rite();
            Assert.That(t.B.States.Current, Is.Not.EqualTo(Fight.Reel));
            Assert.That(t.A.Self.Rites.Single().Left, Is.GreaterThan(60));
        }

        [Test]
        public void LedgerOpensTheLastShopFromAnywhereByAFireAndOutOfDanger()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "M", null, CallingId.Merchant);
            a.Dev("trophy marrow"); a.Dev("tp", World.Inn.X, World.Inn.Z); s.Run(0.4); int trader = s.Visit(a, World.Bram);
            a.Dev("road", 1240); s.Run(0.4); a.Events.Clear();
            a.Send(new RiteMessage()); s.Run(0.2);
            Assert.That(a.Events.OfType<ShopEvent>(), Is.Empty, "no fire");
            a.Dev("give wood", 6); a.Send(new CampMessage()); s.Run(0.2); a.Send(new RiteMessage()); s.Run(0.2);
            Assert.That(a.Shop.Trader, Is.EqualTo(trader));
            int bread = a.Self.Pack[ItemId.Bread];
            a.Send(new BuyMessage(trader, ItemId.Bread)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Bread], Is.EqualTo(bread + 1));
            a.Dev("road", 1300); s.Run(0.2); a.Send(new BuyMessage(trader, ItemId.Bread)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Bread], Is.EqualTo(bread + 1), "the book was left behind");
        }

        [Test]
        public void SiltRaisesReedsThatBeastsWadeThrough()
        {
            Scene t = Wearing(TrophyId.MarrowFarmer);
            t.Rite();
            Assert.That(t.A.Sees(e => e.Kind == EntityKind.Reeds));
            double x = t.B.X, z = t.B.Z;
            for (int i = 0; i < 15; i++) t.B.MoveTo(t.B.X, t.B.Z + 20, 4, Simulation.Step);
            Assert.That(t.B.DistanceTo(x, z), Is.LessThan(1.2));
            t.S.Run(13);
            Assert.That(((ICreatureWorld)t.S).IsMired(t.B.X, t.B.Z), Is.False);
        }

        [Test]
        public void LadleRaisesTheFallenInASecondAndWell()
        {
            Scene t = Wearing(TrophyId.MarrowCook);
            t.Other.Dev("fall"); t.S.Run(0.1);
            Assert.That(t.Q.IsUp, Is.False);
            t.A.Send(new InteractMessage(t.Other.Id)); t.S.Run(1.3);
            Assert.That(t.Q.Health, Is.GreaterThanOrEqualTo(70));
        }

        [Test]
        public void SplinterBlocksEverythingOnceItHasTakenRoot()
        {
            Scene t = Wearing(TrophyId.WardenSoldier);
            Hunt.FaceUp(t.P, t.B, ActionId.Block, 0.4); t.Hit(t.P, Slam);
            double open = 100 - t.P.Health;
            Hunt.FaceUp(t.P, t.B, ActionId.Block, 1); t.P.Body.Stamina = 5; t.Hit(t.P, Slam);
            Assert.That(100 - t.P.Health, Is.LessThan(open * 0.4));
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Block));
        }

        [Test]
        public void AgreementDoublesTheHarmGivenAndKillsForAnyTaken()
        {
            Scene t = Wearing(TrophyId.WardenMerchant);
            double before = t.Strike(); t.Rite();
            Assert.That(t.A.Self.IsUnderPact);
            Assert.That(t.Strike() / before, Is.EqualTo(2.2).Within(0.01));
            t.Hit(t.P);
            Assert.That(t.P.IsUp, Is.False);
        }

        [Test]
        public void GraftGrowsAGroveThatMends()
        {
            Scene t = Wearing(TrophyId.WardenFarmer);
            t.A.Dev("hush"); t.A.Dev("give rowan", 1); t.P.Health = t.Q.Health = 40; t.A.Send(new UseMessage(ItemId.Rowan)); t.S.Run(5);
            Assert.That((t.P.Health > 52, t.Q.Health > 52), Is.EqualTo((true, true)));
        }

        [Test]
        public void WarmStoneNeedsOnePieceOfWoodQuickensBreathAndDefiesWater()
        {
            Scene t = Wearing(TrophyId.WardenCook);
            t.P.Pack[ItemId.Wood] = 1; t.A.Send(new CampMessage()); t.S.Run(0.3);
            EntityState fire = t.A.Find(e => e.Kind == EntityKind.Fire);
            Assert.That((t.A.Self.Body.Boons, t.Other.Self.Body.Boons), Is.EqualTo((Boons.Warm, Boons.Warm)));
            ((ICreatureWorld)t.S).Announce(t.B, Moves.Get("marrow_flood"), fire.X, fire.Z - 1, 0, null);
            t.S.Run(2.5);
            Assert.That(t.A.Find(e => e.Id == fire.Id).Light, Is.GreaterThan(0));
        }

        [Test]
        public void TamsAnswerLaysTheBeastBareAfterAParry()
        {
            Scene t = Wearing(TrophyId.VoiceSoldier, CreatureKind.Voice, 3);
            double before = t.Strike();
            Hunt.FaceUp(t.P, t.B, ActionId.Block, 0.05); t.S.Hit(t.B, t.P, Snap);
            t.B.RiposteUntil = 0;
            Assert.That(t.P.Health, Is.EqualTo(100));
            Assert.That(t.Strike() / before, Is.GreaterThan(2.5));
        }

        [Test]
        public void TongueGivesTheBeastSomethingElseToHunt()
        {
            Scene t = Wearing(TrophyId.VoiceMerchant);
            t.Rite();
            Assert.That(Fight.Quarry(t.B)!.IsDecoy);
            t.S.Run(7);
            Assert.That(Fight.Quarry(t.B)!.IsDecoy, Is.False);
        }

        [Test]
        public void HoodHidesWhoeverStandsStillForAWhile()
        {
            Scene t = Wearing(TrophyId.VoiceFarmer);
            t.Other.Dev("road", 4000); t.S.Run(0.2, () => t.A.Move(1, 0)); t.S.Run(0.5, () => t.A.Move(0, 0));
            // They stood still before the test began.
            t.P.Charm.SeenUntil = 0;
            Assert.That(Fight.Quarry(t.B), Is.Not.Null);
            t.S.Run(2); Assert.That(Fight.Quarry(t.B), Is.Null); Assert.That(t.A.Self.IsOverlooked);
            t.S.Run(8); Assert.That(Fight.Quarry(t.B), Is.Not.Null, "it does not last");
            t.S.Run(13); Assert.That(Fight.Quarry(t.B), Is.Null);
            t.S.Run(0.3, () => t.A.Move(1, 0)); Assert.That(Fight.Quarry(t.B), Is.Not.Null, "they moved");
        }

        [Test]
        public void SupperBellMendsAllHoldsBackDeathAndIsATrueBell()
        {
            Scene t = Wearing(TrophyId.VoiceCook);
            t.P.Health = 40; t.Other.Dev("fall"); t.S.Run(20);
            double left = t.Other.Self.TimeLeft!.Value;
            t.Rite(); t.S.Run(0.1);
            Assert.That(t.P.Health, Is.GreaterThanOrEqualTo(65));
            Assert.That(t.Other.Self.TimeLeft!.Value, Is.GreaterThan(left + 15));
            Assert.That(t.B.States.Current, Is.EqualTo(Fight.Bow));
        }

        [Test]
        public void CandleCrownLetsNothingFellThemNearDeathOnceANight()
        {
            Scene t = Wearing(TrophyId.SaintSoldier);
            t.P.Health = 50; t.Hit(t.P);
            Assert.That(t.A.Self.IsSpared || t.P.Charm.CrownUntil > t.S.Now);
            t.Hit(t.P, Slam); t.Hit(t.P, Slam);
            Assert.That(t.P.IsUp);
            t.S.Run(12); t.Hit(t.P, Slam); t.Hit(t.P, Slam);
            Assert.That(t.P.IsUp, Is.False);
        }

        [Test]
        public void IndulgenceBuysTheFallenBackOrClosesOnesOwnWounds()
        {
            Scene t = Wearing(TrophyId.SaintMerchant, apart: 12);
            t.P.Pack[ItemId.Coin] = 70; t.Other.Dev("fall"); t.S.Run(0.1); t.Rite();
            Assert.That((t.Q.Health > 50, t.P.Pack[ItemId.Coin]), Is.EqualTo((true, 40)));
            t.S.Run(41); t.P.Health = 20; t.Rite();
            Assert.That((t.P.Health, t.P.Pack[ItemId.Coin]), Is.EqualTo((100, 10)));
        }

        [Test]
        public void ThornsHoldTheBeastAtTheFifthBlow()
        {
            Scene t = Wearing(TrophyId.SaintFarmer);
            for (int i = 0; i < 4; i++) t.Strike(1);
            Assert.That(t.B.States.Current, Is.Not.EqualTo(Fight.Reel));
            t.Strike(1);
            Assert.That(t.B.States.Current, Is.EqualTo(Fight.Reel));
        }

        [Test]
        public void ThirteenthPlateSparesWhoeverAteACookedMealOnce()
        {
            Scene t = Wearing(TrophyId.SaintCook);
            t.Other.Dev("food", 10); t.Other.Dev("give stew", 1); t.Other.Send(new UseMessage(ItemId.Stew)); t.S.Run(0.1);
            Assert.That(t.Other.Self.IsSpared);
            t.Q.Health = 5; t.Hit(t.Q);
            Assert.That(t.Q.IsUp);
            t.S.Run(1.4); t.Q.Health = 5; t.Hit(t.Q);
            Assert.That(t.Q.IsUp, Is.False);
        }

        [Test]
        public void PredictionStaysExactWithThoseThatChangeHowABodyMoves()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "P", null, CallingId.Farmer);
            a.Dev("trophy hound"); s.Run(0.3);
            var physics = new PlainPhysics(World.Map);
            Body body = a.Self.Body.Copy();
            Assert.That(body.Boons, Is.EqualTo(Boons.Fleet));
            void Step(int i, double mx, double mz, Buttons buttons) { var c = new InputCommand(i, mx, mz, 3, buttons); PlayerStep.Run(body, c, physics); a.Send(new InputMessage(c)); s.Tick(); }
            for (int i = 0; i < 120; i++) Step(i + 1, System.Math.Sin(i / 25.0), -1, i > 10 && i < 100 ? Buttons.Sprint : i == 105 ? Buttons.Dodge : Buttons.None);
            // Pulled by a net, both sides still agree from the moment at which the server says so.
            Body real = s.Player(a).Body;
            foreach (Body b in new[] { body, real }) { b.Begin(ActionId.Drag); b.DodgeX = 6; b.DodgeZ = -4; }
            for (int i = 0; i < 20; i++) Step(200 + i, 0, 0, Buttons.None);
            Assert.That((body.X, body.Z, body.Stamina, body.Action), Is.EqualTo((real.X, real.Z, real.Stamina, real.Action)));
        }
    }
}

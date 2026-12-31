using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// "Make a veteran class that is missing an arm but in its place he has a grappling hook he can shoot and pull enemies in
    /// and he is able to push enemies more than other classes as well as being able to take more damage than most. He should
    /// also use a rapier by default and use fencing style attacks."
    /// </summary>
    public sealed class VeteranTests
    {
        private static readonly Calling Him = Callings.Get(CallingId.Veteran), Soldier = Callings.Get(CallingId.Soldier);
        private static readonly Weapon Rapier = Weapons.Get(WeaponId.Rapier);

        private sealed class Scene
        {
            public GameServer S = null!;
            public Bot A = null!;
            public ServerPlayer P = null!;
            public Walled Ground = null!;
            public Pack K = null!;

            public void Tick(double yaw = 0, Buttons buttons = Buttons.None, double x = 0, double z = 0) => S.Tick(A, yaw, buttons, x, z);
            public void Run(double seconds, double yaw = 0) { for (int i = 0; i < Math.Round(seconds * 30); i++) Tick(yaw); }
            public Fiend[] Put(FiendKind kind, params (double X, double Z)[] at)
            {
                K = S.Puppets(P, kind, at);
                foreach (Fiend f in K.Members) { f.Order = new Order { Gait = Gait.Hold, Prey = P.Id }; f.LookBack(0, 1); }
                return K.Members.ToArray();
            }
            public void Shoot(double yaw = 0) { A.Send(new HookMessage(yaw)); Tick(yaw); }
            /// <summary>Runs until it has hold of something, or for a second.</summary>
            public bool Catches(double yaw = 0) { Shoot(yaw); for (int i = 0; i < 30 && P.Body.HookHolds == 0; i++) Tick(yaw); return P.Body.HookHolds != 0; }
            public double Far(Fiend f) => P.DistanceTo(f.X, f.Z);
            public string LastToast => A.Toasts.LastOrDefault() ?? "";
            public EntityState? Hook => A.Entities.Where(e => e.Kind == EntityKind.Hook).Select(e => (EntityState?)e).SingleOrDefault();
        }

        /// <summary>On the open road at night, with the bodies of the new night and nothing else about.</summary>
        private static Scene Road(CallingId calling = CallingId.Veteran, double along = 1240, bool hunts = false)
        {
            var t = new Scene();
            var options = new GameServerOptions { Cycle = Hunt.EndlessNight, Pace = Pace.Default, Seed = 1337, AllowDevCommands = true, Hunts = true, Physics = map => t.Ground = new Walled(map) };
            t.S = new GameServer(World.Map, options);
            if (!hunts) t.S.Quiet();
            t.A = Bot.Join(t.S, "A", null, calling);
            t.A.Dev("road", along); t.S.Run(0.5);
            t.P = t.S.Player(t.A);
            t.Run(0.3);
            return t;
        }

        private static Beast Wake(Scene t, CreatureKind kind, double distance)
        {
            t.A.Dev($"summon {kind.Name()}", 0, distance); t.Tick();
            Beast b = t.S.BeastOf(kind);
            b.Freeze(); b.PutAt(t.P.Body.X, t.P.Body.Z + distance); b.Settle(1);
            return b;
        }

        // --- Who he is ---

        [Test]
        public void HeBearsMoreThanAnybodyAndIsNotABetterSoldier()
        {
            foreach (Calling c in Names.Callings.All.Where(c => c != CallingId.Veteran).Select(Callings.Get))
            {
                Assert.That(Him.Health, Is.GreaterThan(c.Health)); Assert.That(Him.Health / Him.Hide, Is.GreaterThan(c.Health / c.Hide * 1.15), c.Name);
                Assert.That(Him.Push, Is.GreaterThan(c.Push)); Assert.That((c.HasHook, c.Push), Is.EqualTo((false, 1.0)));
            }
            Assert.That(Soldier.Hide, Is.LessThan(Him.Hide)); Assert.That(Soldier.Might, Is.GreaterThan(Him.Might)); Assert.That(Soldier.Guard, Is.LessThan(Him.Guard));
            Assert.That(Soldier.ParryTime, Is.GreaterThan(Fencing.ParryTime)); Assert.That(Soldier.Breath, Is.GreaterThan(Him.Breath)); Assert.That(Soldier.Effort, Is.LessThan(Him.Effort));
            Assert.That(Soldier.Weapons.Any(w => Weapons.Get(w).Ranged)); Assert.That(Him.Weapons, Is.EqualTo(new[] { WeaponId.Rapier }));
            Assert.That((Him.Mana, (int)CallingId.Veteran, (int)WeaponId.Rapier), Is.EqualTo((0.0, 5, 5)), "last in their lists, so that saves and recordings hold");
        }

        [Test]
        public void WhatWantsTwoHandsIsRefusedInWordsAndCostsNothing()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "V", null, CallingId.Veteran), b = Bot.Join(s, "M", null, CallingId.Merchant);
            foreach (Bot who in new[] { a, b })
            {
                who.Dev("give coin", 90); who.Dev("tp", TownSmith(s).X, TownSmith(s).Z); s.Run(0.3);
                s.Visit(who, TownSmith(s).Info.Name);
            }
            int coin = a.Self.Pack[ItemId.Coin];
            foreach (WeaponId w in new[] { WeaponId.Spear, WeaponId.Crossbow })
            {
                a.Send(new BuyMessage(TownSmith(s).Id, w)); s.Run(0.2);
                Assert.That(a.Toasts.Last(), Is.EqualTo("It wants two hands.")); Assert.That((a.Self.Pack[ItemId.Coin], a.Self.Weapons.Count), Is.EqualTo((coin, 1)));
                a.Send(new EquipMessage(w)); s.Run(0.1);
                Assert.That(a.Self.Body.Weapon, Is.EqualTo(WeaponId.Rapier));
            }
            a.Send(new BuyMessage(TownSmith(s).Id, WeaponId.Axe)); b.Send(new BuyMessage(TownSmith(s).Id, WeaponId.Rapier)); s.Run(0.2);
            Assert.That(a.Self.Weapons, Does.Contain(WeaponId.Axe)); Assert.That(b.Self.Weapons, Does.Contain(WeaponId.Rapier), "others may learn it too");
        }

        private static Townsperson TownSmith(GameServer s) => s.Townspeople.First(t => t.Info.Id == "smith");

        [Test]
        public void HeAndHisRapierAreKeptAndNoWeaponForTwoHandsComesOutOfASave()
        {
            var kept = new MemoryPersistence();
            GameServer s = World.Server(persistence: kept, hunts: false);
            Bot a = Bot.Join(s, "V", null, CallingId.Veteran);
            ServerPlayer p = s.Player(a);
            p.Health = 125; p.Weapons = new[] { WeaponId.Rapier, WeaponId.Spear }; s.SaveAll();
            GameServer t = World.Server(persistence: kept, hunts: false);
            Bot b = Bot.Join(t, "V", a.Token);
            Assert.That((b.Self.Body.Calling, b.Self.Body.Weapon, b.Self.MaxHealth, b.Self.HasHook), Is.EqualTo((CallingId.Veteran, WeaponId.Rapier, 130, true)));
            Assert.That(b.Self.Health, Is.EqualTo(125).Within(0.5)); Assert.That(b.Self.Weapons, Is.EqualTo(new[] { WeaponId.Rapier }));
        }

        [Test]
        public void HeIsGreetedByThoseWhoGreetTheProfessorAndHasFourTraits()
        {
            string[] who = World.Server().Townspeople.Select(t => t.Info.Id).Where(id => Greetings.For(id, CallingId.Professor) != null).Distinct().ToArray();
            Assert.That(who, Has.Length.EqualTo(5));
            foreach (string id in who) Assert.That(Greetings.For(id, CallingId.Veteran), Is.Not.Null, id);
            Assert.That((Him.Perks.Count, Him.Story.Count), Is.EqualTo((4, 2)));
        }

        // --- Weight ---

        [Test]
        public void HeWeighsHalfAsMuchAgainInEveryPosture()
        {
            Body b = new Body { Calling = CallingId.Veteran }, o = new Body { Calling = CallingId.Farmer };
            foreach (ActionId act in new[] { ActionId.Move, ActionId.Block, ActionId.Dodge })
            {
                b.Action = o.Action = act;
                Assert.That(Bodies.WeightOf(b), Is.EqualTo(Bodies.WeightOf(o) * 1.5).Within(1e-9), act.ToString());
                Assert.That(Bodies.WeightOf(b), Is.LessThanOrEqualTo(Bodies.Leader), "a leader still moves him");
            }
            Assert.That(Bodies.WeightOf(new Body { Calling = CallingId.Veteran, Action = ActionId.Haul }), Is.EqualTo(2.4).Within(1e-9));
        }

        [Test]
        public void HisShoulderHisDodgeAndHisHeavyThrustThrowSmallOnesFurther()
        {
            double Thrown(CallingId who, Buttons how)
            {
                Scene t = Road(who);
                Fiend f = t.Put(FiendKind.Ribling, (0.15, 2.4))[0];
                double x = f.X, z = f.Z;
                t.P.Body.Weapon = WeaponId.Knife;
                for (int i = 0; i < 24; i++) t.Tick(0, how == Buttons.Dodge ? i == 6 ? how : Buttons.None : how, 0, 1);
                return GameMath.Distance(x, z, f.X, f.Z);
            }
            foreach (Buttons how in new[] { Buttons.Sprint, Buttons.Dodge })
            {
                double his = Thrown(CallingId.Veteran, how), theirs = Thrown(CallingId.Soldier, how);
                TestContext.Out.WriteLine($"{how}: his {his:F2} m, that of others {theirs:F2} m");
                Assert.That(his, Is.InRange(theirs * 1.25, theirs * 1.8));
            }
            double Blown(CallingId who)
            {
                Scene t = Road(who);
                Fiend f = t.Put(FiendKind.Murmur, (0, 1.6))[0];
                double z = f.Z;
                t.S.Land(f, new Blow { By = t.P, Harm = 5, Weapon = WeaponId.Sword, Stagger = 0.65, Flags = BlowFlags.First | BlowFlags.Heavy }); t.Run(0.8);
                return f.Z - z;
            }
            Assert.That(Blown(CallingId.Veteran), Is.EqualTo(Blown(CallingId.Merchant) * 1.5).Within(0.25));
        }

        [Test]
        public void APressMovesHimLessAndHisTouchHarmsNobody()
        {
            double Pushed(CallingId who, Buttons held)
            {
                Scene t = Road(who);
                Fiend[] all = t.Put(FiendKind.Ribling, (-0.6, 0.9), (0, 0.9), (0.6, 0.9));
                double z = t.P.Body.Z, health = all.Sum(f => f.Health);
                for (int i = 0; i < 60; i++) { for (int n = 0; n < 3; n++) all[n].Order = new Order { Gait = Gait.Press, Prey = t.P.Id, Side = (n - 1) * 1.06 }; t.Tick(0, held); }
                Assert.That((all.Sum(f => f.Health), t.P.Health), Is.EqualTo((health, t.P.FullHealth)));
                return z - t.P.Body.Z;
            }
            foreach (Buttons held in new[] { Buttons.None, Buttons.Block })
            {
                double his = Pushed(CallingId.Veteran, held), theirs = Pushed(CallingId.Farmer, held);
                Assert.That(his, Is.GreaterThan(0.1), "he is no pillar"); Assert.That(his, Is.LessThan(theirs * 0.8), held.ToString());
            }
        }

        // --- The blade ---

        [Test]
        public void TheRapierReachesFarIsNarrowAndQuickAndShakesLittle()
        {
            Weapon sword = Weapons.Get(WeaponId.Sword);
            Assert.That(Rapier.Light.Reach, Is.GreaterThan(sword.Light.Reach)); Assert.That(Rapier.Light.Arc, Is.LessThan(sword.Light.Arc / 3));
            Assert.That(Rapier.Light.Length, Is.LessThan(sword.Light.Length)); Assert.That(Rapier.FollowUp.Windup, Is.LessThan(Rapier.Light.Windup), "a remise is quicker");
            Assert.That(Rapier.Light.Stagger, Is.LessThanOrEqualTo(Weapons.Get(WeaponId.Knife).Light.Stagger)); Assert.That(Rapier.Heavy.Stagger, Is.LessThan(sword.Heavy.Stagger));
            Assert.That(Rapier.BlockThrough, Is.GreaterThan(sword.BlockThrough * 2), "weak when it is simply held");
            Assert.That(Rapier.Riposte!.Damage, Is.EqualTo(Rapier.Light.Damage * Fencing.Riposte)); Assert.That(Rapier.Riposte.Windup, Is.LessThan(0.05));
            foreach (WeaponId w in Names.Weapons.All.Where(w => w != WeaponId.Rapier)) Assert.That((Weapons.Get(w).Riposte, Weapons.Get(w).ParryTime), Is.EqualTo(((Attack?)null, 0.0)));
        }

        [Test]
        public void TheFlecheCarriesHimFarAndGoesThroughOneIntoTheNext()
        {
            Scene t = Road();
            double z = t.P.Body.Z;
            t.Tick(0, Buttons.Heavy); t.Run(1.2);
            double alone = t.P.Body.Z - z;
            TestContext.Out.WriteLine($"a fleche carries him {alone:F2} m");
            Assert.That(alone, Is.InRange(2, 3.6));
            t = Road();
            Fiend[] row = t.Put(FiendKind.Ribling, (0, 2.6), (0.05, 3.6), (1.6, 2.6));
            t.Tick(0, Buttons.Heavy); t.Run(1);
            int[] struck = t.A.Events.OfType<HitEvent>().Select(h => h.Target).ToArray();
            Assert.That(struck, Does.Contain(row[0].Id).And.Contain(row[1].Id)); Assert.That(struck, Does.Not.Contain(row[2].Id), "narrow");
        }

        /// <summary>Struck by a hound with the guard up for so long.</summary>
        private static bool Parries(Scene t, Beast b, double held)
        {
            Hunt.FaceUp(t.P, b, ActionId.Block, held);
            return !t.S.Hit(b, t.P, Moves.Get("hound_snap"));
        }

        [Test]
        public void ItParriesALittleLongerForThoseWhoHaveLessByTheirCalling()
        {
            foreach ((CallingId who, WeaponId blade, double best) in new[] { (CallingId.Veteran, WeaponId.Rapier, 0.26), (CallingId.Merchant, WeaponId.Rapier, 0.26), (CallingId.Merchant, WeaponId.Knife, 0.22), (CallingId.Soldier, WeaponId.Rapier, 0.3), (CallingId.Veteran, WeaponId.Knife, 0.22) })
            {
                Scene t = Road(who);
                t.P.Body.Weapon = blade;
                Beast b = Wake(t, CreatureKind.Hound, 2.5);
                Assert.That(Parries(t, b, best - 0.01), $"{who} with a {blade}");
                Assert.That(t.P.Body.Riposte, Is.EqualTo(blade == WeaponId.Rapier ? Fencing.RiposteTime : 0));
                t.P.Body.Riposte = 0; b.Freeze();
                Assert.That(Parries(t, b, best + 0.01), Is.False);
                Assert.That(t.P.Body.Riposte, Is.Zero, "a guard that is only held answers nothing");
            }
        }

        [Test]
        public void ARiposteComesAtOnceHitsHarderAndIsGoneAfterOne()
        {
            Scene t = Road();
            Fiend f = t.Put(FiendKind.Reeve, (0, 2.2))[0];
            double Loss(Action strike) { double before = f.Health; strike(); return before - f.Health; }
            double plain = Loss(() => { t.Tick(0, Buttons.Light); Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Light1)); t.Run(1); });
            t.P.Body.Riposte = Fencing.RiposteTime;
            double quick = 0, answer = Loss(() =>
            {
                t.Tick(0, Buttons.Light); Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Riposte)); Assert.That(t.A.Entities.Any(e => e.Id == t.A.Id), Is.False);
                double full = f.Health; while (f.Health == full && quick < 1) { t.Tick(); quick += 1 / 30.0; }
            });
            t.Run(1);
            Assert.That(answer, Is.EqualTo(plain * Fencing.Riposte).Within(0.01)); Assert.That(quick, Is.LessThan(0.1));
            t.Tick(0, Buttons.Light);
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Light1), "one for each parry"); t.Run(1);
            t.P.Body.Riposte = Fencing.RiposteTime; t.Run(Fencing.RiposteTime + 0.05); t.Tick(0, Buttons.Light);
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Light1), "too late");
            // From behind a raised guard too, and out of the recovery of another thrust.
            t = Road(); t.P.Body.Riposte = Fencing.RiposteTime; t.Tick(0, Buttons.Block); t.Tick(0, Buttons.Block | Buttons.Light);
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Riposte));
            Scene o = Road(CallingId.Merchant); o.P.Body.Riposte = 1; o.Tick(0, Buttons.Light);
            Assert.That(o.P.Body.Action, Is.EqualTo(ActionId.Light1), "a knife does not fence");
        }

        // --- The hook ---

        [TestCase(FiendKind.Ribling, 4.0), TestCase(FiendKind.Ribling, 11.0), TestCase(FiendKind.Murmur, 8.0)]
        public void ASmallOneIsDraggedBeforeHisBladeAndLiesThere(FiendKind kind, double from)
        {
            Scene t = Road();
            Fiend f = t.Put(kind, (0, from))[0];
            double health = f.Health, breath = t.P.Body.Stamina;
            Assert.That(t.Catches());
            Assert.That(t.P.Body.HookHolds, Is.EqualTo(f.Id)); Assert.That(health - f.Health, Is.EqualTo(Hooking.Harm).Within(0.01));
            Assert.That(breath - t.P.Body.Stamina, Is.EqualTo(Hooking.Breath).Within(0.01));
            int ticks = 0;
            for (; ticks < 30 && t.P.Body.HookHolds != 0; ticks++) { t.Tick(); Assert.That(f.Animation, Is.EqualTo("thrown")); }
            TestContext.Out.WriteLine($"{kind} from {from} m: there after {ticks / 30.0:F2} s at {t.Far(f):F2} m");
            Assert.That(ticks / 30.0, Is.LessThanOrEqualTo(Hooking.DragTime + 0.07)); Assert.That(t.Far(f), Is.EqualTo(Hooking.Before).Within(0.15));
            for (int i = 0; i < 12; i++) { t.Tick(); Assert.That(f.Animation, Is.EqualTo("thrown"), "off its feet for half a second"); }
            t.Run(0.4); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free));
            Assert.That(t.Far(f), Is.LessThan(Rapier.Light.Reach)); Assert.That(t.P.Health, Is.EqualTo(t.P.FullHealth));
        }

        [Test]
        public void ItLosesTheBlowThatItHadAnnounced()
        {
            Scene t = Road();
            Fiend f = t.Put(FiendKind.Ribling, (0, 2.6))[0];
            f.Order = new Order { Gait = Gait.Strike, Prey = t.P.Id };
            t.P.Health = 1e5;
            // It is shot at the moment when the blow begins, or as soon after it as he may.
            for (int i = 0; i < 300 && !f.IsWindingUp; i++) t.Tick();
            Assert.That(f.IsWindingUp); Assert.That(t.S.Telegraphs, Is.Not.Empty);
            t.P.Body.HookOut = 1e-6; t.P.Body.HookX = t.P.Body.X; t.P.Body.HookY = t.P.Body.Y + 1.2; t.P.Body.HookZ = t.P.Body.Z; t.P.Body.HookYaw = 0; t.P.HookThing = new Thing(EntityKind.Hook, 0, 0, 0); t.P.HookSince = t.S.Now;
            double health = t.P.Health;
            for (int i = 0; i < 12; i++) t.Tick();
            Assert.That(t.S.Telegraphs, Is.Empty); Assert.That(t.P.Health, Is.EqualTo(health)); Assert.That(f.Animation, Is.EqualTo("thrown"));
        }

        [Test]
        public void OfSeveralInARowTheFirstIsTakenAndTheOthersAreShovedAside()
        {
            Scene t = Road();
            Fiend[] row = t.Put(FiendKind.Ribling, (0, 9), (0.55, 5), (-0.75, 3.4), (0, 10.5));
            double aside = Math.Abs(row[1].X - t.P.Body.X), other = Math.Abs(row[2].X - t.P.Body.X);
            Assert.That(t.Catches(0.0)); Assert.That(t.P.Body.HookHolds, Is.EqualTo(row[1].Id), "the first that it meets");
            t = Road(); row = t.Put(FiendKind.Ribling, (0, 9), (0.72, 5), (-0.72, 3.4), (0, 10.5));
            aside = Math.Abs(row[1].X - t.P.Body.X); other = Math.Abs(row[2].X - t.P.Body.X);
            Assert.That(t.Catches()); Assert.That(t.P.Body.HookHolds, Is.EqualTo(row[0].Id), "past those beside its way");
            var acts = new HashSet<string>(); for (int i = 0; i < 20; i++) { t.Tick(); acts.Add(row[1].Animation); acts.Add(row[2].Animation); }
            Assert.That(acts, Does.Contain("stumble")); Assert.That(Math.Abs(row[1].X - t.P.Body.X) + Math.Abs(row[2].X - t.P.Body.X), Is.GreaterThan(aside + other + 0.8));
            Assert.That(t.Far(row[0]), Is.LessThan(2)); Assert.That(t.Far(row[3]), Is.GreaterThan(10));
        }

        [Test]
        public void ALeaderComesTwoMetresAndTurnsRoundAndKeepsABlowThatIsSet()
        {
            Scene t = Road();
            Fiend f = t.Put(FiendKind.Reeve, (0, 8))[0];
            f.SpinTo(f.X, f.Z + 5);
            Assert.That(t.Catches()); t.Run(0.6);
            Assert.That(t.Far(f), Is.EqualTo(6).Within(0.2)); Assert.That(Math.Abs(GameMath.WrapAngle(f.Yaw - Math.PI)), Is.LessThan(0.2)); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free));
            Assert.That(t.P.Body.HookHolds, Is.Zero);
            // A blow whose mark is set stays where the mark lies.
            t = Road(); f = t.Put(FiendKind.Reeve, (0, 3.2))[0]; f.Order = new Order { Gait = Gait.Strike, Prey = t.P.Id }; t.P.Health = 1e5;
            for (int i = 0; i < 400 && !f.IsPlanted; i++) t.Tick();
            Assert.That(f.IsPlanted); double x = f.X, z = f.Z; Telegraph blow = f.Blow!;
            t.P.Body.HookHolds = f.Id; t.P.HookThing = new Thing(EntityKind.Hook, 0, 0, 0); t.P.HookSince = t.S.Now; t.P.HookPull = 2; t.Tick();
            Assert.That((f.X, f.Z), Is.EqualTo((x, z)).Within(0.02)); Assert.That(f.Blow, Is.SameAs(blow)); Assert.That(t.P.Body.HookHolds, Is.Zero);
        }

        [TestCaseSource(nameof(Beasts))]
        public void AGreatBeastPullsHimToItAndADodgeLetsGo(CreatureKind kind)
        {
            Scene t = Road();
            Beast b = Wake(t, kind, 10);
            double bx = b.X, bz = b.Z, health = t.P.Health;
            Assert.That(t.Catches(), "it bites"); b.Freeze(); t.Tick();
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Haul));
            double fastest = 0, time = 0;
            for (; time < 2 && t.P.Body.Action == ActionId.Haul; time += 1 / 30.0) { t.Tick(); fastest = Math.Max(fastest, t.P.Body.Speed); }
            TestContext.Out.WriteLine($"{kind}: there in {time:F2} s, at {fastest:F1} m/s, {b.DistanceTo(t.P.Body.X, t.P.Body.Z):F2} m away");
            Assert.That(fastest, Is.InRange(11, Hooking.HaulSpeed + 0.01)); Assert.That(time, Is.LessThan(1));
            Assert.That(b.DistanceTo(t.P.Body.X, t.P.Body.Z), Is.InRange(b.Species.Radius + Moving.Radius, b.Species.Radius + 2.2)); Assert.That(b.DistanceTo(bx, bz), Is.LessThan(0.3), "it does not come to him");
            Assert.That(t.P.Health, Is.EqualTo(health), "nothing harms by being near");
            t = Road(); b = Wake(t, kind, 11);
            Assert.That(t.Catches()); for (int i = 0; i < 6; i++) t.Tick();
            Assert.That(PlayerStep.Accepts(t.P.Body), Is.EqualTo(Buttons.Dodge));
            t.Tick(0, Buttons.Dodge, 1, 0); t.Tick();
            Assert.That((t.P.Body.Action, t.P.Body.HookHolds), Is.EqualTo((ActionId.Dodge, 0)));
            double far = b.DistanceTo(t.P.Body.X, t.P.Body.Z); t.Run(1);
            Assert.That(b.DistanceTo(t.P.Body.X, t.P.Body.Z), Is.GreaterThan(3)); Assert.That(far, Is.GreaterThan(3)); Assert.That(t.Hook, Is.Null);
        }
        private static readonly CreatureKind[] Beasts = Names.Creatures.All.ToArray();

        [Test]
        public void ABlowBreaksTheHaulAndHeCanBeStruckInIt()
        {
            Scene t = Road();
            Beast b = Wake(t, CreatureKind.Warden, 11);
            Assert.That(t.Catches()); for (int i = 0; i < 4; i++) t.Tick();
            double health = t.P.Health; t.S.Hit(b, t.P, Moves.Get("warden_slam")); b.Freeze(); t.Tick();
            Assert.That(t.P.Health, Is.LessThan(health)); Assert.That((t.P.Body.Action, t.P.Body.HookHolds, t.P.Body.HookOut), Is.EqualTo((ActionId.Stagger, 0, 0.0)));
            t.Run(0.2); Assert.That(t.Hook, Is.Null);
        }

        // --- What is in the way ---

        [Test]
        public void AWallStopsItAndNothingComesThroughOne()
        {
            Scene t = Road();
            Fiend f = t.Put(FiendKind.Ribling, (0, 8))[0];
            Body b = t.P.Body;
            t.Ground.Wall = (b.X - 3, b.Z + 4, b.X + 3, b.Z + 4.4);
            Assert.That(t.Catches(), Is.False); Assert.That(t.Far(f), Is.EqualTo(8).Within(0.05)); Assert.That(t.A.Heard("hook_miss"));
            // It has hold already when the wall is between them: it lets go, and leaves the small one on its side.
            t = Road(); f = t.Put(FiendKind.Ribling, (0, 8))[0]; b = t.P.Body;
            Assert.That(t.Catches()); t.Ground.Wall = (b.X - 3, b.Z + 4, b.X + 3, b.Z + 4.4); t.Run(1);
            Assert.That(f.Z, Is.GreaterThan(b.Z + 4.4)); Assert.That(b.HookHolds, Is.Zero);
            // Also when it leans on the wall with its shoulder.
            t = Road(); f = t.Put(FiendKind.Ribling, (0, 4.7))[0]; b = t.P.Body;
            Assert.That(t.Catches()); t.Ground.Wall = (b.X - 3, b.Z + 4, b.X + 3, f.Z - 0.1); t.Run(1);
            Assert.That(f.Z, Is.GreaterThan(b.Z + 4)); Assert.That(b.HookHolds, Is.Zero);
            // And neither does he.
            t = Road(); Beast beast = Wake(t, CreatureKind.Saint, 11); b = t.P.Body; double from = b.Z;
            Assert.That(t.Catches()); t.Ground.Wall = (b.X - 6, b.Z + 5, b.X + 6, b.Z + 5.4); t.Run(1.5);
            Assert.That(b.Z, Is.LessThan(from + 5)); Assert.That((b.Action, b.HookHolds), Is.EqualTo((ActionId.Move, 0)));
        }

        /// <summary>The claws reach a hand further than the hook. That hand must not go through a thin wall, before somebody or beside the way.</summary>
        [Test]
        public void ItBitesNobodyThroughAThinWall([Values(0.05, 0.1, 0.2, 0.3, 0.5)] double thick, [Values] bool beside)
        {
            void Try(Func<Scene, IFoe> put, string what)
            {
                foreach (bool walled in new[] { true, false })
                {
                    Scene t = Road(); IFoe f = put(t); Body b = t.P.Body; double from = b.Z, health = f.Health, aside = f.Radius + 0.02;
                    if (beside)
                    {
                        // It stands behind a wall along which he shoots, near enough for the claws only when the wall is thin.
                        double x = f.X - aside - thick - 0.02; t.A.Dev("tp", x, b.Z); t.Tick(); from = b.Z; if (aside + thick + 0.02 >= f.Radius + Hooking.Width - 0.01) return;
                        if (walled) t.Ground.Wall = (f.X - aside - thick, b.Z + 1, f.X - aside, f.Z + 3);
                    }
                    else if (walled) t.Ground.Wall = (b.X - 4, f.Z - aside - thick, b.X + 4, f.Z - aside);
                    bool caught = t.Catches(); t.Run(0.6);
                    Assert.That(caught, Is.EqualTo(!walled), $"{what}, wall {walled}"); if (!walled) continue;
                    Assert.That((f.Health, b.HookHolds), Is.EqualTo((health, 0)), what); Assert.That(b.Z, Is.EqualTo(from).Within(0.3), what); if (f is Fiend d) Assert.That(d.Animation, Is.Not.EqualTo("thrown"), what);
                }
            }
            foreach (FiendKind kind in new[] { FiendKind.Ribling, FiendKind.Murmur, FiendKind.Reeve }) Try(t => t.Put(kind, (0, 7))[0], kind.ToString());
            foreach (CreatureKind kind in Beasts) Try(t => Wake(t, kind, 9), kind.ToString());
        }

        [Test]
        public void NobodyIsPulledIntoTheWater()
        {
            Scene t = Road();
            Body b = t.P.Body;
            Fiend f = t.Put(FiendKind.Murmur, (0, 9))[0];
            t.Ground.Pond = (b.X - 4, b.Z + 3, b.X + 4, b.Z + 6);
            Assert.That(t.Catches(), "it flies over water"); t.Run(1);
            Assert.That(f.Z, Is.GreaterThan(b.Z + 6)); Assert.That(b.HookHolds, Is.Zero);
            t = Road(); b = t.P.Body; Wake(t, CreatureKind.Marrow, 11); double from = b.Z;
            t.Ground.Pond = (b.X - 4, b.Z + 5, b.X + 4, b.Z + 12);
            Assert.That(t.Catches()); t.Run(1.5);
            Assert.That(b.Z, Is.LessThan(from + 5)); Assert.That(b.HookHolds, Is.Zero);
        }

        /// <summary>The real river, from the real bank, by night at the bridge.</summary>
        [Test]
        public void TheRiverIsNotCrossedAtTheEndOfAChain()
        {
            Scene t = Road();
            BridgeSite bridge = World.Map.Terrain.Bridge;
            int tried = 0;
            foreach (double side in new[] { 9.0, 14, 20 })
                for (double r = 4; r < 30; r += 0.5)
                {
                    double x = bridge.X + side, z = bridge.Z - r;
                    if (t.S.Physics.IsBlocked(x, z, 0.5) || !t.S.Physics.IsBlocked(x, z + 2, 0)) continue;
                    t.A.Dev("tp", x, z); t.Run(0.4); t.P.SpellReadyAt = 0; t.P.Body.Stamina = 95;
                    Beast b = Wake(t, CreatureKind.Marrow, 9);
                    if (!t.Catches()) break;
                    tried++;
                    for (int i = 0; i < 45; i++) { t.Tick(); Assert.That(t.S.Physics.IsBlocked(t.P.Body.X, t.P.Body.Z, 0), Is.False, $"into the river at {side}"); }
                    break;
                }
            Assert.That(tried, Is.GreaterThan(0));
        }

        [Test]
        public void NothingIsPulledIntoHallowedGroundAndNoShutGateIsPassed()
        {
            Scene t = Road();
            // Across the border of hallowed ground, wherever it is open. He stands within, and it stands without.
            double ix = 0, iz = 0, ox = 0, oz = 0;
            bool isFound = false;
            for (double a = 0; a < 6.28 && !isFound; a += 0.05)
            {
                double s = Math.Sin(a), c = Math.Cos(a), r = 40, mx = World.Map.Terrain.Abbey.X, mz = World.Map.Terrain.Abbey.Z;
                while (World.Map.IsSanctuary(mx + s * r, mz + c * r)) r += 0.25;
                ix = mx + s * (r - 3); iz = mz + c * (r - 3); ox = mx + s * (r + 3); oz = mz + c * (r + 3);
                isFound = t.S.Physics.IsOpenWay(ix, iz, ox, oz) && !t.S.Physics.IsBlocked(ix, iz, 0.6) && !t.S.Physics.IsBlocked(ox, oz, 0.6) && Math.Abs(t.S.Physics.GroundHeight(ix, iz) - t.S.Physics.GroundHeight(ox, oz)) < 0.6;
            }
            Assert.That(isFound);
            t.A.Dev("tp", ix, iz); t.Run(0.5);
            Fiend f = t.Put(FiendKind.Ribling, (ox - t.P.Body.X, oz - t.P.Body.Z))[0];
            Assert.That(World.Map.IsSanctuary(t.P.Body.X, t.P.Body.Z));
            Assert.That(t.Catches(GameMath.Heading(f.X - t.P.Body.X, f.Z - t.P.Body.Z)));
            for (int i = 0; i < 40; i++) { t.Tick(); Assert.That(World.Map.IsSanctuary(f.X, f.Z), Is.False); }
            Assert.That(t.P.Body.HookHolds, Is.Zero);
            // The gate of the city is shut at night. He stands behind it.
            t = Road(); t.A.Dev("tp", Gravehaven.GateX, Gravehaven.GateZ + 4); t.Run(1);
            f = t.Put(FiendKind.Ribling, (0, -10))[0];
            Assert.That(t.S.GateOpen, Is.False);
            Assert.That(t.Catches(Math.PI), Is.False, "through the gate"); Assert.That(t.Far(f), Is.EqualTo(10).Within(0.3));
        }

        // --- Who is never hooked ---

        [Test]
        public void ItPassesFriendsTownsfolkDecoysAndWhoeverIsNotThere()
        {
            Scene t = Road();
            Bot o = Bot.Join(t.S, "O", null, CallingId.Merchant);
            ServerPlayer q = t.S.Player(o);
            q.Body.X = t.P.Body.X; q.Body.Z = t.P.Body.Z + 3; q.Body.Y = t.P.Body.Y;
            Fiend f = t.Put(FiendKind.Ribling, (0, 8))[0];
            Assert.That(t.Catches()); Assert.That(t.P.Body.HookHolds, Is.EqualTo(f.Id)); Assert.That(q.Health, Is.EqualTo(q.FullHealth)); Assert.That(q.Body.Z, Is.EqualTo(t.P.Body.Z + 3).Within(0.4));
            // A shade that has gone out, and one that burns.
            t = Road(); f = t.Put(FiendKind.Murmur, (0, 8))[0]; Assert.That(f.GoOut(f.X + 1, f.Z)); t.Run(0.05); t.P.SpellReadyAt = 0;
            t.P.Body.HookOut = 1e-6; f.Burn(0); Assert.That(((IFoe)f).IsSolid, Is.False); Assert.That(t.Catches(), Is.False);
            // In the town there is nobody whom it takes.
            GameServer s = World.Server(isNew: true, hunts: false); Bot a = Bot.Join(s, "V", null, CallingId.Veteran); s.Run(1);
            Townsperson n = s.Townspeople.OrderBy(p => p.X * p.X + p.Z * p.Z).First(); a.Dev("tp", n.X, n.Z - 2); s.Run(0.2);
            a.Send(new HookMessage(0)); bool held = false; s.Run(1, () => { a.Aim(0); held |= s.Player(a).Body.HookHolds != 0; }); Assert.That(held, Is.False);
        }

        // --- Waiting, refusals, news ---

        [Test]
        public void ItWaitsSevenSecondsAndHalfOfThatWhenItMetNothing()
        {
            Scene t = Road();
            t.Shoot(Math.PI); t.Run(1);
            Assert.That(t.A.Self.SpellWait, Is.InRange(2.7, Hooking.WaitMissed)); Assert.That(t.A.Heard("hook_shot") && t.A.Heard("hook_miss")); Assert.That(t.A.Heard("hook_bite"), Is.False);
            t.Shoot(); Assert.That(t.LastToast, Does.Contain("wound up")); Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Move));
            t.Run(3.4); t.Put(FiendKind.Ribling, (0, 6)); Assert.That(t.Catches()); t.Run(1);
            Assert.That(t.A.Self.SpellWait, Is.InRange(5, 6.5)); Assert.That(t.A.Heard("hook_bite"));
        }

        [Test]
        public void WhoHasNoHookOrNoBreathIsToldSo()
        {
            Scene t = Road(CallingId.Soldier);
            t.Shoot(); t.Run(0.2); Assert.That(t.LastToast, Does.Contain("no hook")); Assert.That(t.P.Body.Stamina, Is.EqualTo(100));
            t = Road(); t.P.Body.Stamina = 3; t.P.Body.StaminaDelay = 5; t.Shoot(); t.Run(0.2);
            Assert.That(t.LastToast, Does.Contain("no breath")); Assert.That((t.P.Body.Action, t.A.Self.SpellWait), Is.EqualTo((ActionId.Move, 0.0)));
        }

        [Test]
        public void ABlowWhileTheArmIsRaisedBreaksIt()
        {
            Scene t = Road();
            Beast b = Wake(t, CreatureKind.Hound, 8);
            t.Shoot(); t.Run(0.1); t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze(); t.Run(0.5);
            Assert.That(t.P.HookThing, Is.Null); Assert.That(t.A.Heard("hook_shot"), Is.False); Assert.That(t.P.Body.HookOut, Is.Zero);
        }

        [Test]
        public void EverybodyNearSeesWhereItIsWhoseItIsAndWhomItHolds()
        {
            Scene t = Road();
            Bot o = Bot.Join(t.S, "O", null, CallingId.Merchant);
            o.Dev("tp", t.P.Body.X + 3, t.P.Body.Z); t.Run(0.3);
            Fiend f = t.Put(FiendKind.Reeve, (0, 11))[0];
            var seen = new List<EntityState>(); string acts = "";
            t.Shoot(); for (int i = 0; i < 40; i++) { t.Tick(); acts += o.Find(e => e.Id == t.A.Id).Animation + " "; foreach (EntityState e in o.Entities) if (e.Kind == EntityKind.Hook) seen.Add(e); }
            Assert.That(acts, Does.Contain("hook")); Assert.That(seen, Is.Not.Empty); Assert.That(seen.Select(e => e.Look).Distinct(), Is.EqualTo(new int?[] { t.A.Id }));
            Assert.That(seen.Select(e => e.Target ?? 0).Distinct(), Is.EqualTo(new[] { 0, f.Id })); Assert.That(seen.Max(e => e.Z) - seen.Min(e => e.Z), Is.GreaterThan(5));
            t.Run(0.5); Assert.That(o.Sees(e => e.Kind == EntityKind.Hook), Is.False);
        }

        /// <summary>His shot as text and as bytes, and every snapshot of a fight with the hook out as it comes out of the wire.</summary>
        [Test]
        public void TheWireCarriesTheHookAndTheRiposteAsTheyAre()
        {
            var w = new JsonWriter(); ClientMessageJson.Write(new HookMessage(-1.234), w);
            var shot = (HookMessage)ClientMessageJson.Read(w.ToString())!;
            Assert.That(shot.Yaw, Is.EqualTo(-1.234)); Assert.That(ClientMessageCheck.IsValid(new HookMessage(double.NaN)), Is.False); Assert.That(ClientMessageJson.Read("{\"t\":\"hook\"}"), Is.Null);
            Scene t = Road(); t.Put(FiendKind.Murmur, (0, 10));
            var packer = new SnapshotPacker(); var unpacker = new SnapshotUnpacker(); int flew = 0, held = 0, open = 0, seen = 0;
            t.A.Arrived = m =>
            {
                if (m is not SnapshotMessage s) return;
                SnapshotMessage back = unpacker.Unpack(packer.Pack(s).Skip(4).ToArray()); Body a = s.Self.Body, b = back.Self.Body;
                Assert.That((b.HookX, b.HookY, b.HookZ, b.HookYaw, b.HookOut, b.HookHolds, b.Riposte, b.Action, b.Calling, b.Weapon), Is.EqualTo((a.HookX, a.HookY, a.HookZ, a.HookYaw, a.HookOut, a.HookHolds, a.Riposte, a.Action, a.Calling, a.Weapon)));
                Assert.That((back.Self.SpellWait, back.Self.HasHook), Is.EqualTo((s.Self.SpellWait, true)));
                if (a.HookHolds != 0) held++; else if (a.HookOut > 0) flew++; if (a.Riposte > 0) open++;
                foreach (EntityState e in s.Entities) if (e.Kind == EntityKind.Hook) { EntityState c = back.Entities.Single(q => q.Id == e.Id); Assert.That((c.Kind, c.X, c.Y, c.Z, c.Look, c.Target), Is.EqualTo((e.Kind, e.X, e.Y, e.Z, e.Look, e.Target))); seen++; }
            };
            t.Shoot(); t.Run(1.5); t.P.Body.Riposte = Fencing.RiposteTime; t.Run(1);
            Assert.That(flew, Is.GreaterThan(2)); Assert.That(held, Is.GreaterThan(3)); Assert.That(open, Is.GreaterThan(5)); Assert.That(seen, Is.GreaterThan(6));
        }

        // --- Falling, leaving, being carried away, silence ---

        [Test]
        public void ItLetsGoOfEverythingWhenHeIsNotThereToHoldIt()
        {
            foreach (string how in new[] { "fall", "leave", "road", "silent", "slain" })
            {
                Scene t = Road();
                Bot o = Bot.Join(t.S, "O", null, CallingId.Merchant); o.Dev("tp", t.P.Body.X + 4, t.P.Body.Z); t.Run(0.2);
                Beast? b = null; Fiend? f = null;
                if (how == "slain") b = Wake(t, CreatureKind.Hound, 11); else f = t.Put(FiendKind.Ribling, (0, 11))[0];
                Assert.That(t.Catches(), how); t.Tick();
                if (how == "leave") t.A.Close(); else if (how == "slain") t.S.Kill(b!, t.A); else if (how != "silent") t.A.Dev(how, 1500);
                // Nothing more is heard of him, as when a line is cut or a laptop closed.
                int ticks = how == "silent" ? (int)((Hooking.MostTime + 0.2) * 30) : 3;
                for (int i = 0; i < ticks; i++) { o.Aim(0); t.S.Tick(); }
                Assert.That((t.P.Body.HookHolds, t.P.Body.HookOut, t.P.HookThing), Is.EqualTo((0, 0.0, (Thing?)null)), how);
                Assert.That(t.P.Body.Action, Is.Not.EqualTo(ActionId.Haul), how);
                if (f != null) { double x = f.X, z = f.Z; for (int i = 0; i < 20; i++) t.S.Tick(); Assert.That(GameMath.Distance(x, z, f.X, f.Z), Is.LessThan(1.2), $"{how}: dragged by nobody"); }
            }
        }

        [Test]
        public void TwoOfThemMayPullAtOneAndNothingFliesApart()
        {
            Scene t = Road();
            Bot o = Bot.Join(t.S, "O", null, CallingId.Veteran);
            ServerPlayer q = t.S.Player(o);
            q.Body.X = t.P.Body.X; q.Body.Z = t.P.Body.Z + 12; q.Body.Y = t.P.Body.Y;
            Fiend f = t.Put(FiendKind.Ribling, (0.1, 6))[0];
            double x = f.X, z = f.Z, furthest = 0;
            t.A.Send(new HookMessage(0)); o.Send(new HookMessage(Math.PI));
            for (int i = 0; i < 130; i++)
            {
                t.A.Aim(0); o.Aim(Math.PI); t.S.Tick(); furthest = Math.Max(furthest, GameMath.Distance(x, z, f.X, f.Z)); x = f.X; z = f.Z;
            }
            Assert.That(furthest * 30, Is.LessThan(20)); Assert.That((t.P.HookThing, q.HookThing), Is.EqualTo(((Thing?)null, (Thing?)null)));
            Assert.That(t.A.Heard("hook_bite") && o.Heard("hook_bite")); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free).Or.EqualTo(Fiend.State.Stumble));
        }

        // --- His trophies ---

        private static Scene Wearing(CreatureKind giver)
        {
            Scene t = Road();
            t.A.Dev($"trophy {giver.Name()}"); t.Run(0.1);
            Assert.That(t.A.Self.Worn.Single(), Is.EqualTo(Trophies.For(giver, CallingId.Veteran)));
            return t;
        }

        [Test]
        public void TheKennelChainMakesWhateverHeHookedHuntOnlyHim()
        {
            Scene t = Wearing(CreatureKind.Hound);
            Bot o = Bot.Join(t.S, "O", null, CallingId.Merchant);
            o.Dev("tp", t.P.Body.X + 2, t.P.Body.Z + 9); t.Run(0.2);
            Beast b = Wake(t, CreatureKind.Hound, 11);
            b.Target = o.Id; b.States.Go(Fight.Close); b.Freeze();
            Assert.That(t.Catches());
            Assert.That(b.Target, Is.EqualTo(t.A.Id));
            Assert.That(b.BoundUntil - t.S.Now, Is.EqualTo(6).Within(0.2)); Assert.That(b.BoundTo, Is.EqualTo(t.A.Id));
            t = Wearing(CreatureKind.Hound); o = Bot.Join(t.S, "O", null, CallingId.Merchant);
            t.Put(FiendKind.Ribling, (0, 8)); t.K.Chosen = o.Id;
            Assert.That(t.Catches()); Assert.That(t.K.Chosen, Is.EqualTo(t.A.Id));
        }

        [Test]
        public void TheHandSheKeptSparesHimWhileHeIsHauled()
        {
            foreach (bool wears in new[] { true, false })
            {
                Scene t = wears ? Wearing(CreatureKind.Marrow) : Road();
                Beast b = Wake(t, CreatureKind.Warden, 11);
                Assert.That(t.Catches()); for (int i = 0; i < 4; i++) t.Tick();
                Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Haul));
                double health = t.P.Health;
                t.S.Hit(b, t.P, Moves.Get("warden_slam"));
                Assert.That(t.P.Health, wears ? Is.EqualTo(health) : Is.LessThan(health));
            }
        }

        [Test]
        public void ThePegOfHeartOakLetsHimStandFirmAfterARiposte()
        {
            Scene t = Wearing(CreatureKind.Warden);
            Beast b = Wake(t, CreatureKind.Hound, 2.4);
            t.P.Body.Riposte = 0.5; t.Tick(0, Buttons.Light); t.Run(0.6); b.Freeze();
            Hunt.FaceUp(t.P, b); t.P.Health = 130; t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze();
            Assert.That(t.P.Body.Action, Is.Not.EqualTo(ActionId.Stagger)); Assert.That(t.P.Health, Is.LessThan(130), "it still hurts");
            t.Run(4); b.Freeze(); Hunt.FaceUp(t.P, b); t.S.Hit(b, t.P, Moves.Get("hound_snap"));
            Assert.That(t.P.Body.Action, Is.EqualTo(ActionId.Stagger));
        }

        [Test]
        public void TheDrillSergeantCountsToTwo()
        {
            Scene t = Wearing(CreatureKind.Voice);
            Beast b = Wake(t, CreatureKind.Saint, 2.6);
            Assert.That(Parries(t, b, 0.1)); b.Freeze();
            int ripostes = 0;
            for (int i = 0; i < 90; i++)
            {
                t.Tick(0, i % 4 == 0 ? Buttons.Light : Buttons.None); b.Freeze();
                if (t.P.Body.Action == ActionId.Riposte && t.P.Body.ActionTime == 0) ripostes++;
            }
            Assert.That(ripostes, Is.EqualTo(2));
        }

        [Test]
        public void TheEmptySleeveTakesOneKillingBlowForAChain()
        {
            Scene t = Wearing(CreatureKind.Saint);
            Beast b = Wake(t, CreatureKind.Hound, 2.4);
            t.P.Health = 3; t.S.Hit(b, t.P, Moves.Get("hound_snap")); b.Freeze();
            Assert.That(t.P.IsUp); Assert.That(t.P.Health, Is.EqualTo(30)); Assert.That(t.P.SpellReadyAt - t.S.Now, Is.EqualTo(90).Within(0.1));
            t.Run(3); b.Freeze(); t.P.Charm.SparedUntil = 0; t.P.Health = 3; t.S.Hit(b, t.P, Moves.Get("hound_snap"));
            Assert.That(t.P.IsUp, Is.False, "the chain is in pieces already");
        }

        /// <summary>Whoever closes the game and comes back finds the chain as it was, and is not spared twice.</summary>
        [Test]
        public void AWreckedChainIsNotMendedByLeaving([Values(1, 2)] int degree)
        {
            var kept = new MemoryPersistence(); double full = degree > 1 ? 45 : 90;
            GameServer s = World.Server(persistence: kept, hunts: false); Bot a = Bot.Join(s, "V", null, CallingId.Veteran);
            for (int i = 0; i < degree; i++) { a.Dev("trophy saint"); s.Run(0.1); }
            ServerPlayer p = s.Player(a); p.Health = 3;
            s.Run(0.1); a.Dev("summon hound", 0, 2.4); s.Run(0.05); Beast b = s.BeastOf(CreatureKind.Hound); b.Freeze(); s.Hit(b, p, Moves.Get("hound_snap"));
            Assert.That(p.IsUp); Assert.That(p.SpellReadyAt - s.Now, Is.EqualTo(full).Within(0.2));
            p.SpellReadyAt = p.Charm.ReadyAt[(int)TrophyId.SaintVeteran] = s.Now + 40; s.SaveAll();
            GameServer t = World.Server(persistence: kept, hunts: false); Bot c = Bot.Join(t, "V", a.Token); ServerPlayer q = t.Player(c);
            Assert.That(q.Charm.Wears(TrophyId.SaintVeteran)); Assert.That(q.SpellReadyAt - t.Now, Is.EqualTo(40).Within(0.5));
            c.Dev("summon hound", 0, 2.4); t.Run(0.05); b = t.BeastOf(CreatureKind.Hound); b.Freeze(); q.Health = 3; t.Hit(b, q, Moves.Get("hound_snap"));
            Assert.That(q.IsUp, Is.False, "the chain is still in pieces");
        }

        // --- The hook and the demons as they are: spent after a blow, gone like a candle, thrown, and many ---

        /// <summary>One strikes, and is hooked when its blow has just landed. Nobody else may strike any sooner because of that.</summary>
        [TestCase(FiendKind.Ribling), TestCase(FiendKind.Murmur)]
        public void OneThatHasStruckIsFetchedAndKeepsItsTurn(FiendKind kind)
        {
            (double Ends, bool Caught) Play(bool shoots)
            {
                Scene t = Road(); Fiend f = t.Put(kind, (0, 2))[0]; f.Order = new Order { Gait = Gait.Strike, Prey = t.P.Id };
                for (int i = 0; i < 400 && f.Blow?.HasLanded != true; i++) { t.P.Health = 100; t.Tick(); }
                Assert.That(t.S.Turns.On(t.P.Id), Is.EqualTo(1), "it keeps its turn"); f.PutAt(t.P.Body.X, t.P.Body.Z + 7, Math.PI, f.Health);
                f.Order = new Order { Gait = Gait.Hold, Prey = t.P.Id }; t.P.Body.Begin(ActionId.Move); double from = t.S.Now, ends = 99; bool caught = false; if (shoots) t.Shoot();
                for (int i = 0; i < 90; i++) { t.P.Health = 100; t.Tick(); caught |= t.P.Body.HookHolds == f.Id; if (ends == 99 && t.S.Turns.On(t.P.Id) == 0) ends = t.S.Now - from; }
                return (ends, caught);
            }
            (double ends, bool caught) = Play(true); Assert.That(caught); Assert.That(ends, Is.InRange(1, 2)); Assert.That(ends, Is.EqualTo(Play(false).Ends).Within(0.05));
        }

        /// <summary>One that hangs its head is fetched like any other, and from nearby it is still spent when it gets up.</summary>
        [TestCase(FiendKind.Ribling), TestCase(FiendKind.Murmur)]
        public void OneThatIsSpentIsFetchedAndIsStillSpent(FiendKind kind)
        {
            Scene t = Road(); Fiend f = t.Put(kind, (0, 2))[0]; f.Order = new Order { Gait = Gait.Strike, Prey = t.P.Id };
            for (int i = 0; i < 400 && !f.IsSpent; i++) { t.P.Health = 100; t.Tick(); }
            Assert.That(f.IsSpent); f.PutAt(t.P.Body.X, t.P.Body.Z + 3.2, Math.PI, f.Health); t.P.Body.Begin(ActionId.Move); Assert.That(t.Catches());
            for (int i = 0; i < 60 && !f.IsFree; i++) t.Tick();
            Assert.That(f.IsSpent); Assert.That(t.Far(f), Is.LessThan(Rapier.Light.Reach)); for (int i = 0; i < 10; i++) { t.Tick(); Assert.That(f.IsWindingUp, Is.False, "he has time for a thrust"); }
        }

        /// <summary>A shade that has gone out is nowhere, so the hook meets nothing. One that is only just going is caught, and stays.</summary>
        [Test]
        public void AShadeThatHasGoneOutIsMissedAndOneThatIsJustGoingIsHeld()
        {
            Scene t = Road(); Fiend f = t.Put(FiendKind.Murmur, (0, 8))[0]; t.Shoot(); t.Run(Hooking.Leaves - 0.05); Assert.That(f.GoOut(f.X + 3, f.Z)); double health = f.Health;
            for (int i = 0; i < 24; i++) { t.Tick(); Assert.That(t.P.Body.HookHolds, Is.Zero); }
            Assert.That(f.Health, Is.EqualTo(health)); t.Run(0.4); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free));
            Assert.That(t.P.SpellReadyAt - t.S.Now, Is.LessThan(Hooking.WaitMissed), "and it is ready as soon as after any miss");
            t = Road(); f = t.Put(FiendKind.Murmur, (0, 4))[0]; t.Shoot(); for (int i = 0; i < 30 && t.P.Body.HookOut < 2.2; i++) t.Tick(); Assert.That(f.GoOut(f.X + 3, f.Z)); t.Tick(); t.Tick();
            Assert.That(t.P.Body.HookHolds, Is.EqualTo(f.Id)); t.Run(0.35); Assert.That(f.Animation, Is.EqualTo("thrown")); Assert.That(t.Far(f), Is.EqualTo(Hooking.Before).Within(0.2)); Assert.That(f.X, Is.EqualTo(t.P.Body.X).Within(0.2), "and not where it meant to go");
        }

        /// <summary>It is dragged as it lies. It neither gets up on the way nor falls a second time, and it can be slain on the chain.</summary>
        [TestCase(FiendKind.Ribling), TestCase(FiendKind.Murmur)]
        public void OneThatLiesThrownIsDraggedAsItLies(FiendKind kind)
        {
            Scene t = Road(); Fiend f = t.Put(kind, (0, 6))[0]; ((IFoe)f).Suffer(1, t.P, 0.9, HarmKind.Stroke); t.Tick(); Assert.That(f.Animation, Is.EqualTo("thrown")); double fell = f.AnimationStart;
            Assert.That(t.Catches()); while (t.P.Body.HookHolds != 0) { t.Tick(); Assert.That((f.Animation, f.AnimationStart), Is.EqualTo(("thrown", fell))); }
            Assert.That(t.Far(f), Is.EqualTo(Hooking.Before).Within(0.15)); for (int i = 0; i < 12; i++) { t.Tick(); Assert.That(f.Animation, Is.EqualTo("thrown"), "off its feet for half a second"); }
            t.Run(0.6); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free));
            f.PutAt(t.P.Body.X, t.P.Body.Z + 7, 0, 60); t.P.SpellReadyAt = 0; Assert.That(t.Catches()); t.Tick(); ((IFoe)f).Suffer(200, t.P, 0.2, HarmKind.Stroke); t.Run(0.2);
            Assert.That(t.S.Fiends, Is.Empty); Assert.That(t.P.Body.HookHolds, Is.Zero); Assert.That(t.Hook, Is.Null);
        }

        /// <summary>Shades wade, and were out of reach for the hook in the river. Nobody is ever pulled into it, see above.</summary>
        [Test]
        public void AShadeThatWadesIsDrawnOutOfTheRiver()
        {
            Scene t = Road(); Body b = t.P.Body; t.Ground.Pond = (b.X - 4, b.Z + 4, b.X + 4, b.Z + 10); Fiend f = t.Put(FiendKind.Murmur, (0, 8))[0];
            Assert.That(t.Catches()); t.Run(0.7); Assert.That(t.Far(f), Is.EqualTo(Hooking.Before).Within(0.2));
        }

        [Test]
        public void ASpentReeveComesTwoMetresAndIsStillSpent()
        {
            Scene t = Road(); Fiend f = t.Put(FiendKind.Reeve, (0, 3))[0]; f.Order = new Order { Gait = Gait.Strike, Prey = t.P.Id };
            for (int i = 0; i < 600 && !f.IsSpent; i++) { t.P.Health = 100; t.Tick(); }
            Assert.That(f.IsSpent); f.PutAt(t.P.Body.X, t.P.Body.Z + 6, 0, f.Health); f.Order = new Order { Gait = Gait.Hold, Prey = t.P.Id };
            Assert.That(t.Catches()); Assert.That(f.IsSpent); t.Run(0.4); Assert.That(t.Far(f), Is.EqualTo(4).Within(0.2)); Assert.That(f.Now, Is.EqualTo(Fiend.State.Free));
        }

        /// <summary>More are near than find room in the crowd that touches somebody. The hook still takes the one at which it was shot.</summary>
        [TestCase(24), TestCase(80), TestCase(200)]
        public void InASwarmItTakesTheOneAtWhichItWasShot(int many)
        {
            Scene t = Road(); var at = new List<(double, double)>();
            for (int i = 0; i < many - 1; i++) { double a = 0.35 + (2 * Math.PI - 0.7) * (i % 25) / 24, r = 4 + i / 25 * 1.05; at.Add((Math.Sin(a) * r, Math.Cos(a) * r)); }
            at.Add((0, 11.5)); Fiend[] all = t.Put(FiendKind.Ribling, at.ToArray()); Assert.That(all.Length, Is.EqualTo(many));
            Assert.That(t.Catches()); Assert.That(t.P.Body.HookHolds, Is.EqualTo(all[many - 1].Id)); t.Run(0.5); Assert.That(t.Far(all[many - 1]), Is.LessThan(2.2));
            foreach (Fiend f in all) Assert.That(double.IsFinite(f.X + f.Z) && t.Far(f) < 20);
        }

        [Test]
        public void AWholePackIsFoughtWithItAndTheSameSeedGivesTheSameFight()
        {
            string Play()
            {
                Scene t = Road();
                t.A.Dev("demons ribling", 6, 7); t.A.Dev("demons murmur", 4, 9); t.Tick();
                var random = new Random(5);
                for (int i = 0; i < 1200; i++)
                {
                    t.P.Health = 100; double w = random.NextDouble() * 6;
                    if (i % 60 == 0) { t.P.SpellReadyAt = 0; t.A.Send(new HookMessage(w)); }
                    t.Tick(w, (Buttons)(i % 23 == 0 ? (int)Buttons.Light : i % 41 == 0 ? (int)Buttons.Dodge : 0), Math.Sin(w), Math.Cos(w));
                    foreach (Fiend f in t.S.Fiends) Assert.That(double.IsFinite(f.X + f.Z));
                }
                return $"{t.P.Body.X:R} {t.P.Body.Z:R} {string.Join(" ", t.S.Fiends.Select(f => $"{f.X:R},{f.Z:R},{f.Animation}"))}";
            }
            Assert.That(Play(), Is.EqualTo(Play()));
        }
    }
}

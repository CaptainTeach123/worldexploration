using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>The hook answers at once on his own screen, he sees himself pulled when he is pulled, and everybody else sees the chain.</summary>
    public sealed class VeteranTests
    {
        private sealed class Table
        {
            public GameServer Server = null!;
            public ClientSession His = null!, Other = null!;
            private LossyLink _his = null!;
            private SlowLink _other = null!;
            public double Now = 1, Worst;
            public List<double> Errors = new List<double>();
            private readonly Random _random = new Random(5);
            private double _owed;
            private long _seen;

            public ServerPlayer P => Server.Players.First(p => p.Id == His.Id);

            public static Table Sit(int delay, double loss = 0, CallingId other = CallingId.Merchant)
            {
                var t = new Table { Server = new GameServer(new WorldMap(), new GameServerOptions { Seed = 7, AllowDevCommands = true, Cycle = new DayCycle(1, 0.2, 5000), Pace = Pace.Default }) };
                t.Server.Clock.Time = 0.5;
                ClientSession Join(IServerLink link, string name, CallingId c) { var map = new WorldMap(); var s = new ClientSession(link, map, new PlainPhysics(map)); s.Join(name, null, c); return s; }
                t._his = new LossyLink(t.Server, delay, loss, 3); t.His = Join(t._his, "Gerrit", CallingId.Veteran);
                t._other = new SlowLink(t.Server, 1); t.Other = Join(t._other, "Bran", other);
                t.Play(1.5);
                RoadPoint p = t.Server.Map.Terrain.Road.At(1240);
                t.His.Send(new DevMessage("tp", p.X, p.Z)); t.Other.Send(new DevMessage("tp", p.X + 5, p.Z));
                t.Play(1.5);
                return t;
            }

            public void Play(double seconds, Action? each = null)
            {
                for (double end = Now + seconds; Now < end;)
                {
                    double dt = 0.006 + _random.NextDouble() * 0.014;
                    Now += dt; _owed += dt;
                    while (_owed >= Simulation.Step) { _owed -= Simulation.Step; _other.Deliver(); _his.Tick(); }
                    His.Update(Now, dt); Other.Update(Now, dt);
                    if (His.Prediction != null && His.Snapshot!.Tick != _seen) { _seen = His.Snapshot.Tick; Errors.Add(His.Prediction.Error); Worst = Math.Max(Worst, His.Prediction.Error); }
                    each?.Invoke();
                }
            }

            /// <summary>A beast that stands where it is, or something small.</summary>
            public Beast Beast(CreatureKind kind, double distance)
            {
                His.Send(new DevMessage($"summon {kind.Name()}", 0, distance)); Play(0.5);
                Beast b = Server.BeastOf(kind); Hold(b, distance); Play(1.2, () => Hold(b, distance));
                return b;
            }
            private static readonly State<Beast> Still = new State<Beast>("still");
            public void Hold(Beast b, double distance) { if (b.States.Current != Still) b.States.Go(Still); b.Hidden = false; b.PutAt(P.Body.X, P.Body.Z + distance); }

            public Fiend Small(FiendKind kind, double distance)
            {
                Pack k = Server.MakePack(P, PackTemper.Hunters);
                k.Mind.Go(new State<Pack>("puppet"));
                var f = new Fiend(60000 + Server.FiendCount, kind, 0, k, Server);
                f.PutAt(P.Body.X, P.Body.Z + distance, Math.PI, 60); f.Order = new Order { Gait = Gait.Hold, Prey = P.Id }; Server.PutFiend(f);
                return f;
            }

            public void Forget() { Errors.Clear(); Worst = 0; }
            public double Usual { get { Errors.Sort(); return Errors[Errors.Count * 9 / 10]; } }
        }

        /// <summary>At 0, 100 and 200 ms there and back, on the run, and with nothing to meet.</summary>
        [TestCase(0), TestCase(1), TestCase(3), TestCase(6)]
        public void TheArmIsRaisedAtOnceAndAMissIsForetoldToTheBit(int delay)
        {
            Table t = Table.Sit(delay);
            t.His.Controls = () => new Intent { MoveX = 0, MoveZ = 1, Buttons = Buttons.Sprint };
            t.Play(0.5); t.Forget(); int corrections = t.His.Prediction!.Corrections;
            t.His.Send(new HookMessage(1.23456789));
            Assert.That(t.His.Body!.Action, Is.EqualTo(ActionId.Hook), "in the same frame"); Assert.That(t.His.Body.Yaw, Is.EqualTo(1.235).Within(1e-9));
            var flown = new List<double>(); int begun = 0; bool was = true;
            t.Play(2, () => { bool now = t.His.Body!.Action == ActionId.Hook; if (now && !was) begun++; was = now; if (t.His.Body.HookOut > 0) flown.Add(t.His.Body.HookOut); });
            Assert.That(begun, Is.Zero, "once, and never taken back"); Assert.That(flown.Max(), Is.GreaterThan(9)); Assert.That(t.His.Body.HookOut, Is.Zero);
            Assert.That(t.His.Prediction.Corrections, Is.EqualTo(corrections)); Assert.That(t.Worst, Is.LessThan(0.001));
            Assert.That(t.His.WhyNotHook(), Does.Contain("wound up")); Assert.That(t.His.Snapshot!.Self.SpellWait, Is.GreaterThan(1));
        }

        /// <summary>
        /// Pulled to something that stands still, over 0, 66, 100 and 200 ms, and once with a line that loses one message in
        /// fifty. The client knows its place as well as the server does, so hardly anything is left to correct.
        /// </summary>
        [TestCase(0, 0.0), TestCase(1, 0.0), TestCase(3, 0.0), TestCase(6, 0.0), TestCase(3, 0.02)]
        public void HeSeesHimselfPulledWhenHeIsPulled(int delay, double loss)
        {
            foreach (CreatureKind kind in Rules.Names.Creatures.All)
            {
                Table t = Table.Sit(delay, loss);
                Beast b = t.Beast(kind, 10); double x = b.X, z = b.Z;
                t.Forget();
                t.His.Send(new HookMessage(0));
                double foretold = -1, came = -1, start = t.Now, jump = 0, most = 0; double lastZ = t.His.View.Z, last = t.Now;
                t.Play(2.2, () =>
                {
                    if (b.States.Current.Name != "still") t.Hold(b, 0); b.PutAt(x, z);
                    if (foretold < 0 && t.His.Body!.Action == ActionId.Haul) foretold = t.Now - start;
                    if (came < 0 && t.P.Body.Action == ActionId.Haul) came = t.Now - start;
                    double pace = Math.Abs(t.His.View.Z - lastZ) / Math.Max(0.004, t.Now - last); most = Math.Max(most, pace); jump = Math.Max(jump, Math.Abs(t.His.View.Z - lastZ)); lastZ = t.His.View.Z; last = t.Now;
                });
                TestContext.Out.WriteLine($"{delay * 66} ms, {loss:P0} lost, {kind}: foretold after {foretold:F2} s, on the server after {came:F2}, worst correction {t.Worst * 100:F1} cm, 9 of 10 under {t.Usual * 100:F1}, fastest drawn {most:F0} m/s");
                Assert.That(foretold, Is.InRange(0.3, 0.75)); if (delay >= 3) Assert.That(foretold, Is.LessThan(came - 0.05), "without waiting for the server");
                Assert.That(t.Worst, Is.LessThan(loss > 0 ? 0.9 : 0.35)); Assert.That(t.Usual, Is.LessThan(0.03)); Assert.That(jump, Is.LessThan(0.75));
                Assert.That(b.DistanceTo(t.P.Body.X, t.P.Body.Z), Is.LessThan(b.Species.Radius + 2.4));
            }
        }

        /// <summary>
        /// The same to a beast with a mind of its own, which runs while he flies. Measured on 30 December 2026, over twelve
        /// shots each: nine answers of ten move him by less than half a centimetre. What cannot be foretold is a blow that strikes
        /// him off the chain. At 200 ms he has seen himself fly three metres further by then, and is set back once.
        /// </summary>
        [TestCase(0, 0.03, 0.3), TestCase(1, 0.03, 0.5), TestCase(3, 0.06, 3.6)]
        public void EvenABeastThatRunsIsForetoldNearlyRight(int delay, double usual, double worst)
        {
            var errors = new List<double>(); int hauls = 0; double most = 0;
            foreach (CreatureKind kind in new[] { CreatureKind.Hound, CreatureKind.Warden, CreatureKind.Saint })
                for (int shot = 0; shot < 4; shot++)
                {
                    Table t = Table.Sit(delay);
                    t.His.Send(new DevMessage($"summon {kind.Name()}", shot * 0.7, 8 + shot * 0.7)); t.Play(0.4 + shot * 0.2);
                    t.Forget();
                    Remote? b = Targets.NearestBeast(t.His.Remotes, t.His.View, 12, out _); if (b == null) continue;
                    t.His.Send(new HookMessage(Hooks.Aim(t.His.Remotes, t.His.View, 0, new GroundPoint(b.Pose.X, b.Pose.Z), true)));
                    bool hauled = false; t.Play(1.4, () => { t.P.Health = 130; hauled |= t.P.Body.Action == ActionId.Haul; });
                    if (hauled) hauls++; errors.AddRange(t.Errors); most = Math.Max(most, t.Worst);
                }
            errors.Sort(); double ninety = errors[errors.Count * 9 / 10];
            TestContext.Out.WriteLine($"{delay * 66} ms: {hauls} of 12 took hold, 9 of 10 under {ninety * 100:F1} cm, worst {most * 100:F0} cm");
            Assert.That(hauls, Is.GreaterThan(5)); Assert.That(ninety, Is.LessThan(usual)); Assert.That(most, Is.LessThan(worst));
        }

        /// <summary>
        /// Uphill and downhill. The hook follows the ground, so it takes hold of whoever stands some metres higher or lower.
        /// His screen knows it as soon as he does, and the ring has promised it.
        /// </summary>
        [TestCase(0), TestCase(1), TestCase(3)]
        public void OnASlopeItIsForetoldToo(int delay)
        {
            const double Far = 10.5; int up = 0, down = 0;
            foreach ((GroundPoint at, double yaw, double rise) in Slopes(new WorldMap(), Far))
                foreach (EntityKind kind in new[] { EntityKind.Ribling, EntityKind.Warden })
                {
                    Table own = Table.Sit(delay); own.His.Send(new DevMessage("tp", at.X, at.Z)); own.Play(1.2);
                    double x = own.P.Body.X + Math.Sin(yaw) * Far, z = own.P.Body.Z + Math.Cos(yaw) * Far; int id; Action stand = () => { };
                    if (kind == EntityKind.Ribling) { Fiend f = own.Small(FiendKind.Ribling, Far); f.PutAt(x, z, yaw + Math.PI, 60); id = f.Id; }
                    else { Beast b = own.Beast(CreatureKind.Warden, Far); id = b.Id; stand = () => { own.Hold(b, 0); b.PutAt(x, z); }; }
                    own.Play(0.8, stand); own.Forget();
                    string where = $"{delay * 66} ms, {kind}, {rise:+0.0;-0.0} m, at {at.X:F0}, {at.Z:F0}"; double off = own.His.Physics.GroundHeight(x, z) - own.P.Body.Y;
                    Assert.That(Math.Abs(off), Is.GreaterThan(2.5), where); if (off > 0) up++; else down++;
                    Assert.That(Hooks.Meets(own.His.Remotes, own.His.View, yaw, own.His.Physics)?.Id, Is.EqualTo(id), where + ": the ring");
                    own.His.Send(new HookMessage(yaw)); int here = 0, there = 0; own.Play(1.6, () => { stand(); if (here == 0) here = own.His.Body!.HookHolds; if (there == 0) there = own.P.Body.HookHolds; });
                    TestContext.Out.WriteLine($"{where}: worst correction {own.Worst * 100:F1} cm");
                    Assert.That((here, there), Is.EqualTo((id, id)), where); Assert.That(own.Worst, Is.LessThan(0.35), where);
                }
            Assert.That((up, down), Is.EqualTo((4, 4)));
        }

        /// <summary>Two steep places uphill and two downhill beside the road, over ground on which the hook flies free.</summary>
        private static List<(GroundPoint At, double Yaw, double Rise)> Slopes(WorldMap map, double far)
        {
            var found = new List<(GroundPoint, double, double)>(); var ground = new PlainPhysics(map); int up = 0, down = 0;
            for (double along = 6300; along < 9000 && up + down < 4; along += 22)
            {
                RoadPoint p = map.Terrain.Road.At(along);
                foreach (double side in new[] { -11.0, 11 })
                {
                    double x = p.X - p.DirectionZ * side, z = p.Z + p.DirectionX * side; ground.Focus(new[] { new GroundPoint(x, z) }); if (ground.IsBlocked(x, z, 0.6)) continue; double y = ground.GroundHeight(x, z);
                    for (int i = 0; i < 16; i++)
                    {
                        double yaw = i * Math.PI / 8, s = Math.Sin(yaw), c = Math.Cos(yaw), rise = ground.GroundHeight(x + s * far, z + c * far) - y; if (Math.Abs(rise) < 2.7 || Math.Abs(rise) > 4 || (rise > 0 ? up : down) == 2) continue;
                        bool free = !ground.IsBlocked(x + s * far, z + c * far, 1.2); double before = y; for (double d = 0.5; d <= far && free; d += 0.5) { double h = ground.GroundHeight(x + s * d, z + c * d); free = Math.Abs(h - before) < 0.18 && !ground.IsBlocked(x + s * d, z + c * d, 0.5) && ground.Raycast(x + s * (d - 0.5), before + 1.2, z + c * (d - 0.5), s, 0, c, 0.5) >= 0.5; before = h; }
                        if (!free) continue; if (rise > 0) up++; else down++; found.Add((new GroundPoint(x, z), yaw, rise)); break;
                    }
                }
            }
            return found;
        }

        [TestCase(0), TestCase(3), TestCase(6)]
        public void ADodgeLetsGoInTheSameFrame(int delay)
        {
            Table t = Table.Sit(delay);
            Beast b = t.Beast(CreatureKind.Warden, 11); double x = b.X, z = b.Z;
            t.His.Send(new HookMessage(0));
            t.Play(2, () => { b.PutAt(x, z); if (t.His.Body!.Action == ActionId.Haul && t.His.Body.ActionTime > 0.1) t.His.Controls = () => new Intent { MoveX = 1, Buttons = Buttons.Dodge }; });
            Assert.That(b.DistanceTo(t.P.Body.X, t.P.Body.Z), Is.GreaterThan(4)); Assert.That(t.P.HookThing, Is.Null); Assert.That(t.His.Body!.HookHolds, Is.Zero);
        }

        /// <summary>What comes to him moves nobody but itself, and arrives on his screen as it does on the server.</summary>
        [TestCase(0), TestCase(3), TestCase(6)]
        public void ASmallOneIsSeenToComeAndTheOtherSeesTheChain(int delay)
        {
            Table t = Table.Sit(delay);
            Fiend f = t.Small(FiendKind.Ribling, 10); t.Play(0.6); t.Forget();
            Assert.That(Hooks.Meets(t.His.Remotes, t.His.View, 0, t.His.Physics)?.Id, Is.EqualTo(f.Id));
            t.His.Send(new HookMessage(0));
            var chain = new List<EntityState>(); bool foretold = false;
            t.Play(1.8, () =>
            {
                foretold |= t.His.Body!.HookHolds == f.Id;
                foreach (Remote r in t.Other.Remotes.Values) if (r.State.Kind == EntityKind.Hook) chain.Add(r.State);
            });
            Assert.That(foretold); Assert.That(t.P.DistanceTo(f.X, f.Z), Is.LessThan(1.8));
            Remote seen = t.His.Remotes[f.Id]; Assert.That(GameMath.Distance(seen.Pose.X, seen.Pose.Z, f.X, f.Z), Is.LessThan(0.35));
            Assert.That(chain.Select(e => e.Look).Distinct(), Is.EqualTo(new int?[] { t.His.Id })); Assert.That(chain.Any(e => e.Target == f.Id));
            Assert.That(t.Other.Remotes.Values.Any(r => r.State.Kind == EntityKind.Hook), Is.False, "gone again");
            Assert.That(t.Worst, Is.LessThan(0.3)); Assert.That(t.Usual, Is.LessThan(0.05));
        }

        /// <summary>The ring marks nobody whom the claws could only reach through a wall.</summary>
        [Test]
        public void TheRingPromisesNobodyBehindAThinWall()
        {
            var map = new WorldMap(); var open = new PlainPhysics(map); RoadPoint p = map.Terrain.Road.At(1240); var at = new DrawnPose(p.X, open.GroundHeight(p.X, p.Z), p.Z, 0);
            Remote Stands(int id, double ahead) { Remote r = Foe(id, p.X, p.Z + ahead); return r; }
            var all = new Dictionary<int, Remote> { [1] = Stands(1, 6), [2] = Stands(2, 9) }; double skin = 6 - FiendNature.Of(FiendKind.Ribling).Radius;
            Assert.That(Hooks.Meets(all, at, 0, open)?.Id, Is.EqualTo(1));
            foreach (double thick in new[] { 0.05, 0.1, 0.2, 0.4 }) Assert.That(Hooks.Meets(all, at, 0, new OneWall(open, p.Z + skin - 0.02 - thick, p.Z + skin - 0.02)), Is.Null, $"{thick} m");
            Assert.That(Hooks.Meets(all, at, 0, new OneWall(open, p.Z + 7, p.Z + 7.1))?.Id, Is.EqualTo(1), "a wall behind it hinders nothing");
        }

        /// <summary>Real ground with a wall from east to west across it.</summary>
        private sealed class OneWall : IPhysics
        {
            private readonly IPhysics _real; private readonly double _from, _to;
            public OneWall(IPhysics real, double from, double to) { _real = real; _from = from; _to = to; }
            public double Raycast(double x, double y, double z, double dx, double dy, double dz, double max)
            {
                double real = _real.Raycast(x, y, z, dx, dy, dz, max); if (z > _from && z < _to) return 0; if (Math.Abs(dz) < 1e-9) return real;
                double meets = ((dz > 0 ? _from : _to) - z) / dz; return meets >= 0 ? Math.Min(real, meets) : real;
            }
            public bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz) => _real.MoveCapsule(ref x, ref y, ref z, dx, dy, dz);
            public double GroundHeight(double x, double z) => _real.GroundHeight(x, z);
            public bool IsBlocked(double x, double z, double radius) => _real.IsBlocked(x, z, radius);
            public bool IsWalled(double x, double z, double radius) => _real.IsWalled(x, z, radius);
            public void Focus(IReadOnlyList<GroundPoint> players, int budget) => _real.Focus(players, budget);
            public void SetGate(bool open) => _real.SetGate(open);
            public void SetShops(int open) { }
        }

        /// <summary>The window opens on the server. A press that comes in time there is a riposte there, and here.</summary>
        [TestCase(0), TestCase(3)]
        public void ARiposteBeginsAtOnceWhenTheWindowIsKnown(int delay)
        {
            Table t = Table.Sit(delay);
            t.P.Body.Riposte = Fencing.RiposteTime; bool pressed = false, began = false; double open = 0;
            t.Play(1.6, () =>
            {
                open = Math.Max(open, t.His.Body!.Riposte);
                if (!pressed && t.His.Body.Riposte > 0) { pressed = true; t.His.Controls = () => new Intent { Buttons = Buttons.Light }; }
                began |= t.His.Body.Action == ActionId.Riposte;
            });
            Assert.That(open, Is.GreaterThan(0.4)); Assert.That(began); Assert.That(t.P.Body.Riposte, Is.Zero);
        }

        // --- What the screen makes of it ---

        private static Remote Foe(int id, double x, double z, double vx = 0, EntityKind kind = EntityKind.Ribling, string act = "run") =>
            new Remote(id) { Pose = new DrawnPose(x, 0, z, 0), VelocityX = vx, State = new EntityState { Id = id, Kind = kind, X = x, Z = z, Health = 1, Animation = act } };

        [Test]
        public void HeShouldersOnlyWhatStandsInHisWay()
        {
            float Press(double vz, params Remote[] all) => Jostle.On(all.ToDictionary(r => r.Id), 0, 0, 0, vz);
            Remote small = Foe(90, 0, 0.9, 0, EntityKind.Ribling);
            Assert.That(Press(5.7, small), Is.GreaterThan(0.5f)); Assert.That(Press(0, small), Is.Zero, "he stands"); Assert.That(Press(-5.7, small), Is.Zero, "it is behind him"); Assert.That(Press(5.7, Foe(91, 0, 2.5, 0, EntityKind.Ribling)), Is.Zero, "too far");
            Assert.That(Press(5.7, Foe(92, 0, 0.9, 0, EntityKind.Reeve)), Is.Zero, "nobody shoulders a leader"); Assert.That(Press(5.7, small, Foe(93, 0.5, 0.8, 0, EntityKind.Murmur), Foe(94, -0.5, 0.8, 0, EntityKind.Murmur)), Is.EqualTo(1f));
        }

        [Test]
        public void ItGoesWhereHeAimsAndAheadOfWhoeverIsPlainlyMeant()
        {
            double Aim(double aim, GroundPoint? pointer, bool helps, params Remote[] all) => Hooks.Aim(all.ToDictionary(r => r.Id), new DrawnPose(0, 0, 0, 0), aim, pointer, helps);
            Assert.That(Aim(0.3, new GroundPoint(3, 9), true), Is.EqualTo(0.3), "nobody there");
            Assert.That(Aim(0.3, new GroundPoint(0.5, 9), true, Foe(1, 0, 9)), Is.Zero.Within(1e-9)); Assert.That(Aim(0.3, new GroundPoint(3, 9), true, Foe(1, 0, 9)), Is.EqualTo(0.3), "past it, because he points past it");
            Assert.That(Aim(0, new GroundPoint(0, 9), true, Foe(1, 0, 9, 3)), Is.InRange(0.1, 0.2), "ahead of one that runs");
            Assert.That(Aim(0.2, null, true, Foe(1, 0, 9)), Is.Zero.Within(1e-9)); Assert.That(Aim(0.2, null, false, Foe(1, 0, 9)), Is.EqualTo(0.2), "help can be switched off"); Assert.That(Aim(1, null, true, Foe(1, 0, 9)), Is.EqualTo(1));
            foreach (Remote no in new[] { Foe(1, 0, 9, 0, EntityKind.Player), Foe(1, 0, 9, 0, EntityKind.Npc), Foe(1, 0, 9, 0, EntityKind.Echo), Foe(1, 0, 9, 0, EntityKind.Murmur, "out") }) { EntityState e = no.State; e.AnimationTime = 0.3; no.State = e; Assert.That(Aim(0.2, new GroundPoint(0, 9), true, no), Is.EqualTo(0.2), no.State.Kind.ToString()); }
        }

        [Test]
        public void TheScreenTellsWhatHeCanDo()
        {
            Table t = Table.Sit(1); var craft = new Craft[3];
            SelfState Look(double riposte = 0, bool has = false) { SelfState s = t.His.Snapshot!.Self; HookWords.Crafts(s, riposte, has, craft); return s; }
            Look(); Assert.That((craft[0].Action, craft[0].Text, craft[0].IsReady, craft[1].Text, craft[2].Text), Is.EqualTo((PlayAction.Mend, "The hook", true, "", "")));
            Look(0.5, true); Assert.That((craft[0].Text, craft[1].Text, craft[1].Action), Is.EqualTo(("Take hold", "Riposte", PlayAction.Light)));
            int key = HookWords.Key(Look(), 0, false); Assert.That(new[] { HookWords.Key(Look(), 0.5, false), HookWords.Key(Look(), 0, true) }, Has.None.EqualTo(key));
            t.His.Send(new HookMessage(0)); t.Play(1.2); Look(); Assert.That(craft[0].Text, Does.StartWith("The hook, in ")); Assert.That(craft[0].IsReady, Is.False); Assert.That(HookWords.Key(Look(), 0, false), Is.Not.EqualTo(key));
            foreach (string line in HookWords.Lines) Assert.That(Words.WithKeys(line, a => "K"), Does.Not.Contain("{"));
            Assert.That(HookWords.WhyNotBuy(WeaponId.Spear, CallingId.Veteran), Is.EqualTo("It wants two hands.")); Assert.That(HookWords.WhyNotBuy(WeaponId.Axe, CallingId.Veteran), Is.Null); Assert.That(HookWords.WhyNotBuy(WeaponId.Spear, CallingId.Cook), Is.Null); Assert.That(HookWords.WhyNotBuy(ItemId.Bread, CallingId.Veteran), Is.Null);
            // Whoever has none is told so, and nothing is shown.
            Assert.That(t.Other.WhyNotHook(), Does.Contain("no hook")); t.Other.Send(new HookMessage(0)); Assert.That(t.Other.Body!.Action, Is.EqualTo(ActionId.Move));
        }

        /// <summary>Sixty stand within its reach. Here and on the server it takes hold of the same one, and nothing is set right afterwards.</summary>
        [TestCase(0), TestCase(3)]
        public void InASwarmItIsForetoldWhomItTakes(int delay)
        {
            Table t = Table.Sit(delay); Fiend last = null!;
            for (int i = 0; i < 60; i++) { last = t.Small(FiendKind.Ribling, 11); if (i < 59) { double a = 0.4 + 5.4 * (i % 20) / 19, r = 5 + i / 20 * 2; last.PutAt(t.P.Body.X + Math.Sin(a) * r, t.P.Body.Z + Math.Cos(a) * r, 0, 60); } }
            t.Play(0.6); t.Forget(); t.His.Send(new HookMessage(0)); int here = 0, there = 0; t.Play(1.2, () => { if (here == 0) here = t.His.Body!.HookHolds; if (there == 0) there = t.P.Body.HookHolds; });
            Assert.That((here, there), Is.EqualTo((last.Id, last.Id))); Assert.That(t.Worst, Is.LessThan(0.35));
        }

        [Test]
        public void AChainSagsWhileItIsSlackAndGoesTaut()
        {
            Assert.That(Hooks.Sag(10, 0), Is.InRange(0.6, 1.15)); Assert.That(Hooks.Sag(10, 1), Is.Zero); Assert.That(Hooks.Sag(4, 0), Is.LessThan(Hooks.Sag(10, 0)));
            foreach (double tension in new[] { 0.0, 0.5, 1 })
                foreach (double part in new[] { 0.0, 1 }) { (double down, double aside) = Hooks.Hangs(part, 9, tension, 0.3); Assert.That(Math.Abs(down) + Math.Abs(aside), Is.LessThan(1e-9), "it hangs between its ends"); }
            Assert.That(Hooks.Hangs(0.5, 9, 0, 2).Down, Is.GreaterThan(0.5)); Assert.That(Math.Abs(Hooks.Hangs(0.5, 9, 1, 2).Down), Is.LessThan(0.01));
        }

        [Test]
        public void TheChainHangsInTheRingOfTheGrapnelAndComesOutOfTheBarrel()
        {
            var laid = new Hooks.Laid[Hooks.MostPieces]; var from = new System.Numerics.Vector3(3, 1.3f, -8); System.Numerics.Vector3 Up(Hooks.Laid l) => System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitY, l.Turn);
            foreach (float tension in new[] { 0f, 0.4f, 1 })
                for (float length = 0; length < 14.5f; length += 0.37f)
                    foreach (float turn in new[] { 0f, 1.1f, 3.14159f, 4.6f })
                    {
                        string where = $"{length:0.00} m out, {tension} taut, {turn}"; var way = new System.Numerics.Vector3((float)Math.Sin(turn), 0, (float)Math.Cos(turn)); var head = from + way * length - System.Numerics.Vector3.UnitY * Math.Min(length * 0.1f, 0.5f);
                        Hooks.Laid claws = Hooks.Grapnel(from, head, way, tension, 0.2); Assert.That((claws.At - head).Length(), Is.LessThan(Hooks.Claws), where); Assert.That(System.Numerics.Vector3.Dot(Up(claws), way), Is.GreaterThan(0.7), where + ": its claws look ahead");
                        if (length == 0) Assert.That((claws.At - from).Length(), Is.LessThan(1e-4), "at rest it sits in the muzzle");
                        int count = Hooks.Lay(from, claws, tension, 0.2, laid); if (length < 0.2f) { Assert.That(count, Is.LessThan(3), where); continue; }
                        Assert.That(count, Is.InRange(1, Hooks.MostPieces - 1), where); Assert.That((laid[0].At - (claws.At - Up(claws) * Hooks.Ring)).Length(), Is.LessThan(1e-3), where + ": the first link goes through the ring");
                        for (int i = 1; i < count; i++) Assert.That((laid[i].At - laid[i - 1].At).Length(), Is.EqualTo(Hooks.Pitch).Within(0.012), where + ": links neither part nor slide through one another");
                        for (int i = 0; i < count; i++) Assert.That(Math.Abs(laid[i].Turn.Length() - 1), Is.LessThan(1e-3), where);
                        System.Numerics.Vector3 last = laid[count - 1].At; Assert.That((last - from).Length(), Is.LessThan(Hooks.Pitch * 1.5f), where + ": the last one is in the barrel");
                        if (count > 1) Assert.That((last + Up(laid[count - 1]) * Hooks.Pitch - from).Length(), Is.LessThan(Hooks.Pitch * 1.2f), where);
                    }
        }

        /// <summary>The page of the pack came after him, and shows a picture of whoever opens it.</summary>
        [Test]
        public void EveryCallingHasAFigureInThePack()
        {
            var at = new System.IO.DirectoryInfo(AppContext.BaseDirectory); while (!System.IO.Directory.Exists(System.IO.Path.Combine(at.FullName, "unity", "Assets"))) at = at.Parent!;
            foreach (CallingId c in Rules.Names.Callings.All) Assert.That(System.IO.File.Exists(System.IO.Path.Combine(at.FullName, "unity/Assets/LongNight/Game/Interface/Resources/LongNight/Interface/Figures", c.Name() + ".png")), c.Name());
        }

        [Test]
        public void TheHookIsHeardAsWhatItIs()
        {
            foreach (string own in new[] { "hook_shot", "hook_bite", "hook_miss" })
            {
                Assert.That(Sounds.Own, Does.Contain(own)); Assert.That(Interpreter.Read("parry", own, "", 1), Is.SameAs(LayerTable.Of(own)));
                Assert.That(LayerTable.Of(own).Length, Is.GreaterThan(1));
            }
            foreach (string own in new[] { "hook_raise", "riposte_open", "riposte_thrust" }) Assert.That(LayerTable.All.Any(l => l.Key == own), own);
        }
    }
}

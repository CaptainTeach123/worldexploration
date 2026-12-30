#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Every effect of every trophy, called from the few places in the simulation where one can matter.</summary>
    internal sealed class Charms
    {
        private const double UntouchedFor = 1.2, Fatal = 9999;

        private readonly GameServer _world;

        public Charms(GameServer world) => _world = world;

        private List<ServerPlayer> Players => _world.Players;
        private double Now => _world.Now;

        /// <summary>The number behind a worn trophy at its degree, or 0 when it is not worn.</summary>
        private static double Has(ServerPlayer p, TrophyId id)
        {
            if (!p.Charm.Wears(id)) return 0;
            Trophy t = Trophies.Get(id);
            return p.Charm.DegreeOf(id) > 1 ? t.Second : t.First;
        }

        private static bool AreNear(ServerPlayer p, ServerPlayer q, double distance) => p.DistanceTo(q.Body.X, q.Body.Z) <= distance;

        /// <summary>
        /// Gives somebody the trophy of a beast, made for their calling. A second one deepens the first, and a third has
        /// nothing new to teach: then this returns null.
        /// </summary>
        public OwnedTrophy? Award(ServerPlayer p, CreatureKind beast)
        {
            TrophyId id = Trophies.For(beast, p.CallingId);
            int degree = p.Charm.DegreeOf(id) + 1;
            if (degree > Trophies.DeepestDegree) return null;
            p.Charm.Own(id, degree);
            if (degree == 1 && p.Charm.Worn.Length < Trophies.MostWorn) p.Charm.Worn = Join(p.Charm.Worn, id);
            return new OwnedTrophy(id, degree);
        }

        private static TrophyId[] Join(TrophyId[] worn, TrophyId more)
        {
            var all = new TrophyId[worn.Length + 1];
            worn.CopyTo(all, 0);
            all[worn.Length] = more;
            return all;
        }

        /// <summary>Changes what is worn. Does nothing unless all of it is owned.</summary>
        public static void Wear(ServerPlayer p, IReadOnlyList<TrophyId> ids)
        {
            var worn = new List<TrophyId>();
            foreach (TrophyId id in ids)
            {
                if (p.Charm.DegreeOf(id) == 0 || worn.Contains(id)) return;
                worn.Add(id);
            }
            p.Charm.Worn = worn.ToArray();
        }

        // --- Taking blows ---

        /// <summary>Somebody who takes this blow on their guard in place of a companion.</summary>
        public ServerPlayer? ShieldOf(ServerPlayer p)
        {
            foreach (ServerPlayer q in Players)
            {
                double reach = q != p && q.IsUp && q.Body.Action == ActionId.Block ? Has(q, TrophyId.HoundSoldier) : 0;
                if (reach > 0 && AreNear(p, q, reach)) return q;
            }
            return null;
        }

        public bool GuardsAllRound(ServerPlayer p) => Has(p, TrophyId.HoundSoldier) > 0 || IsRooted(p);

        /// <summary>Nothing breaks this guard, and it blocks what cannot be blocked.</summary>
        public bool IsRooted(ServerPlayer p)
        {
            double after = Has(p, TrophyId.WardenSoldier);
            return after > 0 && p.Body.Action == ActionId.Block && p.Body.ActionTime > after;
        }

        public bool IsUntouchable(ServerPlayer p)
        {
            double turns = p.Body.Action == ActionId.TurnShadow || p.Body.Action == ActionId.TurnLight ? Has(p, TrophyId.VoiceProfessor) : 0;
            return p.Charm.SparedUntil > Now || (p.Body.Action == ActionId.Haul && p.Charm.Wears(TrophyId.MarrowVeteran)) || (p.Body.Action == ActionId.TurnShadow ? turns > 0 : turns > 1);
        }

        /// <summary>The harm that a blow finally does.</summary>
        public double Taken(ServerPlayer p, double damage) => damage > 0 && p.Charm.PactUntil > Now ? Fatal : damage;

        /// <summary>Called when a blow would fell somebody. Returns the life that they keep instead, or 0.</summary>
        public double Spare(ServerPlayer p)
        {
            CharmState c = p.Charm;
            if (c.CrownUntil > Now || LightCandles(p)) return 1;
            if (c.Grace > 0)
            {
                double left = c.Grace;
                c.Grace = 0;
                return StandAgain(p, left, "The meal was blessed. You are spared, this once.");
            }
            double mends = Has(p, TrophyId.SaintVeteran);
            if (mends > 0 && p.SpellReadyAt <= Now)
            {
                p.SpellReadyAt = p.Charm.ReadyAt[(int)TrophyId.SaintVeteran] = Now + mends;
                return StandAgain(p, 30, "The chain takes the blow, and flies to pieces. You are still standing.");
            }
            double price = Has(p, TrophyId.HoundMerchant);
            if (price == 0 || p.Pack[ItemId.Coin] < price) return 0;
            p.Pack[ItemId.Coin] = 0;
            return StandAgain(p, price < 30 ? 45 : 20, "The purse is empty, and you are still standing.");
        }

        private double StandAgain(ServerPlayer p, double health, string why)
        {
            p.Charm.SparedUntil = Now + UntouchedFor;
            _world.Toast(p, why);
            _world.PlaySound("bell", p.Body.X, p.Body.Y + 1, p.Body.Z, 0.35, 1.6);
            return health;
        }

        private bool LightCandles(ServerPlayer p)
        {
            double burns = Has(p, TrophyId.SaintSoldier);
            if (burns == 0 || p.Charm.CrownSpent || !p.IsUp) return false;
            p.Charm.CrownSpent = true; p.Charm.CrownUntil = Now + burns;
            _world.Toast(p, "The candles light. Nothing can fell you while they burn.");
            _world.PlaySound("bell", p.Body.X, p.Body.Y + 2, p.Body.Z, 0.6, 1.2);
            return true;
        }

        public void Wounded(ServerPlayer p) { if (p.IsUp && p.Health < 25) LightCandles(p); }
        public void HasFallen(ServerPlayer p) { foreach (ServerPlayer q in Players) if (q != p && AreNear(p, q, 25)) LightCandles(q); }

        public void HasParried(ServerPlayer p, Beast b)
        {
            double bare = Has(p, TrophyId.VoiceSoldier);
            if (bare == 0) return;
            b.BareUntil = Math.Max(b.BareUntil, Now + bare);
            b.LieOpen(bare, LaidBare);
            _world.PlaySound("bell", p.Body.X, p.Body.Y + 1, p.Body.Z, 0.5, 0.9);
        }

        /// <summary>Openness of a beast that nothing protects any more.</summary>
        private const double LaidBare = 1.61;

        // --- Giving them ---

        /// <summary>Multiplies the harm of a blow that lands.</summary>
        /// <param name="hide">What the nature of the foe leaves of the blow.</param>
        /// <param name="isFirst">The first body that a stroke finds. Thorns count strokes, and not bodies.</param>
        public double Dealt(ServerPlayer p, IFoe foe, double hide, bool isFirst)
        {
            CharmState c = p.Charm;
            c.SeenUntil = Math.Max(c.SeenUntil, Now + 3); c.StillSince = Now;
            double needed = Has(p, TrophyId.SaintFarmer);
            if (isFirst && needed > 0 && foe is Beast b && !b.IsHeld && ++c.Thorns >= needed)
            {
                c.Thorns = 0;
                Fight.Stun(b, Fight.Reel, 2.6, 1.2);
                _world.PlaySound("branch", b.X, b.Y + 1, b.Z, 1.4, 0.6);
                _world.Toast(p, "The thorns bloom.");
            }
            double pact = c.PactUntil > Now ? Math.Max(1, Has(p, TrophyId.WardenMerchant)) : 1;
            return pact * (hide < 1 && foe.Openness == LaidBare ? 1 / hide : 1);
        }

        // --- The hook and the blade of the Veteran ---

        /// <summary>His hook has taken hold of something. It may have eyes for nobody else then.</summary>
        public void HasHooked(ServerPlayer p, IFoe foe)
        {
            double holds = Has(p, TrophyId.HoundVeteran);
            if (holds == 0) return;
            if (foe is Beast b) { b.BoundTo = p.Id; b.BoundUntil = Now + holds; b.Target = p.Id; }
            else if (foe is Fiend f) { f.Pack.Chosen = p.Id; f.Pack.ChosenAt = Now; f.Pack.NextChoice = Now + holds; }
        }

        /// <summary>A parry begins the count anew.</summary>
        public void HasTurnedAside(ServerPlayer p) => p.Charm.Counts = (int)Has(p, TrophyId.VoiceVeteran);

        /// <summary>His riposte has landed.</summary>
        public void HasAnswered(ServerPlayer p)
        {
            double firm = Has(p, TrophyId.WardenVeteran);
            if (firm > 0) p.Charm.FirmUntil = Now + firm;
            if (p.Charm.Counts <= 0) return;
            p.Charm.Counts--;
            p.Body.Riposte = Fencing.RiposteTime;
        }

        public bool IsFirm(ServerPlayer p) => p.Charm.FirmUntil > Now;

        // --- The craft of the Professor ---

        /// <summary>Whether somebody is still held by the aura, although they have left it.</summary>
        public bool IsOnLeash(ServerPlayer p, ServerPlayer q) => p.LastHealed == q.Id && Has(p, TrophyId.HoundProfessor) is double reach && reach > 0 && AreNear(p, q, reach);

        /// <summary>The share of a spell that runs on to somebody else, and who that is. Null when it ends where it was sent.</summary>
        public ServerPlayer? ThreadFrom(ServerPlayer p, ServerPlayer healed, out double share)
        {
            share = Has(p, TrophyId.MarrowProfessor);
            ServerPlayer? worst = null;
            if (share > 0) foreach (ServerPlayer q in Players) if (q != healed && q.IsUp && q.IsHere && q.Share < (worst?.Share ?? 1) && AreNear(healed, q, 8)) worst = q;
            return worst;
        }

        /// <summary>Briars slow whatever hunts across them.</summary>
        public bool IsBriared(double x, double z)
        {
            foreach (ServerPlayer p in Players) if (p.Casts(AuraKind.Shadow) && p.DistanceTo(x, z) < Has(p, TrophyId.WardenProfessor)) return true;
            return false;
        }

        /// <summary>She has come back out of the shadow, which took this much from her.</summary>
        public void GiveBack(ServerPlayer p, double taken)
        {
            double share = Has(p, TrophyId.SaintProfessor);
            if (share == 0 || taken <= 0) return;
            foreach (ServerPlayer q in Players) if (q != p && q.IsUp && AreNear(p, q, Healing.AuraRadius)) _world.Cure(p, q, taken * share);
        }

        // --- Food, fire and the fallen ---

        /// <summary>How far away companions are fed when somebody eats. Zero when they are not.</summary>
        public double TableOf(ServerPlayer p) => Has(p, TrophyId.HoundCook);

        /// <summary>Somebody has eaten a cooked meal.</summary>
        public void Bless(ServerPlayer p)
        {
            foreach (ServerPlayer q in Players)
            {
                double reach = q.IsUp ? Has(q, TrophyId.SaintCook) : 0;
                if (reach == 0 || !AreNear(p, q, reach)) continue;
                p.Charm.Grace = reach > 12 ? 45 : 15;
                _world.Toast(p, "A plate was set for you.");
                return;
            }
        }

        public double RaiseTime(ServerPlayer p, ServerPlayer fallen) =>
            Has(p, TrophyId.MarrowCook) > 0 ? 1 : Math.Min(Dying.LongestRaise, Survival.ReviveTime + Dying.LongerRaise * Math.Max(0, fallen.TimesFallen - 1));
        public double RaiseHealth(ServerPlayer p) => Math.Max(Survival.RaisedHealth, Has(p, TrophyId.MarrowCook));
        public int CampWood(ServerPlayer p) => Has(p, TrophyId.WardenCook) > 0 ? 1 : Survival.FireStartWood;
        /// <summary>Whether water can put out a fire that this player lit.</summary>
        public bool CanDrown(ServerPlayer? owner) => owner == null || Has(owner, TrophyId.WardenCook) == 0;

        public void LayRowan(ServerPlayer p)
        {
            double mends = Has(p, TrophyId.WardenFarmer);
            if (mends == 0) return;
            _world.PlaceFor(p, EntityKind.Grove, p.Body.X, p.Body.Z, 40).Strength = mends;
            _world.Toast(p, "The sprig takes root.");
        }

        // --- Time ---

        public void Step(ServerPlayer p)
        {
            Body b = p.Body;
            b.Boons = (Has(p, TrophyId.HoundFarmer) > 0 ? Boons.Fleet : Boons.None) | (IsWarmed(b) ? Boons.Warm : Boons.None);
            if (p.IsUp) StandStill(p, b, p.Charm);
            if (b.Action == ActionId.Haul && Has(p, TrophyId.MarrowVeteran) is double after && after > 0) p.Charm.SparedUntil = Math.Max(p.Charm.SparedUntil, Now + after);
        }

        /// <summary>Beside a fire that was lit by somebody with the warm stone.</summary>
        private bool IsWarmed(Body b)
        {
            foreach (ServerPlayer q in Players)
            {
                double reach = Has(q, TrophyId.WardenCook);
                if (reach > 0 && _world.IsFireOf(q.Id, b.X, b.Z, reach)) return true;
            }
            return false;
        }

        /// <summary>The scarecrow's hood: feet and hands all have to be quiet.</summary>
        private void StandStill(ServerPlayer p, Body b, CharmState c)
        {
            if (b.Speed > 0.25 || b.Action != ActionId.Move)
            {
                if (c.IsOverlooked) c.SeenUntil = Now + 12;
                c.StillSince = Now;
            }
            double hood = Has(p, TrophyId.VoiceFarmer), stood = Now - c.StillSince - 1.2;
            c.IsOverlooked = hood > 0 && Now > c.SeenUntil && stood > 0 && stood < hood;
            // Used up. It begins again after a while, even for somebody who has not moved.
            if (hood > 0 && stood >= hood && Now > c.SeenUntil) c.StillSince = c.SeenUntil = Now + 12;
        }

        public void BeginDusk() { foreach (ServerPlayer p in Players) p.Charm.CrownSpent = false; }

        /// <summary>Where beasts are, for whoever can read their tracks. Null for everybody else.</summary>
        public GroundPoint[]? TracksFor(ServerPlayer p)
        {
            double reach = Has(p, TrophyId.HoundFarmer);
            if (reach == 0) return null;
            foreach (Beast b in _world.Beasts) if (!b.Asleep && p.DistanceTo(b.X, b.Z) < reach) return new[] { new GroundPoint(GameMath.RoundHalfUp(b.X), GameMath.RoundHalfUp(b.Z)) };
            return Array.Empty<GroundPoint>();
        }

        public RiteState[] RitesOf(ServerPlayer p)
        {
            int count = 0;
            foreach (TrophyId id in p.Charm.Worn) if (Trophies.Get(id).Call != null) count++;
            if (count == 0) return Array.Empty<RiteState>();
            var rites = new RiteState[count];
            foreach (TrophyId id in p.Charm.Worn) if (Trophies.Get(id).Call != null) rites[--count] = new RiteState(id, (int)Math.Max(0, Math.Ceiling(p.Charm.ReadyAt[(int)id] - Now)));
            Array.Reverse(rites);
            return rites;
        }

        // --- Calling on them ---

        /// <summary>Calls on one worn trophy, or on the first that is ready.</summary>
        public void Call(ServerPlayer p, TrophyId? wanted)
        {
            string? why = null;
            foreach (TrophyId id in p.Charm.Worn)
            {
                Trophy t = Trophies.Get(id);
                if (t.Call == null || (wanted != null && wanted != id)) continue;
                double left = p.Charm.ReadyAt[(int)id] - Now;
                string? no = left > 0 ? $"{t.Name} is silent for another {Math.Ceiling(left)} seconds." : Answer(p, id);
                if (no == null) { p.Charm.ReadyAt[(int)id] = Now + t.Wait; return; }
                why ??= no;
            }
            _world.Toast(p, why ?? "You wear nothing that answers to a call.");
        }

        /// <summary>Does what the trophy does. Returns why it could not, or null.</summary>
        private string? Answer(ServerPlayer p, TrophyId id)
        {
            Body b = p.Body;
            double n = Has(p, id);
            switch (id)
            {
                case TrophyId.MarrowSoldier: return CastNet(p, n);
                case TrophyId.MarrowMerchant:
                    if (_world.IsBeastWithin(b.X, b.Z, 80) || _world.IsPackWithin(b.X, b.Z, 40)) return "Not with that thing so close.";
                    if (n < 2 && _world.FireNear(b.X, b.Z, 5) == null) return "The ink only moves by firelight.";
                    return _world.OpenShopFromAfar(p) ? null : "You have not dealt with anybody yet.";
                case TrophyId.MarrowFarmer:
                    _world.PlaceFor(p, EntityKind.Reeds, b.X, b.Z, n);
                    _world.PlaySound("rain", b.X, b.Y, b.Z, 0.8, 1.3);
                    return null;
                case TrophyId.WardenMerchant:
                    p.Charm.PactUntil = Now + 12;
                    _world.PlaySound("groan", b.X, b.Y + 1, b.Z, 0.7, 1.2);
                    _world.Toast(p, "The clause is invoked. Do not be touched.");
                    return null;
                case TrophyId.VoiceMerchant:
                    double x = b.X + StableMath.Sin(b.Yaw) * 9, z = b.Z + StableMath.Cos(b.Yaw) * 9;
                    _world.PlaceFor(p, EntityKind.Echo, x, z, n).Yaw = b.Yaw;
                    _world.PlaySound("voice_hello", x, b.Y + 1.5, z, 1, 1.1);
                    return null;
                case TrophyId.VoiceCook: RingForSupper(p, n); return null;
                case TrophyId.SaintMerchant: return PayIndulgence(p, (int)n);
                default: return "Nothing answers.";
            }
        }

        private string? CastNet(ServerPlayer p, double seconds)
        {
            Body b = p.Body;
            foreach (Beast t in _world.Beasts)
            {
                if (t.Asleep || t.Hidden || t.DistanceTo(b.X, b.Z) > 11 + t.Species.Radius) continue;
                if (Math.Abs(GameMath.WrapAngle(GameMath.Heading(t.X - b.X, t.Z - b.Z) - b.Yaw)) > 0.75) continue;
                if (t.States.Current == Fight.Turn || t.States.Current == Fight.Leave) return "The net finds nothing solid.";
                Fight.Stun(t, Fight.Reel, seconds, 1.1);
                _world.PlaySound("swing", t.X, t.Y + 1, t.Z, 1.5, 0.5);
                return null;
            }
            return "There is nothing before you to hold.";
        }

        private void RingForSupper(ServerPlayer p, double mends)
        {
            foreach (ServerPlayer q in Players)
            {
                if (!AreNear(p, q, 30)) continue;
                if (q.IsUp) _world.Cure(p, q, mends);
                else { q.DownSince = Now; _world.Toast(q, "A bell. Somebody is calling you to supper."); }
            }
            _world.PlaySound("bell", p.Body.X, p.Body.Y + 1, p.Body.Z, 0.7, 1.1);
            _world.Offer(p, ItemId.Bell, 30);
        }

        private string? PayIndulgence(ServerPlayer p, int price)
        {
            ServerPlayer? fallen = null;
            double nearest = 25;
            foreach (ServerPlayer q in Players)
            {
                double d = p.DistanceTo(q.Body.X, q.Body.Z);
                if (q != p && !q.IsUp && d <= nearest) { fallen = q; nearest = d; }
            }
            if (fallen == null && p.Health >= p.FullHealth - 1) return "Nobody here needs forgiving.";
            if (!p.Pack.TryTake(ItemId.Coin, price)) return $"It costs {price} coins.";
            if (fallen != null) _world.StandUp(fallen, 60, p); else _world.Cure(p, p, 100);
            _world.PlaySound("bell", p.Body.X, p.Body.Y + 1, p.Body.Z, 0.5, 1.3);
            return null;
        }

        // --- Saving ---

        public CharmSave Save(CharmState c)
        {
            var s = new CharmSave { CrownSpent = c.CrownSpent, Grace = c.Grace, Trader = c.Trader };
            foreach (OwnedTrophy t in c.Owned) s.Owned[t.Id] = t.Degree;
            s.Worn.AddRange(c.Worn);
            for (int i = 0; i < c.ReadyAt.Length; i++) if (c.ReadyAt[i] > Now) s.Waits[(TrophyId)i] = c.ReadyAt[i] - Now;
            return s;
        }

        /// <summary>The Empty Sleeve is not called on, so what it waits is its effect: the time until the chain is mended.</summary>
        private static double LongestWait(TrophyId id, int degree)
        {
            Trophy t = Trophies.Get(id);
            return id != TrophyId.SaintVeteran ? t.Wait : degree > 1 ? t.Second : degree == 1 ? t.First : 0;
        }

        /// <summary>Damaged saves are put right: nobody wears what they do not own, or a trophy of another calling.</summary>
        public CharmState Load(CharmSave s, CallingId calling)
        {
            var c = new CharmState { CrownSpent = s.CrownSpent, Grace = s.Grace, Trader = s.Trader };
            foreach (KeyValuePair<TrophyId, int> t in s.Owned) if (Trophies.Get(t.Key).Calling == calling && t.Value > 0) c.Own(t.Key, Math.Min(t.Value, Trophies.DeepestDegree));
            var worn = new List<TrophyId>();
            foreach (TrophyId id in s.Worn) if (c.DegreeOf(id) > 0 && !worn.Contains(id) && worn.Count < Trophies.MostWorn) worn.Add(id);
            c.Worn = worn.ToArray();
            foreach (KeyValuePair<TrophyId, double> w in s.Waits) c.ReadyAt[(int)w.Key] = Now + Math.Min(w.Value, LongestWait(w.Key, c.DegreeOf(w.Key)));
            return c;
        }
    }
}

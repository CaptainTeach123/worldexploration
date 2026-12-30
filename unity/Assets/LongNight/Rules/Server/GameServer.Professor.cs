#nullable enable
using System;

namespace LongNight.Rules
{
    // The craft of the Professor: her aura and its dark side, her spell, her strength, and her herbs.
    public sealed partial class GameServer
    {
        /// <summary>More than this many requests at once come from no honest client.</summary>
        private const int MostAsked = 8;

        // --- Acts that a message asks for ---

        /// <summary>
        /// Keeps a spell or a change of aura until every command that was sent before it has been used. So it begins
        /// between the same two steps as in the client, and prediction agrees to the last bit.
        /// </summary>
        private static void Ask(ServerPlayer p, ClientMessage act)
        {
            if (!p.IsUp || p.Asked.Count >= MostAsked) { p.Answered++; return; }
            p.Asked.Enqueue(new AskedAct(p.Commands.Count > 0 ? p.LastQueued : p.Acknowledged, act));
        }

        private void AnswerAsked(ServerPlayer p)
        {
            while (p.Asked.Count > 0 && p.Asked.Peek().After <= p.Acknowledged)
            {
                ClientMessage act = p.Asked.Dequeue().Act;
                p.Answered++;
                if (!PlayerStep.CanAct(p.Body)) continue;
                string? why = act is CastMessage cast ? BeginCast(p, cast.Target) : BeginTurn(p, ((AuraMessage)act).To);
                if (why != null) Toast(p, why); else p.Reviving = 0;
            }
        }

        private static void ForgetAsked(ServerPlayer p) { p.Answered += p.Asked.Count; p.Asked.Clear(); }

        /// <summary>Whatever follows from the step that a body has just taken.</summary>
        private void FollowActs(ServerPlayer p, ActionId act, double time, AuraKind aura)
        {
            Body b = p.Body;
            if (act == ActionId.Cast && b.Action == ActionId.Cast && time < Healing.CastLeaves && b.ActionTime >= Healing.CastLeaves) SendSpell(p);
            if (b.Aura == aura) return;
            p.AuraReadyAt = Now + Healing.TurnWait;
            if (b.Aura == AuraKind.Mending) _charms.GiveBack(p, p.ShadowTook);
            p.ShadowTook = 0; p.IsSpent = false;
        }

        // --- The spell ---

        private string? BeginCast(ServerPlayer p, int target)
        {
            ServerPlayer? q = FindPlayer(target);
            string? why = Healer.WhyNotCast(p.Body, p.Mana, p.SpellReadyAt - Now, PatientOf(p, q), Physics);
            if (why != null) return why;
            Body b = p.Body;
            PlayerStep.Begin(b, ActionId.Cast, q == p ? b.Yaw : GameMath.Heading(q!.Body.X - b.X, q.Body.Z - b.Z));
            p.SpellReadyAt = Now + Healing.SpellWait; p.CastOn = target;
            return null;
        }

        /// <summary>The spell leaves her hands. They may have gone, fallen or been healed since she began, and then it costs nothing.</summary>
        private void SendSpell(ServerPlayer p)
        {
            ServerPlayer? q = FindPlayer(p.CastOn);
            string? why = Healer.WhyNotReach(p.Body, PatientOf(p, q), Physics);
            if (why != null || q == null) { if (why != null) Toast(p, why); return; }
            p.Mana -= Healing.SpellCost; p.LastHealed = q.Id;
            Soothe(p, q, Healing.SpellHeals);
            if (q != p) Toast(q, $"{p.Name} closes your wound.");
            if (_charms.ThreadFrom(p, q, out double share) is ServerPlayer next) Soothe(p, next, Healing.SpellHeals * share);
            HasHelped(p);
            PlaySound(Sounds.Spell, q.Body.X, q.Body.Y + 1, q.Body.Z);
        }

        private void Soothe(ServerPlayer by, ServerPlayer q, double health)
        {
            q.Soothing = Math.Min(q.FullHealth, q.Soothing + health);
            Tell(new CureEvent(CureKind.Spell, by.Id, q.Id), q.Body.X, q.Body.Z);
        }

        private static Patient? PatientOf(ServerPlayer p, ServerPlayer? q) =>
            q == null || !q.IsHere ? (Patient?)null : new Patient { Name = q.Name, X = q.Body.X, Y = q.Body.Y, Z = q.Body.Z, Health = q.Health / q.FullHealth, IsHerself = q == p };

        // --- Herbs ---

        /// <summary>One herb, bruised and shared out, serves everybody who stands near.</summary>
        private void ShareHerb(ServerPlayer p)
        {
            bool isAnyoneHurt = false, helps = false;
            foreach (ServerPlayer q in _players)
            {
                if (!IsUnderHand(p, q)) continue;
                isAnyoneHurt = true; helps |= q.Herb <= 0;
            }
            if (!helps) { Toast(p, isAnyoneHurt ? "The last one is still at work." : "Nobody near you has a wound to dress."); return; }
            SpendOne(p, ItemId.Yarrow);
            foreach (ServerPlayer q in _players)
            {
                if (!IsUnderHand(p, q)) continue;
                q.Herb = Healing.HerbHeals;
                Tell(new CureEvent(CureKind.Herb, p.Id, q.Id), q.Body.X, q.Body.Z);
                if (q != p) Toast(q, $"{p.Name} dresses your wound with yarrow.");
            }
            HasHelped(p);
        }

        private static bool IsUnderHand(ServerPlayer p, ServerPlayer q) => q.IsUp && q.IsHere && q.Health < q.FullHealth && p.DistanceTo(q.Body.X, q.Body.Z) <= Healing.HerbRadius;

        /// <summary>What a spell and a herb have begun goes on, whatever else happens to them, for as long as they are on their feet.</summary>
        private void StepCures(ServerPlayer p)
        {
            if (p.Soothing > 0) p.Soothing = GiveSome(p, p.Soothing, Healing.SpellHeals / Healing.SpellTakes);
            if (p.Herb > 0) p.Herb = GiveSome(p, p.Herb, Healing.HerbHeals / Healing.HerbTakes);
        }

        /// <summary>Returns what is left to give. Nothing is kept for later by somebody who is whole.</summary>
        private double GiveSome(ServerPlayer p, double left, double rate)
        {
            if (p.Health >= p.FullHealth) return 0;
            double now = Math.Min(left, rate * Dt);
            Heal(p, now);
            return left - now;
        }

        // --- The aura ---

        private void StepAuras()
        {
            foreach (ServerPlayer p in _players)
            {
                if (p.IsUp && p.Health < p.FullHealth) MendByAura(p);
                if (p.Casts(AuraKind.Shadow)) StepShadow(p);
            }
        }

        /// <summary>Gives somebody what the best aura gives that they stand in. Several do not add up.</summary>
        private void MendByAura(ServerPlayer q)
        {
            double best = 0;
            ServerPlayer? by = null;
            foreach (ServerPlayer p in _players)
            {
                if (!p.Casts(AuraKind.Mending) || (p.DistanceTo(q.Body.X, q.Body.Z) > Healing.AuraRadius && !_charms.IsOnLeash(p, q))) continue;
                double rate = IsBeastWithin(p.Body.X, p.Body.Z, Healing.Danger) ? Healing.AuraRateInDanger : Healing.AuraRate;
                if (rate > best) { best = rate; by = p; }
            }
            if (by == null) return;
            Heal(q, best * Dt);
            if (by != q) HasHelped(by);
        }

        /// <summary>
        /// It takes from her and from every beast near, and from the beasts only for as long as she has something to pay
        /// with. When she has not, it lets go of her by itself, and whatever heals her from then on does not hold it.
        /// </summary>
        private void StepShadow(ServerPlayer p)
        {
            Body b = p.Body;
            double cost = Healing.ShadowCost * Dt, spare = p.Health - Healing.ShadowLeaves;
            if (!p.IsSpent && spare < cost)
            {
                p.IsSpent = true;
                if (spare > 0) { p.Health = Healing.ShadowLeaves; p.ShadowTook += spare; }
            }
            if (p.IsSpent)
            {
                // In the middle of a stroke, or thrown off her feet, she cannot yet. It is tried again until she can.
                if (PlayerStep.Begin(b, ActionId.TurnLight, b.Yaw)) { PlaySound(Sounds.TurnLight, b.X, b.Y + 1, b.Z); Toast(p, "The shadow has had all that you can spare, and lets go."); }
                return;
            }
            p.Health -= cost; p.ShadowTook += cost;
            // Settlements hold working wards. Nobody hunts from behind them.
            if (Map.IsSanctuary(b.X, b.Z)) return;
            foreach (Beast c in _beasts)
                if (!c.Asleep && !c.Hidden && c.DistanceTo(b.X, b.Z) - c.Species.Radius <= Healing.AuraRadius) Waste(c, p, Healing.ShadowHarm * Dt);
        }

        /// <summary>Harms a beast without a blow. It loses no footing by it, but it knows well enough where that comes from.</summary>
        private void Waste(Beast c, ServerPlayer by, double harm)
        {
            c.Health -= harm * Bearing(c);
            MusterOf(c).TookHand(by.Id);
            if (c.Health <= 0) { Slay(c); return; }
            Fight.Wounded(c, 0);
            // It does not stand outside a ring of salt and waste away.
            if (!c.HasMet || c.Kept > 3) Provoke(c, by.Id);
        }

        private string? BeginTurn(ServerPlayer p, AuraKind to)
        {
            Body b = p.Body;
            string? why = Healer.WhyNotTurn(b, to, p.Health, p.AuraReadyAt - Now);
            if (why != null) return why;
            PlayerStep.Begin(b, Healer.ActOf(to), b.Yaw);
            PlaySound(to == AuraKind.Shadow ? Sounds.TurnShadow : Sounds.TurnLight, b.X, b.Y + 1, b.Z);
            return null;
        }

        // --- Her strength ---

        /// <summary>
        /// Only the city gives it back, all of it, to whoever comes in through the wall from the road. Stepping out of the
        /// gate and in again does nothing, and neither does leaving the game and coming back.
        /// </summary>
        private void ComeHome(ServerPlayer p, Body b)
        {
            if (p.Calling.Mana == 0 || !p.IsUp || !p.IsHere) return;
            if (p.DistanceTo(0, 0) >= Gravehaven.WallRadius + Healing.ManaRoam) { p.HasRoamed = true; return; }
            if (!p.HasRoamed || !Map.IsInsideWalls(b.X, b.Z)) return;
            p.HasRoamed = false;
            if (p.Mana < p.Calling.Mana) Toast(p, "The wall is behind you, and your strength comes back.");
            p.Mana = p.Calling.Mana;
        }
    }
}

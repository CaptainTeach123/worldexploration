#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // What clients ask for. The message itself has been checked already. Range, ownership and state are checked here.
    public sealed partial class GameServer
    {
        private const int MostQueued = 30;
        private const double ArmsLength = 3.4;

        private void Handle(ServerPlayer p, ClientMessage message)
        {
            switch (message)
            {
                case InputMessage m: Queue(p, m.Commands); break;
                case PingMessage m: p.Connection?.Link.Send(new PongMessage(m.Clock)); break;
                case LanternMessage _: if (CanAct(p)) p.LanternLit = !p.LanternLit && p.Oil > 0; break;
                case EquipMessage m: if (CanAct(p) && Array.IndexOf(p.Weapons, m.Weapon) >= 0) p.Body.Weapon = m.Weapon; break;
                case InteractMessage m: if (CanAct(p)) Interact(p, m.Entity); break;
                case UseMessage m: if (CanAct(p)) Use(p, m.Item); break;
                case CampMessage _: if (CanAct(p)) MakeCamp(p); break;
                case BuyMessage m: Buy(p, m.Trader, m.Goods); break;
                case SellMessage m: Sell(p, m.Trader, m.Item); break;
                case HaggleMessage m: Haggle(p, m.Trader); break;
                case CookMessage m: if (CanAct(p)) StartCooking(p, m.Recipe); break;
                case GiveMessage m: if (CanAct(p)) Give(p, m.To, m.Item); break;
                case CastMessage _:
                case AuraMessage _:
                case HookMessage _: Ask(p, message); break;
                case WearMessage m:
                    if (IsAtRest(p)) Charms.Wear(p, m.Worn); else Toast(p, "Only at rest: inside walls, or by a lit fire with nothing near.");
                    break;
                case RiteMessage m: if (p.IsUp && p.Body.Action != ActionId.Drag) _charms.Call(p, m.Trophy); break;
                case DevMessage m: if (_devCommands) RunDevCommand(p, m.Command, m.A, m.B); break;
            }
        }

        private static void Queue(ServerPlayer p, IReadOnlyList<InputCommand> commands)
        {
            for (int i = 0; i < commands.Count; i++)
            {
                InputCommand c = commands[i];
                long last = p.Commands.Count > 0 ? p.LastQueued : 0;
                if (c.Sequence <= p.Acknowledged || c.Sequence <= last || p.Commands.Count >= MostQueued) continue;
                p.Commands.Enqueue(c);
                p.LastQueued = c.Sequence;
            }
        }

        /// <summary>On their feet and not in the middle of a stroke or a dodge.</summary>
        private static bool CanAct(ServerPlayer p) => p.IsUp && (p.Body.Action == ActionId.Move || p.Body.Action == ActionId.Block);

        private void Interact(ServerPlayer p, int id)
        {
            if (_peopleById.TryGetValue(id, out Townsperson? person))
            {
                if (!person.Indoors && (p.DistanceTo(person.X, person.Z) <= ArmsLength || AreInOneShop(p, person))) SpeakWith(p, person);
                return;
            }
            ServerPlayer? companion = FindPlayer(id);
            if (companion != null)
            {
                if (companion != p && !companion.IsUp && p.DistanceTo(companion.Body.X, companion.Body.Z) <= 2.6) { p.Reviving = id; p.ReviveTime = 0; }
                return;
            }
            Thing? t = _things.Find(id);
            if (t == null || p.DistanceTo(t.X, t.Z) > ArmsLength || (t.OnlyFor != null && t.OnlyFor != p.CallingId)) return;
            switch (t.Kind)
            {
                case EntityKind.Gather: if (t.Amount > 0) GatherFrom(p, t); break;
                case EntityKind.Clue: Read(t); break;
                case EntityKind.Fire: FeedFire(p, t); break;
                case EntityKind.Grave: Tell(new SayEvent(t.Id, "A grave", t.Grave!.Of.Inscription), t.X, t.Z); break;
                case EntityKind.Sign:
                    Omen omen = Omens.Of(t.Beast);
                    Tell(new SayEvent(t.Id, omen.Sign, omen.Readings[t.Id % omen.Readings.Count]), t.X, t.Z);
                    break;
            }
        }

        private void SpeakWith(ServerPlayer p, Townsperson n)
        {
            PersonInfo info = n.Info;
            string? greeting = Greetings.For(info.Id, p.CallingId);
            if (greeting != null && p.Greeted.Add(info.Id))
            {
                Tell(new SayEvent(n.Id, info.Name, greeting), n.X, n.Z);
                PlaySound($"say_{info.Voice}_hail_{p.CallingId.Name()}", n.X, n.Y + 1.6, n.Z, 1);
            }
            else if (_town.Topic(p, n) is TownLine topic)
            {
                p.TimesSpoken.TryGetValue(info.Id, out int before);
                p.TimesSpoken[info.Id] = before + 1;
                Tell(new SayEvent(n.Id, info.Name, topic.Text), n.X, n.Z);
                PlaySound($"say_{topic.Voice}", n.X, n.Y + 1.6, n.Z, 1);
            }
            else
            {
                bool night = Clock.Phase == DayPhase.Night && info.ByNight != null;
                IReadOnlyList<string> lines = night ? info.ByNight! : info.ByDay;
                p.TimesSpoken.TryGetValue(info.Id, out int times);
                p.TimesSpoken[info.Id] = times + 1;
                int line = times / _town.UsualEvery % lines.Count;
                Tell(new SayEvent(n.Id, info.Name, lines[line]), n.X, n.Z);
                PlaySound($"say_{info.Voice}_{(night ? 'n' : 'd')}{line}", n.X, n.Y + 1.6, n.Z, 1);
            }
            if (info.Shop != null) OpenShop(p, n.Id);
            Advance(TriggerKind.Talk, info.Id);
        }

        private void GatherFrom(ServerPlayer p, Thing t)
        {
            int got = Gain(p, t.Item, t.Amount + (p.CallingId == CallingId.Farmer ? 1 : 0));
            if (got == 0) { Toast(p, "You can carry no more of that."); return; }
            t.Amount = 0; t.GrowsBackAt = Now + _pace.GrowsBackAfter;
            Toast(p, $"{Items.Get(t.Item).Name} ×{got}");
            if (t.Item == ItemId.Wood) Offend(t.X, t.Z);
        }

        /// <summary>Reading is aloud, so companions close by learn it too.</summary>
        private void Read(Thing t)
        {
            Clue clue = Lore.GetClue(t.Clue!);
            Tell(new SayEvent(t.Id, clue.Title, clue.Text), t.X, t.Z);
            foreach (ServerPlayer o in _players)
            {
                if (o.DistanceTo(t.X, t.Z) >= 10) continue;
                foreach (Lesson lesson in clue.Lessons) if (o.Journal.Learn(lesson)) Tell(new LoreEvent(lesson, o.Id), o);
            }
            Advance(TriggerKind.Clue, clue.Id);
        }

        private void Give(ServerPlayer p, int to, ItemId item)
        {
            ServerPlayer? q = FindPlayer(to);
            int have = p.Pack[item];
            if (q == null || q == p || have < 1) return;
            if (!q.IsHere || p.DistanceTo(q.Body.X, q.Body.Z) > 4.5) { Toast(p, $"{q.Name} is too far away."); return; }
            int count = Math.Min(Prices.Handful(item), Math.Min(have, Room(q, item)));
            if (count < 1) { Toast(p, $"{q.Name} can carry no more of that."); return; }
            p.Pack.TryTake(item, count);
            Gain(q, item, count);
            string what = Items.Get(item).Name.ToLowerInvariant() + (count > 1 ? $" ×{count}" : "");
            Toast(q, $"{p.Name} hands you {what}.");
            Toast(p, $"You hand {q.Name} {what}.");
        }

        /// <summary>How many more of an item somebody can carry.</summary>
        private static int Room(ServerPlayer p, ItemId item) => Items.Capacity(item, p.Calling) - p.Pack[item];

        /// <summary>Adds as many as fit, and returns how many that was.</summary>
        private static int Gain(ServerPlayer p, ItemId item, int count)
        {
            int got = Math.Max(0, Math.Min(count, Room(p, item)));
            p.Pack[item] += got;
            return got;
        }

        // --- Using what is carried ---

        private void Use(ServerPlayer p, ItemId item)
        {
            if (p.Pack[item] == 0 || Now < p.NextUse) return;
            Body b = p.Body;
            switch (item)
            {
                case ItemId.Bandage:
                    if (WhyNot(p, item) is string wound) Toast(p, wound);
                    else { SpendOne(p, item); Mend(p, Survival.BandageHeals); HasHelped(p); }
                    break;
                case ItemId.Oil:
                    if (WhyNot(p, item) is string lamp) Toast(p, lamp);
                    else { SpendOne(p, item); p.Oil = Math.Min(Survival.LanternOilMax, p.Oil + Survival.OilInFlask); }
                    break;
                case ItemId.Silver:
                    SpendOne(p, item);
                    p.SilverUntil = Now + Survival.SilverLasts;
                    Toast(p, "The edge takes a pale sheen.");
                    break;
                case ItemId.Salt:
                    SpendOne(p, item);
                    Place(EntityKind.Ward, b.X, b.Z).Until = Now + _pace.WardLasts;
                    break;
                case ItemId.Tripwire:
                    SpendOne(p, item);
                    Thing wire = Place(EntityKind.Tripwire, b.X + StableMath.Sin(b.Yaw) * 1.4, b.Z + StableMath.Cos(b.Yaw) * 1.4);
                    wire.Yaw = b.Yaw; wire.Owner = p.Id; wire.Until = Now + _pace.TripwireLasts;
                    break;
                case ItemId.Bell: RingBell(p); break;
                case ItemId.Rowan: LayRowan(p); break;
                case ItemId.Wood: MakeCamp(p); break;
                case ItemId.Yarrow when p.CallingId == CallingId.Professor: ShareHerb(p); break;
                default: Eat(p, item); break;
            }
        }

        private string? WhyNot(ServerPlayer p, ItemId item) => Uses.WhyNot(item, p.Health, p.FullHealth, p.Oil, p.Food, p.Sated, _pace);

        private void SpendOne(ServerPlayer p, ItemId item)
        {
            p.NextUse = Now + 1.2;
            p.Pack.TryTake(item, 1);
        }

        /// <summary>A true voice. Two of the beasts have to answer to it.</summary>
        private void RingBell(ServerPlayer p)
        {
            Body b = p.Body;
            p.NextUse = Now + 6;
            PlaySound("bell", b.X, b.Y + 1, b.Z, 0.35);
            MakeNoise(b.X, b.Z, 55, p.Id);
            Offer(p, ItemId.Bell, OfferReach);
        }

        private void LayRowan(ServerPlayer p)
        {
            SpendOne(p, ItemId.Rowan);
            _charms.LayRowan(p);
            if (!Offer(p, ItemId.Rowan, OfferReach)) Toast(p, "You lay the sprig down. Nothing answers.");
        }
    }
}

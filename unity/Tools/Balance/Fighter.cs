using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using Craft = LongNight.Rules.Healing;

namespace LongNight.Balance
{
    /// <summary>
    /// A bot that fights as a person might. It knows only what its client is told, and that a reaction later. It reads
    /// the marks on the ground, decides once what to do about each, and is sometimes wrong.
    /// </summary>
    internal sealed class Fighter : IClientLink
    {
        private enum How { None, Miss, Panic, Leave, Dodge, Parry, Kneel }

        private sealed class Answer
        {
            public How How;
            public double X, Z;
            public bool Done;
            /// <summary>When they notice it, and how badly they time what they do, in seconds.</summary>
            public double SeenAt, Error;
        }

        private readonly GameServer _server;
        private readonly ClientConnection _connection;
        private readonly CallingId _calling;
        private readonly Temper _temper;
        private readonly Random _random;
        private readonly Dictionary<int, Answer> _answers = new Dictionary<int, Answer>();
        private readonly HashSet<string> _known = new HashSet<string>();
        private readonly Queue<SnapshotMessage> _late = new Queue<SnapshotMessage>();
        private SnapshotMessage? _now;
        private SnapshotMessage _seen = null!;
        private long _sequence;
        private Buttons _last;
        private double _nextItem, _nextBell, _side = 1;
        private int _bowedIn = -1;

        public Fighter(GameServer server, string name, CallingId calling, Temper temper, Random random)
        {
            _server = server; _calling = calling; _temper = temper; _random = random;
            _connection = server.Connect(this);
            _connection.Receive(new JoinMessage(Protocol.Version, name, null, calling));
        }

        public int Id { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasFled { get; private set; }
        public List<GameEvent> Events { get; } = new List<GameEvent>();
        public SelfState? Self => _now?.Self;

        public void Send(ServerMessage message)
        {
            switch (message)
            {
                case WelcomeMessage m: Id = m.Id; break;
                case SnapshotMessage m: _now = m; _late.Enqueue(m); break;
                case EventsMessage m: Events.AddRange(m.Events); break;
                case DeadMessage _: IsDead = true; break;
            }
        }

        public void Close() => _connection.Closed();
        public void Dev(string command, double a = 0, double b = 0) => Say(new DevMessage(command, a, b));
        private void Say(ClientMessage m) => _connection.Receive(m);

        /// <summary>What somebody has who prepared in the city with the coin of the first commission.</summary>
        public void Prepare(CreatureKind beast)
        {
            ServerPlayer p = _server.Players.Find(q => q.Id == Id)!;
            WeaponId weapon = _calling == CallingId.Soldier ? WeaponId.Sword : _calling == CallingId.Farmer ? WeaponId.Axe : _calling == CallingId.Veteran ? WeaponId.Rapier : WeaponId.Spear;
            if (Array.IndexOf(p.Weapons, weapon) < 0) p.Weapons = p.Weapons.Append(weapon).ToArray();
            p.Body.Weapon = weapon; p.Health = p.FullHealth; p.Food = 80;
            p.Pack[ItemId.Bandage] = _calling == CallingId.Merchant ? 6 : 4; p.Pack[ItemId.Bread] = 2; p.Pack[ItemId.Wood] = 6;
            // A merchant carries half as much again, a farmer has gathered on the way, and a cook has cooked.
            if (_calling == CallingId.Farmer) p.Pack[ItemId.Yarrow] = 5;
            if (_calling == CallingId.Cook) { p.Pack[ItemId.Broth] = 2; p.Pack[ItemId.Stew] = 1; }
            // A professor has picked herbs on the way. Her strength is what the city gave her.
            if (_calling == CallingId.Professor) { p.Pack[ItemId.Yarrow] = 4; p.Mana = p.Calling.Mana; }
            if (!_temper.Lore) return;
            (ItemId item, int count) = beast == CreatureKind.Hound ? (ItemId.Silver, 2) : beast == CreatureKind.Marrow ? (ItemId.Salt, 3) : beast == CreatureKind.Warden ? (ItemId.Rowan, 3) : (ItemId.Bell, 1);
            p.Pack[item] = count;
            if (beast == CreatureKind.Voice) p.Pack[ItemId.Salt] = 1;
        }

        /// <summary>One tick.</summary>
        public void Step()
        {
            if (_now == null || IsDead || _now.Self.Health <= 0) return;
            while (_late.Count > 1 && _late.ElementAt(1).TimeMs <= _now.TimeMs - _temper.Reaction * 1000) _late.Dequeue();
            _seen = _late.Peek();
            Body me = _now.Self.Body;
            // The place of what is seen is where the screen shows it now. What it does is noticed late.
            EntityState foe = _now.Entities.FirstOrDefault(IsBeast), noticed = _seen.Entities.FirstOrDefault(IsBeast);
            if (foe.Id == 0 || noticed.Id == 0) { Act(me.Yaw); return; }
            double dx = foe.X - me.X, dz = foe.Z - me.Z, d = Math.Max(0.01, Math.Sqrt(dx * dx + dz * dz)), yaw = Math.Atan2(dx, dz);
            if (AnswerBlows(me, yaw)) return;
            if (Flee(me, foe, d, yaw)) return;
            if (RaiseTheFallen(me, foe, noticed, d, yaw)) return;
            if (_calling == CallingId.Professor && Practise(me, foe, noticed, d, yaw)) return;
            if (_calling == CallingId.Veteran && Fence(me, foe, noticed, d, yaw)) return;
            UseSomething(noticed, d, me);
            Fight(me, noticed, foe, d, yaw);
        }

        private static bool IsBeast(EntityState e) => e.Manner != null;

        // --- Blows that are coming ---

        /// <summary>Does something about the most urgent mark. False when there is none.</summary>
        private bool AnswerBlows(Body me, double yaw)
        {
            TelegraphState worst = default;
            Answer? answer = null;
            double soonest = double.PositiveInfinity;
            foreach (TelegraphState t in _now!.Telegraphs)
            {
                if (!_answers.TryGetValue(t.Id, out Answer? before)) _answers[t.Id] = before = new Answer { How = How.None, SeenAt = t.BeginsAtMs / 1000.0 + _temper.Reaction * (0.85 + 0.4 * _random.NextDouble()), Error = Gauss() * _temper.Timing };
                if (_now.TimeMs < before.SeenAt * 1000) continue;
                double reaches = t.Move.Shape.Reaches(t.Mark, me.X, me.Z, 0.45), left = (t.LandsAtMs - _now.TimeMs) / 1000.0 + reaches;
                if (double.IsInfinity(reaches) || left < -0.35) continue;
                Answer a = before;
                if (a.How == How.None || (a.How == How.Leave && !a.Done && !t.IsSet))
                {
                    _answers[t.Id] = a = Decide(t, me, left, before.How == How.None);
                    a.SeenAt = before.SeenAt; a.Error = before.Error;
                }
                if (left < soonest) { soonest = left; worst = t; answer = a; }
            }
            if (answer == null) return false;
            soonest += answer.Error;
            bool isBusy = me.Action != ActionId.Move && me.Action != ActionId.Block;
            switch (answer.How)
            {
                case How.Kneel:
                    if (_now.Self.LanternLit) Say(new LanternMessage());
                    Act(yaw, 0, 0, Buttons.Crouch);
                    return true;
                case How.Leave:
                    bool late = soonest < 0.2 && !answer.Done && worst.Move!.CanDodge;
                    answer.Done |= late;
                    Act(yaw, answer.X, answer.Z, late ? Buttons.Dodge : Buttons.Sprint);
                    return true;
                case How.Dodge:
                    if (soonest < (worst.Move!.Shape.Runs ? 0.1 : 0.16) && (!isBusy || !answer.Done) && (_last & Buttons.Dodge) == 0) { answer.Done = true; Act(yaw, answer.X, answer.Z, Buttons.Dodge); return true; }
                    if (soonest > 0.55) return false;
                    Act(yaw);
                    return true;
                case How.Panic:
                    // Leaps at once, and stands there when the blow comes.
                    if (answer.Done || isBusy) return false;
                    answer.Done = true;
                    Act(yaw, -Math.Sin(yaw), -Math.Cos(yaw), Buttons.Dodge);
                    return true;
                case How.Parry: Act(yaw, 0, 0, soonest < 0.14 ? Buttons.Block : Buttons.None); return true;
                default: return false;
            }
        }

        /// <summary>Decides once, on seeing a mark, what to do about it.</summary>
        private Answer Decide(in TelegraphState t, Body me, double left, bool isNew)
        {
            Move m = t.Move;
            if (isNew)
            {
                bool slips = _random.NextDouble() < (_known.Add(m.Id) ? _temper.FirstSlip : _temper.Slip);
                if (slips) return new Answer { How = _random.NextDouble() < 0.5 ? How.Miss : How.Panic };
            }
            if (m.SparesKneeling && _temper.Lore) return new Answer { How = How.Kneel };
            double reach = Moving.Sprint * Math.Max(0, left - 0.15);
            bool isClear = NearestClear(t, me, reach, out double x, out double z, out double far);
            if (isClear && (far < reach * 0.75 || !m.CanDodge)) return new Answer { How = How.Leave, X = x, Z = z };
            if ((_calling == CallingId.Soldier || (_calling == CallingId.Veteran && me.Weapon == WeaponId.Rapier)) && m.CanParry && m.Lunge == 0 && isNew && _random.NextDouble() < 0.5) return new Answer { How = How.Parry };
            int beast = t.By;
            EntityState by = _now!.Entities.FirstOrDefault(e => e.Id == beast);
            if (m.Shape.Runs) { double to = Math.Atan2(t.Mark.X - me.X, t.Mark.Z - me.Z); return new Answer { How = How.Dodge, X = Math.Sin(to), Z = Math.Cos(to) }; }
            double away = Math.Atan2(me.X - by.X, me.Z - by.Z) + (_random.NextDouble() < 0.5 ? 1.2 : -1.2);
            return new Answer { How = How.Dodge, X = isClear ? x : Math.Sin(away), Z = isClear ? z : Math.Cos(away) };
        }

        /// <summary>The nearest ground that stays clear, and the way to it.</summary>
        private bool NearestClear(in TelegraphState t, Body me, double reach, out double x, out double z, out double far)
        {
            for (far = 0.6; far <= Math.Min(14, reach); far += 0.7)
            {
                for (int i = 0; i < 16; i++)
                {
                    double a = i / 16.0 * Math.PI * 2;
                    x = Math.Sin(a); z = Math.Cos(a);
                    double px = me.X + x * far, pz = me.Z + z * far;
                    if (!t.Move.Shape.Threatens(t.Mark, px, pz, 0.35) && !_server.Physics.IsBlocked(px, pz, 0.35)) return true;
                }
            }
            x = z = 0;
            return false;
        }

        private double Gauss() => Math.Sqrt(-2 * Math.Log(1 - _random.NextDouble())) * Math.Cos(Math.PI * 2 * _random.NextDouble());

        // --- Between blows ---

        private void Fight(Body me, in EntityState noticed, in EntityState foe, double d, double yaw)
        {
            Weapon weapon = Weapons.Get(me.Weapon);
            double reach = weapon.Light.Reach + Species.Of(KindOf(foe)).Radius - 0.25, breath = me.Stamina - _temper.Reserve;
            bool isHelpless = noticed.Animation == "reel" || noticed.Animation == "bow";
            bool isMove = Moves.TryGet(noticed.Animation, out Move move);
            double after = isMove ? noticed.AnimationTime + _temper.Reaction - move.Windup - move.Active : 0;
            // A blow leaves an opening, and so does a beast that is busy with somebody else.
            bool isOpen = isHelpless || (isMove && after > -0.05 && after < move.Recover - 0.3) || (foe.Target != Id && foe.Target != 0 && noticed.Animation != "turn");
            if (_now!.Telegraphs.Count > 0 && !isOpen && _random.NextDouble() > _temper.Greed) { Circle(me, foe, yaw); return; }
            if (isOpen && breath > 0)
            {
                if (d > reach) { Act(yaw, Math.Sin(yaw), Math.Cos(yaw), d > 5 && breath > 20 ? Buttons.Sprint : Buttons.None); return; }
                bool heavy = isHelpless && breath > weapon.Heavy.Stamina && noticed.AnimationTime + _temper.Reaction < 1.2;
                Act(yaw, 0, 0, _last != Buttons.None ? Buttons.None : heavy ? Buttons.Heavy : Buttons.Light);
                return;
            }
            // Now and then somebody strikes first.
            if (noticed.Animation != "turn" && d < reach && breath > weapon.Light.Stamina && _random.NextDouble() < 0.02) { Act(yaw, 0, 0, _last != Buttons.None ? Buttons.None : Buttons.Light); return; }
            Circle(me, foe, yaw);
        }

        /// <summary>Waits just outside its reach, and further away when hurt.</summary>
        private void Circle(Body me, in EntityState foe, double yaw)
        {
            if (_random.NextDouble() < 0.01) _side = -_side;
            double want = _now!.Self.Health < 40 ? 8 : 4.6, a = yaw + Math.PI + _side * 0.35;
            double x = foe.X + Math.Sin(a) * want - me.X, z = foe.Z + Math.Cos(a) * want - me.Z, l = Math.Sqrt(x * x + z * z);
            if (l < 0.8) { Act(yaw); return; }
            Act(yaw, x / l, z / l, _now.Self.Health < 40 && me.Stamina > 60 ? Buttons.Sprint : Buttons.None);
        }

        private bool RaiseTheFallen(Body me, in EntityState foe, in EntityState noticed, double d, double yaw)
        {
            bool isSafe = d > 6 || (foe.Target != Id && foe.Target != 0) || noticed.Animation == "reel" || noticed.Animation == "turn" || noticed.Animation == "bow";
            foreach (PartyMember p in _now!.Party)
            {
                if (!p.Down || p.Id == Id || !isSafe) continue;
                EntityState e = _now.Entities.FirstOrDefault(q => q.Id == p.Id);
                double x = e.X - me.X, z = e.Z - me.Z, l = Math.Sqrt(x * x + z * z);
                if (e.Id == 0 || l > 40) continue;
                if (l > 2) Act(yaw, x / l, z / l, Buttons.Sprint);
                else { if (_server.Players.Find(q => q.Id == Id)!.Reviving == 0) Say(new InteractMessage(e.Id)); Act(yaw); }
                return true;
            }
            return false;
        }

        /// <summary>
        /// The craft of the Professor: heals whoever needs it most, and becomes her own shadow to finish what is nearly dead, while everybody is well.
        /// True when it took this tick.
        /// </summary>
        private bool Practise(Body me, in EntityState foe, in EntityState noticed, double d, double yaw)
        {
            SelfState self = _now!.Self;
            if (me.Action == ActionId.Cast || me.Action == ActionId.TurnShadow || me.Action == ActionId.TurnLight) { Act(yaw); return true; }
            bool isHelpless = noticed.Animation == "reel" || noticed.Animation == "turn" || noticed.Animation == "bow", isBusy = foe.Target != Id && foe.Target != 0;
            if (_now.Telegraphs.Count > 0 || me.Action != ActionId.Move || !(isHelpless || isBusy || d > 4)) return false;

            double mine = self.Health / self.MaxHealth, worst = mine;
            int patient = Id, underHand = 0;
            foreach (PartyMember p in _now.Party)
            {
                if (p.Id == Id || p.Down) continue;
                double away = GameMath.Distance(p.X, p.Z, me.X, me.Z);
                if (away < 4.5 && p.Health < 0.7) underHand++;
                if (away < 11 && p.Health < worst - 0.1) { worst = p.Health; patient = p.Id; }
            }
            bool canHeal = self.Mana >= Craft.SpellCost || self.Pack[ItemId.Yarrow] > 0;
            if (self.Aura == AuraKind.Shadow)
            {
                bool isEnough = mine < 0.25 || (worst < 0.4 && canHeal) || d > 14;
                if (!isEnough || self.AuraWait > 0) return false;
                Say(new AuraMessage(AuraKind.Mending)); Act(yaw);
                return true;
            }
            if (worst < 0.55 && self.Mana >= Craft.SpellCost && self.SpellWait == 0) { Say(new CastMessage(patient)); Act(yaw); return true; }
            double now = _now.TimeMs / 1000.0;
            if (now > _nextItem && self.Pack[ItemId.Yarrow] > 0 && underHand > 0) { _nextItem = now + 8; Say(new UseMessage(ItemId.Yarrow)); return false; }
            if (isHelpless || foe.Health > 0.12 || mine < 0.5 || worst < 0.5 || self.AuraWait > 0 || d > 8) return false;
            Say(new AuraMessage(AuraKind.Shadow)); Act(yaw);
            return true;
        }

        /// <summary>
        /// The craft of the Veteran: answers a parry at once, and lets the hook fetch him to a beast that has just struck or lies
        /// open, when it is too far away to be reached in time on foot. True when it took this tick.
        /// </summary>
        private bool Fence(Body me, in EntityState foe, in EntityState noticed, double d, double yaw)
        {
            SelfState self = _now!.Self;
            if (me.Action == ActionId.Hook || me.Action == ActionId.Haul) { Act(yaw); return true; }
            // He knows that he has parried, because he felt it. That is no slower than any other thing that he does with his hands.
            if (me.Riposte > 0 && me.Riposte < Fencing.RiposteTime - _temper.Reaction * 0.5 && d < 3.4 + Species.Of(KindOf(foe)).Radius) { Act(yaw, 0, 0, _last == Buttons.None ? Buttons.Light : Buttons.None); return true; }
            bool isHelpless = noticed.Animation == "reel" || noticed.Animation == "bow", isMove = Moves.TryGet(noticed.Animation, out Move move);
            double after = isMove ? noticed.AnimationTime + _temper.Reaction - move.Windup - move.Active : 0;
            bool isOpen = isHelpless || (isMove && after > -0.05 && after < move.Recover * 0.4);
            if (!isOpen || _now.Telegraphs.Count > 0 || self.SpellWait > 0 || me.Action != ActionId.Move || d < 4.5 || d > Hooking.Reach - 1.5 || me.Stamina < Hooking.Breath + _temper.Reserve || self.Health < 45) return false;
            Say(new HookMessage(yaw)); Act(yaw);
            return true;
        }

        private void UseSomething(in EntityState noticed, double d, Body me)
        {
            double now = _now!.TimeMs / 1000.0;
            if (now < _nextItem || me.Action != ActionId.Move) return;
            ItemId? item = Healing(noticed, d) ?? Remedy(noticed, d, now);
            if (item == null) return;
            Say(new UseMessage(item.Value));
            _nextItem = now + 1.3;
        }

        private ItemId? Healing(in EntityState noticed, double d)
        {
            if (_now!.Self.Health + _now.Self.Mending >= _temper.DressesBelow || d < 3.5 || _now.Telegraphs.Count > 0) return null;
            foreach (ItemId i in new[] { ItemId.Broth, ItemId.Stew, ItemId.Bandage, ItemId.Yarrow, ItemId.Bread }) if (_now.Self.Pack[i] > 0) return i;
            return null;
        }

        /// <summary>What the journal says against this beast.</summary>
        private ItemId? Remedy(in EntityState noticed, double d, double now)
        {
            if (!_temper.Lore || noticed.Animation == "turn") return null;
            int manner = noticed.Manner!.Value;
            Inventory pack = _now!.Self.Pack;
            switch (KindOf(noticed))
            {
                case CreatureKind.Hound: return pack[ItemId.Silver] > 0 && _server.Players.Find(q => q.Id == Id)!.SilverUntil < now ? ItemId.Silver : (ItemId?)null;
                case CreatureKind.Marrow: return pack[ItemId.Salt] > 0 && d < 4 && !noticed.Bare ? ItemId.Salt : (ItemId?)null;
                case CreatureKind.Voice:
                    if (now < _nextBell || d > 12) return null;
                    _nextBell = now + 20.5;
                    return ItemId.Bell;
                case CreatureKind.Saint when _bowedIn < manner && d < 7: _bowedIn = manner; return ItemId.Bell;
                case CreatureKind.Warden when _bowedIn < manner && d < 7 && pack[ItemId.Rowan] > 0: _bowedIn = manner; return ItemId.Rowan;
                default: return null;
            }
        }

        // --- Getting away ---

        /// <summary>Each beast lets go of something else.</summary>
        private bool Flee(Body me, in EntityState foe, double d, double yaw)
        {
            if (!HasFled && (_now!.Self.Health >= _temper.FleeBelow || _now.Self.Pack[ItemId.Bandage] > _temper.KeepsBandages)) return false;
            if (!HasFled) { HasFled = true; _nextItem = 0; }
            double now = _now!.TimeMs / 1000.0;
            CreatureKind kind = KindOf(foe);
            if (kind == CreatureKind.Hound || kind == CreatureKind.Voice)
            {
                EntityState shelter = _now.Entities.FirstOrDefault(e => (e.Kind == EntityKind.Fire && e.Light > 0) || e.Kind == EntityKind.Ward);
                if (shelter.Id != 0)
                {
                    double x = shelter.X - me.X, z = shelter.Z - me.Z, l = Math.Sqrt(x * x + z * z);
                    if (l > 1.6) Act(yaw, x / l, z / l, Buttons.Sprint); else Act(yaw, 0, 0, Buttons.Block);
                    return true;
                }
                if (now > _nextItem && me.Action == ActionId.Move) { _nextItem = now + 1.3; if (kind == CreatureKind.Hound) Say(new CampMessage()); else Say(new UseMessage(ItemId.Salt)); }
            }
            else if (kind == CreatureKind.Warden && now > _nextItem && me.Action == ActionId.Move && d < 20) { _nextItem = now + 30; Say(new UseMessage(ItemId.Rowan)); }
            if (_now.Self.LanternLit) Say(new LanternMessage());
            // Along the road, away from it.
            double away = yaw + Math.PI, best = away;
            for (int i = 0; i < 9; i++)
            {
                double a = away + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 0.35;
                if (_server.Physics.IsBlocked(me.X + Math.Sin(a) * 2.5, me.Z + Math.Cos(a) * 2.5, 0.5)) continue;
                best = a;
                break;
            }
            Act(best, Math.Sin(best), Math.Cos(best), me.Stamina > 12 || (_last & Buttons.Sprint) != 0 && me.Stamina > 2 ? Buttons.Sprint : Buttons.None);
            return true;
        }

        private static CreatureKind KindOf(in EntityState e) => Enum.Parse<CreatureKind>(e.Kind.ToString());

        private void Act(double yaw, double x = 0, double z = 0, Buttons buttons = Buttons.None)
        {
            _last = buttons;
            double l = Math.Sqrt(x * x + z * z);
            if (l > 1) { x /= l; z /= l; }
            Say(new InputMessage(new InputCommand(++_sequence, Math.Clamp(x, -1, 1), Math.Clamp(z, -1, 1), yaw, buttons)));
        }
    }
}

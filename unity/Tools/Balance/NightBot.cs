using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;

namespace LongNight.Balance
{
    /// <summary>How somebody spends a night.</summary>
    internal enum Stay { Stands, Walks, Camps }

    /// <summary>
    /// A bot among packs of demons. Like <see cref="Fighter"/> it knows only what its client is told, and that a reaction
    /// later. It keeps near its friends as far as it cares to, turns to whatever comes, answers the marks on the ground,
    /// strikes where something is within reach, shoves its way out when they shut a ring, and raises the fallen.
    /// </summary>
    internal sealed class NightBot : IClientLink
    {
        private sealed class Answer { public double SeenAt, Error; public int How; public double X, Z; public bool Done; }

        private readonly GameServer _server;
        private readonly ClientConnection _connection;
        private readonly Temper _temper;
        private readonly Random _random;
        private readonly Queue<SnapshotMessage> _late = new Queue<SnapshotMessage>();
        private readonly Dictionary<int, Answer> _answers = new Dictionary<int, Answer>();
        private SnapshotMessage? _now;
        private SnapshotMessage _seen = null!;
        private long _sequence;
        private Buttons _last;
        private double _nextItem, _along, _nextLeap;

        public NightBot(GameServer server, string name, CallingId calling, Temper temper, Random random)
        {
            _server = server; Calling = calling; _temper = temper; _random = random;
            _connection = server.Connect(this);
            _connection.Receive(new JoinMessage(Protocol.Version, name, null, calling));
        }

        public CallingId Calling { get; }
        public int Id { get; private set; }
        public bool IsDead { get; private set; }
        public List<GameEvent> Events { get; } = new List<GameEvent>();
        public SelfState? Self => _now?.Self;
        public SnapshotMessage? Snapshot => _now;
        public Stay Stay { get; set; }
        /// <summary>The metres to their friends that they want. A straggler stays behind the others by <see cref="Lags"/> metres and is content with it.</summary>
        public double Keeps { get; set; } = 3;
        public double Lags { get; set; }
        public double StartsAt { get; set; }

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

        /// <summary>Walks in a circle and strikes at nobody.</summary>
        public void Turn(double yaw) => Act(yaw, Math.Sin(yaw), Math.Cos(yaw), Buttons.None);

        public void Prepare()
        {
            ServerPlayer p = _server.Players.Find(q => q.Id == Id)!;
            p.Health = p.FullHealth; p.Food = 90; p.Pack[ItemId.Bandage] = 4; p.Pack[ItemId.Wood] = 9; p.Pack[ItemId.Oil] = 2; p.PacksMet = Math.Max(p.PacksMet, 3);
            if (!p.LanternLit) Say(new LanternMessage());
        }

        public int Bandages => _now?.Self.Pack[ItemId.Bandage] ?? 0;

        public void Step()
        {
            if (_now == null || IsDead || _now.Self.Health <= 0) return;
            while (_late.Count > 1 && _late.ElementAt(1).TimeMs <= _now.TimeMs - _temper.Reaction * 1000) _late.Dequeue();
            _seen = _late.Peek();
            Body me = _now.Self.Body;
            double now = _now.TimeMs / 1000.0, best = double.PositiveInfinity, near = 0;
            EntityState foe = default;
            foreach (EntityState e in _now.Entities)
            {
                if (FiendNature.KindOf(e.Kind) == null || e.Animation == "burn" || e.Animation == "out") continue;
                double d = GameMath.Distance(e.X, e.Z, me.X, me.Z), off = Math.Abs(GameMath.WrapAngle(Math.Atan2(e.X - me.X, e.Z - me.Z) - me.Yaw));
                if (d < 2.2) near++;
                double score = d + off * 0.4 - (1 - (e.Health ?? 1)) * 1.2 - (Moves.TryGet(e.Animation, out _) ? 0.6 : 0);
                if (d < 16 && score < best) { best = score; foe = e; }
            }
            if (Calling == CallingId.Professor && Darken(me, now)) return;
            if (Calling == CallingId.Veteran && Answers(me)) return;
            Heal(me, foe.Id == 0 ? 99 : GameMath.Distance(foe.X, foe.Z, me.X, me.Z), now);
            if (AnswerBlows(me)) return;
            if (Raise(me, foe)) return;
            if (Calling == CallingId.Veteran && Fetch(me, near)) return;
            (double X, double Z)? friend = Friend(me, out double apart);
            if (foe.Id == 0) { GoOn(me, friend, apart); return; }

            double dx = foe.X - me.X, dz = foe.Z - me.Z, dist = Math.Sqrt(dx * dx + dz * dz), yaw = Math.Atan2(dx, dz);
            Weapon weapon = Weapons.Get(me.Weapon);
            double reach = weapon.Light.Reach + 0.25, breath = me.Stamina - _temper.Reserve;
            if (dist < reach && breath > 0)
            {
                bool heavy = near >= 3 && breath > weapon.Heavy.Stamina * 1.3 && _random.NextDouble() < 0.3;
                Act(yaw, 0, 0, _last == Buttons.None ? heavy ? Buttons.Heavy : Buttons.Light : Buttons.None);
                return;
            }
            // Shut in and out of breath, or far from the others: out of the ring, towards them.
            if (friend != null && apart > Math.Max(Keeps, Lags) + 1.5 || (near >= 4 && breath < 0))
            {
                double fx = friend?.X - me.X ?? -dx, fz = friend?.Z - me.Z ?? -dz, l = Math.Max(0.1, Math.Sqrt(fx * fx + fz * fz));
                bool leaps = near >= 3 && now > _nextLeap && me.Stamina > 25;
                if (leaps) _nextLeap = now + 1.6;
                Act(yaw, fx / l, fz / l, leaps ? Buttons.Dodge : me.Stamina > 45 ? Buttons.Sprint : Buttons.None);
                return;
            }
            if (dist < 4 && breath > 10 && (friend == null || apart < Keeps + 1) && foe.Animation != "stare") { Act(yaw, Math.Sin(yaw), Math.Cos(yaw)); return; }
            if (Stay == Stay.Walks && dist > 6) { GoOn(me, friend, apart, yaw); return; }
            Act(yaw);
        }

        /// <summary>Becomes the shadow while two or more are close and there is health to pay with, and lets go of it in time.</summary>
        private bool Darken(Body me, double now)
        {
            if (!UsesShadow || OnlyWeapons) return false;
            if (me.Action == ActionId.TurnShadow || me.Action == ActionId.TurnLight) { Act(me.Yaw); return true; }
            SelfState s = _now!.Self; bool isDark = s.Aura == AuraKind.Shadow; if (isDark) Dark += Simulation.Step;
            if (now < _nextTurn || s.AuraWait > 0) return false;
            int close = 0; foreach (EntityState e in _now.Entities) if (FiendNature.KindOf(e.Kind) != null && e.Animation != "burn" && !e.Animation.StartsWith("dead") && GameMath.Distance(e.X, e.Z, me.X, me.Z) < 6) close++;
            if (isDark ? close > 0 && s.Health > 26 : close < 2 || s.Health < 45) return false;
            _nextTurn = now + 1; Say(new AuraMessage(isDark ? AuraKind.Mending : AuraKind.Shadow)); Act(me.Yaw); return true;
        }
        private double _nextTurn;
        public static bool UsesShadow = true;
        /// <summary>This one never becomes her shadow, to see what she does with a weapon alone.</summary>
        public bool OnlyWeapons;
        public double Dark { get; private set; }

        private bool AnswerBlows(Body me)
        {
            Answer? answer = null;
            TelegraphState worst = default;
            double soonest = double.PositiveInfinity;
            foreach (TelegraphState t in _now!.Telegraphs)
            {
                if (!_answers.TryGetValue(t.Id, out Answer? a))
                {
                    _answers[t.Id] = a = new Answer { SeenAt = t.BeginsAtMs / 1000.0 + _temper.Reaction * (0.85 + 0.4 * _random.NextDouble()), Error = Gauss() * _temper.Timing, How = _random.NextDouble() < _temper.Slip ? 0 : 1 + _random.Next(100) };
                    double side = _random.NextDouble() < 0.5 ? 1.3 : -1.3, way = Math.Atan2(me.X - t.Mark.X, me.Z - t.Mark.Z) + side;
                    a.X = Math.Sin(way); a.Z = Math.Cos(way);
                }
                if (a.How == 0 || _now.TimeMs < a.SeenAt * 1000 || !t.Move.Shape.Threatens(t.Mark, me.X, me.Z, 0.1)) continue;
                double left = (t.LandsAtMs - _now.TimeMs) / 1000.0;
                if (left < -0.2 || left > soonest) continue;
                soonest = left; worst = t; answer = a;
            }
            if (answer == null || soonest > 0.5) return false;
            double yaw = Math.Atan2(worst.Mark.X - me.X, worst.Mark.Z - me.Z), when = soonest + answer.Error;
            bool guards = worst.Move!.CanBlock && me.Stamina > 14 && (Calling == CallingId.Soldier ? answer.How < 80 : answer.How < (me.Weapon == WeaponId.Rapier ? 70 : 35));
            if (guards) { Act(yaw, 0, 0, when < (Calling == CallingId.Soldier || me.Weapon == WeaponId.Rapier ? 0.18 : 0.3) ? Buttons.Block : Buttons.None); return true; }
            if (when < 0.16 && !answer.Done && me.Stamina > 10 && (_last & Buttons.Dodge) == 0) { answer.Done = true; Act(yaw, answer.X, answer.Z, Buttons.Dodge); return true; }
            // It is a small blow, and there is time for one of their own before it.
            if (soonest > 0.35) return false;
            Act(yaw, answer.X, answer.Z);
            return true;
        }

        /// <summary>The thrust with which a Veteran answers a parry. True when it took this tick.</summary>
        private bool Answers(Body me)
        {
            if (me.Action == ActionId.Hook) { Act(me.Yaw); return true; }
            if (me.Riposte <= 0 || me.Riposte >= Fencing.RiposteTime - _temper.Reaction * 0.5) return false;
            EntityState at = _now!.Entities.Where(e => FiendNature.KindOf(e.Kind) != null && e.Animation != "out" && e.Animation != "burn").OrderBy(e => GameMath.Distance(e.X, e.Z, me.X, me.Z)).FirstOrDefault();
            if (at.Id == 0 || GameMath.Distance(at.X, at.Z, me.X, me.Z) > 3.4) return false;
            Act(Math.Atan2(at.X - me.X, at.Z - me.Z), 0, 0, _last == Buttons.None ? Buttons.Light : Buttons.None);
            return true;
        }

        /// <summary>
        /// His hook. He fetches somebody out of a pack that has come at him already, while nobody is at his throat, and does not
        /// wake one that only stalks. True when it took this tick.
        /// </summary>
        private bool Fetch(Body me, double near)
        {
            if (_now!.Self.SpellWait > 0 || near >= 2 || me.Stamina < Hooking.Breath + _temper.Reserve || !PlayerStep.CanAct(me)) return false;
            bool isUpon = false; EntityState best = default; double least = double.PositiveInfinity;
            foreach (EntityState e in _seen.Entities)
            {
                if (FiendNature.KindOf(e.Kind) is not FiendKind || e.Animation == "out" || e.Animation == "burn" || e.Animation == "thrown") continue;
                double d = GameMath.Distance(e.X, e.Z, me.X, me.Z); bool strikes = Moves.TryGet(e.Animation, out _);
                isUpon |= d < 7 && (strikes || e.Animation == "press");
                if (d < 3.2 || d > Hooking.Reach - 1) continue;
                double score = d - (strikes ? 4 : 0) - (FiendNature.KindOf(e.Kind) == FiendKind.Murmur ? 1 : 0);
                if (score < least) { least = score; best = e; }
            }
            if (!isUpon || best.Id == 0 || !_server.Physics.HasClearLine(me.X, me.Z, best.X, best.Z)) return false;
            double yaw = Math.Atan2(best.X - me.X, best.Z - me.Z);
            Say(new HookMessage(yaw)); Act(yaw);
            return true;
        }

        private double Gauss() => Math.Sqrt(-2 * Math.Log(1 - _random.NextDouble())) * Math.Cos(Math.PI * 2 * _random.NextDouble());

        private bool Raise(Body me, in EntityState foe)
        {
            foreach (EntityState e in _now!.Entities)
            {
                if (e.Kind != EntityKind.Player || e.Health > 0) continue;
                double x = e.X - me.X, z = e.Z - me.Z, l = Math.Sqrt(x * x + z * z);
                if (l > 30) continue;
                double danger = foe.Id == 0 ? 99 : GameMath.Distance(foe.X, foe.Z, me.X, me.Z);
                int others = _now.Party.Count(p => !p.Down);
                if (danger < 2.6 && others < 3) return false;
                if (l > 2) Act(Math.Atan2(x, z), x / l, z / l, me.Stamina > 30 ? Buttons.Sprint : Buttons.None);
                else { if (_server.Players.Find(q => q.Id == Id)!.Reviving == 0) Say(new InteractMessage(e.Id)); Act(me.Yaw); }
                return true;
            }
            return false;
        }

        private void Heal(Body me, double danger, double now)
        {
            SelfState s = _now!.Self;
            if (now < _nextItem || me.Action != ActionId.Move) return;
            if (Calling == CallingId.Professor && s.Mana >= Healing.SpellCost && s.SpellWait == 0)
            {
                PartyMember worst = default; double least = 0.6;
                foreach (PartyMember p in _now.Party) if (!p.Down && p.Health < least && GameMath.Distance(p.X, p.Z, me.X, me.Z) < 11) { least = p.Health; worst = p; }
                if (worst.Id != 0) { _nextItem = now + 1.5; Say(new CastMessage(worst.Id)); return; }
            }
            if (s.Health + s.Mending < s.MaxHealth * _temper.DressesBelow / 100 && danger > 2.5 && s.Pack[ItemId.Bandage] > 0) { _nextItem = now + 1.5; Say(new UseMessage(ItemId.Bandage)); }
            else if (s.Oil < 20 && s.Pack[ItemId.Oil] > 0) { _nextItem = now + 1.5; Say(new UseMessage(ItemId.Oil)); }
            else if (!s.LanternLit && s.Oil > 0 && Stay != Stay.Camps) { _nextItem = now + 1.5; Say(new LanternMessage()); }
        }

        /// <summary>The nearest companion on their feet, or for somebody who lags the first of them.</summary>
        private (double X, double Z)? Friend(Body me, out double apart)
        {
            apart = double.PositiveInfinity;
            (double, double)? best = null;
            foreach (EntityState e in _now!.Entities)
            {
                if (e.Kind != EntityKind.Player || !(e.Health > 0)) continue;
                double d = GameMath.Distance(e.X, e.Z, me.X, me.Z);
                if (d < apart) { apart = d; best = (e.X, e.Z); }
            }
            return best;
        }

        private void GoOn(Body me, (double X, double Z)? friend, double apart, double? look = null)
        {
            if (Stay == Stay.Camps)
            {
                EntityState fire = _now!.Entities.FirstOrDefault(e => e.Kind == EntityKind.Fire && GameMath.Distance(e.X, e.Z, me.X, me.Z) < 12);
                double now = _now.TimeMs / 1000.0;
                if (fire.Id == 0 || fire.Light <= 0) { if (now > _nextItem && _server.Players[0].Id == Id) { _nextItem = now + 2; Say(new CampMessage()); } }
                else if (fire.Light < 0.5 && now > _nextItem && _now.Self.Pack[ItemId.Wood] > 0) { _nextItem = now + 1; Say(new InteractMessage(fire.Id)); }
                else if (GameMath.Distance(fire.X, fire.Z, me.X, me.Z) > 2.4) { double a = Math.Atan2(fire.X - me.X, fire.Z - me.Z); Act(a, Math.Sin(a), Math.Cos(a)); return; }
                Act(look ?? me.Yaw, 0, 0, look == null ? Buttons.Crouch : Buttons.None);
                return;
            }
            if (Lags > 0 && friend != null)
            {
                double dx = friend.Value.X - me.X, dz = friend.Value.Z - me.Z;
                if (apart < Lags) { Act(look ?? Math.Atan2(dx, dz)); return; }
                Act(look ?? Math.Atan2(dx, dz), dx / apart, dz / apart);
                return;
            }
            if (Stay == Stay.Stands) { if (friend != null && apart > Keeps) { double a = Math.Atan2(friend.Value.X - me.X, friend.Value.Z - me.Z); Act(look ?? a, Math.Sin(a), Math.Cos(a)); } else Act(look ?? me.Yaw + 0.02); return; }
            Road road = _server.Map.Terrain.Road;
            if (road.TryNearest(me.X, me.Z, out RoadHit hit)) _along = hit.Along;
            RoadPoint to = road.At(_along + 7);
            double yaw = Math.Atan2(to.X - me.X + (Id % 3 - 1) * 1.2, to.Z - me.Z);
            Act(look ?? yaw, Math.Sin(yaw), Math.Cos(yaw));
        }

        private void Act(double yaw, double x = 0, double z = 0, Buttons buttons = Buttons.None)
        {
            _last = buttons;
            double l = Math.Sqrt(x * x + z * z);
            if (l > 1) { x /= l; z /= l; }
            Say(new InputMessage(new InputCommand(++_sequence, Math.Clamp(x, -1, 1), Math.Clamp(z, -1, 1), Math.IEEERemainder(yaw, Math.PI * 2), buttons)));
        }
    }
}

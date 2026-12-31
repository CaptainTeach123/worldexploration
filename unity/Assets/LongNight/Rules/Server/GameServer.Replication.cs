#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // What each client is told.
    public sealed partial class GameServer
    {
        /// <summary>Things on the ground are only sent when close enough to notice.</summary>
        private const double NoticeRadius = 45;
        private const double EventRadius = 420;
        private readonly double _townsfolkRadius;

        private readonly List<QueuedEvent> _events = new List<QueuedEvent>();
        private readonly List<EntityState> _shown = new List<EntityState>(), _nearby = new List<EntityState>();
        /// <summary>What only one calling can see, by calling.</summary>
        private readonly List<EntityState>[] _shownOnlyTo = ListsForCallings();
        private static List<EntityState>[] ListsForCallings()
        {
            var lists = new List<EntityState>[Names.Callings.All.Count];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<EntityState>();
            return lists;
        }
        private readonly List<GameEvent> _heard = new List<GameEvent>();
        private readonly List<TelegraphState> _close = new List<TelegraphState>();

        /// <summary>An event waiting for the end of the tick, and who should hear of it.</summary>
        private readonly struct QueuedEvent
        {
            public readonly GameEvent Event;
            /// <summary>Zero for everyone near enough.</summary>
            public readonly int To;
            public readonly bool HasPlace;
            public readonly double X, Z, Radius;

            public QueuedEvent(GameEvent e, int to) { Event = e; To = to; HasPlace = false; X = Z = Radius = 0; }
            public QueuedEvent(GameEvent e, double x, double z, double radius = EventRadius) { Event = e; To = 0; HasPlace = true; X = x; Z = z; Radius = radius; }

            public bool Reaches(ServerPlayer p)
            {
                if (To != 0) return To == p.Id;
                double dx = X - p.Body.X, dz = Z - p.Body.Z;
                return !HasPlace || dx * dx + dz * dz < Radius * Radius;
            }
        }

        /// <summary>For tests that count what is made in a tick.</summary>
        internal int QueuedEvents => _events.Count;

        /// <summary>Tells everyone.</summary>
        private void Tell(GameEvent e) => _events.Add(new QueuedEvent(e, 0));
        /// <summary>Tells one player.</summary>
        internal void Tell(GameEvent e, ServerPlayer to) => _events.Add(new QueuedEvent(e, to.Id));
        /// <summary>Tells everyone within so many metres of a place.</summary>
        internal void Tell(GameEvent e, double x, double z, double radius) => _events.Add(new QueuedEvent(e, x, z, radius));
        /// <summary>Tells everyone within earshot of a place.</summary>
        private void Tell(GameEvent e, double x, double z) => _events.Add(new QueuedEvent(e, x, z));

        internal void Toast(ServerPlayer p, string text) => Tell(new ToastEvent(text, p.Id), p);
        private void ToastAll(string text, ServerPlayer? except = null) { foreach (ServerPlayer p in _players) if (p != except) Toast(p, text); }

        public void PlaySound(string sound, double x, double y, double z, double volume, double pitch = 1) =>
            Tell(new SoundEvent(sound, GameMath.RoundTo(x), GameMath.RoundTo(y), GameMath.RoundTo(z), volume, pitch), x, z);

        public void PlaySound(in SoundCue cue, double x, double y, double z, double pitch = 1) =>
            Tell(new SoundEvent(cue.Like, GameMath.RoundTo(x), GameMath.RoundTo(y), GameMath.RoundTo(z), cue.Volume, cue.Pitch * pitch, cue.Name), x, z);

        private void Broadcast()
        {
            DescribeEverything();
            QuestState quest = Expedition.StateAt(Stage, Map);
            var world = new WorldState(Clock.Time, Clock.Day, Weather, GameMath.RoundTo(_weather.Wetness), GateOpen, GameMath.RoundTo(Math.Max(Director.Hush, PackHush)));
            var party = new PartyMember[_players.Count];
            for (int i = 0; i < party.Length; i++)
            {
                ServerPlayer p = _players[i];
                party[i] = new PartyMember(p.Id, p.Name, p.CallingId, GameMath.RoundTo(p.Share), (int)GameMath.RoundHalfUp(p.Body.X), (int)GameMath.RoundHalfUp(p.Body.Z), !p.IsUp, false, p.IsUp && IsChosen(p));
            }

            TelegraphState[] telegraphs = DescribeTelegraphs();
            long timeMs = (long)GameMath.RoundHalfUp(Now * 1000);
            foreach (ServerPlayer p in _players)
            {
                IClientLink? link = p.Connection?.Link;
                if (link == null) continue;
                link.Send(new SnapshotMessage(TickCount, timeMs, DescribeSelf(p), EntitiesNear(p), world, quest, party, TelegraphsNear(p, telegraphs)));
                TellOfTown(p, link);
            }
            TellEvents();
        }

        /// <summary>What has happened is told in the tick in which it happens. A blow must be heard and felt when it lands, and not with the next snapshot.</summary>
        private void TellEvents()
        {
            if (_events.Count == 0) return;
            foreach (ServerPlayer p in _players)
            {
                IClientLink? link = p.Connection?.Link;
                if (link == null) continue;
                _heard.Clear();
                foreach (QueuedEvent e in _events) if (e.Reaches(p)) _heard.Add(e.Event);
                if (_heard.Count > 0) link.Send(new EventsMessage(_heard.ToArray()));
            }
            _events.Clear();
        }

        /// <summary>The town is told whole, but only to those who could see it, and not more often than anybody could notice.</summary>
        private void TellOfTown(ServerPlayer p, IClientLink link)
        {
            if (_town.State == null || p.TownVersion == _town.Version || Now - p.TownSentAt < 0.5 || p.DistanceTo(0, 0) > Gravehaven.WallRadius + Simulation.InterestRadius) return;
            p.TownVersion = _town.Version; p.TownSentAt = Now;
            link.Send(new TownMessage(_town.State.Copy()));
        }

        private TelegraphState[] DescribeTelegraphs()
        {
            if (_telegraphs.Count == 0) return Array.Empty<TelegraphState>();
            var states = new TelegraphState[_telegraphs.Count];
            for (int i = 0; i < states.Length; i++)
            {
                Telegraph t = _telegraphs[i];
                states[i] = new TelegraphState(t.Id, t.By, t.Move, new Mark(GameMath.RoundTo(t.X), GameMath.RoundTo(t.Z), GameMath.RoundTo(t.Yaw, 1000), t.Points), (long)GameMath.RoundHalfUp(t.LandsAt * 1000), t.IsSet);
            }
            return states;
        }

        /// <summary>Everybody hears of a great beast. The marks of demons go only to those near them.</summary>
        private TelegraphState[] TelegraphsNear(ServerPlayer p, TelegraphState[] all)
        {
            _close.Clear();
            for (int i = 0; i < all.Length; i++) if (!_telegraphs[i].IsLocal || p.DistanceTo(all[i].Mark.X, all[i].Mark.Z) < Simulation.DemonRadius) _close.Add(all[i]);
            return _close.Count == all.Length ? all : _close.ToArray();
        }

        private SelfState DescribeSelf(ServerPlayer p)
        {
            CharmState c = p.Charm;
            return new SelfState(p.Id, p.Acknowledged, p.Body.Copy(), p.Weapons, p.SharedPack())
            {
                Health = p.Health, Oil = p.Oil, LanternLit = p.LanternLit, IsDim = p.LanternLit && p.IsDim(Now), Food = GameMath.RoundTo(p.Food), Sated = (int)Math.Ceiling(p.Sated),
                Cooking = p.Cooking == null ? (double?)null : GameMath.RoundTo(p.CookingTime / Hunger.CookTime),
                Owed = GameMath.RoundTo(p.Owed.Amount, 10), Mending = GameMath.RoundTo(p.Mending, 10), TimeLeft = p.IsUp ? (double?)null : GameMath.RoundTo(Math.Max(0, TimeLeft(p)), 10),
                Mana = p.Mana, SpellWait = WaitFor(p.SpellReadyAt), AuraWait = WaitFor(p.AuraReadyAt), Answered = p.Answered, MaxHealth = p.FullHealth,
                Trophies = c.Owned, Worn = c.Worn, Rites = _charms.RitesOf(p), Tracks = _charms.TracksFor(p),
                IsSpared = c.Grace > 0 || c.CrownUntil > Now, IsOverlooked = c.IsOverlooked, IsUnderPact = c.PactUntil > Now, IsResting = p.IsResting,
            };
        }

        /// <summary>Rounded up, so that nobody is told too soon that the time has come.</summary>
        private double WaitFor(double time) => Math.Ceiling(Math.Max(0, time - Now) * 10) / 10;

        private EntityState[] EntitiesNear(ServerPlayer p)
        {
            _nearby.Clear();
            AddNear(p, _shown);
            // What only one calling can see is never sent to the others, so no altered client can reveal it.
            AddNear(p, _shownOnlyTo[(int)p.CallingId]);
            return _nearby.ToArray();
        }

        private void AddNear(ServerPlayer p, List<EntityState> from)
        {
            foreach (EntityState e in from)
            {
                double radius = e.Kind == EntityKind.Gather || e.Kind == EntityKind.Clue || e.Kind == EntityKind.Sign || e.Kind == EntityKind.Grave ? NoticeRadius
                    : e.Kind == EntityKind.Npc ? _townsfolkRadius : (e.Kind >= EntityKind.Ribling && e.Kind <= EntityKind.Sexton) || e.Kind == EntityKind.Murmur ? Simulation.DemonRadius : Simulation.InterestRadius;
                double dx = e.X - p.Body.X, dz = e.Z - p.Body.Z;
                if (e.Id != p.Id && dx * dx + dz * dz < radius * radius) _nearby.Add(e);
            }
        }

        private void DescribeEverything()
        {
            _shown.Clear();
            foreach (List<EntityState> list in _shownOnlyTo) list.Clear();
            foreach (ServerPlayer p in _players) if (p.IsHere) _shown.Add(Describe(p, Now));
            foreach (Beast b in _beasts) if (!b.Asleep && !b.Hidden) _shown.Add(Describe(b));
            foreach (Fiend f in _fiends) _shown.Add(Describe(f));
            foreach (Townsperson n in _people) if (!n.Indoors) _shown.Add(Describe(n));
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind == EntityKind.Gather && t.Amount == 0) continue;
                (t.OnlyFor == null ? _shown : _shownOnlyTo[(int)t.OnlyFor.Value]).Add(Describe(t));
            }
        }

        private static EntityState Describe(ServerPlayer p, double now)
        {
            Body b = p.Body;
            EntityState e = At(p.Id, EntityKind.Player, b.X, b.Y, b.Z, b.Yaw, 100);
            e.Animation = b.Action == ActionId.Move && ((p.Held & Buttons.Crouch) != 0 || p.IsResting) ? "crouch" : b.Action.Name();
            e.AnimationTime = GameMath.RoundTo(b.ActionTime); e.Speed = GameMath.RoundTo(b.Speed); e.Health = GameMath.RoundTo(p.Share);
            e.Light = p.LanternLit ? p.IsDim(now) ? 0.3 : 1 : 0; e.Name = p.Name; e.Weapon = b.Weapon; e.Look = p.Id; e.Calling = p.CallingId;
            if (p.CallingId == CallingId.Professor) e.Aura = b.Aura;
            return e;
        }

        private static EntityKind KindOf(CreatureKind beast)
        {
            switch (beast)
            {
                case CreatureKind.Hound: return EntityKind.Hound;
                case CreatureKind.Marrow: return EntityKind.Marrow;
                case CreatureKind.Warden: return EntityKind.Warden;
                case CreatureKind.Voice: return EntityKind.Voice;
                default: return EntityKind.Saint;
            }
        }

        private EntityState Describe(Beast b)
        {
            EntityState e = At(b.Id, KindOf(b.Kind), b.X, b.Y, b.Z, b.Yaw, 100);
            e.Animation = b.Animation; e.AnimationTime = GameMath.RoundTo(Now - b.AnimationStart);
            e.Speed = GameMath.RoundTo(b.Speed); e.Health = GameMath.RoundTo(b.Health / b.FullHealth); e.Manner = b.Manner; e.Target = b.Target; e.Bare = b.IsBare;
            return e;
        }

        private EntityState Describe(Fiend f)
        {
            EntityState e = At(f.Id, FiendNature.EntityOf(f.Kind), f.X, f.Y, f.Z, f.Yaw, 100);
            e.Animation = f.Animation; e.AnimationTime = GameMath.RoundTo(Now - f.AnimationStart);
            e.Speed = GameMath.RoundTo(f.Speed); e.Health = GameMath.RoundTo(Math.Max(0, f.Health / f.FullHealth)); e.Look = f.Look; e.Target = f.Pack.Chosen;
            return e;
        }

        private EntityState Describe(Townsperson n)
        {
            // Townsfolk walk slowly, and coarser steps would show.
            EntityState e = At(n.Id, EntityKind.Npc, n.X, n.Y, n.Z, n.Yaw, 1000);
            e.Animation = n.TalkUntil > Now ? Pastime.Talk : n.Act; e.AnimationTime = n.ActSince == 0 ? 0 : GameMath.RoundTo(Now - n.ActSince, 10); e.Prop = n.Prop;
            e.Speed = GameMath.RoundTo(n.Speed); e.Name = n.Info.Name; e.Look = n.Info.Look;
            return e;
        }

        private EntityState Describe(Thing t)
        {
            EntityState e = At(t.Id, t.Kind, t.X, t.Y, t.Z, t.Yaw, 100);
            e.Animation = t.Sprung ? "sprung" : "idle"; e.AnimationTime = GameMath.RoundTo(Now - t.Since); e.Name = t.Name;
            if (t.Kind == EntityKind.Fire) e.Light = GameMath.RoundTo(t.Fuel / _pace.FireFuelMax);
            if (t.Kind == EntityKind.Hook) { e.Look = t.Owner; e.Target = t.Holds; }
            return e;
        }

        private static EntityState At(int id, EntityKind kind, double x, double y, double z, double yaw, double parts) => new EntityState
        {
            Id = id, Kind = kind, X = GameMath.RoundTo(x, parts), Y = GameMath.RoundTo(y, parts), Z = GameMath.RoundTo(z, parts), Yaw = GameMath.RoundTo(yaw, parts), Animation = "",
        };
    }
}

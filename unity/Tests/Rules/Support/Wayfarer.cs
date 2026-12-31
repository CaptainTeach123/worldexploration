using System;
using System.Collections.Generic;
using System.Linq;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// A careful traveller who walks the whole road alone: shops first, gathers what lies near the way, eats before
    /// hunger weakens them, and sits by a fire of their own from dusk to dawn. It measures the pace of the journey and not
    /// its fights: a beast that shows itself is held off for a while and then falls.
    /// </summary>
    internal sealed class Wayfarer
    {
        private const double FightLasts = 45;

        private readonly GameServer _s;
        private readonly Bot _bot;
        private readonly Road _road;
        private readonly HashSet<int> _skip = new HashSet<int>();
        private double _along = 55, _stuck, _metAt = -1, _nextUse;
        private int _k;
        private DayPhase _was = DayPhase.Day;

        public Wayfarer(GameServer server, WorldMap map, CallingId calling)
        {
            _s = server; _road = map.Terrain.Road; Map = map;
            _bot = Bot.Join(server, "Wayfarer", null, calling);
            Calling = calling;
        }

        private WorldMap Map { get; }
        public CallingId Calling { get; }
        public Bot Bot => _bot;
        /// <summary>Nights begun on the road, and those of them that had a hunt.</summary>
        public int Nights { get; private set; }
        public int NightsHunted { get; private set; }
        public int BeastsMet { get; private set; }
        public int Wood { get; private set; }
        public int Oil { get; private set; }
        public int Meals { get; private set; }
        public int Gathered { get; private set; }
        /// <summary>Seconds of darkness without a fire, and seconds spent weak with hunger.</summary>
        public double Dark { get; private set; }
        public double Weak { get; private set; }
        public double Minutes => _k / 30.0 / 60;
        /// <summary>How long that would have been if every night had been sat through at its own pace.</summary>
        public double DayMinutes => ((_s.Clock.Day - 1) * _s.Clock.Cycle.Length + _s.Clock.Seconds) / 60;
        public bool HasArrived { get; private set; }
        /// <summary>Seconds after nightfall at which the first fire or shelter was reached. Negative when it was before.</summary>
        public double? FirstShelter { get; private set; }
        /// <summary>Walks on through the night with a lantern, and makes no camp.</summary>
        public bool NeverRests { get; set; }

        private SelfState Me => _bot.Self;

        public void Shop()
        {
            GroundPoint bar = ShopTests.Before(_s.Map, ShopId.Innkeep); _bot.Dev("tp", bar.X, bar.Z); _s.Run(0.4);
            int inn = _s.Visit(_bot, "Bram of the Drowned Lantern");
            void Buy(ItemId item, int upTo) { while (Me.Pack[item] < upTo && Me.Pack[ItemId.Coin] >= 5) { int had = Me.Pack[item]; _bot.Send(new BuyMessage(inn, item)); _s.Run(0.1); if (Me.Pack[item] == had) break; } }
            Buy(ItemId.Wood, 9); Buy(ItemId.Bread, 4); Buy(ItemId.Oil, 2); Buy(ItemId.Wood, 12); Buy(ItemId.Bread, 6); Buy(ItemId.Turnip, 4); Buy(ItemId.Pork, 3); Buy(ItemId.Turnip, 6);
            _bot.Dev("tp", 0, -112); _s.Run(0.2);
        }

        /// <summary>Walks until the abbey, or until so many minutes have passed.</summary>
        public void Walk(double minutes)
        {
            for (int end = _k + (int)(minutes * 60 * 30); _k < end && !HasArrived; _k++) { _s.Tick(); Step(); }
        }

        private void Step()
        {
            Body me = Me.Body;
            if (Map.RegionAt(me.X, me.Z) == Region.Abbey) { HasArrived = true; return; }
            Watch(me);
            bool second = _k % 30 == 0, dark = _s.Clock.Phase != DayPhase.Day;
            if (second) CareForSelf();
            if (dark && !NeverRests && !Map.IsSanctuary(me.X, me.Z) && (Me.Pack[ItemId.Wood] >= Survival.FireStartWood || Fire().HasValue))
            {
                if (second && !IsFighting) TendFire();
                // Every other second they look to the fire, and rest again.
                _bot.Move(0, 0, Buttons.Crouch);
                return;
            }
            Walk(me);
        }

        private bool IsFighting => _metAt >= 0;

        private void Watch(Body me)
        {
            DayPhase phase = _s.Clock.Phase;
            bool outside = !Map.IsSanctuary(me.X, me.Z);
            if (phase == DayPhase.Night && _was != DayPhase.Night && outside) { Nights++; _huntedTonight = false; }
            _was = phase;
            if (outside && phase == DayPhase.Night && !Fire().HasValue) Dark += Simulation.Step;
            if (Me.Body.Hungry) Weak += Simulation.Step;
            if (FirstShelter == null && _s.Clock.Day == 1 && phase != DayPhase.Day && (!outside || Fire().HasValue)) FirstShelter = _s.Clock.Seconds - _s.Clock.Nightfall * _s.Clock.Cycle.Length;
            _s.Player(_bot).Health = 100;
            Beast? b = _s.Director.Awake;
            if (b != null && b.HasMet && _metAt < 0) { _metAt = _s.Now; BeastsMet++; if (!_huntedTonight) { NightsHunted++; _huntedTonight = true; } }
            if (_metAt < 0) return;
            if (b == null) _metAt = -1;
            else if (_s.Now - _metAt > FightLasts) { _s.Kill(b, _bot); _metAt = -1; }
        }

        private bool _huntedTonight;

        private EntityState? Fire()
        {
            foreach (EntityState e in _bot.Snapshot.Entities) if (e.Kind == EntityKind.Fire && e.Light > 0 && GameMath.Distance(e.X, e.Z, Me.Body.X, Me.Body.Z) < 6) return e;
            return null;
        }

        private void TendFire()
        {
            int had = Me.Pack[ItemId.Wood];
            EntityState? fire = Fire();
            // Five pieces last until dawn in dry weather. More would burn by day.
            double left = (1 - _s.Clock.Time) * _s.Clock.Cycle.Length;
            if (fire == null) { if (had >= Survival.FireStartWood) _bot.Send(new CampMessage()); }
            else if (fire.Value.Light < 0.8 && fire.Value.Light * _s.Pace.FireFuelMax < left * _s.WeatherSystem.FireBurnRate && had > 0) _bot.Send(new InteractMessage(fire.Value.Id));
            else if (Calling == CallingId.Cook) foreach (RecipeId r in Names.Recipes.All) if (Me.Pack.Covers(Recipes.Get(r).Needs)) { _bot.Send(new CookMessage(r)); break; }
            _s.Tick(); _s.Tick(); _k += 2;
            Wood += Math.Max(0, had - Me.Pack[ItemId.Wood]);
        }

        private void CareForSelf()
        {
            if (_s.Now < _nextUse) return;
            if (_s.Clock.Phase == DayPhase.Night && !Me.LanternLit && Me.Oil > 0 && Fire() == null) _bot.Send(new LanternMessage());
            else if (Me.LanternLit && (_s.Clock.Phase != DayPhase.Night || Fire() != null)) _bot.Send(new LanternMessage());
            if (Me.Oil < 40 && Me.Pack[ItemId.Oil] > 0) { _bot.Send(new UseMessage(ItemId.Oil)); Oil++; _nextUse = _s.Now + 2; return; }
            if (Me.Food > 55 || Me.Sated > 0) return;
            foreach (ItemId item in new[] { ItemId.Stew, ItemId.Pottage, ItemId.Broth, ItemId.Bread, ItemId.Berries, ItemId.Turnip, ItemId.Mushroom, ItemId.Pork })
                if (Me.Pack[item] > 0 && (Calling != CallingId.Cook || Me.Food < 35 || Items.Get(item).Food!.Days > 0 || item == ItemId.Bread)) { _bot.Send(new UseMessage(item)); Meals++; _nextUse = _s.Now + 2; return; }
        }

        private void Walk(Body me)
        {
            if (_road.TryNearest(me.X, me.Z, out RoadHit hit)) _along = hit.Along;
            RoadPoint p = _road.At(_along + 9);
            double toX = p.X, toZ = p.Z;
            foreach (EntityState e in _bot.Snapshot.Entities)
            {
                if (e.Kind != EntityKind.Gather || _skip.Contains(e.Id) || !Names.Items.TryParse(e.Name, out ItemId item) || Me.Pack[item] >= Items.Capacity(item, Callings.Get(Calling))) continue;
                if (item == ItemId.Rowan || GameMath.Distance(e.X, e.Z, me.X, me.Z) > 28 || hit.Distance > 26 || IsFighting) continue;
                toX = e.X; toZ = e.Z;
                if (GameMath.Distance(e.X, e.Z, me.X, me.Z) < 3) { _bot.Send(new InteractMessage(e.Id)); _skip.Add(e.Id); Gathered++; }
                break;
            }
            double way = GameMath.Heading(toX - me.X, toZ - me.Z);
            // Round a wall: a few seconds to one side, and then to the other.
            if (_k < _asideUntil) way += _aside;
            _bot.Move(Math.Sin(way), Math.Cos(way), _stuck > 40 ? Buttons.Jump : Buttons.None);
            if (_k % 30 != 0) return;
            double moved = GameMath.Distance(me.X, me.Z, _lastX, _lastZ);
            _stuck = moved < 0.8 ? _stuck + 30 : 0; _lastX = me.X; _lastZ = me.Z;
            if (_stuck > 80 && _k >= _asideUntil) { _aside = _aside > 0 ? -1.9 : 1.9; _asideUntil = _k + 90; }
            // Whatever cannot be reached is left where it is.
            if (_stuck > 150) { foreach (EntityState e in _bot.Snapshot.Entities) if (e.Kind == EntityKind.Gather) _skip.Add(e.Id); _stuck = 0; }
        }

        private double _lastX, _lastZ, _aside;
        private int _asideUntil;

        public override string ToString() =>
            $"{Calling,-9} {(HasArrived ? "abbey" : "stopped")} after {Minutes,5:F1} min (the clock says {DayMinutes:F0}), {Nights} nights on the road, {NightsHunted} hunted, {BeastsMet} meetings, {_s.Slain.Count} slain, wood {Wood}, oil {Oil}, meals {Meals}, gathered {Gathered}, dark without fire {Dark:F0} s, weak {Weak:F0} s, left {Me.Pack[ItemId.Wood]} wood {Me.Pack[ItemId.Coin]} coin, first shelter {FirstShelter:F0} s, at {_along:F0} m ({Me.Body.X:F1}, {Me.Body.Z:F1})";
    }
}

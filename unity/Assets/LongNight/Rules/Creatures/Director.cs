#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Decides which nights belong to a beast. At most one hunts in a night and some nights stay silent. Before one
    /// comes, the animals fall quiet and signs appear. Nothing else ever wakes a beast.
    /// </summary>
    internal sealed class Director
    {
        private enum Stage { None, Omens, Hunt, Away }

        private readonly GameServer _world;
        private readonly Rng _random;
        private readonly List<ServerPlayer> _outside = new List<ServerPlayer>();
        private readonly HashSet<CreatureKind> _slain = new HashSet<CreatureKind>();
        /// <summary>Health that each beast has kept from an earlier hunt.</summary>
        private readonly Dictionary<CreatureKind, double> _wounds = new Dictionary<CreatureKind, double>();
        /// <summary>Where along the road each player was, to know which way they walk.</summary>
        private readonly Dictionary<int, double> _lastAlong = new Dictionary<int, double>();

        private Stage _stage;
        private CreatureKind _beast;
        private double _nextStep, _omensBegan, _wait, _heldSince;
        private int _omens, _returns;
        /// <summary>Whether this night will have a hunt, and whether it is settled.</summary>
        private bool _tonight, _isDone = true;
        /// <summary>Whether anybody was on the road tonight, and whether anything hunted them.</summary>
        private bool _wasOutside, _hasHunted;
        /// <summary>The sun has risen on a fight, and it goes on.</summary>
        private bool _isOvertime;
        /// <summary>Nights on the road since the last hunt. None at first, so that the first night is often a quiet one.</summary>
        private int _silentNights;

        public Director(GameServer world, Rng random) { _world = world; _random = random; }

        /// <summary>Somebody has burnt or felled on the Warden's ground since the last dawn.</summary>
        public bool WasOffended { get; set; }
        public IReadOnlyCollection<CreatureKind> Slain => _slain;

        /// <summary>The beast that is awake, if any.</summary>
        public Beast? Awake
        {
            get
            {
                if (_stage != Stage.Hunt) return null;
                Beast b = _world.BeastOf(_beast);
                return b.Asleep ? null : b;
            }
        }

        /// <summary>No sign has been given, and nothing is out there.</summary>
        public bool IsCalm => _stage == Stage.None && !_isOvertime;

        /// <summary>The hours go by faster than the clock on the wall, and what is coming comes sooner by it.</summary>
        public void Hurry(double seconds) => _wait -= seconds;

        /// <summary>How quiet the animals have fallen, from 0 to 1.</summary>
        public double Hush => _stage == Stage.None ? 0 : _stage == Stage.Omens ? GameMath.Clamp(0.25 + 0.75 * (_world.Now - _omensBegan) / _world.Pace.OmensMost) : 1;

        public void BeginPhase(DayPhase phase)
        {
            if (phase == DayPhase.Day)
            {
                if (Awake != null && Awake.HasMet) _isOvertime = true; else EndNight();
                return;
            }
            if (_isOvertime)
            {
                // It has lasted the whole day. Night only finds it where it was.
                if (phase == DayPhase.Night) _isOvertime = false;
                return;
            }
            // A game that begins at night has had no dusk to decide in.
            if (phase == DayPhase.Night && (!_isDone || _hasHunted || _wasOutside)) return;
            _isDone = false; _hasHunted = false; _wasOutside = false;
            _tonight = _random.Next() < (_world.HasPacks ? Hunting.Odds : Hunting.OldOdds)[Math.Min(_silentNights, 2)];
            _wait = _world.Now + _random.Range(_world.Pace.HuntWaitLeast, _world.Pace.HuntWaitMost);
        }

        private void EndNight()
        {
            if (_stage == Stage.Omens && _omens >= Hunting.OmenCount && _heldSince > 0) _world.CountShelter();
            if (_stage != Stage.None && !_slain.Contains(_beast)) RememberWounds(_world.BeastOf(_beast));
            // Only nights that somebody spent on the road count.
            if (_hasHunted) _silentNights = 0; else if (_wasOutside) _silentNights = Math.Min(2, _silentNights + 1);
            _hasHunted = _wasOutside = WasOffended = false;
            FallSilent();
        }

        /// <summary>Part of its wounds will have closed by the next time.</summary>
        private void RememberWounds(Beast b) => _wounds[b.Kind] = Math.Min(1, b.Health / b.FullHealth + Hunting.Mends);

        public void HasSlain(CreatureKind beast)
        {
            _slain.Add(beast); _wounds.Remove(beast);
            _hasHunted = true;
            FallSilent();
        }

        /// <summary>Sends the night to its end without another hunt.</summary>
        public void FallSilent() { _isDone = true; _tonight = false; _stage = Stage.None; }

        /// <summary>Begins a hunt here and now, for tools and tests.</summary>
        public void Force(Beast b, bool gently = false)
        {
            b.IsGentle = gently;
            _isDone = false; _tonight = _hasHunted = true; _stage = Stage.Hunt; _beast = b.Kind; _omens = Hunting.OmenCount; _returns = 0;
            b.FullHealth = b.Species.HealthAgainst(_world.Players.Count) * (gently ? Gentle.Health : 1);
        }

        public void Step()
        {
            if (_isOvertime && (_stage != Stage.Hunt || _world.BeastOf(_beast).Asleep)) { _isOvertime = false; EndNight(); }
            if (_isDone || _isOvertime || _world.Clock.Phase == DayPhase.Day) return;
            _outside.Clear();
            foreach (ServerPlayer p in _world.Players) if (p.IsHere && p.IsUp && !_world.Map.IsSanctuary(p.Body.X, p.Body.Z)) _outside.Add(p);
            if (_outside.Count > 0 && _world.Clock.Phase == DayPhase.Night) _wasOutside = true;
            switch (_stage)
            {
                case Stage.None: ChooseBeast(); break;
                case Stage.Omens: GiveOmens(); break;
                case Stage.Hunt: WatchHunt(); break;
                case Stage.Away: if (_outside.Count > 0) Release(); break;
            }
        }

        private double UntilDawn => (1 - _world.Clock.Time) * _world.Clock.Cycle.Length;

        private void ChooseBeast()
        {
            if (!_tonight || _world.Now < _wait || UntilDawn < _world.Pace.HuntNeeds || !(LairOfOutside() is CreatureKind beast)) return;
            _stage = Stage.Omens; _beast = beast; _nextStep = _omensBegan = _world.Now; _omens = _returns = 0; _heldSince = 0;
        }

        private void GiveOmens()
        {
            // They have walked out of its reach, so its signs stop. Something else may take them up.
            if (LairOfOutside() != _beast) { _stage = Stage.None; return; }
            if (_omens >= Hunting.OmenCount) { Release(); return; }
            if (_world.Now < _nextStep) return;
            GiveOmen(_outside[_random.Index(_outside.Count)]);
            _nextStep = _world.Now + _random.Range(_world.Pace.OmensLeast, _world.Pace.OmensMost) / Hunting.OmenCount;
        }

        private void GiveOmen(ServerPlayer p)
        {
            Road road = _world.Map.Terrain.Road;
            Omen omen = Omens.Of(_beast);
            GroundPoint? sign = null;
            if (road.TryNearest(p.Body.X, p.Body.Z, out RoadHit at))
            {
                Wayside w = road.Beside(at.Along + WayOf(p, at.Along) * _random.Range(13, 21), _random.Range(1.2, 2.8) * (_random.Next() < 0.5 ? 1 : -1));
                if (_world.PlaceSign(_beast, w.X, w.Z, w.Yaw)) sign = new GroundPoint(w.X, w.Z);
            }
            Murmur(p);
            if (_omens == 0) _world.ExplainHunt(_beast); else if (_omens == 2) _world.NameWeakness(_beast);
            _world.Tell(new OmenEvent(_beast, _omens, omen.Words[_omens % omen.Words.Count], sign, p.Id), p);
            _omens++;
        }

        /// <summary>A sound out of the dark.</summary>
        private void Murmur(ServerPlayer p)
        {
            double a = _random.Next() * GameMath.Tau, d = _random.Range(45, 70), x = p.Body.X + StableMath.Sin(a) * d, z = p.Body.Z + StableMath.Cos(a) * d;
            _world.PlaySound(_random.Pick(Omens.Of(_beast).Sounds), x, _world.Map.Height(x, z) + 2, z);
        }

        private void WatchHunt()
        {
            Beast b = _world.BeastOf(_beast);
            if (!b.Asleep) return;
            // It has broken off. Driven away it returns, but not for ever.
            if (b.IsAtPeace || !b.HasMet || _returns >= Hunting.Returns || UntilDawn < _world.Pace.ReturnNeeds)
            {
                RememberWounds(b);
                if (!b.HasMet) _hasHunted = false;
                FallSilent();
                return;
            }
            _stage = Stage.Away; _returns++;
            _nextStep = _world.Now + _random.Range(_world.Pace.BackLeast, _world.Pace.BackMost);
        }

        /// <summary>Lets the beast itself come, when its time has come and it would.</summary>
        private void Release()
        {
            if (_world.Now < _nextStep || _world.Clock.Phase != DayPhase.Night) return;
            Beast b = _world.BeastOf(_beast);
            bool mindsFire = _beast != CreatureKind.Marrow && _beast != CreatureKind.Warden;
            if (_omens >= Hunting.OmenCount && _heldSince == 0) _heldSince = _world.Now;
            // A company that never leaves its fire is not let off for ever: it comes to the edge of the light, and waits there.
            // The first hunt of somebody new is held off by it for the whole night, as they have just been told.
            if (mindsFire && (_world.Now - _heldSince < _world.Pace.FireHolds || (_stage == Stage.Omens && _world.HoldsAllNight())) && _outside.TrueForAll(p => _world.FireNear(p.Body.X, p.Body.Z, 10) != null))
            {
                // It waits for somebody to leave the fire.
                _nextStep = _world.Now + 6;
                if (_random.Next() < 0.12) Murmur(_outside[_random.Index(_outside.Count)]);
                return;
            }
            // The Warden answers, it does not hunt. A company that has touched nothing of its is usually let through.
            if (_beast == CreatureKind.Warden && _stage == Stage.Omens && !WasOffended && _random.Next() < 0.6)
            {
                foreach (ServerPlayer p in _outside) _world.Toast(p, "The stones turn away from you. You may pass.");
                FallSilent();
                return;
            }
            double kept = _stage == Stage.Away ? Math.Min(1, b.Health / b.FullHealth + Hunting.Breath) : _wounds.TryGetValue(_beast, out double w) ? w : 1;
            if (TryPlace(b, kept)) { _stage = Stage.Hunt; _hasHunted = true; _heldSince = 0; } else _nextStep = _world.Now + 4;
        }

        /// <summary>Finds open ground out of sight, ahead of the company when possible, and never near anybody.</summary>
        private bool TryPlace(Beast b, double health)
        {
            ServerPlayer p = _outside[_random.Index(_outside.Count)];
            Body q = p.Body;
            Road road = _world.Map.Terrain.Road;
            double ahead = 0;
            if (road.TryNearest(q.X, q.Z, out RoadHit at)) { RoadPoint r = road.At(at.Along + WayOf(p, at.Along) * 60); ahead = GameMath.Heading(r.X - q.X, r.Z - q.Z); }
            for (int i = 0; i < 40; i++)
            {
                double a = ahead + (_random.Next() - 0.5) * (i < 20 ? 1.6 : GameMath.Tau), d = _random.Range(Hunting.Clear + 3, Hunting.Far);
                double x = q.X + StableMath.Sin(a) * d, z = q.Z + StableMath.Cos(a) * d;
                if (_world.IsAnyoneWithin(x, z, Hunting.Clear + 1) || !b.CanStand(x, z)) continue;
                if (b.Kind == CreatureKind.Warden && !b.Home.Contains(x, z)) continue;
                b.IsGentle = _world.IsUntried(q.X, q.Z);
                b.FullHealth = b.Species.HealthAgainst(_world.CountNear(q.X, q.Z, GameServer.CompanyRadius)) * (b.IsGentle ? Gentle.Health : 1);
                b.Wake(x, z, health);
                return true;
            }
            return false;
        }

        /// <summary>The beast whose stretch of road somebody is on. The dead have none.</summary>
        private CreatureKind? LairOfOutside()
        {
            foreach (ServerPlayer p in _outside)
            {
                if (!_world.Map.Terrain.Road.TryNearest(p.Body.X, p.Body.Z, out RoadHit at)) continue;
                foreach (Territory t in _world.Map.Territories) if (at.Along >= t.From && at.Along < t.To && !_slain.Contains(t.Creature)) return t.Creature;
            }
            return null;
        }

        /// <summary>Which way along the road somebody has been walking: 1 is north.</summary>
        private int WayOf(ServerPlayer p, double along)
        {
            if (!_lastAlong.TryGetValue(p.Id, out double before)) before = along - 1;
            if (Math.Abs(along - before) > 3) _lastAlong[p.Id] = along;
            return along >= before ? 1 : -1;
        }

        // --- Saving ---

        public HuntSave Save()
        {
            var s = new HuntSave { Tonight = _tonight, IsDone = _isDone, SilentNights = _silentNights, Wait = Math.Max(0, _wait - _world.Now), WasOutside = _wasOutside, HasHunted = _hasHunted };
            s.Slain.AddRange(_slain);
            foreach (KeyValuePair<CreatureKind, double> w in _wounds) s.Wounds[w.Key] = w.Value;
            if (_stage == Stage.None) return s;
            s.Beast = _beast; s.Returns = _returns; s.HasMet = _stage != Stage.Omens;
            s.Left = _stage == Stage.Away ? Math.Max(0, _nextStep - _world.Now) : 8;
            if (s.HasMet) { Beast b = _world.BeastOf(_beast); s.Wounds[_beast] = b.Health / b.FullHealth; }
            return s;
        }

        /// <summary>A hunt that was under way goes on where it stopped, so that nobody can leave one by closing the game.</summary>
        public void Load(HuntSave s)
        {
            _tonight = s.Tonight; _isDone = s.IsDone; _silentNights = Math.Max(0, Math.Min(2, s.SilentNights)); _wait = _world.Now + s.Wait; _wasOutside = s.WasOutside; _hasHunted = s.HasHunted;
            _slain.UnionWith(s.Slain);
            foreach (KeyValuePair<CreatureKind, double> w in s.Wounds) _wounds[w.Key] = GameMath.Clamp(w.Value, 0.02, 1);
            if (!(s.Beast is CreatureKind beast) || _slain.Contains(beast)) return;
            _beast = beast; _nextStep = _world.Now + s.Left; _returns = s.Returns; _omensBegan = _world.Now - 60;
            _stage = s.HasMet ? Stage.Away : Stage.Omens;
            _omens = s.HasMet ? Hunting.OmenCount : 2;
            if (!s.HasMet) return;
            _hasHunted = true;
            _world.BeastOf(beast).WasMet(_wounds.TryGetValue(beast, out double left) ? left : 1);
            // The sun was up already, so it does not come back before the next night.
            if (_world.Clock.Phase == DayPhase.Day) EndNight();
        }
    }

    /// <summary>What is kept of the director between sessions. Times are seconds that are left.</summary>
    public sealed class HuntSave
    {
        public bool Tonight { get; set; }
        public bool IsDone { get; set; } = true;
        public bool WasOutside { get; set; }
        public bool HasHunted { get; set; }
        public int SilentNights { get; set; }
        public double Wait { get; set; }
        public List<CreatureKind> Slain { get; } = new List<CreatureKind>();
        public Dictionary<CreatureKind, double> Wounds { get; } = new Dictionary<CreatureKind, double>();
        /// <summary>The hunt under way, if any, and whether it has been met already.</summary>
        public CreatureKind? Beast { get; set; }
        public bool HasMet { get; set; }
        public double Left { get; set; }
        public int Returns { get; set; }
    }

    /// <summary>Who has taken part in a fight. Kept for as long as the hunt lasts.</summary>
    internal sealed class Muster
    {
        private readonly Dictionary<int, double> _near = new Dictionary<int, double>();
        private readonly HashSet<int> _hands = new HashSet<int>();
        private double _total;

        /// <summary>Somebody struck it, was struck by it, or helped somebody.</summary>
        public void TookHand(int player) => _hands.Add(player);

        public void Step(double dt) => _total += dt;
        public void WasNear(int player, double dt) { _near.TryGetValue(player, out double before); _near[player] = before + dt; }

        public bool Includes(int player) => _hands.Contains(player) || (_near.TryGetValue(player, out double near) && near >= _total * Hunting.Share);
        public void Clear() { _near.Clear(); _hands.Clear(); _total = 0; }
    }
}

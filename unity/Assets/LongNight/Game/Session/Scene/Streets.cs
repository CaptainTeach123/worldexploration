#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Keeps the streets of the city alive round the player: the crowd without names, the bells of the day, and who of the townsfolk looks
    /// up when somebody goes by. All of it follows from what the session knows already. Call <see cref="Step"/> once a frame.
    /// </summary>
    public sealed class Streets
    {
        /// <summary>From here the crowd is made ready, so that it is there before anybody can see the streets.</summary>
        private const double Near = Gravehaven.WallRadius + 90;

        private readonly ClientSession _session;
        private readonly Func<WorldMap> _map;
        private readonly bool _waits;
        private readonly List<CrowdOther> _others = new List<CrowdOther>();
        private readonly Dictionary<int, double> _noticed = new Dictionary<int, double>();
        private uint _seed;
        private double _clock, _lastSeconds = -1, _alarm;
        private int _lastDay;

        /// <param name="map">Makes a map for the thread that plans the days. The one of the session belongs to this thread.</param>
        /// <param name="waits">Works out every plan at once. For tests.</param>
        public Streets(ClientSession session, Func<WorldMap>? map = null, bool waits = false) { _session = session; _map = map ?? (() => new WorldMap()); _waits = waits; }

        /// <summary>Null until the player has come near the city.</summary>
        public StreetCrowd? Crowd { get; private set; }
        /// <summary>A stroke of the great bell that belongs to the hour. Curfew is rung by the server.</summary>
        public event Action<TownDay.Ringing>? Rings;

        public void Step(double dt)
        {
            SnapshotMessage? shown = _session.Snapshot;
            Body? me = _session.Body;
            if (shown == null || me == null) return;
            _clock += dt;
            DayCycle cycle = _session.Cycle;
            // The clock of the last snapshot runs on until the next one, or everybody would walk in fifteen steps a second.
            double told = shown.World.Time * cycle.Length + _session.SinceSnapshot, seconds = told;
            if (_lastDay == shown.World.Day && Math.Abs(told - _lastSeconds) < 1) seconds = Math.Max(_lastSeconds, _lastSeconds + dt + (told - _lastSeconds - dt) * Math.Min(1, dt * 3));
            if (_lastDay == shown.World.Day && seconds - _lastSeconds < 2 && TownDay.Strikes(_lastDay, _lastSeconds, seconds, cycle, out TownDay.Ringing bell)) Rings?.Invoke(bell);
            _lastDay = shown.World.Day; _lastSeconds = seconds;
            double x = _session.View.X, z = _session.View.Z;
            if (GameMath.Distance(x, z, 0, 0) > Near) return;
            if (Crowd == null || _seed != _session.WildSeed) { _seed = _session.WildSeed; Crowd = new StreetCrowd(_seed, _map, _waits); }
            Others(me, x, z);
            Crowd.Step(dt, new CrowdFacts { X = x, Z = z, Day = shown.World.Day, Seconds = seconds, Cycle = cycle, Weather = shown.World.Weather, Hush = Fear(shown, x, z), Others = _others });
        }

        /// <summary>The hush of a hunt somewhere in the forest is no matter of theirs. One before the wall is.</summary>
        private double Fear(SnapshotMessage shown, double x, double z) =>
            GameMath.Distance(x, z, 0, 0) > Gravehaven.WallRadius - 8 || Targets.NearestBeast(_session.Remotes, _session.View, 110, out _) != null ? shown.World.Hush : 0;

        private void Others(Body me, double x, double z)
        {
            _others.Clear();
            bool strikes = me.Action == ActionId.Light1 || me.Action == ActionId.Light2 || me.Action == ActionId.Heavy;
            if (strikes) _alarm = _clock + 4;
            _others.Add(new CrowdOther { X = x, Z = z, VelocityX = me.VelocityX, VelocityZ = me.VelocityZ, IsPlayer = true, IsFierce = _clock < _alarm });
            foreach (KeyValuePair<int, Remote> pair in _session.Remotes)
            {
                Remote r = pair.Value;
                if (r.State.Kind != EntityKind.Player && r.State.Kind != EntityKind.Npc) continue;
                double dx = r.Pose.X - x, dz = r.Pose.Z - z;
                if (dx * dx + dz * dz < 45 * 45) _others.Add(new CrowdOther { X = r.Pose.X, Z = r.Pose.Z, VelocityX = r.VelocityX, VelocityZ = r.VelocityZ, IsPlayer = r.State.Kind == EntityKind.Player });
            }
        }

        /// <summary>
        /// Whether a townsperson turns the head to the player, and the seconds since they nodded, or less than nothing. Not all of them do it,
        /// and nobody twice within a minute.
        /// </summary>
        public bool Notices(Remote r, out double nodded)
        {
            nodded = -1;
            double d = GameMath.Distance(r.Pose.X, r.Pose.Z, _session.View.X, _session.View.Z);
            if (!_noticed.TryGetValue(r.Id, out double at)) at = double.NegativeInfinity;
            if (d < 5 && _clock - at > 60) { if (r.Id * 7 % 4 == 3) return false; _noticed[r.Id] = at = _clock; }
            double since = _clock - at;
            if (since > 5) return false;
            // The nod comes a moment after the look, and only from close by.
            if (since > 0.7 && r.Id * 7 % 2 == 0 && r.State.Animation != Pastime.Talk) nodded = since - 0.7;
            return true;
        }
    }
}

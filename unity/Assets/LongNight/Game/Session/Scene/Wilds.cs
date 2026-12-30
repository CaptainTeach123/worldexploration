#nullable enable
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Keeps the small animals round the player alive, from what the session knows. Call <see cref="Step"/> once a frame and
    /// draw whatever <see cref="Life"/> then holds.
    /// </summary>
    public sealed class Wilds
    {
        private readonly ClientSession _session;
        private uint _seed;
        private double _alarm;

        public Wilds(ClientSession session)
        {
            _session = session;
            session.Happened += Hear;
        }

        /// <summary>Null until the first snapshot.</summary>
        public WildLife? Life { get; private set; }

        /// <summary>Everything that would make a crow go up.</summary>
        private void Hear(GameEvent e)
        {
            if (!(e is HitEvent) && !(e is BeastEvent) && !(e is SoundEvent s && (s.Sound == "bell" || s.Sound == "howl" || s.Sound == "shriek" || s.Sound == "stomp"))) return;
            _alarm = 0.6;
        }

        public void Step(double dt)
        {
            SnapshotMessage? shown = _session.Snapshot;
            Body? me = _session.Body;
            if (shown == null || me == null) return;
            if (Life == null || _seed != _session.WildSeed) { _seed = _session.WildSeed; Life = new WildLife(_session.Map, _session.Physics, _seed); }
            _alarm -= dt;
            Life.Step(dt, new WildFacts
            {
                X = _session.View.X, Z = _session.View.Z, Speed = me.Speed, Crouched = (me.Held & Buttons.Crouch) != 0, Lantern = shown.Self.LanternLit,
                Seconds = shown.World.Time * _session.Cycle.Length, Day = shown.World.Day, Cycle = _session.Cycle, Weather = shown.World.Weather, Hush = shown.World.Hush, Alarm = _alarm > 0, Town = _session.Town,
            });
        }
    }
}

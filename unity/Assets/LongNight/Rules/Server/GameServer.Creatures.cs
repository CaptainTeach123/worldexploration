#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // When creatures wake, what they can perceive, and how often they are simulated.
    public sealed partial class GameServer : ICreatureWorld
    {
        /// <summary>No creature wakes closer to a player than this.</summary>
        private const double WakeDistance = 55;
        /// <summary>Beyond this nobody could perceive a creature, and it only drifts.</summary>
        private const double ActiveDistance = 190;
        private const int DriftEvery = 15;
        private const double NoiseLasts = 0.5;

        private readonly List<Prey> _prey = new List<Prey>(), _preyPool = new List<Prey>();
        private readonly List<NoiseMade> _noises = new List<NoiseMade>();
        private readonly PathFinder _paths = new PathFinder();
        /// <summary>No serious attack begins before this.</summary>
        private double _calmUntil;

        /// <summary>What kind of night this is.</summary>
        public double Menace { get; private set; } = 1;

        DayPhase ICreatureWorld.Phase => Clock.Phase;
        double ICreatureWorld.Ambient => Clock.Light * 0.9 + 0.08;
        Rng ICreatureWorld.Random => _random;
        IReadOnlyList<Prey> ICreatureWorld.Prey => _prey;
        IReadOnlyList<NoiseMade> ICreatureWorld.Noises => _noises;
        PathFinder ICreatureWorld.Paths => _paths;
        bool ICreatureWorld.MayAttack => Now > _calmUntil;
        bool ICreatureWorld.IsSanctuary(double x, double z) => Map.IsSanctuary(x, z);
        void ICreatureWorld.PlaySound(string sound, double x, double y, double z, double volume) => PlaySound(sound, x, y, z, volume);
        void ICreatureWorld.Say(Beast beast, string name, string text) => Tell(new SayEvent(beast.Id, name, text), beast.X, beast.Z);
        void ICreatureWorld.ReportClimax() => _calmUntil = Now + 45 + _random.Next() * 70;

        private void MakeNoise(double x, double z, double loudness, int by) => _noises.Add(new NoiseMade(x, z, loudness, Now, by));

        private void ForgetOldNoises()
        {
            int kept = 0;
            for (int i = 0; i < _noises.Count; i++) if (Now - _noises[i].Time < NoiseLasts) _noises[kept++] = _noises[i];
            _noises.RemoveRange(kept, _noises.Count - kept);
        }

        /// <summary>Angers every warden whose ground this is.</summary>
        private void Offend(double x, double z, double amount)
        {
            foreach (Beast b in _beasts) if (b.Kind == CreatureKind.Warden && b.Home.Contains(x, z)) b.Drive = GameMath.Clamp(b.Drive + amount);
        }

        /// <summary>Decides what kind of night this is, and where each creature wakes.</summary>
        private void WakeCreatures()
        {
            double roll = _random.Next();
            Menace = roll < 0.22 ? 0.15 : roll < 0.8 ? 1 : 1.5;
            if (Weather == Weather.Storm) Menace *= 1.15;
            _calmUntil = Now + 40 + _random.Next() * 60;
            foreach (Beast b in _beasts)
            {
                bool isWarden = b.Kind == CreatureKind.Warden;
                if (!isWarden && _random.Next() > 0.35 + Menace * 0.5) continue;
                for (int i = 0; i < 20; i++)
                {
                    double a = _random.Next() * 6.283, d = isWarden ? 4 + _random.Next() * b.Home.Radius * 0.25 : Math.Sqrt(_random.Next()) * b.Home.Radius;
                    double x = b.Home.X + StableMath.Sin(a) * d, z = b.Home.Z + StableMath.Cos(a) * d;
                    if (Physics.IsBlocked(x, z, b.Species.Radius) || Map.IsSanctuary(x, z) || IsAnyoneWithin(x, z, WakeDistance)) continue;
                    Wake(b, x, z);
                    break;
                }
            }
        }

        private void Wake(Beast b, double x, double z)
        {
            b.X = x; b.Z = z; b.Y = Physics.GroundHeight(x, z);
            b.Health = Math.Max(b.Health, b.Species.Health * 0.7);
            b.Asleep = false; b.Hidden = b.Kind == CreatureKind.Voice; b.Flag = false; b.Goal = null;
            // A warden remembers what was done by day.
            if (b.Kind != CreatureKind.Warden) b.Drive = 0;
            b.Memory.Clear();
            b.States.Restart(b.Species.Initial);
        }

        private bool IsAnyoneWithin(double x, double z, double distance)
        {
            foreach (ServerPlayer p in _players) if (p.DistanceTo(x, z) < distance) return true;
            return false;
        }

        /// <summary>Works out what creatures may know about each player.</summary>
        private void LookAtPrey()
        {
            _prey.Clear();
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere) continue;
                if (_preyPool.Count == _prey.Count) _preyPool.Add(new Prey());
                Prey q = _preyPool[_prey.Count];
                Body b = p.Body;
                q.Id = p.Id; q.Name = p.Name; q.X = b.X; q.Z = b.Z; q.Yaw = b.Yaw; q.Speed = b.Speed;
                q.Health = p.Health / 100; q.Down = !p.IsUp; q.Safe = Map.IsSanctuary(b.X, b.Z);
                q.Light = p.LanternLit ? 0.7 : FireNear(b.X, b.Z, 8) != null ? 0.8 : 0;
                q.Crouched = (p.Held & Buttons.Crouch) != 0;
                q.Apart = DistanceToCompanion(p);
                _prey.Add(q);
            }
            foreach (Prey q in _prey) q.Party = _prey.Count;
        }

        private double DistanceToCompanion(ServerPlayer p)
        {
            double nearest = double.PositiveInfinity;
            foreach (ServerPlayer q in _players) if (q != p && q.IsHere && q.IsUp) nearest = Math.Min(nearest, p.DistanceTo(q.Body.X, q.Body.Z));
            return nearest;
        }

        private void StepBeasts()
        {
            foreach (Beast b in _beasts)
            {
                if (b.Asleep) continue;
                double near = double.PositiveInfinity;
                foreach (Prey p in _prey) near = Math.Min(near, b.DistanceTo(p));
                if (near > ActiveDistance && b.Target == 0)
                {
                    if (Clock.Phase == DayPhase.Day) { b.Asleep = true; b.Hidden = true; }
                    else if (TickCount % DriftEvery == b.Id % DriftEvery) b.Drift(Dt * DriftEvery);
                    continue;
                }
                b.States.Tick(Dt);
                SpringTripwires(b);
                if (b.Kind == CreatureKind.Hound && b.Speed > 1 && near < 40 && _random.Next() < Dt * 0.06) PlaySound("branch", b.X, b.Y, b.Z, 0.7);
            }
        }

        private void SpringTripwires(Beast b)
        {
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind != EntityKind.Tripwire || t.Sprung || GameMath.Distance(t.X, t.Z, b.X, b.Z) >= 1.7) continue;
                t.Sprung = true; t.Since = Now; t.Until = Now + 4;
                PlaySound("branch", t.X, t.Y, t.Z, 1);
                PlaySound("bell", t.X, t.Y, t.Z, 0.25);
                ServerPlayer? owner = FindPlayer(t.Owner);
                if (owner != null) Toast(owner, "Bells, out in the dark.");
            }
        }
    }
}

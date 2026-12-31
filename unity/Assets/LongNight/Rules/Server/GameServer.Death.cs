#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Falling, dying for good, and the arrival of somebody new.
    public sealed partial class GameServer
    {
        private readonly Charms _charms;
        private readonly List<Grave> _graves = new List<Grave>();
        /// <summary>How each character ended, by their token, so that it opens nothing any more.</summary>
        private readonly Dictionary<string, DeathReport> _ended = new Dictionary<string, DeathReport>();
        /// <summary>Newcomers who are kept back until a fight is over.</summary>
        private readonly List<ClientConnection> _newcomers = new List<ClientConnection>();

        private void Fall(ServerPlayer p)
        {
            Body b = p.Body;
            p.Health = 0; p.DownSince = Now; p.TimesFallen++; p.LanternLit = false; p.FarTrader = 0; p.Owed.Forfeit();
            p.Soothing = p.Herb = p.ShadowTook = 0; p.IsSpent = false; b.Aura = AuraKind.Mending;
            DropHook(p); b.Riposte = 0;
            b.Begin(ActionId.Down);
            b.VelocityX = b.VelocityZ = 0;
            Tell(new DeathEvent(p.Id));
            ToastAll($"{p.Name} has fallen.", p);
            _charms.HasFallen(p);
            // Written down at once, so that closing the game does not undo it.
            Save(p); SaveWorld();
        }

        /// <summary>Seconds that the fallen have left. Without anybody who could come, there is nothing to wait for.</summary>
        private double TimeLeft(ServerPlayer p)
        {
            bool hasHelp = false;
            foreach (ServerPlayer q in _players) hasHelp |= q != p && q.IsHere && q.IsUp;
            double patience = Math.Max(Dying.LeastTime, Survival.BleedOut - Dying.LessTime * Math.Max(0, p.TimesFallen - 1));
            return (hasHelp ? patience : Dying.Alone) - (Now - p.DownSince);
        }

        /// <summary>The end of a character. Everything that they were and carried is gone, and a grave stays.</summary>
        private void Die(ServerPlayer p)
        {
            Body b = p.Body;
            var report = new DeathReport
            {
                Name = p.Name, Calling = p.CallingId, Dawns = p.Dawns, Day = Clock.Day, Killer = p.Foe, Blow = p.FoeBlow, Place = PlaceNear(b.X, b.Z),
                Coin = p.Pack[ItemId.Coin], Trophies = p.Charm.Owned,
            };
            Bury(new Grave(report, b.X, b.Z, b.Yaw));
            _ended[p.Token] = report;
            _players.Remove(p);
            _persistence?.SaveCharacter(p.Token, new CharacterSave { Name = p.Name, Health = 0, Calling = p.CallingId, Death = report });
            SaveWorld();
            ToastAll($"{p.Name} is dead.{(report.KillerName == null ? "" : $" {report.KillerName} took them.")}");
            ClientConnection? from = p.Connection;
            if (from == null) return;
            // The same connection may join again, as somebody new.
            from.Player = null; p.Connection = null;
            from.Link.Send(new DeadMessage(report));
        }

        private string PlaceNear(double x, double z)
        {
            Landmark? nearest = null;
            double least = 400;
            foreach (Landmark l in Map.Landmarks)
            {
                double d = GameMath.Distance(l.X, l.Z, x, z);
                if (d < least && l.Name != "Old campsite") { least = d; nearest = l; }
            }
            return nearest?.Name ?? "the Abbey Road";
        }

        private void Bury(Grave grave)
        {
            _graves.Add(grave);
            Thing stone = Place(EntityKind.Grave, grave.X, grave.Z);
            stone.Yaw = grave.Yaw; stone.Grave = grave;
            if (_graves.Count <= Dying.MostGraves) return;
            for (int i = 0; i < _things.Count; i++) if (_things[i].Grave == _graves[0]) _things.Remove(_things[i].Id);
            _graves.RemoveAt(0);
        }

        /// <summary>
        /// Where somebody new joins a company that is out on the road: a little behind the last of them, and never close
        /// to anybody or to anything that hunts. Null means that they start in Gravehaven.
        /// </summary>
        private RoadPoint? FindArrival()
        {
            Road road = Map.Terrain.Road;
            double last = double.PositiveInfinity;
            foreach (ServerPlayer p in _players)
                if (p.IsUp && Map.RegionAt(p.Body.X, p.Body.Z) != Region.Gravehaven && road.TryNearest(p.Body.X, p.Body.Z, out RoadHit at)) last = Math.Min(last, at.Along);
            if (double.IsPositiveInfinity(last)) return null;
            for (int i = 0; i < 60; i++)
            {
                double along = last - _huntRandom.Range(Dying.ArriveFrom + 2, Dying.ArriveTo);
                RoadPoint q = road.At(along);
                if (along < 0 || Map.RegionAt(q.X, q.Z) == Region.Gravehaven || IsAnyoneWithin(q.X, q.Z, Dying.ArriveFrom) || Physics.IsBlocked(q.X, q.Z, 0.6)) continue;
                return q;
            }
            return null;
        }

        /// <summary>Nobody walks into the middle of a fight. True when a newcomer has to wait for the end of one.</summary>
        private bool MustWait(ClientConnection from, PendingJoin join)
        {
            if (!IsCompanyFighting()) return false;
            from.Joining = join;
            _newcomers.Add(from);
            from.Link.Send(new WaitMessage("Your company is fighting for its life. You will reach them when it is over."));
            return true;
        }

        private double _keptSince;

        private bool IsCompanyFighting()
        {
            if (Director.Awake != null && Director.Awake.HasMet) return true;
            foreach (ServerPlayer p in _players) if (p.IsHere && IsPackPressing(p.Body.X, p.Body.Z, 60)) return true;
            return false;
        }

        private void LetNewcomersIn()
        {
            // Packs come again and again, so nobody waits for the end of them for longer than this.
            if (_newcomers.Count == 0) { _keptSince = Now; return; }
            if (IsCompanyFighting() && (Director.Awake != null || Now - _keptSince < 40)) return;
            ClientConnection[] waiting = _newcomers.ToArray();
            _newcomers.Clear();
            foreach (ClientConnection from in waiting)
            {
                if (from.IsClosed || from.Joining == null) continue;
                PendingJoin join = from.Joining;
                from.Joining = null;
                Admit(from, join.Name, join.Token, join.Calling, null);
            }
        }

        /// <summary>At rest is inside walls, or by a lit fire with nothing near.</summary>
        private bool IsAtRest(ServerPlayer p)
        {
            Body b = p.Body;
            return p.IsUp && (Map.IsSanctuary(b.X, b.Z) || (FireNear(b.X, b.Z, 5) != null && !IsBeastWithin(b.X, b.Z, 80) && !IsPackWithin(b.X, b.Z, 40)));
        }
    }
}

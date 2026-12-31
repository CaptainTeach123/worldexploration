#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>What the player wants at this moment, in the space of the rules.</summary>
    public struct Intent
    {
        public double MoveX, MoveZ, Yaw;
        public Buttons Buttons;
    }

    /// <summary>
    /// One visit to a world: prediction for the player, interpolation for everybody else, and the news from the server.
    /// It knows nothing of the engine. Call it from one thread, once a frame.
    /// </summary>
    public sealed class ClientSession : IDisposable
    {
        private const double Dt = Simulation.Step;
        /// <summary>Corrections beyond this are shown at once, such as when somebody is carried elsewhere.</summary>
        private const double Teleport = 3;
        /// <summary>
        /// Foes nearer than the first distance are drawn where they are when the player's next command is used, and beyond
        /// the second in the past like everybody else. Otherwise one would be pushed by something that seems to stand half
        /// a metre away.
        /// </summary>
        private const double DrawnNow = 3.6, DrawnThen = 5.6;

        private IServerLink _link;
        private readonly IPhysics _physics;
        private readonly Playback _playback;
        private readonly Dictionary<int, Remote> _remotes = new Dictionary<int, Remote>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<GroundPoint> _focus = new List<GroundPoint> { default };
        private Prediction? _prediction;
        /// <summary>The body one step ago, and where it was a step before that.</summary>
        private Body _before = new Body();
        private DrawnPose _earlier;
        private readonly Crowd _foretold = new Crowd();
        /// <summary>Time that still has to be stepped. Below zero after a step that was taken early.</summary>
        private double _accumulated;
        private double _offX, _offY, _offZ, _now, _snapshotAt, _drawnYaw, _actTime;
        private ActionId _act;
        private long _sequence;
        /// <summary>Spells and changes of aura sent on this visit.</summary>
        private int _asked;
        private bool _gateOpen = true, _toldEnded;

        /// <param name="physics">Must be of the same kind as the server's, with a map of its own.</param>
        public ClientSession(IServerLink link, WorldMap map, IPhysics physics) { _link = link; Map = map; _physics = physics; _playback = new Playback(link is NetClient ? Simulation.InterpolationDelayMs : Simulation.LocalDelayMs); }

        /// <summary>Asked once for every step of the simulation.</summary>
        public Func<Intent> Controls { get; set; } = () => default;

        /// <summary>
        /// Asked once a frame: whether the player has just pressed something that the next step would act on. That step is
        /// then taken in this very frame, and the one after it later, so that no more steps are taken than time allows.
        /// </summary>
        public Func<bool> IsUrgent { get; set; } = () => false;

        public event Action<GameEvent>? Happened;
        /// <summary>The token to keep for the next visit.</summary>
        public event Action<string>? Joined;
        public event Action<string>? Refused;
        public event Action<string>? Closed;
        /// <summary>The character is gone for good. <see cref="Join"/> may be called again without a token.</summary>
        public event Action<DeathReport>? Died;
        /// <summary>The company is in a fight, so a newcomer has to wait. A welcome follows by itself.</summary>
        public event Action<string>? Waiting;
        public event Action<Remote>? Left;

        public WorldMap Map { get; }
        public IPhysics Physics => _physics;
        public int Id { get; private set; }
        public DayCycle Cycle { get; private set; } = DayCycle.Default;
        /// <summary>Folklore learned so far, in the order in which it was learned.</summary>
        public List<Lesson> Lessons { get; } = new List<Lesson>();
        public SnapshotMessage? Snapshot { get; private set; }
        /// <summary>
        /// Lamps, doors, shutters, windows, smoke, stalls and shops of the town, by the numbers of <see cref="TownPlan"/>.
        /// Null until the player has been near enough to see it. It stays as it was last seen from further away.
        /// </summary>
        public TownState? Town { get; private set; }
        /// <summary>From the server, for <see cref="Wilds"/>.</summary>
        public uint WildSeed { get; private set; }
        public Dictionary<int, Remote> Remotes => _remotes;
        /// <summary>The predicted body. Null until the first snapshot.</summary>
        public Body? Body => _prediction?.Body;
        public Prediction? Prediction => _prediction;
        /// <summary>Where to draw the player.</summary>
        public DrawnPose View { get; private set; }
        /// <summary>
        /// Seconds since the player's own act began, for the picture. It runs with every frame, while the simulation moves in
        /// steps, and is ahead of it by a frame when the act begins: that is when the picture will be seen.
        /// </summary>
        public double ActTime => _actTime;
        /// <summary>Server time of what is drawn, in milliseconds.</summary>
        public double DrawnTime { get; private set; }
        /// <summary>Seconds since the newest snapshot came in, and no more than a few of them are usually apart.</summary>
        public double SinceSnapshot => Math.Min(0.25, Math.Max(0, _now - _snapshotAt));
        /// <summary>Round trip in milliseconds. Zero in the same process.</summary>
        public double Ping => _link is NetClient net ? net.RoundTrip * 1000 : 0;
        /// <summary>True from the end of a character until the next one is welcomed.</summary>
        public bool IsDead { get; private set; }

        public void Join(string name, string? token, CallingId? calling)
        {
            _sequence = 0; _asked = 0; _prediction = null; _toldEnded = false;
            _link.Send(new JoinMessage(Protocol.Version, name, token, calling));
        }

        /// <summary>Goes on over a new line after the old one was lost.</summary>
        public void Continue(IServerLink link, string name, string? token, CallingId? calling)
        {
            _link.Dispose();
            _link = link;
            Join(name, token, calling);
        }

        /// <summary>A spell, a change of aura or a shot of the hook is also begun in the predicted body, unless the server is sure to refuse it.</summary>
        public void Send(ClientMessage message)
        {
            if (!_link.IsOpen) return;
            // As exact as a command, so that both ends run the same numbers.
            if (message is HookMessage shot) message = new HookMessage(GameMath.RoundTo(GameMath.WrapAngle(shot.Yaw), 1000));
            if (message is CastMessage || message is AuraMessage || message is HookMessage) { _asked++; Foretell(message); }
            _link.Send(message);
        }

        private void Foretell(ClientMessage message)
        {
            if (_prediction == null || Snapshot == null || Snapshot.Self.Health <= 0) return;
            Body b = _prediction.Body;
            if (message is CastMessage cast)
            {
                if (WhyNotCast(cast.Target) != null) return;
                Patient q = PatientOf(cast.Target)!.Value;
                _prediction.Begin(_asked, _sequence, ActionId.Cast, q.IsHerself ? b.Yaw : GameMath.Heading(q.X - b.X, q.Z - b.Z));
            }
            else if (message is HookMessage hook) { if (WhyNotHook() == null) _prediction.Begin(_asked, _sequence, ActionId.Hook, hook.Yaw); }
            else if (message is AuraMessage aura && WhyNotTurn(aura.To) == null) _prediction.Begin(_asked, _sequence, Healer.ActOf(aura.To), b.Yaw);
        }

        /// <summary>What stops a Professor's spell from healing this player, as far as can be known here. Null when nothing does.</summary>
        public string? WhyNotCast(int target)
        {
            if (_prediction == null || Snapshot == null) return "";
            SelfState self = Snapshot.Self;
            return Healer.WhyNotCast(_prediction.Body, self.Mana, self.SpellWait - SinceSnapshot, PatientOf(target), _physics);
        }

        /// <summary>Whether nothing stops it. This makes no words, so it may be asked in every frame.</summary>
        public bool CanCast(int target)
        {
            if (_prediction == null || Snapshot == null) return false;
            SelfState self = Snapshot.Self;
            return Healer.CanCast(_prediction.Body, self.Mana, self.SpellWait - SinceSnapshot, PatientOf(target), _physics);
        }

        /// <summary>What stops a Professor from changing her aura, or null when nothing does.</summary>
        public string? WhyNotTurn(AuraKind to)
        {
            if (_prediction == null || Snapshot == null) return "";
            return Healer.WhyNotTurn(_prediction.Body, to, Snapshot.Self.Health, Snapshot.Self.AuraWait - SinceSnapshot);
        }

        /// <summary>What stops a Veteran from shooting his hook, or null when nothing does.</summary>
        public string? WhyNotHook()
        {
            if (_prediction == null || Snapshot == null) return "";
            return Grapple.WhyNot(_prediction.Body, Snapshot.Self.SpellWait - SinceSnapshot);
        }

        private Patient? PatientOf(int target)
        {
            if (target == Id) return new Patient { IsHerself = true, Health = Snapshot!.Self.Health / Snapshot.Self.MaxHealth };
            // The newest place, because that is where the server looks.
            if (!_remotes.TryGetValue(target, out Remote? r) || r.State.Kind != EntityKind.Player) return null;
            EntityState e = r.State;
            return new Patient { Name = e.Name ?? "", X = e.X, Y = e.Y, Z = e.Z, Health = e.Health ?? 0 };
        }

        /// <param name="now">Local time in seconds. It must never run backwards.</param>
        /// <param name="dt">Seconds since the last call, limited by the caller after a long stop.</param>
        public void Update(double now, double dt)
        {
            double real = Math.Min(1, now - _now);
            _now = now;
            while (_link.TryReceive(out ServerMessage message)) Receive(message);
            if (!_link.IsOpen && !_toldEnded) { _toldEnded = true; Closed?.Invoke(_link.Problem ?? "The connection has ended."); }
            if (_prediction == null) { if (IsDead) DrawOthers(real); return; }

            _accumulated = Math.Min(_accumulated + dt, Dt * 5);
            if (_accumulated < Dt && _accumulated >= 0 && dt > 0 && IsUrgent()) { _accumulated -= Dt; Step(); }
            while (_accumulated >= Dt) { _accumulated -= Dt; Step(); }
            _focus[0] = new GroundPoint(_prediction.Body.X, _prediction.Body.Z);
            _physics.Focus(_focus, 1);
            DrawSelf(dt);
            DrawOthers(real);
        }

        private void Clear()
        {
            foreach (KeyValuePair<int, Remote> r in _remotes) Left?.Invoke(r.Value);
            _remotes.Clear();
        }

        private void Step()
        {
            if (Snapshot!.Self.Health <= 0) return;
            Intent want = Controls();
            // Rounded before use, so that both ends run exactly the same numbers and fewer bytes travel.
            var command = new InputCommand(++_sequence, GameMath.RoundTo(want.MoveX, 1000), GameMath.RoundTo(want.MoveZ, 1000),
                GameMath.RoundTo(GameMath.WrapAngle(want.Yaw), 1000), want.Buttons);
            _earlier = new DrawnPose(_before.X, _before.Y, _before.Z, _before.Yaw);
            _before = _prediction!.Body.Copy();
            _prediction.Apply(command);
            Send(new InputMessage(command));
        }

        // --- News ---

        private void Receive(ServerMessage message)
        {
            switch (message)
            {
                case SnapshotMessage m: Take(m); break;
                case EventsMessage m: for (int i = 0; i < m.Events.Count; i++) Tell(m.Events[i]); break;
                case WelcomeMessage m:
                    Id = m.Id; Cycle = m.Cycle; WildSeed = m.Wild; Lessons.Clear(); Lessons.AddRange(m.Journal.Lessons); _sequence = 0; _asked = 0; _prediction = null; IsDead = false; Clear();
                    Joined?.Invoke(m.Token);
                    break;
                case TownMessage m: Town = m.State; _physics.SetShops(m.State.Shops.ToBits()); break;
                case RefusedMessage m: Refused?.Invoke(m.Reason); break;
                case WaitMessage m: Waiting?.Invoke(m.Reason); break;
                case DeadMessage m: _prediction = null; IsDead = true; Died?.Invoke(m.Report); break;
            }
        }

        private void Tell(GameEvent e)
        {
            if (e is LoreEvent lore && lore.To == Id) Lessons.Add(lore.Lesson);
            Happened?.Invoke(e);
        }

        private void Take(SnapshotMessage m)
        {
            double passed = Snapshot == null ? 0 : (m.TimeMs - Snapshot.TimeMs) / 1000.0;
            Snapshot = m;
            _snapshotAt = _now;
            _playback.Arrived(m.TimeMs, _now * 1000);
            if (m.World.GateOpen != _gateOpen) { _gateOpen = m.World.GateOpen; _physics.SetGate(_gateOpen); }
            TakeSelf(m, passed);
            for (int i = 0; i < m.Entities.Count; i++) TakeOther(m.Entities[i], m);
            _gone.Clear();
            foreach (KeyValuePair<int, Remote> r in _remotes) if (r.Value.SeenAt != m.Tick) _gone.Add(r.Key);
            foreach (int id in _gone) { Remote r = _remotes[id]; _remotes.Remove(id); Left?.Invoke(r); }
        }

        private void TakeSelf(SnapshotMessage m, double passed)
        {
            // The message may be kept by others, so its body is never stepped.
            Body truth = m.Self.Body.Copy();
            if (_prediction == null)
            {
                _focus[0] = new GroundPoint(truth.X, truth.Z);
                _physics.Focus(_focus);
                _prediction = new Prediction(_physics, truth);
                _prediction.Throng.Begin(m, _remotes, 0);
                Stand(truth);
                _offX = _offY = _offZ = 0;
                View = new DrawnPose(truth.X, truth.Y, truth.Z, truth.Yaw);
                _drawnYaw = truth.Yaw;
                return;
            }
            if (m.Self.Health <= 0) { _prediction.Accept(truth); Stand(truth); return; }
            Body had = _prediction.Body;
            if (GameMath.Distance(truth.X, truth.Z, had.X, had.Z) > 12) { _focus[0] = new GroundPoint(truth.X, truth.Z); _physics.Focus(_focus); }
            Crowd ahead = _prediction.Throng.Ahead;
            _foretold.CopyFrom(ahead);
            _prediction.Throng.Begin(m, _remotes, passed);
            _prediction.Reconcile(truth, m.Self.Acknowledged, m.Self.Answered);
            for (int i = 0; i < ahead.Count; i++)
                for (int k = 0; k < _foretold.Count; k++)
                    if (_foretold[k].Id == ahead[i].Id && _remotes.TryGetValue(ahead[i].Id, out Remote? r)) { r.OffX += _foretold[k].X - ahead[i].X; r.OffZ += _foretold[k].Z - ahead[i].Z; }
            Body now = _prediction.Body;
            if (_prediction.Error < Teleport) { _offX += had.X - now.X; _offY += had.Y - now.Y; _offZ += had.Z - now.Z; }
            else { _offX = _offY = _offZ = 0; Stand(now); }
        }

        /// <summary>Nothing is drawn between here and where they were before.</summary>
        private void Stand(Body b) { _before = b.Copy(); _earlier = new DrawnPose(b.X, b.Y, b.Z, b.Yaw); }

        private void TakeOther(in EntityState e, SnapshotMessage m)
        {
            bool isNew = !_remotes.TryGetValue(e.Id, out Remote? r);
            if (isNew) _remotes[e.Id] = r = new Remote(e.Id) { Pose = new DrawnPose(e.X, e.Y, e.Z, e.Yaw) };
            // An act that begins again under the same name is told by its time running backwards.
            if (isNew || r!.State.Animation != e.Animation || e.AnimationTime < _now - r.ActBegan - 0.35) r!.ActBegan = _now - e.AnimationTime;
            r.State = e; r.SeenAt = m.Tick;
            r.Track.Add(m.TimeMs, new DrawnPose(e.X, e.Y, e.Z, e.Yaw));
        }

        // --- What is drawn ---

        private void DrawSelf(double dt)
        {
            Body p = _prediction!.Body, b = _before;
            double fade = Math.Exp(-dt * 12), t = _accumulated / Dt;
            _offX *= fade; _offY *= fade; _offZ *= fade;
            var now = new DrawnPose(p.X, p.Y, p.Z, p.Yaw);
            var before = new DrawnPose(b.X, b.Y, b.Z, b.Yaw);
            DrawnPose at = GameMath.Distance(p.X, p.Z, b.X, b.Z) > 2 ? now : t < 0 ? DrawnPose.Between(_earlier, before, 1 + t) : DrawnPose.Between(before, now, t);
            double y = at.Y + _offY;
            // Steps and kerbs are smoothed, falls and leaps are not.
            double drawnY = Math.Abs(View.Y - p.Y) > 2 ? y : View.Y + (y - View.Y) * (1 - Math.Exp(-22 * dt));
            // A blow is aimed when it begins, and the body turns into it at once.
            bool strikes = Weapons.Get(p.Weapon).AttackFor(p.Action) != null;
            _drawnYaw = GameMath.DampAngle(_drawnYaw, strikes ? p.Yaw : at.Yaw, strikes ? 45 : 24, dt);
            View = new DrawnPose(at.X + _offX, drawnY, at.Z + _offZ, _drawnYaw);
            RunAct(p, dt);
        }

        private void RunAct(Body p, double dt)
        {
            double truth = p.ActionTime + _accumulated;
            if (p.Action != _act || truth < _actTime - 0.15) { _act = p.Action; _actTime = Math.Max(truth, dt); return; }
            // Back to the time of the simulation gently, long before a blow lands.
            _actTime += dt;
            double off = truth - _actTime;
            _actTime = Math.Abs(off) > 0.15 ? Math.Max(0, truth) : _actTime + GameMath.Clamp(off, -0.3 * dt, 0.5 * dt);
        }

        /// <summary>Milliseconds from one snapshot to the next.</summary>
        private const double TownsfolkLater = 1000.0 * Simulation.SnapshotEvery / Simulation.TickRate;

        private void DrawOthers(double real)
        {
            DrawnTime = _playback.Advance(_now * 1000);
            double k = 1 - Math.Exp(-real * 16);
            _solidity = _prediction == null || _prediction.Body.Action == ActionId.Dodge ? 0 : Math.Min(1, _solidity + real * 5);
            foreach (KeyValuePair<int, Remote> pair in _remotes)
            {
                Remote r = pair.Value;
                // Nobody fights the townsfolk, so they may be drawn a snapshot later than others, and walk in curves.
                DrawnPose was = r.Pose, now = r.State.Kind == EntityKind.Npc ? r.Track.Along(DrawnTime - TownsfolkLater) : r.Track.At(DrawnTime);
                now = Nearer(r, now, real);
                r.Pose = now;
                if (real <= 0) continue;
                double vx = (now.X - was.X) / real, vz = (now.Z - was.Z) / real;
                if (vx * vx + vz * vz > 900 || r.IsNew) { r.VelocityX = r.VelocityZ = 0; r.IsNew = false; continue; }
                r.VelocityX += (vx - r.VelocityX) * k; r.VelocityZ += (vz - r.VelocityZ) * k;
            }
        }

        /// <summary>A foe beside the player, drawn at the time of the player.</summary>
        private DrawnPose Nearer(Remote r, DrawnPose then, double dt)
        {
            double fade = Math.Exp(-dt * 12);
            r.OffX *= fade; r.OffZ *= fade;
            if (_prediction == null || (r.Nearness == 0 && !Throng.IsSolid(r.State))) return then;
            Crowd ahead = _prediction.Throng.Ahead;
            int at = -1;
            for (int i = 0; i < ahead.Count && at < 0; i++) if (ahead[i].Id == r.Id) at = i;
            double wanted = at < 0 ? 0 : 1 - GameMath.SmoothStep(DrawnNow, DrawnThen, GameMath.Distance(ahead[at].X, ahead[at].Z, _prediction.Body.X, _prediction.Body.Z));
            r.Nearness += GameMath.Clamp(wanted - r.Nearness, -5 * dt, 5 * dt);
            if (at < 0 || r.Nearness <= 0) return then;
            // The crowd stands at the end of the last step, and the picture is on its way to the next.
            double t = _accumulated - Dt, x = ahead[at].X + ahead[at].VelocityX * t + r.OffX, z = ahead[at].Z + ahead[at].VelocityZ * t + r.OffZ, k = r.Nearness;
            if (GameMath.Distance(x, z, then.X, then.Z) > 3) return then;
            x = GameMath.Lerp(then.X, x, k); z = GameMath.Lerp(then.Z, z, k);
            if (ahead[at].IsSmall) KeepOut(ref x, ref z, (ahead[at].Radius + Moving.Radius - 0.04) * _solidity, r.Id);
            return new DrawnPose(x, then.Y, z, then.Yaw);
        }

        /// <summary>
        /// Moves a small one out of the circle in which the player is drawn. Over a slow line the two are foretold a little
        /// apart from what the server says, and it would stand in the player for some frames. It changes only the picture.
        /// </summary>
        private void KeepOut(ref double x, ref double z, double wanted, int id)
        {
            double dx = x - View.X, dz = z - View.Z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d >= wanted) return;
            if (d < 1e-3) { dx = Math.Sin(id); dz = Math.Cos(id); d = 1; }
            x = View.X + dx / d * wanted; z = View.Z + dz / d * wanted;
        }

        /// <summary>1, and 0 in a dodge, which goes through bodies on purpose. It comes back a little later, so that nobody is moved in a jump.</summary>
        private double _solidity = 1;

        public void Dispose() => _link.Dispose();
    }
}

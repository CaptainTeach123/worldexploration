#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Everybody and everything that the server tells of, as it stands in the scene.</summary>
    internal sealed class Stage : IDisposable
    {
        private readonly Dictionary<int, Actor> _actors = new Dictionary<int, Actor>();
        private readonly Dictionary<int, Prop> _props = new Dictionary<int, Prop>();
        /// <summary>Beasts that were slain and still have to fall, with the time that has passed since.</summary>
        private readonly List<Fallen> _fallen = new List<Fallen>();
        /// <summary>Slain, and still to be taken away by the server. Several may fall in the same moment.</summary>
        private readonly HashSet<int> _slain = new HashSet<int>();
        /// <summary>How each of the slain demons dies, and how the last of each kind did.</summary>
        private readonly Dictionary<int, string> _deaths = new Dictionary<int, string>();
        private readonly int[] _lastDeath = new int[3];
        /// <summary>Only for Professors, and the player's own under the number 0.</summary>
        private readonly Dictionary<int, Shade> _shades = new Dictionary<int, Shade>();
        private readonly ICharacterFactory _factory;
        private readonly Transform _root;
        private readonly PlayAssets _assets;
        private readonly OverheadCamera _camera;

        public Stage(Transform parent, PlayAssets assets, IWorldView world, ICharacterFactory factory, SoundBoard sound, OverheadCamera camera, Specks specks)
        {
            _root = new GameObject("Stage").transform;
            _root.SetParent(parent, false);
            _assets = assets; World = world; _factory = factory; Sound = sound; _camera = camera; Specks = specks;
        }

        public IWorldView World { get; }
        public SoundBoard Sound { get; }
        public Specks Specks { get; }
        public Transform Root => _root;
        public Vector3 Ear { get; private set; }
        public float Wetness { get; private set; }
        public Actor? Self { get; private set; }
        /// <summary>The player knows a healing herb when she sees one.</summary>
        public bool KnowsHerbs { get; private set; }
        /// <summary>Tells who of the townsfolk looks up, and what the weather does to their backs.</summary>
        public Streets? Streets { get; set; }
        private StreetSounds? _streetSounds;

        private readonly Facing _facing = new Facing();
        private string _pastime = "";
        private float _pastimeLeft, _pastimeAge;

        /// <summary>Shows the player at some small work that the simulation does not know, until it is done or they move.</summary>
        public void Busy(string act, float seconds) { _pastime = act; _pastimeLeft = seconds; _pastimeAge = 0; }

        /// <summary>What the hands do while the body only stands.</summary>
        private string Pastime(SelfState self, Body b, float dt)
        {
            if (self.Cooking != null && b.Speed < 0.4) { if (_pastime != "cook") Busy("cook", 1); _pastimeLeft = 0.3f; }
            if (self.IsResting) { if (_pastime != "kneel") Busy("kneel", 1); _pastimeLeft = 0.3f; }
            _pastimeLeft -= dt; _pastimeAge += dt;
            if (_pastimeLeft > 0 && b.Speed < 0.6) return _pastime;
            _pastime = ""; _pastimeLeft = 0;
            return "";
        }

        private float ShadeOf(int key, string act, double time, AuraKind? aura, float dt)
        {
            if (aura == null) return 0;
            if (!_shades.TryGetValue(key, out Shade? s)) _shades[key] = s = new Shade();
            return (float)s.Step(act, time, aura, dt);
        }

        public Actor? Find(int id, int selfId) => id == selfId ? Self : _actors.TryGetValue(id, out Actor? a) ? a : null;

        /// <summary>Shakes the view by how near something is.</summary>
        public void Shake(Vector3 at, float strength, float reach)
        {
            float k = 1 - Vector3.Distance(at, Ear) / reach;
            if (k > 0) _camera.Shake(strength * k);
        }

        /// <param name="aim">Where the player aims, as a yaw of the rules.</param>
        public void Step(ClientSession session, double now, double aim, bool isAlert, float dt)
        {
            SnapshotMessage? snapshot = session.Snapshot;
            if (snapshot == null) return;
            Ear = Space.Point(session.View) + Vector3.up * 1.6f;
            Wetness = (float)snapshot.World.Wetness;
            _isRaining = snapshot.World.Weather == Weather.Rain || snapshot.World.Weather == Weather.Storm;
            if (session.Body != null) StepSelf(session, snapshot.Self, aim, isAlert, dt);
            foreach (KeyValuePair<int, Remote> pair in session.Remotes)
            {
                Remote r = pair.Value;
                if (IsActor(r.State.Kind)) StepActor(session, r, now, isAlert, dt); else if (r.State.Kind != EntityKind.Hook) StepProp(r, dt);
            }
            StepFallen(dt);
        }

        private sealed class Fallen { public Actor Actor = null!; public ActorFrame Frame; public float Age; public bool IsFiend, ByShadow; public Vector3 Slide; }

        /// <summary>A demon has been slain, and dies by what killed it.</summary>
        public void Fell(FellEvent e, ClientSession session)
        {
            if (!_actors.TryGetValue(e.Id, out Actor? a)) return;
            Remote? r = session.Remotes.TryGetValue(e.Id, out Remote? found) ? found : null;
            double speed = r == null ? 0 : System.Math.Sqrt(r.VelocityX * r.VelocityX + r.VelocityZ * r.VelocityZ);
            _slain.Add(e.Id); if (e.How == HarmKind.Shadow) _drunk.Add(e.Id);
            TurnHeads(a.Position, 1.1f);
            Actor? by = Find(e.By, session.Id);
            Vector3 away = by == null ? Vector3.zero : a.Position - by.Position; away.y = 0;
            double from = r == null || by == null ? 0 : GameMath.Heading(session.Id == e.By ? session.View.X - r.Pose.X : UnitySpace.X(by.Position.x) - r.Pose.X, session.Id == e.By ? session.View.Z - r.Pose.Z : by.Position.z - r.Pose.Z) - r.Pose.Yaw;
            _deaths[e.Id] = FiendShow.DeathOf(e.Kind, e.IsHeavy, speed, from, _lastDeath[(int)e.Kind], UnityEngine.Random.Range(0, 1000), out _lastDeath[(int)e.Kind]);
            _pushed[e.Id] = (away.sqrMagnitude > 0.01f ? away.normalized * (e.IsHeavy ? 5.5f : 1.6f) : Vector3.zero) + (r == null ? Vector3.zero : Space.Point(r.VelocityX, 0, r.VelocityZ) * 0.6f);
        }
        /// <summary>Slain by the shadow of a Professor, who drinks what they are made of.</summary>
        private readonly HashSet<int> _drunk = new HashSet<int>();
        private Vector3 _seenAt; private float _seenUntil = -1;

        /// <summary>One of theirs is thrown or slain, and for a moment those near it look there and not at their prey.</summary>
        public void TurnHeads(Vector3 at, float seconds) { _seenAt = at; _seenUntil = Time.time + seconds; }

        private readonly Dictionary<int, Vector3> _pushed = new Dictionary<int, Vector3>();

        /// <summary>This one will not vanish when the server takes it away: it falls first.</summary>
        public void Slay(int id) { if (_actors.ContainsKey(id)) _slain.Add(id); }

        private void StepFallen(float dt)
        {
            for (int i = _fallen.Count - 1; i >= 0; i--)
            {
                Fallen f = _fallen[i];
                f.Age += dt;
                f.Frame.actTime = f.Age;
                if (f.IsFiend) { if (StepFiend(f, dt)) continue; f.Actor.Dispose(); _fallen.RemoveAt(i); continue; }
                // After it has lain for a while the ground takes it back.
                if (f.Age > 7) f.Frame.position += Vector3.down * dt * 0.6f;
                f.Actor.Show(f.Frame, this, dt);
                if (f.Age < 9 && UnityEngine.Random.value < dt * 26) Specks.Throw(Speck.Dust, f.Frame.position + Vector3.up * 0.8f, Vector3.up * 0.8f, 0.4f, 1, 0.8f, 2.8f, 1.3f);
                if (f.Age < 12) continue;
                f.Actor.Dispose();
                _fallen.RemoveAt(i);
            }
        }

        /// <summary>Seconds for which a slain demon lies there, and until nothing is left of it.</summary>
        private const float FiendLies = 2.8f, FiendGone = 4.2f;

        /// <summary>It slides on by what threw it, lies for a while, and goes into what it was made of. False when it is over.</summary>
        private bool StepFiend(Fallen f, float dt)
        {
            Vector3 to = f.Frame.position + f.Slide * dt; float ground = World.Surface(to, out _);
            if (Mathf.Abs(ground - f.Frame.position.y) < 0.6f) { to.y = ground; f.Frame.position = to; }
            f.Slide *= Mathf.Exp(-dt * 5);
            // Whom the shadow has drunk does not lie there: it runs out of its shape at once.
            float lies = f.ByShadow ? 0.7f : FiendLies, gone = lies + FiendGone - FiendLies;
            if (f.Age > lies) f.Frame.position += Vector3.down * dt * 0.28f;
            f.Actor.Show(f.Frame, this, dt);
            f.Actor.Veil(f.Age < gone - 0.15f, f.Age < 0.35f && UnityEngine.Random.value < 0.6f);
            bool shade = f.Actor.Kind == EntityKind.Murmur;
            float wanted = dt * (f.Age > lies ? 34 : f.ByShadow ? 40 : shade ? 12 : 0);
            for (; wanted > UnityEngine.Random.value; wanted--)
                { bool isSpark = f.ByShadow && UnityEngine.Random.value < 0.6f; Specks.Throw(isSpark ? Speck.Violet : shade || f.ByShadow ? Speck.Gloom : f.Actor.Kind == EntityKind.Reeve ? Speck.Leaf : Speck.Dust, f.Actor.Inside(UnityEngine.Random.value), Vector3.up * 0.6f, 0.35f, 1, isSpark ? 0.05f : shade ? 0.5f : f.Actor.Kind == EntityKind.Reeve ? 0.1f : 0.32f, 1.3f, 0.25f); }
            return f.Age < gone;
        }

        /// <summary>Whose hooks are out. Set by <see cref="Chains"/>, a frame behind.</summary>
        public HashSet<int> HooksOut { get; } = new HashSet<int>();
        /// <summary>And those on whose chain something hangs.</summary>
        public HashSet<int> HooksTaut { get; } = new HashSet<int>();

        private static bool IsActor(EntityKind kind) => kind == EntityKind.Player || kind == EntityKind.Npc || Targets.IsFoe(kind);

        private void StepSelf(ClientSession session, SelfState self, double aim, bool isAlert, float dt)
        {
            Body b = session.Body!;
            Self ??= new Actor(_factory.Create("player", self.Body.Calling.Name(), session.Id), EntityKind.Player, _root, _assets.Material("trail"), true);
            bool up = self.Health > 0;
            KnowsHerbs = self.Aura != null;
            Vector3 at = Space.Point(session.View);
            string hands = up && b.Action == ActionId.Move ? Pastime(self, b, dt) : "", act = up ? b.Action == ActionId.Move ? hands : b.Action.Name() : "down";
            Self.Show(new ActorFrame
            {
                position = at, yaw = Space.Yaw(_facing.Step(b, session.View.Yaw, aim, isAlert && up, dt)), velocity = up ? Space.Point(b.VelocityX, b.Grounded ? 0 : b.VelocityY, b.VelocityZ) : Vector3.zero,
                act = act, actTime = hands.Length > 0 ? _pastimeAge : up ? session.ActTime : self.Body.ActionTime, weapon = b.Weapon, lantern = self.LanternLit && up, crouching = b.Action == ActionId.Move && (b.Held & Buttons.Crouch) != 0,
                alert = isAlert, health = (float)(self.Health / self.MaxHealth), shadow = ShadeOf(0, act, session.ActTime, self.Aura == null ? (AuraKind?)null : b.Aura, dt), lookAt = at + Vector3.up * 1.5f + Space.Heading(aim) * 6, hookOut = HooksOut.Contains(session.Id), hookTaut = HooksTaut.Contains(session.Id), press = up && self.HasHook ? Jostle.On(session.Remotes, session.View.X, session.View.Z, b.VelocityX, b.VelocityZ) : 0,
            }, this, dt);
            if (self.Cooking != null && up) Sound.Loop(-11, "pot_loop", at + Vector3.up * 0.4f, 1);
            if (self.LanternLit && up) Sound.Loop(-10, "lamp_loop", at + Vector3.up, 1);
        }

        private void StepActor(ClientSession session, Remote r, double now, bool isAlert, float dt)
        {
            EntityState e = r.State;
            if (!_actors.TryGetValue(r.Id, out Actor? a))
            {
                string dress = e.Kind == EntityKind.Player ? (e.Calling ?? CallingId.Soldier).Name() : e.Kind == EntityKind.Npc ? (e.Look ?? 0).ToString() : "";
                _actors[r.Id] = a = new Actor(_factory.Create(e.Kind.Name(), dress, r.Id), e.Kind, _root, _assets.Material("trail"), false);
            }
            Vector3 at = Space.Point(r.Pose), eye = Space.Point(session.View) + Vector3.up * 1.5f;
            bool talking = e.Animation == "talk", crouching = e.Animation == "crouch";
            bool isFiend = Targets.IsFiend(e.Kind);
            string act = isFiend ? e.Animation : talking || crouching || e.Animation == "move" || e.Animation == "walk" || e.Animation == "run" ? "" : e.Animation;
            // Townsfolk look up when somebody comes near, and beasts look at whom they hunt.
            Vector3 ahead = at + Vector3.up * 1.5f + Space.Heading(r.Pose.Yaw) * 5, look = ahead;
            if (e.Target is int target && target != 0) look = target == session.Id ? eye : _actors.TryGetValue(target, out Actor? prey) ? prey.Position + Vector3.up * 1.3f : ahead;
            double nodded = -1;
            if (e.Kind == EntityKind.Npc && (talking && (at - eye).sqrMagnitude < 81 || Streets != null && Streets.Notices(r, out nodded))) look = eye;
            if (isFiend && Time.time < _seenUntil && (at - _seenAt).sqrMagnitude is > 0.5f and < 81) look = _seenAt + Vector3.up * 0.5f;
            a.Show(new ActorFrame
            {
                position = at, yaw = Space.Yaw(r.Pose.Yaw), velocity = Space.Point(r.VelocityX, 0, r.VelocityZ), act = act, actTime = Math.Max(0, now - r.ActBegan), weapon = e.Weapon, prop = e.Prop,
                lantern = e.Kind == EntityKind.Player && e.Light > 0 || e.Prop == TownProp.WatchLight, crouching = crouching, talking = talking, alert = e.Kind == EntityKind.Player && isAlert, health = (float)(e.Health ?? 1), shadow = ShadeOf(r.Id, act, now - r.ActBegan, e.Aura, dt), lookAt = look, hookOut = HooksOut.Contains(r.Id), hookTaut = HooksTaut.Contains(r.Id), press = e.Calling == CallingId.Veteran ? Jostle.On(session.Remotes, r.Pose.X, r.Pose.Z, r.VelocityX, r.VelocityZ) : 0,
                sign = nodded >= 0 ? Rules.Pastime.Greet : null, signTime = (float)nodded, bearing = e.Kind == EntityKind.Npc && _isRaining ? Bearing.Wet : Bearing.Easy,
            }, this, dt);
            if (e.Kind == EntityKind.Npc) (_streetSounds ??= new StreetSounds(Sound)).Work(r.Id, act, now - r.ActBegan, at, Ear);
            if (isFiend) ShowFiend(a, r.Id, act, (float)(e.Health ?? 1), now - r.ActBegan, now, (at - eye).sqrMagnitude, dt);
        }

        /// <summary>Seconds since the silence before a rush began. Set by the visit.</summary>
        public double SinceHush { get; set; } = 99;

        /// <summary>What is wrong with it: eyes that go out, smoke that comes off a shade, and the end of one that is there no more.</summary>
        private void ShowFiend(Actor a, int id, string act, float health, double time, double now, float away, float dt)
        {
            bool isSeen = FiendShow.IsBodySeen(act, time);
            a.Veil(isSeen, isSeen && act != "burn" && FiendShow.EyesShine(id, now, SinceHush));
            if (away > 26 * 26) return;
            bool isShade = a.Kind == EntityKind.Murmur;
            if (act == "out" && time < 0.3) { for (int i = 0; i < 3; i++) if (UnityEngine.Random.value < dt * 60) Specks.Throw(Speck.Gloom, a.Position + Vector3.up * UnityEngine.Random.Range(0.2f, 1.7f), Vector3.up * 0.5f, 0.5f, 1, 0.55f, 0.8f, 0.2f); }
            else if (isShade && isSeen && UnityEngine.Random.value < dt * 5) Specks.Throw(Speck.Gloom, a.Inside(UnityEngine.Random.value), Vector3.up * 0.35f, 0.12f, 1, 0.4f, 1.5f, 0.12f);
            if (act == "press" && UnityEngine.Random.value < dt * 5) Specks.Throw(Speck.Dust, a.Position + Vector3.up * 0.06f, Vector3.up * 0.25f, 0.4f, 1, 0.22f, 0.7f, 0.2f);
            // A leader who reels loses something: straw out of the sleeves, and a splinter of the staff.
            if (a.Kind == EntityKind.Reeve && act == "reel" && time < 0.25)
            {
                for (float n = dt * 130; n > UnityEngine.Random.value; n--) Specks.Throw(UnityEngine.Random.value < 0.7f ? Speck.Leaf : Speck.Dust, a.Inside(0.6f), Vector3.up * 1.8f, 1.8f, 1, 0.09f, 1.6f, 0.3f);
            }
            // Under a third of his strength the seams of a leader are open for good, and he runs out of them until the end.
            if (a.Kind == EntityKind.Reeve && health < 0.34f && UnityEngine.Random.value < dt * 16) Specks.Throw(Speck.Leaf, a.Inside(UnityEngine.Random.Range(0.3f, 0.8f)), Vector3.up * 0.2f, 0.35f, 1, 0.07f, 1.5f, 0.12f);
            if (act != "burn") return;
            // The light comes out between the ribs, and then there is only what the wind takes.
            float k = Mathf.Clamp01((float)time / (a.Kind == EntityKind.Reeve ? 2.4f : 1.5f));
            for (float n = dt * (30 + 110 * k); n > UnityEngine.Random.value; n--) { bool ember = UnityEngine.Random.value < 0.78f; Specks.Throw(ember ? Speck.Ember : Speck.Dust, a.Inside(UnityEngine.Random.value), Vector3.up * (0.8f + k), 0.45f, 1, ember ? UnityEngine.Random.Range(0.014f, 0.034f) : 0.3f, 1.4f, 0.22f); }
            // A crowd that burns is one fire for the ear.
            if (_actors.Count > 40 && id % 5 != 0) return;
            Sound.Loop(-3000 - id, "fire_loop", a.Position + Vector3.up * 0.5f, 0.16f, 1.5f);
        }
        private bool _isRaining;

        private void StepProp(Remote r, float dt)
        {
            Vector3 at = Space.Point(r.Pose);
            if (!_props.TryGetValue(r.Id, out Prop? p)) _props[r.Id] = p = new Prop(r.State, at, _root, _assets);
            p.Show(r.State, at, Space.Yaw(r.Pose.Yaw), this, dt);
        }

        /// <summary>Somebody is no longer told of.</summary>
        public void Remove(Remote r)
        {
            if (_actors.TryGetValue(r.Id, out Actor? a))
            {
                _actors.Remove(r.Id); _shades.Remove(r.Id);
                if (!_slain.Remove(r.Id)) a.Dispose();
                else if (_deaths.TryGetValue(r.Id, out string? death))
                {
                    _pushed.TryGetValue(r.Id, out Vector3 slide); _deaths.Remove(r.Id); _pushed.Remove(r.Id);
                    _fallen.Add(new Fallen { Actor = a, IsFiend = true, ByShadow = _drunk.Remove(r.Id), Slide = slide, Frame = new ActorFrame { position = a.Position, yaw = Space.Yaw(r.Pose.Yaw), act = death, health = 0, lookAt = a.Position + Vector3.down } });
                }
                else _fallen.Add(new Fallen { Actor = a, Frame = new ActorFrame { position = a.Position, yaw = Space.Yaw(r.Pose.Yaw), act = "dead", lookAt = a.Position + Vector3.down, alert = false } });
            }
            if (_props.TryGetValue(r.Id, out Prop? p)) { p.Dispose(); _props.Remove(r.Id); }
        }

        /// <summary>Takes away the player's own body, for the next one.</summary>
        public void RemoveSelf() { Self?.Dispose(); Self = null; _shades.Remove(0); }

        public void Dispose()
        {
            RemoveSelf();
            foreach (KeyValuePair<int, Actor> a in _actors) a.Value.Dispose();
            foreach (KeyValuePair<int, Prop> p in _props) p.Value.Dispose();
            foreach (Fallen f in _fallen) f.Actor.Dispose();
            _actors.Clear(); _props.Clear(); _fallen.Clear(); _slain.Clear();
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}

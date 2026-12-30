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
            if (session.Body != null) StepSelf(session, snapshot.Self, aim, isAlert, dt);
            foreach (KeyValuePair<int, Remote> pair in session.Remotes)
            {
                Remote r = pair.Value;
                if (IsActor(r.State.Kind)) StepActor(session, r, now, isAlert, dt); else StepProp(r, dt);
            }
            StepFallen(dt);
        }

        private sealed class Fallen { public Actor Actor = null!; public ActorFrame Frame; public float Age; }

        /// <summary>This one will not vanish when the server takes it away: it falls first.</summary>
        public void Slay(int id) { if (_actors.ContainsKey(id)) _slain.Add(id); }

        private void StepFallen(float dt)
        {
            for (int i = _fallen.Count - 1; i >= 0; i--)
            {
                Fallen f = _fallen[i];
                f.Age += dt;
                f.Frame.actTime = f.Age;
                // After it has lain for a while the ground takes it back.
                if (f.Age > 7) f.Frame.position += Vector3.down * dt * 0.6f;
                f.Actor.Show(f.Frame, this, dt);
                if (f.Age < 9 && UnityEngine.Random.value < dt * 26) Specks.Throw(Speck.Dust, f.Frame.position + Vector3.up * 0.8f, Vector3.up * 0.8f, 0.4f, 1, 0.8f, 2.8f, 1.3f);
                if (f.Age < 12) continue;
                f.Actor.Dispose();
                _fallen.RemoveAt(i);
            }
        }

        private static bool IsActor(EntityKind kind) => kind == EntityKind.Player || kind == EntityKind.Npc || Targets.IsBeast(kind);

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
                alert = isAlert, health = (float)(self.Health / self.MaxHealth), shadow = ShadeOf(0, act, session.ActTime, self.Aura == null ? (AuraKind?)null : b.Aura, dt), lookAt = at + Vector3.up * 1.5f + Space.Heading(aim) * 6,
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
            string act = talking || crouching || e.Animation == "move" || e.Animation == "walk" || e.Animation == "run" ? "" : e.Animation;
            // Townsfolk look up when somebody comes near, and beasts look at whom they hunt.
            Vector3 ahead = at + Vector3.up * 1.5f + Space.Heading(r.Pose.Yaw) * 5, look = ahead;
            if (e.Target is int target && target != 0) look = target == session.Id ? eye : _actors.TryGetValue(target, out Actor? prey) ? prey.Position + Vector3.up * 1.3f : ahead;
            else if (e.Kind == EntityKind.Npc && (at - eye).sqrMagnitude < 4.5f * 4.5f) look = eye;
            a.Show(new ActorFrame
            {
                position = at, yaw = Space.Yaw(r.Pose.Yaw), velocity = Space.Point(r.VelocityX, 0, r.VelocityZ), act = act, actTime = Math.Max(0, now - r.ActBegan), weapon = e.Weapon, prop = e.Prop,
                lantern = e.Kind == EntityKind.Player && e.Light > 0 || e.Prop == TownProp.WatchLight, crouching = crouching, talking = talking, alert = e.Kind == EntityKind.Player && isAlert, health = (float)(e.Health ?? 1), shadow = ShadeOf(r.Id, act, now - r.ActBegan, e.Aura, dt), lookAt = look,
            }, this, dt);
        }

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

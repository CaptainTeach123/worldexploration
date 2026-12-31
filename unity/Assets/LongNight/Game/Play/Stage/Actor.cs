#nullable enable
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>What the stage needs to show one body in a frame.</summary>
    internal struct ActorFrame
    {
        public Vector3 position, velocity, lookAt;
        public float yaw, health, shadow;
        public string act;
        public string? prop;
        public double actTime;
        public WeaponId? weapon;
        public bool lantern, crouching, talking, alert, hookOut, hookTaut;
        public float press;
        public string? sign;
        public float signTime;
        public Bearing bearing;
    }

    /// <summary>Somebody on the stage: a player, a townsperson or a beast.</summary>
    internal sealed class Actor
    {
        private static readonly Color Oil = new Color(1, 0.58f, 0.24f);
        private readonly ICharacterView _view;
        private readonly Transform _parent;
        private readonly BladeTrail? _trail;
        private readonly bool _isSelf;
        private Glow? _lamp;
        private float _walked;
        private int _foot;

        public Actor(ICharacterView view, EntityKind kind, Transform parent, Material? trail, bool isSelf)
        {
            _view = view; Kind = kind; _parent = parent; _isSelf = isSelf;
            if (kind == EntityKind.Player) _trail = new BladeTrail(parent, trail);
        }

        public EntityKind Kind { get; }
        public ActClock Clock { get; } = new ActClock();
        public Vector3 Position { get; private set; }
        public Transform Head => _view.Head;
        public Transform Weapon => _view.Weapon;
        /// <summary>The act of the last frame and its shown time, to notice when something begins.</summary>
        public string Act { get; private set; } = "";
        public float ActTime { get; private set; }
        /// <summary>How far a Professor is the shadow of herself, from 0 to 1.</summary>
        public float Shadow { get; private set; }

        private float Weight
        {
            get
            {
                switch (Kind)
                {
                    case EntityKind.Hound: return 3;
                    case EntityKind.Marrow: return 2;
                    case EntityKind.Warden: return 30;
                    case EntityKind.Saint: return 8;
                    case EntityKind.Ribling: return 0.35f;
                    case EntityKind.Murmur: return 0.6f;
                    case EntityKind.Reeve: return 2.2f;
                    default: return 1;
                }
            }
        }

        public void Show(in ActorFrame f, Stage stage, float dt)
        {
            double shown = Clock.Show(f.act, f.actTime, dt, out double bodyTime);
            Position = Rest(f.position, dt); Act = f.act; ActTime = (float)shown; Shadow = f.shadow;
            var state = new CharacterState
            {
                position = Position, yaw = f.yaw, velocity = f.velocity, act = f.act, actTime = (float)shown, weapon = f.weapon?.Name() ?? "", prop = f.prop,
                lantern = f.lantern, alert = f.alert, talking = f.talking, crouching = f.crouching, health = f.health, shadow = f.shadow, lookAt = f.lookAt, hookOut = f.hookOut, hookTaut = f.hookTaut, press = f.press,
                sign = f.sign, signTime = f.signTime, bearing = f.bearing,
            };
            _view.Show(state, (float)bodyTime);
            StepLamp(f, dt);
            StepTrail(f);
            if (f.act != "dodge" && f.act != "down" && f.act != "thrown" && !f.act.StartsWith("dead", System.StringComparison.Ordinal)) Tread(f, stage, dt);
        }

        private Vector3 _heldBack;

        /// <summary>
        /// Two bodies that are held by a blow stay where they met. A sliding figure in a still pose would take the weight out
        /// of it. Afterwards they make up for the way within a moment.
        /// </summary>
        private Vector3 Rest(Vector3 to, float dt)
        {
            if (Clock.IsHeld) { Vector3 back = Position - to; _heldBack = back.sqrMagnitude < 1 ? back : Vector3.zero; }
            else _heldBack = _heldBack.sqrMagnitude < 0.0001f ? Vector3.zero : _heldBack * Mathf.Exp(-dt * 14);
            return to + _heldBack;
        }

        /// <summary>Of a demon: whether its body and its eyes are to be seen.</summary>
        public void Veil(bool body, bool eyes) => (_view as IShadeView)?.Veil(body, eyes);
        /// <summary>Somewhere in its body, from the hips at 0 to the head at 1.</summary>
        public Vector3 Inside(float k) => _view is IShadeView v ? v.Inside(k) : Position + Vector3.up;

        /// <summary>Where the chain of a Veteran leaves his arm.</summary>
        public bool TryIron(out HookIron iron) { if (_view is IHookView v) return v.TryIron(out iron); iron = default; return false; }
        public Vector3 Muzzle(float yaw) => _view is IHookView v && v.TryMuzzle(out Vector3 at) ? at : Position + Vector3.up * 1.25f + Quaternion.Euler(0, yaw, 0) * new Vector3(-0.2f, 0, 0.5f);

        public void Struck(Vector3 from, float strength) => (_view as IBodyView)?.Struck(from, strength);

        private void StepLamp(in ActorFrame f, float dt)
        {
            if (!f.lantern && _lamp == null) return;
            Vector3 hand;
            if (_view is IBodyView body && body.TryLantern(out hand))
            {
                // A little outside the lamp, or its own frame and the leg beside it would darken half the street.
                Vector3 outward = hand - f.position; outward.y = 0;
                hand += Vector3.ClampMagnitude(outward, 0.14f);
            }
            // Beside the hip and a little ahead, where a hand would hold it.
            else hand = f.position + Quaternion.Euler(0, f.yaw, 0) * new Vector3(-0.42f, f.crouching ? 0.7f : 1.02f, 0.34f);
            _lamp ??= new Glow(_parent, Oil, 17, _isSelf) { Position = hand };
            _lamp.Position = Vector3.Lerp(_lamp.Position, hand, 1 - Mathf.Exp(-dt * 22));
            _lamp.Step(f.lantern ? 24 : 0, 0.12f, dt);
        }

        private void StepTrail(in ActorFrame f)
        {
            if (_trail == null) return;
            bool cutting = false;
            float length = 1;
            if (f.weapon is WeaponId w && Names.Actions.TryParse(f.act, out ActionId action) && Weapons.Get(w).AttackFor(action) is Attack a && !Weapons.Get(w).Ranged)
            {
                cutting = ActTime > a.Windup - 0.05 && ActTime < a.Windup + a.Active + 0.05;
                length = w == WeaponId.Spear ? 1.5f : w == WeaponId.Axe ? 0.78f : w == WeaponId.Knife ? 0.38f : w == WeaponId.Rapier ? 1.0f : 0.9f;
            }
            _trail.Step(_view.Weapon, length, cutting && !Clock.IsHeld);
        }

        /// <summary>Footsteps follow the distance walked, on whatever lies underfoot.</summary>
        private void Tread(in ActorFrame f, Stage stage, float dt)
        {
            float speed = new Vector2(f.velocity.x, f.velocity.z).magnitude;
            // The Voice makes no sound when it walks. That is how one knows it.
            if (Kind == EntityKind.Voice || speed < 0.5f || speed > 30) return;
            _walked += speed * dt;
            if (_walked < Footsteps.Stride(speed, Weight)) return;
            _walked = 0;
            _foot = 1 - _foot;
            if ((f.position - stage.Ear).sqrMagnitude > (Weight > 5 ? 60 * 60 : 26 * 26)) return;
            stage.World.Surface(f.position, out string surface);
            Vector3 at = f.position + Quaternion.Euler(0, f.yaw, 0) * new Vector3(_foot == 0 ? -0.12f : 0.12f, 0.05f, 0);
            stage.Sound.Step(new Footfall { Surface = surface, Speed = speed, Weight = Weight, Wetness = stage.Wetness, Creeping = f.crouching, Armoured = f.weapon == WeaponId.Sword }, at);
            if (Weight >= 8)
            {
                stage.Shake(at, 0.14f * Mathf.Sqrt(Weight / 8), 24);
                stage.Specks.Throw(Speck.Dust, at, Vector3.up * 0.4f, 0.8f, Weight > 20 ? 9 : 4, 0.5f, 1.1f, 0.5f);
                if (Weight > 20) stage.Sound.PlayLayer(new Layer("warden_blow", 0.32, 1.15), at, 1);
            }
            else if (surface == "water") stage.Specks.Throw(Speck.Splash, at, Vector3.up * (0.6f + speed * 0.2f), 0.7f, 5, 0.03f, 0.4f);
        }

        public void Dispose()
        {
            _view.Dispose();
            _trail?.Dispose();
            _lamp?.Dispose();
        }
    }
}

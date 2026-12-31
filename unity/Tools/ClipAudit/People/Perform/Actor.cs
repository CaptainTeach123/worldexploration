#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using LongNight.Motion;
using LongNight.Rules;
using Body = LongNight.Rules.Body;

namespace LongNight.ClipAudit
{
    /// <summary>Ground without walls. It may slope, or rise in steps.</summary>
    public sealed class Floor : IPhysics, IGround
    {
        public float Slope, Step;
        public float Height(float x, float z, float near) => Slope * z + (Step > 0 ? MathF.Floor(z / 0.4f) * Step : 0);
        public bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz) { x += dx; z += dz; double g = GroundHeight(x, z); y += dy; if (y > g + 1e-3) return false; y = g; return true; }
        public double GroundHeight(double x, double z) => Height((float)-x, (float)z, 0);
        public double Raycast(double x, double y, double z, double dx, double dy, double dz, double max) => max;
        public bool IsBlocked(double x, double z, double radius) => false;
        public bool IsWalled(double x, double z, double radius) => false;
        public void Focus(IReadOnlyList<GroundPoint> players, int budget = int.MaxValue) { }
        public void SetGate(bool open) { }
        public void SetShops(int open) { }
    }

    /// <summary>
    /// One character on the floor. Players are moved by <see cref="PlayerStep"/> itself, 30 times a second, and shown
    /// 60 times a second in between, as the game shows them. Every frame that is shown is written down.
    /// </summary>
    public sealed class Actor
    {
        private readonly IFigure _figure; private readonly Floor _floor; private readonly BinaryWriter _out; private readonly Body _b = new Body(0, 0, 0, 0); private readonly bool _beast;
        private readonly string? _weapon; private long _count; private string _scene = "";
        public int Frames { get; private set; }
        public bool Lantern, Alert, Talking, Crouching; public float Health = 1, Look = float.NaN;
        /// <summary>What somebody of the town carries. It is written down in the place of the weapon.</summary>
        public string? Prop;
        /// <summary>Where the player aims and walks: degrees in Unity, to the right of north.</summary>
        public float Aim, Way, Speed;

        public Actor(IFigure figure, string kind, string? weapon, Floor floor, BinaryWriter to)
        {
            _figure = figure; _floor = floor; _out = to; _weapon = weapon; _beast = kind is "hound" or "warden" or "voice" or "marrow" or "saint";
            if (weapon != null) _b.Weapon = weapon switch { "sword" => WeaponId.Sword, "spear" => WeaponId.Spear, "axe" => WeaponId.Axe, "crossbow" => WeaponId.Crossbow, _ => WeaponId.Knife };
            _out.Write(figure.Bones.P.Length);
        }

        private readonly List<string> _scenes = new List<string>();
        public IReadOnlyList<string> Scenes => _scenes;
        public Actor Scene(string name) { _scene = name; return this; }

        private static double Rule(float degrees) => -degrees * Math.PI / 180;

        /// <summary>Holds buttons for some seconds and walks along <see cref="Way"/> when <see cref="Speed"/> asks for it.</summary>
        public Actor Hold(double seconds, Buttons buttons = Buttons.None)
        {
            int ticks = Math.Max(1, (int)Math.Round(seconds * 30));
            for (int i = 0; i < ticks; i++)
            {
                double a = Rule(Way), m = Speed > 0 ? 1 : 0; Buttons held = buttons | (Speed > 4 ? Buttons.Sprint : Speed > 0 && Speed < 1.4f ? Buttons.Crouch : Speed > 0 && Speed < 2.4f ? Buttons.Walk : 0) | (Crouching ? Buttons.Crouch : 0);
                Tick(new InputCommand(_count++, Math.Sin(a) * m, Math.Cos(a) * m, Rule(Aim), held), null, 0, 0);
            }
            return this;
        }

        /// <summary>Presses once and lets the action run for a while.</summary>
        public Actor Press(Buttons button, double seconds) { Hold(1 / 30.0, button); return Hold(seconds - 1 / 30.0); }

        /// <summary>What the server does to a player: a stagger, a fall, or an act that the rules have no action for.</summary>
        public Actor Force(ActionId action, double seconds, float from = 0)
        {
            if (action == ActionId.Stagger) _figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw((from + Degrees(_b.Yaw)) * Turn.Pi / 180)), 0.6f);
            _b.Action = action; _b.ActionTime = 0; float s = Speed; Speed = 0; Hold(seconds); Speed = s; return this;
        }
        public Actor Stand() { _b.Action = ActionId.Move; _b.ActionTime = 0; return this; }
        private static float Degrees(double rule) => (float)(-rule * 180 / Math.PI);

        /// <summary>An act by name, at rest or with a speed along the way ahead. For beasts and for work.</summary>
        public Actor Do(string act, double seconds, float speed = 0, float turn = 0)
        {
            int ticks = Math.Max(1, (int)Math.Round(seconds * 30)); double time = 0;
            for (int i = 0; i < ticks; i++) { Aim += turn / 30f; Tick(default, act, time, speed); time += 1 / 30.0; }
            _b.Action = ActionId.Move; _b.ActionTime = 0; return this;
        }

        private void Tick(in InputCommand command, string? act, double actTime, float speed)
        {
            _b.Stamina = Stamina.Max; double x = _b.X, y = _b.Y, z = _b.Z, yaw = _b.Yaw, vx = _b.VelocityX, vz = _b.VelocityZ;
            if (act == null) PlayerStep.Run(_b, command, _floor);
            else
            {
                double k = 1 - Math.Exp(-(_beast ? 6 : 14) / 30.0), to = Rule(Aim); _b.VelocityX += (Math.Sin(to) * speed - _b.VelocityX) * k; _b.VelocityZ += (Math.Cos(to) * speed - _b.VelocityZ) * k; _b.VelocityY = -1.5;
                _b.Yaw = GameMath.DampAngle(_b.Yaw, to, _beast ? 6 : 11, 1 / 30.0); _floor.MoveCapsule(ref _b.X, ref _b.Y, ref _b.Z, _b.VelocityX / 30, -0.05, _b.VelocityZ / 30);
            }
            string name = act ?? _b.Action switch { ActionId.Block => "block", ActionId.Light1 => "light1", ActionId.Light2 => "light2", ActionId.Heavy => "heavy", ActionId.Dodge => "dodge", ActionId.Stagger => "stagger", ActionId.Cast => "cast", ActionId.TurnShadow => "turn_shadow", ActionId.TurnLight => "turn_light", ActionId.Down => "down", ActionId.Dead => "dead", _ => "move" };
            double time = act != null ? actTime : _b.ActionTime;
            for (int half = 1; half <= 2; half++)
            {
                double k = half / 2.0, turned = GameMath.WrapAngle(_b.Yaw - yaw);
                var f = new ActorFrame
                {
                    Place = new Vector3((float)-(x + (_b.X - x) * k), (float)(y + (_b.Y - y) * k), (float)(z + (_b.Z - z) * k)), Yaw = Turn.Wrap((float)-(yaw + turned * k)), Velocity = new Vector3((float)-(vx + (_b.VelocityX - vx) * k), _b.Grounded || act != null ? 0 : (float)_b.VelocityY, (float)(vz + (_b.VelocityZ - vz) * k)),
                    Act = name, ActTime = (float)Math.Max(0, time - (1 - k) / 30), Weapon = _weapon, Prop = Prop, Lantern = Lantern, Alert = Alert, Talking = Talking, Crouching = Crouching || Speed > 0 && Speed < 1.4f && !_beast, Health = Health,
                };
                if (!float.IsNaN(Look)) { f.HasLookAt = true; f.LookAt = f.Place + Vector3.Transform(new Vector3(0, 1.6f, 5), Turn.Yaw(f.Yaw + Look * Turn.Pi / 180)); }
                _figure.Update(f, 1 / 60f, _floor); Write(f);
            }
        }

        private Held Load(Humanoid h) => Prop == null || h.PropAsWeapon ? h.Weapon : h.Prop.Shown ? h.Prop : h.Lantern;
        private void V(Vector3 v) { _out.Write(v.X); _out.Write(v.Y); _out.Write(v.Z); }
        private void Q(Quaternion q) { _out.Write(q.X); _out.Write(q.Y); _out.Write(q.Z); _out.Write(q.W); }

        private void Write(in ActorFrame f)
        {
            string label = _scene + "|" + f.Act; int scene = _scenes.IndexOf(label); if (scene < 0) { scene = _scenes.Count; _scenes.Add(label); }
            _out.Write(scene); _out.Write(f.ActTime); V(f.Place); _out.Write(_figure.Facing); _out.Write(Turn.Length(f.Velocity.X, f.Velocity.Z)); _out.Write((f.Velocity.Y != 0 ? 1 : 0) | (_figure is Humanoid h0 ? (Load(h0).Shown ? 2 : 0) | (h0.Lantern.Shown ? 4 : 0) | (h0.Weapon.Loose ? 8 : 0) : 0));
            Held w = _figure is Humanoid h1 ? Load(h1) : default, l = (_figure as Humanoid)?.Lantern ?? default; V(w.Place); Q(w.Turn); V(l.Place); Q(l.Turn);
            Solver s = _figure.Bones; for (int j = 0; j < s.P.Length; j++) { V(s.P[j]); Q(s.R[j]); }
            Frames++;
        }
    }
}

#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    public sealed partial class Humanoid
    {
        // What townsfolk carry and work with. The names come from the rules, and Burdens says how each thing is held.

        /// <summary>The thing in the hands, its fellow (a second bucket, or the wheels of a cart), and the names of their meshes.</summary>
        public Held Prop, Other;
        public string PropName { get; private set; } = "";
        public string OtherName { get; private set; } = "";
        /// <summary>What hangs from the left hand: a lantern, a basket or a bucket.</summary>
        public string LanternName { get; private set; } = "lantern";
        /// <summary>Leather in which a weapon hangs, whether it is there or not, and the strap across the breast.</summary>
        public Held Sheath, Strap;
        public string SheathName { get; private set; } = "";
        /// <summary>Size of this body against that of a grown one. A hoop, a cart and a bucket do not shrink with a child.</summary>
        public float Scale = 1;

        /// <summary>A pole, a broom, a spade or a halberd is held as a weapon is, and shows as one.</summary>
        public bool PropAsWeapon => _load == Load.Staff;
        private Load _load; private Track? _work; private float _busy, _set, _onShoulder, _rolled; private string? _propBefore;
        private Vector3 _axle; private bool _axleBorn, _leans;

        /// <summary>Tells the frame what a prop means to the hands.</summary>
        private void TakeUp(ref ActorFrame f)
        {
            _load = _style.Beast == null ? Burdens.Of(f.Prop) : Load.None; if (f.Prop != _propBefore) { _propBefore = f.Prop; _axleBorn = false; }
            _leans = f.Prop == LongNight.Rules.TownProp.Cane; bool hangs = _load == Load.Hung || _load == Load.Pair; if (_style.HasHook && f.Prop != LongNight.Rules.TownProp.WatchLight) { _load = InOneHand(_load); hangs = false; }
            if (_load == Load.Staff && f.Weapon == null) f.Weapon = f.Prop; if (hangs) f.Lantern = true;
            LanternName = hangs ? Burdens.MeshOf(f.Prop!, false) : "lantern"; Vector2 size = Burdens.HangOf(LanternName) / Scale; _lampWide = size.X; _lampLong = size.Y;
        }

        /// <summary>Work of the town over a standing body. Returns whether there is any.</summary>
        private bool Labour(in ActorFrame f, string act, float walk)
        {
            _work = _style.Paces.Length > 0 && _armed < 0.2f && !f.Talking ? Works.Of(act, f.Prop) ?? Pastimes.Named(act) : null; if (_load >= Load.Arms && _load <= Load.Shoulder && !(_work != null && Works.IsLifting(_work.Blow.Name)) || _load == Load.Cart || _load == Load.Bier || _load == Load.Between) _work = null; // Whoever has both arms full does nothing else with them.
            if (_work == null) return false; if (walk < 0.02f) _pastime = _work.Blow.Name; if (walk >= 1 || _pastime != _work.Blow.Name) return true;
            float w = 1 - walk; Track t = _work; t.Sample(Turn.Repeat(f.ActTime * (Works.KeepsTime(t.Blow.Name) ? 1 : 0.94f + _seed * 0.12f) / t.Warn) * t.Warn, _v); bool tool = f.Weapon != null && Three(_v, Key.AimAt) != Vector3.Zero; _edge = -Vector3.UnitZ;
            Strike(_v, w, w, w, tool, tool || _v[Key.RightAt + 1] > 0 && f.Weapon == null, _v[Key.LeftAt + 1] > 0 || _v[Key.LeftHold] > 0.5f); _raiseLeft = _v[Key.RaiseAt] * w; _raiseRight = _v[Key.RaiseAt + 1] * w;
            if (t.Blow.Steps.Count > 0) { Footing(t, 0); _standsWide = w; } return true;
        }
        private float _standsWide;

        /// <summary>Places the hands on whatever they carry. The things themselves follow in <see cref="Bring"/>, once the hands are where they stay.</summary>
        private void Carry(in ActorFrame f, string act, float walk, float dt)
        {
            bool busy = _work != null && walk < 0.5f; _busy = Turn.Damp(_busy, busy ? 1 : 0, 9, dt); _set = Turn.Damp(_set, busy && Works.SetsDown(act) ? 1 : 0, 7, dt); float free = 1 - _busy, beat = Turn.Sin(_phase * Turn.Tau) * walk;
            switch (_load)
            {
                case Load.Pair: Hand(true, _s.P[_ra] + new Vector3(0.080f, -0.285f + 0.004f * beat, 0.020f - 0.018f * beat) * _tall, 0.1f, 1 - Math.Max(_set, _busy)); break;
                case Load.Right when f.Prop == LongNight.Rules.TownProp.HandBell: Hand(true, _s.P[_ra] + new Vector3(0.020f, -0.120f + 0.030f * beat, 0.215f) * _tall, 0.3f, free); break;
                case Load.Right: Hand(true, _s.P[_ra] + new Vector3(-0.005f, -0.155f + 0.004f * beat, 0.150f + 0.010f * beat) * _tall, 0.15f, free); break;
                case Load.Left: Hand(false, _s.P[_la] + new Vector3(0.045f, -0.125f - 0.004f * beat, 0.150f) * _tall, 0.15f, free); break;
                case Load.Bier: { bool right = f.Prop != LongNight.Rules.TownProp.CoffinLeft; float side = right ? 1 : -1; Hand(right, _s.P[right ? _ra : _la] + new Vector3(side * 0.020f, 0.075f, 0.115f) * _tall, 0.75f, 1); _s.Rotate(_neck, Turn.Vector(new Vector3(0, 0, side * 0.10f))); break; }
                case Load.Between: { bool right = f.Prop == LongNight.Rules.TownProp.Hamper; Hand(right, _s.P[right ? _ra : _la] + new Vector3((right ? 1 : -1) * 0.075f, -0.285f + 0.003f * beat, 0.010f) * _tall, 0.05f, 1); break; }
                case Load.Arms: case Load.Shoulder:
                    _onShoulder = Turn.Damp(_onShoulder, _load == Load.Shoulder && !busy ? 1 : 0, 6, dt); Vector3 mid = Before(); Quaternion chest = Upper(); float half = (_load == Load.Arms ? 0.250f : 0.175f) / Scale, front = free * (1 - _onShoulder);
                    if (front > 0.01f) { Hand(true, mid + Vector3.Transform(new Vector3(half, -0.05f, 0.02f), chest), 0.2f, front); Hand(false, mid + Vector3.Transform(new Vector3(-half, -0.05f, 0.02f), chest), 0.2f, front); }
                    if (_onShoulder > 0.01f) Hand(true, OnShoulder() + new Vector3(0.03f, 0.125f, 0.15f) / Scale, 0.75f, _onShoulder); break;
                case Load.Cart:
                    // The axle is drawn along behind, and never slides sideways. The rules keep room for it in the same way.
                    const float Shaft = 1.55f; Quaternion face = Turn.Yaw(f.Yaw), back = Quaternion.Conjugate(face); Vector3 d = _axleBorn ? _axle - f.Place : Vector3.Transform(new Vector3(0, 0, -Shaft), face); d.Y = 0; float l = d.Length(); d = l > 1e-3f ? d / l : Vector3.Transform(-Vector3.UnitZ, face); float before = _axleBorn ? l : Shaft; _axleBorn = true; _axle = f.Place + d * Shaft;
                    _rolled += (before - Shaft) / 0.44f; Vector3 at = Vector3.Transform(d * Shaft, back); Prop.Place = at; Prop.Turn = Turn.Yaw((float)Math.Atan2(-at.X, -at.Z));
                    foreach (bool right in Sides) Hand(right, at + Vector3.Transform(new Vector3(right ? 0.24f : -0.24f, 0.815f, 1.28f), Prop.Turn), 0.05f, 1); break;
                case Load.Rolled:
                    float size = 0.33f / Scale; Vector3 rim = new Vector3(0.150f * _tall, size + 0.012f, 0.26f * _tall); _rolled += _speed * dt / size; Prop.Place = rim; Prop.Turn = Quaternion.Normalize(Turn.Euler(0, 0, 0.05f * Turn.Sin(_rolled * 0.7f)) * Turn.Vector(new Vector3(_rolled, 0, 0)));
                    Hand(true, rim + new Vector3(0, size + 0.06f + 0.02f * Turn.Sin(_rolled * 2), -0.16f), 0.3f, free * (0.4f + 0.6f * walk)); break;
            }
        }
        private static readonly bool[] Sides = { false, true };
        private Quaternion Upper() => Quaternion.Normalize(_s.R[_chest] * Quaternion.Conjugate(_rest[_chest]));
        /// <summary>The middle of a crate that is pressed against the belly.</summary>
        private Vector3 Before() { Slice s = Outline(_s.Rig.Joints[_chest].Position.Y - 0.12f * _tall); return _s.P[_chest] + Vector3.Transform(new Vector3(0, -0.115f * _tall, Math.Max(s.Front, 0.06f * _tall) + (_load == Load.Arms ? 0.175f : 0.185f) / Scale), Upper()); }
        private Vector3 OnShoulder() => _s.P[_ra] + Vector3.Transform(new Vector3(0.074f, 0.150f, -0.010f) * _tall, Upper());

        private void Bring(in ActorFrame f, bool limp)
        {
            Prop.Shown = Other.Shown = false; Quaternion face = Upper(); Vector3 right = _s.At(_rh, _palm), left = _s.At(_lh, _palm);
            if (_going < 0.5f && f.Weapon == null && _style.Beast == null && Burdens.ToolOf(_pastime) is string tool) { PropName = tool; Prop = new Held { Shown = true, Place = right, Turn = tool == "maul" ? Turn.Vector(new Vector3(Turn.Mix(1.45f, -0.95f, Turn.Smooth(0.45f, 1, right.Y / _tall)), 0, 0)) : tool == "saw" ? Turn.Vector(new Vector3(1.95f, 0, 0)) : Quaternion.Normalize(_s.R[_rh] * Along) }; return; }
            if (_load == Load.None || limp) return; string mesh = Burdens.MeshOf(f.Prop!, _busy > 0.4f);
            switch (_load)
            {
                case Load.Hung:
                    if (mesh != "chain") { Rest(ref Lantern, -1); return; }
                    // Its far end drags behind on the ground, whatever the hand does.
                    float down = Turn.Clamp((left.Y - 0.80f / Scale) / (1.4f / Scale), -0.5f, 0.5f); Lantern = new Held { Shown = true, Place = left, Turn = Turn.Vector(new Vector3(-down, 0.05f * Turn.Sin(_phase * Turn.Tau) * _going, 0)) }; return;
                case Load.Pair:
                    Rest(ref Lantern, -1); OtherName = mesh; float swing = Turn.Sin(_phase * Turn.Tau + 0.6f) * 0.10f * _going; Other = new Held { Shown = true, Place = right, Turn = Turn.Vector(new Vector3(swing, 0, 0.03f)) };
                    if (_work?.Blow.Name == LongNight.Rules.Pastime.Pour) Other.Turn = Turn.Blend(Other.Turn, Turn.Frame(right - left, Vector3.Cross(Vector3.UnitX, right - left)), _busy); else Rest(ref Other, 1); return;
                case Load.Right:
                    // A mug is tipped by as much as the head goes back.
                    if (mesh == "bowl" || mesh == "hand_bell") { bool rung = mesh == "hand_bell"; Vector3 up = Vector3.Transform(Vector3.UnitY, Quaternion.Normalize(_s.R[_rh] * Along)); Prop = new Held { Shown = true, Place = right + (rung ? Vector3.Zero : new Vector3(0, 0.030f, 0.020f)), Turn = rung ? Turn.Frame(Turn.Unit(new Vector3(up.X * 0.4f, 1, (0.655f * _tall - right.Y) * 5.5f), Vector3.UnitY), Vector3.UnitZ) : Quaternion.Identity }; break; }
                    Vector3 ahead = Vector3.Transform(Vector3.UnitZ, _s.R[_head] * Quaternion.Conjugate(_rest[_head])); float tip = mesh == "mug" ? Turn.Smooth(0.06f, 0.45f, ahead.Y) * 1.25f : 0;
                    Prop = new Held { Shown = true, Place = mesh == "mug" ? right + Vector3.Transform(new Vector3(-0.030f, 0.012f, 0.026f) * _tall, face) : right, Turn = mesh == "mug" ? Quaternion.Normalize(Turn.Vector(new Vector3(-tip, 0, 0)) * Turn.Yaw(0.5f)) : Quaternion.Normalize(_s.R[_rh] * Along) }; break;
                case Load.Left:
                    if (mesh == "infant") { Slice s = Outline(_s.Rig.Joints[_chest].Position.Y); Prop = new Held { Shown = true, Place = _s.P[_chest] + Vector3.Transform(new Vector3(-0.035f * _tall, -0.045f * _tall, s.Front + 0.065f), face), Turn = Quaternion.Normalize(face * Turn.Euler(-0.42f, 0.4f, 0.85f)) }; break; }
                    if (mesh == "book_open") { Vector3 at = left + Vector3.Transform(new Vector3(0.045f * _tall, 0.018f * _tall, 0.01f), face), eyes = _s.P[_head] + new Vector3(0, 0.03f * _tall, 0) - at; Prop = new Held { Shown = true, Place = at, Turn = Turn.Frame(Vector3.UnitY + Vector3.Transform(Vector3.UnitZ, face) * 0.9f, eyes) }; }
                    else if (mesh == "book") Prop = new Held { Shown = true, Place = left + Vector3.Transform(new Vector3(0.012f, 0.012f, 0.012f) * _tall, face), Turn = Quaternion.Normalize(face * Turn.Euler(0.15f, 0.25f, 0.30f)) };
                    else Prop = new Held { Shown = true, Place = left, Turn = Quaternion.Normalize(Turn.Blend(face, _s.R[_lh] * Along, 0.25f) * Turn.Euler(0.30f, 0, 0.12f)) }; break;
                case Load.Arms: case Load.Shoulder:
                    Vector3 mid = Vector3.Lerp(Before(), (right + left) / 2 + new Vector3(0, 0.035f, 0.01f), _busy); Quaternion turn = _load == Load.Arms ? face : Quaternion.Normalize(face * Turn.Frame(Vector3.UnitX, Vector3.UnitZ)), lies = Quaternion.Normalize(face * Turn.Frame(new Vector3(-0.06f, 0.10f, 1), Vector3.UnitX));
                    if (_work?.Blow.Name == "pour_cask") turn = Turn.Blend(turn, Quaternion.Normalize(Turn.Vector(new Vector3(0.35f * _busy, 0, 0)) * lies), _busy);
                    Prop = new Held { Shown = true, Place = Vector3.Lerp(mid, OnShoulder(), _onShoulder) + new Vector3(0.10f, 0.06f, 0.16f) * (4 * _onShoulder * (1 - _onShoulder)), Turn = Turn.Blend(turn, lies, _onShoulder) }; break;
                case Load.Between: if (f.Prop != LongNight.Rules.TownProp.Hamper) return; Prop = new Held { Shown = true, Place = right + new Vector3(0.300f / Scale, 0, 0), Turn = Turn.Vector(new Vector3(0.05f * Turn.Sin(_phase * Turn.Tau) * _going, 0, 0)) }; break;
                case Load.Cart: Prop.Shown = true; OtherName = "cartwheels"; Other = new Held { Shown = true, Place = Prop.Place + new Vector3(0, 0.44f, 0), Turn = Quaternion.Normalize(Prop.Turn * Turn.Vector(new Vector3(_rolled, 0, 0))) }; break;
                case Load.Rolled: Prop.Shown = true; break;
                default: return;
            }
            PropName = mesh;
        }
        /// <summary>From the fingers of a hand to the length of a haft.</summary>
        private static readonly Quaternion Along = new Quaternion(0.7071068f, 0, 0, 0.7071068f);

        /// <summary>A bucket or a basket is put down beside the foot when both hands are needed.</summary>
        private void Rest(ref Held h, float side)
        {
            if (_set < 0.001f || !h.Shown) return; float k = Turn.Smooth(0, 1, _set); h.Place = Vector3.Lerp(h.Place, new Vector3(side * 0.20f * _tall, _lampLong, 0.13f * _tall), k) + new Vector3(side * 0.05f, 0, 0.05f) * (4 * k * (1 - k)); h.Turn = Turn.Blend(h.Turn, Quaternion.Identity, k);
        }

        private Vector3 _clearSheath; private bool _freshSheath = true;
        /// <summary>The scabbard at the hip, or the loops on the back. A weapon that is put away lies in it.</summary>
        private (Vector3, Quaternion) Leather(Grip g, bool limp, float dt)
        {
            (Vector3 at, Quaternion turn) = Stowed(g); if (limp) at = Level(at, ref turn, g); else if (g.StowJoint == "Hips") turn = Avoid(at, turn, g, 0, dt, ref _clearSheath, ref _freshSheath); if (!limp && g.StowJoint == "Hips") at = Level(at, ref turn, g); // In a squat it swings up behind, and does not stand in the earth.
            if (g.StowJoint == "Hips") { turn = BesideLegs(g, at, turn, limp, dt); at = Level(at, ref turn, g); _liesNow = turn; } // It may lag behind on the way up, but not through the earth, from which the blade in it is kept too.
            SheathName = g.Name switch { "sword" => "scabbard", "rapier" => "rapier_sheath", "knife" => "knife_sheath", "axe" => "axe_loop", "crossbow" => "bow_loop", _ => "" }; Sheath = new Held { Shown = SheathName.Length > 0, Place = at, Turn = turn };
            if (g.StowJoint != "Hips") { Quaternion chest = Upper(); Strap = new Held { Shown = true, Turn = chest, Place = _s.P[_chest] - Vector3.Transform(_rig.Joints[_chest].Position, chest) }; }
            return (at, turn);
        }

        private float _fanned, _tumbles; private Quaternion _liesNow = Quaternion.Identity;
        /// <summary>
        /// Whoever lies has a leg on the ground where the sheath would lie. It turns about the hilt to the side, by the least that
        /// brings it past thigh and shin. A point that is turned up by the ground on the way down does not flick round in one frame.
        /// </summary>
        private Quaternion BesideLegs(Grip g, Vector3 at, Quaternion turn, bool limp, float dt)
        {
            float want = 0;
            if (limp)
            {
                float size = _tall / 1.86f, best = float.MaxValue; Vector3 aim = Vector3.Transform(Vector3.UnitY, turn);
                for (int i = -16; i <= 16; i++)
                {
                    float a = i * 0.08f, deep = 0; Vector3 way = Vector3.Transform(aim, Turn.Yaw(a)), near = at + way * (0.10f * size), far = at + way * (g.Tip * size); for (int part = Body.LeftThigh; part <= Body.RightShin; part++) deep += Math.Max(0, _body.Parts[part].Depth(near, far, 0.03f * size, out _));
                    float cost = deep * 30 + Math.Abs(a) + Math.Abs(a - _fanned) * 0.3f; if (cost < best) { best = cost; want = a; }
                }
            }
            _fanned = Turn.Damp(_fanned, want, 9, dt); if (Math.Abs(_fanned) > 1e-3f) turn = Quaternion.Normalize(Turn.Yaw(_fanned) * turn);
            _tumbles = limp ? 0.5f : Math.Max(0, _tumbles - dt); if (_tumbles > 0) { Vector3 way = Turn.Angle(turn * Quaternion.Conjugate(_liesNow)); float most = 14 * dt, far = way.Length(); if (far > most && _liesNow != Quaternion.Identity) turn = Quaternion.Normalize(Turn.Vector(way * (most / far)) * _liesNow); }
            _liesNow = turn; return turn;
        }
    }
}

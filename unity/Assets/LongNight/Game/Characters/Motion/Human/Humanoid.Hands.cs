#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    public sealed partial class Humanoid
    {
        /// <summary>The middle of a grip in the frame of either hand.</summary>
        private readonly Vector3 _palm;
        /// <summary>Turn of the weapon against the right hand.</summary>
        private Quaternion _toolTurn = Quaternion.Identity;
        private Vector3 _edge = -Vector3.UnitY;
        private float _grips, _along, _leftElbow, _shownBoth, _shownAlong, _slid;
        /// <summary>The left hand holds the weapon as well, and does not only reach for it.</summary>
        public bool IsInBothHands => _shownBoth > 0.97f;
        private string? _weapon; private float _drawn, _light, _lightShown; private bool _dropped;
        private float _swings; private Vector3 _freeHand; private bool _fresh = true; private Vector3 _pushLeft, _pushRight, _clearAxis;

        // --- Holding -------------------------------------------------------------------------------------------------

        /// <summary>
        /// Brings the right hand to a place with the weapon pointing along <paramref name="aim"/>. The wrist gives way
        /// up to a point, and beyond that the weapon lies aslant in the fist, as it does in a thrust.
        /// </summary>
        private void Wield(Vector3 palm, Vector3 aim, float lift, float k)
        {
            if (k <= 0) return;
            palm = Outside(palm, true); Shrug(true, palm, k); Vector3 pole = Pole(true, lift, palm), from = _s.P[_rh]; bool stock = Arsenal.GripOf(_weapon)?.Stock == true;
            Quaternion own = _s.R[_rh], held = own * _toolTurn; Vector3 fore = Turn.Unit(palm - (_s.P[_ra] + _s.P[_rf]) / 2, Vector3.UnitZ); Quaternion hand = own;
            for (int i = 0; i < 3; i++)
            {
                hand = Fist(fore, aim, true); Vector3 wrist = palm - Vector3.Transform(_palm, hand); _s.Reach(_ra, _rf, _rh, Vector3.Lerp(from, wrist, k), pole, 1 - k); fore = Turn.Unit(_s.P[_rh] - _s.P[_rf], fore);
            }
            hand = Turn.Blend(own, hand, k); _s.Orient(_rh, hand);
            Quaternion tool = stock ? Turn.Frame(aim, Vector3.UnitY + aim * 0.01f) : Turn.Frame(aim, Vector3.Cross(-Turn.Unit(_edge - aim * Vector3.Dot(_edge, aim), Vector3.UnitZ), aim));
            _toolTurn = Quaternion.Normalize(Quaternion.Conjugate(hand) * Turn.Blend(held, tool, k));
        }

        /// <summary>A fist round a shaft: the fingers near the line of the forearm, and the thumb along the shaft.</summary>
        private static Quaternion Fist(Vector3 fore, Vector3 along, bool right)
        {
            Vector3 across = fore - along * Vector3.Dot(fore, along) + (new Vector3(0, -0.35f, 0) + along * (0.35f * along.Y)) * (1 - 0.6f * Turn.Length(fore.X, 0)); across = Turn.Unit(across, Turn.Unit(Vector3.Cross(along, right ? Vector3.UnitY : -Vector3.UnitY), Vector3.UnitX));
            float angle = (float)Math.Acos(Turn.Clamp(Vector3.Dot(fore, along), -1)), want = Turn.Clamp(angle + Turn.Clamp(1.35f - angle, -0.6f, 0.6f), 0.55f, 2.4f);
            return Turn.Frame(along * Turn.Cos(want) + across * Turn.Sin(want), along);
        }

        private void Ready(in ActorFrame f, float walk)
        {
            Grip g = Arsenal.GripOf(f.Weapon) ?? Arsenal.GripOf("sword")!; float still = 1 - walk, k = _armed, low = _low01, dark = _shade, run = Turn.Smooth(1.9f, 3.6f, _speed);
            Stance st = Stances.TryGetValue(g.Name, out Stance found) ? found : Stances["sword"]; float breath = Turn.Sin(_clock * 1.9f + _seed * 6), sway = Turn.Sin(_clock * 0.95f + _seed * 9);
            _leftFoot = st.Left; _rightFoot = st.Right; _leftFootTurn = st.LeftTurn; _rightFootTurn = st.RightTurn;
            // Weight low and between the feet, a slow circling of the point, and breath in the shoulders.
            float ks = k * still * (1 - low); Array.Clear(_v, 0, _v.Length); _v[Key.HipsAt] = sway * 0.007f; _v[Key.HipsAt + 2] = -0.05f * dark; _v[Key.HipsAt + 1] = -st.Sink - 0.055f * dark + breath * 0.0025f; _v[Key.HipTurn + 1] = st.Turn * 0.6f; _v[Key.ChestTurn] = st.Bend + 0.85f * dark + breath * 0.012f; _v[Key.HipTurn] = 0.24f * dark; _v[Key.HeadTurn] = 0; _v[Key.HeadTurn + 2] = 0.12f * dark; _v[Key.ChestTurn + 1] = st.Turn + sway * 0.05f;
            Strike(_v, ks * 0.75f, ks, 0, false);
            Vector3 shoulder = _s.P[_ra], beat = new Vector3(0, 0, Turn.Sin(_phase * Turn.Tau + 1.6f)) * walk;
            Vector3 ready = shoulder + (g.ReadyHand + new Vector3(sway * 0.008f, breath * 0.004f, 0)) * _tall, carry = shoulder + g.CarryHand * _tall + beat * (0.05f * _tall) + new Vector3(-0.02f, 0.045f, -0.02f) * (run * _tall);
            // On the move the arm keeps some of its own swing.
            carry = Vector3.Lerp(carry, _s.At(_rh, _palm), g.TwoHanded ? 0.1f : 0.25f);
            Vector3 aim = Turn.Unit(Vector3.Lerp(g.CarryAim + new Vector3(0, 0.10f * beat.Z * (0.4f + run), 0), g.ReadyAim + new Vector3(sway * 0.05f, breath * 0.03f, 0), still), g.ReadyAim); _edge = Turn.Unit(Vector3.Lerp(_edge, g.Edge, 0.2f), g.Edge);
            // In a crouch the weapon is kept low and ahead, out of the way of knees and belly.
            Vector3 hold = Vector3.Lerp(carry, ready, still); if (low > 0.01f) { hold = Vector3.Lerp(hold, shoulder + new Vector3(0.095f, -0.150f + breath * 0.003f, 0.150f) * _tall + beat * (0.02f * _tall), low); aim = Turn.Unit(Vector3.Lerp(aim, new Vector3(g.Stock ? -0.25f : 0.16f, g.TwoHanded ? 0.10f : 0.02f, 1), low), aim); }
            Wield(hold, aim, 0.25f, k);
            if (g.TwoHanded) { _grips = g.Stock ? 1 : Turn.Smooth(0.1f, 0.6f, still) * (1 - low); _along = g.Fore; _leftElbow = 0.15f; } // One hand carries a spear on the road.
            else if (still > 0.01f && _light < 1) Hand(false, _s.P[_la] + (g.Name == "rapier" ? new Vector3(-0.12f, -0.02f + breath * 0.004f, 0.06f) : new Vector3(-0.085f, -0.135f + breath * 0.004f, 0.165f + sway * 0.006f)) * _tall, 0.35f, ks * 0.85f * (1 - _light)); // Held away from the body, for balance and to be in the way.
        }

        /// <summary>A long weapon that nobody expects to need: a staff while standing, and leaning ahead on the road.</summary>
        private void Burden(float walk, float k)
        {
            float run = Turn.Smooth(2.2f, 4, _speed), beat = Turn.Sin(_phase * Turn.Tau + 1.6f) * walk; Vector3 rest = new Vector3(0.07f, -0.14f, 0.15f), road = Vector3.Lerp(new Vector3(0.07f, -0.13f, 0.12f + 0.035f * beat), new Vector3(0.085f, -0.20f, 0.03f + 0.05f * beat), run);
            Vector3 aim = Vector3.Lerp(Vector3.Lerp(new Vector3(0.03f, 1, 0.02f), new Vector3(0.05f, 0.95f, 0.22f - 0.08f * beat), walk), new Vector3(0.0f, 0.16f + 0.05f * beat, 1), run * walk); if (_leans) aim = new Vector3(0.03f, 1, (0.20f * beat - 0.06f) * walk); _edge = -Vector3.UnitZ; Wield(_s.P[_ra] + Vector3.Lerp(rest, road, walk) * _tall, Turn.Unit(aim, Vector3.UnitY), 0.15f, k);
        }

        private void Guard(in ActorFrame f, float walk)
        {
            Grip g = Arsenal.GripOf(f.Weapon) ?? Arsenal.GripOf("sword")!; if (g.Name == "rapier") { Parry(f, walk); return; }
            Stance st = Stances.TryGetValue(g.Name, out Stance found) ? found : Stances["sword"]; float k = Math.Max(_guard, 0.3f), still = 1 - walk, breath = Turn.Sin(_clock * 2.4f);
            _leftFoot = st.Left + new Vector2(-0.030f, 0.085f); _rightFoot = st.Right + new Vector2(0.035f, -0.095f - 0.06f * _brunt); _leftFootTurn = 0; _rightFootTurn = st.RightTurn;
            Array.Clear(_v, 0, _v.Length); float give = _brunt, fresh = Turn.Smooth(0.30f, 0.08f, f.ActTime); _v[Key.HipsAt + 1] = -0.125f - 0.045f * give - 0.02f * fresh; _v[Key.HipsAt + 2] = -0.015f - 0.075f * give + 0.05f * fresh; _v[Key.HipTurn + 1] = 0.3f; _v[Key.ChestTurn] = 0.27f + breath * 0.01f - 0.16f * give + 0.08f * fresh; _v[Key.ChestTurn + 1] = 0.16f - 0.25f * fresh + 0.15f * give; _v[Key.HeadTurn] = 0.05f; Strike(_v, k, k * still, 0, false);
            // The first moments are the parry: the weapon is thrown out to meet the blow, and then drawn in behind which the body waits.
            float t = f.ActTime, meet = Turn.Smooth(0, 0.07f, t) * Turn.Smooth(0.34f, 0.10f, t), beat = _brunt; Vector3 shoulder = _s.P[_ra]; _edge = Turn.Unit(new Vector3(0, 0.2f, 1), Vector3.UnitZ);
            Vector3 hand = g.GuardHand + new Vector3(-0.02f * meet, 0.030f + 0.035f * meet + breath * 0.003f + 0.015f * beat, 0.045f + 0.060f * meet - 0.085f * beat), aim = Turn.Unit(g.GuardAim + new Vector3(0.10f * meet, 0.28f * meet + 0.22f * beat, 0.16f * meet - 0.3f * beat), Vector3.UnitY);
            Wield(shoulder + hand * _tall, aim, 0.55f, k);
            // The other hand takes its share of the weight: on the haft, or flat against the blade. A knife leaves it free.
            if (g.TwoHanded || g.Name != "knife" && _light < 0.3f) { _grips = 1; _along = g.Name == "axe" ? 0.38f : g.Name == "sword" ? 0.52f : g.Stock ? 0.4f : 0.5f; _leftElbow = 0.5f; }
            else Hand(false, _s.P[_la] + new Vector3(0.02f, -0.10f, 0.17f) * _tall, 0.3f, k * (1 - _light));
        }

        private readonly struct Stance { public readonly Vector2 Left, Right; public readonly float RightTurn, Sink, Bend, Turn, LeftTurn; public Stance(float lx, float lz, float rx, float rz, float rightTurn, float sink, float bend, float turn, float leftTurn = -0.05f) { LeftTurn = leftTurn; Left = new Vector2(lx, lz); Right = new Vector2(rx, rz); RightTurn = rightTurn; Sink = sink; Bend = bend; Turn = turn; } }
        private static readonly Dictionary<string, Stance> Stances = new Dictionary<string, Stance>
        {
            ["sword"] = new Stance(-0.075f, 0.09f, 0.085f, -0.09f, 0.55f, 0.030f, 0.06f, 0.28f), ["knife"] = new Stance(-0.08f, 0.08f, 0.09f, -0.07f, 0.45f, 0.052f, 0.15f, 0.22f), ["axe"] = new Stance(-0.09f, 0.08f, 0.10f, -0.09f, 0.6f, 0.040f, 0.10f, 0.35f),
            ["rapier"] = new Stance(RapierBlows.BackX, RapierBlows.BackZ, RapierBlows.FrontX, RapierBlows.FrontZ, 0, 0.055f, 0.04f, RapierBlows.Side, RapierBlows.BackTurn),
            ["spear"] = new Stance(-0.09f, 0.13f, 0.11f, -0.13f, 0.95f, 0.055f, 0.08f, 0.95f), ["crossbow"] = new Stance(-0.08f, 0.09f, 0.10f, -0.09f, 0.75f, 0.022f, 0.06f, 0.5f),
        };

        /// <summary>The last word on both hands, the weapon and the lamp, once the feet stand where they belong.</summary>
        private void Hold(in ActorFrame f, string act, float walk, float dt)
        {
            string? weapon = _style.Holds ?? f.Weapon; Grip? g = Arsenal.GripOf(weapon); bool limp = Single.IsDead(act) || act == "thrown" || act == "down" || act == "drag", rolls = _single == Single.Roll;
            if (weapon != _weapon) { _weapon = weapon; _drawn = g?.StowJoint == null || _hot > 0 ? 1 : 0; }
            Vector3 at0 = _s.P[_la] + new Vector3(-0.055f, -0.06f, 0.165f) * _tall; bool wants = g != null && (g.StowJoint == null || _art != null && _held ||  _hot > 0 && !(_single != null && !_single.Free)); bool strikes = Blow != null, free = strikes || _art != null;
            _drawn = Turn.Clamp(_drawn + (wants ? dt / (strikes ? 0.1f : 0.45f) : -dt / 0.6f));

            _swings = Turn.Damp(_swings, free ? 1 : 0, 16, dt); if (free) _freeHand = Turn.Damp(_freeHand == Vector3.Zero ? at0 : _freeHand, _v[Key.LeftHold] > 0.5f ? at0 : Three(_v, Key.LeftAt) * _tall, 22, dt);
            // The lamp hangs from a bent arm, clear of the knee, and swings with its own weight.
            _light = Turn.Damp(_light, f.Lantern && !limp && !rolls && _set < 0.3f && !_style.HasHook ? 1 : 0, 9, dt);
            if (_light > 0.01f)
            {
                float beat = Turn.Cos(_phase * Turn.Tau) * walk; Vector3 hang = LanternName == "bucket" ? new Vector3(-0.080f, -0.285f, 0.020f) : LanternName == "basket" ? new Vector3(-0.115f, -0.180f, 0.120f) : new Vector3(-0.055f, -0.15f, 0.165f), at = _s.P[_la] + (hang + new Vector3(0, 0.09f * _swings + 0.006f * beat, -0.012f * beat)) * _tall;
                if (_swings > 0.01f) at = Vector3.Lerp(at, _freeHand, 0.45f * _swings);
                Hand(false, at, 0.25f, _light);
            }

            if (g != null && _drawn < 1 && g.StowJoint != null)
            {
                // Halfway through drawing or sheathing the hand is at the hilt.
                float reach = Turn.Sin(_drawn * Turn.Pi); if (reach > 0.02f && !limp && !strikes) Hand(true, _s.P[_ra] + (BringsLauncher && g.StowJoint == "Hips" ? g.StowReach + LowerReach : g.StowReach) * _tall, 0.5f, reach);
            }
            Carry(f, act, walk, dt);
            if (!f.Far && !f.Loose && !limp && !rolls) Clear(strikes, walk, dt);
            // In a roll the lamp is held out to the side, along the axis that the body goes round.
            _out = rolls && f.Lantern ? Turn.Smooth(0, 0.08f, _singleTime) * (1 - Turn.Smooth(0.44f, 0.56f, _singleTime)) : 0; if (_out > 0 && !_style.HasHook) Hand(false, _s.P[_la] + new Vector3(-0.30f, 0, 0) * _tall, 0.2f, _out);

            Harness(dt); Wind();
            if (g != null)
            {
                // Through a roll the weapon lies along the axis of the roll, which stays level while the body goes round it.
                Quaternion turn = Quaternion.Normalize(_s.R[_rh] * _toolTurn); Vector3 at = _s.At(_rh, _palm);
                if (rolls) { Quaternion flat = Turn.Frame(Vector3.UnitX, Vector3.Transform(Vector3.UnitZ, turn)); turn = Turn.Blend(turn, flat, Turn.Smooth(0, 0.1f, _singleTime) * (1 - Turn.Smooth(0.44f, 0.56f, _singleTime))); }
                float hold = Turn.Smooth(0.42f, 0.68f, _drawn); (Vector3 rest, Quaternion lies) = g.StowJoint != null ? Leather(g, limp || rolls, dt) : default; if (g.StowJoint == "Spine" && hold > 0.5f) Sheath.Shown = false; // Empty loops lie flat, and the strap is enough.
                if (hold < 1 && g.StowJoint != null)
                {
                    at = Vector3.Lerp(rest, at, hold); if (g.StowJoint != "Hips") at += new Vector3(1.15f, 0.25f, 0) * (hold * (1 - hold) * _tall); // Round the shoulder, not through the head.
                    turn = Turn.Blend(lies, turn, g.StowJoint == "Hips" ? hold : hold * hold);
                }
                if (!f.Loose && !limp && _style.Holds == null && (hold > 0.02f && g.StowJoint == "Hips" || hold > 0.5f || g.StowJoint == null)) turn = Avoid(at, turn, g, hold, dt, ref _clearAxis, ref _fresh);
                if (limp && act != "drag" && (_drawn >= 0.5f || _dropped)) Drop(f, g, ref at, ref turn, dt); else { Weapon = new Held { Place = Level(at, ref turn, g), Turn = turn, Shown = true }; }
                bool grips = _grips > 0.02f && !_style.HasHook && _light < 0.5f && !limp && !rolls && _drawn > 0.6f; _shownBoth = Turn.Damp(_shownBoth, grips ? _grips : 0, 16, dt);
                if (_shownBoth > 0.02f) { _shownAlong = _shownBoth < 0.05f ? _along : Turn.Damp(_shownAlong, _along, strikes ? 40 : 14, dt); LeftOn(at, turn, _shownAlong, _shownBoth, g.Stock); }
            }
            else Weapon.Shown = false;
            if (g?.StowJoint == null) Sheath.Shown = false; if (g?.StowJoint != "Spine") Strap.Shown = false;
            if (!f.Far && !f.Loose && !limp && !rolls) { Elbow(true, g, ref _elbowRight, dt); Elbow(false, g, ref _elbowLeft, dt); }
            Lamp(f, dt, limp); Bring(f, limp);
        }

        private float _elbowLeft, _elbowRight;
        private static float Deep(in Capsule c, Vector3 a, Vector3 b) => Math.Max(0, c.Depth(a, b, 0.015f, out _));
        /// <summary>
        /// Swings an elbow about the line from the shoulder to the wrist until neither it nor the forearm lies in the body.
        /// The hand, and whatever it holds, stays where it is.
        /// </summary>
        private void Elbow(bool right, Grip? g, ref float shown, float dt)
        {
            int up = right ? _ra : _la, mid = right ? _rf : _lf, end = right ? _rh : _lh; float sign = right ? 1 : -1, best = float.MaxValue, want = 0, size = _tall / 1.86f; Vector3 tip = Vector3.Zero, butt = tip, aim = tip; bool minds = g != null && Weapon.Shown && !Weapon.Loose && _drawn > 0.6f;
            if (minds) { aim = Vector3.Transform(Vector3.UnitY, Weapon.Turn); tip = Weapon.Place + aim * (g!.Tip * size); butt = Weapon.Place - aim * (g.Butt * size); }
            Vector3 at = _s.P[up], wrist = _s.P[end], line = Turn.Unit(wrist - at, -Vector3.UnitY), bone = _s.P[mid] - at;
            for (int i = -7; i <= 7; i++)
            {
                float turn = i * 0.2f; Vector3 elbow = at + Vector3.Transform(bone, Turn.Vector(line * turn)), fore = Vector3.Lerp(elbow, wrist, 0.5f);
                float cost = Coat(elbow, sign, 1).Length() + Coat(fore, sign, 1).Length() + Coat(Vector3.Lerp(at, elbow, 0.75f), sign, 1).Length() * 0.5f + Math.Abs(turn) * 0.02f * _tall + Math.Abs(turn - shown) * 0.008f * _tall;
                if (minds)
                {
                    // Past the fist the shaft goes by the arm and not through it.
                    float near = 0.13f * size; Capsule high = new Capsule(at, elbow, _rig.Limbs.Z), low = new Capsule(elbow, Vector3.Lerp(elbow, wrist, 0.7f), _rig.Limbs.W);
                    if (g!.Butt * size > near) cost += Deep(high, Weapon.Place - aim * near, butt) + Deep(low, Weapon.Place - aim * near, butt); if (!right) cost += Deep(high, Weapon.Place + aim * near, tip) + Deep(low, Weapon.Place + aim * near, tip) * 0.5f;
                }
                if (cost < best) { best = cost; want = turn; }
            }
            shown = Turn.Damp(shown, want, 14, dt); if (Math.Abs(shown) < 1e-3f) return;
            Quaternion keep = _s.R[end]; _s.Rotate(up, Turn.Vector(line * shown)); _s.Orient(end, keep);
        }

        /// <summary>A left hand that cannot reach its place slides along the haft to the nearest one that it can.</summary>
        private float Within(Vector3 at, Vector3 aim, float along)
        {
            Vector3 d = at - _s.P[_la]; float reach = (_s.Span(_la, _lf) + _s.Span(_lf, _lh)) * 1.02f, b = -Vector3.Dot(d, aim), rest = reach * reach - (d.LengthSquared() - b * b); if (rest <= 0) return b; float half = (float)Math.Sqrt(rest); return Turn.Clamp(along, b - half, b + half);
        }

        private void LeftOn(Vector3 at, Quaternion turn, float along, float k, bool stock)
        {
            Vector3 aim = Vector3.Transform(Vector3.UnitY, turn); _slid = k < 0.05f ? Within(at, aim, along * _tall / 1.86f) : Turn.Damp(_slid, Within(at, aim, along * _tall / 1.86f), 38, _dt); along = _slid; Vector3 palm = at + aim * along + (stock ? Vector3.Transform(new Vector3(0, 0, -0.03f), turn) : Vector3.Zero), from = _s.P[_lh]; Quaternion own = _s.R[_lh];
            Shrug(false, palm, k); Vector3 pole = Pole(false, _leftElbow, palm), fore = Turn.Unit(palm - (_s.P[_la] + _s.P[_lf]) / 2, Vector3.UnitZ); Quaternion hand = own;
            for (int i = 0; i < 3; i++) { hand = Fist(fore, aim, false); _s.Reach(_la, _lf, _lh, Vector3.Lerp(from, palm - Vector3.Transform(_palm, hand), k), pole, 1 - k); fore = Turn.Unit(_s.P[_lh] - _s.P[_lf], fore); }
            _s.Orient(_lh, Turn.Blend(own, hand, k));
        }

        // --- Putting away --------------------------------------------------------------------------------------------

        private string? _stowedFor; private Vector3 _stowAt; private Quaternion _stowTurn = Quaternion.Identity;
        private (Vector3, Quaternion) Stowed(Grip g)
        {
            int j = _rig.Of(g.StowJoint!);
            if (_stowedFor != g.Name)
            {
                _stowedFor = g.Name; Vector3 place = g.StowAt, lean = g.StowAim, edge = g.StowEdge; if (BringsLauncher && g.StowJoint == "Hips") { place = BesideIron; lean = AlongHip; edge = Vector3.Cross(AlongHip, Vector3.UnitX); }
                float y = place.Y * _tall; Slice s = Outline(y); Vector3 at = g.StowJoint == "Hips" ? new Vector3(-(s.Side + place.X * -_tall * 0.5f), y, place.Z * _tall) : new Vector3(g.StowAt.X * _tall, y, s.Back + g.StowAt.Z * _tall);
                Vector3 aim = Turn.Unit(lean, Vector3.UnitY); at += Room(g, at, aim); _stowAt = _s.RestLocal(j, at); _stowTurn = _s.RestLocal(j, Turn.Frame(aim, g.Stock ? -Vector3.UnitZ : Vector3.Cross(-edge, aim)));
            }
            return (_s.At(j, _stowAt), Quaternion.Normalize(_s.R[j] * _stowTurn));
        }

        /// <summary>Beside an iron arm there is room only for what hangs low and close to the hip, with the hilt before the barrel and the point behind it.</summary>
        private static readonly Vector3 BesideIron = new Vector3(-0.02f, 0.515f, 0.084f), AlongHip = new Vector3(-0.166f, -0.62f, -0.70f), LowerReach = new Vector3(0, -0.045f, 0.02f);

        /// <summary>How far a weapon must stand off from the clothes at rest, so that no part of it lies inside them.</summary>
        private Vector3 Room(Grip g, Vector3 at, Vector3 aim)
        {
            float size = _tall / 1.86f, most = 0, thick = 0.034f * size; bool side = g.StowJoint == "Hips"; if (side) thick += Skirt;
            for (int i = 0; i <= 12; i++)
            {
                Vector3 p = at + aim * (Turn.Mix(-g.Butt, Math.Min(g.Tip, side ? 0.55f : g.Tip), i / 12f) * size); if (p.Y < _rig.Shape[0].Y) continue; Slice s = Outline(p.Y);
                if (!side) { if (Math.Abs(p.X) < s.Side) most = Math.Max(most, p.Z - ((Math.Abs(p.X) < 0.09f * _tall ? s.Rear : s.Back) - thick)); continue; }
                float deep = p.Z > 0 ? s.Front : -s.Back, z = p.Z / Math.Max(0.05f, deep + thick); if (Math.Abs(z) < 1) most = Math.Max(most, p.X + (s.Side + thick) * (float)Math.Sqrt(1 - z * z));
            }
            return side ? new Vector3(-Math.Min(most, 0.12f * _tall), 0, 0) : new Vector3(0, 0, -Math.Min(most, 0.14f * _tall));
        }

        private Slice Outline(float y)
        {
            Slice[] s = _rig.Shape; if (s.Length == 0) return new Slice(y, 0.1f * _tall, 0.07f * _tall, -0.07f * _tall);
            for (int i = 1; i < s.Length; i++) if (y <= s[i].Y) { float t = Turn.Clamp((y - s[i - 1].Y) / (s[i].Y - s[i - 1].Y)); return new Slice(y, Turn.Mix(s[i - 1].Side, s[i].Side, t), Turn.Mix(s[i - 1].Front, s[i].Front, t), Turn.Mix(s[i - 1].Back, s[i].Back, t), Turn.Mix(s[i - 1].Rear, s[i].Rear, t)); }
            return s[s.Length - 1];
        }

        // --- Out of the way ------------------------------------------------------------------------------------------

        /// <summary>Keeps both hands and forearms outside the trunk, the coat, the legs and the head.</summary>
        private void Clear(bool strikes, float walk, float dt)
        {
            for (int side = 0; side < 2; side++)
            {
                bool right = side == 1; int hand = right ? _rh : _lh, mid = right ? _rf : _lf, up = right ? _ra : _la; float sign = right ? 1 : -1, iron = !right && BringsLauncher ? Bulk * _tall : 0, own = 0.028f * _tall + iron; Vector3 push = Vector3.Zero, outward = Turn.Unit(new Vector3(sign, 0, 0.5f), Vector3.UnitX);
                Vector3 wrist = _s.P[hand], palm = _s.At(hand, _palm * 1.5f), fore = Vector3.Lerp(_s.P[mid], wrist, 0.55f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = (i == 0 ? wrist : i == 1 ? palm : fore) + push;
                    push += Coat(p, sign, strikes ? 0.75f : 1, iron);
                    foreach (int part in HandSolids) { Vector3 q = _body.Parts[part].Push(p, own + (part >= Body.LeftThigh ? Skirt : 0), outward); if (part != Body.Head && q.X * sign < 0 && Math.Abs(p.X) < 0.09f * _tall && !strikes) q.X = -q.X; push += q; p += q; }
                }
                if (!right && _light > 0.05f) for (int i = 1; i <= 2; i++)
                {
                    // The lamp hangs below the fist and needs more room than the fist itself.
                    Vector3 p = palm + push - new Vector3(0, i * 0.19f, 0); push += (Coat(p, sign, 1, _lampWide) + _body.Parts[Body.LeftThigh].Push(p, _lampWide, outward) + _body.Parts[Body.LeftShin].Push(p, _lampWide, outward)) * _light;
                }
                if (palm.Y + push.Y < own) push.Y = own - palm.Y;
                ref Vector3 shown = ref (right ? ref _pushRight : ref _pushLeft); shown = Turn.Damp(shown, push, 26, dt); if (shown.LengthSquared() < 1e-7f) continue;
                Quaternion keep = _s.R[hand]; _s.Reach(up, mid, hand, wrist + shown, Pole(right, 0.3f, wrist + shown), 0.97f); _s.Orient(hand, keep);
            }
        }
        /// <summary>By how much the drum of a launcher is thicker than a hand.</summary>
        private const float Bulk = 0.032f;
        /// <summary>Room that the coat takes where it lies over a raised thigh.</summary>
        private float Skirt => _rig.Chains.Length > 0 && _rig.Chains[0].Loop >= 0 ? _rig.Chains[0].Radius + 0.012f * _tall : 0;
        private static readonly int[] HandSolids = { Body.Belly, Body.Trunk, Body.Head, Body.LeftThigh, Body.RightThigh };

        /// <summary>The way out of the outline of the clothes, which is wider than the body below the belt.</summary>
        private Vector3 Coat(Vector3 p, float sign, float size, float more = 0)
        {
            float rise = _s.P[_hips].Y - _h, y = p.Y - rise; if (y > _s.P[_neck].Y - rise || y < _rig.Shape[0].Y - 0.05f * _tall) return Vector3.Zero;
            Slice s = Outline(y); Vector3 mid = Vector3.Lerp(_s.P[_hips], _s.P[_neck], Turn.Clamp((p.Y - _s.P[_hips].Y) / Math.Max(0.1f, _s.P[_neck].Y - _s.P[_hips].Y)));
            float rx = (s.Side * 0.92f + 0.014f * _tall) * size + more, front = (s.Front * 0.95f + 0.014f * _tall) * size + more, back = (-s.Back * 0.95f + 0.014f * _tall) * size + more, x = (p.X - mid.X) / rx, dz = p.Z - mid.Z, z = dz / (dz > 0 ? front : back), e = (float)Math.Sqrt(x * x + z * z); if (e >= 1) return Vector3.Zero;
            // A hand that is inside comes out on its own side, or to the front when it was there already.
            float ux = x, uz = z; if (z > 0.35f) uz = Math.Max(uz, 0.7f); else if (x * sign < 0.2f) ux = 0.4f * sign; float l = Math.Max(0.05f, (float)Math.Sqrt(ux * ux + uz * uz));
            return new Vector3(ux / l * rx + mid.X - p.X, 0, uz / l * (uz > 0 ? front : back) + mid.Z - p.Z) * Turn.Smooth(1, 0.85f, e);
        }

        /// <summary>Turns a weapon away wherever it would pass through the one who holds it. Hardly ever needed, since the blows are laid out clear of the body.</summary>
        private Quaternion Avoid(Vector3 at, Quaternion turn, Grip g, float hold, float dt, ref Vector3 shown, ref bool fresh)
        {
            Vector3 aim = Vector3.Transform(Vector3.UnitY, turn), start = aim; float size = _tall / 1.86f;
            for (int pass = 0; pass < 3; pass++)
            {
                float worst = 0.002f; Vector3 axis = Vector3.Zero;
                for (int i = 0; i < Body.Count - 1; i++)
                {
                    if (i == Body.RightArm || hold < 0.5f && i != Body.LeftThigh && i != Body.RightThigh && i != Body.LeftShin && i != Body.RightShin) continue;
                    for (int end = 0; end < 2; end++)
                    {
                        float length = (end == 0 ? g.Tip : g.Butt) * size, near = 0.12f * size; if (length < near + 0.02f) continue; Vector3 d = end == 0 ? aim : -aim, a = at + d * near, b = at + d * length;
                        float thick = 0.012f * size + (i == Body.LeftThigh || i == Body.RightThigh ? Skirt : 0), deep = _body.Parts[i].Depth(a, b, thick, out float along); if (deep <= worst) continue;
                        Vector3 p = a + (b - a) * along, away = _body.Parts[i].Push(p, thick, Vector3.UnitZ); float arm = near + (length - near) * along; Vector3 q = Vector3.Cross(d, away); worst = deep; axis = Turn.Limit(Turn.Unit(q, Vector3.UnitX) * (deep / arm * 1.1f), 0.6f);
                    }
                }
                // The outline of the clothes is wider than the trunk behind it.
                if (hold > 0.5f) for (int end = 0; end < 2; end++) for (int i = 1; i <= 4; i++)
                {
                    float length = (end == 0 ? g.Tip : g.Butt) * size, arm = Turn.Mix(0.12f * size, Math.Min(length, 0.9f * size), i / 4f); if (length < 0.2f * size) continue; Vector3 d = end == 0 ? aim : -aim, p = at + d * arm; if (p.Y < _s.P[_hips].Y - 0.05f * _tall) continue;
                    Vector3 away = Coat(p, p.X < 0 ? -1 : 1, 1); float deep = away.Length(); if (deep <= worst) continue; worst = deep; axis = Turn.Limit(Turn.Unit(Vector3.Cross(d, away), Vector3.UnitX) * (deep / arm * 1.1f), 0.6f);
                }
                if (axis == Vector3.Zero) break; aim = Vector3.Transform(aim, Turn.Vector(axis));
            }
            Vector3 want = Turn.Angle(Turn.Arc(start, aim)); shown = fresh ? want : Turn.Damp(shown, want, want.LengthSquared() > shown.LengthSquared() ? 45 : 14, dt);
            fresh = false; return shown.LengthSquared() < 1e-7f ? turn : Quaternion.Normalize(Turn.Vector(shown) * turn);
        }

        /// <summary>Neither end of a weapon goes into the ground. It tips up about the hand.</summary>
        private Vector3 Level(Vector3 at, ref Quaternion turn, Grip g)
        {
            if (at.Y < 0.04f) at.Y = 0.04f; Vector3 aim = Vector3.Transform(Vector3.UnitY, turn); float size = _tall / 1.86f, low = at.Y - 0.025f; bool tip = -aim.Y * g.Tip * size > low, butt = aim.Y * g.Butt * size > low; if (!tip && !butt) return at;
            // A staff that stands on the ground slides up through the hand instead.
            if (butt && aim.Y > 0.85f) { at.Y += aim.Y * g.Butt * size - low; return at; }
            float length = (tip ? g.Tip : g.Butt) * size, y = (tip ? -1 : 1) * Math.Min(1, low / length), flat = Math.Max(0.05f, Turn.Length(aim.X, aim.Z)), k = (float)Math.Sqrt(1 - y * y) / flat;
            turn = Quaternion.Normalize(Turn.Arc(aim, new Vector3(aim.X * k, y, aim.Z * k)) * turn); return at;
        }

        // --- Letting go ----------------------------------------------------------------------------------------------

        private Vector3 _dropPlace, _dropSpeed; private Quaternion _dropTurn = Quaternion.Identity; private float _dropTime;
        /// <summary>The weapon leaves the hand of whoever falls, and comes to lie beside them.</summary>
        private void Drop(in ActorFrame f, Grip g, ref Vector3 at, ref Quaternion turn, float dt)
        {
            if (!_dropped && f.ActTime < 0.28f) { Weapon = new Held { Place = Level(at, ref turn, g), Turn = turn, Shown = true }; return; }
            Quaternion face = Turn.Yaw(f.Yaw);
            if (!_dropped)
            {
                _dropped = true; _dropTime = 0; _dropPlace = f.Place + Vector3.Transform(at, face); _dropTurn = Quaternion.Normalize(face * turn); _dropSpeed = Vector3.Transform(new Vector3(0.9f, 0.6f, 0.7f), face);
                if (f.ActTime > 1.5f) { _dropPlace.Y = f.Place.Y; _dropSpeed = Vector3.Zero; }
            }
            _dropTime += dt; _dropSpeed.Y -= 9.8f * dt; _dropPlace += _dropSpeed * dt; float rest = f.Place.Y + 0.025f;
            if (_dropPlace.Y < rest) { _dropPlace.Y = rest; _dropSpeed = new Vector3(_dropSpeed.X * 0.5f, _dropSpeed.Y < -1 ? -_dropSpeed.Y * 0.25f : 0, _dropSpeed.Z * 0.5f); }
            Vector3 aim = Vector3.Transform(Vector3.UnitY, _dropTurn), flat = Turn.Unit(new Vector3(aim.X, 0, aim.Z), Vector3.UnitZ); _dropTurn = Turn.Blend(_dropTurn, Quaternion.Normalize(Turn.Arc(aim, flat) * _dropTurn), Turn.Pull(_dropPlace.Y <= rest + 0.05f ? 22 : 5, dt));
            // It comes to lie on its broad side, or the head of an axe would stand in the earth.
            Vector3 broad = Vector3.Transform(g.Name == "crook" ? Vector3.UnitX : Vector3.UnitZ, _dropTurn), lies = Vector3.UnitY * (broad.Y < 0 ? -1 : 1); _dropTurn = Turn.Blend(_dropTurn, Quaternion.Normalize(Turn.Arc(broad, lies) * _dropTurn), Turn.Pull(_dropPlace.Y <= rest + 0.05f ? 22 : 3, dt));
            Weapon = new Held { Place = Vector3.Transform(_dropPlace - f.Place, Quaternion.Conjugate(face)), Turn = Quaternion.Normalize(Quaternion.Conjugate(face) * _dropTurn), Shown = true, Loose = true };
        }

        // --- The lamp ------------------------------------------------------------------------------------------------

        /// <summary>Half the width of the lamp and its length below the ring, in metres.</summary>
        private float _lampWide = 0.09f, _lampLong = 0.42f;
        private float _out;
        private Vector3 _lampAt, _lampSpeed; private Vector2 _swing, _swingSpeed; private bool _lampBorn;
        private Vector3 _lampAim;
        private static readonly int[] LampSolids = { Body.Belly, Body.Trunk, Body.Head, Body.LeftThigh, Body.RightThigh, Body.LeftShin, Body.RightShin, Body.RightArm };
        private void Lamp(in ActorFrame f, float dt, bool limp)
        {
            _lightShown = _light; Lantern.Shown = f.Lantern; if (!f.Lantern) { _lampBorn = false; _lampAim = Vector3.Zero; return; }
            Vector3 ring = _style.HasHook ? BeltRing() : _s.At(_lh, _palm); Quaternion face = Turn.Yaw(f.Yaw); Vector3 world = f.Place + Vector3.Transform(ring, face);
            if (!_lampBorn) { _lampBorn = true; _lampAt = world; _lampSpeed = Vector3.Zero; }
            // The hand in the world, so that stopping and turning move the lamp as well as each step.
            Vector3 speed = Turn.Limit((world - _lampAt) / dt, 12), push = Turn.Limit((speed - _lampSpeed) / Math.Max(dt, 0.004f), 26); _lampSpeed = Vector3.Lerp(_lampSpeed, speed, Turn.Pull(40, dt)); _lampAt = world; push = Vector3.Transform(push, Quaternion.Conjugate(face));
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.012f)); float q = dt / n; var pull = new Vector2(push.X, push.Z);
            for (int i = 0; i < n; i++) { _swingSpeed += (-_swing * 27 - _swingSpeed * 1.9f - pull * 0.95f) * q; _swing += _swingSpeed * q; float l = _swing.Length(); if (l > 0.75f) { _swing *= 0.75f / l; _swingSpeed *= 0.6f; } }
            Quaternion turn = Turn.Vector(new Vector3(-_swing.Y, 0, _swing.X)); Vector3 hang = Vector3.Transform(-Vector3.UnitY, turn), aim = Vector3.Lerp(hang, _style.HasHook ? Vector3.UnitX : -Vector3.UnitX, _out), aside = Turn.Unit(new Vector3(ring.X - _s.P[_hips].X, 0, ring.Z - _s.P[_hips].Z), -Vector3.UnitX);
            // It leans away from whatever it would swing into, and lies down on the ground when the hand is low.
            if (_out < 0.5f && !f.Far) for (int pass = 0; pass < 2; pass++) for (int i = 1; i <= 2; i++)
            {
                float along = i * 0.17f; Vector3 p = ring + aim * along, clear = limp ? Vector3.Zero : Coat(p, _style.HasHook ? 1 : -1, 1, _lampWide * 0.8f); foreach (int part in LampSolids) clear += _body.Parts[part].Push(p + clear, _lampWide, aside); if (!limp) clear += OffCoat(p + clear, _lampWide * 0.75f); aim = Turn.Unit(aim + clear / along, aim);
            }
            float room = Math.Max(0, ring.Y - 0.03f), reach = _lampLong + 0.02f, sink = -aim.Y * reach;
            if (sink > room)
            {
                Vector3 flat = Turn.Unit(new Vector3(aim.X, 0, aim.Z) + aside * 0.5f, aside); float down = Math.Max(0, (room - _lampWide) / _lampLong); aim = flat * (float)Math.Sqrt(1 - down * down) - Vector3.UnitY * down;
            }
            _lampAim = _lampAim == Vector3.Zero ? aim : Turn.Unit(Vector3.Lerp(_lampAim, aim, Turn.Pull(35, dt)), aim);
            if (ring.Y < _lampWide) ring.Y = _lampWide; Lantern.Place = ring; Lantern.Turn = Quaternion.Normalize(Turn.Arc(hang, _lampAim) * turn);
        }

        /// <summary>The way out of the coat as it hung a frame ago. A skirt that swings out at a stop pushes the lamp along.</summary>
        private Vector3 OffCoat(Vector3 p, float wide)
        {
            Vector3 push = Vector3.Zero; Vector3 mid = _s.P[_hips];
            foreach (ChainInfo c in _rig.Chains)
            {
                if (c.Loop < 0 || _s.Parent(c.Joints[0]) != _hips) continue;
                for (int k = 0; k < c.Joints.Length; k++)
                {
                    int j = c.Joints[k]; Vector3 a = _s.P[j], b = k + 1 < c.Joints.Length ? _s.P[c.Joints[k + 1]] : _s.At(j, c.Tip); if (p.Y > a.Y + wide || p.Y < Math.Min(a.Y, b.Y) - wide) continue;
                    // Clothes count as filled: whatever is nearer to the middle than the cloth is inside.
                    float t = Turn.Clamp((a.Y - p.Y) / Math.Max(0.02f, a.Y - b.Y)); Vector3 q = Vector3.Lerp(a, b, t), o = new Vector3(q.X - mid.X, 0, q.Z - mid.Z); float r = o.Length(); if (r < 0.03f) continue; o /= r;
                    var d = new Vector3(p.X - mid.X, 0, p.Z - mid.Z); float side = Math.Abs(d.X * o.Z - d.Z * o.X), along = Vector3.Dot(d, o); if (along < 0 || side > 0.42f * r + 0.02f) continue;
                    float deep = r + wide - along; if (deep > push.Length()) push = o * deep;
                }
            }
            return push;
        }

        // --- Passing the time ----------------------------------------------------------------------------------------

        private string _pastime = "";
        /// <summary>What people do with their hands while they wait, or while they work.</summary>
        private void Pastime(in ActorFrame f, float walk)
        {
            Blow? b = Pastimes.Of(Trade, _clock, _seed, out string name); if (walk < 0.02f) _pastime = name; if (b == null || _pastime != name) return;
            Track t = Pastimes.TrackOf(b); t.Sample(Turn.Repeat(_clock * (0.92f + _seed * 0.16f) / t.Warn) * t.Warn, _v); _s.Shift(Three(_v, Key.HipsAt) * (_tall * (1 - walk))); Strike(_v, 1 - walk, 0, 1 - walk, false);
        }
        /// <summary>Work that this person does when nobody talks to them. See <see cref="Pastimes"/>.</summary>
        public string Trade = "";
    }
}

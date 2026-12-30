#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>The state of keys, sticks and pointer in one frame, before it means anything.</summary>
    public struct RawInput
    {
        /// <summary>Right and up on the screen, each from -1 to 1.</summary>
        public double MoveX, MoveY;
        /// <summary>The right stick, in the same directions.</summary>
        public double AimX, AimY;
        public bool Gamepad;
        /// <summary>Where the pointer meets the ground, in the space of the rules. Null when it does not.</summary>
        public GroundPoint? Pointer;
        /// <summary>Held now, or pressed since the last frame however shortly.</summary>
        public Buttons Held, Pressed;
    }

    /// <summary>Something that a gamepad may aim at.</summary>
    public struct AimTarget { public double X, Z, Distance; }

    /// <summary>
    /// Turns raw input into what the simulation is asked for. Frames and steps do not keep the same time, so a press is
    /// kept until a step has used it.
    /// </summary>
    public sealed class IntentMaker
    {
        private const double StickAim = 0.35, StickMove = 0.18;
        /// <summary>How long a press waits for an action that is still under way, so that a chain need not be timed to the frame.</summary>
        private const double Patience = 0.28;
        private const Buttons Strokes = Buttons.Light | Buttons.Heavy, Patient = Strokes | Buttons.Dodge;

        private RawInput _raw;
        private double _view, _waited, _x, _z;
        private Buttons _pressed, _held, _last;
        private bool _wasStill = true;

        /// <summary>Where the player aims, as a yaw of the rules.</summary>
        public double Yaw { get; set; }

        /// <summary>The direction on the ground that a direction on the screen means.</summary>
        /// <param name="view">Yaw on the ground that points up the screen.</param>
        public static GroundPoint OnGround(double right, double up, double view)
        {
            double s = Math.Sin(view), c = Math.Cos(view), length = Math.Max(1, Math.Sqrt(right * right + up * up));
            return new GroundPoint((s * up - c * right) / length, (c * up + s * right) / length);
        }

        /// <summary>Called every frame.</summary>
        /// <param name="body">Null before the first snapshot.</param>
        /// <param name="lockOn">What to help a gamepad aim at, if anything is near.</param>
        public void Frame(in RawInput raw, double view, in DrawnPose at, AimTarget? lockOn, double dt)
        {
            _raw = raw; _view = view;
            if (raw.Pressed != 0)
            {
                // Of two strokes that wait, the later one is meant.
                if ((raw.Pressed & Strokes) != 0) _pressed &= ~Strokes;
                _pressed |= raw.Pressed; _waited = 0;
            }
            _held = raw.Held;
            double x = raw.MoveX, y = raw.MoveY;
            if (raw.Gamepad && Math.Sqrt(x * x + y * y) < StickMove) x = y = 0;
            GroundPoint move = OnGround(x, y, view);
            _x = move.X; _z = move.Z;
            Aim(at, lockOn, move, dt);
        }

        private void Aim(in DrawnPose at, AimTarget? lockOn, GroundPoint move, double dt)
        {
            if (!_raw.Gamepad)
            {
                if (_raw.Pointer is GroundPoint p && p.DistanceTo(at.X, at.Z) > 0.4) Yaw = GameMath.Heading(p.X - at.X, p.Z - at.Z);
                return;
            }
            double wanted;
            if (Math.Sqrt(_raw.AimX * _raw.AimX + _raw.AimY * _raw.AimY) > StickAim)
            {
                GroundPoint aim = OnGround(_raw.AimX, _raw.AimY, _view);
                wanted = GameMath.Heading(aim.X, aim.Z);
                // The stick is coarse, so it is drawn a little towards a beast that it nearly points at.
                if (lockOn is AimTarget near)
                {
                    double off = GameMath.WrapAngle(GameMath.Heading(near.X - at.X, near.Z - at.Z) - wanted);
                    if (Math.Abs(off) < 0.32) wanted += off * 0.7;
                }
            }
            else if (lockOn is AimTarget target) wanted = GameMath.Heading(target.X - at.X, target.Z - at.Z);
            else if (move.X != 0 || move.Z != 0) wanted = GameMath.Heading(move.X, move.Z);
            else return;
            Yaw = GameMath.DampAngle(Yaw, wanted, 26, dt);
        }

        /// <summary>
        /// Something has just been asked for that the next step would do, so it is worth taking that step at once instead of
        /// when it is due.
        /// </summary>
        /// <param name="accepted">See <see cref="PlayerStep.Accepts"/>.</param>
        public bool IsUrgent(Buttons accepted) => (_pressed & ~(Patient & ~accepted) & ~_last) != 0 || (_wasStill && (_x != 0 || _z != 0));

        /// <summary>Called once for each step of the simulation.</summary>
        /// <param name="accepted">What a new press could begin right now. A press of anything else waits a little.</param>
        public Intent Step(Buttons accepted)
        {
            Buttons buttons = _held;
            if (_pressed != 0)
            {
                Buttons waiting = _waited < Patience ? _pressed & Patient & ~accepted : Buttons.None, now = _pressed & ~waiting;
                if (waiting != 0) _waited += Simulation.Step;
                // The simulation sees a press only after a step without it.
                Buttons again = now & _last;
                buttons = (buttons | now) & ~(waiting | again);
                _pressed = waiting | again;
            }
            _last = buttons;
            _wasStill = _x == 0 && _z == 0;
            return new Intent { MoveX = _x, MoveZ = _z, Yaw = Yaw, Buttons = buttons };
        }

        /// <summary>Drops everything, as when a panel opens.</summary>
        public void Clear() { _pressed = _held = 0; _x = _z = 0; _raw = default; }
    }
}

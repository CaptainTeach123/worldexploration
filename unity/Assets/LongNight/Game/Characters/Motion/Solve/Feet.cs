#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>What the feet must know about one frame.</summary>
    public struct FootFrame
    {
        public float Dt;
        /// <summary>Where the character stands in the world, and its velocity there.</summary>
        public Vector3 Place, Velocity;
        public float Yaw;
        /// <summary>The body travels, so contacts follow the gait. Otherwise the feet stand, and step when they must.</summary>
        public bool Moving;
        public bool LeftOn, RightOn;
        /// <summary>Scale of the stride, and the turn of the way ahead against the hips.</summary>
        public float Stride, Heading;
        /// <summary>Seconds that a corrective step takes, and how far a foot may stray before it, in hip heights.</summary>
        public float StepTime, Stray;
        /// <summary>How much a skirt holds back a foot that swings, 0 to 1.</summary>
        public float Hem;
        /// <summary>How low a foot stays on its way in the middle of a blow, 0 to 1.</summary>
        public float Drag;
        /// <summary>The body rolls, jumps or lies, and no foot is held.</summary>
        public bool Free;
        /// <summary>Places that a fighting stance asks for, in body heights from the middle, and how firmly.</summary>
        public Vector2 LeftStance, RightStance;
        public float LeftTurn, RightTurn, Stance;
        /// <summary>How high a foot is held for a stamp, in body heights.</summary>
        public float LeftRaise, RightRaise;
        /// <summary>A foot that stays holds its place whatever becomes of the body, and is dragged along when the leg is straight, as in a lunge.</summary>
        public bool LeftStays, RightStays;
        /// <summary>Which foot sets out first when both must: the right one above 0, the left one below, and neither at 0.</summary>
        public float Lead;
        /// <summary>For so many seconds the body goes on while a foot stands, so it is put down ahead by as much. For steps without a gait.</summary>
        public float Ahead;
        public IGround? Ground;
    }

    /// <summary>Height of the ground in the world.</summary>
    public interface IGround { float Height(float x, float z, float near); }

    /// <summary>
    /// Keeps feet where they land. A planted foot is held at one place in the world by its ball while the heel may
    /// rise, a lifted foot returns to the motion, and a standing body that turns or drifts takes real steps.
    /// </summary>
    public sealed class Feet
    {
        public sealed class Foot
        {
            internal int Side, Up, Mid, Ankle, Toe;
            internal Vector3 Heel, Ball, Tip;
            internal float RestX;
            /// <summary>Held on the ground.</summary>
            public bool Planted { get; internal set; }
            /// <summary>Place and direction in the world at which the foot is held, or from which it steps.</summary>
            public Vector2 Lock;
            internal float LockYaw, FromYaw;
            internal Vector2 From;
            /// <summary>Progress of a step from 0 to 1. At 1 there is none.</summary>
            public float Step { get; internal set; } = 1;
            /// <summary>The leg could reach no further, so the foot has left the ground early.</summary>
            internal bool Spent;
            internal bool Stays;
            /// <summary>1 while the foot carries weight.</summary>
            public float Contact { get; internal set; }
            internal Vector2 Gap, StoodAt, Seen; internal float GapYaw, SeenYaw;
            internal float Rise, Level, Tilt;
            internal Vector3 Target; internal float Yaw;
        }

        public readonly Foot Left, Right;
        /// <summary>How far the hips may sink to reach a foot, in hip heights.</summary>
        public float Sink = 0.2f;
        private readonly Solver _s;
        private readonly float _h;
        private float _drop, _dropSpeed;
        private bool _fresh = true, _moved, _flew; private float _stood;

        public Feet(Solver s) { _s = s; _h = s.Rig.HipHeight; Left = Make("Left", -1); Right = Make("Right", 1); }

        private Foot Make(string side, int sign)
        {
            Skeleton k = _s.Rig; int ankle = k.Of(side + "Foot"), toe = k.Of(side + "ToeBase"); Vector3 a = k.Joints[ankle].Position, t = k.Joints[toe].Position, f = Turn.Unit(new Vector3(t.X - a.X, 0, t.Z - a.Z), Vector3.UnitZ);
            return new Foot
            {
                Side = sign, Up = k.Of(side + "UpLeg"), Mid = k.Of(side + "Leg"), Ankle = ankle, Toe = toe, RestX = k.Joints[k.Of(side + "UpLeg")].Position.X,
                Heel = _s.RestLocal(ankle, new Vector3(a.X, 0, a.Z) - f * k.Sole.X * 0.85f), Ball = _s.RestLocal(toe, new Vector3(t.X, 0, t.Z)), Tip = _s.RestLocal(toe, new Vector3(t.X, 0, t.Z) + f * k.Sole.Y * 0.85f),
            };
        }

        public void Forget() { _fresh = true; _drop = _dropSpeed = 0; }

        /// <summary>Lowest point of the sole of a foot above the origin, as posed now.</summary>
        public float Sole(Foot f) => Math.Min(_s.At(f.Ankle, f.Heel).Y, Math.Min(_s.At(f.Toe, f.Ball).Y, _s.At(f.Toe, f.Tip).Y));

        /// <summary>The foot that trails in the direction of travel. A start begins with it.</summary>
        public Foot Trailing(Vector3 way) => Vector3.Dot(_s.P[Left.Ankle], way) <= Vector3.Dot(_s.P[Right.Ankle], way) ? Left : Right;

        /// <summary>Works out where each foot belongs. Call it after <see cref="Solver.Load"/>.</summary>
        public void Plan(in FootFrame f)
        {
            Vector2 place = new Vector2(f.Place.X, f.Place.Z), speed = new Vector2(f.Velocity.X, f.Velocity.Z);
            _yaw = f.Yaw; float c = Turn.Cos(f.Yaw), s = Turn.Sin(f.Yaw), ch = Turn.Cos(f.Heading), sh = Turn.Sin(f.Heading), tall = _s.Rig.Height;
            Vector2 World(Vector2 v) => place + new Vector2(v.X * c + v.Y * s, -v.X * s + v.Y * c);
            Vector2 Own(Vector2 w) { w -= place; return new Vector2(w.X * c - w.Y * s, w.X * s + w.Y * c); }

            bool replanned = !_fresh && (f.Moving != _moved || f.Free != _flew || Math.Abs(f.Stance - _stood) > 0.12f); _moved = f.Moving; _flew = f.Free; _stood = f.Stance;
            for (int i = 0; i < 2; i++)
            {
                Foot o = i == 0 ? Left : Right, other = i == 0 ? Right : Left; Vector3 ankle = _s.P[o.Ankle], ball = _s.At(o.Toe, o.Ball);
                float lifted = Turn.Clamp(ball.Y / (0.3f * _h)), hem = lifted * f.Hem;
                // Where the motion wants the ball of the foot, with the stride scaled along the way ahead and turned about its own hip.
                float wx = ball.X - o.RestX, wz = ball.Z * (1 - hem * 0.5f) * f.Stride; var want = new Vector2(o.RestX + wx * ch + wz * sh, -wx * sh + wz * ch); float wantYaw = 0; bool turned = false;
                if (f.Stance > 0) { Vector2 st = (i == 0 ? f.LeftStance : f.RightStance) * tall; want = Vector2.Lerp(want, st, f.Stance); wantYaw = (i == 0 ? f.LeftTurn : f.RightTurn) * f.Stance;
                    // A foot in the air is led to a new place, and does not leap there.
                    if (!_fresh && !o.Planted) { Vector2 d = (o.StoodAt - st) * f.Stance; o.Gap += World(d) - place; } else if (!_fresh && o.Step < 1 && Vector2.DistanceSquared(o.StoodAt, st) > 0.0004f * tall * tall) turned = true; o.StoodAt = st; }
                Vector2 goal = World(want) + speed * f.Ahead; float face = f.Yaw + wantYaw;
                if (_fresh) { o.Planted = !f.Moving || (i == 0 ? f.LeftOn : f.RightOn); o.Lock = goal; o.LockYaw = face; o.Gap = Vector2.Zero; o.GapYaw = 0; o.Step = 1; o.Rise = 0; o.Contact = o.Planted ? 1 : 0; o.Level = o.Tilt = 0; }
                // When the plan for the legs changes, a foot sets out from where it was seen last.
                if (replanned) { o.Gap = o.Seen - goal; o.GapYaw = Turn.Wrap(o.SeenYaw - face); }
                o.Stays = (i == 0 ? f.LeftStays : f.RightStays) && !f.Free && !f.Moving && (i == 0 ? f.LeftRaise : f.RightRaise) <= 0;
                float stray = Vector2.Distance(o.Lock, goal), twist = Turn.Wrap(o.LockYaw - face); bool on = i == 0 ? f.LeftOn : f.RightOn;

                float raise = (i == 0 ? f.LeftRaise : f.RightRaise) * tall;
                if (raise > 0.01f * tall) { o.Planted = false; o.Step = 1; o.Gap *= (float)Math.Exp(-f.Dt * 6); }
                else if (f.Free) { if (o.Planted || o.Step < 1) { o.Planted = false; o.Step = 1; } }
                else if (f.Moving)
                {
                    if (o.Step < 1) { o.Step = 1; o.Planted = false; }
                    if (!on) o.Spent = false; if (on && !o.Planted && !o.Spent) { o.Planted = true; o.Lock = goal + o.Gap; o.LockYaw = face + o.GapYaw; }
                    else if (!on || o.Spent || stray > 0.34f * _h) o.Planted = false;
                }
                else if (turned) Begin(o, o.Lock, o.LockYaw); // Halfway through one step it is sent somewhere else.
                else if (o.Step >= 1)
                {
                    float otherStray = Vector2.Distance(other.Lock, World(WantOf(other, f, tall, ch, sh)) + speed * f.Ahead), reach = f.Stray * _h, first = f.Lead == 0 ? 0 : f.Lead * o.Side > 0 ? 0.05f * _h : -0.05f * _h;
                    if (!o.Planted) Begin(o, goal + o.Gap, face + o.GapYaw);
                    else if (o.Stays) { }
                    else if ((stray > reach || Math.Abs(twist) > 0.5f) && other.Step >= 0.75f && (stray + Math.Abs(twist) * 0.2f + first >= otherStray - 0.01f || other.Step < 1)) Begin(o, o.Lock, o.LockYaw);
                }

                o.Rise *= (float)Math.Exp(-f.Dt * 14); float lift = o.Rise + raise;
                if (o.Step < 1)
                {
                    float far = Vector2.Distance(o.From, goal), time = f.StepTime * Turn.Clamp(0.75f + far / _h * 0.5f, 0.75f, 1.2f);
                    o.Step = Math.Min(1, o.Step + f.Dt / time); float u = o.Step, left = (1 - u) * time;
                    // The foot comes down where the body will be, not where it is.
                    Vector2 land = goal + speed * Math.Min(left, 0.3f) * 0.85f; float k = u * u * (3 - 2 * u);
                    o.Lock = Vector2.Lerp(o.From, land, k); o.LockYaw = o.FromYaw + Turn.Wrap(face - o.FromYaw) * k;
                    lift = Turn.Sin(Turn.Pi * Turn.Mix(u, k, 0.45f)) * _h * Math.Min(0.11f, 0.028f + far / _h * 0.11f) * (1 - f.Drag); lift = o.Rise = Math.Max(lift, o.Rise); lift += raise;
                }
                if (o.Planted) { o.Gap = o.Lock - goal; o.GapYaw = Turn.Wrap(o.LockYaw - face); }
                else { float k = (float)Math.Exp(-f.Dt * 11); o.Gap *= k; o.GapYaw *= k; }
                o.GapYaw = Turn.Clamp(o.GapYaw, -1.2f, 1.2f);
                bool holds = o.Planted && o.Step >= 1; o.Contact = Turn.Damp(o.Contact, holds ? 1 : 0, holds ? 26 : 16, f.Dt);

                float yaw = wantYaw + o.GapYaw, cy = Turn.Cos(yaw), sy = Turn.Sin(yaw); Vector2 at = goal + o.Gap; o.Seen = at; o.SeenYaw = face + o.GapYaw; Vector2 own = Own(at), arm = new Vector2(ankle.X - ball.X, ankle.Z - ball.Z);
                float level = 0, tilt = 0;
                if (f.Ground != null && !f.Free)
                {
                    level = Turn.Clamp(f.Ground.Height(at.X, at.Y, f.Place.Y) - f.Place.Y, -0.45f, 0.45f); float dir = f.Yaw + yaw, half = 0.11f * _h;
                    float heel = Turn.Clamp(f.Ground.Height(at.X - Turn.Sin(dir) * half * 1.6f, at.Y - Turn.Cos(dir) * half * 1.6f, f.Place.Y) - f.Place.Y, -0.45f, 0.45f); tilt = Turn.Clamp((heel - level) / (half * 1.6f), -0.5f, 0.5f);
                }
                o.Level = _fresh ? level : Turn.Damp(o.Level, level, 24, f.Dt); o.Tilt = _fresh ? tilt : Turn.Damp(o.Tilt, tilt, 16, f.Dt);
                float low = Sole(o), above = Math.Max(low, 0) + lift - hem * ball.Y * 0.7f, sole = o.Level + Turn.Mix(above, lift, o.Contact);
                o.Yaw = yaw; o.Target = new Vector3(own.X + arm.X * cy + arm.Y * sy, ankle.Y + sole - low + o.Tilt * o.Contact * (arm.Length()) , own.Y - arm.X * sy + arm.Y * cy);
            }
            _fresh = false;
        }

        private Vector2 WantOf(Foot o, in FootFrame f, float tall, float ch, float sh)
        {
            Vector3 ball = _s.At(o.Toe, o.Ball); float wx = ball.X - o.RestX, wz = ball.Z * f.Stride; var want = new Vector2(o.RestX + wx * ch + wz * sh, -wx * sh + wz * ch);
            return f.Stance > 0 ? Vector2.Lerp(want, (o == Left ? f.LeftStance : f.RightStance) * tall, f.Stance) : want;
        }

        private static void Begin(Foot o, Vector2 from, float yaw) { o.Step = 0; o.From = o.Lock = from; o.FromYaw = o.LockYaw = yaw; o.Planted = true; }

        /// <summary>The hips sink and rise like a weight on a spring, and never start or stop at once.</summary>
        private void Settle(float need, float dt)
        {
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.006f)); float q = dt / n, w = need > _drop ? 52 : 17;
            for (int i = 0; i < n; i++) { _dropSpeed += ((need - _drop) * w * w - _dropSpeed * 2 * w) * q; _drop += _dropSpeed * q; }
        }

        /// <summary>The back foot of a lunge is drawn over the ground once the leg is straight and the hips are as low as they go.</summary>
        private void Drag(Foot o)
        {
            if (!o.Stays || !o.Planted || o.Step < 1) return; Vector3 hip = _s.P[o.Up]; float l = (_s.Span(o.Up, o.Mid) + _s.Span(o.Mid, o.Ankle)) * 0.988f, high = hip.Y - Sink * _h - o.Target.Y, most = (float)Math.Sqrt(Math.Max(0.01f, l * l - high * high)), dx = o.Target.X - hip.X, dz = o.Target.Z - hip.Z, flat = Turn.Length(dx, dz);
            if (flat <= most) return; float back = most / flat - 1, c = Turn.Cos(_yaw), s = Turn.Sin(_yaw); dx *= back; dz *= back; o.Target.X += dx; o.Target.Z += dz; o.Lock += new Vector2(dx * c + dz * s, -dx * s + dz * c); o.Contact = Math.Min(o.Contact, 0.9f);
        }
        private float _yaw;

        /// <summary>Lowers the hips as far as the legs need and puts the feet in place.</summary>
        /// <param name="k">Fades that in and out, for a body that leaves the ground.</param>
        public void Put(float dt, float k)
        {
            float need = 0; Vector3[] P = _s.P; Drag(Left); Drag(Right);
            for (int i = 0; i < 2; i++)
            {
                Foot o = i == 0 ? Left : Right; float l = (_s.Span(o.Up, o.Mid) + _s.Span(o.Mid, o.Ankle)) * 0.992f, dx = o.Target.X - P[o.Up].X, dz = o.Target.Z - P[o.Up].Z;
                need = Math.Max(need, P[o.Up].Y - (o.Target.Y + (float)Math.Sqrt(Math.Max(0.05f * l * l, l * l - dx * dx - dz * dz))));
            }
            // Beyond this a foot lifts, because nobody sinks to the ground to keep it down.
            need = Math.Min(need, Sink * _h + Math.Abs(Left.Level - Right.Level)) * k; Settle(need, dt);
            if (Math.Abs(_drop) > 1e-4f) _s.Shift(new Vector3(0, -_drop, 0));
            for (int i = 0; i < 2; i++)
            {
                Foot o = i == 0 ? Left : Right; Vector3 to = Vector3.Lerp(P[o.Ankle], o.Target, k);
                float turn = o.Yaw * k; Vector3 pole = new Vector3(o.Side * 0.12f + Turn.Sin(turn * 0.6f), 0, 1);
                if (_s.Reach(o.Up, o.Mid, o.Ankle, to, pole, 0.7f) > 0.012f * _h) { if (_moved) o.Spent = true; else if (o.Stays) o.Contact = Math.Min(o.Contact, 0.9f); }
                Quaternion lean = Turn.Yaw(turn); if (Math.Abs(o.Tilt) > 1e-3f) lean = Turn.Vector(Vector3.Transform(Vector3.UnitX, lean) * ((float)Math.Atan(o.Tilt) * o.Contact * k)) * lean;
                if (Math.Abs(turn) + Math.Abs(o.Tilt) > 0.002f) _s.Rotate(o.Ankle, lean);
            }
        }
    }
}

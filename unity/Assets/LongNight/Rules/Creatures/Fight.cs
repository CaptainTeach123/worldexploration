#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// How every beast hunts and fights. Each adds its own way of coming closer (<see cref="Species.Stalk"/>), its
    /// moves (<see cref="Moves"/>) and its weakness. The names of the states are also names of animations.
    /// </summary>
    internal static class Fight
    {
        /// <summary>Faster than anybody walks who still means to fight.</summary>
        private const double Runs = 4.4;

        // --- States ---

        /// <summary>Above most others. Daylight ends every hunt that has not become a fight, and so does an empty road.</summary>
        public static readonly State<Beast> Rule = new State<Beast>("rule", tick: (b, dt) =>
        {
            if (b.World.Phase == DayPhase.Day && (!b.HasMet || (b.InSun += dt) > Hunting.SunBears || !b.IsAnyoneWithin(b.X, b.Z, Hunting.SunLeave))) return Leave;
            b.Lonely = IsAnyoneInReach(b) ? 0 : b.Lonely + dt;
            if (b.HasMet && Quarry(b) is Prey p && (p.Speed > Runs || b.DistanceTo(p) > 9)) b.Shunned += dt;
            return b.HasMet && (b.Lonely > Hunting.LoseAfter || b.Shunned > b.Species.Chase) ? Leave : null;
        });

        /// <summary>Out in the dark. It knows roughly where they are, and comes on until its senses take over.</summary>
        public static readonly State<Beast> Seek = new State<Beast>("seek", Rule,
            b => { b.Play("walk"); b.Goal = null; b.Timer = 0; },
            (b, dt) =>
            {
                b.Sense(dt);
                Memory.Trace? m = b.Memory.Surest();
                if (m != null && m.Awareness > 0.3) { b.Target = m.Id; return Stalk; }
                if (b.Goal == null || b.States.Time > b.Timer)
                {
                    Prey? p = NearestOutside(b);
                    if (p == null) return b.States.Time > 20 ? Leave : null;
                    double a = b.World.Random.Next() * GameMath.Tau, r = b.World.Random.Range(8, 22);
                    b.Goal = new GroundPoint(p.X + StableMath.Sin(a) * r, p.Z + StableMath.Cos(a) * r);
                    b.Timer = b.States.Time + 9;
                }
                b.MoveTo(b.Goal.Value, b.Species.Run * 0.75, dt, 2);
                // Somebody who stays low and dark for long enough is passed by.
                return b.States.Time > 150 ? Leave : null;
            });

        public static readonly State<Beast> Stalk = new State<Beast>("stalk", Rule, b => b.Species.BeginStalk(b), (b, dt) => b.Species.Stalk(b, dt));

        /// <summary>Face to face, between one blow and the next.</summary>
        public static readonly State<Beast> Close = new State<Beast>("close", Rule,
            b =>
            {
                b.Meet();
                b.Move = null;
                // It hesitates less the more there are of them.
                b.Timer = b.Species.Pace[b.Manner] * b.World.Random.Range(0.7, 1.3) / (1 + 0.3 * (Math.Max(1, b.Crowd) - 1)) * (b.IsGentle ? Gentle.Rest : 1);
                b.Kept = Math.Max(0, b.Kept - 1);
            },
            FaceDown);

        /// <summary>One move, from its warning to the end of its opening. The world lands the blow by itself.</summary>
        public static readonly State<Beast> Act = new State<Beast>("act", tick: PlayMove);

        /// <summary>Its blow was turned aside.</summary>
        public static readonly State<Beast> Thrown = new State<Beast>("thrown", null, b => { b.Play("reel"); b.Speed = 0; }, (b, dt) => b.States.Time > Exchange.ThrownTime ? Close : null);

        /// <summary>It has lost its footing.</summary>
        public static readonly State<Beast> Reel = new State<Beast>("reel", null,
            b => { b.Play("reel"); b.Speed = 0; b.Sound(b.Species.HurtCry, 1.5); },
            (b, dt) => b.States.Time > b.Timer ? Close : null);

        /// <summary>Held by a promise or by the hour.</summary>
        public static readonly State<Beast> Bow = new State<Beast>("bow", null, b => { b.Play("bow"); b.Speed = 0; },
            (b, dt) =>
            {
                if (b.States.Time < b.Timer) return null;
                // Whoever used the moment to walk away from a promise that they kept is let go.
                b.IsAtPeace = b.Kind == CreatureKind.Warden && !b.Flag && !b.IsAnyoneWithin(b.X, b.Z, 18);
                return b.IsAtPeace ? Leave : Close;
            });

        /// <summary>The change of manner: a few seconds in which hardly anything hurts it and it hurts nobody.</summary>
        public static readonly State<Beast> Turn = new State<Beast>("turn", null,
            b =>
            {
                b.Play("turn"); b.Speed = 0; b.OpenUntil = 0; b.Kept = 0;
                b.World.Report(b, BeastDeed.Turn);
                SoundCue cry = b.Species.Cry;
                b.World.PlaySound(cry, b.X, b.Y + b.Species.Height * 0.8, b.Z, b.Manner == 2 ? 0.8 : 1);
            },
            (b, dt) =>
            {
                Prey? p = Quarry(b);
                if (p != null) b.Face(p, dt, 2);
                return b.States.Time > Hunting.TurnTime ? b.Species.AfterTurn : null;
            });

        /// <summary>Breaks off into the dark and comes at them again from there.</summary>
        public static readonly State<Beast> Wide = new State<Beast>("wide", Rule,
            b =>
            {
                b.Play("run");
                b.Timer = b.World.Random.Range(4, 6.5);
                Prey? p = Quarry(b);
                double a = p != null ? GameMath.Heading(b.X - p.X, b.Z - p.Z) + b.World.Random.Next() - 0.5 : b.Yaw;
                b.Goal = new GroundPoint((p?.X ?? b.X) + StableMath.Sin(a) * 19, (p?.Z ?? b.Z) + StableMath.Cos(a) * 19);
            },
            (b, dt) =>
            {
                Prey? p = Quarry(b);
                bool arrived = b.MoveTo(b.Goal!.Value, b.Species.Run, dt, 1.5);
                if (b.States.Time >= b.Timer) return Close;
                if (arrived && p != null) { b.Play("stare"); b.Face(p, dt, 5); }
                return null;
            });

        /// <summary>Goes back to where it came from. The director decides whether that was the end of it.</summary>
        public static readonly State<Beast> Leave = new State<Beast>("leave", null,
            b => { b.Play("run"); b.World.Hush(b); b.Move = null; b.Target = 0; if (b.HasMet) b.World.Report(b, BeastDeed.BreakOff); },
            (b, dt) =>
            {
                Prey? p = NearestOutside(b);
                double a = p != null ? GameMath.Heading(b.X - p.X, b.Z - p.Z) : b.Yaw;
                b.MoveTo(b.X + StableMath.Sin(a) * 14, b.Z + StableMath.Cos(a) * 14, b.Species.Run, dt, 0.5);
                if (b.States.Time > 6) b.Sleep();
                return null;
            });

        // --- What happens to it ---

        /// <summary>Stops whatever it was doing and leaves it open. Only for <see cref="Reel"/> and <see cref="Bow"/>.</summary>
        public static void Stun(Beast b, State<Beast> state, double seconds, double open)
        {
            b.World.Hush(b);
            b.Move = null; b.Shaken = 0; b.Timer = seconds;
            b.LieOpen(seconds, open);
            b.States.Restart(state);
        }

        /// <summary>Somebody turned its blow aside. The rest of the attack comes to nothing.</summary>
        public static void Parried(Beast b, int by)
        {
            b.World.Hush(b);
            b.Move = null; b.Shaken += 40;
            b.RiposteBy = by; b.RiposteUntil = b.World.Now + Exchange.RiposteTime;
            b.LieOpen(Exchange.ThrownTime, 1.35);
            b.States.Go(Thrown);
        }

        /// <summary>After every wound that it survives: opens it when its footing goes, and changes its manner.</summary>
        public static void Wounded(Beast b, double stagger)
        {
            b.Shunned = 0;
            int manner = Hunting.MannerAt(b.Health / b.FullHealth);
            if (manner > b.Manner && b.States.Current != Turn)
            {
                if (b.IsGentle) { LetGo(b); return; }
                b.World.Hush(b);
                b.Move = null; b.Manner = manner; b.Shaken = 0;
                b.States.Go(Turn);
                return;
            }
            // Whoever strikes the Warden while it bows to them has broken the promise, and it rises early.
            if (b.States.Current == Bow && b.Kind == CreatureKind.Warden && !b.Flag) { b.Flag = true; b.Timer = Math.Min(b.Timer, b.States.Time + 2.6); }
            if (b.IsHeld) return;
            b.Shaken += stagger * b.Species.Footing / b.Crowd;
            if (b.Shaken >= 100) Stun(b, Reel, 2.4, 1.35);
        }

        /// <summary>Struck on the way in, it comes at once. Shot at from behind a fire, it goes and waits in the dark.</summary>
        public static void Provoked(Beast b, int by)
        {
            State<Beast> now = b.States.Current;
            if (now == Close) { if (b.Kept > 3) b.States.Go(Leave); return; }
            if (b.IsHeld || now == Act || now == Wide) return;
            b.Target = by;
            b.States.Go(b.FindPrey() is Prey p && b.Species.Bars(b, p) != null ? Leave : Close);
        }

        /// <summary>A first meeting ends here, for this night.</summary>
        private static void LetGo(Beast b) { b.IsAtPeace = true; b.States.Go(Leave); }

        // --- Whom it goes for ---

        /// <summary>A decoy fools it entirely. Otherwise the near, the hurt, and whoever its nature favours.</summary>
        public static Prey? Quarry(Beast b)
        {
            Prey? best = null;
            double least = double.PositiveInfinity;
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey p = prey[i];
                double d = b.DistanceTo(p);
                if (!p.IsOpen || p.IsOverlooked || d > Hunting.LoseAt) continue;
                if (p.IsDecoy) return p;
                if (p.Id == b.BoundTo && b.World.Now < b.BoundUntil) return p;
                // Staying with one traveller for a while makes its intentions readable.
                double score = d - (p.Id == b.Target ? 5 : 0) - (1 - p.Health) * 4 - b.Species.Favours(p);
                if (score < least) { least = score; best = p; }
            }
            return best;
        }

        /// <summary>The nearest traveller that it would follow and has not overlooked.</summary>
        public static Prey? Nearest(Beast b, double within = 75)
        {
            Prey? best = null;
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey p = prey[i];
                double d = b.DistanceTo(p);
                if (p.IsOpen && !p.IsOverlooked && d < within && b.Species.Follows(b, p)) { best = p; within = d; }
            }
            return best;
        }

        /// <summary>The nearest traveller outside every sanctuary, fallen or not.</summary>
        private static Prey? NearestOutside(Beast b)
        {
            Prey? best = null;
            double least = double.PositiveInfinity;
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++) { double d = b.DistanceTo(prey[i]); if (!prey[i].Safe && !prey[i].IsDecoy && d < least) { best = prey[i]; least = d; } }
            return best;
        }

        private static bool IsAnyoneInReach(Beast b)
        {
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++) { Prey p = prey[i]; if (!p.Safe && !p.IsDecoy && b.DistanceTo(p) < Hunting.LoseAt && b.Species.Follows(b, p)) return true; }
            return false;
        }

        // --- Between blows ---

        private static State<Beast>? FaceDown(Beast b, double dt)
        {
            Prey? p = Quarry(b);
            b.Timer -= dt;
            b.Shaken = Math.Max(0, b.Shaken - dt * 3);
            if (p == null) { b.Speed = 0; b.Play("stare"); return null; }
            b.Target = p.Id;
            if (b.IsGentle && p.Health < Gentle.LetsGoAt) { b.IsAtPeace = true; return Leave; }
            double d = b.DistanceTo(p);
            Barrier? bar = b.Species.Bars(b, p);
            if (bar == null) b.Kept = Math.Max(0, b.Kept - dt);
            else
            {
                b.Kept += dt;
                Prowl(b, p, bar.Value, dt);
                if (b.Kept > b.Species.Patience) return Leave;
                if (!b.Species.ReachesOverBarriers) return null;
            }
            // It only strikes at what it can see. Otherwise it walks round whatever stands between.
            if (b.Timer <= 0 && (d < 5 || b.World.Physics.HasClearLine(b.X, b.Z, p.X, p.Z)))
            {
                Move? m = Choose(b, d);
                if (m != null && (b.AngleTo(p) < 0.9 || m.AtPrey || (m.Shape.Kind == ShapeKind.Circle && m.Shape.Ahead == 0))) { Begin(b, m); return Act; }
            }
            if (bar == null) KeepDistance(b, p, d, dt);
            return null;
        }

        /// <summary>Walks round what it will not cross.</summary>
        private static void Prowl(Beast b, Prey p, in Barrier bar, double dt)
        {
            double a = GameMath.Heading(b.X - bar.X, b.Z - bar.Z) + b.Side * 0.25, r = bar.Radius + 2.5;
            b.Play(b.Speed > 0.3 ? "walk" : "stare");
            b.MoveTo(bar.X + StableMath.Sin(a) * r, bar.Z + StableMath.Cos(a) * r, b.Species.Walk, dt, 0.4);
            if (b.Speed < 0.3) b.Face(p, dt, 5);
        }

        /// <summary>Room to breathe, for both: it circles rather than crowds.</summary>
        private static void KeepDistance(Beast b, Prey p, double d, double dt)
        {
            Species s = b.Species;
            if (d > s.Keep + 1.5)
            {
                b.Play(d > 14 ? "run" : "walk");
                b.MoveTo(p, d > 14 ? s.Run : s.Walk, dt, s.Keep, s.Spin);
                return;
            }
            double a = GameMath.Heading(b.X - p.X, b.Z - p.Z) + b.Side * 0.4, yaw = b.Yaw;
            b.Play("walk");
            b.MoveTo(p.X + StableMath.Sin(a) * s.Keep, p.Z + StableMath.Cos(a) * s.Keep, s.Walk * 0.6, dt, 0.3);
            b.Yaw = yaw;
            b.Face(p, dt, s.Spin);
        }

        /// <summary>Something that reaches, that it has not just done, and that its manner allows.</summary>
        private static Move? Choose(Beast b, double d)
        {
            IReadOnlyList<Move> moves = Moves.Of(b.Kind);
            double total = 0;
            for (int i = 0; i < moves.Count; i++) total += Appeal(b, moves[i], d);
            if (total <= 0) return null;
            double roll = b.World.Random.Next() * total;
            Move? last = null;
            for (int i = 0; i < moves.Count; i++)
            {
                double appeal = Appeal(b, moves[i], d);
                if (appeal <= 0) continue;
                last = moves[i];
                if ((roll -= appeal) <= 0) return last;
            }
            return last;
        }

        private static double Appeal(Beast b, Move m, double d)
        {
            if (m.Weight <= 0 || b.Manner < m.Manner || d < m.Near || d > m.Far || b.IsTiredOf(m) || b.Species.Refuses(b, m)) return 0;
            return m.Weight * (m == b.LastMove ? 0.25 : 1) * (m.Manner == b.Manner && m.Manner > 0 ? 1.5 : 1);
        }

        // --- One blow ---

        /// <summary>Announces a move. From here on it is only a matter of time.</summary>
        public static void Begin(Beast b, Move m)
        {
            Prey? p = b.FindPrey();
            b.Begin(m);
            double x = m.AtPrey && p != null ? p.X : b.X, z = m.AtPrey && p != null ? p.Z : b.Z;
            b.Blow = b.World.Announce(b, m, x, z, b.Yaw, m.Shape.Kind == ShapeKind.Falls ? Scatter(b.World.Random, m.Shape, x, z) : null);
            b.World.PlaySound(m.Cue, b.X, b.Y + b.Species.Height * 0.7, b.Z);
        }

        /// <summary>The first is meant for the quarry, and the rest for wherever it may run. They hardly overlap.</summary>
        private static GroundPoint[] Scatter(Rng random, in MoveShape shape, double x, double z)
        {
            var points = new GroundPoint[shape.Count];
            points[0] = new GroundPoint(GameMath.RoundTo(x), GameMath.RoundTo(z));
            for (int i = 1; i < points.Length; i++)
            {
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    double a = random.Next() * GameMath.Tau, r = (0.25 + 0.75 * Math.Sqrt(random.Next())) * shape.Spread;
                    points[i] = new GroundPoint(GameMath.RoundTo(x + StableMath.Sin(a) * r), GameMath.RoundTo(z + StableMath.Cos(a) * r));
                    bool isApart = true;
                    for (int k = 0; k < i && isApart; k++) isApart = points[k].DistanceTo(points[i].X, points[i].Z) > shape.Radius * 1.15;
                    if (isApart) break;
                }
            }
            return points;
        }

        private static State<Beast>? PlayMove(Beast b, double dt)
        {
            Move? m = b.Move;
            if (m == null) return Close;
            b.Clock += dt;
            Prey? p = b.FindPrey();
            if (b.Clock < m.Windup) { TakeAim(b, m, p, dt); return null; }
            double since = b.Clock - m.Windup;
            if (since < m.Active)
            {
                if (m.Lunge > 0) b.Surge(m.Lunge / m.Active * dt, dt);
                else if (m.Appears && since < dt * 1.5 && b.Blow != null && b.CanStand(b.Blow.X, b.Blow.Z)) b.PutAt(b.Blow.X, b.Blow.Z);
                return null;
            }
            b.Speed = 0;
            if (since - dt < m.Active) b.LieOpen(m.Recover, 1.2);
            // What belongs together follows sooner, but never without its own warning.
            if (m.Next != null && b.Manner >= m.NextFrom && p != null && !p.Down && since > m.Active + m.Recover * 0.45)
            {
                Move next = Moves.Get(m.Next);
                if (b.DistanceTo(p) <= next.Far) { b.OpenUntil = 0; b.Face(p, 1, 3); Begin(b, next); return null; }
            }
            return since > m.Active + m.Recover ? Close : null;
        }

        /// <summary>Follows the quarry until the move is committed. The mark turns with it, so it never lies.</summary>
        private static void TakeAim(Beast b, Move m, Prey? p, double dt)
        {
            Telegraph? blow = b.Blow;
            if (b.Clock >= m.Commit) { if (blow != null) blow.IsSet = true; return; }
            if (p == null || m.Turn <= 0) return;
            b.Face(p, dt, m.Turn * b.Species.Aim(b, p));
            if (blow == null) return;
            blow.Yaw = b.Yaw;
            if (!m.AtPrey || blow.Points.Length > 0) return;
            double k = 1 - StableMath.Exp(-m.Turn * dt);
            blow.X += (p.X - blow.X) * k; blow.Z += (p.Z - blow.Z) * k;
        }
    }
}

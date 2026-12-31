#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// What a pack thinks. It creeps up, looks for whoever is weakest, falls silent, and comes. Then one strikes at a time, and deeper in the dark two or three
    /// in turns, and everybody else presses: they shut the ring, stand between friends, and walk the one whom they want
    /// away from the others. A thought is made five times a second for all members together.
    /// </summary>
    internal static class PackMind
    {
        /// <summary>Seconds of silence before every rush, without exception.</summary>
        internal const double HushTime = 1.2;
        /// <summary>A run is a run from this speed on.</summary>
        private const double Runs = 4.4;
        /// <summary>For so long they wait on the bank for somebody in the river. Then they go, and the night goes on without them.</summary>
        internal const double WaitsAtWater = 9;
        private const double SpottedAt = 26, LoseAt = 45, LoseAfter = 5;
        /// <summary>How far they stand off while they stalk: hunters, stalkers, opportunists.</summary>
        private static readonly double[] RingLeast = { 9, 9.5, 13 }, RingMost = { 11.5, 14, 17 };
        /// <summary>How weak somebody has to be for opportunists, by step.</summary>
        private static readonly double[] Tempts = { 0, 0.50, 0.45, 0.38, 0.32 };
        /// <summary>The most small ones that lean on one person at once.</summary>
        private const int MostPress = 4;
        /// <summary>
        /// While a friend is near, most of them hold that friend back, and only two lean on the one whom they want. Measured in
        /// 120 fights of two careless people for 20 s each: four on the one whom they want only pin them beside their friend,
        /// who are then further than 5 m apart for 0.8 s. So shared it is 6.4 s, and 3.0 s when nobody presses at all.
        /// </summary>
        private const int MostHold = 3, PressBesideFriend = 2;
        /// <summary>The angle between two of them who lean on the same person, shoulder to shoulder.</summary>
        private const double Beside = 1.06;

        // --- States ---

        /// <summary>Above most others: whatever ends a hunt.</summary>
        private static readonly State<Pack> Rule = new State<Pack>("rule", tick: (k, dt) =>
        {
            GameServer w = k.World;
            bool isAnyoneNear = false;
            IReadOnlyList<Prey> prey = ((ICreatureWorld)w).Prey;
            for (int i = 0; i < prey.Count; i++) if (!prey[i].Safe && !prey[i].IsDecoy && GameMath.Distance(prey[i].X, prey[i].Z, k.X, k.Z) < Pack.Knows) isAnyoneNear = true;
            k.Lonely = isAnyoneNear ? 0 : k.Lonely + dt;
            if (k.IsRelentless) { Choose(k); return k.Mind.Current == Press || k.Mind.Current == Stalk ? null : Press; }
            if (k.Lonely > LoseAfter) return Leave;
            if (k.Courage < (k.Leader != null ? 0.1 : 0.25)) return k.Members.Count < 3 ? Leave : Scatter;
            Choose(k);
            if (k.FindPrey(k.Chosen) is Prey p)
            {
                // Whoever only runs is let go in the end, and whoever has crossed a border is let go there.
                if (k.Runner != p.Id) { k.Runner = p.Id; k.Fled = 0; }
                k.Fled = p.Speed > Runs ? k.Fled + dt : Math.Max(0, k.Fled - dt * 0.5);
                if (k.Fled > k.Numbers.LetsGo) return Leave;
                k.Stranded = p.IsInWater && !k.CanWade ? k.Stranded + dt : Math.Max(0, k.Stranded - dt);
                if (k.Stranded > WaitsAtWater) return Leave;
                if (Depth.StepAt(p.X, p.Z) < k.LeastStep && k.Mind.Current != Row) return Row;
            }
            return null;
        });

        /// <summary>They have been told where somebody is, and come on until they see them.</summary>
        public static readonly State<Pack> Approach = new State<Pack>("approach", Rule, null, (k, dt) =>
        {
            Prey? p = NearestOf(k, k.X, k.Z);
            if (p == null) return k.Mind.Time > 12 ? Leave : null;
            double d = GameMath.Distance(k.X, k.Z, p.X, p.Z);
            for (int i = 0; i < k.Members.Count; i++)
            {
                Fiend f = k.Members[i];
                double a = GameMath.Heading(f.X - p.X, f.Z - p.Z), r = Math.Min(SpottedAt - 6, Math.Max(12, d - 8));
                Send(k, f, GameMath.Distance(f.X, f.Z, p.X, p.Z) > SpottedAt ? Gait.Run : Gait.Creep, p.Id, p.X + StableMath.Sin(a) * r, p.Z + StableMath.Cos(a) * r);
            }
            // Whoever stays low and dark for long enough is passed by.
            bool isSeen = d < (p.Crouched && !p.HasLamp && p.Speed < 0.4 ? 11 : SpottedAt + 2);
            if (isSeen) { k.World.Tell(k, PackDeed.Stalk, p); return Stalk; }
            return k.Mind.Time > 40 ? Leave : null;
        });

        /// <summary>On the edge of the light, never quite where they were a moment ago.</summary>
        public static readonly State<Pack> Stalk = new State<Pack>("stalk", Rule,
            k => { k.Opening = 0; k.NextTilt = k.World.Now + k.World.PackRandom.Range(4, 9); k.Restless = k.Temper == PackTemper.Hunters ? 0.75 : 1; k.HasFeinted |= k.World.PackRandom.Next() < 0.5; },
            (k, dt) =>
            {
                Prey? p = k.FindPrey(k.Chosen);
                if (p == null) return k.Mind.Time > 8 && !k.IsRelentless ? Leave : null;
                Encircle(k, p, dt);
                if (k.World.Now > k.NextTilt) { k.NextTilt = k.World.Now + k.World.PackRandom.Range(9, 16); k.TiltsUntil = k.World.Now + 1.1; k.World.PlaySound("branch", k.X, k.World.Physics.GroundHeight(k.X, k.Z) + 0.6, k.Z, 0.12, 1.9); }
                if (k.UntilLeaves > 0 && k.World.Now > k.UntilLeaves) return Leave;
                if (k.World.IsUnrest) return null;
                if (k.IsRelentless) return p.IsOpen && !k.IsBehindABar(p) ? Press : null;

                if (k.IsBehindABar(p))
                {
                    // It waits for somebody to step out of the light, and not for ever.
                    k.Besieged += dt; k.Nerve = Math.Max(0, Math.Min(0.8, k.Nerve - 0.03 * dt));
                    return k.Besieged > (p.IsWarded ? 20 : k.Numbers.Siege) ? Leave : null;
                }
                switch (k.Temper)
                {
                    case PackTemper.Hunters: k.Nerve += (0.07 + 0.06 * k.Want) * k.Numbers.Nerve * dt; break;
                    case PackTemper.Stalkers: k.Nerve += (0.02 + 0.04 * k.Want) * k.Numbers.Nerve * dt; if (k.Want > 0.5) k.Nerve += 0.5 * dt; break;
                    default:
                        k.Opening = k.Want > Tempts[k.Step] ? k.Opening + dt : 0;
                        if (k.Opening > k.Numbers.Opening) k.Nerve = 1;
                        else if (k.Mind.Time > (k.Step >= 3 ? 45 : 100)) { if (k.Step < 3) return Leave; k.Temper = PackTemper.Hunters; }
                        break;
                }
                foreach (Fiend f in k.Members) if (f.IsWatched && p.HasLamp) k.Nerve -= 0.02 * dt;
                k.Nerve = GameMath.Clamp(k.Nerve);
                if (!k.HasFeinted && k.Nerve > 0.55 && k.Step >= 2) { k.HasFeinted = true; return Feint; }
                // A silence into which somebody still speaks is none. So they let the last word end.
                return k.Nerve >= 1 && k.World.Taunts.IsSilentFor(k.Chosen) ? Hush : null;
            });

        /// <summary>One of them runs in and out again, without a blow. Whoever strikes at it only loses breath.</summary>
        public static readonly State<Pack> Feint = new State<Pack>("feint", Rule, null, (k, dt) =>
        {
            Prey? p = k.FindPrey(k.Chosen);
            Fiend? f = null;
            foreach (Fiend m in k.Members) if (m.Kind == FiendKind.Ribling && (f == null || m.Id < f.Id)) f = m;
            if (p == null || f == null || k.Mind.Time > 2.2) return Stalk;
            Encircle(k, p, dt);
            double a = GameMath.Heading(f.X - p.X, f.Z - p.Z), r = k.Mind.Time < 1.2 ? 2.7 : 10;
            Send(k, f, Gait.Run, p.Id, p.X + StableMath.Sin(a) * r, p.Z + StableMath.Cos(a) * r);
            return null;
        });

        /// <summary>It is about to fall silent, and only waits for a voice to end. Nobody begins another one.</summary>
        public static bool IsAboutToHush(Pack k) => k.Mind.Current == Stalk && k.Nerve >= 1;

        /// <summary>Everything stops. Steps, breath and voices, and even the wind.</summary>
        public static readonly State<Pack> Hush = new State<Pack>("hush", Rule,
            k =>
            {
                k.HoldsUntil = k.World.Now + HushTime; k.TiltsUntil = 0;
                foreach (Fiend f in k.Members) Send(k, f, Gait.Hold, k.Chosen, f.X, f.Z);
                k.World.Tell(k, PackDeed.Hush, k.FindPrey(k.Chosen));
            },
            (k, dt) =>
            {
                foreach (Fiend f in k.Members) { f.Order.Gait = Gait.Hold; f.Order.Prey = k.Chosen; }
                return k.World.Now >= k.HoldsUntil - 1e-6 ? Press : null;
            });

        /// <summary>They are here.</summary>
        public static readonly State<Pack> Press = new State<Pack>("press", Rule,
            k =>
            {
                k.HasRushed = true; k.Raid = k.World.PackRandom.Range(0.8, 1.25) * (k.Temper == PackTemper.Hunters ? 45 : k.Temper == PackTemper.Stalkers ? 17 : 10);
                k.World.HasRushed(k);
                k.World.Tell(k, PackDeed.Rush, k.FindPrey(k.Chosen));
            },
            (k, dt) =>
            {
                Prey? p = k.FindPrey(k.Chosen);
                if (p == null) return Stalk;
                if (k.IsGentle && (k.Slain >= 2 || AnyoneNearlyDown(k))) return Leave;
                if (k.IsBehindABar(p)) { k.Nerve = 0.4; return Stalk; }
                if (!k.HasSavoured && p.Health < 0.25 && p.Health > 0) { k.HasSavoured = true; k.HoldsUntil = k.World.Now + 1.2; k.TiltsUntil = k.World.Now + 1.2; }
                Swarm(k, p);
                if (k.Mind.Time < k.Raid || k.IsRelentless) return null;
                k.Nerve = k.Temper == PackTemper.Hunters ? 0.7 : 0.4;
                return Break;
            });

        /// <summary>Back out of reach, all at once.</summary>
        public static readonly State<Pack> Break = new State<Pack>("break", Rule,
            k => { k.Raid = k.World.PackRandom.Range(2.5, 4.5); k.World.Tell(k, PackDeed.Break, null); },
            (k, dt) =>
            {
                Prey? p = k.FindPrey(k.Chosen);
                if (p != null) Encircle(k, p, dt, true);
                return p == null || k.Mind.Time > k.Raid ? Stalk : null;
            });

        /// <summary>They have had enough, for now. In every direction, and together again somewhere behind.</summary>
        public static readonly State<Pack> Scatter = new State<Pack>("scatter", null,
            k => { k.Raid = k.World.PackRandom.Range(14, 24); k.Temper = PackTemper.Opportunists; k.Courage = 0.45; k.World.Tell(k, PackDeed.Break, null); },
            (k, dt) =>
            {
                Prey? p = NearestOf(k, k.X, k.Z);
                for (int i = 0; i < k.Members.Count; i++) FleeFrom(k, k.Members[i], p, 30, i * 1.3 - k.Members.Count * 0.65);
                k.Ending = PackEnding.Scattered;
                return k.Members.Count < 3 ? Leave : k.Mind.Time > k.Raid ? Stalk : null;
            });

        /// <summary>At a border of the depth they stop, side by side, and look.</summary>
        public static readonly State<Pack> Row = new State<Pack>("row", Rule,
            k => k.WasAtBorder = true,
            (k, dt) =>
            {
                Prey? p = k.FindPrey(k.Chosen);
                if (p == null || k.Mind.Time > 14) return Leave;
                if (Depth.StepAt(p.X, p.Z) >= k.LeastStep) { k.Nerve = Math.Max(k.Nerve, 0.6); return Stalk; }
                foreach (Fiend f in k.Members) Send(k, f, k.Mind.Time < 5 ? Gait.Run : Gait.Hold, p.Id, p.X, p.Z);
                return null;
            });

        /// <summary>A great beast is on its way. In the same second every head turns to where it comes from, and then they go.</summary>
        public static readonly State<Pack> Silent = new State<Pack>("silent", null,
            k =>
            {
                GroundPoint to = k.World.LairNear(k.X, k.Z);
                foreach (Fiend f in k.Members) Send(k, f, Gait.Hold, 0, to.X, to.Z);
                k.HoldsUntil = k.World.Now + 1e9; k.World.Tell(k, PackDeed.Gone, null);
            },
            (k, dt) =>
            {
                GroundPoint to = k.World.LairNear(k.X, k.Z);
                foreach (Fiend f in k.Members) f.TurnTo(to.X, to.Z, dt);
                return k.Mind.Time > 2 ? Leave : null;
            });

        /// <summary>Away from everybody, and gone when nobody can see it.</summary>
        public static readonly State<Pack> Leave = new State<Pack>("leave", null,
            k => { k.HoldsUntil = k.World.Now + 1e9; k.World.Tell(k, PackDeed.Gone, null); },
            (k, dt) =>
            {
                Prey? p = NearestOf(k, k.X, k.Z, true);
                for (int i = k.Members.Count - 1; i >= 0; i--)
                {
                    Fiend f = k.Members[i];
                    FleeFrom(k, f, p, 70, 0);
                    double gap = k.NearestGap(f.X, f.Z);
                    if (gap > 45 || (k.Mind.Time > 9 && gap > 24) || k.Mind.Time > 25) f.Vanish();
                }
                return null;
            });

        // --- Whom it wants ---

        private static void Choose(Pack k)
        {
            GameServer w = k.World;
            IReadOnlyList<Prey> prey = ((ICreatureWorld)w).Prey;
            Prey? best = null, chosen = null;
            double most = double.NegativeInfinity;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey p = prey[i];
                double d = GameMath.Distance(p.X, p.Z, k.X, k.Z);
                if (!p.IsOpen || p.IsOverlooked || d > (p.Id == k.Chosen ? LoseAt + 8 : LoseAt)) continue;
                if (p.Id == k.Chosen) chosen = p;
                double want = Weakness.Of(p, ShareBehind(k, p), p.Id == k.Chosen);
                // In the last step it looks where everybody will be in a moment.
                if (k.Step == Depth.Deepest && p.Party > 1 && p.Apart < 13) want += 0.05 * GameMath.Clamp(p.Parting);
                // Of two who are alike it takes the nearer.
                double score = want - d * 0.002 - (p.IsInWater ? k.CanWade ? 0.1 : 0.6 : 0);
                if (score > most) { most = score; best = p; k.Want = p.Id == k.Chosen || want > k.Want ? want : k.Want; }
            }
            if (best == null) { k.Chosen = 0; k.Want = 0; return; }
            if (best != chosen && chosen != null && w.Now < k.NextChoice && !best.IsDecoy) best = chosen;
            k.Want = Weakness.Of(best, ShareBehind(k, best), best.Id == k.Chosen);
            if (best.Id == k.Chosen) return;
            k.Chosen = best.Id; k.ChosenAt = w.Now; k.NextChoice = w.Now + 4;
            if (k.Mind.Current != Approach) w.Tell(k, PackDeed.Chosen, best);
        }

        private static double ShareBehind(Pack k, Prey p)
        {
            if (k.Members.Count == 0) return 0;
            int behind = 0;
            foreach (Fiend f in k.Members) if (Math.Abs(GameMath.WrapAngle(GameMath.Heading(f.X - p.X, f.Z - p.Z) - p.Gaze)) > 1.6) behind++;
            return (double)behind / k.Members.Count;
        }

        private static Prey? NearestOf(Pack k, double x, double z, bool withFallen = false)
        {
            Prey? best = null;
            double least = double.PositiveInfinity;
            IReadOnlyList<Prey> prey = ((ICreatureWorld)k.World).Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey p = prey[i];
                if (p.IsDecoy ? withFallen : !(p.IsOpen || (withFallen && p.Down)) || (p.IsOverlooked && !withFallen)) continue;
                double d = GameMath.Distance(p.X, p.Z, x, z);
                if (d < least) { least = d; best = p; }
            }
            return best;
        }

        private static bool AnyoneNearlyDown(Pack k)
        {
            IReadOnlyList<Prey> prey = ((ICreatureWorld)k.World).Prey;
            for (int i = 0; i < prey.Count; i++) if (!prey[i].IsDecoy && prey[i].Health < 0.3 && GameMath.Distance(prey[i].X, prey[i].Z, k.X, k.Z) < 30) return true;
            return false;
        }

        // --- Where they go ---

        private static void Send(Pack k, Fiend f, Gait gait, int prey, double x, double z)
        {
            k.Unbar(ref x, ref z);
            f.Order = new Order { Gait = gait, Prey = prey, X = x, Z = z };
        }

        /// <summary>All round somebody, and most of them behind. They hold their places as they walk, and shift against the way that they turn.</summary>
        private static void Encircle(Pack k, Prey p, double dt, bool quickly = false)
        {
            int n = k.Members.Count, t = (int)k.Temper;
            if (n == 0) return;
            k.Drift += 0.07 * dt * (k.Id % 2 == 0 ? 1 : -1);
            // Stalkers keep to the back, and everybody else shuts the ring.
            double arc = k.Temper == PackTemper.Stalkers ? 2.6 : GameMath.Tau * (n - 1) / n, from = p.Gaze + Math.PI + k.Drift - arc / 2;
            double shot = k.Shot > 0 ? 18 : 0;
            SortBySide(k, p, from);
            for (int i = 0; i < n; i++)
            {
                Fiend f = k.Members[i];
                double a = from + (n == 1 ? arc / 2 : arc * i / (n - 1)), spread = (f.Id * 7919 % 100) / 100.0;
                double r = Math.Max(shot, GameMath.Lerp(RingLeast[t], RingMost[t], spread) + (f.Nature.IsLeader ? 2.5 : 0));
                // They come a little closer as they lose their patience.
                if (k.Temper != PackTemper.Opportunists && shot == 0) r -= 2.2 * k.Nerve;
                // Round the ring and never across it: through the middle nobody could creep unseen.
                double now = GameMath.Heading(f.X - p.X, f.Z - p.Z), turn = GameMath.WrapAngle(a - now);
                if (Math.Abs(turn) > 0.6) a = now + Math.Sign(turn) * 0.6;
                // Where that will be in a moment, or they would trail behind whoever walks.
                double x = p.X + p.VelocityX * 0.7 + StableMath.Sin(a) * r, z = p.Z + p.VelocityZ * 0.7 + StableMath.Cos(a) * r, far = GameMath.Distance(f.X, f.Z, x, z);
                // Nobody walks across the ring in sight of the one in the middle.
                double d = GameMath.Distance(f.X, f.Z, p.X, p.Z);
                Gait gait = quickly || far > 8 || d > r + 5 ? Gait.Run : p.Speed > 1.2 ? Gait.Follow : f.Kind == FiendKind.Reeve ? Gait.Creep : f.Kind == FiendKind.Murmur && (f.Id + (int)(k.World.Now / 5)) % 2 == 0 ? Gait.Creep : Gait.Burst;
                Send(k, f, gait, p.Id, x, z);
            }
        }

        /// <summary>By their side of somebody, so that they do not cross one another's way.</summary>
        private static void SortBySide(Pack k, Prey p, double from)
        {
            List<Fiend> all = k.Members;
            for (int i = 1; i < all.Count; i++)
            {
                Fiend f = all[i];
                double a = Side(f);
                int j = i;
                for (; j > 0 && Side(all[j - 1]) > a + 0.12; j--) all[j] = all[j - 1];
                all[j] = f;
            }

            double Side(Fiend f) { double a = GameMath.Heading(f.X - p.X, f.Z - p.Z) - from; return a - Math.Floor(a / GameMath.Tau) * GameMath.Tau; }
        }

        private static void FleeFrom(Pack k, Fiend f, Prey? p, double metres, double aside)
        {
            double a = (p != null ? GameMath.Heading(f.X - p.X, f.Z - p.Z) : f.Yaw) + aside;
            double d = p != null ? GameMath.Distance(f.X, f.Z, p.X, p.Z) : 0;
            f.Order = new Order { Gait = d < metres - 2 ? Gait.Run : Gait.Hold, Prey = d < metres - 2 ? 0 : p?.Id ?? 0, X = f.X + StableMath.Sin(a) * 12, Z = f.Z + StableMath.Cos(a) * 12 };
        }

        /// <summary>
        /// The rush and what follows. As many as have a turn go in to strike. Two lean on the one whom they want, from the
        /// side on which their friends are, and up to three stand against the friend who is nearest and push them off. Up to
        /// four lean on somebody who is alone. The others wait on the far side, so that whoever goes for them goes away from
        /// their friends by themselves.
        /// </summary>
        private static void Swarm(Pack k, Prey p)
        {
            GameServer w = k.World;
            Prey? friend = null;
            double fx = 0, fz = 0, least = 16;
            int friends = 0;
            IReadOnlyList<Prey> prey = ((ICreatureWorld)w).Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey q = prey[i];
                double d = GameMath.Distance(p.X, p.Z, q.X, q.Z);
                if (q == p || q.Down || q.IsDecoy || q.Safe || d > 22) continue;
                fx += q.X; fz += q.Z; friends++;
                if (d < least && !k.IsBehindABar(q)) { least = d; friend = q; }
            }

            // Whoever cannot follow into the water stands on the bank and looks.
            bool isInWater = p.IsInWater;
            bool lures = k.MayLure && friends > 0;
            double away = friends > 0 ? GameMath.Heading(p.X - fx / friends, p.Z - fz / friends) : 0;

            // Those who strike now, or go in to. For a turn that nobody has yet two go in, and whoever is first has it.
            int rank = k.Rank, wanted = rank > 1 ? 0 : Math.Max(w.Turns.For(p, k.Step), w.Turns.On(p.Id) == 0 ? 2 : 1), strikers = 0, free = 0;
            foreach (Fiend f in k.Members)
            {
                if (f.Now == Fiend.State.Act) { if (!f.Nature.IsLeader) strikers++; continue; }
                if (f.IsFree) free++;
            }
            foreach (Fiend f in k.Members)
            {
                f.IsSent = f.Now == Fiend.State.Act;
                if (!isInWater || f.Wades || f.IsSent) continue;
                f.IsSent = true;
                Send(k, f, GameMath.Distance(f.X, f.Z, p.X, p.Z) > 13 ? Gait.Run : Gait.Hold, p.Id, p.X, p.Z);
            }
            Fiend? first = null;
            for (; strikers < wanted; strikers++)
            {
                Fiend? best = null;
                double most = double.NegativeInfinity;
                foreach (Fiend f in k.Members)
                {
                    if (f.IsSent || !f.IsFree || f.Nature.IsLeader || w.Now + 0.35 < f.RestsUntil) continue;
                    double d = GameMath.Distance(f.X, f.Z, p.X, p.Z), behind = Math.Abs(GameMath.WrapAngle(GameMath.Heading(f.X - p.X, f.Z - p.Z) - p.Gaze));
                    double score = (f.Order.Gait == Gait.Strike ? 3 : 0) - d * 0.45 + (behind > 1.6 ? 1.6 : 0) - (f.IsWatched ? 2.5 : 0) - (f.Presses ? 0.8 : 0) + (lures ? 1.2 * StableMath.Cos(GameMath.Heading(f.X - p.X, f.Z - p.Z) - away) : 0)
                        // Badly hurt, a hunter has nothing left to lose, and everybody else lets others go first.
                        + (!f.IsBadlyHurt ? 0 : k.Temper == PackTemper.Hunters ? 1.5 : -3);
                    if (score > most) { most = score; best = f; }
                }
                if (best == null) break;
                best.IsSent = true; first ??= best;
                best.Order = new Order { Gait = Gait.Strike, Prey = p.Id, X = p.X, Z = p.Z };
            }

            // Those who shut somebody off from their friends, and those who push the friend away.
            // Whoever walks on finds somebody in the way.
            bool walks = p.Speed > 2;
            double ahead = GameMath.Heading(p.VelocityX, p.VelocityZ);
            double lead = friends > 0 ? GameMath.Heading(fx / friends - p.X, fz / friends - p.Z) : first != null ? GameMath.Heading(p.X - first.X, p.Z - first.Z) : p.Gaze + Math.PI;
            int left = 0;
            foreach (Fiend f in k.Members) if (!f.IsSent && f.IsFree && !f.IsSpent && !f.Nature.IsLeader) left++;
            int holders = friend != null && least < 9 ? Math.Min(MostHold, left / 2) : 0, pressers = Math.Min(friend != null && least < 9 ? PressBesideFriend : MostPress, left - holders);
            if (!k.MayPress || rank > 1) holders = pressers = 0;
            if (walks && pressers > 1) { Lean(k, p, ahead); pressers--; }
            // Between two who stand shoulder to shoulder there is no room yet. Then they push from both sides of the gap.
            bool hasRoom = friend == null || least > 1.5;
            for (int i = hasRoom ? 0 : 1; i < pressers + (hasRoom ? 0 : 1); i++) Lean(k, p, lead + (i == 0 ? 0 : i == 1 ? Beside : i == 2 ? -Beside : friends > 0 ? Beside * 2 : Math.PI));
            if (friend != null) for (int i = 0; i < holders; i++) Lean(k, friend, GameMath.Heading(p.X - friend.X, p.Z - friend.Z) + (i == 0 ? Beside / 2 : i == 1 ? -Beside / 2 : Beside * 1.5));

            int around = 0;
            foreach (Fiend f in k.Members)
            {
                if (f.IsSent) continue;
                if (f.Nature.IsLeader && rank <= 1) { f.Order = new Order { Gait = Gait.Strike, Prey = p.Id, X = p.X, Z = p.Z }; continue; }
                double now = GameMath.Heading(f.X - p.X, f.Z - p.Z), a = now + (lures ? GameMath.Clamp(GameMath.WrapAngle(away + (around % 3 - 1) * 0.7 - now), -0.6, 0.6) : k.Id % 2 == 0 ? 0.5 : -0.5), r = 3.4 + around++ % 3 * 0.8 + rank * 1.1 + (f.IsBadlyHurt && k.Temper != PackTemper.Hunters ? 1.6 : 0);
                double x = p.X + p.VelocityX * 0.6 + StableMath.Sin(a) * r, z = p.Z + p.VelocityZ * 0.6 + StableMath.Cos(a) * r;
                Send(k, f, GameMath.Distance(f.X, f.Z, x, z) > 3.5 ? Gait.Run : p.Speed > 1.2 ? Gait.Follow : Gait.Burst, p.Id, x, z);
            }
        }

        /// <summary>Sends the nearest one that has nothing to do and is not spent to lean on somebody from one side.</summary>
        private static void Lean(Pack k, Prey p, double side)
        {
            Fiend? best = null;
            double least = 9, x = p.X + StableMath.Sin(side) * 0.8, z = p.Z + StableMath.Cos(side) * 0.8;
            foreach (Fiend f in k.Members)
            {
                if (f.IsSent || !f.IsFree || f.IsSpent || f.Nature.IsLeader || (f.IsBadlyHurt && k.Temper != PackTemper.Hunters)) continue;
                double d = GameMath.Distance(f.X, f.Z, x, z) - (f.Order.Gait == Gait.Press && f.Order.Prey == p.Id ? 1 : 0);
                if (d < least) { least = d; best = f; }
            }
            if (best == null) return;
            best.IsSent = true;
            // A small turn of the head must not make them change places all the time.
            if (best.Order.Gait == Gait.Press && best.Order.Prey == p.Id && Math.Abs(GameMath.WrapAngle(best.Order.Side - side)) < 0.35) return;
            best.Order = new Order { Gait = Gait.Press, Prey = p.Id, Side = side, X = p.X, Z = p.Z };
        }

        // --- What happens to it ---

        /// <summary>Struck from where it cannot go. The first time it draws back, and the second time it leaves. From hallowed ground, and over a border, it leaves at once.</summary>
        public static void Hurt(Pack k, ServerPlayer by)
        {
            State<Pack> now = k.Mind.Current;
            if (now == Leave || now == Silent) return;
            Prey? p = k.FindPrey(by.Id);
            if (p == null) return;
            if (p.Safe || Depth.StepAt(p.X, p.Z) < k.LeastStep) { k.IsSpent = true; k.Mind.Go(Leave); return; }
            if (k.IsBehindABar(p) && now != Press) { if (++k.Shot >= 2) k.Mind.Go(Leave); return; }
            // Struck on its way in, it comes at once.
            if (now == Approach || now == Stalk) k.Nerve = Math.Min(1, k.Nerve + 0.35);
        }
    }
}

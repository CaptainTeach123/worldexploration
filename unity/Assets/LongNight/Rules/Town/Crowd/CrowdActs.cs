#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // What a party does where it stops, and what it carries there.
    internal sealed partial class CrowdPlanner
    {
        private static CrowdAct A(string name, double seconds) => new CrowdAct(name, seconds);

        /// <summary>What they have with them on the whole errand. A thing that needs both arms is only carried from door to door.</summary>
        private string? LoadOf(Party p)
        {
            CrowdMember m = p.Members[0];
            if (p.Kind == Kind.Alone) { if (m.IsOld) return TownProp.Cane; double r = _random.Next(); return r < (m.Look >= 94 ? 0.45 : 0.12) ? TownProp.Basket : null; }
            return p.Kind == Kind.Mother ? _random.Next() < 0.5 ? TownProp.Basket : TownProp.Infant : p.Kind == Kind.Friends && _random.Next() < 0.35 ? TownProp.Basket : null;
        }

        private static string? PropOf(Party p, int i, string? load)
        {
            switch (p.Kind)
            {
                case Kind.Hamper: return i == 0 ? TownProp.Hamper : TownProp.HamperEnd;
                case Kind.OldMen: return p.Members[i].IsOld ? TownProp.Cane : null;
                case Kind.Nuns: return i == 0 ? TownProp.Book : null;
                case Kind.Family: return i == 0 ? TownProp.Bundle : i == 1 ? TownProp.Infant : null;
                default: return i == 0 ? load : null;
            }
        }

        private void Do(Party p, double start, CrowdWay way, double speed, CrowdSpot spot, double until, string? load)
        {
            int n = p.Members.Length;
            double stays = until - start - way.Length / speed;
            CrowdAct[][] acts = p.Kind == Kind.Alone ? new[] { Alone(p.Members[0], spot.Kind, start, stays) } : Together(p, spot.Kind, stays);
            string? there = p.Kind == Kind.Alone ? InHand(spot.Kind, start, load) : null;
            Go(p, start, way, speed, i =>
            {
                GroundPoint at = spot.At;
                double yaw = spot.Yaw;
                if (n > 1 && (spot.Kind == SpotKind.Talk || spot.Kind == SpotKind.Fountain))
                {
                    // In a ring, looking at one another.
                    double a = spot.Yaw + i * GameMath.Tau / n, r = n == 2 ? 0.56 : n == 3 ? 0.72 : 0.85;
                    at = new GroundPoint(spot.At.X + StableMath.Sin(a) * r, spot.At.Z + StableMath.Cos(a) * r); yaw = a + Math.PI;
                }
                else if (n > 1) { at = GroundPoint.FromLocal(spot.At.X, spot.At.Z, spot.Yaw, (i - (n - 1) / 2.0) * 0.82, i % 2 == 0 ? 0 : -0.15); yaw = spot.Yaw + (i == 0 ? 0.12 : -0.12); }
                if (Solids.IsBlocked(at.X, at.Z, 0.33)) at = Grid.TryNearest(at.X, at.Z, out GroundPoint free, 1.6, 1) ? free : spot.At;
                return (at, yaw, acts[Math.Min(i, acts.Length - 1)], PropOf(p, i, load), i == 0 && there != null ? there : PropOf(p, i, load));
            });
        }

        /// <summary>What is taken in hand at the place itself: a broom out of the doorway, bread out of a pocket.</summary>
        private string? InHand(SpotKind k, double t, string? load)
        {
            if (k == SpotKind.Doorstep && _sweeps) return TownProp.Broom;
            if ((k == SpotKind.Bench || k == SpotKind.Lean) && load == null && t > Sec(185) && t < Sec(236)) return TownProp.Bread;
            return load;
        }
        private bool _sweeps;

        private CrowdAct[] Alone(CrowdMember m, SpotKind k, double t, double stays)
        {
            _sweeps = false;
            bool dawn = t < Sec(55), noon = t > Sec(185) && t < Sec(236);
            string Fidget() { string[] f = { Pastime.Scratch, Pastime.Yawn, Pastime.Cough, Pastime.Look, Pastime.Stretch, Pastime.Swat, Pastime.RubHands }; return f[_random.Index(f.Length)]; }
            double Of(string act) => act == Pastime.Look ? 8.5 : act == Pastime.Stretch ? 7 : act == Pastime.Cough ? 6.5 : act == Pastime.Yawn ? 6 : act == Pastime.Swat ? 4 : 5;
            string own = Fidget(), other = Fidget();
            switch (k)
            {
                case SpotKind.Lean: return noon ? new[] { A(Pastime.Eat, 16.5), A(Pastime.Lean, stays) } : new[] { A(Pastime.Lean, stays * 0.45), A(own, Of(own)), A(Pastime.Lean, 14), A(other, Of(other)), A(Pastime.Lean, 60) };
                case SpotKind.Bench: return new[] { A(Pastime.Sit, 200) };
                case SpotKind.Shrine: return _random.Next() < 0.5 ? new[] { A(Pastime.Cross, 5.6), A(Pastime.Kneel, stays - 11), A(Pastime.Cross, 5.6), A(Pastime.Mourn, 20) } : new[] { A(Pastime.Pray, stays - 7), A(Pastime.Cross, 5.6), A(Pastime.Mourn, 20) };
                case SpotKind.Stall: return new[] { A(Pastime.Buy, 6), A(Pastime.Haggle, 13), A(Pastime.CountCoins, 7), A(Pastime.Buy, 30) };
                case SpotKind.Fountain: return new[] { A(Pastime.LookUp, 7), A(own, Of(own)), A(Pastime.Wait, 9), A(Pastime.Stand, 20) };
                case SpotKind.Talk: return new[] { A(Pastime.Wait, 9), A(own, Of(own)), A(Pastime.Stamp, 4.8), A(Pastime.Wait, 9), A(Pastime.Shrug, 2.6), A(Pastime.Stand, 20) };
                case SpotKind.Board: return new[] { A(Pastime.Read, stays * 0.55), A(Pastime.Scratch, 5), A(Pastime.Read, 40) };
                case SpotKind.Chop: return new[] { A(Pastime.Chop, 14), A(Pastime.Stretch, 7), A(Pastime.Chop, 60) };
                case SpotKind.Carpenter: return new[] { A(Pastime.Saw, 13.6), A(Pastime.Nail, 10), A(Pastime.Stretch, 7), A(Pastime.Nail, 7.5), A(Pastime.Saw, 60) };
                case SpotKind.Window: return new[] { A(Pastime.BoardUp, 15), A(Pastime.Shrug, 2.6), A(Pastime.BoardUp, 60) };
                case SpotKind.Brazier: return new[] { A(Pastime.Warm, 12), A(Pastime.RubHands, 5), A(Pastime.Stamp, 4.8), A(Pastime.Warm, 60) };
                case SpotKind.Grave: return new[] { A(Pastime.Mourn, stays - 7), A(Pastime.Cross, 5.6), A(Pastime.Mourn, 20) };
                case SpotKind.Pew: return new[] { A(Pastime.Cross, 5.6), A(Pastime.Kneel, stays * 0.5), A(Pastime.Pray, 100) };
                case SpotKind.Beggar: return new[] { A(Pastime.Beg, 1000) };
                case SpotKind.Doorstep:
                    double roll = _random.Next();
                    if (roll < 0.30) { _sweeps = true; return new[] { A(Pastime.Sweep, 60) }; }
                    if (roll < 0.50) return new[] { A(Pastime.Scrub, 60) };
                    if (roll < 0.68 && dawn) return new[] { A(Pastime.Slops, 4.5), A(Pastime.Peer, 6), A(Pastime.Stretch, 30) };
                    return m.Look >= 94 ? new[] { A(Pastime.CallOut, 6), A(Pastime.Wait, 9), A(Pastime.CallOut, 6), A(Pastime.Peer, 30) } : new[] { A(Pastime.Peer, 6), A(own, Of(own)), A(Pastime.Look, 8.5), A(Pastime.Peer, 30) };
                default: return new[] { A(Pastime.Stand, 30) };
            }
        }

        private CrowdAct[][] Together(Party p, SpotKind k, double stays)
        {
            double roll = _random.Next();
            if (p.Kind == Kind.Mother)
            {
                var child = new[] { A(Pastime.Look, 8.5), A(Pastime.Play, 12), A(Pastime.Scratch, 5), A(Pastime.Play, 40) };
                if (k == SpotKind.Stall) return new[] { new[] { A(Pastime.Buy, 12), A(Pastime.CountCoins, 7), A(Pastime.Buy, 40) }, child };
                if (k == SpotKind.Shrine) return new[] { new[] { A(Pastime.Cross, 5.6), A(Pastime.Mourn, 40) }, new[] { A(Pastime.Look, 8.5), A(Pastime.Cross, 5.6), A(Pastime.Scratch, 40) } };
                return roll < 0.5 ? new[] { new[] { A(Pastime.Comfort, 18), A(Pastime.Greet, 3), A(Pastime.Stand, 30) }, new[] { A(Pastime.Weep, 18), A(Pastime.Greet, 3), A(Pastime.Play, 30) } } : new[] { new[] { A(Pastime.Point, 5), A(Pastime.Converse, 40) }, new[] { A(Pastime.LookUp, 5), A(Pastime.Answer, 11), A(Pastime.Play, 40) } };
            }
            if (p.Kind == Kind.Nuns) return new[] { new[] { A(Pastime.Pray, 60) }, new[] { A(Pastime.Cross, 5.6), A(Pastime.Mourn, 60) } };
            if (p.Kind == Kind.Family) return new[] { new[] { A(Pastime.Look, 60) }, new[] { A(Pastime.Mourn, 60) }, new[] { A(Pastime.Yawn, 6), A(Pastime.Stamp, 7.2), A(Pastime.Look, 60) }, new[] { A(Pastime.Scratch, 5), A(Pastime.LookUp, 7), A(Pastime.Yawn, 60) } };
            if (p.Kind == Kind.OldMen) return new[] { new[] { A(Pastime.Greet, 3), A(Pastime.Converse, 22), A(Pastime.Cough, 6.5), A(Pastime.Converse, 60) }, new[] { A(Pastime.Greet, 3), A(Pastime.Answer, 22), A(Pastime.Comfort, 6.5), A(Pastime.Answer, 60) }, new[] { A(Pastime.Greet, 5.6), A(Pastime.Answer, 13), A(Pastime.Shrug, 2.6), A(Pastime.Answer, 60) } };
            // Two friends, and always one half for each of them.
            string[] first = roll < 0.45 ? new[] { Pastime.Greet, Pastime.Converse, Pastime.Give, Pastime.Converse } : roll < 0.62 ? new[] { Pastime.Greet, Pastime.Haggle, Pastime.Give, Pastime.Converse } : roll < 0.80 ? new[] { Pastime.Whisper, Pastime.Converse, Pastime.Whisper, Pastime.Converse } : roll < 0.90 ? new[] { Pastime.Greet, Pastime.Comfort, Pastime.Comfort, Pastime.Converse } : new[] { Pastime.Argue, Pastime.Haggle, Pastime.Argue, Pastime.Converse };
            var a = new CrowdAct[first.Length]; var b = new CrowdAct[first.Length];
            for (int i = 0; i < first.Length; i++) { double s = i == first.Length - 1 ? 66 : TimeOf(first[i]); a[i] = A(first[i], s); b[i] = A(Pastime.HalfOf(first[i]), s); }
            // The second to speak begins somewhere else in the same quarrel.
            if (first[0] == Pastime.Argue) b[0] = A(Pastime.Bargain, a[0].Seconds);
            return new[] { a, b };
        }

        /// <summary>One round of something that two do together. The lengths are those of the movements in StreetWorks.</summary>
        internal static double TimeOf(string act)
        {
            switch (act) { case Pastime.Greet: return 3; case Pastime.Converse: case Pastime.Answer: return 11; case Pastime.Haggle: case Pastime.Bargain: return 13; case Pastime.Whisper: case Pastime.Overhear: return 10; case Pastime.Comfort: case Pastime.Weep: return 9; case Pastime.Give: case Pastime.Take: return 5; default: return 8.4; }
        }

        // --- Those with a day of their own ---

        private void Beg()
        {
            int i = 0;
            foreach (CrowdSpot s in _spots.All)
            {
                if (s.Kind != SpotKind.Beggar) continue;
                double from = Sec(38 + i * 13), to = Sec(322 + i * 9);
                int door = DoorNear(s.At.X, s.At.Z, from), back = DoorNear(s.At.X, s.At.Z, to);
                Party p = Found(Kind.Alone, 0.74, (i == 1 ? 82 : 106 + i, 0.3, 0)); p.FreeAt = 1e9; i++;
                if (door < 0 || back < 0 || Way(default, s.At, door) is not CrowdWay w || Way(s.At, default, -1, back) is not CrowdWay home) continue;
                Go(p, from, w, 0.74, _ => (s.At, s.Yaw, new[] { A(Pastime.Beg, 1e6) }, null, TownProp.Bowl));
                Go(p, to, home, 0.8, null);
                Note(w, from, 0.74, to, 1);
            }
        }

        /// <summary>About ten go in by the west door when the bell rings, and come out when it is over.</summary>
        private void Mass()
        {
            double bell = Sec(76), over = Sec(125);
            var pews = new List<CrowdSpot>(); foreach (CrowdSpot s in _spots.All) if (s.Kind == SpotKind.Pew) pews.Add(s);
            int seated = 0;
            foreach (Party p in _parties)
            {
                if (seated >= 11 || pews.Count == 0) break;
                if (p.FreeAt > 0 || p.Kind != Kind.Alone || p.Members[0].IsSolemn || _random.Next() < 0.4) continue;
                CrowdSpot pew = pews[_random.Index(pews.Count)]; pews.Remove(pew);
                p.Door = DoorNear(_random.Range(-60, 60), _random.Range(-40, 60), Sec(40));
                if (p.Door < 0 || Way(default, pew.At, p.Door) is not CrowdWay w) continue;
                double leaves = bell + _random.Range(-8, 14) - w.Length / p.Speed, up = over + _random.Range(0, 16);
                if (leaves < 0) continue;
                Do(p, leaves, w, p.Speed, pew, up, p.Members[0].IsOld ? TownProp.Cane : null);
                int home = DoorNear(_random.Range(-60, 60), _random.Range(-50, 60), up + 30);
                if (Way(pew.At, default, -1, home) is not CrowdWay back) continue;
                Go(p, up, back, p.Speed, null); Note(w, leaves, p.Speed, bell, 1); Note(back, up, p.Speed, up + back.Length / p.Speed, 1);
                if (p.Members[0].IsOld) p.Legs[0][1].Prop = TownProp.Cane;
                p.Door = home; p.FreeAt = up + back.Length / p.Speed + 15; seated++;
            }
        }

        /// <summary>He knocks, waits and goes in. Whatever he finds there, he comes out shaking his head.</summary>
        private void Physician()
        {
            Party p = Found(Kind.Alone, 0.98, (119, 0.25, 0)); p.FreeAt = 1e9; p.Members[0].Hardiness = 0;
            int[] sick = { 27, 31, 26 };
            HouseDoor lodging = _town.Houses[32];
            double t = Sec(96) + _random.Range(0, 30);
            GroundPoint at = lodging.Step;
            int from = 32;
            foreach (int k in sick)
            {
                HouseDoor d = _town.Houses[k];
                if (!d.IsUsable || !lodging.IsUsable || Way(at, d.Step, from) is not CrowdWay w) return;
                double there = Go(p, t, w, 0.98, _ => (d.Step, d.Yaw + Math.PI, new[] { A(Pastime.Knock, 2.6), A(Pastime.Wait, 6), A(Pastime.Knock, 60) }, TownProp.Cane, TownProp.Cane));
                if (Way(d.Step, default, -1, k) is not CrowdWay enter) return;
                double opened = there + 12;
                Go(p, opened, enter, 0.9, _ => (d.Hall, d.Yaw, Array.Empty<CrowdAct>(), TownProp.Cane, null));
                if (Way(default, d.Step, k) is not CrowdWay leave) return;
                double done = opened + 26;
                Go(p, done, leave, 0.9, _ => (d.Step, d.Yaw, new[] { A(Pastime.Shrug, 5.2), A(Pastime.Cross, 60) }, TownProp.Cane, TownProp.Cane));
                Note(w, t, 0.98, done + 20, 1);
                t = done + 18; at = d.Step; from = -1;
            }
            if (Way(at, default, -1, 32) is CrowdWay home) Go(p, t, home, 0.98, _ => (lodging.Hall, 0, Array.Empty<CrowdAct>(), TownProp.Cane, null));
        }
    }
}

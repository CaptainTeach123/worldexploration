#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Blows, in both directions.
    public sealed partial class GameServer
    {
        private readonly List<Telegraph> _telegraphs = new List<Telegraph>();
        private int _lastTelegraph;

        internal IReadOnlyList<Telegraph> Telegraphs => _telegraphs;

        // --- From beasts ---

        Telegraph ICreatureWorld.Announce(Beast beast, Move move, double x, double z, double yaw, GroundPoint[]? points)
        {
            var blow = new Telegraph(++_lastTelegraph, beast.Id, move, x, z, yaw, Now + move.Windup, points);
            _telegraphs.Add(blow);
            return blow;
        }

        /// <summary>What has landed already runs on by itself.</summary>
        void ICreatureWorld.Hush(Beast beast) => _telegraphs.RemoveAll(t => t.By == beast.Id && !t.HasLanded);

        /// <summary>Lands every blow whose time has come, on exactly the ground that was marked.</summary>
        private void StepTelegraphs()
        {
            for (int i = _telegraphs.Count - 1; i >= 0; i--)
            {
                // A parry takes back other blows as well, so the list may be shorter than it was.
                if (i >= _telegraphs.Count) continue;
                Telegraph t = _telegraphs[i];
                double since = Now - t.LandsAt;
                if (since < 0) continue;
                if (since > t.Move.Lasts + Dt || !(_beasts.Find(q => q.Id == t.By) is Beast b)) { _telegraphs.RemoveAt(i); continue; }
                SoundLanding(t, b, since);
                if (t.Move.Douses) DouseFires(t);
                if (Strike(b, t)) continue;
                _telegraphs.Remove(t);
            }
        }

        private void SoundLanding(Telegraph t, Beast b, double since)
        {
            MoveShape shape = t.Move.Shape;
            if (!t.HasLanded)
            {
                t.HasLanded = t.IsSet = true;
                if (shape.Kind != ShapeKind.Falls) PlaySound(t.Move.Land, t.X, b.Y + 0.5, t.Z);
            }
            if (shape.Kind != ShapeKind.Falls) return;
            int now = (int)Math.Floor(since / shape.Every), before = (int)Math.Floor((since - Dt) / shape.Every);
            if (now != before && now < t.Points.Length) PlaySound(t.Move.Land, t.Points[now].X, b.Y + 0.3, t.Points[now].Z);
        }

        private void DouseFires(Telegraph t)
        {
            for (int i = 0; i < _things.Count; i++)
            {
                Thing fire = _things[i];
                if (!fire.IsBurning || !t.Covers(Now, fire.X, fire.Z) || !_charms.CanDrown(FindPlayer(fire.Owner))) continue;
                fire.Fuel = 0; fire.Until = Now + 60;
                PlaySound(Sounds.FireOut, fire.X, fire.Y + 0.4, fire.Z);
                foreach (ServerPlayer p in _players) if (p.DistanceTo(fire.X, fire.Z) < 25) Toast(p, "The water takes the fire.");
            }
        }

        /// <summary>Lands a blow on everyone whom it covers at this moment. False when somebody turned it aside.</summary>
        internal bool Strike(Beast beast, Telegraph blow)
        {
            Move move = blow.Move;
            for (int i = 0; i < _players.Count; i++)
            {
                ServerPlayer p = _players[i];
                Body b = p.Body;
                if (!p.IsUp || !IsInTheWorld(p) || !blow.Covers(Now, b.X, b.Z) || !blow.Meets(p.Id) || Avoids(p, move)) continue;
                ServerPlayer? shield = _charms.ShieldOf(p);
                if (shield != null && (move.CanBlock || _charms.IsRooted(shield)))
                {
                    if (!blow.Meets(shield.Id)) continue;
                    p = shield;
                }
                if (!Receive(beast, move, p)) return false;
            }
            return true;
        }

        private bool Avoids(ServerPlayer p, Move move)
        {
            Body b = p.Body;
            if (move.CanDodge && b.Action == ActionId.Dodge && b.ActionTime >= Moving.DodgeSafeFrom && b.ActionTime <= Moving.DodgeSafeUntil) return true;
            if (move.SparesKneeling && (p.Held & Buttons.Crouch) != 0 && !p.LanternLit) return true;
            return _charms.IsUntouchable(p);
        }

        /// <summary>One blow on one player. False when they parried it.</summary>
        private bool Receive(Beast beast, Move move, ServerPlayer p)
        {
            Body b = p.Body;
            bool rooted = _charms.IsRooted(p);
            bool faces = _charms.GuardsAllRound(p) || Math.Abs(GameMath.WrapAngle(GameMath.Heading(beast.X - b.X, beast.Z - b.Z) - b.Yaw)) < 1.1;
            bool guarded = b.Action == ActionId.Block && faces && (move.CanBlock || rooted);
            MusterOf(beast).TookHand(p.Id);
            if (guarded && move.CanParry && b.ActionTime < p.Calling.ParryTime)
            {
                ReportHit(beast.Id, p.Id, 0, beast.X, beast.Y + 1, beast.Z, HitResult.Parry);
                PlaySound("parry", b.X, b.Y + 1.2, b.Z, 1);
                Fight.Parried(beast, p.Id);
                _charms.HasParried(p, beast);
                return false;
            }
            // In daylight it is a shadow of what it was in the dark.
            double blow = move.Damage * (beast.IsInSun ? Hunting.SunBlow : 1) * (beast.IsGentle ? Gentle.Harm : 1);
            double damage = guarded ? TakeOnGuard(p, blow, rooted) : blow;
            if (!guarded)
            {
                b.Begin(ActionId.Stagger);
                if (move.Snuffs && p.LanternLit) { p.LanternLit = false; Toast(p, "Your lantern gutters out."); }
            }
            damage = _charms.Taken(p, damage * p.Calling.Hide);
            if (beast.IsGentle) damage = Math.Min(damage, Math.Max(0, p.Health - Gentle.Leaves));
            p.Foe = beast.Kind; p.FoeBlow = move.Id;
            Hurt(p, damage);
            RemindToRun(beast, p);
            if (p.IsUp) p.Owed.Owe(damage, guarded, Now); else p.Owed.Forfeit();
            if (move.Drags && !guarded && p.IsUp) Drag(b, beast);
            ReportHit(p.Id, beast.Id, damage, b.X, b.Y + 1.1, b.Z, guarded ? HitResult.Block : HitResult.Hit);
            PlaySound(guarded ? "parry" : "flesh", b.X, b.Y + 1.1, b.Z, 0.8);
            return true;
        }

        /// <summary>Returns what comes through a raised guard. A guard without stamina behind it breaks, unless it is rooted.</summary>
        private static double TakeOnGuard(ServerPlayer p, double damage, bool rooted)
        {
            Body b = p.Body;
            b.Stamina = Math.Max(0, b.Stamina - Stamina.BlockHit);
            b.StaminaDelay = 0.8;
            if (b.Stamina > 0 || rooted) return damage * (Weapons.Get(b.Weapon).BlockThrough * p.Calling.Guard);
            b.Begin(ActionId.Stagger);
            return damage * 0.7;
        }

        /// <summary>Pulls somebody to within reach of the beast's hands.</summary>
        private static void Drag(Body b, Beast beast)
        {
            double dx = beast.X - b.X, dz = beast.Z - b.Z, d = StableMath.Hypot(dx, dz);
            if (d < 0.1) return;
            double speed = Math.Min(18, Math.Max(0, d - 2.6) / PlayerStep.DragTime * 1.12);
            b.Begin(ActionId.Drag);
            b.DodgeX = dx / d * speed; b.DodgeZ = dz / d * speed;
        }

        private void Hurt(ServerPlayer p, double damage)
        {
            if (!p.IsUp) return;
            p.LastHurt = Now; p.Reviving = 0; p.Cooking = null; p.Mending = 0;
            double kept = damage >= p.Health ? _charms.Spare(p) : 0;
            if (kept > 0) { p.Health = kept; return; }
            p.Health -= damage;
            if (p.IsUp) _charms.Wounded(p); else Fall(p);
        }

        // --- From players ---

        /// <summary>Runs after each step of a player. Does nothing except while a stroke can land.</summary>
        private void Attack(ServerPlayer p)
        {
            Body b = p.Body;
            Weapon weapon = Weapons.Get(b.Weapon);
            Attack? attack = weapon.AttackFor(b.Action);
            if (attack == null || !attack.Lands(b.ActionTime)) return;
            bool silvered = p.SilverUntil > Now;
            if (weapon.Ranged) { if (!p.HasFired) Shoot(p, attack, silvered); return; }
            foreach (Beast c in _beasts)
            {
                if (c.Asleep || c.Hidden || p.Struck.Contains(c.Id) || c.DistanceTo(b.X, b.Z) - c.Species.Radius > attack.Reach) continue;
                if (!IsBefore(c, b.X, b.Z, b.Yaw, attack.Arc) && !IsBefore(c, p.StrokeX, p.StrokeZ, b.Yaw, attack.Arc)) continue;
                p.Struck.Add(c.Id);
                Wound(c, p, attack.Damage, b.Weapon, silvered, attack.Stagger);
            }
            if (p.Struck.Count == 0) MakeNoise(b.X, b.Z, 16, p.Id);
        }

        private static bool IsBefore(Beast c, double x, double z, double yaw, double arc) => Math.Abs(GameMath.WrapAngle(GameMath.Heading(c.X - x, c.Z - z) - yaw)) <= arc + 0.25;

        private void Shoot(ServerPlayer p, Attack attack, bool silvered)
        {
            Body b = p.Body;
            p.HasFired = true;
            if (!p.Pack.TryTake(ItemId.Bolt, 1)) { Toast(p, "No quarrels."); return; }
            double dx = StableMath.Sin(b.Yaw), dz = StableMath.Cos(b.Yaw);
            Thing bolt = Place(EntityKind.Bolt, b.X + dx * 0.6, b.Y + 1.4, b.Z + dz * 0.6);
            bolt.Yaw = b.Yaw; bolt.VelocityX = dx * 52; bolt.VelocityY = 1.2; bolt.VelocityZ = dz * 52;
            bolt.Damage = attack.Damage; bolt.Silvered = silvered; bolt.Owner = p.Id; bolt.Until = Now + 1.6;
            MakeNoise(b.X, b.Z, 20, p.Id);
        }

        internal void Wound(Beast c, ServerPlayer by, double damage, WeaponId weapon, bool silvered, double stagger)
        {
            bool telling = c.RiposteBy == by.Id && c.RiposteUntil > Now;
            if (telling) c.RiposteUntil = 0;
            double hide = c.Species.HurtBy(c, weapon, silvered);
            double dealt = damage * by.Calling.Might * c.Openness * _charms.Dealt(by, c, hide) * (telling ? Exchange.Riposte * Math.Max(1, hide) : hide) * Bearing(c);
            c.Health -= dealt;
            by.Health += by.Owed.WinBack(damage);
            MusterOf(c).TookHand(by.Id);
            ReportHit(c.Id, by.Id, dealt, c.X, c.Y + Math.Min(1.3, c.Species.Height * 0.6), c.Z, telling ? HitResult.Riposte : hide <= 0.5 ? HitResult.Immune : HitResult.Hit);
            if (telling) PlaySound(Sounds.Riposte, c.X, c.Y + 1, c.Z); else PlaySound("flesh", c.X, c.Y + 1, c.Z, hide <= 0.5 ? 0.35 : 1);
            MakeNoise(c.X, c.Z, 30, by.Id);
            c.Memory.Note(by.Id, by.Body.X, by.Body.Z, Now, 1);
            if (c.Health <= 0) { Slay(c); return; }
            Fight.Wounded(c, stagger * Math.Max(0.4, hide));
            Provoke(c, by.Id);
        }

        /// <summary>The share of any harm that reaches it. Hardly anything hurts it while it changes its manner.</summary>
        private static double Bearing(Beast c) => c.States.Current == Fight.Turn ? 0.2 : 1;

        /// <summary>Struck on the way in, it comes at once. Shot at from behind a fire, it goes and waits in the dark.</summary>
        private void Provoke(Beast c, int by)
        {
            State<Beast> now = c.States.Current;
            if (now == Fight.Close) { if (c.Kept > 3) c.States.Go(Fight.Leave); return; }
            if (c.IsHeld || now == Fight.Act || now == Fight.Wide) return;
            c.Target = by;
            c.States.Go(c.FindPrey() is Prey p && c.Species.Bars(c, p) != null ? Fight.Leave : Fight.Close);
        }

        /// <summary>A beast dies once in a world. Everybody who had a part in it is given what was made for them.</summary>
        private void Slay(Beast c)
        {
            Muster muster = MusterOf(c);
            c.Health = 0;
            Tell(new DeathEvent(c.Id), c.X, c.Z);
            Report(c, BeastDeed.Slain);
            PlaySound(c.Species.Cry, c.X, c.Y + 1, c.Z, 0.7);
            foreach (ServerPlayer p in _players)
            {
                // The fallen are given theirs too, for as long as they are not dead. Those who are elsewhere are not.
                if (muster.Includes(p.Id) && p.DistanceTo(c.X, c.Z) < 150) GiveTrophy(p, c.Kind);
            }
            muster.Clear();
            _telegraphs.RemoveAll(t => t.By == c.Id);
            c.Sleep();
            Director.HasSlain(c.Kind);
            SaveAll();
        }

        private void GiveTrophy(ServerPlayer p, CreatureKind beast)
        {
            OwnedTrophy? given = _charms.Award(p, beast);
            if (given != null) { Tell(new TrophyEvent(given.Value.Id, given.Value.Degree, p.Id), p); return; }
            Gain(p, ItemId.Coin, 90);
            Toast(p, "It has nothing left to teach you. You take 90 coin from what it had taken.");
        }

        /// <summary>Healing and raising count as taking part.</summary>
        private void HasHelped(ServerPlayer p) { if (Director.Awake is Beast b && b.HasMet && p.DistanceTo(b.X, b.Z) < 60) MusterOf(b).TookHand(p.Id); }

        private void ReportHit(int target, int by, double damage, double x, double y, double z, HitResult result) =>
            Tell(new HitEvent(target, by, (int)GameMath.RoundHalfUp(damage), GameMath.RoundTo(x), GameMath.RoundTo(y), GameMath.RoundTo(z), result), x, z);
    }
}

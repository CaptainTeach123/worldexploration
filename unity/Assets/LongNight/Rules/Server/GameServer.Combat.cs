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

        Telegraph ICreatureWorld.Announce(IFoe foe, Move move, double x, double z, double yaw, GroundPoint[]? points)
        {
            var blow = new Telegraph(++_lastTelegraph, foe.Id, move, x, z, yaw, Now + move.Windup, points) { IsLocal = foe.Rank != FoeRank.Great };
            _telegraphs.Add(blow);
            if (blow.IsLocal) Taunts.HasWarned();
            return blow;
        }

        /// <summary>What has landed already runs on by itself.</summary>
        void ICreatureWorld.Hush(IFoe foe) => _telegraphs.RemoveAll(t => t.By == foe.Id && !t.HasLanded);

        void ICreatureWorld.Fell(Beast beast) => Slay(beast);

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
                if (since > t.Move.Lasts + Dt || !(FindFoe(t.By) is IFoe b)) { _telegraphs.RemoveAt(i); continue; }
                SoundLanding(t, b, since);
                if (t.Move.Douses) DouseFires(t);
                if (Strike(b, t)) continue;
                _telegraphs.Remove(t);
            }
        }

        private void SoundLanding(Telegraph t, IFoe b, double since)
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
        internal bool Strike(IFoe foe, Telegraph blow)
        {
            Move move = blow.Move;
            for (int i = 0; i < _players.Count; i++)
            {
                ServerPlayer p = _players[i];
                Body b = p.Body;
                if (!p.IsUp || !IsInTheWorld(p) || !blow.Covers(Now, b.X, b.Z) ) continue;
                // No demon strikes through a trunk or a wall. Whoever steps behind one while it winds up is safe there.
                if (foe is Fiend f && !f.Reaches(b.X, b.Y, b.Z)) continue;
                if (!blow.Meets(p.Id) || Avoids(p, move)) continue;
                ServerPlayer? shield = _charms.ShieldOf(p);
                if (shield != null && (move.CanBlock || _charms.IsRooted(shield)))
                {
                    if (!blow.Meets(shield.Id)) continue;
                    p = shield;
                }
                if (!Receive(foe, move, p)) return false;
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
        private bool Receive(IFoe foe, Move move, ServerPlayer p)
        {
            Body b = p.Body;
            Beast? beast = foe as Beast;
            Fiend? fiend = foe as Fiend;
            bool isGentle = beast != null ? beast.IsGentle : fiend != null && fiend.Pack.IsGentle;
            bool rooted = _charms.IsRooted(p);
            bool faces = _charms.GuardsAllRound(p) || Math.Abs(GameMath.WrapAngle(GameMath.Heading(foe.X - b.X, foe.Z - b.Z) - b.Yaw)) < 1.1;
            bool guarded = b.Action == ActionId.Block && faces && (move.CanBlock || rooted);
            foe.Muster.TookHand(p.Id);
            Weapon blade = Weapons.Get(b.Weapon);
            if (guarded && move.CanParry && b.ActionTime < Math.Max(p.Calling.ParryTime, blade.ParryTime))
            {
                if (blade.Riposte != null) { b.Riposte = Fencing.RiposteTime; _charms.HasTurnedAside(p); }
                ReportHit(foe.Id, p.Id, 0, foe.X, foe.Y + 1, foe.Z, HitResult.Parry);
                PlaySound("parry", b.X, b.Y + 1.2, b.Z, 1);
                if (beast != null) { Fight.Parried(beast, p.Id); _charms.HasParried(p, beast); } else foe.Break(p);
                return false;
            }
            TakeBreath(p, move, guarded);
            // A whisper hurts nobody, and stops nobody in what they do.
            if (move.Damage <= 0)
            {
                ReportHit(p.Id, foe.Id, 0, b.X, b.Y + 1.4, b.Z, HitResult.Winded);
                return true;
            }
            // In daylight it is a shadow of what it was in the dark.
            double blow = move.Damage * (beast != null && beast.IsInSun ? Hunting.SunBlow : 1) * (isGentle ? Gentle.Harm : 1) * (fiend != null ? fiend.Pack.Numbers.Harm : 1);
            // Small ones have little weight behind a blow.
            double damage = guarded ? TakeOnGuard(p, blow, rooted, foe.Rank == FoeRank.Small ? Stamina.BlockHit * 0.4 : Stamina.BlockHit) : blow;
            // Two of them cannot keep somebody off balance for ever. The second blow still hurts.
            bool staggers = !guarded && (fiend == null || Now - p.StaggeredAt > Turns.NoSecondStagger);
            // What rises in her is stronger than anything small. It hurts her, and only a leader or a great beast strikes her out of the change.
            if (foe.Rank == FoeRank.Small && b.Action == ActionId.TurnShadow) staggers = false;
            if (fiend != null) Turns.HasStruck(p.Id);
            if (staggers && _charms.IsFirm(p)) staggers = false;
            if (staggers)
            {
                p.StaggeredAt = Now;
                b.Begin(ActionId.Stagger);
                if (move.Snuffs && p.LanternLit) { p.LanternLit = false; p.DarkAt = Now; Toast(p, "Your lantern gutters out."); }
            }
            damage = _charms.Taken(p, damage * p.Calling.Hide);
            if (isGentle) damage = Math.Min(damage, Math.Max(0, p.Health - Gentle.Leaves));
            p.Foe = beast?.Kind; p.FoeBlow = move.Id;
            Hurt(p, damage);
            if (beast != null) RemindToRun(beast, p);
            if (p.IsUp) p.Owed.Owe(damage, guarded, Now); else p.Owed.Forfeit();
            if (move.Drags && !guarded && p.IsUp) Drag(b, foe);
            if (move.Parts > 0 && p.IsUp) ThrowAside(p, foe, move.Parts * (guarded ? 0.33 : 1));
            ReportHit(p.Id, foe.Id, damage, b.X, b.Y + 1.1, b.Z, guarded ? HitResult.Block : HitResult.Hit);
            PlaySound(guarded ? "parry" : "flesh", b.X, b.Y + 1.1, b.Z, 0.8);
            return true;
        }

        /// <summary>Returns what comes through a raised guard. A guard without stamina behind it breaks, unless it is rooted.</summary>
        private static double TakeOnGuard(ServerPlayer p, double damage, bool rooted, double breath)
        {
            Body b = p.Body;
            b.Stamina = Math.Max(0, b.Stamina - breath);
            b.StaminaDelay = 0.8;
            if (b.Stamina > 0 || rooted) return damage * (Weapons.Get(b.Weapon).BlockThrough * p.Calling.Guard);
            b.Begin(ActionId.Stagger);
            return damage * 0.7;
        }

        /// <summary>What some blows of demons take besides health: breath, and for a while the light of a lantern.</summary>
        private void TakeBreath(ServerPlayer p, Move move, bool guarded)
        {
            if (move.Winds > 0 && !guarded) { p.Body.Stamina = Math.Max(0, p.Body.Stamina - move.Winds); p.Body.StaminaDelay = Math.Max(p.Body.StaminaDelay, Stamina.RegenDelay); }
            if (move.Dims > 0 && p.LanternLit) { p.DimUntil = Now + move.Dims; p.DarkAt = Now; }
        }

        /// <summary>Throws somebody out of the line of a blow, to the side on which they stand, and never into a wall, the river or over an edge.</summary>
        private void ThrowAside(ServerPlayer p, IFoe foe, double metres)
        {
            Body b = p.Body;
            double yaw = GameMath.Heading(b.X - foe.X, b.Z - foe.Z), side = Moves.TryGet(p.FoeBlow, out _) && foe is Fiend f && GameMath.WrapAngle(yaw - f.Yaw) < 0 ? -1 : 1;
            for (int i = 0; i < 2; i++, side = -side)
            {
                double a = yaw + side * Math.PI / 2, dx = StableMath.Sin(a), dz = StableMath.Cos(a);
                double speed = metres / PlayerStep.DragTime * 1.12;
                if (!IsRoom(b, dx, dz, metres, speed)) continue;
                b.Begin(ActionId.Drag);
                b.DodgeX = dx * speed; b.DodgeZ = dz * speed;
                return;
            }
        }

        /// <summary>What a throw goes beyond the metres that it is meant to: on open road 4 become 4.84, because they slide on when it lets go of them.</summary>
        private const double ThrowSlides = 1.3;

        /// <summary>
        /// Whether somebody can be thrown one way. The straight line is looked at first, as far as the slide goes. Then the
        /// whole throw is taken on a copy of them, step by step as it will really be, because a slope turns it.
        /// </summary>
        private bool IsRoom(Body b, double dx, double dz, double metres, double speed)
        {
            const double every = 0.25, steepest = 0.35;
            double y = b.Y;
            int looks = (int)Math.Ceiling(metres * ThrowSlides / every);
            for (int i = 1; i <= looks; i++)
            {
                double x = b.X + dx * i * every, z = b.Z + dz * i * every, h = Physics.GroundHeight(x, z);
                if (Physics.IsBlocked(x, z, 0.3) || h < y - (i == 1 ? 0.6 : steepest)) return false;
                y = h;
            }
            Body ghost = b.Copy();
            ghost.Begin(ActionId.Drag);
            ghost.DodgeX = dx * speed; ghost.DodgeZ = dz * speed;
            var still = new InputCommand(0, 0, 0, b.Yaw);
            while (ghost.Action == ActionId.Drag || (ghost.Action == ActionId.Stagger && ghost.Speed > 0.1))
            {
                PlayerStep.Run(ghost, still, Physics);
                if (Physics.IsBlocked(ghost.X, ghost.Z, 0)) return false;
            }
            // And not to the very edge of the water either.
            for (int i = 0; i < 8; i++) if (Physics.IsBlocked(ghost.X + StableMath.Sin(i * GameMath.Tau / 8) * 0.35, ghost.Z + StableMath.Cos(i * GameMath.Tau / 8) * 0.35, 0)) return false;
            return true;
        }

        /// <summary>Pulls somebody to within reach of its hands.</summary>
        private static void Drag(Body b, IFoe foe)
        {
            double dx = foe.X - b.X, dz = foe.Z - b.Z, d = StableMath.Hypot(dx, dz);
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
            foreach (IFoe c in Foes(b.X, b.Z, attack.Reach))
            {
                if (p.Struck.Contains(c.Id)) continue;
                if (!IsBefore(c, b.X, b.Z, b.Yaw, attack.Arc) && !IsBefore(c, p.StrokeX, p.StrokeZ, b.Yaw, attack.Arc)) continue;
                p.Struck.Add(c.Id);
                if (b.Action == ActionId.Riposte && p.Struck.Count == 1) _charms.HasAnswered(p);
                Land(c, new Blow
                {
                    By = p, Harm = attack.Damage, Weapon = b.Weapon, Silvered = silvered, Stagger = attack.Stagger,
                    Flags = (p.Struck.Count == 1 ? BlowFlags.First : BlowFlags.None) | (b.Action == ActionId.Heavy ? BlowFlags.Heavy : BlowFlags.None),
                });
            }
            if (p.Struck.Count == 0) MakeNoise(b.X, b.Z, 16, p.Id);
        }

        private static bool IsBefore(IFoe c, double x, double z, double yaw, double arc) => Math.Abs(GameMath.WrapAngle(GameMath.Heading(c.X - x, c.Z - z) - yaw)) <= arc + 0.25;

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

        /// <summary>A beast dies once in a world. Everybody who had a part in it is given what was made for them.</summary>
        private void Slay(Beast c)
        {
            Muster muster = c.Muster;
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
        private void HasHelped(ServerPlayer p) { if (Director.Awake is Beast b && b.HasMet && p.DistanceTo(b.X, b.Z) < 60) b.Muster.TookHand(p.Id); }

        private void ReportHit(int target, int by, double damage, double x, double y, double z, HitResult result) =>
            Tell(new HitEvent(target, by, (int)GameMath.RoundHalfUp(damage), GameMath.RoundTo(x), GameMath.RoundTo(y), GameMath.RoundTo(z), result), x, z);
    }
}

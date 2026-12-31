#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// One fixed step of a player. It runs both on the server and in the client's prediction, so it may read only
    /// the body, the command, static physics, and the crowd that it is given. Anything else would make the two disagree.
    /// </summary>
    public static class PlayerStep
    {
        /// <summary>Seconds for which a net pulls.</summary>
        internal const double DragTime = 0.5;
        private const double Dt = Simulation.Step, StaggerTime = 0.45;
        /// <summary>With less breath than this nothing begins that costs any.</summary>
        internal const double NearlySpent = 8;

        /// <param name="crowd">The foes around, fixed for this step. None is the same as an empty one.</param>
        /// <param name="quarry">Those whom a hook could reach, who may be further away. None is the same as the crowd. See <see cref="Grapple"/>.</param>
        public static void Run(Body b, in InputCommand command, IPhysics physics, Crowd? crowd = null, Crowd? quarry = null)
        {
            Buttons pressed = command.Buttons & ~b.Held;
            b.Held = command.Buttons;
            b.ActionTime += Dt;
            double mx = command.MoveX, mz = command.MoveZ, length = StableMath.Hypot(mx, mz);
            if (length > 1) { mx /= length; mz /= length; }
            bool moving = length > 0.05;

            Breathe(b);
            if (b.Riposte > 0) b.Riposte = Math.Max(0, b.Riposte - Dt);
            Weapon weapon = Weapons.Get(b.Weapon);
            Attack? attack = weapon.AttackFor(b.Action);
            FinishAction(b, attack, weapon, command, pressed, mx, mz, length, moving);
            if (b.Action == ActionId.Move || b.Action == ActionId.Block) BeginAction(b, weapon, command, pressed, mx, mz, length, moving);

            double speed = TurnAndPace(b, command, mx, mz, moving);
            Crowd.Pressure pressure = default;
            double drive = 1;
            if (crowd != null && crowd.Count > 0 && b.Action != ActionId.Down && b.Action != ActionId.Dead)
            {
                double way = StableMath.Hypot(mx, mz);
                // A stroke carries nobody through those whom it meets either.
                bool drives = attack != null && b.Action != ActionId.Move && b.Action != ActionId.Dodge;
                pressure = drives ? crowd.On(b, StableMath.Sin(b.Yaw), StableMath.Cos(b.Yaw), double.PositiveInfinity) : moving ? crowd.On(b, mx / way, mz / way, speed * way) : crowd.On(b, 0, 0, 0);
                if (drives) drive = Crowd.PaceIn(pressure.InTheWay); else if (pressure.InTheWay > 0) speed = Shoulder(b, speed, pressure.InTheWay);
            }
            Accelerate(b, attack, mx * speed, mz * speed, drive);
            if (crowd != null && crowd.Count > 0) crowd.Halt(b);
            Fall(b, pressed);

            double x0 = b.X, y0 = b.Y, z0 = b.Z, pushX = 0, pushZ = 0;
            if ((pressure.MoveX != 0 || pressure.MoveZ != 0) && IsSafeAhead(b, x0, z0, pressure.MoveX, pressure.MoveZ, physics)) { pushX = pressure.MoveX; pushZ = pressure.MoveZ; }
            bool grounded = pushX != 0 || pushZ != 0 ? MovePushed(b, physics, pushX, pushZ) : Go(b, physics, 0, 0);
            Hem(b, moving && b.Action != ActionId.Dodge && pressure.Touches, x0, z0);
            if (b.VelocityY > 0)
            {
                b.Grounded = false;
                if (b.Y - y0 < b.VelocityY * Dt * 0.3) b.VelocityY = 0;
            }
            else b.Grounded = grounded;
            if (Grapple.NeedsFoes(b)) Grapple.Step(b, physics, quarry ?? crowd, GameMath.Distance(b.X, b.Z, x0, z0));
        }

        /// <summary>Walks into those who stand in the way. At a run it costs breath, for as long as it takes.</summary>
        private static double Shoulder(Body b, double speed, double inTheWay)
        {
            if (b.Action == ActionId.Move && speed >= Moving.Sprint) { b.Stamina = Math.Max(0, b.Stamina - Bodies.ShoulderBreath * inTheWay * Dt); b.StaminaDelay = Math.Max(b.StaminaDelay, 0.25); }
            return speed * Crowd.PaceIn(inTheWay);
        }

        private static bool Go(Body b, IPhysics physics, double pushX, double pushZ) =>
            physics.MoveCapsule(ref b.X, ref b.Y, ref b.Z, b.VelocityX * Dt + pushX, b.VelocityY * Dt, b.VelocityZ * Dt + pushZ);

        /// <summary>
        /// A step with a push in it. A slope and a wall turn a push, so what counts is where the body really comes to: when it
        /// went a way on which nobody may be pushed, it takes the same step without the push. There it is the pack that gives way.
        /// </summary>
        private static bool MovePushed(Body b, IPhysics physics, double pushX, double pushZ)
        {
            double x = b.X, y = b.Y, z = b.Z;
            bool grounded = Go(b, physics, 0, 0);
            double ownX = b.X, ownY = b.Y, ownZ = b.Z;
            b.X = x; b.Y = y; b.Z = z;
            bool pushed = Go(b, physics, pushX, pushZ);
            double dx = b.X - ownX, dz = b.Z - ownZ;
            if (dx * dx + dz * dz < 1e-12 || (!(physics.IsBlocked(b.X, b.Z, 0) && !physics.IsBlocked(ownX, ownZ, 0)) && IsSafeAhead(b, ownX, ownZ, dx, dz, physics) && !SlipsDown(b, ownX, ownZ, physics))) return pushed;
            b.X = ownX; b.Y = ownY; b.Z = ownZ;
            return grounded;
        }

        /// <summary>How far ahead of a push the ground is looked at. Further than the step itself, so that they stop before the water and not in it.</summary>
        private const double LookAhead = 0.45;

        /// <summary>Whether somebody may be pushed one way: not into the river, off an edge or into anything solid, and whoever stands in the water already no deeper into it.</summary>
        private static bool IsSafeAhead(Body b, double fromX, double fromZ, double dx, double dz, IPhysics physics)
        {
            double length = StableMath.Hypot(dx, dz), x = fromX + dx / length * LookAhead, z = fromZ + dz / length * LookAhead;
            double here = physics.GroundHeight(fromX, fromZ), there = physics.GroundHeight(x, z);
            if (physics.IsBlocked(x, z, 0) && (there < here || !physics.IsBlocked(fromX, fromZ, 0))) return false;
            return there > (b.Grounded ? b.Y : here) - 0.7;
        }

        /// <summary>A push along a bank slides downhill a little in every step. This close to the water it may not.</summary>
        private static bool SlipsDown(Body b, double fromX, double fromZ, IPhysics physics)
        {
            const double e = 0.2;
            double here = physics.GroundHeight(b.X, b.Z);
            if (here >= physics.GroundHeight(fromX, fromZ)) return false;
            double x = physics.GroundHeight(b.X - e, b.Z) - physics.GroundHeight(b.X + e, b.Z), z = physics.GroundHeight(b.X, b.Z - e) - physics.GroundHeight(b.X, b.Z + e), slope = StableMath.Hypot(x, z);
            return slope > 1e-6 && physics.IsBlocked(b.X + x / slope * LookAhead, b.Z + z / slope * LookAhead, 0);
        }

        /// <summary>Notes for how long somebody has got nowhere although they wanted to. See <see cref="Bodies.HemmedTime"/>.</summary>
        private static void Hem(Body b, bool isHeld, double x, double z)
        {
            if (b.Action == ActionId.Dodge) return;
            if (isHeld) b.Hemmed = GameMath.Clamp(b.Hemmed + Dt - StableMath.Hypot(b.X - x, b.Z - z) * (Bodies.HemmedTime / Bodies.HemmedMove), 0, Bodies.HemmedTime);
            else if (b.Hemmed > 0) b.Hemmed = Math.Max(0, b.Hemmed - Dt);
        }

        /// <summary>
        /// Which of dodge, light and heavy the next step would act on, if they were pressed. A client keeps a press for a
        /// moment until its button is among these, so that nobody has to hit the first frame that allows it.
        /// </summary>
        public static Buttons Accepts(Body b)
        {
            const Buttons strokes = Buttons.Light | Buttons.Heavy;
            Buttons leap = b.Grounded ? Buttons.Dodge : Buttons.None, all = b.Grounded ? leap | strokes : Buttons.None;
            if (b.Action == ActionId.Move || b.Action == ActionId.Block) return all;
            if (b.Action == ActionId.Haul) return leap;
            // The step moves the clock on before it looks.
            double time = b.ActionTime + Dt;
            Weapon weapon = Weapons.Get(b.Weapon);
            if (weapon.AttackFor(b.Action) is Attack attack)
            {
                if (time >= attack.Length) return all;
                double past = (time - attack.Windup - attack.Active) / attack.Recover;
                return (past > Exchange.DodgeCuts ? leap : Buttons.None) | (past > Exchange.StrokeCuts && !weapon.Ranged && b.Action != ActionId.Heavy ? strokes : Buttons.None);
            }
            return (b.Action == ActionId.Dodge && time >= Moving.DodgeTime) || (b.Action == ActionId.Stagger && time >= StaggerTime) || (b.Action == ActionId.Cast && time >= Healing.CastTime) || (b.Action == ActionId.Hook && time >= Hooking.Time)
                || ((b.Action == ActionId.TurnShadow || b.Action == ActionId.TurnLight) && time >= Healing.TurnTime) ? all : Buttons.None;
        }

        /// <summary>Whether somebody can turn to anything else: they are in the middle of no stroke, dodge or spell.</summary>
        public static bool CanAct(Body b) => b.Action == ActionId.Move || b.Action == ActionId.Block;

        /// <summary>
        /// Begins an act that a message asks for and no button does: a spell, a change of aura, or the hook. Server and client
        /// both call it between the same two commands. False when the body is busy.
        /// </summary>
        public static bool Begin(Body b, ActionId act, double yaw)
        {
            if (!CanAct(b) || (act == ActionId.Hook && !Spend(b, Hooking.Breath))) return false;
            b.Begin(act); b.Yaw = yaw;
            return true;
        }

        private static void Breathe(Body b)
        {
            b.StaminaDelay = Math.Max(0, b.StaminaDelay - Dt);
            if (b.StaminaDelay == 0) b.Stamina = Math.Min(Callings.Get(b.Calling).Breath, b.Stamina + Stamina.Regen * (b.Action == ActionId.Block ? 0.4 : 1) * (b.Hungry ? Hunger.WeakRegen : 1) * ((b.Boons & Boons.Warm) != 0 ? 2 : 1) * Dt);
        }

        /// <summary>An action may begin with less stamina than it costs, but not when nearly spent.</summary>
        private static bool Spend(Body b, double cost)
        {
            if (b.Stamina < Math.Min(cost, NearlySpent)) return false;
            b.Stamina = Math.Max(0, b.Stamina - cost);
            b.StaminaDelay = Stamina.RegenDelay;
            return true;
        }

        /// <summary>Whoever is hemmed in has a way out that costs nothing. See <see cref="Bodies.HemmedTime"/>.</summary>
        private static bool SpendOnDodge(Body b) => b.Hemmed >= Bodies.HemmedTime || Spend(b, Stamina.Dodge);

        private static bool SpendOnStroke(Body b, Attack attack) => Spend(b, attack.Stamina * Callings.Get(b.Calling).Effort);

        private static void FinishAction(Body b, Attack? attack, Weapon weapon, in InputCommand command, Buttons pressed, double mx, double mz, double length, bool moving)
        {
            if (attack != null)
            {
                if (CutShort(b, attack, weapon, command, pressed, mx, mz, length, moving)) return;
                if (b.ActionTime >= attack.Length) b.Begin(ActionId.Move);
            }
            else if (b.Action == ActionId.Dodge && b.ActionTime >= Moving.DodgeTime) { b.Begin(ActionId.Move); b.Hemmed = 0; }
            else if (b.Action == ActionId.Stagger && b.ActionTime >= StaggerTime) b.Begin(ActionId.Move);
            else if (b.Action == ActionId.Drag && b.ActionTime >= DragTime) b.Begin(ActionId.Stagger);
            else if (b.Action == ActionId.Cast && b.ActionTime >= Healing.CastTime) b.Begin(ActionId.Move);
            else if (b.Action == ActionId.Hook && b.ActionTime >= Hooking.Time) b.Begin(ActionId.Move);
            else if (b.Action == ActionId.Haul)
            {
                if (b.HookHolds == 0) b.Begin(ActionId.Move);
                else if ((pressed & Buttons.Dodge) != 0 && b.Grounded && SpendOnDodge(b)) Leap(b, mx, mz, length, moving);
            }
            else if (b.Action == ActionId.TurnShadow && b.ActionTime >= Healing.TurnTime) { b.Aura = AuraKind.Shadow; b.Begin(ActionId.Move); }
            else if (b.Action == ActionId.TurnLight && b.ActionTime >= Healing.TurnTime) { b.Aura = AuraKind.Mending; b.Begin(ActionId.Move); }
        }

        /// <summary>
        /// Once a stroke has landed, its recovery can be cut short: by a dodge at once, or by the next stroke a little
        /// later. A wind-up can never be taken back, and a crossbow has to be spanned first.
        /// </summary>
        private static bool CutShort(Body b, Attack attack, Weapon weapon, in InputCommand command, Buttons pressed, double mx, double mz, double length, bool moving)
        {
            double past = (b.ActionTime - attack.Windup - attack.Active) / attack.Recover;
            if (past > Exchange.DodgeCuts && (pressed & Buttons.Dodge) != 0 && b.Grounded && SpendOnDodge(b)) { Leap(b, mx, mz, length, moving); return true; }
            if (past <= Exchange.StrokeCuts || weapon.Ranged || b.Action == ActionId.Heavy) return false;
            bool isFirst = b.Action == ActionId.Light1 || b.Action == ActionId.Riposte;
            if ((pressed & Buttons.Heavy) != 0 && SpendOnStroke(b, weapon.Heavy)) b.Begin(ActionId.Heavy);
            else if ((pressed & Buttons.Light) != 0 && Answers(b, weapon)) { }
            else if ((pressed & Buttons.Light) != 0 && SpendOnStroke(b, isFirst ? weapon.FollowUp : weapon.Light)) b.Begin(isFirst ? ActionId.Light2 : ActionId.Light1);
            else return false;
            b.Yaw = command.Yaw;
            return true;
        }

        /// <summary>A thrust in the moment after a parry comes at once. Once for each parry.</summary>
        private static bool Answers(Body b, Weapon weapon)
        {
            if (b.Riposte <= 0 || !(weapon.Riposte is Attack thrust) || !SpendOnStroke(b, thrust)) return false;
            b.Riposte = 0; b.Begin(ActionId.Riposte);
            return true;
        }

        /// <summary>Aside in the direction of travel, or straight back when standing still.</summary>
        private static void Leap(Body b, double mx, double mz, double length, bool moving)
        {
            if (moving)
            {
                // Divided twice, so that recordings of the browser version agree to the last bit.
                b.DodgeX = mx / Math.Max(length, 1e-4); b.DodgeZ = mz / Math.Max(length, 1e-4);
                double n = StableMath.Hypot(b.DodgeX, b.DodgeZ);
                b.DodgeX /= n; b.DodgeZ /= n;
            }
            else { b.DodgeX = -StableMath.Sin(b.Yaw); b.DodgeZ = -StableMath.Cos(b.Yaw); }
            b.Begin(ActionId.Dodge);
        }

        private static void BeginAction(Body b, Weapon weapon, in InputCommand command, Buttons pressed, double mx, double mz, double length, bool moving)
        {
            if ((pressed & Buttons.Dodge) != 0 && b.Grounded && SpendOnDodge(b)) Leap(b, mx, mz, length, moving);
            else if ((pressed & Buttons.Heavy) != 0 && b.Grounded && SpendOnStroke(b, weapon.Heavy)) { b.Begin(ActionId.Heavy); b.Yaw = command.Yaw; }
            else if ((pressed & Buttons.Light) != 0 && b.Grounded && Answers(b, weapon)) b.Yaw = command.Yaw;
            else if ((pressed & Buttons.Light) != 0 && b.Grounded && SpendOnStroke(b, weapon.Light)) { b.Begin(ActionId.Light1); b.Yaw = command.Yaw; }
            else if ((command.Buttons & Buttons.Block) != 0) { if (b.Action != ActionId.Block) b.Begin(ActionId.Block); }
            else if (b.Action == ActionId.Block) b.Begin(ActionId.Move);
        }

        /// <summary>Turns the body and returns the speed that it wants.</summary>
        private static double TurnAndPace(Body b, in InputCommand command, double mx, double mz, bool moving)
        {
            if (b.Action == ActionId.Block)
            {
                b.Yaw = GameMath.DampAngle(b.Yaw, command.Yaw, 16, Dt);
                return Moving.Block;
            }
            if (b.Action != ActionId.Move) return 0;
            bool crouching = (command.Buttons & Buttons.Crouch) != 0;
            bool sprinting = (command.Buttons & Buttons.Sprint) != 0 && moving && b.Stamina > 1 && !crouching;
            if (sprinting && (b.Boons & Boons.Fleet) == 0) { b.Stamina = Math.Max(0, b.Stamina - Stamina.Sprint * Dt); b.StaminaDelay = Math.Max(b.StaminaDelay, 0.25); }
            if (moving) b.Yaw = GameMath.DampAngle(b.Yaw, GameMath.Heading(mx, mz), 11, Dt);
            return crouching ? Moving.Crouch : sprinting ? Moving.Sprint : (command.Buttons & Buttons.Walk) != 0 ? Moving.Walk : Moving.Travel;
        }

        /// <param name="attack">The attack that was under way when the step began. A new one starts to drive forward on the next step.</param>
        /// <param name="share">What a crowd leaves of the way that a stroke carries them.</param>
        private static void Accelerate(Body b, Attack? attack, double wantedX, double wantedZ, double share = 1)
        {
            double rate = b.Grounded ? Moving.Acceleration : 3;
            if (b.Action == ActionId.Dodge)
            {
                double fade = 1 - GameMath.Clamp(b.ActionTime / Moving.DodgeTime) * 0.7;
                wantedX = b.DodgeX * Moving.Dodge * fade; wantedZ = b.DodgeZ * Moving.Dodge * fade;
                rate = 60;
            }
            else if (attack != null && b.Action != ActionId.Move)
            {
                double drive = b.ActionTime > attack.Windup * 0.55 && b.ActionTime < attack.Windup + attack.Active ? attack.Lunge * 2.1 * share : 0;
                wantedX = StableMath.Sin(b.Yaw) * drive; wantedZ = StableMath.Cos(b.Yaw) * drive;
            }
            else if (b.Action == ActionId.Down || b.Action == ActionId.Dead) wantedX = wantedZ = 0;
            else if (b.Action == ActionId.Drag) { wantedX = b.DodgeX; wantedZ = b.DodgeZ; rate = 30; }
            else if (b.Action == ActionId.Haul)
            {
                double dx = b.DodgeX - b.X, dz = b.DodgeZ - b.Z, d = Math.Max(1e-6, StableMath.Hypot(dx, dz)), speed = Math.Min(Hooking.HaulSpeed, d / Dt * 0.5);
                wantedX = dx / d * speed; wantedZ = dz / d * speed; rate = 30;
            }
            double k = 1 - StableMath.Exp(-rate * Dt);
            b.VelocityX += (wantedX - b.VelocityX) * k;
            b.VelocityZ += (wantedZ - b.VelocityZ) * k;
        }

        private static void Fall(Body b, Buttons pressed)
        {
            if (!b.Grounded) { b.VelocityY = Math.Max(-30, b.VelocityY - Moving.Gravity * Dt); return; }
            b.VelocityY = -1.5;
            if ((pressed & Buttons.Jump) != 0 && b.Action == ActionId.Move && Spend(b, Stamina.Jump)) { b.VelocityY = Moving.Jump; b.Grounded = false; }
        }
    }
}

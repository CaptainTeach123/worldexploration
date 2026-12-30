#nullable enable
using System;

namespace LongNight.Rules
{
    // What happens to each player on every tick.
    public sealed partial class GameServer
    {
        private void StepPlayers()
        {
            for (int i = 0; i < _players.Count;)
            {
                ServerPlayer p = _players[i];
                StepPlayer(p);
                if (!p.IsUp && TimeLeft(p) <= 0) Die(p);
                else if (!p.IsHere && p.IsUp && Now - p.LeftAt > HoldPlaceFor) Remove(p);
                else i++;
            }
        }

        private void StepPlayer(ServerPlayer p)
        {
            Body b = p.Body;
            p.InputBudget = Math.Min(Simulation.InputBudgetMax, p.InputBudget + 1);
            if (p.IsUp) RunCommands(p); else LieDown(p);
            BurnLantern(p);

            double speed = b.Speed;
            p.NextNoise -= Dt;
            if (speed > 0.5 && p.NextNoise < 0) { p.NextNoise = NoiseLasts; MakeNoise(b.X, b.Z, speed > RunningSpeed ? 24 : speed > 2.5 ? 13 : 4, p.Id); }
            if (p.IsUp)
            {
                Rest(p, b);
                StepMending(p);
                StepCures(p);
                p.Owed.Step(p.Health, Now, Dt, p.FullHealth);
                StepBelly(p, speed);
            }
            _charms.Step(p);
            if (p.Reviving != 0) Raise(p, b, speed);
            if (TickCount % 15 == 0) LookAround(p, b);
        }

        /// <summary>Uses waiting commands. They are metered against real time, so sending faster does not move anyone faster.</summary>
        private void RunCommands(ServerPlayer p)
        {
            Body b = p.Body;
            AnswerAsked(p);
            Crowd? crowd = p.Commands.Count > 0 ? CrowdAround(p) : null, quarry = p.Commands.Count > 0 ? QuarryOf(p) : null;
            for (int n = 0; p.Commands.Count > 0 && n < Simulation.MaxInputsPerTick && p.InputBudget >= 1; n++)
            {
                InputCommand c = p.Commands.Dequeue();
                p.Acknowledged = c.Sequence; p.Held = c.Buttons; p.InputBudget--;
                ActionId action = b.Action;
                double time = b.ActionTime;
                AuraKind aura = b.Aura;
                int held = b.HookHolds;
                PlayerStep.Run(b, c, Physics, crowd, quarry);
                // Nobody looks over their shoulder while they run.
                p.Aim = (c.Buttons & Buttons.Sprint) != 0 && b.Speed > Moving.Travel ? b.Yaw : c.Yaw;
                if (b.Action != action || b.ActionTime < time)
                {
                    p.Struck.Clear(); p.HasFired = false; p.StrokeX = b.X; p.StrokeZ = b.Z;
                    if (Weapons.Get(b.Weapon).AttackFor(b.Action) != null) PlaySound("swing", b.X, b.Y + 1.2, b.Z, 0.6);
                }
                Attack(p);
                FollowActs(p, action, time, aura);
                FollowHook(p, action, time, held);
                AnswerAsked(p);
            }
        }

        private void LieDown(ServerPlayer p)
        {
            if (p.Commands.Count > 0) { p.Acknowledged = p.LastQueued; p.Commands.Clear(); }
            ForgetAsked(p);
            p.Body.ActionTime += Dt;
        }

        private void BurnLantern(ServerPlayer p)
        {
            if (!p.LanternLit) return;
            p.Oil = Math.Max(0, p.Oil - _pace.LanternBurn * _dayDt);
            if (p.Oil > 0) return;
            p.LanternLit = false; p.DarkAt = Now;
            Toast(p, "The lantern burns dry.");
        }

        /// <summary>Slow healing by a fire or inside walls, for anyone who is not hungry and has not been hurt lately.</summary>
        private void Rest(ServerPlayer p, Body b)
        {
            if (Now - p.LastHurt <= 8 || p.Health >= p.FullHealth || b.Hungry || p.Casts(AuraKind.Shadow)) return;
            if (FireNear(b.X, b.Z, 5) != null || Map.IsSanctuary(b.X, b.Z)) p.Health = Math.Min(p.FullHealth, p.Health + _dayDt * 1.6);
        }

        /// <summary>Helps a fallen companion up. Takes a while, and both must stay where they are.</summary>
        private void Raise(ServerPlayer p, Body b, double speed)
        {
            ServerPlayer? q = FindPlayer(p.Reviving);
            if (q == null || q.IsUp || GameMath.Distance(b.X, b.Z, q.Body.X, q.Body.Z) > 2.8 || speed > 1) { p.Reviving = 0; return; }
            p.ReviveTime += Dt;
            if (p.ReviveTime < _charms.RaiseTime(p, q)) return;
            p.Reviving = 0;
            StandUp(q, _charms.RaiseHealth(p), p);
        }

        /// <summary>Somebody who had fallen is on their feet again.</summary>
        internal void StandUp(ServerPlayer q, double health, ServerPlayer by)
        {
            q.Health = Math.Min(q.FullHealth, health); q.Body.Begin(ActionId.Move);
            HasHelped(by);
            ToastAll($"{by.Name} pulls {q.Name} back to their feet.");
            Save(q);
        }

        private void LookAround(ServerPlayer p, Body b)
        {
            SettleGatherSpots(b.X, b.Z);
            ComeHome(p, b);
            Region region = Map.RegionAt(b.X, b.Z);
            if (region != p.Region)
            {
                if (p.Region == Region.Gravehaven) Advance(TriggerKind.Leave, "gravehaven");
                if (region == Region.Abbey) Advance(TriggerKind.Reach, "abbey");
                p.Region = region;
            }
            // Nobody should fall through the world. If someone does, put them back on it.
            if (b.Y < Map.Terrain.RiverHeight - 6 && Map.Height(b.X, b.Z) > b.Y + 3) b.Y = Physics.GroundHeight(b.X, b.Z) + 0.2;
        }
    }
}

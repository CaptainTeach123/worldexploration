using System;

namespace LongNight.Rules.Tests
{
    /// <summary>Folds numbers and words into 32 bits. The same as Hash in tools/unity/record/write.ts.</summary>
    internal sealed class StateHash
    {
        /// <summary>Kinds of item in the browser version. What came later is at the end of the list, and no recording knows of it.</summary>
        public const int KnownItems = 22;

        public uint Value { get; private set; } = 0x811c9dc5;

        public StateHash Whole(int v) { unchecked { Value = (Value ^ (uint)v) * 16777619; } return this; }

        /// <summary>Every bit of a number. Adding zero makes -0 and 0 the same.</summary>
        public StateHash Exact(params double[] values)
        {
            foreach (double v in values)
            {
                long bits = BitConverter.DoubleToInt64Bits(v + 0.0);
                Whole((int)(bits >> 32)).Whole((int)bits);
            }
            return this;
        }

        public StateHash Text(string s)
        {
            foreach (char c in s) Whole(c);
            return Whole(-1);
        }

        /// <summary>Everything that a simulation keeps, in the order of hash() in tools/unity/record/runs.ts.</summary>
        public static uint Of(GameServer s)
        {
            var h = new StateHash();
            h.Exact(s.Now, s.Clock.Time, s.WeatherSystem.Wetness);
            foreach (ServerPlayer p in s.Players)
            {
                Body b = p.Body;
                h.Exact(b.X, b.Y, b.Z, b.VelocityX, b.VelocityY, b.VelocityZ, b.Stamina, b.StaminaDelay, b.ActionTime, b.Yaw, p.Health, p.Oil, p.Food, p.Sated).Text(b.Action.Name())
                    .Whole((int)b.Held).Whole(b.Grounded ? 1 : 0).Whole(b.Hungry ? 1 : 0).Text(b.Weapon.Name())
                    .Exact(b.DodgeX, b.DodgeZ, p.NextUse, p.SilverUntil, p.LastHurt, p.NextNoise, p.Cooking == null ? 0 : p.CookingTime)
                    .Whole((int)p.Acknowledged).Whole(p.InputBudget).Whole(p.Commands.Count).Whole(p.Reviving);
                for (int i = 0; i < KnownItems; i++) h.Exact(p.Pack[(ItemId)i]);
            }
            foreach (Townsperson n in s.Townspeople)
                h.Exact(n.X, n.Y, n.Z, n.Yaw, n.Speed, n.Wait, n.Purse, n.Goal?.X ?? 0, n.Goal?.Z ?? 0, n.TurnSpeed, n.FacingWhenIdle, n.Stuck, n.TalkUntil).Whole(n.TalkTo).Whole(n.Indoors ? 1 : 0);
            for (int i = 0; i < s.Things.Count; i++) { Thing t = s.Things[i]; h.Exact(t.X, t.Y, t.Z, t.Fuel, t.Amount); }
            return h.Value;
        }
    }
}

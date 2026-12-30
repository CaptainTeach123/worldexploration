using System;

namespace LongNight.Rules.Tests
{
    /// <summary>Folds numbers and words into 32 bits. The same as Hash in tools/unity/record/write.ts.</summary>
    internal sealed class StateHash
    {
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
            h.Exact(s.Now, s.Clock.Time, s.WeatherSystem.Wetness, s.Menace);
            foreach (ServerPlayer p in s.Players)
            {
                Body b = p.Body;
                h.Exact(b.X, b.Y, b.Z, b.VelocityX, b.VelocityY, b.VelocityZ, b.Stamina, b.StaminaDelay, b.ActionTime, b.Yaw, p.Health, p.Oil, p.Food, p.Sated).Text(b.Action.Name());
            }
            foreach (Beast b in s.Beasts)
                h.Exact(b.X, b.Y, b.Z, b.Yaw, b.Health, b.Speed, b.Drive, b.Timer, b.States.Time).Whole(b.Target).Text(b.States.Current.Name).Text(b.Animation);
            foreach (Townsperson n in s.Townspeople) h.Exact(n.X, n.Y, n.Z, n.Yaw, n.Speed, n.Wait, n.Purse);
            for (int i = 0; i < s.Things.Count; i++) { Thing t = s.Things[i]; h.Exact(t.X, t.Y, t.Z, t.Fuel, t.Amount); }
            return h.Value;
        }
    }
}

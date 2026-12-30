#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>The room that a place makes, in the units of Unity's reverb: hundredths of a decibel and seconds.</summary>
    public struct Echo
    {
        public double Room, RoomHighs, Decay, DecayHighs, Early, EarlyDelay, Late, LateDelay, Diffusion, Density;

        private Echo(double room, double highs, double decay, double decayHighs, double early, double earlyDelay, double late, double lateDelay, double diffusion, double density)
        {
            Room = room; RoomHighs = highs; Decay = decay; DecayHighs = decayHighs; Early = early; EarlyDelay = earlyDelay; Late = late; LateDelay = lateDelay; Diffusion = diffusion; Density = density;
        }

        public static Echo Of(string place, bool indoors)
        {
            if (place == "church" || (indoors && place != "bridge")) return new Echo(-900, -1500, 5.2, 0.55, -900, 0.03, 150, 0.06, 100, 100);
            switch (place)
            {
                case "city": return new Echo(-1500, -1300, 1.35, 0.6, -500, 0.012, -900, 0.02, 60, 70);
                case "square": return new Echo(-1800, -1700, 2.3, 0.5, -1500, 0.06, -900, 0.09, 40, 60);
                case "forest": return new Echo(-2300, -3000, 1.6, 0.3, -2400, 0.09, -1000, 0.1, 100, 30);
                case "bridge": return new Echo(-1700, -1400, 1.9, 0.7, -700, 0.03, -900, 0.05, 50, 80);
                case "abbey": return new Echo(-1700, -2000, 2.8, 0.45, -1700, 0.08, -700, 0.1, 60, 60);
                case "moor": return new Echo(-3000, -3600, 1.1, 0.25, -3500, 0.1, -1900, 0.1, 40, 20);
                default: return new Echo(-2700, -3200, 1.2, 0.3, -3000, 0.09, -1600, 0.09, 60, 30);
            }
        }

        /// <summary>Moves towards another place without a jump.</summary>
        public Echo Towards(in Echo to, double k)
        {
            double L(double a, double b) => a + (b - a) * Math.Min(1, k);
            return new Echo(L(Room, to.Room), L(RoomHighs, to.RoomHighs), L(Decay, to.Decay), L(DecayHighs, to.DecayHighs), L(Early, to.Early), L(EarlyDelay, to.EarlyDelay),
                L(Late, to.Late), L(LateDelay, to.LateDelay), L(Diffusion, to.Diffusion), L(Density, to.Density));
        }
    }
}

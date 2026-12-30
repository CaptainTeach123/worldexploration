#nullable enable
using System;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>What the map says in words.</summary>
    public static class ChartWords
    {
        /// <summary>A distance as somebody would say it who counts steps. Coarse, so that it seldom changes.</summary>
        public static int Paces(double metres) => metres < 100 ? Round(metres, 5) : metres < 1000 ? Round(metres, 10) : Round(metres, 50);
        private static int Round(double v, int to) => Math.Max(to, (int)Math.Round(v / to) * to);

        public static string Distance(int paces) => paces <= 5 ? "a few steps" : $"{paces} paces";

        /// <summary>Whole minutes until the gate moves again, by which the words are made anew. Negative while it is shut, and 0 when there is nothing to say.</summary>
        public static int GateMinutes(in WorldState world, DayCycle cycle)
        {
            double dusk = cycle.Daylight / cycle.Length, night = (cycle.Daylight + cycle.Twilight) / cycle.Length;
            if (!world.GateOpen) return -Minutes((1 - world.Time) * cycle.Length);
            return world.Time >= dusk && world.Time < night ? Minutes((night - world.Time) * cycle.Length) : 0;
        }

        private static int Minutes(double seconds) => 1 + (int)Math.Max(0, Math.Round(seconds / 60));

        /// <param name="minutes">From <see cref="GateMinutes"/>.</param>
        public static string Gate(int minutes)
        {
            if (minutes == 0) return "";
            return minutes < 0 ? $"The gate is shut until first light, in {Span(-minutes)}." : $"The gate shuts at nightfall, in {Span(minutes)}.";
        }

        private static string Span(int minutes) => minutes <= 1 ? "moments" : minutes == 2 ? "a minute" : $"{minutes - 1} minutes";

        public const string Abed = "She is abed until first light.";

        /// <summary>Said once when the player asks for the way out.</summary>
        public static string WayOut(bool isSet, bool isInside, string goal)
        {
            if (isSet) return isInside ? "The way out: follow the marks to the north gate." : "The way back: follow the marks to the north gate.";
            return goal.Length > 0 ? $"Back to the way you were on: {goal}." : "You go where you please.";
        }

        public static string Arrived(Goal goal, bool isInside)
        {
            switch (goal.Kind)
            {
                case GoalKind.WayOut: return isInside ? "You are within the walls." : "You are out of the city. The road goes north.";
                case GoalKind.Own: return "You are at your mark.";
                default: return $"You are there: {goal.Name}.";
            }
        }

        public static string Refused(Goal goal) => goal.Kind == GoalKind.Own ? "Nobody can walk there." : $"There is no way to {goal.Name}.";
    }
}

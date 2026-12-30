#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Saint Veyr's Abbey on its crag. The road arrives from the south.</summary>
    internal static class Abbey
    {
        private static readonly int[] Sides = { -1, 1 };

        /// <summary>Positions in here are measured from the middle of the plateau.</summary>
        public static SitePlan Build(GroundPoint middle, double y)
        {
            const double quarter = Math.PI / 2;
            var plan = new SitePlan(9182, middle.X, middle.Z, (x, z) => y);
            plan.Put("church", 0, 6, 0, new Sizes { ["naveW"] = 10, ["aisleW"] = 4, ["bays"] = 5, ["bay"] = 6, ["aisleH"] = 8, ["naveH"] = 20, ["towerH"] = 34, ["towers"] = 2, ["door"] = 3 }, "Saint Veyr's");
            foreach (int s in Sides) for (int i = 0; i < 2; i++) plan.Lights.Add(LightSpot.Candle(middle.X + s * 4, y + 2.2, middle.Z - 8 - i * 13, 15, 13));
            plan.Put("house", -26, -2, quarter, House(16, 9, 2, 0), "Refectory");
            plan.Put("house", 26, -4, -quarter, House(14, 9, 3, 0), "Infirmary");
            plan.Put("house", -22, 18, quarter + 0.3, House(9, 8, 2, 1));
            plan.Put("archway", 0, 40, 0, new Sizes { ["w"] = 6.4, ["h"] = 5.5 });
            plan.Put("wall", -14.5, 40, 0, new Sizes { ["len"] = 22, ["h"] = 5 }); plan.Put("wall", 14.5, 40, 0, new Sizes { ["len"] = 22, ["h"] = 5 });
            plan.Put("tower", -26, 40, 0, new Sizes { ["r"] = 3.4, ["h"] = 12 }); plan.Put("tower", 26, 40, 0, new Sizes { ["r"] = 3.4, ["h"] = 12 });
            plan.Put("well", 9, 22); plan.Put("monument", 0, 21, scale: 0.7);
            plan.Lamp(-5, 34); plan.Lamp(5, 34); plan.Lamp(-12, 12); plan.Lamp(12, 12);
            foreach (int s in Sides)
            {
                plan.Put("brazier", s * 3.4, 10);
                plan.Lights.Add(LightSpot.Torch(middle.X + s * 3.4, y + 1.7, middle.Z + 10, 26, 14));
            }
            for (int i = 0; i < 12; i++) plan.Put(i % 5 != 0 ? "grave" : "cross", 17 + i % 3 * 3, 14 + i / 3 * 4, plan.Random.Range(-0.1, 0.1));
            plan.Put("pine", -36, 22, scale: 0.8); plan.Put("pine", 36, 14, scale: 0.9); plan.Put("dead", 30, 28);
            return plan;
        }

        private static Sizes House(double width, double depth, int floors, int style) =>
            new Sizes { ["w"] = width, ["d"] = depth, ["floors"] = floors, ["style"] = style, ["grand"] = 0, ["left"] = 1, ["right"] = 1, ["rear"] = 1 };
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>Drawings that only the map uses. <see cref="Icons"/> looks here for what it does not have itself.</summary>
    public static class ChartSigns
    {
        private static readonly Dictionary<string, string> Sources = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gate"] = "2 M7 44 V10 H12 V14 H16 V10 H21 V14 H27 V10 H32 V14 H36 V10 H41 V44;2 M14 44 V30 C14 18 34 18 34 30 V44;1.2 M19 44 V24 M24 44 V21 M29 44 V24 M14 32 H34 M14 38 H34",
            ["anvil"] = "!M4 15 H14 V13 H42 V20 C34 21 30 24 29 30 L35 37 V41 H12 V37 L18 30 C17 25 11 24 4 15 Z;2.4 M30 4 L20 10;!M28 1 L36 5 L33 10 L25 6 Z",
            ["tankard"] = "2 M10 15 H33 L31 43 H12 Z;2 M33 20 C43 19 43 36 32 35;1.3 M17 20 L18 38 M22 20 V38 M27 20 L26 38;!M9 15 C6 9 13 6 16 8 C18 3 26 3 28 7 C33 5 37 10 34 15 Z",
            ["shield"] = "2 M8 8 C18 11 30 11 40 8 V22 C40 34 32 41 24 45 C16 41 8 34 8 22 Z;!M24 14 L27 21 L34 22 L29 27 L30 34 L24 31 L18 34 L19 27 L14 22 L21 21 Z",
            ["fire"] = "2.2 M8 43 L40 33 M8 33 L40 43;!M24 4 C27 13 36 17 34 26 C33 31 29 33 24 33 C19 33 14 31 14 25 C14 20 18 18 18 12 C21 14 22 16 22 18 C25 14 25 9 24 4 Z",
            ["cottage"] = "2 M5 24 L24 8 L43 24;2 M10 21 V42 H38 V21;1.6 M20 42 V29 H28 V42;1.6 M33 15 V8 H37 V19",
            ["wheel"] = "2.2 M24 5 C34 5 43 14 43 24 C43 34 34 43 24 43 C14 43 5 34 5 24 C5 14 14 5 24 5 Z;1.4 M24 5 V43 M5 24 H43 M10.5 10.5 L37.5 37.5 M37.5 10.5 L10.5 37.5;!M24 19 C27 19 29 21 29 24 C29 27 27 29 24 29 C21 29 19 27 19 24 C19 21 21 19 24 19 Z",
            ["bridge"] = "2.2 M3 20 C14 13 34 13 45 20;2 M3 20 V37 M45 20 V37;2 M9 37 V31 C9 25 20 25 20 31 V37 M28 37 V31 C28 25 39 25 39 31 V37;1.3 M3 43 C8 40 12 46 17 43 C22 40 26 46 31 43 C36 40 40 46 45 43",
            ["stones"] = "!M6 42 L8 18 L13 15 L17 19 L17 42 Z;!M31 42 L31 20 L36 16 L41 19 L42 42 Z;!M20 42 L20 11 L25 6 L29 11 L28 42 Z;1.4 M3 44 H45",
            ["church"] = "2 M24 2 V12 M20 6 H28;2 M16 43 V22 L24 12 L32 22 V43;2 M16 30 L6 35 V43 H42 V35 L32 30;!M21 43 V34 C21 30 27 30 27 34 V43 Z",
            ["pretzel"] = "3.4 M14 41 C17 33 23 27 31 17 C36 10 44 14 43 23 C42 33 33 40 24 40 C15 40 6 33 5 23 C4 14 12 10 17 17 C25 27 31 33 34 41",
            ["sack"] = "!M10 42 C4 34 8 22 19 18 H29 C40 22 44 34 38 42 Z;!M18 16 L13 6 L20 9 L24 5 L28 9 L35 6 L30 16 Z",
            ["scales"] = "2.2 M24 6 V42 M14 43 H34 M8 13 L40 11;1.4 M8 13 L3 28 M8 13 L14 28 M40 11 L34 26 M40 11 L45 26;!M2 28 H15 C14 34 3 34 2 28 Z;!M33 26 H46 C45 32 34 32 33 26 Z",
            ["candle"] = "!M18 22 H30 V40 H18 Z;!M10 40 H38 V44 H10 Z;!M24 4 C27 9 29 12 28 15 C27 19 21 19 20 15 C19 12 22 9 24 4 Z",
            ["mark"] = "2.4 M14 45 V5;!M15 6 C22 2 28 11 39 6 C36 12 36 17 39 23 C28 28 22 18 15 23 Z",
            ["scroll"] = "1.8 M14 10 H36 C31 13 32 17 32 20 V38 H11 C16 36 14 31 14 28 Z;1.8 M14 10 C9 10 8 16 12 17 H14;1.8 M32 38 C38 38 39 32 35 31 H32;1.2 M19 17 H28 M19 22 H28 M19 27 H26;!M24 31 L26 34 L29 34 L27 37 L28 41 L24 39 L20 41 L21 37 L19 34 L22 34 Z",
            ["compass"] = "1.6 M24 4 C35 4 44 13 44 24 C44 35 35 44 24 44 C13 44 4 35 4 24 C4 13 13 4 24 4 Z;!M24 7 L29 24 L24 22 L19 24 Z;1.4 M19 24 L24 41 L29 24",
        };

        /// <summary>Where the sign of a house stands: on its roof. The goal lies before it, at the door.</summary>
        public static GroundPoint PlaceOf(Goal g)
        {
            if (g.Roof is GroundPoint roof) return roof;
            switch (g.Id)
            {
                case "priest": return new GroundPoint(0, 70);
                default: return new GroundPoint(g.At.X + (g.At.X > 0 ? 8 : -8), g.At.Z);
            }
        }

        /// <summary>The name as it stands on the sheet. The longest takes two lines, which fit within the walls.</summary>
        public static string NameOf(Goal g) => g.Id == "priest" ? g.Name.Replace("the Lamp", "the\nLamp") : g.Name;

        public static IEnumerable<string> Names => Sources.Keys;
        public static string? Find(string name) => Sources.TryGetValue(name, out string? s) ? s : null;
    }
}

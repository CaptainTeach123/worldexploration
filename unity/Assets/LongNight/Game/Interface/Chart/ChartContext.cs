#nullable enable
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>Somebody of the company, as the map shows them.</summary>
    public struct ChartMate
    {
        public string name;
        public double x, z;
        public bool down;
    }

    /// <summary>Everything that the maps are drawn from. The game keeps it up to date once a frame.</summary>
    public sealed class ChartContext
    {
        public ChartContext(Guide guide, Discovery known, ChartArt art) { Guide = guide; Known = known; Art = art; }

        public Guide Guide { get; }
        public Discovery Known { get; }
        public ChartArt Art { get; }
        /// <summary>The player, in the space of the rules.</summary>
        public double X { get; set; }
        public double Z { get; set; }
        public double Yaw { get; set; }
        /// <summary>The direction of the camera in Unity, in degrees.</summary>
        public double ViewYaw { get; set; }
        public List<ChartMate> Mates { get; } = new List<ChartMate>();
        /// <summary>From <see cref="ChartWords.GateMinutes"/>.</summary>
        public int GateMinutes { get; set; }
        /// <summary>Whoever the errand leads to sleeps at this hour.</summary>
        public bool IsAbed { get; set; }
        /// <summary>Lamps, doors and shops, as far as the player has seen.</summary>
        public TownState? Town { get; set; }
        public string QuestTitle { get; set; } = "";
        /// <summary>The dotted way is drawn.</summary>
        public bool ShowsWay { get; set; } = true;
        /// <summary>North stays at the top of the page. The small map always turns with the view.</summary>
        public bool IsNorthUp { get; set; }
        public bool IsInside => Guide.IsInside(X, Z);

        /// <summary>What has to be said about the way to the present goal, or nothing.</summary>
        public string Hindrance => Guide.Goal is Goal g ? g.NeedsGate(X, Z) ? ChartWords.Gate(GateMinutes) : IsAbed && ReferenceEquals(g, Guide.Errand) ? ChartWords.Abed : "" : "";
    }
}

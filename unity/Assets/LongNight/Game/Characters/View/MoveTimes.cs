#nullable enable
using LongNight.Motion;
using LongNight.Rules;

namespace LongNight.Characters
{
    /// <summary>Gives the motion system the lengths of the beasts' moves, as the rules have them, so that a pose never lies about its blow.</summary>
    internal static class MoveTimes
    {
        public static void Connect()
        {
            BeastTimes.Source = act => Moves.TryGet(act, out Move m) ? new System.Numerics.Vector3((float)m.Windup, (float)m.Active, (float)m.Recover) : (System.Numerics.Vector3?)null;
            Figures.Refresh();
        }
    }
}

#nullable enable
namespace LongNight.Sound
{
    /// <summary>What ambience and music go by. The same as the game's mood, without anything of the engine.</summary>
    public struct MoodFacts
    {
        public string Place, Weather;
        public bool Night, Dead, Victory, Indoors, Title;
        /// <summary>0 to 1.</summary>
        public double Danger, Hush, Wetness;
        /// <summary>0 without a fight, otherwise 1 to 3.</summary>
        public int BossPhase;
    }
}

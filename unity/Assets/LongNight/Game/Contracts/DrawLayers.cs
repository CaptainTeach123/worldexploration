#nullable enable
namespace LongNight
{
    /// <summary>
    /// The rendering layers of HDRP, which lights, shadows and the marks on the ground share. Bodies and what they hold stand
    /// on one of their own: a glowing mark cannot be refused by a material, only by a layer, and warnings would climb up legs.
    /// So <b>every light has to name both</b>, or it leaves people dark.
    /// </summary>
    public static class DrawLayers
    {
        public const uint World = 1u << 0, People = 1u << 1, All = World | People;
    }
}

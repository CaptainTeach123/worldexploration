#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Names in Shaders/NightCommon.hlsl and the generated shaders.</summary>
    internal static class ShaderIds
    {
        public static readonly int GroundTile = Shader.PropertyToID("_GroundTile"), GroundWay = Shader.PropertyToID("_GroundWay"), GroundRect = Shader.PropertyToID("_GroundRect");
        public static readonly int Weather = Shader.PropertyToID("_LN_Weather"), Snow = Shader.PropertyToID("_LN_Snow"), Light = Shader.PropertyToID("_LN_Light"), Noise = Shader.PropertyToID("_LN_Noise");
        public static readonly int CutFocus = Shader.PropertyToID("_LN_CutFocus"), CutCamera = Shader.PropertyToID("_LN_CutCamera"), Roof = Shader.PropertyToID("_LN_Roof"), RoofBox = Shader.PropertyToID("_LN_RoofBox"), Room = Shader.PropertyToID("_LN_Room"), RoomLow = Shader.PropertyToID("_LN_RoomLow");
        public static readonly int PastFocus = Shader.PropertyToID("_LN_PastFocus"), PastCamera = Shader.PropertyToID("_LN_PastCamera");
        public static readonly int Streets = Shader.PropertyToID("_LN_Streets"), StreetsRect = Shader.PropertyToID("_LN_StreetsRect");
        public static readonly int Dry = Shader.PropertyToID("_LN_Dry"), DryBox = Shader.PropertyToID("_LN_DryBox");
    }
}

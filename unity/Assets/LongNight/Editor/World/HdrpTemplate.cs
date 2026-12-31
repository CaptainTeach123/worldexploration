#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Editor.World
{
    /// <summary>
    /// Writes the shaders of the game from the Lit shader of the installed HDRP package. The game needs four things
    /// that Lit does not offer: colour from the vertices, weather, wind and the cutaway. Copying the template of the
    /// package, and adding a few calls to it, keeps every pass, stencil and ray tracing variant as HDRP expects them.
    /// Works on text alone, so that it can be tested without Unity.
    /// </summary>
    public static class HdrpTemplate
    {
        public const string Lit = "Runtime/Material/Lit/";
        private const string Package = "Packages/com.unity.render-pipelines.high-definition/" + Lit;

        private const string Properties = @"
        // --- The Long Night ---
        [ToggleUI] _VertexTint(""Colour from vertices"", Float) = 0
        _Moss(""Moss"", Range(0, 1)) = 0
        _Porous(""Darkens in rain"", Range(0, 1)) = 0
        _Puddles(""Puddles"", Range(0, 1)) = 0
        _HideRepeat(""Hide the repeat"", Range(0, 1)) = 0
        _Sway(""Reach of the wind in metres"", Float) = 0
        [Enum(None, 0, Leaded panes, 1, Stained glass, 2, Flame, 3, Ember, 4, Water, 5)] _Glow(""Special"", Float) = 0
        [HDR] _GlowColor(""Glow"", Color) = (0, 0, 0, 1)
        [ToggleUI] _Whole(""Never cut away"", Float) = 0
        [ToggleUI] _Crown(""Trees: opens over the whole view near the camera"", Float) = 0
        _Cut(""What the cutaway does with the whole thing, -1: as the vertices say"", Float) = 0
        [ToggleUI] _Lid(""Lies over the houses that were sunk"", Float) = 0
        [ToggleUI] _Hollow(""Backs show as solid masonry where a wall is cut"", Float) = 0
        _Grade(""Dark, crisp, colour, dull"", Vector) = (1, 0, 1, 1)
        [ToggleUI] _Body(""A living body: no grain and no streaks of the world"", Float) = 0
        _DyeA(""Dye of the first garment, strength in alpha"", Color) = (1, 1, 1, 0)
        _DyeB(""Dye of the second garment"", Color) = (1, 1, 1, 0)
        _DyeKeyA(""Its own colour, linear, and reach in stops"", Vector) = (0, 0, 0, 1)
        _DyeKeyB(""The same for the second"", Vector) = (0, 0, 0, 1)
        _DyeReach(""Reach in hue, and brightness against the key, for both"", Vector) = (0.5, 0.3, 1, 1)
        _Shadow(""The Professor as the shadow of herself"", Range(0, 1)) = 0
        _ShadowAt(""Where she stands, and how high the shadow climbs"", Vector) = (0, 0, 0, 0)
        _ShadowEyeA(""One eye and its radius"", Vector) = (0, 0, 0, 0)
        _ShadowEyeB(""The other"", Vector) = (0, 0, 0, 0)
";

        private const string GroundProperties = @"
        _GroundTile(""Ground weights"", 2D) = ""black"" {}
        _GroundWay(""Metres from the middle of the road, from -8 to 8"", 2D) = ""white"" {}
        _GroundRect(""Corner x and z, size"", Vector) = (0, 0, 512, 0)
        _LayerTiles(""Metres in one repeat: grass, litter, mud, cobble"", Vector) = (2.6, 2.8, 3.1, 2.7)
        _RockTile(""Metres in one repeat of rock"", Float) = 5
        _LayerBase0(""Grass"", 2D) = ""grey"" {}
        _LayerBase1(""Litter"", 2D) = ""grey"" {}
        _LayerBase2(""Mud"", 2D) = ""grey"" {}
        _LayerBase3(""Cobble"", 2D) = ""grey"" {}
        _LayerBase4(""Rock"", 2D) = ""grey"" {}
        [Normal] _LayerNormal0(""Grass normal"", 2D) = ""bump"" {}
        [Normal] _LayerNormal1(""Litter normal"", 2D) = ""bump"" {}
        [Normal] _LayerNormal2(""Mud normal"", 2D) = ""bump"" {}
        [Normal] _LayerNormal3(""Cobble normal"", 2D) = ""bump"" {}
        [Normal] _LayerNormal4(""Rock normal"", 2D) = ""bump"" {}
        _LayerMask0(""Grass mask"", 2D) = ""white"" {}
        _LayerMask1(""Litter mask"", 2D) = ""white"" {}
        _LayerMask2(""Mud mask"", 2D) = ""white"" {}
        _LayerMask3(""Cobble mask"", 2D) = ""white"" {}
        _LayerMask4(""Rock mask"", 2D) = ""white"" {}
";

        private const string Constants = @"
// The Long Night
float _VertexTint, _Moss, _Porous, _Puddles, _HideRepeat, _Sway, _Glow, _Whole, _Hollow, _Crown, _Cut, _Lid;
float4 _GlowColor, _Grade;
float4 _DyeA, _DyeB, _DyeKeyA, _DyeKeyB, _DyeReach;
float _Body, _Shadow;
float4 _ShadowAt, _ShadowEyeA, _ShadowEyeB;
#ifdef LN_GROUND
float4 _GroundRect, _LayerTiles;
float _RockTile;
#endif
";

        /// <param name="read">Returns the text of a file, given its path inside the HDRP package.</param>
        /// <returns>File names and contents for the folder Shaders/Generated.</returns>
        public static IReadOnlyDictionary<string, string> Make(Func<string, string> read)
        {
            string lit = Clean(read(Lit + "Lit.shader")), data = Clean(read(Lit + "LitData.hlsl")), properties = Clean(read(Lit + "LitProperties.hlsl"));
            return new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["Surface.shader"] = Shader(lit, "LongNight/Surface", ground: false),
                ["Ground.shader"] = Shader(lit, "LongNight/Ground", ground: true),
                ["NightProperties.hlsl"] = Banner + Once(properties, "CBUFFER_START(UnityPerMaterial)", "CBUFFER_START(UnityPerMaterial)\n" + Constants, "the constants of a material"),
                ["NightData.hlsl"] = Banner + Data(data),
            };
        }

        private const string Banner = "// Made by Editor/World/HdrpTemplate.cs from the Lit shader of HDRP. Do not edit: change the template instead.\n";

        private static string Shader(string lit, string name, bool ground)
        {
            string s = Once(lit, "Shader \"HDRP/Lit\"", Banner + $"Shader \"{name}\"", "the name of the shader");
            s = Once(s, "    HLSLINCLUDE", "    HLSLINCLUDE\n\n" + (ground ? "    #define LN_GROUND\n" : "") +
                "    // The depth passes need the position for the cutaway, and all passes need the vertex colour for the wind.\n" +
                "    #define VARYINGS_NEED_POSITION_WS\n    #define ATTRIBUTES_NEED_COLOR\n    #define VARYINGS_NEED_COLOR\n", "the shared code");
            int brace = s.IndexOf("    HLSLINCLUDE", StringComparison.Ordinal);
            int end = s.LastIndexOf('}', brace);
            s = s.Substring(0, end) + Properties + (ground ? GroundProperties : "") + "    " + s.Substring(end);
            s = All(s, $"#include \"{Package}LitProperties.hlsl\"", "#include \"NightProperties.hlsl\"", "the properties");
            return All(s, $"#include \"{Package}LitData.hlsl\"", "#include \"NightData.hlsl\"", "the surface data");
        }

        private static string Data(string data)
        {
            string s = Once(data, "void GetSurfaceAndBuiltinData(", "#include \"../NightSurface.hlsl\"\n\nvoid GetSurfaceAndBuiltinData(", "the surface function");
            s = Once(s, "// Don't dither if displaced tessellation", "    NightCutaway(input, posInput);\n\n// Don't dither if displaced tessellation", "the start of the surface function");
            const string surface = "float alpha = GetSurfaceData(input, layerTexCoord, surfaceData, normalTS, bentNormalTS);";
            s = Once(s, surface, surface + "\n    NightSurface(input, V, layerTexCoord.base.uv, surfaceData, normalTS);", "the call that reads the textures");
            const string builtin = "GetBuiltinData(input, V, posInput, surfaceData, alpha, bentNormalWS, depthOffset, layerTexCoord.base, builtinData);";
            s = Once(s, builtin, builtin + "\n    NightGlow(input, layerTexCoord.base.uv, surfaceData, builtinData);", "the call that reads the lighting");
            return Once(s, $"#include \"{Package}LitDataMeshModification.hlsl\"", "#include \"../NightMotion.hlsl\"", "the movement of vertices");
        }

        private static string Clean(string s) => s.Replace("\r\n", "\n").TrimStart('\uFEFF');

        private static string Once(string text, string find, string put, string what)
        {
            int at = text.IndexOf(find, StringComparison.Ordinal);
            if (at < 0) throw new InvalidOperationException($"This version of HDRP has changed: {what} was not found (\"{find}\"). Use the package version named in Packages/manifest.json, or adapt Editor/World/HdrpTemplate.cs.");
            return text.Substring(0, at) + put + text.Substring(at + find.Length);
        }

        private static string All(string text, string find, string put, string what)
        {
            if (!text.Contains(find)) Once(text, find, put, what);
            return text.Replace(find, put);
        }
    }
}

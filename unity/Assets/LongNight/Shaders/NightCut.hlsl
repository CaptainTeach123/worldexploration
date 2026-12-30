#ifndef LONG_NIGHT_CUT
#define LONG_NIGHT_CUT

#include "NightDetail.hlsl"

// ---------------------------------------------------------------------------------------------------------------------
// What the cutaway decides for a whole thing at once. unity/Tools/ClipAudit/cut.py does the same sums, reads the numbers
// below out of this file, and measures what they do.
// ---------------------------------------------------------------------------------------------------------------------

// Things that go whole or stay whole. Half size across and along, foot and top, in metres from the origin of the thing.
// tools/unity/streets/cut.ts says which kind has which number, and writes it into the vertices.
#define LN_BOXES 16
static const float4 NightBoxes[LN_BOXES] =
{
    float4(0, 0, 0, 0),             // 0  cut by the pixel: buildings, trees, people, what is fixed to a wall
    float4(1.0, 1.0, 0, 3.0),       // 1  cage, wayside lamp, knight, urn, crates, bier, cross
    float4(0.45, 0.45, 0, 5.0),     // 2  street lamp
    float4(7.3, 1.6, 0, 13),        // 3  arch of stone over the main street. Sinks
    float4(1.6, 1.4, 0, 3.3),       // 4  statue, stall, well
    float4(1.0, 1.7, 0, 4.7),       // 5  gibbet, wheel on a pole
    float4(3.0, 0.6, 0, 2.6),       // 6  rail, low wall, fence
    float4(2.9, 2.9, 0, 2.6),       // 7  terrace, wagon, tent
    float4(0.7, 1.3, 0, 4.8),       // 8  pier against a front. Sinks
    float4(10.5, 0.4, 2.6, 7.4),    // 9  chain across a street or the square
    float4(2.4, 1.7, 0, 5.2),       // 10 scaffold. Goes with the house against which it was built
    float4(5.0, 0.3, -1.7, 0.2),    // 11 washing on a line. Its origin is the line
    float4(5.4, 1.7, 4.2, 8.9),     // 12 bridge or arch over a street, with a metre more on top for the foot of the picture
    float4(0.45, 0.45, -0.9, 0.1),  // 13 sign or lantern. Its origin is the hinge
    float4(1.7, 1.7, 0, 11.5),      // 14 stair tower against a front. Sinks
    float4(0.75, 0.6, 0, 0.8),      // 15 all that ends between knee and hip
};
#define LN_HANGS 13
#define LN_ARCH 3
#define LN_PIER 8
#define LN_STAGE 10
#define LN_STAIR 14

static const float LN_HIP = 0.9;    // metres above the feet at which walls end
static const float LN_OPEN = 4.5;   // metres of street round the player that no house may hide,
static const float LN_ASIDE = 2.1;  // and where he looks along its front, or every upper floor that leans out would be sawn open
static const float LN_BODY = 1.15;  // metres round the line of sight, at a house that he stands beside

/// Origin of the thing that is drawn.
float3 NightPivot() { return GetAbsolutePositionWS(GetObjectToWorldMatrix()._m03_m13_m23); }

/// Metres inside of the nearest house, below 0 outside of it, between -1.5 and 1.5. `front` is the way that its door looks.
float NightInside(float2 p, out float2 front)
{
    front = 0;
    float2 at = (p - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (_LN_HomesRect.w < 0.5 || any(at < 0) || any(at > 1)) return -1.5;
    front = normalize(SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_point_clamp_sampler, at, 0).ba * 2 - 1.0039 + 1e-5);
    return (SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_linear_clamp_sampler, at, 0).g - 0.5) * 3;
}

/// Way from the player to the camera along the ground, and in z the metres.
float3 NightTowards() { float2 d = _LN_CutCamera.xz - _LN_CutFocus.xz; float l = max(length(d), 0.01); return float3(d / l, l); }

/// How far the house at `middle` has sunk to the hip, from 0 to 1: it stands between the camera and the player and shows one of
/// them its back. A row that both look along, or that he stands before, keeps its full height.
float NightSunk(float2 middle, float2 front)
{
    float3 towards = NightTowards();
    float faces = dot(front, towards.xy), before = dot(_LN_CutFocus.xz - middle, front), ahead = dot(middle - _LN_CutFocus.xz, towards.xy);
    float between = max(smoothstep(0.2, 0.4, -faces) * smoothstep(-1, 1, before), smoothstep(0.2, 0.4, faces) * smoothstep(1, -1, before));
    // Beyond the upper edge of the picture nothing has to give way.
    return between * saturate((ahead + towards.z * 1.6 + 4) / 4) * _LN_CutCamera.w;
}

/// How much a thing that is not cut by the pixel hides the player: the lines of sight to his body pass through its box.
float NightHides(int kind, float3 pivot)
{
    float4 box = NightBoxes[kind];
    float3 towards = NightTowards();
    float2 right = GetObjectToWorldMatrix()._m00_m20;
    float size = max(length(right), 0.01);
    right /= size;
    float2 onward = float2(-right.y, right.x), from = _LN_CutFocus.xz - pivot.xz;
    float2 o = float2(dot(from, right), dot(from, onward)), d = float2(dot(towards.xy, right), dot(towards.xy, onward));
    d = abs(d) < 1e-3 ? 1e-3 : d;
    float2 e = box.xy * size + 0.55, a = (-e - o) / d, b = (e - o) / d;
    float enter = max(max(min(a.x, b.x), min(a.y, b.y)), 0), leave = min(max(a.x, b.x), max(a.y, b.y));
    float slope = (_LN_CutCamera.y - _LN_CutFocus.y) / towards.z, knee = _LN_CutFocus.y - 0.5, crown = _LN_CutFocus.y + 0.9;
    float k = saturate((leave - enter) * 2.5) * saturate((leave - 0.8) * 3);
    k *= saturate((pivot.y + box.w * size + 0.1 - knee - slope * enter) * 3) * saturate((crown + slope * leave - pivot.y - box.z * size) * 3);
    return k * _LN_CutCamera.w;
}

#endif

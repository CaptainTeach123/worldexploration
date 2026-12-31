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
    float4(2.7, 2.7, 0, 2.0),       // 7  terrace, wagon, tent
    float4(0.7, 1.3, 0, 4.8),       // 8  pier against a front. Sinks
    float4(10.5, 0.4, 2.6, 7.4),    // 9  chain across a street or the square
    float4(2.4, 1.7, 0, 5.2),       // 10 scaffold. Goes with the house against which it was built
    float4(5.0, 0.3, -1.7, 0.2),    // 11 washing on a line. Its origin is the line
    float4(5.4, 1.2, 0, 8.0),       // 12 bridge or arch over a street. Gives way piece by piece, see NightGap
    float4(0.45, 0.45, -0.9, 0.1),  // 13 sign or lantern. Its origin is the hinge
    float4(1.7, 1.7, 0, 11.5),      // 14 stair tower against a front. Sinks
    float4(0.75, 0.6, 0, 0.8),      // 15 all that ends between knee and hip
};
#define LN_HANGS 13
#define LN_ARCH 3
#define LN_PIER 8
#define LN_CHAIN 9
#define LN_STAGE 10
#define LN_LINE 11
#define LN_STAIR 14
#define LN_SPAN 12
/// Trees in the city, whose crowns are thin. In the woods the pixel cuts them.
static const float4 NightTree = float4(3.4, 3.4, 2.0, 12.5);
static const float LN_CITY = 118;   // metres round the middle of it

// The bridges, by the number in the lower half of the vertex alpha: half the length, half the depth, underside and top.
// The two after them are for leaves that grow on one over the main street and over a side street, and have the wind in that place.
// The last is the gate of iron at the mouths of the side streets.
static const float4 NightSpans[11] =
{
    float4(5.45, 0.36, 4.0, 7.4), float4(5.45, 1.45, 3.9, 7.5), float4(5.45, 0.65, 3.9, 7.4), float4(5.45, 0.50, 3.9, 6.9),
    float4(4.025, 1.05, 3.9, 7.5), float4(4.025, 1.30, 3.6, 7.0), float4(4.025, 0.75, 3.9, 6.8), float4(4.025, 1.30, 3.9, 7.2),
    float4(5.45, 1.45, 3.9, 7.4), float4(4.025, 1.30, 3.6, 7.4), float4(4.0, 0.42, 3.0, 5.9)
};
static const float LN_STUB = 2.5;
static const float LN_PIECE_MAIN = 11, LN_PIECE_SIDE = 9;   // pieces of a bridge. tools/unity/streets/kit.ts closes each with a cut face

static const float LN_HIP = 0.9;    // metres above the feet at which walls end
static const float LN_OPEN = 4.5;   // metres of street round the player that no house may hide,
static const float LN_ASIDE = 2.1;  // and where he looks along its front, or every upper floor that leans out would be sawn open
static const float LN_BODY = 1.15;  // metres round the line of sight, at a house that he stands beside
static const float LN_LOW = 0.42;   // metres by which the floor of a sunken house lies below the top of its walls

static const float LN_LEAN = 1.05;  // metres before a wall of a shop within which things lean on it, and are cut with it. The oven is the deepest
static const float LN_ENDS = 4.9;   // metres from the middle of a street at which the houses on both sides can be asked for

static const float LN_LIT = 0.18;   // share of the sun or the moon that falls on the lid

// Game/World/Atmosphere.cs: the way to the sun or the moon, its light and that of the sky in lux.
float4 _LN_KeyDirection, _LN_KeyLight, _LN_SkyLight;
// Game/Detail/SunkHouses.cs: how far each house has sunk to the hip, from 0 to 1, by its number in the picture of the houses.
float4 _LN_Sunk[32];
// Game/World/Cutaway.cs: where player and camera were in the last quarter of a second, and in w how much each moment counts.
#define LN_MOMENTS 5
float4 _LN_PastFocus[LN_MOMENTS];
float4 _LN_PastCamera[LN_MOMENTS];

/// Origin of the thing that is drawn.
float3 NightPivot() { return GetAbsolutePositionWS(GetObjectToWorldMatrix()._m03_m13_m23); }

/// Metres inside of the nearest house, below 0 outside of it, between -1.5 and 1.5.
float NightInside(float2 p)
{
    float2 at = (p - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (_LN_HomesRect.w < 0.5 || any(at < 0) || any(at > 1)) return -1.5;
    return (SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_linear_clamp_sampler, at, 0).g - 0.5) * 3;
}

/// Which house that is: the way that its door looks, and in z how far it has sunk.
float3 NightHouse(float2 p)
{
    float2 at = (p - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (_LN_HomesRect.w < 0.5 || any(at < 0) || any(at > 1)) return 0;
    float2 told = SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_point_clamp_sampler, at, 0).ba;
    uint number = (uint)(told.y * 255 + 0.5);
    if (number == 0) return 0;
    number--;
    float2 front;
    sincos(told.x * 255 / 256 * TWO_PI, front.x, front.y);
    return float3(front, _LN_Sunk[number / 4][number % 4] * _LN_CutCamera.w);
}

/// Metres above the hip at which a house ends that is on its way down.
float NightSinking(float sunk) { return 30 * (1 - sunk) * (1 - sunk); }

/// Way from the player to the camera along the ground, and in z the metres.
float3 NightTowards() { float2 d = _LN_CutCamera.xz - _LN_CutFocus.xz; float l = max(length(d), 0.01); return float3(d / l, l); }

/// How far the house has sunk to which this corner of the lid belongs. Its colours hold the way of the front, and the place inside.
float NightLidded(float4 colour, float2 p)
{
    float2 facing = round(colour.rg * 2 - 1);
    return NightHouse(p - (colour.b - 0.5) * 16 * facing - (colour.a - 0.5) * 16 * float2(facing.y, -facing.x)).z;
}

/// Whether the lines of sight to his body pass through a box. `from` is the player seen from the thing, `on` the way to the camera
/// in the axes of the thing, `slope` the rise of the line, `height` that of his chest above the thing, and `size` its scale.
float NightInWay(float4 box, float2 from, float2 on, float slope, float height, float size)
{
    float2 d = abs(on) < 1e-3 ? 1e-3 : on, e = box.xy * size + 0.4, a = (-e - from) / d, b = (e - from) / d;
    float enter = max(max(min(a.x, b.x), min(a.y, b.y)), 0), leave = min(max(a.x, b.x), max(a.y, b.y));
    return step(enter + 0.2, leave) * step(1, leave) * step(height - 0.5 + slope * enter, box.w * size) * step(box.z * size, height + 0.9 + slope * leave);
}

/// The part of a bridge that hides him, from and to along its length. What stands on the ground at its ends hides as well, and an
/// end that has to go takes along what lies between it and the hole, or a piece would be left in the air.
float2 NightGap(float4 span, float2 from, float2 on, float slope, float height)
{
    float dx = abs(on.x) < 1e-3 ? 1e-3 : on.x, dy = abs(on.y) < 1e-3 ? 1e-3 : on.y, wide = span.y + 0.12, pad = 0.26 / max(abs(on.y), 0.3), knee = height - 0.5, crown = height + 0.8;
    float2 across = float2(-wide - from.y, wide - from.y) / dy;
    across = float2(max(min(across.x, across.y), 0.1), max(across.x, across.y));
    float a = max(across.x, (span.z - crown) / slope), b = min(across.y, (span.w - knee) / slope);
    float2 gap = float2(99, -99), x = from.x + on.x * float2(a, b);
    if (a < b) gap = float2(min(x.x, x.y) - pad, max(x.x, x.y) + pad);
    for (int s = -1; s < 2; s += 2)
    {
        float2 foot = (s * (span.x - 0.24) + float2(-0.42, 0.42) - from.x) / dx;
        float c = max(across.x, min(foot.x, foot.y)), e = min(min(across.y, max(foot.x, foot.y)), (span.z - knee) / slope);
        if (c < e) gap = float2(min(gap.x, s * (span.x - 0.05)), max(gap.y, s * (span.x - 0.05)));
    }
    // What is left on shafts alone, less than two and a half metres of it, would stand there like a slab. A gate stands on its own piers.
    if (gap.x < gap.y && span.z > 3.5)
    {
        if (gap.x + span.x < LN_STUB) gap.x = -span.x;
        if (span.x - gap.y < LN_STUB) gap.y = span.x;
    }
    return gap;
}

/// Whether a thing stands between the camera and the room of a shop that somebody is in, so that no line at all runs between the two.
/// `deep` is its size along `right` and across that, `low` and `top` are heights in the world. What is low hides no more than the near
/// walls do, which end at a metre. SunkHouses.cs asks the same of houses.
float NightBeforeRoom(float2 deep, float low, float top, float2 right, float3 pivot, float3 eye)
{
    float2 x = float2(_LN_RoofBox.w, -_LN_RoofBox.z), z = _LN_RoofBox.zw, onward = float2(-right.y, right.x), off = pivot.xz - _LN_Roof.xz;
    if (all(abs(float2(dot(off, x), dot(off, z))) < _LN_RoofBox.xy)) return 0;
    // The room as seen from the camera at the height of the thing: smaller, and nearer to the camera.
    float2 share = float2(saturate((low - _LN_Roof.y) / max(eye.y - _LN_Roof.y, 1)), saturate((top - _LN_RoomLow.x) / max(eye.y - _LN_RoomLow.z, 1)));
    if (share.x >= share.y) return 0;
    float2 middle = x * _LN_Room.x + z * _LN_Room.y - off, way = eye.xz - pivot.xz - middle;
    float gap = -99;
    for (int i = 0; i < 8; i++)
    {
        float2 edge = way - x * _LN_Room.z * ((i & 1) * 2 - 1) - z * _LN_Room.w * ((i & 2) - 1);
        float2 axis = i > 3 ? normalize(float2(edge.y, -edge.x)) : i == 0 ? x : i == 1 ? z : i == 2 ? right : onward;
        float reach = abs(dot(axis, right)) * deep.x + abs(dot(axis, onward)) * deep.y;
        float2 at = dot(middle, axis) + dot(way, axis) * share, wide = (abs(dot(x, axis)) * _LN_Room.z + abs(dot(z, axis)) * _LN_Room.w) * (1 - share);
        gap = max(gap, max(min(at.x - wide.x, at.y - wide.y), -max(at.x + wide.x, at.y + wide.y)) - reach);
    }
    return step(gap, -0.2);
}

/// How much of a thing that goes as a whole is gone, from 0 to 1: the share of the last quarter of a second in which it hid the
/// player. So it fades in passing, and whoever stands still never sees it half dissolved. `box` holds it, `along` is the
/// place on a bridge, and `which` the number of that bridge. In a shop all of it goes when it hides the room.
float NightHides(float4 box, float3 pivot, int which, float along)
{
    float2 right = GetObjectToWorldMatrix()._m00_m20;
    float size = max(length(right), 0.01);
    right /= size;
    float2 onward = float2(-right.y, right.x);
    float4 span = 0;
    float2 piece = 0;
    if (which >= 0)
    {
        span = NightSpans[which];
        float n = span.x > 5 ? LN_PIECE_MAIN : LN_PIECE_SIDE, k = clamp(floor((along / span.x * 0.5 + 0.5) * n), 0, n - 1);
        piece = (float2(k, k + 1) / n * 2 - 1) * span.x;
    }
    float gone = 0;
    for (int i = 0; i < LN_MOMENTS; i++)
    {
        float3 focus = _LN_PastFocus[i].xyz, way = _LN_PastCamera[i].xyz - focus;
        float far = max(length(way.xz), 0.01), slope = way.y / far, height = focus.y - pivot.y, now;
        float2 off = focus.xz - pivot.xz, from = float2(dot(off, right), dot(off, onward)), on = float2(dot(way.xz, right), dot(way.xz, onward)) / far;
        if (which >= 0) { float2 gap = NightGap(span, from, on, max(slope, 0.05), height); now = step(gap.x, piece.y) * step(piece.x, gap.y); }
        else now = NightInWay(box, from, on, slope, height, size);
        UNITY_BRANCH if (_LN_RoomLow.y * _LN_Roof.w > 0.001)
        {
            float4 whole = which >= 0 ? span : box * size;
            now = max(now, NightBeforeRoom(whole.xy, pivot.y + whole.z, pivot.y + whole.w, right, pivot, _LN_PastCamera[i].xyz) * _LN_Roof.w);
        }
        gone += now * _LN_PastFocus[i].w;
    }
    return gone * _LN_CutCamera.w;
}

#endif

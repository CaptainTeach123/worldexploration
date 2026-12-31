#ifndef LONG_NIGHT_MOTION
#define LONG_NIGHT_MOTION

#include "NightCommon.hlsl"
#include "NightCut.hlsl"

// Wind. Vertex alpha says how far a vertex may move: 0 at the root, 1 at the tip.
void ApplyVertexModification(AttributesMesh input, float3 normalWS, inout float3 positionRWS, float3 timeParameters)
{
#ifndef LN_GROUND
    if (_Lid > 0.5)
    {
        // The lid sinks with its house. Where the house stands, it is folded away under the ground.
        float sunk = NightLidded(input.color, GetAbsolutePositionWS(positionRWS).xz);
        positionRWS.y = sunk < 0.02 ? -1e4 : positionRWS.y + NightSinking(sunk);
        return;
    }
#endif
    // Where the vertices also say what the cutaway does with the thing, that takes the upper half of the byte.
    float reached = _Cut < 0 ? frac(input.color.a * 255 / 16 + 0.001) * 16 / 15 : input.color.a;
    if (_Sway < 0)
    {
        // Things that hang: the whole mesh swings about its origin, which lies at the hinge. No two keep the same time.
        float3 hinge = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0))), arm = GetAbsolutePositionWS(positionRWS) - hinge;
        float s = timeParameters.x, own = dot(hinge.xz, float2(1.7, 2.3)), force = 0.18 + _LN_Weather.w;
        float push = SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, hinge.xz * 0.012 + float2(0.031, 0.017) * s, 0).r;
        float2 turn = -_Sway * reached * force * (float2(0.8, 0.6) * (push - 0.25) + float2(0.75, -0.35) * sin(s * 2.1 + own) * (0.35 + push) + float2(0.2, 0.5) * sin(s * 2.9 + own * 1.3) * 0.4);
        positionRWS.xz += turn * -arm.y;
        positionRWS.y += dot(turn, turn) * -arm.y * 0.5;
        return;
    }
    if (_Sway == 0) return;
    float3 p = GetAbsolutePositionWS(positionRWS);
    float t = timeParameters.x, wind = 0.25 + _LN_Weather.w;
    float gust = SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, p.xz * 0.012 + float2(0.031, 0.017) * t, 0).r;
    float slow = sin(t * 1.1 + p.x * 0.35 + p.z * 0.27), quick = sin(t * 5.3 + p.x * 2.1 + p.y * 3.7 + p.z * 1.7);
    float reach = _Sway * reached * wind;
    positionRWS.xz += reach * (float2(0.8, 0.6) * (gust * 1.4 - 0.35 + 0.35 * slow) + 0.16 * quick * float2(0.6, -0.8));
    positionRWS.y -= reach * 0.18 * gust;
}

#endif

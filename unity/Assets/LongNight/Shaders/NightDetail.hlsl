#ifndef LONG_NIGHT_DETAIL
#define LONG_NIGHT_DETAIL

#include "NightCommon.hlsl"

// LN_VALUES_ONLY leaves out what needs the surface data of Lit.
// Set by Game/Day/DayLight.cs and Game/Detail/TownWindows.cs. All of it is 0 until then, and nothing changes.
float4 _LN_Day;         // rime, dew, smoke, motes: 0 to 1
float4 _LN_Mist;        // ground mist, its height, wind, 1 at night
float4 _LN_HomesRect;   // corner x and z of the city, 1 / its size, 1 when _LN_Homes is set
TEXTURE2D(_LN_Homes);

float NightHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

/// 1 where a house stands or leans out over the place, 0 elsewhere. The second channel of the picture that holds the lights of the
/// houses. `front` is the way that its door looks, from the third and fourth.
float NightHouse(float3 p, out float2 front)
{
    front = 0;
    float2 at = (p.xz - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (_LN_HomesRect.w < 0.5 || any(at < 0) || any(at > 1)) return 0;
    front = SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_point_clamp_sampler, at, 0).ba * 2 - 1;
    return smoothstep(0.2, 0.4, SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_linear_clamp_sampler, at, 0).g);
}

/// 1 under the floor of a house.
float NightCellar(float3 p)
{
    float2 at = (p.xz - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (_LN_HomesRect.w < 0.5 || any(at < 0) || any(at > 1)) return 0;
    return smoothstep(0.70, 0.85, SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_linear_clamp_sampler, at, 0).g);
}

#ifndef LN_VALUES_ONLY

// ---------------------------------------------------------------------------------------------------------------------
// Water that comes with the hour. Raised stone dries first and joints stay dark longest.
// ---------------------------------------------------------------------------------------------------------------------
float NightDrying(float wet, float height, float up)
{
    wet = saturate(wet + _LN_Day.y * 0.3 * up);
    return smoothstep(height * 0.5, height * 0.5 + 0.5, wet);
}

/// Rime on what faces the open sky. Little of it in the town, and all of it in the high country.
void NightRime(float3 p, float3 n, float relief, inout SurfaceData s)
{
    if (_LN_Day.x <= 0.01) return;
    float cold = _LN_Day.x * (0.42 + 0.58 * saturate(-p.z / 4200));
    float2 grain = NightNoise(p.xz * 0.33 + p.y * 0.21);
    float lie = saturate((cold * 1.05 + saturate(n.y) * 0.55 + grain.r * 0.5 + (relief - 0.5) * 0.25 - 1.48) * 2.2) * smoothstep(0.35, 0.8, s.ambientOcclusion + cold * 0.2);
    float glint = step(0.985, NightHash(floor(p.xz * 210) + floor(p.y * 210))) * lie;
    s.baseColor = lerp(s.baseColor, float3(0.40, 0.46, 0.53), lie * 0.6);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.42, lie) + glint * 0.45;
}

// ---------------------------------------------------------------------------------------------------------------------
// A second, finer layer that only shows close by: grain, pits and worn sheen in world space, on any mesh.
// ---------------------------------------------------------------------------------------------------------------------
void NightMicro(FragInputs input, float3 p, inout SurfaceData s, inout float3 normalTS)
{
#if defined(SURFACE_GRADIENT) && !defined(SHADER_STAGE_RAY_TRACING)
    float near = saturate(1.6 - length(input.positionRWS) / 20);
    UNITY_BRANCH if (near <= 0.01) return;
    float3 n = input.tangentToWorld[2], a = abs(n);
    float2 q = a.y > a.x && a.y > a.z ? p.xz : a.x > a.z ? p.zy : p.xy;
    float2 broad = SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, q * 0.9, 0).rg, close = SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, q * 5.3 + 0.37, 0).rg;
    float grain = SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, q * 2.1, 0).b;
    float3 across = normalize(cross(n, a.y > 0.8 ? float3(1, 0, 0) : float3(0, 1, 0))), along = cross(n, across);
    float2 tilt = (close - 0.5) * 0.11 * near * (1 - s.metallic * 0.6);
    normalTS += SurfaceGradientFromPerturbedNormal(n, normalize(n + across * tilt.x + along * tilt.y));
    s.baseColor *= 1 + ((grain - 0.5) * 0.26 + (broad.r - 0.5) * 0.18) * near;
    s.perceptualSmoothness = saturate(s.perceptualSmoothness + ((broad.g - 0.5) * 0.16 - (grain - 0.5) * 0.10) * near);
#endif
}

// ---------------------------------------------------------------------------------------------------------------------
// Windows. Each house burns by itself, and a lit pane shows a shallow room: floor, walls, a table, sometimes somebody.
// ---------------------------------------------------------------------------------------------------------------------
float NightHome(float3 p, float3 n)
{
    if (_LN_HomesRect.w < 0.5) return 1;
    // One and a half metres behind the pane lies the house that it belongs to.
    float2 at = (p.xz - n.xz * 1.5 - _LN_HomesRect.xy) * _LN_HomesRect.z;
    if (any(at < 0) || any(at > 1)) return 1;
    return SAMPLE_TEXTURE2D_LOD(_LN_Homes, s_point_clamp_sampler, at, 0).r;
}

/// Light that comes out of a room, seen through a pane at `uv` (metres along the wall, and above the ground of the house).
float3 NightRoom(float3 p, float3 n, float3 view, float2 uv, float lead)
{
    float3 right = normalize(float3(n.z, 0, -n.x) + 1e-5);
    float3 d = float3(dot(view, right), view.y, -dot(view, n));
    if (d.z <= 0.02) return 0.35;
    d.xy = abs(d.xy) < 1e-4 ? 1e-4 : d.xy;
    const float3 size = float3(3.1, 2.85, 3.0);
    float storey = uv.y < 3.4 ? 0 : 1 + floor((uv.y - 3.45) / 3.05), base = storey < 0.5 ? 0.15 : 3.45 + (storey - 1) * 3.05;
    float along = dot(p, right), cell = floor(along / size.x);
    float2 pane = floor(uv * 5);
    float who = NightHash(float2(cell, storey) + floor(p.xz * 0.02)), second = frac(who * 91.7);
    // Old glass is not flat, so each pane looks a little elsewhere.
    float3 o = float3(along - cell * size.x + (NightHash(pane) - 0.5) * 0.10, clamp(uv.y - base, 0.02, size.y - 0.02), 0);
    float3 lamp = float3(0.6 + 1.9 * second, 1.15 + 0.5 * who, 1.1 + 1.1 * frac(who * 17.3));

    // The far side of the box that the ray leaves.
    float3 side = float3(d.x > 0 ? size.x : 0, d.y > 0 ? size.y : 0, size.z), t3 = (side - o) / d;
    float t = min(t3.x, min(t3.y, t3.z));
    float3 q = o + d * t, wall = lerp(float3(0.62, 0.50, 0.36), float3(0.44, 0.46, 0.40), step(0.7, second)), face = t == t3.y ? float3(0, -sign(d.y), 0) : t == t3.x ? float3(-sign(d.x), 0, 0) : float3(0, 0, -1);
    if (t == t3.y) wall = d.y < 0 ? 0.30 * float3(1, 0.72, 0.46) * (0.75 + 0.35 * step(0.06, frac(q.x * 4))) : 0.16 * float3(1, 0.75, 0.5);
    else
    {
        // Wainscot, a shelf with things on it, and beams.
        float s = t == t3.x ? q.z : q.x;
        wall *= q.y < 0.95 ? 0.55 : 1;
        float shelf = 1.45 + 0.25 * who, things = 0.10 + 0.14 * NightHash(float2(floor(s * 6), cell));
        if (abs(q.y - shelf) < 0.025) wall *= 0.35;
        else if (q.y > shelf && q.y < shelf + things && frac(s * 6) > 0.22) wall = lerp(float3(0.30, 0.16, 0.08), float3(0.16, 0.20, 0.17), NightHash(float2(floor(s * 6), storey)));
    }

    // A table top in the middle of the room.
    float tt = (0.78 - o.y) / (d.y < -1e-3 ? d.y : -1e-3);
    float3 m = o + d * tt;
    if (tt > 0 && tt < t && abs(m.x - 1.55) < 0.7 && abs(m.z - 1.55) < 0.42) { t = tt; q = m; wall = float3(0.42, 0.27, 0.15) * (0.8 + 0.4 * step(0.5, NightHash(floor(m.xz * 5)))); face = float3(0, 1, 0); }

    float3 l = lamp - q;
    float far = dot(l, l), shine = (0.35 + 0.65 * saturate(dot(face, l) / sqrt(far))) / (0.30 + 1.5 * far);
    float3 light = wall * shine * 2.7;

    // The flame itself, and in some rooms somebody who walks up and down before it.
    float along2 = dot(lamp - o, d), miss = length(lamp - o - d * along2);
    light += (along2 > 0 && along2 < t + 0.1) * float3(1.5, 1.1, 0.7) * exp(-miss * miss * 260) * 5;
    UNITY_BRANCH if (who > 0.62)
    {
        float tz = (0.75 + 0.4 * second) / d.z;
        float3 b = o + d * tz;
        float walk = 1.55 + 1.05 * sin(_LN_Light.z * (0.10 + 0.08 * second) + who * 40) , x = abs(b.x - walk - 0.02 * sin(_LN_Light.z * 2.1));
        float body = smoothstep(0.235, 0.215, x + 0.09 * saturate(b.y - 1.05) + 0.05 * saturate(0.9 - b.y)) * step(b.y, 1.46), head = smoothstep(0.125, 0.11, length(float2(x, b.y - 1.60)));
        if (tz < t) light *= 1 - 0.93 * max(body, head);
    }
    return light * lead;
}

#endif
#endif

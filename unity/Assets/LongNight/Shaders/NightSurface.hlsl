#ifndef LONG_NIGHT_SURFACE
#define LONG_NIGHT_SURFACE

#include "NightCommon.hlsl"
#include "NightDetail.hlsl"

// ---------------------------------------------------------------------------------------------------------------------
// Cutaway: what stands between the camera and the player opens along a narrow edge, and a roof is lifted while the player is under
// it. In the city, houses between the camera and the player are drawn as a plan: their walls end at the hip of the player, so
// that a narrow street lies open from every side and no eaves or rafters hang in the air. Only passes that the camera sees are cut, so shadows, reflections and bounced light stay whole.
// ---------------------------------------------------------------------------------------------------------------------
void NightCutaway(FragInputs input, PositionInputs posInput)
{
#if !defined(SHADER_STAGE_RAY_TRACING) && !defined(LN_GROUND) && (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    // Walls and roofs are hollow shells whose backs must not be seen, except where the shell is open.
    bool back = _Hollow > 0.5 && !input.isFrontFace, shell = back;
#if (SHADERPASS != SHADERPASS_SHADOWS) && !defined(SCENEPICKINGPASS) && !defined(SCENESELECTIONPASS)
    if (_Whole < 0.5 && _LN_CutCamera.w + _LN_Roof.w > 0.001)
    {
        float3 p = GetAbsolutePositionWS(input.positionRWS);
        float3 view = _LN_CutFocus.xyz - _LN_CutCamera.xyz;
        float along = dot(p - _LN_CutCamera.xyz, view) / max(dot(view, view), 0.01);
        float away = length(p - _LN_CutCamera.xyz - view * along), radius = _LN_CutFocus.w * (0.45 + 0.55 * saturate(along));
        // Crowns between the camera and the player would frame every view of the woods in black. They open as wide as the picture. So do
        // walls and towers far on this side of him: the camera often stands inside them, and would see their ledges hang in the air.
        if (_Crown + _Hollow > 0.5) radius = max(radius, 13 * along * smoothstep(0.92, 0.70, along));
        float ragged = (NightNoise(float2(p.x + p.z, p.y) * 0.21).r - 0.5) * 0.35;
        // The foot of a wall stays, so that it can still be seen where the wall is.
        float cut = saturate((radius - away) / (radius * 0.12) + ragged) * saturate((0.965 - along) * 60) * saturate((p.y - _LN_CutFocus.y + 0.45) * 6) * _LN_CutCamera.w;

        // How far towards the camera from the player, and whether a house stands here or leans out over the place.
        // Those that show the camera their back stand on its side of the street, and open along their whole length.
        float2 towards = normalize(_LN_CutCamera.xz - _LN_CutFocus.xz + 1e-4), front;
        float house = NightHouse(p, front), from = lerp(1.2, -16, smoothstep(0.1, 0.4, -dot(front, towards)));
        float ahead = dot(p.xz - _LN_CutFocus.xz, towards), plan = saturate((ahead - from) * 6 + ragged) * house * _LN_CutCamera.w;
        cut = max(cut, plan * saturate((p.y - _LN_CutFocus.y + 0.1) * 6));
        // A chain across the street goes as a whole, or half of it would hang there without an end.
        if (min(front.x, front.y) > 0.9) cut = max(cut, saturate((ahead - 0.5) * 0.7) * saturate((p.y - _LN_CutFocus.y - 2.6) * 2) * _LN_CutCamera.w);

        float2 q = p.xz - _LN_Roof.xz;
        float2 inside = _LN_RoofBox.xy - abs(float2(q.x * _LN_RoofBox.w - q.y * _LN_RoofBox.z, q.x * _LN_RoofBox.z + q.y * _LN_RoofBox.w));
        float lift = saturate(min(inside.x, inside.y) * 2 + 1) * saturate((p.y - _LN_Roof.y) * 6 + ragged);
        // A clean edge, because dots show in any width. Only a roof dissolves for a moment while it is lifted.
        cut = max(step(0.5, cut), step(0.5, lift) * _LN_Roof.w);
        clip(1 - cut - 0.001 - 0.998 * InterleavedGradientNoise(posInput.positionSS.xy, 0));
        // Behind a hole in the near wall lies the far one. Higher up its back would hang in the air as a black scrap.
        if (away < radius * 1.15 && along < 1.02 && p.y < _LN_CutFocus.y + 0.35) shell = false;
        if (plan > 0.5 && p.y < _LN_CutFocus.y + 0.6) shell = false;
    }
#endif
    if (shell) clip(-1);
#endif
}

// ---------------------------------------------------------------------------------------------------------------------
// Normals are surface gradients in rasterised passes and tangent space normals in ray tracing.
// ---------------------------------------------------------------------------------------------------------------------
float3 NightNormal(FragInputs input, float3 normalTS)
{
#ifdef SURFACE_GRADIENT
    return SurfaceGradientResolveNormal(input.tangentToWorld[2], normalTS);
#else
    return normalize(TransformTangentToWorld(normalTS, input.tangentToWorld));
#endif
}

void NightFlatten(float k, inout float3 normalTS)
{
#ifdef SURFACE_GRADIENT
    normalTS *= 1 - k;
#else
    normalTS = lerp(normalTS, float3(0, 0, 1), k);
#endif
}

void NightTilt(FragInputs input, float2 tilt, inout float3 normalTS)
{
#ifdef SURFACE_GRADIENT
    float3 n = input.tangentToWorld[2];
    normalTS += SurfaceGradientFromPerturbedNormal(n, normalize(n + float3(tilt.x, 0, tilt.y)));
#endif
}

/// This town is sooted and soaked: darker, with less colour and a wider step between worn edges and dirty joints.
void NightGrade(float4 grade, inout float3 color, inout float smoothness)
{
    float y = max(Luminance(color), 0.0001);
    color = lerp(y.xxx, color, grade.z) * grade.x * pow(max(y * 7.0, 0.02), grade.y);
    smoothness = 1 - (1 - smoothness) * grade.w;
}

/// Rings of rain on standing water.
float2 NightRipples(float2 p)
{
    float2 tilt = 0;
    for (int i = 0; i < 2; i++)
    {
        float2 q = p * (1.9 + i * 0.7) + i * 7.3, cell = floor(q), r = frac(q) - 0.5;
        float h = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453), t = frac(_LN_Light.z * (0.9 + h * 0.5) + h * 9.0);
        r += (float2(h, frac(h * 17.0)) - 0.5) * 0.4;
        float d = length(r), ring = sin((d - t * 0.55) * 42) * saturate(1 - abs(d - t * 0.55) * 14) * (1 - t);
        tilt += r / max(d, 0.02) * ring;
    }
    return tilt * 0.35 * _LN_Weather.y;
}

float NightSnow(float3 p)
{
    return _LN_Weather.z + (1 - _LN_Weather.z) * saturate((p.z - _LN_Snow.x) / (_LN_Snow.y - _LN_Snow.x));
}

/// Rain, standing water and snow, in this order. `height` is the relief of the material, 0 in the joints and 1 on top.
/// `deeper` lowers the ground and `dry` is how much has to come together before water stands.
void NightWeather(FragInputs input, float3 p, float height, float porous, float puddles, float wetHere, float deeper, float dry, inout SurfaceData s, inout float3 normalTS)
{
    float3 face = input.tangentToWorld[2];
    float up = saturate(face.y), wet = NightDrying(_LN_Weather.x + wetHere, height, up) * saturate(0.35 + up);
    float soak = wet * porous;
    s.baseColor *= lerp(1, 0.46, soak);
    // Damp stone has a broad sheen. Smoother than this, the moon burns a white pool of several metres into the street.
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, max(s.perceptualSmoothness, 0.42 + 0.10 * height), soak);

    // Water gathers in the joints first, and then in shallow hollows that the noise describes.
    float2 hollow = NightNoise(p.xz * 0.045);
    float level = (hollow.r * 0.75 + hollow.g * 0.35) * puddles * smoothstep(0.93, 0.99, up) + deeper;
    float depth = level + wet * 0.62 - dry;
    float water = saturate((depth - (height - 0.5) * 0.3) * 7) * step(0.01, puddles);
    s.baseColor *= lerp(1, 0.42, water);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.95, water);
    s.ambientOcclusion = lerp(s.ambientOcclusion, 1, water * 0.6);
    NightFlatten(water * 0.94, normalTS);
    NightTilt(input, NightRipples(p.xz) * max(water, wet * 0.35 * up), normalTS);

    // The grain lies in the world and not on the body, so it would slide over people as they walk. Standing water has none.
    float calm = s.perceptualSmoothness;
    if (_Body < 0.5) NightMicro(input, p, s, normalTS);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, calm, water);
    float3 n = NightNormal(input, normalTS);
    NightRime(p, n, height, s);
    float fall = NightSnow(p), lie = saturate((n.y * 1.25 + (hollow.g - 0.5) * 0.7 + fall * 1.5 - 1.75) * 3.2) * saturate(fall * 2.5) * (1 - water);
    s.baseColor = lerp(s.baseColor, float3(0.60, 0.65, 0.72), lie);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.34, lie);
    s.metallic *= 1 - lie;
    NightFlatten(lie * 0.7, normalTS);
}

#ifdef LN_GROUND

TEXTURE2D(_GroundTile);
TEXTURE2D(_GroundWay);
TEXTURE2D(_LayerBase0); TEXTURE2D(_LayerBase1); TEXTURE2D(_LayerBase2); TEXTURE2D(_LayerBase3); TEXTURE2D(_LayerBase4);
TEXTURE2D(_LayerNormal0); TEXTURE2D(_LayerNormal1); TEXTURE2D(_LayerNormal2); TEXTURE2D(_LayerNormal3); TEXTURE2D(_LayerNormal4);
TEXTURE2D(_LayerMask0); TEXTURE2D(_LayerMask1); TEXTURE2D(_LayerMask2); TEXTURE2D(_LayerMask3); TEXTURE2D(_LayerMask4);

struct NightLayer { float3 base; float2 tilt; float3 mask; float cover; };

#ifdef SHADER_STAGE_RAY_TRACING
#define NIGHT_READ(t, uv, dx, dy) SAMPLE_TEXTURE2D_LOD(t, s_trilinear_repeat_sampler, uv, 2)
#else
#define NIGHT_READ(t, uv, dx, dy) SAMPLE_TEXTURE2D_GRAD(t, s_trilinear_repeat_sampler, uv, dx, dy)
#endif

NightLayer NightRead(TEXTURE2D(base), TEXTURE2D(normal), TEXTURE2D(mask), float2 uv, float2 dx, float2 dy)
{
    NightLayer o;
    o.base = NIGHT_READ(base, uv, dx, dy).rgb;
    float4 packed = NIGHT_READ(normal, uv, dx, dy);
#ifdef UNITY_NO_DXT5nm
    o.tilt = packed.xy * 2 - 1;
#else
    o.tilt = float2(packed.x * packed.w, packed.y) * 2 - 1;
#endif
    o.mask = NIGHT_READ(mask, uv, dx, dy).rga;
    o.cover = 1;
    return o;
}

/// Metres from the middle of the road, with a sign for the side.
float NightWay(float2 at)
{
    return (SAMPLE_TEXTURE2D_LOD(_GroundWay, s_linear_clamp_sampler, (at - _GroundRect.xy) / _GroundRect.z, 0).r - 0.5) * 16;
}

/// Lays one layer over what is there. The relief decides which of the two shows at the border.
void NightLay(inout NightLayer under, NightLayer over, float share)
{
    float k = saturate((share - 0.5) * 2.4 + 0.5 + (over.mask.y - under.mask.y) * 1.3 * (1 - abs(share * 2 - 1)));
    k = share < 0.004 ? 0 : share > 0.996 ? 1 : k;
    under.base = lerp(under.base, over.base, k);
    under.tilt = lerp(under.tilt, over.tilt, k);
    under.mask = lerp(under.mask, over.mask, k);
}

void NightSurface(FragInputs input, float3 V, float2 uv, inout SurfaceData s, inout float3 normalTS)
{
    float3 p = GetAbsolutePositionWS(input.positionRWS), n = input.tangentToWorld[2];
    // The pictures cannot be asked for derivatives inside a branch.
    float2 at = p.xz;
#ifdef SHADER_STAGE_RAY_TRACING
    float2 dx = 0, dy = 0;
    float4 w = SAMPLE_TEXTURE2D_LOD(_GroundTile, s_linear_clamp_sampler, (at - _GroundRect.xy) / _GroundRect.z, 0);
#else
    float2 dx = ddx(at), dy = ddy(at);
    float4 w = SAMPLE_TEXTURE2D(_GroundTile, s_linear_clamp_sampler, (at - _GroundRect.xy) / _GroundRect.z);
#endif
    float2 broad = NightNoise(at * 0.021), close = NightNoise(at * 0.13);
    float litter = smoothstep(0.3, 0.7, w.y + (close.x - 0.5) * 0.3), mud = smoothstep(0.22, 0.78, w.x + (close.y - 0.5) * 0.3);
    float cobble = smoothstep(0.36, 0.72, w.z + (close.x - 0.5) * 0.12), rock = smoothstep(0.86, 0.70, n.y + (close.y - 0.5) * 0.08);
    float4 k = 1 / _LayerTiles;

    NightLayer o = (NightLayer)0;
    o.base = 0.1; o.mask = float3(0, 0.5, 0.2);
    UNITY_BRANCH if (max(max(litter, mud), max(cobble, rock)) < 0.999) o = NightRead(_LayerBase0, _LayerNormal0, _LayerMask0, at * k.x, dx * k.x, dy * k.x);
    UNITY_BRANCH if (litter > 0.001) NightLay(o, NightRead(_LayerBase1, _LayerNormal1, _LayerMask1, at * k.y, dx * k.y, dy * k.y), litter);
    UNITY_BRANCH if (mud > 0.001) NightLay(o, NightRead(_LayerBase2, _LayerNormal2, _LayerMask2, at * k.z, dx * k.z, dy * k.z), mud);
    UNITY_BRANCH if (cobble > 0.001) NightLay(o, NightRead(_LayerBase3, _LayerNormal3, _LayerMask3, at * k.w, dx * k.w, dy * k.w), cobble);
    UNITY_BRANCH if (rock > 0.001)
    {
        // Steep ground is read from the side, or the picture would run down it in streaks.
        float r = 1 / _RockTile, side = abs(n.x) > abs(n.z) ? 1 : 0;
        float2 q = side ? p.zy : p.xy, qx = side ? float2(dx.y, 0) : float2(dx.x, 0), qy = side ? float2(dy.y, 0) : float2(dy.x, 0);
        qx.y = length(dx); qy.y = length(dy);
        NightLay(o, NightRead(_LayerBase4, _LayerNormal4, _LayerMask4, q * r, qx * r, qy * r), rock);
    }

    // Earth is never of one tone: dark where water stays, pale and drier on the humps between, over two to ten metres.
    // tools/unity/detail/picture.py does the same sums.
    float2 patch = NightNoise(at * 0.057 + float2(0.31, 0.77));
    float damp = smoothstep(0.52, 0.68, patch.x * 0.7 + close.y * 0.3) * (1 - 0.65 * cobble) * (1 - rock);
    float tone = 0.62 + 0.8 * smoothstep(0.38, 0.74, broad.x * 0.4 + close.x * 0.6);
    // Two ruts, worn by a thousand years of carts, wander a little and give out here and there.
    float side = NightWay(at), lane = abs(side + (close.x - 0.55) * 0.6);
    float rut = smoothstep(0.30, 0.06, abs(lane - 0.80)) * mud * smoothstep(0.40, 0.58, patch.y) * (1 - cobble);
    float dull = o.mask.z;
    NightGrade(float4(lerp(0.80, 0.62, cobble), lerp(0.34, 0.5, max(cobble, rock)), lerp(0.60, 0.3, cobble), lerp(0.90, 0.84, cobble)), o.base, dull);
    s.baseColor = o.base * tone * (1 - 0.5 * max(damp, rut)) * lerp(float3(1.10, 1.0, 0.86), float3(0.92, 1.0, 1.05), max(cobble, smoothstep(0.42, 0.70, broad.y)));
    // Below a house lie the boards of its dark rooms, seen only where its walls are cut.
    float under = NightCellar(p), board = floor(at.x * 4.5), plank = at.y / 2.7 + NightHash(float2(board, 3)), joint = max(abs(frac(at.x * 4.5) - 0.5) * 2, abs(frac(plank) - 0.5) * 2.02);
    s.baseColor = lerp(s.baseColor, float3(0.034, 0.025, 0.018) * (0.55 + 0.9 * NightHash(float2(board, floor(plank)))) * (1 - 0.8 * smoothstep(0.90, 0.99, joint)), under);
    dull = lerp(dull, 0.3, under);
    s.metallic = 0;
    s.perceptualSmoothness = dull;
    s.ambientOcclusion = o.mask.y * lerp(0.42, 1, w.a);
    float relief = o.mask.y;
#ifdef SURFACE_GRADIENT
    normalTS = 0;
#else
    normalTS = float3(0, 0, 1);
#endif
    float2 tilt = o.tilt * lerp(1.0, 1.5, cobble);
#ifndef SHADER_STAGE_RAY_TRACING
    UNITY_BRANCH if (rut > 0.01)
    {
        // The walls of the ruts lean towards their middle.
        float2 across = float2(NightWay(at + float2(0.5, 0)), NightWay(at + float2(0, 0.5))) - side;
        tilt += normalize(across + 1e-4) * (lane > 0.80 ? -1 : 1) * (side < 0 ? -1 : 1) * rut * (1 - rut) * 1.6;
    }
#endif
    NightTilt(input, tilt, normalTS);

    // Moss creeps along the joints of old paving.
    float moss = cobble * saturate((broad.y + close.x * 0.5 - 0.72) * 4) * saturate(1.15 - relief * 1.1);
    s.baseColor = lerp(s.baseColor, float3(0.030, 0.042, 0.020), moss * 0.8);
    NightWeather(input, p, relief, lerp(0.7, 1, cobble), lerp(0.62, 1, max(mud * 0.5, cobble)) * (1 - under), mud * 0.12 + cobble * 0.1 + damp * 0.22, rut * 0.22 + damp * 0.07, lerp(0.98, 0.94, cobble), s, normalTS);
}

void NightGlow(FragInputs input, float2 uv, SurfaceData s, inout BuiltinData b) { }

#else // Everything that stands on the ground

/// How well a colour of the picture matches that of a garment: 1 on it, 0 on skin and on everything else. `reach` is in hue,
/// key.w in stops of brightness.
float NightKey(float3 c, float4 key, float reach)
{
    float3 d = (c / (c.r + c.g + c.b + 0.006) - key.rgb / (key.r + key.g + key.b + 0.006)) * 3 / reach;
    float e = log2((Luminance(c) + 0.002) / (Luminance(key.rgb) + 0.002)) / key.w;
    return smoothstep(0, 1, saturate((1 - sqrt(dot(d, d) + e * e)) * 2.5));
}

/// Two garments of a person in other dyes. Folds and seams keep their share of light and dark. _DyeReach.zw say how much brighter
/// the cloth is on the whole than the colour by which it is found.
void NightDye(inout float3 c)
{
    float a = NightKey(c, _DyeKeyA, _DyeReach.x), b = (1 - a) * NightKey(c, _DyeKeyB, _DyeReach.y), y = Luminance(c);
    float3 first = _DyeA.rgb * clamp(y / max(Luminance(_DyeKeyA.rgb) * _DyeReach.z, 1e-4), 0.15, 3);
    float3 second = _DyeB.rgb * clamp(y / max(Luminance(_DyeKeyB.rgb) * _DyeReach.w, 1e-4), 0.15, 3);
    c = lerp(lerp(c, first, a * _DyeA.a), second, b * _DyeB.a);
}

// ---------------------------------------------------------------------------------------------------------------------
// The Professor as the shadow of herself. The dark climbs from the hem to the hat behind a ragged seam that glows. Afterwards it
// smoulders along her edges, and smoke crawls up over her. Everything hangs on where she stands (_ShadowAt), so nothing
// swims over her as she walks. Characters/View/ShadowCoat.cs sets the values, on materials of her own. Tests/Motion/Strips/Picture.cs
// does the same sums.
// ---------------------------------------------------------------------------------------------------------------------
struct NightGloom { float dark, seam, smoulder; };

NightGloom NightShade(float3 p, float3 n)
{
    float3 q = p - _ShadowAt.xyz;
    float t = _LN_Light.z, side = saturate((abs(n.x) - abs(n.z)) * 2 + 0.5);
    float2 rise = float2(0, t * 0.13), smoke = lerp(NightNoise(q.xy * float2(1.9, 1.1) - rise), NightNoise(q.zy * float2(1.9, 1.1) - rise + 0.37), side);
    float ragged = clamp((smoke.r - 0.55) * 1.1 + (NightFine(float2(q.x + q.z, q.y - q.z * 0.6) * 2.3) - 0.5) * 0.12, -0.32, 0.32);
    // Without a place, as in the inspector, it covers everything alike.
    float over = _ShadowAt.w > 0.01 ? lerp(-0.38, _ShadowAt.w + 0.38, _Shadow) - q.y + ragged : _Shadow * 1.4 - 0.7 + ragged;
    NightGloom o;
    o.dark = smoothstep(0, 0.05, over);
    float thin = saturate(1 - abs(over - 0.010) / 0.016);
    o.seam = (thin * thin + 0.10 * exp(-abs(over) * 16)) * saturate((1 - _Shadow) * 14);
    o.smoulder = smoothstep(0.50, 0.70, smoke.g);
    return o;
}

/// Nearly black, but never a hole: folds and seams keep a little of their light, and the moon finds a dull sheen on her.
void NightDarken(float3 p, float3 n, inout SurfaceData s)
{
    float k = NightShade(p, n).dark;
    s.baseColor = lerp(s.baseColor, Luminance(s.baseColor) * float3(0.13, 0.12, 0.155) + float3(0.0060, 0.0052, 0.0078), k);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.30, k * 0.9);
    // By day the sky is mirrored in anything black and turned her grey. A shadow gives back almost none of it.
    s.ambientOcclusion *= 1 - 0.78 * k;
    s.specularOcclusion *= 1 - 0.85 * k;
    s.metallic *= 1 - 0.7 * k;
}

float3 NightEye(float3 p, float4 eye)
{
    float d = length(p - eye.xyz) / max(eye.w, 1e-4), halo = d * 0.42;
    return float3(0.80, 0.84, 1.0) * (5.0 * smoothstep(1, 0.45, d)) + float3(0.34, 0.16, 0.90) * (0.55 * exp(-halo * halo));
}

/// Light of the seam, the edges and the eyes. It is as bright at noon as at midnight, because it is told against the exposure.
float3 NightSmoulder(float3 p, float3 n, float3 V, float open)
{
    NightGloom g = NightShade(p, n);
    float rim = pow(1 - saturate(abs(dot(n, V))), 4);
    float3 light = float3(0.33, 0.10, 0.86) * (g.seam * 2.4 + g.dark * (rim * (0.05 + 0.85 * g.smoulder) + 0.010 * g.smoulder * (1.3 - open) + 0.0012));
    if (_ShadowEyeA.w > 0) light += (NightEye(p, _ShadowEyeA) + NightEye(p, _ShadowEyeB)) * smoothstep(0.80, 0.97, _Shadow) * (0.86 + 0.14 * sin(_LN_Light.z * 3.1));
    return light;
}

void NightSurface(FragInputs input, float3 V, float2 uv, inout SurfaceData s, inout float3 normalTS)
{
    float3 p = GetAbsolutePositionWS(input.positionRWS);
    if (_Glow > 4.5)
    {
        // The river: two layers of ripples that run with the water.
        float t = _LN_Light.z;
        float2 a = NightNoise(uv * 0.23 + float2(0, t * 0.055)) - 0.5, c = NightNoise(uv.yx * 0.61 + float2(t * 0.11, 0.3)) - 0.5;
        NightTilt(input, a * 0.22 + c * 0.12 + NightRipples(p.xz), normalTS);
        s.perceptualSmoothness = 0.93;
        return;
    }
    if (_HideRepeat > 0)
    {
        // A second reading, turned and shifted, laid in broad patches over the first.
        float2 turned = float2(uv.x * 0.83 - uv.y * 0.41, uv.x * 0.41 + uv.y * 0.83) + float2(0.37, 0.71);
#ifdef SHADER_STAGE_RAY_TRACING
        float3 other = SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, turned, 2).rgb;
#else
        float3 other = SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, turned).rgb;
#endif
        s.baseColor = lerp(s.baseColor, other * _BaseColor.rgb, _HideRepeat * smoothstep(0.42, 0.6, NightNoise(uv * 0.17).r));
    }
    if (_DyeA.a + _DyeB.a > 0) NightDye(s.baseColor);
    NightGrade(_Grade, s.baseColor, s.perceptualSmoothness);
    if (_VertexTint > 0.5) s.baseColor *= input.color.rgb;
    if (_Glow > 0.5) return;
    UNITY_BRANCH if (_Shadow > 0) NightDarken(p, input.tangentToWorld[2], s);
#if !defined(SHADER_STAGE_RAY_TRACING)
    if (_Hollow > 0.5 && !input.isFrontFace)
    {
        // The inside of a wall that was opened: the same stone in deep shade, and never a black hole.
        s.baseColor *= 0.35;
        s.perceptualSmoothness = 0.1;
        s.metallic = 0;
        NightFlatten(0.7, normalTS);
        return;
    }
#endif

    float3 n = NightNormal(input, normalTS);
    if (_Moss > 0)
    {
        // Moss on ledges and in the shade of the north side.
        float2 grow = NightNoise(float2(p.x + p.z * 0.7, p.y + p.z * 0.7) * 0.11);
        float moss = saturate((n.y * 0.75 + grow.r * 0.8 + (1 - s.ambientOcclusion) * 0.5 - 1.0 + _Moss * 0.35) * 3) * _Moss;
        s.baseColor = lerp(s.baseColor, float3(0.036, 0.047, 0.024) * (0.6 + grow.g), moss);
        s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.12, moss);
    }
    // Streaks where water runs down walls.
    float run = saturate((NightNoise(float2((p.x + p.z) * 0.9, p.y * 0.05)).r - 0.52) * 4) * (1 - saturate(abs(n.y) * 2)) * _Porous * (1 - _Body);
    s.baseColor *= 1 - 0.28 * run;
    NightWeather(input, p, s.ambientOcclusion, _Porous, _Puddles, run * 0.25, 0, 0.92, s, normalTS);
}

void NightGlow(FragInputs input, float2 uv, SurfaceData s, inout BuiltinData b)
{
    UNITY_BRANCH if (_Shadow > 0) b.emissiveColor += NightSmoulder(GetAbsolutePositionWS(input.positionRWS), input.tangentToWorld[2], GetWorldSpaceNormalizeViewDir(input.positionRWS), s.ambientOcclusion) * GetInverseCurrentExposureMultiplier();
    if (_Glow < 0.5 || _Glow > 4.5) return;
    float3 p = GetAbsolutePositionWS(input.positionRWS);
    float3 light = _GlowColor.rgb;
    if (_Glow < 1.5)
    {
        // Diamond panes in lead, five across a metre. Vertex red says how brightly the room behind is lit.
        float2 q = float2(uv.x + uv.y, uv.x - uv.y) * 5, cell = floor(q), e = abs(frac(q) - 0.5);
        float lead = smoothstep(0.44, 0.47, max(e.x, e.y)), h = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
        float waver = 0.92 + 0.08 * sin(_LN_Light.z * 2.3 + p.x + p.z);
        float3 n = input.tangentToWorld[2];
        light *= NightRoom(p, n, normalize(input.positionRWS), uv, 1 - lead) * input.color.r * _LN_Light.y * NightHome(p, n) * lerp(0.75, 1.1, h) * waver;
    }
    else if (_Glow < 2.5) light *= s.baseColor * input.color.r * _LN_Light.y * NightHome(p, input.tangentToWorld[2]);
    else if (_Glow < 3.5) light *= input.color.rgb * (0.86 + 0.28 * NightNoise(float2(_LN_Light.z * 0.37 + p.x, p.z)).r);
    else { float e = NightNoise(p.xz * 1.7 + p.y + _LN_Light.z * 0.02).r; light *= e * e * e; }
    b.emissiveColor += light;
}

#endif
#endif

// Everything small that drifts, falls and flutters, without a particle system: each position follows from the clock and the number
// of the particle, so that the processor does nothing and no memory is used. Drawn by Game/Detail/SmallLife.cs, one call for each kind.
Shader "LongNight/SmallLife"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/FragInputs.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPass.cs.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "HDUnlitShader" "Queue" = "Transparent" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend 0 One OneMinusSrcAlpha
            ColorMask RGBA 0
            ColorMask 0 1
            ColorMask 0 2
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #define SHADERPASS SHADERPASS_FORWARD_UNLIT
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Material.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Unlit/Unlit.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"
            #define LN_VALUES_ONLY
            #include "NightDetail.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            // Kinds, as in SmallLife.cs.
            #define SMOKE 0
            #define DRIP 1
            #define MOTH 2
            #define LEAF 3
            #define FLY 4
            #define WISP 5
            #define SPLASH 6
            #define MOTE 7
            #define MIST 8

            struct Emitter { float3 position; float size; float seed; float3 spare; };
            StructuredBuffer<Emitter> _Emitters;
            int _First, _Kind, _Each;
            float4 _Focus;          // the player, and the reach in metres
            float4 _LN_KeyDirection, _LN_KeyLight, _LN_SkyLight;

            struct Drawn
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;               // place on the quad, and a number of its own
                float3 where : TEXCOORD1;               // relative to the camera
                nointerpolation float4 look : TEXCOORD2; // colour, opacity
                nointerpolation float2 more : TEXCOORD3; // softness in metres, age
            };

            float3 Hash3(float n) { return frac(sin(float3(n, n + 1.7, n + 4.1) * float3(12.9898, 78.233, 37.719)) * 43758.5453); }
            /// Sum of a few waves: a wandering path that never repeats in sight.
            float3 Wander(float t, float3 h) { return sin(t * (0.7 + h) + h * 40) * 0.6 + sin(t * (1.9 + h.yzx * 1.3) + h.zxy * 70) * 0.3 + sin(t * (4.3 + h.zxy * 2) + h * 90) * 0.12; }

            Drawn Vert(uint vertex : SV_VertexID, uint instance : SV_InstanceID)
            {
                static const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };
                uint number = instance % (uint)_Each, which = instance / (uint)_Each;
                float2 c = corners[vertex];
                Emitter e;
                float seed;
                bool field = _Kind == MOTE || _Kind == MIST;
                if (field) { e.position = _Focus.xyz; e.size = 1; e.seed = 0; e.spare = 0; seed = instance * 3.17; }
                else { e = _Emitters[_First + which]; seed = e.seed * 97.3 + number * 5.31; }

                float time = _LN_Light.z, wind = max(_LN_Mist.z, _LN_Weather.w), night = _LN_Mist.w, wet = _LN_Weather.x;
                float2 blows = float2(0.8, 0.6);
                float3 h = Hash3(seed), p = e.position, right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float size = 0.01, opacity = 1, soft = 0.25, age = 0;
                float3 colour = 0.1;

                if (_Kind == SMOKE || _Kind == WISP)
                {
                    bool wisp = _Kind == WISP;
                    float life = wisp ? 2.6 : 9;
                    age = frac(time / life + (number + h.x * 0.6) / _Each);
                    float s = age * life, climb = wisp ? 0.5 * s : 1.5 * (1 - exp(-s * 0.55)) / 0.55 + 0.16 * s;
                    float lean = (0.25 + 1.8 * wind) * (wisp ? 0.12 : 1) * s * (0.4 + 0.6 * age);
                    p.y += climb * lerp(1, 0.7, wind);
                    p.xz += blows * lean + (NightNoise_Vertex(e.position.xz * 0.05 + time * 0.021 + age * 0.3) - 0.5) * (wisp ? 0.12 : 2.2) * age * e.size;
                    size = (wisp ? lerp(0.012, 0.07, age) : lerp(0.22, 1.7, pow(age, 0.7))) * e.size * lerp(0.85, 1.2, h.y);
                    opacity = smoothstep(0, 0.08, age) * pow(1 - age, 1.4) * (wisp ? 0.16 * (1 - wind) : 0.42 * _LN_Day.z);
                    colour = wisp ? 0.5 : lerp(0.16, 0.42, h.z * 0.6 + age * 0.4);
                    soft = wisp ? 0.05 : 0.6;
                }
                else if (_Kind == DRIP)
                {
                    // Water that lets go of an edge, falls `size` metres and leaves a ring.
                    float period = lerp(1.1, 3.6, h.x) / (0.35 + 1.2 * wet), s = frac(time / period + h.y) * period, fall = sqrt(max(0.05, e.size) / 4.9);
                    p.xz += (h.yz - 0.5) * 0.5;
                    if (s < fall) { p.y -= 4.9 * s * s; right *= 0.0035; up = float3(0, 0.010 + 0.05 * s, 0); size = 1; opacity = 0.75; }
                    else { age = saturate((s - fall) / 0.5); p.y -= e.size - 0.02; right = float3(1, 0, 0); up = float3(0, 0, 1); size = 0.02 + 0.13 * age; opacity = 0.5 * (1 - age); }
                    opacity *= smoothstep(0.15, 0.4, wet); colour = 0.55; soft = 0.01;
                }
                else if (_Kind == MOTH)
                {
                    float t = time * lerp(0.8, 1.6, h.x);
                    p += Wander(t * 1.7, h) * float3(0.55, 0.4, 0.55) * e.size + float3(sin(t * 2.7 + h.y * 6), 0, cos(t * 2.7 + h.y * 6)) * 0.22 * e.size;
                    float beat = abs(sin(time * 34 + h.z * 40)); right *= 0.25 + 0.75 * beat; size = lerp(0.014, 0.026, h.y); opacity = 0.9 * night * (1 - wind) * (1 - step(0.5, _LN_Weather.y)); colour = lerp(0.35, 0.7, h.z) * float3(1, 0.88, 0.7) * 3; soft = 0.005;
                }
                else if (_Kind == FLY)
                {
                    float t = floor(time * 9 + h.x * 9) / 9 + frac(time * 9 + h.x * 9) / 9;
                    p += Wander(t * 3.1, h) * float3(0.5, 0.35, 0.5); size = 0.0065; opacity = 0.85 * (1 - night) * (1 - _LN_Day.x) * (1 - step(0.3, _LN_Weather.y)); colour = 0.01; soft = 0.005;
                }
                else if (_Kind == LEAF)
                {
                    // Leaves lie still, and turn in a circle whenever a gust passes over them.
                    float gust = smoothstep(0.52, 0.8, NightNoise_Vertex(e.position.xz * 0.012 + float2(0.031, 0.017) * time).x * (0.75 + 0.6 * wind)), turn = h.x * 6.28 + time * 0.12 * (0.2 + wind) + gust * 2.2, reach = lerp(0.25, 1.3, h.y) * (1 + gust * 0.5);
                    p.xz += float2(sin(turn), cos(turn)) * reach; p.y += 0.03 + gust * gust * lerp(0.1, 1.1, h.z);
                    float tumble = gust * (time * lerp(4, 9, h.x)) + h.y * 30, lie = 1 - gust; float a = h.z * 6.28 + turn;
                    right = float3(cos(a), 0, sin(a)); up = normalize(float3(-sin(a), 0.22 * h.y + gust * sin(tumble) * 2, cos(a))); size = lerp(0.03, 0.055, h.x); right *= 0.55;
                    opacity = 1; colour = lerp(float3(0.10, 0.055, 0.025), float3(0.045, 0.036, 0.028), h.y); soft = 0;
                }
                else if (_Kind == SPLASH)
                {
                    float life = 0.42, s = frac(time / life + h.x) * life, a = h.y * 6.28; float2 v = float2(sin(a), cos(a)) * lerp(0.15, 0.55, h.z);
                    p.xz += v * s; p.y += lerp(0.6, 1.5, h.x) * s - 4.9 * s * s; size = lerp(0.004, 0.009, h.y) * e.size + 0.002; opacity = 0.7 * smoothstep(0.2, 0.5, wet); colour = 0.6; soft = 0;
                }
                else
                {
                    // Around the player: the box moves in whole steps of its own size, so that nothing moves with it.
                    bool mist = _Kind == MIST;
                    float3 box = mist ? float3(52, 1, 52) : float3(24, 7, 24), at = Hash3(seed + 0.3) * box;
                    at.xz += blows * time * (mist ? 0.35 + 1.1 * wind : 0.1 + 0.5 * wind) * lerp(0.7, 1.3, h.x);
                    if (!mist) at += Wander(time * 0.23, h) * 0.8;
                    float3 low = _Focus.xyz - box * 0.5;
                    at.xz = low.xz + frac((at.xz - low.xz) / box.xz) * box.xz;
                    float2 rim = abs(at.xz - _Focus.xz) / (box.xz * 0.5);
                    float edge = 1 - smoothstep(0.72, 0.98, max(rim.x, rim.y));
                    if (mist)
                    {
                        p = float3(at.x, _Focus.y + _LN_Mist.y * lerp(0.05, 0.42, h.y), at.z); size = lerp(2.6, 5.2, h.z); up *= 0.42;
                        opacity = edge * _LN_Mist.x * lerp(0.03, 0.09, h.x) * (0.55 + 0.45 * sin(time * 0.19 + h.y * 30)); colour = 0.85; soft = 2.2; age = h.x;
                    }
                    else { p = float3(at.x, _Focus.y + frac(at.y / box.y) * box.y - 0.4, at.z); size = lerp(0.004, 0.009, h.y); opacity = edge * _LN_Day.w * (0.35 + 0.65 * saturate(sin(time * lerp(0.6, 1.7, h.z) + h.x * 40))); colour = 0.8; soft = 0.05; }
                }

                // Nothing appears or vanishes at once at the end of the reach.
                if (!field) opacity *= 1 - smoothstep(_Focus.w * 0.78, _Focus.w * 0.98, distance(e.position.xz, _Focus.xz));

                Drawn o;
                float turned = (_Kind == SMOKE || _Kind == MIST) ? h.z * 6.28 + time * (h.x - 0.5) * 0.12 : 0, sn = sin(turned), cs = cos(turned);
                float2 q = _Kind == MIST ? c : float2(c.x * cs - c.y * sn, c.x * sn + c.y * cs);
                float3 centre = GetCameraRelativePositionWS(p);
                o.where = centre + (right * q.x + up * q.y) * size;
                // Invisible ones collapse to a point and cost no pixels.
                o.position = opacity > 0.004 ? TransformWorldToHClip(o.where) : float4(0, 0, -10, 1);
                o.local = float3(c, h.x * 7 + h.y);
                o.look = float4(colour, opacity);
                o.more = float2(soft, age);
                return o;
            }

            float4 Frag(Drawn i) : SV_Target0
            {
                float r = length(i.local.xy), shape = 1 - smoothstep(0.55, 1, r);
                if (_Kind == SMOKE || _Kind == MIST || _Kind == WISP)
                {
                    // Torn edges that dissolve with age.
                    float2 n = NightNoise(i.local.xy * 0.13 + i.local.z + i.more.y * 0.12);
                    shape = saturate(1 - r); shape = saturate(shape * 1.5 - (n.x * 0.75 + n.y * 0.3) * (0.35 + 0.6 * i.more.y)) * 1.35;
                }
                else if (_Kind == LEAF) { clip(1 - abs(i.local.x) * 1.0 - pow(abs(i.local.y), 2.2)); shape = 1; }
                else if (_Kind == DRIP) shape = i.more.y > 0 ? smoothstep(0.55, 0.8, r) * (1 - smoothstep(0.85, 1, r)) : 1 - smoothstep(0.4, 1, r);
                else if (_Kind == MOTH) shape = 1 - smoothstep(0.7, 1, abs(i.local.x) * 0.5 + abs(i.local.y) + 0.3 * (1 - abs(i.local.x)));

                float alpha = saturate(i.look.a * shape);
                PositionInputs at = GetPositionInput(i.position.xy, _ScreenSize.zw, i.position.z, i.position.w, i.where);
                if (i.more.x > 0) alpha *= saturate((LinearEyeDepth(LoadCameraDepth(i.position.xy), _ZBufferParams) - i.position.w) / i.more.x);
                clip(alpha - 0.002);

                // Thin things are lit from all sides, and glow when the light stands behind them.
                float3 V = normalize(-i.where);
                float through = saturate(dot(-V, _LN_KeyDirection.xyz)), glow = _Kind == LEAF ? 0.6 : 0.45 + 1.4 * pow(through, 6);
                float3 light = (_LN_SkyLight.rgb * 0.6 + _LN_KeyLight.rgb * glow) * INV_PI;
                float3 colour = i.look.rgb * light * alpha * GetCurrentExposureMultiplier();
                float3 fog, veil;
                EvaluateAtmosphericScattering(at, V, fog, veil);
                return float4(colour * (1 - veil) + fog * alpha, alpha);
            }
            ENDHLSL
        }
    }
}

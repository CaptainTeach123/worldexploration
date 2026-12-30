#ifndef LONG_NIGHT_COMMON
#define LONG_NIGHT_COMMON

// Set for the whole scene by Game/World/WeatherGlobals.cs. Positions are absolute, in metres.
float4 _LN_Weather;     // wetness, rain, share of the year's snow, wind
float4 _LN_Snow;        // z at which snow begins, z at which it lies everywhere
float4 _LN_CutFocus;    // the point to keep in sight, radius of the opening
float4 _LN_CutCamera;   // the camera, strength of the opening
float4 _LN_Roof;        // middle of the roof that is lifted (y: height above which everything goes), strength
float4 _LN_RoofBox;     // half size along x and z of the building, sine and cosine of its yaw
float4 _LN_Room;        // the room of a shop in the middle of that roof: its middle and half its size, along x and z of the building
float4 _LN_RoomLow;     // height at which its walls towards the camera end, 1 in a shop and 0 elsewhere, height of its floor
float4 _LN_Dry[2];      // the two nearest buildings that can be entered: middle of the floor, height of the ceiling over it
float4 _LN_DryBox[2];   // half their size inside, sine and cosine of their yaw
float4 _LN_Light;       // 0 day to 1 night, brightness of windows, seconds, lightning
TEXTURE2D(_LN_Noise);

float2 NightNoise(float2 metres)
{
#ifdef SHADER_STAGE_RAY_TRACING
    return SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, metres, 0).rg;
#else
    return SAMPLE_TEXTURE2D(_LN_Noise, s_linear_repeat_sampler, metres).rg;
#endif
}

/// The same where the hardware cannot choose a level, such as in vertices.
float2 NightNoise_Vertex(float2 metres) { return SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, metres, 0).rg; }

float NightFine(float2 metres)
{
#ifdef SHADER_STAGE_RAY_TRACING
    return SAMPLE_TEXTURE2D_LOD(_LN_Noise, s_linear_repeat_sampler, metres, 0).b;
#else
    return SAMPLE_TEXTURE2D(_LN_Noise, s_linear_repeat_sampler, metres).b;
#endif
}

#endif

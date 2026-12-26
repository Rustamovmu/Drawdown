// Decides which town every point belongs to. Crossing.cs moves the hole; everything drawn with these shaders follows it.
#ifndef DRAWDOWN_TWO_TOWNS
#define DRAWDOWN_TWO_TOWNS
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define BOTH 0
#define PELL_LAKE 1
#define LOW_TOWN 2

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _Tint;
    half4 _LowTint;
    half4 _Emission;
    float4 _Stones;
    half _Smoothness;
    half _LowSmoothness;
    half _Brush;
    half _Paint;
    float _BrushScale;
    float _Scan;
    float _Bumps;
    float _World;
    float4 _Earth;
    float4 _Damp;
    float _Land;
    half _Kinds;
    half _Glow;
    half _Cutoff;
    half _See;
    half _Skin;
    half _Frays;
    float _What;
    half4 _Colour;
    half _Nets;
    half _Rim;
    half _Through;
CBUFFER_END

float4 _ThinPlace; // where it is, and how far the other town reaches from there
float4 _ThinEdge;  // the town outside the hole (0 while the game is not running), how ragged the edge is, how bright, how much of the night is here

float Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float Noise(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                     lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                     lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

#if defined(DRAWDOWN_PHONE)
// A phone looks patches up in a small picture that repeats (PhoneSetup.cs draws it). A computer works them out for every dot.
TEXTURE2D(_PhoneNoise);

/// Red and green: like Noise(), two different ones. Blue and alpha: two more, with finer ones in them. "at" is measured as for Noise().
half4 Patches(float2 at) { return SAMPLE_TEXTURE2D(_PhoneNoise, sampler_TrilinearRepeat, at / 32.0); }
/// The same where not every dot asks, or where there are no dots yet.
half4 PatchesHere(float2 at) { return SAMPLE_TEXTURE2D_LOD(_PhoneNoise, sampler_LinearRepeat, at / 32.0, 0); }
#endif

/// Metres inside the hole; less than nothing outside it. The edge is torn like the edge of a sheet of water.
float InsideBy(float3 positionWS)
{
    float away = _ThinPlace.w - distance(positionWS.xz, _ThinPlace.xz);
    if (abs(away) > _ThinEdge.y + 2.0) return away;
    #if defined(DRAWDOWN_PHONE)
        float torn = PatchesHere(positionWS.xz * 0.6 + positionWS.y * 0.3).b * 0.75 + PatchesHere(positionWS.zx * 1.4 - positionWS.y * 0.7).r * 0.25;
    #else
        float torn = Noise(positionWS * float3(0.55, 0.3, 0.55)) * 0.62 + Noise(positionWS * float3(2.1, 0.8, 2.1) + 7.3) * 0.28 + Noise(positionWS * 7.0) * 0.10;
    #endif
    return away + (torn * 2.0 - 1.0) * _ThinEdge.y;
}

float TownInside() { return _ThinEdge.x > 1.5 ? PELL_LAKE : LOW_TOWN; }

/// Throws away what is not in this town here, and returns how many metres it is to the edge.
float KeepToItsTown(float3 positionWS)
{
    #if defined(DRAWDOWN_WHOLE)
        return 1000.0; // for a phone, where nothing has to be cut (Crossing.cs). It draws faster what never throws a dot away
    #else
        if (_ThinEdge.x < 0.5) return 1000.0;
        float inside = InsideBy(positionWS);
        if (_World > 0.5) clip((abs(_World - TownInside()) < 0.5) == (inside > 0.0) ? 1.0 : -1.0);
        return abs(inside);
    #endif
}

/// The light along the edge: green where the old town is coming, amber where it is home. It breaks up like foam.
half3 EdgeLight(float metres, float3 positionWS)
{
    if (metres > 50.0) return 0;
    half3 colour = TownInside() > 1.5 ? half3(0.16, 1.0, 0.5) : half3(1.0, 0.5, 0.17);
    float wide = 0.02 + 0.09 * _ThinEdge.y;
    #if defined(DRAWDOWN_PHONE)
        half broken = smoothstep(0.25, 0.75, PatchesHere(positionWS.xz * 5.3 + positionWS.y * 4.1).a);
    #else
        half broken = smoothstep(0.25, 0.75, Noise(positionWS * 5.3 + 2.0) * 0.6 + Noise(positionWS * 17.0) * 0.4);
    #endif
    return colour * _ThinEdge.z * (1.6 * broken * exp(-metres / wide) + 0.16 * exp(-metres / (wide * 6.0)));
}
/// One maple is still gold when the next is red. "own" is the tree's own number.
half3 MapleTurns(half own) { return own < 0.5 ? lerp(half3(1.12, 0.98, 0.62), half3(1.16, 0.86, 0.55), own * 2.0) : lerp(half3(1.10, 0.68, 0.48), half3(0.98, 0.50, 0.42), own * 2.0 - 1.0); }
#endif

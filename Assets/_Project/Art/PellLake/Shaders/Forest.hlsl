// Every plant in the forest: one material, one stack of pictures. The vertex alpha says which picture.
#ifndef DRAWDOWN_FOREST
#define DRAWDOWN_FOREST
#include "TwoTowns.hlsl"

TEXTURE2D_ARRAY(_ForestColour);
SAMPLER(sampler_ForestColour);
TEXTURE2D_ARRAY(_ForestBumps);
float4 _Fade;      // metres: comes in from x to y, goes from z to w. All nothing when it never fades.
float _Own;        // a number of its own for a plant that moves about; for all others it follows from where they stand
float _PictureOf;  // while its picture is taken for the distance: 1 for colour, 2 for bumps

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    half4 colour : COLOR;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    nointerpolation half layer : TEXCOORD3;
    half2 light : TEXCOORD4;            // soft shadow, fog
    #if defined(DRAWDOWN_PHONE)
    half4 air : TEXCOORD6;
    #endif
    nointerpolation float4 root : TEXCOORD5; // where it stands, and a number of its own
};

#ifdef DRAWDOWN_SHADOWS
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float3 _LightPosition;
#endif

/// Leaves and needles let light through and are cut out finely. Stones, bark and dead wood are not.
bool IsLeaf(half layer) { return layer > 0.5 && layer < 6.5 || layer > 11.5; }

float3 Wind(float3 positionWS, float3 root, half sway, half rhythm)
{
    float t = _Time.y;
    #if defined(DRAWDOWN_PHONE)
        float gust = 0.35 + 0.65 * smoothstep(0.3, 0.8, PatchesHere(root.xz * 0.03 + t * 0.12).r);
    #else
        float gust = 0.35 + 0.65 * smoothstep(0.3, 0.8, Noise(float3(root.xz * 0.03 + t * 0.12, 1.0)));
    #endif
    float slow = sin(t * 0.9 + root.x * 0.13 + root.z * 0.17), quick = sin(t * (2.6 + rhythm) + rhythm * 6.28 + positionWS.y * 0.4);
    return float3(slow * 0.10 + quick * 0.05, quick * 0.03, slow * 0.04 + quick * 0.04) * sway * gust;
}

Varyings Vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    if (_PictureOf < 0.5) output.positionWS += Wind(output.positionWS, root, input.colour.g, input.colour.b);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = input.uv;
    output.layer = round(input.colour.a * 15.0);
    output.root = float4(root, _Own > 0.0 ? _Own : frac(sin(dot(root.xz, float2(12.9898, 78.233))) * 43758.5453));
    #ifdef DRAWDOWN_SHADOWS
        #if _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 direction = normalize(_LightPosition - output.positionWS);
        #else
            float3 direction = _LightDirection;
        #endif
        output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, direction)));
    #else
        output.positionCS = TransformWorldToHClip(output.positionWS);
    #endif
    output.light = half2(input.colour.r, ComputeFogFactor(output.positionCS.z));
    #if defined(DRAWDOWN_PHONE)
        output.air = PhoneAir(output.positionWS, output.positionCS.w);
    #endif
    return output;
}

/// One version of a plant goes in a grain of dots while the next one comes in through the gaps.
void FadeByDistance(float3 root, float2 pixel)
{
    if (_Fade.w <= 0.0) return;
    float away = distance(root.xz, _WorldSpaceCameraPos.xz);
    float grain = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
    float comes = saturate((away - _Fade.x) / (_Fade.y - _Fade.x)), goes = saturate((away - _Fade.z) / (_Fade.w - _Fade.z));
    clip(min(grain - (1.0 - comes), 1.0 - goes - grain) + 0.0005);
}

/// The colour, with alpha ready to be cut. Far away thin leaves would vanish between the pixels, so they get a little fatter.
half4 Leaf(Varyings input)
{
    half4 colour = SAMPLE_TEXTURE2D_ARRAY(_ForestColour, sampler_ForestColour, input.uv, input.layer);
    if (!IsLeaf(input.layer)) return half4(colour.rgb, 1.0);
    // Worked out by hand: Metal refuses the built-in question for a stack of pictures.
    float2 dx = ddx(input.uv) * 1024.0, dy = ddy(input.uv) * 1024.0;
    float level = max(0.0, 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8)));
    colour.a *= 1.0 + level * 0.28;
    colour.a = (colour.a - 0.38) / max(fwidth(colour.a), 0.0001) + 0.5;
    return colour;
}
#endif

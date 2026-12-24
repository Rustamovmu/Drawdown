// Shadows and depth, cut along the same edge as the picture.
#ifndef DRAWDOWN_TWO_TOWNS_PASSES
#define DRAWDOWN_TWO_TOWNS_PASSES
#include "TwoTowns.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
};

#ifdef DRAWDOWN_SHADOWS
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float3 _LightPosition;
#endif

Varyings Vert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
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
    return output;
}

half4 Frag(Varyings input) : SV_Target
{
    KeepToItsTown(input.positionWS);
    #if defined(DRAWDOWN_SHADOWS)
        return 0;
    #elif defined(DRAWDOWN_NORMALS)
        return half4(NormalizeNormalPerPixel(input.normalWS), 0);
    #else
        return input.positionCS.z;
    #endif
}
#endif

// Light that comes from behind: through cloth, and as a thin edge round a body. Include it after Lighting.hlsl.
#ifndef DRAWDOWN_AROUND
#define DRAWDOWN_AROUND

/// What falls on the far side of a sheet of cloth and comes out on this one. The number of lamps does not matter, only where they are.
half3 ThroughCloth(InputData inputData, half3 albedo)
{
    half3 back = -inputData.normalWS, all = SampleSH(back) * 0.4;
    float3 behind = inputData.positionWS + back * 0.07; // not in the shade of the cloth itself
    Light sun = GetMainLight(TransformWorldToShadowCoord(behind));
    all += sun.color * sun.shadowAttenuation * saturate(dot(back, sun.direction));
    #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light lamp = GetAdditionalLight(lightIndex, behind, half4(1, 1, 1, 1));
            all += lamp.color * lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(back, lamp.direction) * 0.8 + 0.2);
        LIGHT_LOOP_END
    #endif
    return all * albedo * lerp(1.0, albedo / max(max(albedo.r, max(albedo.g, albedo.b)), 0.001), 0.6); // twice through the dye
}

/// Something dark in front of something lighter has a thin bright line round it: from the sky behind it, a lamp, the low sun.
half3 LightAround(InputData inputData)
{
    half3 view = inputData.viewDirectionWS;
    half edge = pow(1.0 - saturate(dot(inputData.normalWS, view)), 3.5);
    half3 all = SampleSH(normalize(half3(-view.x, 0.45, -view.z))) * 0.55;
    Light sun = GetMainLight(inputData.shadowCoord);
    all += sun.color * sun.shadowAttenuation * saturate(dot(-view, sun.direction) * 0.75 + 0.1);
    #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
            all += lamp.color * lamp.distanceAttenuation * saturate(dot(-view, lamp.direction) * 0.8 + 0.1);
        LIGHT_LOOP_END
    #endif
    return all * edge;
}
#endif

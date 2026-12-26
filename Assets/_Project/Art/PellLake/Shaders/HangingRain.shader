// Rain that stopped falling at eight minutes to midnight. Each drop stays where it is in the street; only Wren can move it.
Shader "Drawdown/HangingRain"
{
    Properties
    {
        _Box ("Room the drops fill (nothing: they stay where the mesh is)", Vector) = (26, 9, 26, 0)
        _Water ("Colour", Color) = (0.75, 0.95, 0.9, 1)
        _Clear ("How little of it there is", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Box;
                half4 _Water;
                half _Clear;
            CBUFFER_END
            float4 _ThinPlace;
            float4 _ThinEdge;
            float4 _WrenAt;

            struct Attributes
            {
                float4 positionOS : POSITION;   // of this corner, measured from the middle of its drop
                float3 normalOS : NORMAL;
                float3 drop : TEXCOORD0;        // where the drop hangs: 0 to 1 across the box, or metres when there is none
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half2 fogAndFade : TEXCOORD2;
                #if defined(DRAWDOWN_PHONE)
                half4 lit : TEXCOORD3;
                #endif
            };

            // Water shows what is behind it, so a drop lights up most when the lamp is on its far side.
            half3 Shines(InputData inputData, half3 normal, half3 view)
            {
                half3 light = SampleSH(normal) * 0.9;
                Light sun = GetMainLight();
                light += sun.color * (0.25 + 0.75 * pow(saturate(dot(view, -sun.direction)), 4.0)) * 0.35;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS);
                        light += min(lamp.color * (lamp.distanceAttenuation * (0.35 + 1.4 * pow(saturate(dot(view, -lamp.direction)), 3.0) + 0.5 * saturate(dot(normal, lamp.direction)))), 2000.0); // no more than a phone can count (Phone.hlsl)
                    LIGHT_LOOP_END
                #endif
                return light * (0.35 + 0.65 * pow(1.0 - saturate(dot(normal, view)), 2.0));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                float3 centre;
                half fade = 1.0;
                if (_Box.x > 0.0)
                {
                    // The same drops are used again and again, always the ones around the camera.
                    float3 room = _Box.xyz, eye = _WorldSpaceCameraPos;
                    centre = input.drop * room + room * round((eye - input.drop * room) / room);
                    float3 out_ = abs(centre - eye) / (room * 0.5);
                    fade = saturate((1.0 - max(out_.x, max(out_.y, out_.z))) * 5.0) * smoothstep(0.9, 2.2, distance(centre, eye));
                }
                else centre = TransformObjectToWorld(input.drop);

                float inside = _ThinPlace.w - distance(centre.xz, _ThinPlace.xz);
                bool lowTown = _ThinEdge.x > 1.5 ? inside < 0.0 : inside > 0.0;
                if (_ThinEdge.x < 0.5 || !lowTown) fade = 0.0;

                // She leaves a hollow in it the shape of herself.
                float3 body = float3(_WrenAt.x, clamp(centre.y, _WrenAt.y + 0.3, _WrenAt.y + 1.5), _WrenAt.z), away = centre - body;
                centre += normalize(away + 0.0001) * max(0.0, 0.62 - length(away)) * _WrenAt.w;

                output.positionWS = centre + input.positionOS.xyz * step(0.01, fade);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = input.normalOS;
                output.fogAndFade = half2(ComputeFogFactor(output.positionCS.z), fade);
                #if defined(DRAWDOWN_PHONE)
                    // A drop is a few dots wide. It is enough to ask at its corners.
                    InputData inputData = (InputData)0;
                    inputData.positionWS = output.positionWS;
                    float4 screen = ComputeScreenPos(output.positionCS);
                    inputData.normalizedScreenSpaceUV = saturate(screen.xy / max(screen.w, 0.001));
                    half3 colour = fade > 0.0 ? _Water.rgb * Shines(inputData, input.normalOS, GetWorldSpaceNormalizeViewDir(output.positionWS)) : 0.0;
                    output.lit = half4(MixFog(colour, output.fogAndFade.x), _Clear) * fade;
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(DRAWDOWN_PHONE)
                    return input.lit;
                #else
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    half3 colour = _Water.rgb * Shines(inputData, normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS));
                    return half4(MixFog(colour, input.fogAndFade.x), _Clear) * input.fogAndFade.y;
                #endif
            }
            ENDHLSL
        }
    }
}

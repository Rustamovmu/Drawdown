// The lake at night. The two pictures of waves are from NVJOB Water Shaders V2 (MIT, Nicholas Veselov);
// how they are laid over each other follows that shader, everything else is written for this game.
Shader "Drawdown/Lake"
{
    Properties
    {
        [NoScaleOffset] _WavesMap ("Waves", 2D) = "bump" {}
        [NoScaleOffset] _RipplesMap ("Ripples", 2D) = "bump" {}
        _Tint ("Shallow", Color) = (0.055, 0.075, 0.055, 1)
        _LowTint ("Deep", Color) = (0.004, 0.009, 0.009, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.93
        _Bumps ("How rough", Range(0, 2)) = 0.55
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Belongs to", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Assets/_Project/Art/PellLake/Shaders/TwoTowns.hlsl"

            TEXTURE2D(_WavesMap);
            SAMPLER(sampler_WavesMap);
            TEXTURE2D(_RipplesMap);
            SAMPLER(sampler_RipplesMap);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            /// Long waves one way, short ones another, and the finest ones taken away again, so that no two places look alike.
            half3 Waves(float2 at, float away)
            {
                float t = _Time.y;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_WavesMap, sampler_WavesMap, at * 0.052 + t * float2(0.0065, 0.0042)));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_RipplesMap, sampler_RipplesMap, at * 0.147 + t * float2(-0.012, 0.0095)));
                half3 c = UnpackNormal(SAMPLE_TEXTURE2D(_RipplesMap, sampler_RipplesMap, at.yx * 0.61 + t * float2(0.021, -0.017)));
                half near = saturate(1.0 - away / 45.0);
                half gusts = 0.45 + 0.8 * Noise(float3(at * 0.035 + t * 0.03, 3.0));
                half2 slope = (a.xy + b.xy * 0.8 + c.xy * 0.45 * near) * gusts * _Bumps * lerp(0.35, 1.0, saturate(30.0 / (away + 1.0)));
                return normalize(half3(slope.x, 1.6, slope.y));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view);
                view /= away;
                half3 normal = Waves(input.positionWS.xz, away);
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float here = LinearEyeDepth(input.positionCS.z, _ZBufferParams);

                // What lies under it, bent by the waves, but never something that stands in front of it.
                float through = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - here;
                float2 bent = screen + normal.xz * 0.045 * saturate(through) * saturate(9.0 / here);
                float behind = LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams) - here;
                if (behind < 0.0)
                {
                    bent = screen;
                    behind = through;
                }
                behind = max(behind, 0.0);
                float deep = through * abs(view.y); // straight down
                half3 clear = exp(-behind * half3(0.95, 0.60, 0.72));
                half thick = 1.0 - exp(-behind * 0.55);
                half3 below = SampleSceneColor(bent) * clear;

                half3 night = SampleSH(half3(0, 1, 0));
                half3 body = lerp(_Tint.rgb, _LowTint.rgb, thick) * night * thick;

                // What it mirrors, and every light on every wave.
                half facing = saturate(dot(normal, view));
                half mirror = 0.02 + 0.98 * pow(1.0 - facing, 5.0);
                half3 bounced = reflect(-view, normal);
                bounced.y = abs(bounced.y);
                half3 sky = GlossyEnvironmentReflection(bounced, input.positionWS, 0.12, 1.0, screen);

                InputData inputData = (InputData)0; // the loop over the lights asks for this one by name
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screen;
                half3 shine = 0;
                half gloss = exp2(10.0 * _Smoothness + 1.0);
                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 between = normalize(moon.direction + view);
                shine += moon.color * moon.shadowAttenuation * pow(saturate(dot(normal, between)), gloss * 0.35) * 2.2;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light lamp = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                        half reaches = lamp.distanceAttenuation;
                        between = normalize(lamp.direction + view);
                        // A lamp over water is a long streak towards whoever looks, not a spot.
                        half3 across = normal;
                        across.xz *= 0.45;
                        shine += lamp.color * reaches * (pow(saturate(dot(normalize(across), between)), gloss * 0.12) * 1.4);
                        body += lamp.color * reaches * (0.3 + 0.7 * abs(lamp.direction.y)) * _Tint.rgb * 0.35 * thick;
                    LIGHT_LOOP_END
                #endif

                half3 colour = (below + body) * (1.0 - mirror) + sky * mirror + shine;
                // A thin rim of dirty foam where it touches something.
                half rim = saturate(1.0 - deep / 0.16) * smoothstep(0.35, 0.75, Noise(input.positionWS * 6.0 + _Time.y * 0.25));
                colour += rim * night * 0.35;
                colour = MixFog(colour, InitializeInputDataFog(float4(input.positionWS, 1), input.fog));
                // It ends where the ground comes up through it, and never along a straight line.
                half wet = smoothstep(0.0, 0.1, deep - 0.035 * Noise(input.positionWS * 2.3 + _Time.y * 0.12));
                colour = lerp(SampleSceneColor(screen), colour, wet);
                colour += EdgeLight(edge, input.positionWS);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}

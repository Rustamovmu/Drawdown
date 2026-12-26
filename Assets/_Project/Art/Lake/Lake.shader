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
        [NoScaleOffset] _NetsMap ("Nets of light on the bottom", 2DArray) = "" {}
        _Nets ("How strong they are", Range(0, 2)) = 1
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Belongs to", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha // a computer puts what lies under the water in by itself, and leaves nothing for this
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Assets/_Project/Art/PellLake/Shaders/TwoTowns.hlsl"
            #include "Assets/_Project/Art/PellLake/Shaders/Mirror.hlsl"

            TEXTURE2D(_WavesMap);
            SAMPLER(sampler_WavesMap);
            TEXTURE2D(_RipplesMap);
            SAMPLER(sampler_RipplesMap);
            TEXTURE2D_ARRAY(_NetsMap);
            SAMPLER(sampler_NetsMap);

            #if defined(DRAWDOWN_PHONE)
            #include "Assets/_Project/Art/PellLake/Shaders/Phone.hlsl"

            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float ground : TEXCOORD1; // how high the ground is here. Lake.cs has asked for it, because a phone has no picture of the depth
                nointerpolation float4 eye : TEXCOORD2;
            };

            Seen Vert(float4 positionOS : POSITION, float2 ground : TEXCOORD0)
            {
                Seen output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.ground = ground.x;
                output.eye = AirAroundTheEye();
                return output;
            }

            half4 Frag(Seen input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view), t = _Time.y;
                view /= away;
                float2 at = input.positionWS.xz;

                half2 a = SAMPLE_TEXTURE2D(_WavesMap, sampler_WavesMap, at * 0.052 + t * float2(0.0065, 0.0042)).rg * 2.0 - 1.0;
                half2 b = SAMPLE_TEXTURE2D(_RipplesMap, sampler_RipplesMap, at * 0.147 + t * float2(-0.012, 0.0095)).rg * 2.0 - 1.0;
                half wind = 0.14 + 1.05 * smoothstep(0.38, 0.78, Patches(at * 0.03 + t * 0.03).b), foam = Patches(at * 6.0 + t * 0.25).b;
                half2 slope = (a + b) * wind * _Bumps * lerp(0.35, 1.0, saturate(30.0 / (away + 1.0)));
                half3 normal = normalize(half3(slope.x, 1.6, slope.y));

                float deep = input.positionWS.y - input.ground;      // straight down
                float behind = max(deep, 0.0) / max(abs(view.y), 0.12); // along the way one looks
                half thick = 1.0 - exp(-behind * 0.55);
                half3 night = SampleSH(half3(0, 1, 0)), body = lerp(_Tint.rgb, _LowTint.rgb, thick) * night * thick;

                half mirror = 0.02 + 0.98 * pow(1.0 - saturate(dot(normal, view)), 5.0);
                half3 bounced = reflect(-view, normal);
                bounced.y = abs(bounced.y);
                half3 sky = SkyThatWay(bounced, 0.12);
                // Round the lake stands the forest. Low over the water one sees its dark line, with a ragged edge.
                half treetops = 0.085 + 0.05 * Patches(float2(atan2(bounced.x, bounced.z) * 26.0, 3.0)).a;
                sky = lerp(night * half3(0.055, 0.060, 0.050), sky, smoothstep(treetops - 0.02, treetops + 0.02, bounced.y));
                sky = lerp(_AirColour.rgb, sky, exp(-_AirMist.x * _AirMist.y * 0.62 / max(bounced.y, 0.02))); // and the mist lies before them

                InputData inputData = (InputData)0; // the loop over the lights asks for this one by name
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half gloss = exp2(10.0 * _Smoothness + 1.0);
                Light moon = GetMainLight();
                half3 shine = moon.color * pow(saturate(dot(normal, normalize(moon.direction + view))), gloss * 0.35) * 2.2;
                #if defined(_ADDITIONAL_LIGHTS)
                    half3 across = normalize(half3(normal.x * 0.45, normal.y, normal.z * 0.45)); // a lamp over water is a long streak, not a spot
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                        float3 reaches = lamp.color * lamp.distanceAttenuation; // the lake rises up to some of them
                        shine += min(reaches * (pow(saturate(dot(across, normalize(lamp.direction + view))), gloss * 0.12) * 1.4), Dazzling);
                        body += min(reaches * ((0.3 + 0.7 * abs(lamp.direction.y)) * 0.35 * thick) * _Tint.rgb, Dazzling);
                    LIGHT_LOOP_END
                #endif

                half rim = saturate(1.0 - deep / 0.16) * smoothstep(0.35, 0.75, foam);
                half3 colour = body * (1.0 - mirror) + sky * mirror + shine + rim * night * 0.35;
                half4 air = PhoneAirOnGround(-view, away, input.positionCS.w, input.eye);
                // What lies under it is already drawn. So much of that is gone:
                half gone = 1.0 - exp(-behind * 0.75) * (1.0 - mirror);
                half wet = smoothstep(0.0, 0.1, deep - 0.035 * foam); // it ends where the ground comes up through it, and never along a straight line
                return half4((colour * air.a + air.rgb * gone) * wet + EdgeLight(edge, input.positionWS), gone * wet);
            }
            #else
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
            half3 Waves(float2 at, float away, out half wind)
            {
                float t = _Time.y;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_WavesMap, sampler_WavesMap, at * 0.052 + t * float2(0.0065, 0.0042)));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_RipplesMap, sampler_RipplesMap, at * 0.147 + t * float2(-0.012, 0.0095)));
                half3 c = UnpackNormal(SAMPLE_TEXTURE2D(_RipplesMap, sampler_RipplesMap, at.yx * 0.61 + t * float2(0.021, -0.017)));
                half near = saturate(1.0 - away / 45.0);
                // The wind comes in gusts: dark ruffled patches, and lanes between them where the lake lies like glass.
                wind = 0.14 + 1.05 * smoothstep(0.38, 0.78, Noise(float3(at * 0.03 + t * 0.03, 3.0)) * 0.7 + Noise(float3(at * 0.011 - t * 0.012, 8.0)) * 0.3);
                half2 slope = (a.xy + b.xy * 0.8 + c.xy * 0.45 * near) * wind * _Bumps * lerp(0.35, 1.0, saturate(30.0 / (away + 1.0)));
                return normalize(half3(slope.x, 1.6, slope.y));
            }

            half Net(float2 at, float lod)
            {
                // 64 pictures, 14 in a second, and each flows into the next.
                float t = frac(_Time.y * 14.0 / 64.0) * 64.0, now = floor(t);
                half a = SAMPLE_TEXTURE2D_ARRAY_LOD(_NetsMap, sampler_NetsMap, at, now, lod).r, b = SAMPLE_TEXTURE2D_ARRAY_LOD(_NetsMap, sampler_NetsMap, at, fmod(now + 1.0, 64.0), lod).r;
                return lerp(a, b, t - now) * 3.984; // 1 is plain light
            }

            /// Waves gather the light that falls on them into bright lines on the bottom.
            half Nets(float2 at, float away)
            {
                float lod = 0.7 + log2(1.0 + away * 0.14); // an evening sun is wide, and draws no hard lines
                const float2x2 turn = float2x2(0.78, -0.626, 0.626, 0.78);
                half share = smoothstep(0.35, 0.65, Noise(float3(at * 0.55, 4.0))); // two of them, so that nobody finds the pattern
                return lerp(Net(at / 2.1, lod), Net(mul(turn, at) / 1.7 + 0.37, lod), share);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view);
                view /= away;
                half wind;
                half3 normal = Waves(input.positionWS.xz, away, wind);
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
                if (_MirrorHow.x > 0.0)
                {
                    half4 shown = MirroredByWaves(input.positionWS, view, normal, 0.012 + 0.045 * wind, 25.0, wind + saturate(away / 60.0), input.positionCS.xy);
                    sky = lerp(sky, shown.rgb, shown.a);
                }

                InputData inputData = (InputData)0; // the loop over the lights asks for this one by name
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screen;
                half3 shine = 0, falls = 0; // falls: what comes straight from a lamp or the sun, down to the bottom
                half gloss = exp2(10.0 * _Smoothness + 1.0);
                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 between = normalize(moon.direction + view);
                falls += moon.color * moon.shadowAttenuation * saturate(moon.direction.y * 2.0);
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
                        falls += lamp.color * reaches * saturate(lamp.direction.y);
                        body += lamp.color * reaches * (0.3 + 0.7 * abs(lamp.direction.y)) * _Tint.rgb * 0.35 * thick;
                    LIGHT_LOOP_END
                #endif

                // Sharpest half a metre down, and gone where the light does not come from one place.
                float3 bottom = _WorldSpaceCameraPos - view * (away * (here + behind) / here);
                float down = max(input.positionWS.y - bottom.y, 0.0);
                half gathered = _Nets * smoothstep(0.02, 0.3, down) * exp(-down * 0.45) * Luminance(falls) / (Luminance(falls) + Luminance(night) + 0.0001);
                if (gathered > 0.01) below *= max(1.0 + (Nets(bottom.xz, away) - 1.0) * gathered, 0.1);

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
            #endif
            ENDHLSL
        }
    }
}

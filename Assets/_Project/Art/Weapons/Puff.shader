// What a shot leaves in the air and on a wall: smoke and dust, the flash itself, and a small dark hole. Drawn without any picture.
Shader "Drawdown/Puff"
{
    Properties
    {
        [Enum(Smoke, 0, Flash, 1, Hole, 2, Spark, 3, Mist, 4, Firefly, 5, Glow, 6)] _What ("What it is", Float) = 0
        [HDR] _Colour ("Colour", Color) = (1, 1, 1, 1)
        [HideInInspector] _Onto ("Blend", Float) = 10
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Which town", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_Onto]
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/_Project/Art/PellLake/Shaders/TwoTowns.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 colour : COLOR;
                float3 uv : TEXCOORD0; // z: a number of its own for every puff
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : COLOR;
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            float4 _MirrorHow; // y: how high the water stands

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            #if defined(DRAWDOWN_PHONE)
            float Noise(float2 p) { return PatchesHere(p).r; }
            #else
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }
            #endif

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.colour = input.colour;
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                float2 at = input.uv.xy * 2.0 - 1.0;
                float seed = input.uv.z * 37.0, away = length(at);
                half4 paint = _Colour * input.colour;
                if (_What > 5.5)
                {
                    // Mist round a lamp (Halos.cs): the closer one looks past it, the more lit air lies on the way.
                    half glow = 1.0 / (away + 0.045) - 1.0 / 1.045;
                    return half4(paint.rgb * (away < 1.0 ? glow * 0.047 : 0.0), 0);
                }
                if (_What > 4.5)
                {
                    // A small round light, and a soft ring of it in the damp air.
                    half ring = saturate(1.0 - away), core = saturate(1.0 - away * 3.2);
                    return half4(paint.rgb * (ring * ring * ring * 0.10 + core * core) * paint.a, 0);
                }
                if (_What > 3.5)
                {
                    // Thin rags of mist that stand on the water: they end where it begins, and there is nothing of them right before the eye.
                    float2 place = input.positionWS.xz * 0.16 + seed;
                    float rag = Noise(place + _Time.y * 0.05) * 0.6 + Noise(place * 2.6 - _Time.y * 0.08) * 0.4;
                    float eye = distance(input.positionWS, _WorldSpaceCameraPos);
                    #if defined(DRAWDOWN_PHONE)
                        float behind = 10.0; // a phone does not know what stands behind it. They are thin at the bottom anyway
                    #else
                        float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams) - input.positionCS.w;
                    #endif
                    half thin = saturate(1.0 - away) * saturate(behind * 0.7) * smoothstep(0.30, 0.75, rag) * smoothstep(0.0, 0.5, input.positionWS.y - _MirrorHow.y) * smoothstep(2.0, 9.0, eye) * paint.a;
                    Light low = GetMainLight();
                    half towards = pow(saturate(dot(normalize(input.positionWS - _WorldSpaceCameraPos), low.direction)), 4.0);
                    return half4(MixFog(paint.rgb * (SampleSH(half3(0, 1, 0)) + low.color * (0.10 + 0.55 * towards)), input.fog) * thin, thin);
                }
                if (_What > 2.5)
                {
                    // Small ones are a point of light. Large ones have the four thin rays of something that glints.
                    half spark = saturate(1.0 - away * 2.5);
                    half rays = saturate(1.0 - abs(at.x) - abs(at.y) * 22.0) + saturate(1.0 - abs(at.y) - abs(at.x) * 22.0);
                    return half4(paint.rgb * (spark * spark + rays * rays * 0.6) * paint.a, 0);
                }
                if (_What > 1.5)
                {
                    // Splintered round the edge, darkest in the middle.
                    float ragged = away + (Noise(at * 5.0 + seed) - 0.5) * 0.35;
                    half cover = smoothstep(0.95, 0.35, ragged) * paint.a;
                    half3 deep = lerp(half3(0.16, 0.14, 0.12), half3(0.006, 0.005, 0.005), smoothstep(0.62, 0.36, ragged)) * (SampleSH(half3(0, 1, 0)) + 0.15);
                    return half4(MixFog(deep, input.fog) * cover, cover);
                }
                if (_What > 0.5)
                {
                    // Tongues of fire, never the same number of them.
                    float turn = atan2(at.y, at.x) + seed, tongues = 4.0 + floor(input.uv.z * 3.99);
                    float tongue = pow(abs(cos(turn * tongues * 0.5)), 3.0) * 0.55 + Noise(float2(turn * 3.0, seed)) * 0.30 + 0.16;
                    half fire = saturate(1.0 - away / tongue);
                    half glow = saturate(1.0 - away * 1.6), core = saturate(1.0 - away * 3.4);
                    return half4(paint.rgb * (fire * fire * 0.08 + glow * glow * 0.26 + core * core * 1.3) * paint.a, 0);
                }
                float2 where = at * 1.5 + seed;
                float cloud = Noise(where) * 0.55 + Noise(where * 2.3 + 11.0) * 0.30 + Noise(where * 5.1 + 3.0) * 0.15;
                half thick = smoothstep(1.0, 0.15, away + (cloud - 0.5) * 0.9) * smoothstep(0.18, 0.72, cloud + 0.25) * paint.a;
                Light sun = GetMainLight();
                half3 lit = SampleSH(half3(0, 1, 0)) + sun.color * 0.22 * (0.6 + cloud * 0.8);
                return half4(MixFog(paint.rgb * lit, input.fog) * thick, thick);
            }
            ENDHLSL
        }
    }
}

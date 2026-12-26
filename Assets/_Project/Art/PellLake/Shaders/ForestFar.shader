// A tree so far away that a picture of it is enough. The picture is the one of eight that was taken from this side.
Shader "Drawdown/ForestFar"
{
    Properties
    {
        [NoScaleOffset] _Pictures ("Pictures", 2D) = "white" {}
        [NoScaleOffset] _PictureBumps ("Bumps and soft shadow", 2D) = "bump" {}
        _Sheet ("Pictures across and down", Vector) = (8, 6, 0, 0)
        _Maples ("The first row that is a maple", Float) = 99
        _World ("Town", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "TwoTowns.hlsl"
        TEXTURE2D(_Pictures);
        SAMPLER(sampler_Pictures);
        TEXTURE2D(_PictureBumps);
        float4 _Fade, _Sheet;
        float _Maples;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float2 uv : TEXCOORD1;
            half fog : TEXCOORD2;
            nointerpolation float4 root : TEXCOORD3;
            nointerpolation half3 right : TEXCOORD4;
            #if defined(DRAWDOWN_PHONE)
            half4 air : TEXCOORD5;
            #endif
        };

        #if defined(DRAWDOWN_PHONE)
        #include "Phone.hlsl"
        #endif

        float3 Root() { return float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); }

        /// The card, turned towards whoever looks at it: she, or for its shadow the light.
        Varyings Stand(Attributes input, float2 to)
        {
            Varyings output = (Varyings)0;
            // Forest.cs puts the size, the turn and the row where a model would have its shape.
            float4x4 m = UNITY_MATRIX_M;
            float3 root = Root();
            float2 size = float2(m._m00, m._m11);
            float turn = m._m02, row = m._m12;
            to = normalize(to + 1e-4);
            float side = round(frac((atan2(to.x, to.y) - turn) / TWO_PI) * _Sheet.x);
            side = side >= _Sheet.x ? 0.0 : side;
            float3 right = float3(-to.y, 0, to.x);
            output.positionWS = root + right * ((input.uv.x - 0.5) * size.x) + float3(0, input.uv.y * size.y, 0);
            output.uv = float2((side + input.uv.x) / _Sheet.x, 1.0 - (row + 1.0 - input.uv.y) / _Sheet.y);
            output.root = float4(root, frac(sin(dot(root.xz, float2(12.9898, 78.233))) * 43758.5453));
            output.right = right;
            return output;
        }

        Varyings Vert(Attributes input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            Varyings output = Stand(input, _WorldSpaceCameraPos.xz - Root().xz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.fog = ComputeFogFactor(output.positionCS.z);
            #if defined(DRAWDOWN_PHONE)
                output.air = PhoneAir(output.positionWS, output.positionCS.w);
            #endif
            return output;
        }

        half4 Seen(Varyings input)
        {
            KeepToItsTown(input.positionWS);
            float away = distance(input.root.xz, _WorldSpaceCameraPos.xz);
            float grain = frac(52.9829189 * frac(dot(floor(input.positionCS.xy), float2(0.06711056, 0.00583715))));
            clip(grain - (1.0 - saturate((away - _Fade.x) / max(_Fade.y - _Fade.x, 0.001))) + 0.0005);
            half4 colour = SAMPLE_TEXTURE2D(_Pictures, sampler_Pictures, input.uv);
            float2 dx = ddx(input.uv) * _Sheet.x * 256.0, dy = ddy(input.uv) * _Sheet.y * 512.0;
            float level = max(0.0, 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8)));
            colour.a *= 1.0 + level * 0.22;
            colour.a = (colour.a - 0.36) / max(fwidth(colour.a), 0.0001) + 0.5;
            clip(colour.a - 0.02);
            return colour;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ DRAWDOWN_PHONE
            half4 Frag(Varyings input) : SV_Target
            {
                half4 colour = Seen(input);
                half3 bumps = SAMPLE_TEXTURE2D(_PictureBumps, sampler_Pictures, input.uv).rgb;
                half2 flat = bumps.rg * 2.0 - 1.0;
                half3 facing = cross(input.right, half3(0, 1, 0));
                half3 normal = normalize(input.right * flat.x + half3(0, 1, 0) * flat.y + facing * sqrt(saturate(1.0 - dot(flat, flat))));
                bool maple = (1.0 - input.uv.y) * _Sheet.y > _Maples;
                half3 albedo = colour.rgb * (maple ? MapleTurns(input.root.w) : lerp(half3(0.80, 0.86, 0.74), half3(1.12, 1.0, 0.74), input.root.w)) * 0.92;
                Light sun = GetMainLight();
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Deep in a forest most of the sun has already been caught by the next tree.
                half caught = lerp(0.30, 1.0, smoothstep(0.35, 1.0, frac(input.uv.y * _Sheet.y)));
                half through = pow(saturate(dot(-view, sun.direction)), 3.0) * 0.5;
                half3 light = SampleSH(normal) * lerp(1.15, 1.45, bumps.b) + sun.color * caught * bumps.b * (saturate(dot(normal, sun.direction)) + through);
                #if defined(DRAWDOWN_PHONE)
                    half3 lit = albedo * light * input.air.a + input.air.rgb;
                #else
                    half3 lit = MixFog(albedo * light, InitializeInputDataFog(float4(input.positionWS, 1), input.fog));
                #endif
                return half4(lit, saturate(colour.a));
            }
            ENDHLSL
        }

        Pass
        {
            // For the light a tree twenty metres away is as good as its picture.
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;

            Varyings Cast(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 light = _LightPosition - Root();
                #else
                    float3 light = _LightDirection;
                #endif
                Varyings output = Stand(input, light.xz);
                float3 facing = normalize(float3(light.x, 0, light.z));
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, facing, normalize(light))));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target { clip(Seen(input).a - 0.5); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings input) : SV_Target { clip(Seen(input).a - 0.5); return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings input) : SV_Target { clip(Seen(input).a - 0.5); return half4(cross(input.right, half3(0, 1, 0)), 0); }
            ENDHLSL
        }
    }
}

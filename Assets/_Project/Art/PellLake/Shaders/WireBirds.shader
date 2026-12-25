// The birds on the wires, all of them in one go. Their wings beat here: how far out on a wing a point is, is written into its second coordinate.
Shader "Drawdown/WireBirds"
{
    Properties
    {
        _Tint ("Feathers", Color) = (0.030, 0.034, 0.042, 1)
        _Colour ("Shimmer", Color) = (0.10, 0.16, 0.20, 1)
        _Brush ("Metres from the middle to a wing tip", Range(0, 1)) = 0.19
        _BrushScale ("How fast the wings beat", Float) = 1
        _World ("Town", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "TwoTowns.hlsl"

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half2 shade : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            float4x4 m = UNITY_MATRIX_M;
            float size = length(float3(m._m00, m._m10, m._m20)); // no two are the same size, so none beats in time with another
            float3 at = input.positionOS.xyz;
            float beat = _Time.y * _BrushScale * lerp(52.0, 70.0, frac(size * 91.7)) + size * 400.0;
            float up = sin(beat) * 0.95 + 0.15;
            float out_ = input.uv.y * _Brush;
            at.y += out_ * sin(up);
            at.x -= sign(at.x) * out_ * (1.0 - cos(up));
            output.positionWS = TransformObjectToWorld(at);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.shade = half2(input.uv.x, ComputeFogFactor(output.positionCS.z));
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                half3 normal = normalize(input.normalWS), view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half3 albedo = _Tint.rgb * lerp(0.6, 1.9, input.shade.x);
                half3 light = SampleSH(normal) + sun.color * saturate(dot(normal, sun.direction));
                half edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
                half3 lit = albedo * light + _Colour.rgb * edge * SampleSH(reflect(-view, normal)) * 0.6;
                return half4(MixFog(lit, InitializeInputDataFog(float4(input.positionWS, 1), input.shade.y)), 1);
            }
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
            half4 Frag(Varyings input) : SV_Target { KeepToItsTown(input.positionWS); return input.positionCS.z; }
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
            half4 Frag(Varyings input) : SV_Target { KeepToItsTown(input.positionWS); return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
    }
}

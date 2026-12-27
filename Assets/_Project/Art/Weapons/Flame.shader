// A flame: one picture after another out of a sheet of them, added to what lies behind it.
Shader "Drawdown/Flame"
{
    Properties
    {
        _Sheet ("All its pictures", 2D) = "black" {}
        [HDR] _Colour ("Colour", Color) = (1, 1, 1, 1)
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Which town", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_Project/Art/PellLake/Shaders/TwoTowns.hlsl"

            TEXTURE2D(_Sheet);
            SAMPLER(sampler_Sheet);

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 colour : COLOR;
                float4 uv : TEXCOORD0;    // this picture and the next one
                float blend : TEXCOORD1;  // and how much there is of the next one already
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : COLOR;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half2 fogAndBlend : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.colour = input.colour;
                output.uv = input.uv;
                output.fogAndBlend = half2(ComputeFogFactor(output.positionCS.z), input.blend);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                half3 fire = lerp(SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, input.uv.xy).rgb, SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, input.uv.zw).rgb, input.fogAndBlend.y);
                return half4(MixFogColor(fire * fire * _Colour.rgb * input.colour.rgb * input.colour.a, half3(0, 0, 0), input.fogAndBlend.x), 0);
            }
            ENDHLSL
        }
    }
}

// The dark under a car, or round somebody's shoes, where the light of the sky does not reach.
Shader "Drawdown/Shade"
{
    Properties
    {
        _Tint ("How dark in the middle", Color) = (0, 0, 0, 0.8)
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Belongs to", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+480" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TwoTowns.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 at : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                // The road is never quite flat, so it is drawn as if it were a hand nearer to whoever looks.
                float3 nearer = output.positionWS + normalize(_WorldSpaceCameraPos - output.positionWS) * 0.10;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                float4 depth = TransformWorldToHClip(nearer);
                output.positionCS.z = depth.z / depth.w * output.positionCS.w;
                output.at = uv * 2.0 - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                // Soft all round, like the shade of a box standing low over the ground.
                float2 in_ = saturate((1.0 - abs(input.at)) * float2(2.1, 3.6));
                in_ = in_ * in_ * (3.0 - 2.0 * in_);
                half dark = in_.x * in_.y * _Tint.a;
                return half4(lerp(half3(1, 1, 1), _Tint.rgb, dark), 1);
            }
            ENDHLSL
        }
    }
}

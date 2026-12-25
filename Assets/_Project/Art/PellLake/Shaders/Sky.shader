// The evening over Pell Lake, photographed; it goes out as Low Town comes. Some nights there is a moon instead, and later the same photo stands in the east. Near the ground it melts into the mist.
Shader "Drawdown/Sky"
{
    Properties
    {
        [NoScaleOffset] _Evening ("Evening sky, all the way round", 2D) = "grey" {}
        _Turn ("Where the photo starts, in turns", Range(0, 1)) = 0
        _Bright ("Brightness", Float) = 0.5
        [NoScaleOffset] _Night ("Night sky, all the way round", 2D) = "black" {}
        _NightTurn ("Where the night photo starts, in turns", Range(0, 1)) = 0
        _NightBright ("Brightness by night", Float) = 0.1
        _Colourful ("Colour", Range(0, 1)) = 0.75
        _Mist ("How high the mist reaches", Range(0.01, 1)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Evening);
            SAMPLER(sampler_Evening);
            TEXTURE2D(_Night);
            CBUFFER_START(UnityPerMaterial)
                float _Turn, _Bright, _NightTurn, _NightBright, _Colourful, _Mist;
            CBUFFER_END
            float _LowTownShare, _NightShare, _DawnTurn;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 way : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.way = positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 way = normalize(input.way);
                float2 at = float2(atan2(way.x, way.z) / TWO_PI, asin(clamp(max(way.y, 0.004), -1.0, 1.0)) / PI + 0.5);
                half3 sky = 0; // no seam where a photo meets itself: neither has smaller copies
                if (_NightShare < 1.0) sky = min(SAMPLE_TEXTURE2D_LOD(_Evening, sampler_Evening, at + float2(_Turn + _DawnTurn, 0), 0).rgb, 14.0) * _Bright;
                if (_NightShare > 0.0) sky = lerp(sky, min(SAMPLE_TEXTURE2D_LOD(_Night, sampler_Evening, at + float2(_NightTurn, 0), 0).rgb * _NightBright, 14.0), _NightShare);
                half strong = max(max(sky.r, sky.g), max(sky.b, 0.001));
                sky *= (strong < 0.42 ? strong : 0.42 + 0.75 * (1.0 - exp(-(strong - 0.42) / 1.9))) / strong; // the way an eye takes a bright sky: colour stays, glare does not spread
                sky = lerp(Luminance(sky).xxx, sky, _Colourful);
                half mist = exp(-max(way.y, 0.0) / _Mist);
                half glare = saturate(Luminance(sky) - 0.6) * 0.8; // the sun still burns through
                sky = lerp(sky, unity_FogColor.rgb, saturate(mist - glare));
                return half4(lerp(sky, unity_FogColor.rgb, _LowTownShare), 1);
            }
            ENDHLSL
        }
    }
}

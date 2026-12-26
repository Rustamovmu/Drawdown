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
            #pragma multi_compile_fragment _ DRAWDOWN_PHONE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Evening);
            SAMPLER(sampler_Evening);
            TEXTURE2D(_Night);
            half4 _Evening_HDR, _Night_HDR; // how a phone has packed them. A computer has not
            CBUFFER_START(UnityPerMaterial)
                float _Turn, _Bright, _NightTurn, _NightBright, _Colourful, _Mist;
            CBUFFER_END
            float _LowTownShare, _NightShare, _DawnTurn;
            float4 _AirHaze, _AirMist, _AirColour; // Air.cs says what these are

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

            /// A phone keeps in a fourth number how bright a dot is.
            half3 Unpacked(half4 seen, half4 how) { return seen.rgb * (how.x * pow(max(how.w * (seen.a - 1.0) + 1.0, 0.0), how.y)); }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 way = normalize(input.way);
                float2 at = float2(atan2(way.x, way.z) / TWO_PI, asin(clamp(max(way.y, 0.004), -1.0, 1.0)) / PI + 0.5);
                half3 sky = 0; // no seam where a photo meets itself: neither has smaller copies
                if (_NightShare < 1.0) sky = min(Unpacked(SAMPLE_TEXTURE2D_LOD(_Evening, sampler_Evening, at + float2(_Turn + _DawnTurn, 0), 0), _Evening_HDR), 14.0) * _Bright;
                if (_NightShare > 0.0) sky = lerp(sky, min(Unpacked(SAMPLE_TEXTURE2D_LOD(_Night, sampler_Evening, at + float2(_NightTurn, 0), 0), _Night_HDR) * _NightBright, 14.0), _NightShare);
                half strong = max(max(sky.r, sky.g), max(sky.b, 0.001));
                sky *= (strong < 0.42 ? strong : 0.42 + 0.75 * (1.0 - exp(-(strong - 0.42) / 1.9))) / strong; // the way an eye takes a bright sky: colour stays, glare does not spread
                sky = lerp(Luminance(sky).xxx, sky, _Colourful);
                half mist = exp(-max(way.y, 0.0) / _Mist);
                half glare = saturate(Luminance(sky) - 0.6) * 0.8; // the sun still burns through
                sky = lerp(sky, unity_FogColor.rgb, saturate(mist - glare));
                sky = lerp(sky, unity_FogColor.rgb, _LowTownShare);
                #if defined(DRAWDOWN_PHONE)
                    // The haze before it. A computer draws that afterwards, over everything.
                    float climbs = max(way.y, 0.01), end = 90.0 * climbs;
                    half clear = exp(-_AirHaze.x / max(_AirHaze.y, 0.001) * (1.0 - exp(-end * _AirHaze.y)) / climbs);
                    float towards = dot(way, _MainLightPosition.xyz), wide = 1.3025 - 1.1 * towards;
                    half3 lit = _AirColour.rgb + _MainLightColor.rgb * (0.016 * (1.0 + towards * towards) / (wide * sqrt(wide))); // as in Phone.hlsl
                    sky = lerp(lit, sky, clear);
                #endif
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}

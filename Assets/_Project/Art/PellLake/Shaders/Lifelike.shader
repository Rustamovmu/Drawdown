// People, cars and weapons. People wear photographs; a car says in its vertex alpha what each piece is made of (see ArtSource/Blender/vehicles.py).
Shader "Drawdown/Lifelike"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _BaseMap ("Picture", 2D) = "white" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _Bumps ("How deep the bumps are", Range(0, 2)) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        [NoScaleOffset] _MadeMap ("Metal (red), roughness (green), open to the light (blue)", 2D) = "white" {}
        [Toggle(_MADE)] _Made ("Use that picture", Float) = 0
        _Cutoff ("Leaves out what is thinner than", Range(0, 1)) = 0
        _Frays ("Fine strands", Range(0, 1)) = 0
        _Skin ("Light shines through a little", Range(0, 1)) = 0
        _Kinds ("Coloured (0.4) or also made (1) as the vertices say", Range(0, 1)) = 0
        _See ("See through", Range(0, 1)) = 0
        _Emission ("Colour of its lamp", Color) = (0, 0, 0, 1)
        _Glow ("How bright its lamp burns", Float) = 0
        _Rim ("Light round its edge", Range(0, 2)) = 0
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Belongs to", Float) = 1
        [HideInInspector] _To ("Blend", Float) = 0
        [HideInInspector] _Writes ("Depth", Float) = 1
        [HideInInspector] _Sides ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_To]
            AlphaToMask [_Frays]
            ZWrite [_Writes]
            Cull [_Sides]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _LACQUERED
            #pragma shader_feature_local_fragment _MADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #if defined(_LACQUERED) && !defined(DRAWDOWN_PHONE)
                #define _CLEARCOAT
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TwoTowns.hlsl"
            #include "Around.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MadeMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                half4 colour : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half3 paint : TEXCOORD3;
                float2 uv : TEXCOORD4;
                half fog : TEXCOORD5;
                half3 lamp : TEXCOORD8;
                nointerpolation half made : TEXCOORD6;
                float3 positionOS : TEXCOORD7;
            };

            // How much metal, and how rough: paint, chrome, rubber, black plastic, vinyl, wood print, enamel, steel, carpet.
            static const half2 Shine[9] = { half2(0, 0.42), half2(1, 0.10), half2(0, 0.85), half2(0, 0.72), half2(0, 0.48), half2(0, 0.42), half2(0, 0.38), half2(0.9, 0.48), half2(0, 1) };

            #if defined(DRAWDOWN_PHONE)
            #include "Phone.hlsl"

            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half3 paint : TEXCOORD3;
                float4 uv : TEXCOORD4;  // the picture, and the mud
                half4 air : TEXCOORD5;
                nointerpolation half made : TEXCOORD6;
                half3 lamp : TEXCOORD7;
            };

            Seen Vert(Attributes input)
            {
                Seen output = (Seen)0;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
                half3 painted = SRGBToLinear(input.colour.rgb);
                output.paint = (_Kinds > 0.3 ? painted : 1.0) * _Tint.rgb;
                output.lamp = _Emission.rgb * painted * _Glow;
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), (input.positionOS.x + input.positionOS.z) * 3.1, input.positionOS.y * 6.0);
                output.air = PhoneAir(output.positionWS, output.positionCS.w);
                output.made = _Kinds > 0.5 ? round(input.colour.a * 15.0) : -1.0;
                return output;
            }

            half4 Frag(Seen input, bool front : SV_IsFrontFace) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
                clip(picture.a - (_Frays > 0.5 ? 0.04 : _Cutoff));
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view);
                view /= away;

                half3 albedo = picture.rgb * input.paint, normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                half smoothness = _Smoothness, metallic = 0.0, shade = 1.0;
                #ifdef _MADE
                    half3 madeOf = SAMPLE_TEXTURE2D(_MadeMap, sampler_BaseMap, input.uv.xy).rgb;
                    metallic = madeOf.r;
                    smoothness = (1.0 - madeOf.g) * _Smoothness;
                    shade = madeOf.b;
                #endif
                if (_Kinds > 0.5)
                {
                    int made = clamp((int)(input.made + 0.5), 0, 8);
                    half mud = smoothstep(0.62, 0.18, input.positionWS.y - UNITY_MATRIX_M._m13) * smoothstep(0.32, 0.72, PatchesHere(input.uv.zw).b) * (made == 8 || made == 4 ? 0.0 : 0.75);
                    albedo = lerp(albedo, half3(0.075, 0.062, 0.047), mud);
                    metallic = Shine[made].x * (1.0 - mud);
                    smoothness = lerp(1.0 - Shine[made].y, 0.25, mud);
                    #ifdef _LACQUERED
                        if (made == 0) smoothness = lerp(0.88, 0.25, mud); // one coat instead of two
                    #endif
                }
                else
                {
                    half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv.xy), _Bumps);
                    half3 across = cross(normal, input.tangentWS.xyz) * input.tangentWS.w * GetOddNegativeScale();
                    normal = normalize(bump.x * input.tangentWS.xyz + bump.y * across + bump.z * normal);
                }

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = view;
                lighting.bakedGI = SampleSH(normal);
                if (_Skin > 0.0) lighting.bakedGI += _Skin * SampleSH(-normal) * half3(0.30, 0.13, 0.09);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 sun, colour = PhoneLight(lighting, albedo, smoothness, metallic, shade, sun) + input.lamp + EdgeLight(edge, input.positionWS);
                if (_Rim > 0.0) colour += EdgeOf(normal, view, sun) * _Rim * 0.5;
                half solid = lerp(1.0, saturate(0.26 + 0.6 * Pow4(1.0 - saturate(dot(normal, view)))), _See);
                half3 seen = colour * input.air.a + input.air.rgb;
                return half4(lerp(seen, seen * solid + colour * (1.0 - solid) * 0.6, _See), _Frays > 0.5 ? picture.a : solid);
            }
            #else
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
                output.paint = _Kinds > 0.3 ? SRGBToLinear(input.colour.rgb) : 1.0;
                output.lamp = SRGBToLinear(input.colour.rgb);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.made = _Kinds > 0.5 ? round(input.colour.a * 15.0) : -1.0;
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                // Hair is cut out finely: each pixel is covered as far as the strands in it reach, so that thin hair stays thin far away.
                clip(picture.a - (_Frays > 0.5 ? 0.04 : _Cutoff));

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = picture.rgb * _Tint.rgb * input.paint;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                #ifdef _MADE
                    half3 madeOf = SAMPLE_TEXTURE2D(_MadeMap, sampler_BaseMap, input.uv).rgb;
                    surface.metallic = madeOf.r;
                    surface.smoothness = (1.0 - madeOf.g) * _Smoothness;
                    surface.occlusion = madeOf.b;
                #endif
                half3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                if (_Kinds > 0.5)
                {
                    int made = clamp((int)(input.made + 0.5), 0, 8);
                    surface.metallic = Shine[made].x;
                    surface.smoothness = 1.0 - Shine[made].y;
                    // The road is wet: mud thrown up along the bottom, and drops standing on whatever lies flat.
                    float low = input.positionWS.y - UNITY_MATRIX_M._m13;
                    half mud = smoothstep(0.62, 0.18, low) * smoothstep(0.32, 0.72, Noise(input.positionOS * float3(3.1, 6.0, 3.1)) * 0.6 + Noise(input.positionOS * 17.0) * 0.4);
                    mud *= made == 8 || made == 4 ? 0.0 : 0.75;
                    surface.albedo = lerp(surface.albedo, half3(0.075, 0.062, 0.047), mud);
                    surface.metallic *= 1.0 - mud;
                    surface.smoothness = lerp(surface.smoothness, 0.25, mud);
                    #ifdef _LACQUERED
                        surface.clearCoatMask = made == 0 ? 1.0 - mud : 0.0;
                        surface.clearCoatSmoothness = 0.92;
                        float3 grain = input.positionOS * 85.0;
                        half beads = smoothstep(0.66, 0.80, Noise(grain)) * saturate(normal.y * 1.6 - 0.5) * (made == 0 ? 1.0 : 0.0) * saturate(1.0 - length(input.positionWS - _WorldSpaceCameraPos) / 9.0);
                        normal = normalize(normal + beads * 0.35 * (half3(Noise(grain + 31.0), 0.5, Noise(grain + 57.0)) - 0.5));
                    #endif
                }
                else
                {
                    half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _Bumps);
                    half3 across = cross(normal, input.tangentWS.xyz) * input.tangentWS.w * GetOddNegativeScale();
                    normal = normalize(bump.x * input.tangentWS.xyz + bump.y * across + bump.z * normal);
                }
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = _Emission.rgb * input.lamp * _Glow + EdgeLight(edge, input.positionWS);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1), input.fog);
                lighting.bakedGI = SampleSH(normal);
                // Skin lets a little light round the edge of the shadow, warmer than what falls on it.
                if (_Skin > 0.0) lighting.bakedGI += _Skin * SampleSH(-normal) * half3(0.30, 0.13, 0.09);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);
                if (_Rim > 0.0) colour.rgb += LightAround(lighting) * _Rim * 0.5;
                half glancing = pow(1.0 - saturate(dot(normal, lighting.viewDirectionWS)), 4.0);
                half solid = lerp(1.0, saturate(0.26 + 0.6 * glancing), _See);
                colour.rgb = lerp(MixFog(colour.rgb, lighting.fogCoord), MixFog(colour.rgb, lighting.fogCoord) * solid + colour.rgb * (1.0 - solid) * 0.6, _See);
                return half4(colour.rgb, _Frays > 0.5 ? picture.a : solid);
            }
            #endif
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Sides]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #define DRAWDOWN_SHADOWS
            #define DRAWDOWN_CUT_OUT
            #include "TwoTownsPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Sides]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #define DRAWDOWN_CUT_OUT
            #include "TwoTownsPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Sides]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #define DRAWDOWN_NORMALS
            #define DRAWDOWN_CUT_OUT
            #include "TwoTownsPasses.hlsl"
            ENDHLSL
        }
    }
}

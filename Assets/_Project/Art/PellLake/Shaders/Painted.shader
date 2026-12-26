// Colours painted in Blender, with real wood, shingle, stone, metal and cloth from photo scans laid over them.
// Each piece says in its vertex alpha which scan it is made of (see ArtSource/Blender/kit.py); 15 means none.
Shader "Drawdown/Painted"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _BaseMap ("Picture", 2D) = "white" {}
        _SurfaceColour ("Scanned colour, compared with its middle", 2DArray) = "" {}
        _SurfaceNormal ("Scanned bumps", 2DArray) = "" {}
        _SurfaceMask ("Scanned shade, roughness, metal", 2DArray) = "" {}
        _Scan ("Scanned surfaces", Range(0, 1)) = 0
        _Bumps ("How deep the bumps are", Range(0, 2)) = 1
        [HDR] _Emission ("Glow", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _Paint ("Painted colours", Range(0, 1)) = 1
        _Brush ("Brush variation", Range(0, 0.5)) = 0.16
        _BrushScale ("Brush scale", Float) = 2.6
        _Through ("Light through cloth", Range(0, 1)) = 0.5
        _Rim ("Light round its edge", Range(0, 2)) = 0
        [Enum(Both, 0, Pell Lake, 1, Low Town, 2)] _World ("Belongs to", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #pragma multi_compile _ DRAWDOWN_PHONE
            #pragma multi_compile_fragment _ DRAWDOWN_WHOLE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TwoTowns.hlsl"
            #include "Around.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D_ARRAY(_SurfaceColour);
            SAMPLER(sampler_SurfaceColour);
            TEXTURE2D_ARRAY(_SurfaceNormal);
            SAMPLER(sampler_SurfaceNormal);
            TEXTURE2D_ARRAY(_SurfaceMask);
            SAMPLER(sampler_SurfaceMask);

            // The bump map's own directions, worked out from how the picture lies on the surface.
            half3 Bumped(half3 bump, half3 normal, float3 positionWS, float2 uv)
            {
                float3 px = ddx(positionWS), py = ddy(positionWS);
                float2 ux = ddx(uv), uy = ddy(uv);
                float3 a = cross(py, normal), b = cross(normal, px);
                float side = dot(px, a) < 0.0 ? -1.0 : 1.0;
                float3 t = (a * ux.x + b * uy.x) * side, u = (a * ux.y + b * uy.y) * side;
                float size = max(dot(t, t), dot(u, u));
                if (size < 1e-20) return normal;
                size = rsqrt(size);
                return normalize(t * size * bump.x + u * size * bump.y + normal * max(bump.z, 0.05));
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 colour : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 paint : TEXCOORD3;
                half fog : TEXCOORD4;
                float2 uv : TEXCOORD5;
                nointerpolation half made : TEXCOORD6;
                nointerpolation half before : TEXCOORD7; // a curtain in front of a pane that is lit: 1 amber, -1 green
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #if defined(DRAWDOWN_PHONE)
            #include "Phone.hlsl"

            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 paint : TEXCOORD2;
                float4 uv : TEXCOORD3; // the picture, and the patches in the paint
                half4 air : TEXCOORD4;
                nointerpolation half2 made : TEXCOORD5; // and whether it hangs in front of a pane that is lit
            };

            // How smooth each of the fifteen scanned surfaces is, all in all.
            static const half Even[16] = { 0.35, 0.08, 0.08, 0.17, 0.28, 0.15, 0.38, 0.44, 0.31, 0.36, 0.37, 0.36, 0.06, 0.16, 0.05, 0 };

            Seen Vert(Attributes input)
            {
                Seen output = (Seen)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.paint = lerp(1.0, SRGBToLinear(input.colour.rgb), _Paint) * _Tint.rgb;
                float3 p = input.positionOS.xyz * _BrushScale;
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), p.x + p.z, p.y);
                output.air = PhoneAir(output.positionWS, output.positionCS.w);
                half made = round(input.colour.a * 15.0), more = input.colour.a * 15.0 - made;
                output.made = half2(made, abs(more) > 0.2 ? sign(more) : 0.0);
                return output;
            }

            half4 Frag(Seen input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view);
                view /= away;
                half made = input.made.x, scanned = made < 14.5 ? _Scan : 0.0, bumpy = WithBumps(away) * scanned * _Bumps;

                half4 patches = Patches(input.uv.zw);
                half3 albedo = input.paint * (1.0 + _Brush * (patches.b + patches.r - 1.0)) * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb;
                half3 scan = SAMPLE_TEXTURE2D_ARRAY(_SurfaceColour, sampler_SurfaceColour, input.uv.xy, min(made, 14.0)).rgb * 4.0;
                albedo *= lerp(1.0, scan, scanned);
                half smoothness = scanned > 0.0 ? Even[(int)made] + _Smoothness * 0.5 : _Smoothness;
                half3 normal = normalize(input.normalWS);
                float3 px = ddx(input.positionWS), py = ddy(input.positionWS);
                float2 ux = ddx(input.uv.xy), uy = ddy(input.uv.xy);
                [branch]
                if (bumpy > 0.0)
                {
                    half3 bump = SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfaceNormal, sampler_SurfaceNormal, input.uv.xy, made, ux, uy).rgb * 2.0 - 1.0;
                    bump.xy *= bumpy;
                    normal = BumpedFrom(bump, normal, px, py, ux, uy);
                }

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = view;
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 sun, colour = PhoneLight(lighting, albedo, smoothness, 0.0, lerp(1.0, saturate(0.5 + 0.4 * scan.g), scanned), sun) + _Emission.rgb + EdgeLight(edge, input.positionWS);
                if (_Through > 0.0 && abs(made - 8.0) < 0.5)
                {
                    // Cloth: some of the evening comes through it, and all of a lit room.
                    half3 dye = albedo * lerp(1.0, albedo / max(max(albedo.r, max(albedo.g, albedo.b)), 0.001), 0.6);
                    colour += (SampleSH(-normal) * 0.4 + sun * saturate(-dot(normal, _MainLightPosition.xyz))) * dye * _Through;
                    if (abs(input.made.y) > 0.5) colour += albedo * (input.made.y > 0.0 ? half3(2.2, 0.95, 0.30) : half3(0.35, 1.7, 0.85)) * _Through;
                }
                if (_Rim > 0.0) colour += EdgeOf(normal, view, sun) * _Rim * 0.5;
                return half4(colour * input.air.a + input.air.rgb, 1);
            }
            #else
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.paint = lerp(1.0, SRGBToLinear(input.colour.rgb), _Paint);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.made = round(input.colour.a * 15.0);
                half more = input.colour.a * 15.0 - output.made;
                output.before = abs(more) > 0.2 ? sign(more) : 0.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float edge = KeepToItsTown(input.positionWS);

                // Broad patches of thicker and thinner paint, plus streaks left by rain.
                float3 p = input.positionOS * _BrushScale;
                half patches = Noise(p) * 0.6 + Noise(p * 3.7) * 0.4;
                half streaks = Noise(p * float3(6.0, 0.7, 6.0));
                half brush = 1.0 + _Brush * (patches + streaks - 1.0);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = input.paint * _Tint.rgb * brush * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                half3 normal = normalize(input.normalWS);
                if (_Scan > 0.0 && input.made < 14.5)
                {
                    half3 scan = SAMPLE_TEXTURE2D_ARRAY(_SurfaceColour, sampler_SurfaceColour, input.uv, input.made).rgb * 4.0;
                    half3 mask = SAMPLE_TEXTURE2D_ARRAY(_SurfaceMask, sampler_SurfaceMask, input.uv, input.made).rgb;
                    half3 bump = SAMPLE_TEXTURE2D_ARRAY(_SurfaceNormal, sampler_SurfaceNormal, input.uv, input.made).rgb * 2.0 - 1.0;
                    surface.albedo *= lerp(1.0, scan, _Scan);
                    surface.occlusion = lerp(1.0, mask.r, _Scan);
                    surface.smoothness = saturate((1.0 - mask.g) * 0.75 + _Smoothness * 0.5);
                    surface.metallic = input.made > 5.5 && input.made < 7.5 ? mask.b * 0.6 : 0.0;
                    bump.xy *= _Bumps;
                    normal = Bumped(bump, normal, input.positionWS, input.uv);
                }
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = _Emission.rgb + EdgeLight(edge, input.positionWS);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1), input.fog);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);
                if (_Through > 0.0 && abs(input.made - 8.0) < 0.5)
                {
                    colour.rgb += ThroughCloth(lighting, surface.albedo) * _Through;
                    if (abs(input.before) > 0.5) colour.rgb += surface.albedo * (input.before > 0.0 ? half3(2.2, 0.95, 0.30) : half3(0.35, 1.7, 0.85)) * _Through;
                }
                if (_Rim > 0.0) colour.rgb += LightAround(lighting) * _Rim * 0.5;
                colour.rgb = MixFog(colour.rgb, lighting.fogCoord);
                return half4(colour.rgb, 1);
            }
            #endif
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ DRAWDOWN_WHOLE
            #define DRAWDOWN_SHADOWS
            #include "TwoTownsPasses.hlsl"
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
            #pragma multi_compile_fragment _ DRAWDOWN_WHOLE
            #include "TwoTownsPasses.hlsl"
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
            #pragma multi_compile_fragment _ DRAWDOWN_WHOLE
            #define DRAWDOWN_NORMALS
            #include "TwoTownsPasses.hlsl"
            ENDHLSL
        }
    }
}

// Firs, ferns, grass, stones: scanned plants, wet from the rain, with the low sun coming through the needles.
Shader "Drawdown/Forest"
{
    Properties
    {
        [NoScaleOffset] _ForestColour ("Pictures", 2DArray) = "" {}
        [NoScaleOffset] _ForestBumps ("Bumps and roughness", 2DArray) = "" {}
        _World ("Town", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TwoTowns.hlsl"
            #if defined(DRAWDOWN_PHONE)
            #include "Phone.hlsl"
            #endif
            #include "Forest.hlsl"

            #if defined(DRAWDOWN_PHONE)
            half4 Frag(Varyings input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                FadeByDistance(input.root.xyz, input.positionCS.xy);
                half4 leaf = Leaf(input);
                clip(leaf.a - 0.02);
                bool soft = IsLeaf(input.layer);
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view);
                view /= away;

                half3 normal = normalize(input.normalWS);
                float3 px = ddx(input.positionWS), py = ddy(input.positionWS);
                float2 ux = ddx(input.uv), uy = ddy(input.uv);
                half bumpy = WithBumps(away) * (soft ? 0.5 : 0.9), rough = soft ? 0.72 : 0.8;
                [branch]
                if (bumpy > 0.0)
                {
                    half3 bumps = SAMPLE_TEXTURE2D_ARRAY_GRAD(_ForestBumps, sampler_ForestColour, input.uv, input.layer, ux, uy).rgb;
                    rough = bumps.b;
                    normal = BumpedFrom(half3((bumps.rg * 2.0 - 1.0) * bumpy, 1.0), normal, px, py, ux, uy);
                }

                half3 albedo = leaf.rgb;
                half own = input.root.w;
                if (input.layer > 0.5 && input.layer < 1.5) albedo *= lerp(half3(0.80, 0.86, 0.74), half3(1.12, 1.0, 0.74), own);          // no two firs are the same green
                if (input.layer > 1.5 && input.layer < 2.5) albedo = lerp(albedo, Luminance(albedo) * half3(1.9, 1.02, 0.42), smoothstep(0.35, 0.8, own)); // ferns turn first
                if (input.layer > 2.5 && input.layer < 4.5) albedo *= lerp(half3(0.62, 0.56, 0.40), half3(0.52, 0.56, 0.34), own);
                if (input.layer > 11.5) albedo *= MapleTurns(own);
                if (!soft)
                {
                    half patchy = PatchesHere(input.positionWS.xz * 2.3 + input.positionWS.y * 1.9).b;
                    half moss = saturate(exp(-max(input.positionWS.y - input.root.y, 0.0) * 1.1) * 1.1 + saturate(normal.y) * 0.45 - 0.35) * smoothstep(0.32, 0.62, patchy);
                    albedo = lerp(albedo, half3(0.085, 0.105, 0.028) * (0.6 + patchy), moss * (input.layer < 0.5 ? 0.85 : 0.6));
                }
                albedo *= 0.92;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = view;
                lighting.bakedGI = SampleSH(normal) * lerp(1.15, 1.45, input.light.x);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 sun, colour = PhoneLight(lighting, albedo, (1.0 - rough) * (soft ? 0.55 : 0.6) + 0.06, 0.0, input.light.x * 0.85, sun) + EdgeLight(edge, input.positionWS); // a computer looks for dark corners between the branches, a phone takes them for granted
                if (soft)
                {
                    half behind = saturate(-dot(view, _MainLightPosition.xyz)), through = behind * behind * behind * 0.9 + 0.12;
                    colour += sun * albedo * through * input.light.x * half3(1.0, 1.05, 0.6) * 0.55;
                }
                return half4(colour * input.air.a + input.air.rgb, soft ? saturate(leaf.a) : 1.0);
            }
            #else
            half4 Frag(Varyings input) : SV_Target
            {
                float edge = KeepToItsTown(input.positionWS);
                FadeByDistance(input.root.xyz, input.positionCS.xy);
                half4 leaf = Leaf(input);
                clip(leaf.a - 0.02);
                bool soft = IsLeaf(input.layer);

                half4 bumps = SAMPLE_TEXTURE2D_ARRAY(_ForestBumps, sampler_ForestColour, input.uv, input.layer);
                half3 normal = normalize(input.normalWS);
                half2 bump = bumps.rg * 2.0 - 1.0;
                float3 dpx = ddx(input.positionWS), dpy = ddy(input.positionWS);
                float2 dux = ddx(input.uv), duy = ddy(input.uv);
                float3 across = cross(dpy, normal), up = cross(normal, dpx);
                float3 t = across * dux.x + up * duy.x, b = across * dux.y + up * duy.y;
                float longest = rsqrt(max(max(dot(t, t), dot(b, b)), 1e-12));
                normal = normalize(normal + (t * bump.x + b * bump.y) * longest * (soft ? 0.5 : 0.9));

                half3 albedo = leaf.rgb;
                half own = input.root.w;
                if (input.layer > 0.5 && input.layer < 1.5) albedo *= lerp(half3(0.80, 0.86, 0.74), half3(1.12, 1.0, 0.74), own);          // no two firs are the same green
                if (input.layer > 1.5 && input.layer < 2.5) albedo = lerp(albedo, Luminance(albedo) * half3(1.9, 1.02, 0.42), smoothstep(0.35, 0.8, own)); // ferns turn first
                if (input.layer > 2.5 && input.layer < 4.5) albedo *= lerp(half3(0.62, 0.56, 0.40), half3(0.52, 0.56, 0.34), own);
                if (input.layer > 11.5) albedo *= MapleTurns(own);
                if (!soft)
                {
                    // Moss climbs from the ground and sits where the rain stays.
                    float high = input.positionWS.y - input.root.y;
                    half patchy = Noise(input.positionWS * 2.3) * 0.6 + Noise(input.positionWS * 9.0) * 0.4;
                    half moss = saturate(exp(-max(high, 0.0) * 1.1) * 1.1 + saturate(normal.y) * 0.45 - 0.35) * smoothstep(0.32, 0.62, patchy);
                    albedo = lerp(albedo, half3(0.085, 0.105, 0.028) * (0.6 + patchy), moss * (input.layer < 0.5 ? 0.85 : 0.6));
                }

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo * 0.92;
                surface.smoothness = (1.0 - bumps.b) * (soft ? 0.55 : 0.6) + 0.06;
                surface.occlusion = input.light.x;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = EdgeLight(edge, input.positionWS);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1), input.light.y);
                lighting.bakedGI = SampleSH(normal) * lerp(1.15, 1.45, input.light.x);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);
                if (soft)
                {
                    // The sun behind a leaf shines through it.
                    Light sun = GetMainLight(lighting.shadowCoord, input.positionWS, lighting.shadowMask);
                    half through = pow(saturate(dot(-lighting.viewDirectionWS, sun.direction)), 3.0) * 0.9 + 0.12;
                    colour.rgb += sun.color * sun.shadowAttenuation * albedo * through * input.light.x * half3(1.0, 1.05, 0.6) * 0.55;
                }
                colour.rgb = MixFog(colour.rgb, lighting.fogCoord);
                return half4(colour.rgb, soft ? saturate(leaf.a) : 1.0);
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
            #pragma target 4.5
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #define DRAWDOWN_SHADOWS
            #include "Forest.hlsl"
            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                FadeByDistance(input.root.xyz, input.positionCS.xy);
                clip(Leaf(input).a - 0.5);
                return 0;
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
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "Forest.hlsl"
            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                FadeByDistance(input.root.xyz, input.positionCS.xy);
                clip(Leaf(input).a - 0.5);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "Forest.hlsl"
            half4 Frag(Varyings input) : SV_Target
            {
                KeepToItsTown(input.positionWS);
                FadeByDistance(input.root.xyz, input.positionCS.xy);
                clip(Leaf(input).a - 0.5);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }

        Pass
        {
            // ForestArt.cs takes a picture of each tree from eight sides with this.
            Name "Picture"
            Tags { "LightMode" = "ForestPicture" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #include "Forest.hlsl"
            half4 Frag(Varyings input) : SV_Target
            {
                half4 leaf = SAMPLE_TEXTURE2D_ARRAY(_ForestColour, sampler_ForestColour, input.uv, input.layer);
                bool soft = IsLeaf(input.layer);
                clip(soft ? leaf.a - 0.35 : 1.0);
                if (_PictureOf < 1.5) return half4(leaf.rgb * (soft ? half3(0.96, 0.93, 0.74) : half3(0.8, 0.85, 0.7)), 1.0);
                half3 n = TransformWorldToViewDir(normalize(input.normalWS));
                return half4(n.xy * 0.5 + 0.5, input.light.x, 1.0);
            }
            ENDHLSL
        }
    }
}

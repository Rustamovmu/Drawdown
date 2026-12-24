// The ground both towns stand on. In Pell Lake it is photo-scanned, after rain, with this autumn's leaves on it.
// In Low Town the asphalt is wet stone, and the grass has been under water.
Shader "Drawdown/Ground"
{
    Properties
    {
        _Tint ("In Pell Lake", Color) = (0.4, 0.4, 0.4, 1)
        _Smoothness ("Smoothness in Pell Lake", Range(0, 1)) = 0.12
        _GroundColour ("Scanned ground", 2DArray) = "" {}
        _GroundNormal ("Scanned bumps", 2DArray) = "" {}
        _GroundMask ("Scanned shade and roughness", 2DArray) = "" {}
        _Scan ("Scanned ground", Range(0, 1)) = 0
        _Earth ("Ground, what lies on it, how much of it, metres per picture", Vector) = (0, 3, 0.1, 2.5)
        _Damp ("Puddles, wetness, leaves along the edges, painted line", Vector) = (0, 0, 0, 0)
        _LowTint ("In Low Town", Color) = (0.1, 0.12, 0.12, 1)
        _LowSmoothness ("Smoothness in Low Town", Range(0, 1)) = 0.6
        _Stones ("Stones in Low Town: across, along, how deep, how round", Vector) = (0.24, 0.16, 0, 1)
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
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TwoTowns.hlsl"

            Texture2DArray _GroundColour, _GroundNormal, _GroundMask;
            SAMPLER(sampler_GroundColour);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                float2 spot : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.spot = input.positionOS.xz * 2.0; // -1 to 1 across the slab
                return output;
            }

            // Courses of worn stones: how high the ground is here (0 in the joints), and which stone it is.
            float Stone(float2 at, out float which)
            {
                float2 cell = at / _Stones.xy;
                cell.x += frac(floor(cell.y) * 0.5) + 0.12 * Noise(float3(floor(cell.y) * 3.1, 0, 0));
                float2 i = floor(cell), f = abs(frac(cell) - 0.5) * 2.0;
                which = Hash(float3(i, 3.7) * 1.37 + 0.31);
                float2 round = 1.0 - pow(f, 2.0 + 5.0 * _Stones.w);
                return round.x * round.y * (0.75 + 0.25 * which) + 0.05 * Noise(float3(at * 38.0, which * 9.0)); // worn round, and never quite smooth
            }

            // Rings where drops had just landed in the pools. They stopped too.
            float2 Rings(float2 at)
            {
                float2 cell = at / 0.42, i = floor(cell);
                float2 middle = 0.3 + 0.4 * float2(Hash(float3(i, 1.7)), Hash(float3(i, 8.3)));
                float2 way = frac(cell) - middle;
                float far = length(way), size = 0.05 + 0.22 * Hash(float3(i, 4.1));
                float ring = sin((far - size) * 60.0) * exp(-abs(far - size) * 26.0) * smoothstep(0.3, 0.2, far);
                return way / max(far, 0.001) * ring;
            }

            // What wet ground shows of the night above it.
            half3 Sky(float3 positionWS, half3 normal, half smoothness)
            {
                half3 view = GetWorldSpaceNormalizeViewDir(positionWS);
                half3 up = reflect(-view, normal);
                half grazing = 0.03 + 0.97 * pow(1.0 - saturate(dot(normal, view)), 5.0);
                half3 above = lerp(half3(0.013, 0.052, 0.068), half3(0.036, 0.107, 0.163), saturate(up.y * 1.6)); // always that night, even seen from today
                return above * grazing * smoothness * smoothness * smoothness;
            }

            void DrownedGround(float3 positionWS, inout half3 normal, inout half3 albedo, inout half smoothness)
            {
                float2 at = positionWS.xz;
                half wear = Noise(float3(at * 0.9, 1.0)) * 0.6 + Noise(float3(at * 4.1, 5.0)) * 0.4;
                albedo = _LowTint.rgb * (0.65 + 0.7 * wear);
                smoothness = _LowSmoothness * (0.8 + 0.3 * wear);
                float pool = smoothstep(0.60, 0.68, Noise(float3(at * float2(0.55, 0.38), 9.0)) * 0.68 + Noise(float3(at * 1.9, 2.0)) * 0.32);
                float near = saturate(1.5 - length(fwidth(at)) * 60.0);

                if (_Stones.z > 0.0)
                {
                    // Further away than the eye can count them, stones are only a roughness.
                    float seen = saturate(1.4 - max(length(fwidth(at)), 0.0001) / _Stones.y * 1.6);
                    float which, other;
                    float here = Stone(at, which);
                    const float e = 0.016;
                    float2 slope = float2(Stone(at + float2(e, 0), other), Stone(at + float2(0, e), other)) - here;
                    normal = normalize(normal + float3(-slope.x, 0, -slope.y) * (_Stones.z * seen * (1.0 - pool) * 3.4) + float3(which - 0.5, 0, frac(which * 7.0) - 0.5) * (0.10 * seen * _Stones.z * (1.0 - pool)));
                    albedo *= lerp(0.8, lerp(0.22, 0.75 + 0.5 * which, smoothstep(0.05, 0.4, here)), seen);
                    smoothness *= lerp(0.85, lerp(0.7, 1.0, here), seen);
                }
                albedo = lerp(albedo, albedo * 0.45, pool);
                smoothness = lerp(smoothness, 0.93, pool);
                float2 rings = Rings(at) * pool * near * 0.22;
                normal = normalize(normal + float3(rings.x, 0, rings.y));
            }

            struct Patch { half3 colour, mask; half2 bump; };

            Patch Taken(float2 uv, float layer, float2 dx, float2 dy)
            {
                Patch p;
                float3 at = float3(uv, layer);
                p.colour = _GroundColour.SampleGrad(sampler_GroundColour, at, dx, dy).rgb;
                p.mask = _GroundMask.SampleGrad(sampler_GroundColour, at, dx, dy).rgb;
                p.bump = _GroundNormal.SampleGrad(sampler_GroundColour, at, dx, dy).rg * 2.0 - 1.0;
                return p;
            }

            /// One scanned surface, laid twice at different angles so the eye never finds the repeat. Slabs keep their lines.
            Patch Look(float2 at, float layer, float metres, float2 dx, float2 dy)
            {
                float2 uv = at / metres;
                dx /= metres;
                dy /= metres;
                Patch a = Taken(uv, layer, dx, dy);
                if (abs(layer - 1.0) < 0.5) return a;
                const float2x2 turn = float2x2(0.82, -0.572, 0.572, 0.82);
                Patch b = Taken(mul(turn, uv) * 0.83 + 0.41, layer, mul(turn, dx) * 0.83, mul(turn, dy) * 0.83);
                half share = smoothstep(0.4, 0.6, Noise(float3(at * 0.31, layer * 3.0 + 0.5)));
                a.colour = lerp(a.colour, b.colour, share);
                a.mask = lerp(a.mask, b.mask, share);
                a.bump = lerp(a.bump, mul(b.bump, turn), share);
                return a;
            }

            void TodaysGround(float3 positionWS, float2 spot, float2 dx, float2 dy, inout half3 normal, inout half3 albedo, inout half smoothness, inout half shade)
            {
                bool upright = abs(normal.y) < 0.6; // the side of a kerb or a bank: the picture hangs down it
                float2 at = positionWS.xz;
                if (upright)
                {
                    float2 along = normalize(float2(-normal.z, normal.x) + 1e-5);
                    at = float2(dot(positionWS.xz, along), positionWS.y);
                    dx = ddx(at);
                    dy = ddy(at);
                }
                Patch ground = Look(at, _Earth.x, _Earth.w, dx, dy);
                half broad = Noise(float3(at * 0.11, 4.0));
                ground.colour *= 0.78 + 0.44 * broad;
                if (_Damp.w > 0.0)
                {
                    // A line down the middle, painted years ago.
                    half worn = smoothstep(0.35, 0.62, Noise(float3(at * 1.3, 2.0)) * 0.5 + Noise(float3(at * 9.0, 3.0)) * 0.5);
                    half painted = step(abs(abs(at.x) - 0.11), 0.05) * (1.0 - 0.75 * worn) * ground.mask.r;
                    ground.colour = lerp(ground.colour, half3(0.42, 0.27, 0.05), painted * 0.8);
                }

                Patch over = Look(at + 11.3, _Earth.y, 1.9, dx, dy);
                half edge = smoothstep(0.72, 1.0, max(abs(spot.x), 0.0)) * _Damp.z;
                half drift = Noise(float3(at * 0.42, 6.0)) * 0.55 + Noise(float3(at * 2.3, 7.0)) * 0.3 + Noise(float3(at * 11.0, 8.0)) * 0.15;
                half lies = upright ? 0.0 : smoothstep(0.0, 0.16, drift - (1.0 - _Earth.z) * 0.78 + edge * 0.30 + (over.mask.r - 0.7) * 0.18);
                half3 colour = lerp(ground.colour, over.colour, lies), mask = lerp(ground.mask, over.mask, lies);
                half2 bump = lerp(ground.bump, over.bump, lies);

                // It stopped raining an hour ago: hollows hold water, the rest is dark with it.
                half hollow = Noise(float3(at * float2(0.5, 0.34), 9.0)) * 0.7 + Noise(float3(at * 1.7, 2.0)) * 0.3 - (mask.r - 0.8) * 0.25;
                half pool = upright ? 0.0 : smoothstep(0.60, 0.66, hollow + (_Damp.x - 0.5) * 0.22) * step(0.001, _Damp.x) * (1.0 - lies * 0.8);
                half wet = saturate(_Damp.y + 0.5 * smoothstep(0.48, 0.62, hollow) * step(0.001, _Damp.x));
                colour *= lerp(1.0, 0.55, wet);
                albedo = lerp(colour, colour * 0.35, pool);
                smoothness = lerp(lerp((1.0 - mask.g) * 0.7, 0.62, wet * 0.8), 0.96, pool);
                shade = mask.r;
                bump *= lerp(1.0, 0.04, pool);
                if (!upright) normal = normalize(normal + float3(bump.x, 0, bump.y) * 1.1);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS), albedo = _Tint.rgb;
                half smoothness = _Smoothness;
                half3 sky = 0;
                half daylight = 1;
                float2 dx = ddx(input.positionWS.xz), dy = ddy(input.positionWS.xz);
                bool drowned = false;
                float edge = 1000.0;
                if (_ThinEdge.x > 0.5)
                {
                    float inside = InsideBy(input.positionWS);
                    edge = abs(inside);
                    drowned = (TownInside() > 1.5) == (inside > 0.0);
                    if (drowned)
                    {
                        DrownedGround(input.positionWS, normal, albedo, smoothness);
                        sky = Sky(input.positionWS, normal, smoothness);
                        daylight = lerp(0.18, 1.0, _ThinEdge.w); // today's light hardly gets down there
                        albedo *= lerp(0.3, 1.0, _ThinEdge.w);
                    }
                }

                if (!drowned && _Scan > 0.0) TodaysGround(input.positionWS, input.spot, dx, dy, normal, albedo, smoothness, daylight);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = smoothness;
                surface.occlusion = daylight;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = EdgeLight(edge, input.positionWS) + sky;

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
                colour.rgb = MixFog(colour.rgb, lighting.fogCoord);
                return half4(colour.rgb, 1);
            }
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
            #define DRAWDOWN_NORMALS
            #include "TwoTownsPasses.hlsl"
            ENDHLSL
        }
    }
}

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
        _Land ("0 slab, 1 open country, 2 road, 3 lake", Float) = 0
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
            #pragma multi_compile _ DRAWDOWN_PHONE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TwoTowns.hlsl"
            #include "Mirror.hlsl"

            Texture2DArray _GroundColour, _GroundNormal, _GroundMask;
            SAMPLER(sampler_GroundColour);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 kinds : COLOR;
                float2 along : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                float2 spot : TEXCOORD3;
                half3 kinds : TEXCOORD4; // mud, gravel, forest floor
                #if defined(DRAWDOWN_PHONE)
                nointerpolation float4 eye : TEXCOORD5;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #if defined(DRAWDOWN_PHONE)
            #include "Phone.hlsl"
            #endif

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.spot = _Land > 1.5 ? input.along.yx : input.positionOS.xz * 2.0; // -1 to 1 across the slab, or across the road and in metres
                output.kinds = input.kinds.rgb;
                #if defined(DRAWDOWN_PHONE)
                output.eye = AirAroundTheEye();
                #endif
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

            #if defined(DRAWDOWN_PHONE)
            /// A stone as above. How steep it is follows from its shape, instead of from two more looks.
            float StoneAndSlope(float2 at, out float which, out float2 slope)
            {
                float2 cell = at / _Stones.xy;
                cell.x += frac(floor(cell.y) * 0.5) + 0.12 * Hash(float3(floor(cell.y) * 3.1, 0, 0));
                float2 side = frac(cell) - 0.5, f = abs(side) * 2.0;
                which = Hash(float3(floor(cell), 3.7) * 1.37 + 0.31);
                float sharp = 2.0 + 5.0 * _Stones.w, tall = 0.75 + 0.25 * which;
                float2 steep = pow(f, sharp - 1.0), high = 1.0 - steep * f;
                slope = -sharp * steep * sign(side) * 2.0 / _Stones.xy * high.yx * tall;
                return high.x * high.y * tall;
            }

            void DrownedOnAPhone(float2 at, half4 wide, half4 fine, float far, inout half3 normal, inout half3 albedo, inout half smoothness)
            {
                half wear = wide.b * 0.5 + fine.b * 0.5;
                albedo = _LowTint.rgb * (0.65 + 0.7 * wear);
                smoothness = _LowSmoothness * (0.8 + 0.3 * wear);
                half pool = smoothstep(0.60, 0.68, wide.g * 0.68 + fine.r * 0.32);
                if (_Stones.z > 0.0)
                {
                    float seen = saturate(1.4 - max(far, 0.0001) / _Stones.y * 1.6), which;
                    float2 slope;
                    float here = StoneAndSlope(at, which, slope);
                    normal = normalize(normal + float3(-slope.x, 0, -slope.y) * (0.016 * _Stones.z * seen * (1.0 - pool) * 3.4) + float3(which - 0.5, 0, frac(which * 7.0) - 0.5) * (0.10 * seen * _Stones.z * (1.0 - pool)));
                    albedo *= lerp(0.8, lerp(0.22, 0.75 + 0.5 * which, smoothstep(0.05, 0.4, here)), seen);
                    smoothness *= lerp(0.85, lerp(0.7, 1.0, here), seen);
                }
                albedo *= 1.0 - 0.55 * pool;
                smoothness = lerp(smoothness, 0.93, pool);
                half near = saturate(1.5 - far * 60.0) * pool;
                if (near > 0.01)
                {
                    float2 rings = Rings(at) * near * 0.22;
                    normal = normalize(normal + float3(rings.x, 0, rings.y));
                }
            }

            /// Here one surface ends and the next begins, in a ragged line.
            bool Reaches(half share, half ragged) { return share * 1.22 - ragged > 0.11; }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS), kinds = input.kinds;
                float3 view = _WorldSpaceCameraPos - input.positionWS;
                float away = length(view), edge = 1000.0;
                view /= away;
                bool upright = abs(normal.y) < 0.6, country = _Land > 0.5 && _Land < 1.5; // the side of a kerb or a bank: the picture hangs down it
                float2 at = input.positionWS.xz;
                if (upright) at = float2(dot(at, normalize(float2(-normal.z, normal.x) + 1e-5)), input.positionWS.y);
                float far = length(fwidth(input.positionWS.xz));

                // Pictures are looked at by every dot, whether it needs them or not: only then does a phone know how finely.
                half4 wide = Patches(at * 0.45), fine = Patches(at * 2.0);
                half layer = _Earth.x;
                float metres = _Earth.w;
                half3 tint = 1.0;
                half grey = 0.0, littered = 1.0;
                if (country)
                {
                    // Under the trees it is needles and moss. In the open it is tired grass, by the lake mud, and gravel where people drive.
                    if (Reaches(1.0 - smoothstep(0.05, 0.55, kinds.b), fine.a)) { layer = 7.0; metres = 2.7; tint = half3(0.74, 0.86, 0.56); grey = 0.3; }
                    if (Reaches(kinds.r, fine.a)) { layer = 5.0; metres = 3.0; tint = 1.0; grey = 0.0; }
                    if (Reaches(kinds.g, fine.a)) { layer = 6.0; metres = 2.0; tint = 1.0; grey = 0.0; }
                    littered = (1.0 - kinds.r) * (1.0 - 0.7 * kinds.g) * (0.55 + 0.45 * kinds.b);
                }
                // Turned here and there, so the eye never finds the repeat. Slabs keep their lines.
                const float2x2 turn = float2x2(0.82, -0.572, 0.572, 0.82);
                bool turned = wide.b > 0.5, slabs = abs(layer - 1.0) < 0.5;
                float2 under = at / metres, over = (at + 11.3) / 1.9;
                if (turned) over = mul(turn, over) * 0.83 + 0.41;
                if (turned && !slabs) under = mul(turn, under) * 0.83 + 0.41;
                half3 ground = _GroundColour.Sample(sampler_GroundColour, float3(under, layer)).rgb, leaves = _GroundColour.Sample(sampler_GroundColour, float3(over, _Earth.y)).rgb;

                ground = lerp(ground, dot(ground, half3(0.3, 0.6, 0.1)).xxx, grey) * tint * (0.78 + 0.44 * Patches(at * 0.11).r);
                if (_Damp.w > 0.0)
                {
                    half painted = step(abs(abs(_Land > 1.5 ? input.spot.y : at.x) - 0.11), 0.05) * (1.0 - 0.75 * smoothstep(0.35, 0.62, fine.b)) * 0.75;
                    ground = lerp(ground, half3(0.42, 0.27, 0.05), painted * 0.8);
                }
                leaves = lerp(dot(leaves, half3(0.3, 0.6, 0.1)).xxx * half3(1.12, 0.98, 0.78), leaves, 0.5) * 0.85;
                half strip = smoothstep(0.72, 1.0, abs(input.spot.x)) * _Damp.z;
                if (_Land > 1.5 && input.positionWS.z > -36.0 && input.positionWS.z < -28.0) strip *= smoothstep(3.4, 5.6, abs(input.positionWS.x));
                // Its bumps and its hollows are looked up once, for whatever lies on top.
                half lying = upright ? -1.0 : wide.r * 0.55 + fine.b * 0.45 - (1.0 - _Earth.z * littered) * 0.78 + strip * 0.30;
                bool covered = lying > 0.04;
                float3 top = covered ? float3(over, _Earth.y) : float3(under, layer);
                half2 mask = _GroundMask.Sample(sampler_GroundColour, top).rg, bump = _GroundNormal.Sample(sampler_GroundColour, top).rg * 2.0 - 1.0;
                half lies = smoothstep(0.0, 0.16, lying + (covered ? mask.r - 0.7 : 0.7 - mask.r) * 0.18);

                half2 damp = country ? lerp(_Damp.xy, float2(0.6, 0.45), max(kinds.r, kinds.g * 0.4)) : _Damp.xy;
                half hollow = wide.g * 0.7 + fine.r * 0.3 - (mask.r - 0.8) * 0.25, dry = step(damp.x, 0.001);
                half pool = upright ? 0.0 : smoothstep(0.60, 0.66, hollow + (damp.x - 0.5) * 0.22) * (1.0 - dry) * (1.0 - lies * 0.8);
                half wet = saturate(damp.y + 0.5 * smoothstep(0.48, 0.62, hollow) * (1.0 - dry));
                half3 albedo = lerp(ground, leaves, lies) * lerp(1.0, 0.55, wet) * (1.0 - 0.65 * pool);
                half smoothness = lerp(lerp((1.0 - mask.g) * 0.7, 0.62, wet * 0.8), 0.96, pool), shade = mask.r;
                if (turned && (covered || !slabs)) bump = mul(bump, turn);
                bump *= WithBumps(away) * (1.0 - 0.96 * pool) * (upright ? 0.0 : 1.1);

                half3 sky = 0;
                bool drowned = false;
                if (_ThinEdge.x > 0.5)
                {
                    float inside = InsideBy(input.positionWS);
                    edge = abs(inside);
                    drowned = (TownInside() > 1.5) == (inside > 0.0);
                }
                [branch]
                if (drowned)
                {
                    DrownedOnAPhone(input.positionWS.xz, wide, fine, far, normal, albedo, smoothness);
                    sky = Sky(input.positionWS, normal, smoothness);
                    shade = lerp(0.18, 1.0, _ThinEdge.w); // today's light hardly gets down there
                    albedo *= lerp(0.3, 1.0, _ThinEdge.w);
                }
                else if (_Scan > 0.0) normal = normalize(normal + half3(bump.x, 0, bump.y));
                else
                {
                    albedo = _Tint.rgb;
                    smoothness = _Smoothness;
                    shade = 1.0;
                }

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = view;
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 sun, colour = PhoneLight(lighting, albedo, smoothness, 0.0, shade, sun) + EdgeLight(edge, input.positionWS) + sky;
                half4 air = PhoneAirOnGround(-view, away, input.positionCS.w, input.eye);
                return half4(colour * air.a + air.rgb, 1);
            }
            #else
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

            /// Lays one surface over another. The higher parts of the picture come through first, so the edge is never a soft smear.
            void Over(inout Patch under, Patch top, half share, float2 at)
            {
                half ragged = Noise(float3(at * 1.9, 5.0)) * 0.6 + Noise(float3(at * 8.0, 1.0)) * 0.4;
                share = smoothstep(0.0, 0.22, share * 1.22 - ragged + (top.mask.r - 0.7) * 0.25);
                under.colour = lerp(under.colour, top.colour, share);
                under.mask = lerp(under.mask, top.mask, share);
                under.bump = lerp(under.bump, top.bump, share);
            }

            void TodaysGround(float3 positionWS, float2 spot, half3 kinds, float2 dx, float2 dy, inout half3 normal, inout half3 albedo, inout half smoothness, inout half shade, inout half stands)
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
                bool country = _Land > 0.5 && _Land < 1.5;
                half littered = 1.0;
                if (country)
                {
                    // Under the trees it is needles and moss. In the open it is tired grass, by the lake mud, and gravel where people drive.
                    half open = 1.0 - smoothstep(0.05, 0.55, kinds.b);
                    if (open > 0.01)
                    {
                        Patch grass = Look(at + 3.7, 7.0, 2.7, dx, dy);
                        grass.colour = lerp(dot(grass.colour, half3(0.3, 0.6, 0.1)).xxx, grass.colour, 0.7) * half3(0.74, 0.86, 0.56);
                        Over(ground, grass, open, at);
                    }
                    if (kinds.r > 0.01) Over(ground, Look(at, 5.0, 3.0, dx, dy), kinds.r, at);
                    if (kinds.g > 0.01) Over(ground, Look(at, 6.0, 2.0, dx, dy), kinds.g, at);
                    littered = (1.0 - kinds.r) * (1.0 - 0.7 * kinds.g) * (0.55 + 0.45 * kinds.b);
                }
                half broad = Noise(float3(at * 0.11, 4.0));
                ground.colour *= 0.78 + 0.44 * broad;
                if (_Damp.w > 0.0)
                {
                    // A line down the middle, painted years ago.
                    half worn = smoothstep(0.35, 0.62, Noise(float3(at * 1.3, 2.0)) * 0.5 + Noise(float3(at * 9.0, 3.0)) * 0.5);
                    half painted = step(abs(abs(_Land > 1.5 ? spot.y : at.x) - 0.11), 0.05) * (1.0 - 0.75 * worn) * ground.mask.r;
                    ground.colour = lerp(ground.colour, half3(0.42, 0.27, 0.05), painted * 0.8);
                }

                Patch over = Look(at + 11.3, _Earth.y, 1.9, dx, dy);
                over.colour = lerp(dot(over.colour, half3(0.3, 0.6, 0.1)).xxx * half3(1.12, 0.98, 0.78), over.colour, 0.5) * 0.85; // wet leaves are brown, not orange
                half edge = smoothstep(0.72, 1.0, max(abs(spot.x), 0.0)) * _Damp.z;
                if (_Land > 1.5 && positionWS.z > -36.0 && positionWS.z < -28.0) edge *= smoothstep(3.4, 5.6, abs(positionWS.x)); // where the street comes in, tyres keep it clear
                half drift = Noise(float3(at * 0.42, 6.0)) * 0.55 + Noise(float3(at * 2.3, 7.0)) * 0.3 + Noise(float3(at * 11.0, 8.0)) * 0.15;
                half lies = upright ? 0.0 : smoothstep(0.0, 0.16, drift - (1.0 - _Earth.z * littered) * 0.78 + edge * 0.30 + (over.mask.r - 0.7) * 0.18);
                float2 damp = country ? lerp(_Damp.xy, float2(0.6, 0.45), max(kinds.r, kinds.g * 0.4)) : _Damp.xy;
                half3 colour = lerp(ground.colour, over.colour, lies), mask = lerp(ground.mask, over.mask, lies);
                half2 bump = lerp(ground.bump, over.bump, lies);

                // It stopped raining an hour ago: hollows hold water, the rest is dark with it.
                half hollow = Noise(float3(at * float2(0.5, 0.34), 9.0)) * 0.7 + Noise(float3(at * 1.7, 2.0)) * 0.3 - (mask.r - 0.8) * 0.25;
                half pool = upright ? 0.0 : smoothstep(0.60, 0.66, hollow + (damp.x - 0.5) * 0.22) * step(0.001, damp.x) * (1.0 - lies * 0.8);
                half wet = saturate(damp.y + 0.5 * smoothstep(0.48, 0.62, hollow) * step(0.001, damp.x));
                colour *= lerp(1.0, 0.55, wet);
                albedo = lerp(colour, colour * 0.35, pool);
                smoothness = lerp(lerp((1.0 - mask.g) * 0.7, 0.62, wet * 0.8), 0.96, pool);
                shade = mask.r;
                stands = pool;
                bump *= lerp(1.0, 0.04, pool);
                if (!upright) normal = normalize(normal + float3(bump.x, 0, bump.y) * 1.1);
            }

            /// What is left of the lake: dark, almost still, with a breath of wind on it.
            void TodaysLake(float3 positionWS, inout half3 normal, inout half3 albedo, inout half smoothness, inout half shade)
            {
                float2 at = positionWS.xz;
                float far = saturate(distance(_WorldSpaceCameraPos, positionWS) / 160.0), t = _Time.y;
                float a = Noise(float3(at * float2(0.7, 1.9) + t * 0.25, t * 0.5)), b = Noise(float3(at * float2(2.6, 1.1) - t * 0.3, t * 0.7 + 9.0));
                float breeze = smoothstep(0.35, 0.75, Noise(float3(at * 0.05 + t * 0.03, 2.0)));
                normal = normalize(float3((a - 0.5) * 0.10, 1.0, (b - 0.5) * 0.10) * float3(lerp(0.25, 1.0, breeze) * (1.0 - 0.8 * far), 1.0, lerp(0.25, 1.0, breeze) * (1.0 - 0.8 * far)));
                albedo = half3(0.018, 0.024, 0.024);
                smoothness = lerp(0.97, 0.90, breeze);
                shade = 1.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS), albedo = _Tint.rgb;
                half smoothness = _Smoothness;
                half3 sky = 0;
                half daylight = 1, stands = 0;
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

                if (!drowned && _Land > 2.5) TodaysLake(input.positionWS, normal, albedo, smoothness, daylight);
                else if (!drowned && _Scan > 0.0) TodaysGround(input.positionWS, input.spot, input.kinds, dx, dy, normal, albedo, smoothness, daylight, stands);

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
                // The pools the lake left behind show what stands over them, like the lake itself.
                half close = saturate(1.4 - abs(input.positionWS.y - _MirrorHow.y) / 2.5) * stands;
                if (_MirrorHow.x > 0.0 && close > 0.01)
                {
                    half3 bounced = reflect(-lighting.viewDirectionWS, normal);
                    half4 shown = Mirrored(input.positionWS, bounced, 16.0, 0.0);
                    half3 before = GlossyEnvironmentReflection(bounced, input.positionWS, 1.0 - smoothness, daylight, lighting.normalizedScreenSpaceUV);
                    colour.rgb += (shown.rgb - before) * lerp(0.04, 1.0, Pow4(1.0 - saturate(dot(normal, lighting.viewDirectionWS)))) * shown.a * close;
                }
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

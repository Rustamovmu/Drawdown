// What a phone can afford: one sun, the nearest lamps, the light of the sky, and a mist that is a formula and not dozens of looks into the air.
// The numbers are those of a computer, so that it stays the same evening. Include it after Lighting.hlsl and TwoTowns.hlsl.
#ifndef DRAWDOWN_PHONE_HLSL
#define DRAWDOWN_PHONE_HLSL

#ifndef DRAWDOWN_AIR_NUMBERS
#define DRAWDOWN_AIR_NUMBERS
float4 _AirHaze, _AirMist, _AirColour; // Air.cs says what these are
#endif
TEXTURE2D(_AirMap);
float4 _AirArea;
float _PhoneBumps; // metres: up to there a surface has bumps. Further away nobody sees them
float _NightShare; // 1 when it is one of the nights with a moon (NightSky.cs)

// ---- fog and mist ----

float4 LandAt(float2 at) { return SAMPLE_TEXTURE2D_LOD(_AirMap, sampler_LinearClamp, (at - _AirArea.xy) * _AirArea.zw, 0); }

/// Where the mist begins: on the ground, or on the water.
float Floor(float4 land) { return max(land.r, lerp(land.r, _AirHaze.w, land.a)); }

float AboveGround(float3 at, float4 land) { return max(at.y - Floor(land), 0.0); }

/// How thick the air is in one place. The same as AirAt() on a computer, but it does not drift.
float Thick(float3 at)
{
    float4 land = LandAt(at.xz);
    float up = AboveGround(at, land);
    return _AirHaze.x * exp(-up * _AirHaze.y) * (1.0 + _AirMist.w * land.b) + _AirMist.x * land.g * 0.62 * exp(-up / max(_AirMist.y, 0.01));
}

/// The light in the mist: that of the sky, and that of the sun for whoever looks towards it. Over the lake nothing stands in its way, in the town houses do, and among trees nearly everything.
half3 InTheAir(float3 way, float4 land)
{
    float towards = dot(way, _MainLightPosition.xyz), wide = 1.3025 - 1.1 * towards;
    return _AirColour.rgb + _MainLightColor.rgb * ((0.012 + 0.017 * land.a - 0.0085 * land.b) * (1.0 + towards * towards) / (wide * sqrt(wide)));
}

/// Puts what the air adds (rgb) and what it lets through (a) together. deep: metres straight ahead.
half4 ThroughAir(float3 way, float thick, float deep, float4 land)
{
    half clear = exp(-thick), fog = unity_FogParams.x * deep;
    fog = saturate(exp2(-fog * fog));
    return half4(unity_FogColor.rgb * ((1.0 - fog) * clear) + InTheAir(way, land) * (1.0 - clear), fog * clear);
}

/// Fog and mist between the eye and a corner of a model.
half4 PhoneAir(float3 positionWS, float deep)
{
    float3 eye = _WorldSpaceCameraPos, way = positionWS - eye;
    float away = max(length(way), 0.001), ends = min(away, 90.0);
    way /= away;
    float3 middle = eye + way * (ends * 0.5);
    return ThroughAir(way, (Thick(eye) + 4.0 * Thick(middle) + Thick(eye + way * ends)) * ends / 6.0, deep, LandAt(middle.xz));
}

/// The ground is laid in large pieces, so it asks for every dot. What is the same for all of them comes from the corners: this.
/// How thick the air is where the eye is, where its mist begins, how misty it is there, and how wooded.
float4 AirAroundTheEye()
{
    float4 land = LandAt(_WorldSpaceCameraPos.xz);
    return float4(Thick(_WorldSpaceCameraPos), Floor(land), land.g, land.b);
}

/// The same as PhoneAir(), with one look instead of four. Half way there it is something between here and there.
half4 PhoneAirOnGround(float3 way, float away, float deep, float4 eye)
{
    float ends = min(away, 90.0);
    float3 there = _WorldSpaceCameraPos + way * ends;
    float4 land = LandAt(there.xz);
    float below = Floor(land);
    float2 up = max(float2((_WorldSpaceCameraPos.y + there.y - eye.y - below) * 0.5, there.y - below), 0.0);
    float2 misty = float2((eye.z + land.g) * 0.5, land.g), woods = float2((eye.w + land.b) * 0.5, land.b);
    float2 thick = _AirHaze.x * exp(-up * _AirHaze.y) * (1.0 + _AirMist.w * woods) + _AirMist.x * 0.62 * misty * exp(-up / max(_AirMist.y, 0.01));
    return ThroughAir(way, (eye.x + 4.0 * thick.x + thick.y) * ends / 6.0, deep, float4(0, 0, woods.x, land.a));
}

// ---- light ----

/// A phone counts with short numbers. To them everything above 65504 is "infinite", and the glow would spread that over half the picture.
/// A hand away from a lamp it comes to that, so from here on a lamp only dazzles.
static const float Dazzling = 2000.0;

float Glint(half3 normal, half3 view, half3 towards, float rough2)
{
    float3 between = normalize(float3(towards) + float3(view));
    float nh = saturate(dot(float3(normal), between)), lh = saturate(dot(float3(towards), between)), d = nh * nh * (rough2 - 1.0) + 1.00001;
    return min(rough2 / (d * d * max(0.1, lh * lh) * (sqrt(rough2) * 4.0 + 2.0)), 100.0);
}

/// The sky in that direction, as it shows in something smooth. Not GlossyEnvironmentReflection(): with many lamps that looks into a picture nobody has filled in.
half3 SkyThatWay(half3 way, half rough)
{
    half4 seen = SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap, way, PerceptualRoughnessToMipmapLevel(rough));
    return DecodeHDREnvironment(seen, _GlossyEnvironmentCubeMap_HDR);
}

/// Everything that shines on a surface, in the measure of the pipeline's own light. What is dull has no glints and shows no sky, only a little of its brightness.
/// sun: what of it arrives here, for whoever still needs that.
half3 PhoneLight(InputData inputData, half3 albedo, half smoothness, half metallic, half shade, out half3 sun)
{
    half3 normal = inputData.normalWS, view = inputData.viewDirectionWS, ambient = inputData.bakedGI;
    half3 bright = lerp(0.04, albedo, metallic);
    float rough = max((1.0 - smoothness) * (1.0 - smoothness), 0.03), rough2 = rough * rough;
    bool glossy = smoothness > 0.4;

    Light main = GetMainLight(TransformWorldToShadowCoord(inputData.positionWS), inputData.positionWS, half4(1, 1, 1, 1));
    // Further away than shadows are drawn, the moon would shine into every shop: there most of it is taken to be behind a house.
    sun = main.color * lerp(main.shadowAttenuation, 1.0 - 0.75 * _NightShare, GetMainLightShadowFade(inputData.positionWS));
    half3 falls = sun * saturate(dot(normal, main.direction)), shine = 0;
    half3 all = ambient * shade + falls;
    if (glossy) shine = falls * Glint(normal, view, main.direction, rough2);
    #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS);
            falls = min(lamp.color * (lamp.distanceAttenuation * saturate(dot(normal, lamp.direction))), Dazzling);
            all += falls;
            if (glossy) shine += min(falls * Glint(normal, view, lamp.direction, rough2), Dazzling);
        LIGHT_LOOP_END
    #endif

    half3 sky = ambient * 0.42; // so much of the sky things show in Pell Lake (GreyboxStreetBuilder.cs)
    if (glossy) sky = SkyThatWay(reflect(-view, normal), 1.0 - smoothness);
    half3 shows = lerp(bright, saturate(smoothness + 0.04 + 0.96 * metallic), Pow4(1.0 - saturate(dot(normal, view)))) / (rough2 + 1.0);
    return all * albedo * (0.96 - 0.96 * metallic) + shine * bright + sky * shows * shade;
}

/// The thin bright line round something dark: from the sky behind it and the low sun. The lamps are left out.
half3 EdgeOf(half3 normal, half3 view, half3 sun)
{
    half3 all = SampleSH(normalize(half3(-view.x, 0.45, -view.z))) * 0.55 + sun * saturate(dot(-view, _MainLightPosition.xyz) * 0.75 + 0.1);
    return all * pow(1.0 - saturate(dot(normal, view)), 3.5);
}

/// The bump map's own directions, worked out from how the picture lies on the surface. px, py, ux, uy: how the place and the picture change from one dot to the next.
half3 BumpedFrom(half3 bump, half3 normal, float3 px, float3 py, float2 ux, float2 uy)
{
    float3 a = cross(py, normal), b = cross(normal, px);
    float side = dot(px, a) < 0.0 ? -1.0 : 1.0;
    float3 t = (a * ux.x + b * uy.x) * side, u = (a * ux.y + b * uy.y) * side;
    float size = max(dot(t, t), dot(u, u));
    if (size < 1e-20) return normal;
    size = rsqrt(size);
    return normalize(t * size * bump.x + u * size * bump.y + normal * max(bump.z, 0.05));
}

/// 1 close by, and nothing from where bumps are no longer drawn.
half WithBumps(float away) { return saturate(2.0 - 2.0 * away / max(_PhoneBumps, 0.01)); }
#endif

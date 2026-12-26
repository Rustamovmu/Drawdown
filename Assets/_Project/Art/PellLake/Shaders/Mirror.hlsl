// What still water shows. Mirror.cs draws the picture; the lake and the pools near it look into it with this.
#ifndef DRAWDOWN_MIRROR
#define DRAWDOWN_MIRROR

TEXTURE2D(_MirrorMap);
float4x4 _MirrorFrom; // from a place in the world to a place in that picture
float4 _MirrorHow;    // how much of it there is, and how high the water stands

// The mist the look goes through on its way up again (Air.cs says what these are).
#ifndef DRAWDOWN_AIR_NUMBERS
#define DRAWDOWN_AIR_NUMBERS
float4 _AirHaze, _AirMist, _AirColour;
#endif

/// bounced: the way the look goes after the water. reach: about how far away the things are that stand behind it.
/// The last number says how much of the picture there is at all.
half4 Mirrored(float3 positionWS, half3 bounced, float reach, float blur)
{
    float4 at = mul(_MirrorFrom, float4(positionWS + bounced * reach, 1.0));
    float2 uv = at.xy / max(at.w, 0.001);
    float2 rim = min(uv, 1.0 - uv);
    half there = _MirrorHow.x * step(0.001, at.w) * smoothstep(0.0, 0.03, min(rim.x, rim.y));
    half3 shown = SAMPLE_TEXTURE2D_LOD(_MirrorMap, sampler_TrilinearClamp, saturate(uv), blur).rgb;

    // Mist lies on the water, so a flat look goes through all of it a second time.
    float climbs = max(bounced.y, 0.004), end = 90.0 * climbs;
    float thick = _AirHaze.x / _AirHaze.y * (1.0 - exp(-end * _AirHaze.y)) + _AirMist.x * _AirMist.y * 0.62 * (1.0 - exp(-end / _AirMist.y));
    half clear = _AirHaze.y > 0.0 ? exp(-thick / climbs) : 1.0;
    return half4(lerp(_AirColour.rgb, shown, clear), there);
}

/// One dot on the screen holds many small waves that lean this way and that: they draw everything out into streaks towards whoever looks.
half4 MirroredByWaves(float3 positionWS, half3 view, half3 normal, half lean, float reach, float blur, float2 pixel)
{
    half3 along = normalize(half3(view.x, 0.0, view.z) + 0.0001);
    half4 all = 0.0;
    float first = InterleavedGradientNoise(pixel, 0);
    for (int i = 0; i < 4; i++)
    {
        half3 bounced = reflect(-view, normalize(normal + along * (lean * ((i + first) * 0.5 - 1.0))));
        bounced.y = abs(bounced.y);
        all += Mirrored(positionWS, bounced, reach, blur);
    }
    return all * 0.25;
}
#endif

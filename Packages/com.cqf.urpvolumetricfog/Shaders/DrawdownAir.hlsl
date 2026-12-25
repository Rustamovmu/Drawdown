#ifndef DRAWDOWN_AIR_INCLUDED
#define DRAWDOWN_AIR_INCLUDED

// Added for Drawdown, not part of the original package: what is in the air at one place.
// The map knows how high the ground is, how much mist lies there and how many trees stand in the way of the sun.
TEXTURE2D(_AirMap);
float4 _AirArea;  // west, south, 1 / width, 1 / depth
float4 _AirHaze;  // how thick, how quickly it thins out upwards, how far the sun's shadows reach, and how high the lake stands
float4 _AirMist;  // how thick, how deep it lies, how fast it drifts, and how much thicker the haze is between trees
float4 _AirColour; // the light that comes from everywhere

struct Air
{
    float thick;
    float trees;
};

float Drift(float3 p)
{
    float2 q = p.xz * 0.055 + float2(0.7, 0.4) * (_Time.y * _AirMist.z);
    return sin(q.x + 1.7 * sin(q.y * 1.3 + p.y * 0.35)) * sin(q.y * 0.9 + 1.4 * sin(q.x * 0.8 - p.y * 0.2));
}

bool AirOverWater(float3 p)
{
    float4 land = SAMPLE_TEXTURE2D_LOD(_AirMap, sampler_LinearClamp, (p.xz - _AirArea.xy) * _AirArea.zw, 0);
    return land.a > 0.5 && land.r < _AirHaze.w;
}

Air AirAt(float3 p)
{
    Air air;
    float4 land = SAMPLE_TEXTURE2D_LOD(_AirMap, sampler_LinearClamp, (p.xz - _AirArea.xy) * _AirArea.zw, 0);
    float up = max(p.y - max(land.r, lerp(land.r, _AirHaze.w, land.a)), 0.0); // it lies on the water, not on the bottom
    air.thick = _AirHaze.x * exp(-up * _AirHaze.y) * (1.0 + _AirMist.w * land.b) + _AirMist.x * land.g * exp(-up / _AirMist.y) * (0.62 + 0.5 * Drift(p));
    air.trees = land.b;
    return air;
}

#endif

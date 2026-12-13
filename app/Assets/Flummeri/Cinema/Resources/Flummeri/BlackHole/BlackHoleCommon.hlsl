// What the disk and its lensed image share: the streaming gas's look, so the
// arcs over and under the shadow read as the same disk bent round it.
#ifndef FLUMMERI_BLACK_HOLE_COMMON
#define FLUMMERI_BLACK_HOLE_COMMON

TEXTURE2D(_Streaks);
SAMPLER(sampler_Streaks);

CBUFFER_START(UnityPerMaterial)
    float _Repeat;
    float _Speed;
    float _Brightness;
    float4 _Hot;
    float4 _Warm;
    float4 _Cool;
    float _Shadow;
    float _TopWidth;
    float _BottomWidth;
    float _Horizon;
    float _SweepUp;
    float _SweepDown;
    float _SweepReach;
CBUFFER_END

// round: 0..1 the way round; across: 0 at the inner edge, 1 at the outer;
// orbit: how far out, for the speed (inner gas orbits faster, as Kepler's).
// Returns premultiplied light and how much the gas hides what's behind it.
float4 Gas(float round, float across, float orbit)
{
    float spin = _Time.y * _Speed / pow(max(orbit, 0.01), 1.5);
    float main = SAMPLE_TEXTURE2D(_Streaks, sampler_Streaks, float2(round * _Repeat + spin, across)).r;
    float fine = SAMPLE_TEXTURE2D(_Streaks, sampler_Streaks, float2(round * _Repeat * 2.3 - spin * 0.6 + 0.37, across * 0.6 + 0.2)).r;
    float streaks = pow(saturate(main * 0.8 + fine * 0.4), 2.2) * 2.0;
    float heat = pow(saturate(1.0 - across), 2.0);
    float3 colour = lerp(lerp(_Cool.rgb, _Warm.rgb, pow(saturate(1.0 - across), 1.5)), _Hot.rgb, heat);
    float3 light = colour * streaks * (0.05 + 0.95 * heat) * _Brightness;
    float cover = saturate(0.55 + streaks * 0.6);
    return float4(light, cover);
}

#endif

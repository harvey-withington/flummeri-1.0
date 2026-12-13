// The disk's far side, bent by gravity over the top of the shadow and
// (thinner) under it, with the thin photon ring at the shadow's edge. Not
// simulated: drawn on a square facing the viewer, centred on the hole, its
// uv's middle the hole's centre and _Shadow the shadow's radius in uv halves.
Shader "Flummeri/BlackHole/Halo"
{
    Properties
    {
        _Streaks ("Streaks", 2D) = "white" {}
        _Repeat ("Times round", Float) = 6
        _Speed ("Speed", Float) = 0.008
        _Brightness ("Brightness", Float) = 1.6
        _Hot ("Hot", Color) = (1, 0.86, 0.62, 1)
        _Warm ("Warm", Color) = (1, 0.45, 0.12, 1)
        _Cool ("Cool", Color) = (0.3, 0.05, 0.015, 1)
        _Shadow ("Shadow radius", Float) = 0.6
        _TopWidth ("Arc width over the top", Float) = 0.4
        _BottomWidth ("Arc width underneath", Float) = 0.12
        _Horizon ("Disk's horizon (shadow radii)", Float) = 0.02
        _SweepUp ("Sweep's rise beside the shadow", Float) = 1.0
        _SweepDown ("Sweep's drop beside the shadow", Float) = 0.22
        _SweepReach ("How far out the sweep falls away", Float) = 0.4
    }

    SubShader
    {
        // Before the disk, which passes in front of its lower arc.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-510" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BlackHoleCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv * 2.0 - 1.0;
                float length_ = max(length(p), 1e-4);
                float radius = length_ / _Shadow; // 1 at the shadow's edge
                float up = p.y / length_;         // the sine of the angle round

                // The arc: wide over the top, thin underneath.
                float width = lerp(_BottomWidth, _TopWidth, smoothstep(-1.0, 1.0, up));
                float across = (radius - 1.03) / width;
                float arc = smoothstep(0.0, 0.1, across) * (1.0 - smoothstep(0.35, 1.0, across));
                float round = atan2(p.y, p.x) / (2.0 * PI) + 0.5;
                float4 gas = Gas(round, saturate(across), 0.35 + saturate(across)) * arc;

                // The disk's far side swept up into the arc: a band along the horizon either
                // side of the shadow, rising steeply where it meets the shadow and thinning
                // outwards into the disk itself. Its streaks follow its own curves (lines of
                // equal level), flat out in the disk and bending up into the arc by the shadow.
                float2 q = p / _Shadow;
                float out_ = max(abs(q.x) - 1.0, 0.0);
                float above = q.y - _Horizon;
                float height = 0.03 + (above > 0.0 ? _SweepUp : _SweepDown) * exp(-out_ / _SweepReach);
                float level = abs(above) / height;
                float sweep = (1.0 - smoothstep(0.2, 1.0, level)) * (1.0 - smoothstep(0.9, 1.7, out_)) * step(1.0, radius);
                float4 swept = Gas(q.x * 0.05, saturate(level), 0.35 + out_) * sweep;
                gas = gas + swept * (1.0 - gas.a);

                // A soft glow round the shadow and along the disk's horizon, the way bright
                // light blooms on film, binding the arc, the sweep and the disk into one.
                float outside = step(1.0, radius);
                float bloom = exp(-(radius - 1.0) / 0.35) * 0.35 + exp(-abs(above) / 0.12) * exp(-out_ / 0.9) * 0.3;
                gas.rgb += lerp(_Warm.rgb, _Hot.rgb, 0.5) * bloom * outside * _Brightness * 0.4;

                // The photon ring: light that orbited the hole before escaping, hugging the shadow.
                float ring = exp(-pow((radius - 1.006) / 0.006, 2.0));
                gas.rgb += _Hot.rgb * ring * _Brightness * 0.9;
                gas.a = saturate(gas.a + ring);
                return half4(gas);
            }
            ENDHLSL
        }
    }
}

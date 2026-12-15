// A ship's glass, seen from inside: nearly clear with faint panel lines, and
// darkening as _Tint goes to 1 to dim everything outside it nearly to black,
// the lines fading almost away. Drawn after the
// surroundings and before the screen's window, which cuts through it, so the
// film itself is never tinted.
Shader "Flummeri/Glass"
{
    Properties
    {
        _Tint ("Tint", Range(0, 1)) = 0
        _Clear ("Clear", Color) = (0.3, 0.45, 0.7, 0.01)
        _Tinted ("Tinted", Color) = (0.002, 0.002, 0.004, 0.97)
        _Lines ("Panel lines", Color) = (0.5, 0.7, 1, 0.07)
        _Panels ("Panels round, panels up", Vector) = (16, 6, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-300" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Tint;
                float4 _Clear;
                float4 _Tinted;
                float4 _Lines;
                float4 _Panels;
            CBUFFER_END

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

            float Lines(float value)
            {
                float distance = abs(frac(value) - 0.5) * 2.0; // 1 on a line
                return 1.0 - smoothstep(0.0, fwidth(value) * 2.0, 1.0 - distance);
            }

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
                float4 glass = lerp(_Clear, _Tinted, _Tint);
                float lines = max(Lines(input.uv.x * _Panels.x), Lines(input.uv.y * _Panels.y * 2.0)) * _Lines.a * (1.0 - _Tint * 0.92);
                float alpha = max(glass.a, lines);
                float3 colour = lerp(glass.rgb, _Lines.rgb, saturate(lines / max(alpha, 1e-4)));
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}

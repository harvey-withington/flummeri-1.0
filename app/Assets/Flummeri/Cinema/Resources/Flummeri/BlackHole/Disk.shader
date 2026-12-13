// The accretion disk: a flat ring (uv.x round it, uv.y from the inner edge
// out) of streaks sliding round, the inner parts faster, white-hot at the
// inner edge and cooling to red outwards. Glowing gas that hides the stars
// behind it (premultiplied), keeping the eye buffer's alpha.
Shader "Flummeri/BlackHole/Disk"
{
    Properties
    {
        _Streaks ("Streaks", 2D) = "white" {}
        _Repeat ("Times round", Float) = 12
        _Speed ("Speed", Float) = 0.008
        _Brightness ("Brightness", Float) = 1.6
        _Hot ("Hot", Color) = (1, 0.86, 0.62, 1)
        _Warm ("Warm", Color) = (1, 0.45, 0.12, 1)
        _Cool ("Cool", Color) = (0.3, 0.05, 0.015, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-500" "RenderPipeline" = "UniversalPipeline" }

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
                float across = input.uv.y;
                float edges = smoothstep(0.0, 0.04, across) * (1.0 - smoothstep(0.7, 1.0, across));
                return half4(Gas(input.uv.x, across, 0.35 + across) * edges);
            }
            ENDHLSL
        }
    }
}

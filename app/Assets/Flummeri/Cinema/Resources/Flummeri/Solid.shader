// An unlit solid surface for environments (a black hole's shadow, a ship's
// deck): one colour, with an optional glowing rim and faint rings on a disc
// whose uv.x runs from its centre (0) to its edge (1). _Level (1 full, 0 off)
// turns its light down, as a ship's neon dims while the film plays. Opaque, alpha 1.
Shader "Flummeri/Solid"
{
    Properties
    {
        _Color ("Colour", Color) = (0, 0, 0, 1)
        _RimColor ("Rim colour", Color) = (0, 0, 0, 1)
        _RimWidth ("Rim width", Float) = 0
        _Rings ("Rings", Float) = 0
        _RingColor ("Ring colour", Color) = (0, 0, 0, 1)
        _Level ("Light level", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _RimColor;
                float _RimWidth;
                float _Rings;
                float4 _RingColor;
                float _Level;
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
                float out_ = input.uv.x;
                float3 colour = _Color.rgb;
                if (_Rings > 0.0)
                {
                    float ring = abs(frac(out_ * _Rings) - 0.5) * 2.0;
                    float line_ = 1.0 - smoothstep(0.0, fwidth(out_ * _Rings) * 2.0, 1.0 - ring);
                    colour += _RingColor.rgb * line_;
                }

                if (_RimWidth > 0.0)
                {
                    colour += _RimColor.rgb * smoothstep(1.0 - _RimWidth, 1.0, out_);
                }

                return half4(colour * _Level, 1.0);
            }
            ENDHLSL
        }
    }
}

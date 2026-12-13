// Dark metal for a ship's frame and fittings, lit cheaply without lights: a
// base colour, the glow of whatever the environment's light is (_GlowColor,
// from _GlowDirection in world space) on the faces turned to it, and a thin
// rim where a surface turns away from the eye. Opaque, alpha 1.
Shader "Flummeri/Metal"
{
    Properties
    {
        _Color ("Colour", Color) = (0.035, 0.035, 0.04, 1)
        _GlowColor ("Glow", Color) = (1, 0.55, 0.2, 1)
        _GlowDirection ("Glow comes from (world)", Vector) = (0, 0, 1, 0)
        _RimColor ("Rim", Color) = (0.14, 0.15, 0.18, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _GlowColor;
                float4 _GlowDirection;
                float4 _RimColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 normal = normalize(input.normalWS);
                float3 toEye = normalize(GetCameraPositionWS() - input.positionWS);
                float glow = pow(saturate(dot(normal, normalize(_GlowDirection.xyz))), 2.0);
                float rim = pow(1.0 - saturate(dot(normal, toEye)), 3.0);
                float3 colour = _Color.rgb + _GlowColor.rgb * glow * 0.6 + _RimColor.rgb * rim * 0.5;
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}

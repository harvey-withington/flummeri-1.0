// The sky round the black hole: the galaxy's glow from a texture, and stars
// placed procedurally per direction so they stay pin-sharp at any resolution.
// Drawn first and opaque (alpha 1), so the eye buffer hides the empty
// compositor behind it everywhere but the screen's window.
Shader "Flummeri/BlackHole/Sky"
{
    Properties
    {
        _Galaxy ("Galaxy", 2D) = "black" {}
        _StarBrightness ("Star brightness", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Galaxy);
            SAMPLER(sampler_Galaxy);

            CBUFFER_START(UnityPerMaterial)
                float4 _Galaxy_ST;
                float _StarBrightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // One star at most per cell of a grid over the sphere, kept off the
            // cell's edges so only this cell need be looked at.
            float3 Stars(float3 direction, float cells, float density, float size)
            {
                float3 cell = floor(direction * cells);
                float3 chance = Hash33(cell);
                float3 star = normalize(cell + 0.25 + 0.5 * Hash33(cell + 17.13));
                float distance = length(star - direction);
                float shine = (1.0 - smoothstep(0.0, size, distance)) * step(chance.x, density);
                float3 colour = lerp(float3(0.7, 0.8, 1.0), float3(1.0, 0.85, 0.65), chance.z);
                return colour * shine * (0.25 + chance.y * chance.y * 1.5);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float2 uv = float2(atan2(direction.x, direction.z) / (2.0 * PI) + 0.5, asin(direction.y) / PI + 0.5);
                float3 colour = SAMPLE_TEXTURE2D(_Galaxy, sampler_Galaxy, uv).rgb;
                float3 stars = Stars(direction, 260.0, 0.08, 0.0012) * 0.8 + Stars(direction, 70.0, 0.2, 0.002) * 1.4;
                return half4(colour + stars * _StarBrightness, 1.0);
            }
            ENDHLSL
        }
    }
}

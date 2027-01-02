// The crown of a tree between the camera and the player: a sieve of pixels, through which everything behind it is seen. WallCutaway uses it.
Shader "ProjectZ/TreeFade"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Share ("Share of the pixels that are left", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Share;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 place : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.place = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Every pixel of a square of four by four goes at another moment.
                static const float sieve[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                uint2 pixel = uint2(input.position.xy) % 4;
                clip(_Share - (sieve[pixel.y * 4 + pixel.x] + 0.5) / 16.0);

                float3 normal = normalize(input.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                // shortcut: lamps and fires do not light it, add them when somebody notices.
                half3 light = SampleSH(normal) + sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * saturate(dot(normal, sun.direction)));
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb * light;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}

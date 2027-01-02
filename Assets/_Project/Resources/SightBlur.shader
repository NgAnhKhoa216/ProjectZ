// What lies behind the back of the player: the picture again, as through a pane of frosted glass. Sight draws it.
Shader "ProjectZ/SightBlur"
{
    Properties
    {
        _Middle ("Middle of the body, next to the camera", Vector) = (0, 0, 0, 0)
        _Light ("Less at night", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Blur"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            #define SAMPLES 16

            CBUFFER_START(UnityPerMaterial)
                float4 _Middle;
                float _Light;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 place : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.color = input.color;
                output.place = input.position.xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // The body itself is sharp, and so is what touches it, or it would have a ghost around it.
                float blur = smoothstep(0.9, 2.6, length(input.place - _Middle.xy));
                float2 middle = GetNormalizedScreenSpaceUV(input.position);
                float2 shape = float2(_ScreenParams.y / _ScreenParams.x, 1.0);
                // A part of the height of the screen, so that it looks the same on every screen.
                float2 reach = shape * (0.0065 * blur);
                float3 sum = 0;
                for (int i = 0; i < SAMPLES; i++)
                {
                    float turn = i * 2.3999632;
                    sum += SampleSceneColor(middle + float2(cos(turn), sin(turn)) * sqrt((i + 0.5) / SAMPLES) * reach);
                }

                float3 color = sum / SAMPLES;
                // Light that the pane takes away, and its tint.
                color = lerp(color, dot(color, float3(0.2126, 0.7152, 0.0722)).xxx, 0.15) * float3(0.8, 0.86, 0.88) * _Light;
                // The cut edge of the glass catches the light.
                float alpha = input.color.a;
                float edge = 1.0 - smoothstep(0.0, 1.6, abs(alpha - 0.5) / max(fwidth(alpha), 0.0001));
                color += (color * 0.9 + 0.05) * edge * blur;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

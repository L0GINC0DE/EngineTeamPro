Shader "DLJ/2D/Player Confirm Pulse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _PixelUVSize ("Pixel UV Size", Vector) = (0, 0, 0, 0)
        [HideInInspector] _TargetOutlineColor ("Target Outline Color", Color) = (0, 0, 0, 0)
        _Progress ("Progress", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex PulseVertex
            #pragma fragment PulseFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes { COMMON_2D_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PixelUVSize;
                half4 _TargetOutlineColor;
                float _Progress;
            CBUFFER_END

            static const float2 Directions[16] = {
                float2(1, 0), float2(.924, .383), float2(.707, .707), float2(.383, .924),
                float2(0, 1), float2(-.383, .924), float2(-.707, .707), float2(-.924, .383),
                float2(-1, 0), float2(-.924, -.383), float2(-.707, -.707), float2(-.383, -.924),
                float2(0, -1), float2(.383, -.924), float2(.707, -.707), float2(.924, -.383)
            };

            static const float2 TargetOutlineOffsets[12] = {
                float2(0, 2),
                float2(-1, 1), float2(0, 1), float2(1, 1),
                float2(-2, 0), float2(-1, 0), float2(1, 0), float2(2, 0),
                float2(-1, -1), float2(0, -1), float2(1, -1),
                float2(0, -2)
            };

            Varyings PulseVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                return CommonUnlitVertex(input);
            }

            half SpriteAlpha(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, uv).a;
            }

            half TargetPixel(float2 uv)
            {
                return step(0.5h, SAMPLE_TEXTURE2D(_MainTex, sampler_PointClamp, uv).a);
            }

            half4 PulseFragment(Varyings input) : SV_Target
            {
                if (_TargetOutlineColor.a > 0.0h)
                {
                    half insideTarget = TargetPixel(input.uv);
                    half outsideTarget = insideTarget;
                    [unroll]
                    for (int i = 0; i < 12; i++)
                        outsideTarget = max(outsideTarget, TargetPixel(input.uv + _PixelUVSize.xy * TargetOutlineOffsets[i]));

                    return half4(_TargetOutlineColor.rgb, outsideTarget - insideTarget);
                }

                const float remaining = 1.0 - _Progress;
                const float spread = 1.0 - remaining * remaining;
                const float outerRadius = lerp(1.4, 7.5, spread);
                const float innerRadius = max(0.0, outerRadius - lerp(1.7, 1.1, spread));
                half inside = SpriteAlpha(input.uv);
                half outside = 0.0h;

                // Subtract the smaller dilation to leave the moving contour hollow.
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float2 texel = _PixelUVSize.xy * Directions[i];
                    inside = max(inside, SpriteAlpha(input.uv + texel * (innerRadius * 0.5)));
                    inside = max(inside, SpriteAlpha(input.uv + texel * innerRadius));
                    outside = max(outside, SpriteAlpha(input.uv + texel * outerRadius));
                }

                half alpha = saturate(outside - inside) * (1.0h - smoothstep(0.12h, 1.0h, _Progress));
                half3 color = lerp(half3(1.0h, 1.0h, 1.0h), half3(0.58h, 0.80h, 1.0h), spread);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

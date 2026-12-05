Shader "TAE/2D/Running Bullet Silhouette"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _ShadowTone ("Shadow Brightness", Range(0, 1)) = 0.28
        _MidTone ("Midtone Brightness", Range(0, 1)) = 0.62
        _AlphaCutoff ("Silhouette Cutoff", Range(0.01, 0.99)) = 0.35
        _RimStrength ("Inner Rim Strength", Range(0, 1)) = 0.85
        _RimWidth ("Inner Rim Width (Texels)", Range(1, 4)) = 1
        _ShadowThreshold ("Shadow Threshold", Range(0, 0.5)) = 0.24
        _HighlightThreshold ("Highlight Threshold", Range(0.5, 1)) = 0.68
        _Emission ("Emission", Range(0, 8)) = 2.5
        _RimEmission ("Rim Emission", Range(0, 8)) = 3.2
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _MainTex_TexelSize;
                half _ShadowTone;
                half _MidTone;
                half _AlphaCutoff;
                half _RimStrength;
                half _RimWidth;
                half _ShadowThreshold;
                half _HighlightThreshold;
                half _Emission;
                half _RimEmission;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(texel.a - _AlphaCutoff);

                half brightness = dot(texel.rgb, half3(0.2126h, 0.7152h, 0.0722h));
                half tone = brightness < _ShadowThreshold ? _ShadowTone
                    : (brightness < _HighlightThreshold ? _MidTone : 1.0h);

                float2 pixel = _MainTex_TexelSize.xy * _RimWidth;
                half neighborAlpha = min(
                    min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(pixel.x, 0)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(pixel.x, 0)).a),
                    min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, pixel.y)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(0, pixel.y)).a));
                half rim = (1.0h - step(_AlphaCutoff, neighborAlpha)) * _RimStrength;
                half pulse = 0.92h + 0.08h * sin(_Time.y * 11.0);
                half emission = lerp(tone * _Emission, _RimEmission * pulse, rim);
                return half4(input.color.rgb * emission, input.color.a * texel.a);
            }
            ENDHLSL
        }
    }
}

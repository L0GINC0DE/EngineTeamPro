Shader "EngineTeamPro/Side Scrolling Background"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ScrollSpeed ("Horizontal Speed (Repeats per Second)", Float) = 0.1
        _VisualOffsetY ("Vertical Visual Offset", Float) = 0
        _StripeStrength ("Stripe Strength", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "CanUseSpriteAtlas" = "False"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _ScrollSpeed;
                float _VisualOffsetY;
                float _StripeStrength;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS_SHARED
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                SetUpSpriteInstanceProperties();

                float3 positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                positionOS.y += _VisualOffsetY;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = input.uv;
                output.uv.x += frac(_Time.y * _ScrollSpeed);
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
                    float2(frac(input.uv.x), input.uv.y)) * input.color;
                // Keep motion visible on the test scene's flat background sprite.
                float stripe = smoothstep(0.65, 0.95, cos(6.2831853 * (input.uv.x * 12.0 + input.uv.y)));
                color.rgb *= 1.0 - stripe * _StripeStrength;
                return color;
            }
            ENDHLSL
        }
    }
}

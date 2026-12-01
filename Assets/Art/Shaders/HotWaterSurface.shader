Shader "RestaurantVirtualTraining/HotWaterSurface"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.62, 0.72, 0.76, 0.42)
        _HighlightColor ("Surface Sheen Color", Color) = (0.85, 0.91, 0.94, 0.25)
        _RippleSpeed ("Ripple Speed", Range(0.0, 4.0)) = 1.15
        _RippleScale ("Ripple Scale", Range(1.0, 40.0)) = 16.0
        _RippleStrength ("Ripple Strength", Range(0.0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "HotWaterForward"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 posWS      : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
                float3 normalWS   : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HighlightColor;
                half _RippleSpeed;
                half _RippleScale;
                half _RippleStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.posWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posInputs.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                // 轻量同心圆 + 交叉微波纹（零贴图依赖，URP 17.4 原生兼容）
                float2 centered = (IN.uv - 0.5) * 2.0;
                float radial = length(centered);
                float wave1 = sin(radial * _RippleScale - t * 2.4);
                float wave2 = cos((IN.posWS.x * 28.0 + IN.posWS.z * 24.0) + t * 1.7);
                float ripple = (wave1 * 0.6 + wave2 * 0.4) * 0.5 + 0.5;

                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);
                half fresnel = pow(1.0 - saturate(dot(N, V)), 3.0);

                half sheen = (ripple * 0.55 + fresnel * 0.45) * _RippleStrength;
                half3 col = lerp(_BaseColor.rgb, _HighlightColor.rgb, saturate(sheen));
                half alpha = saturate(_BaseColor.a + sheen * _HighlightColor.a * 0.35);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

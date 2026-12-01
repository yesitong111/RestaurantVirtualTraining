Shader "RestaurantVirtualTraining/InteractionRimHighlight"
{
    Properties
    {
        [HDR] _HighlightColor ("Highlight Color", Color) = (0.35, 0.85, 1.0, 1.0)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.2
        _BaseFill ("Base Fill", Range(0.0, 0.35)) = 0.08
        _HighlightIntensity ("Intensity", Range(0.0, 2.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "RimHighlight"
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _HighlightColor;
                half _RimPower;
                half _BaseFill;
                half _HighlightIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // 沿法线微外扩 0.3mm 避免与原网格 Z-fighting
                float3 posOS = IN.positionOS.xyz + normalize(IN.normalOS) * 0.0003;
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posInputs.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);
                half ndotv = saturate(dot(N, V));
                half rim = pow(1.0 - ndotv, _RimPower);
                half alpha = saturate((rim + _BaseFill) * _HighlightIntensity);
                return half4(_HighlightColor.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}

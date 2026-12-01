Shader "RestaurantVirtualTraining/SoftRiceNoodle"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.975, 0.96, 0.905, 1.0)
        _ShadowTint ("Soft Subsurface Tint", Color) = (0.83, 0.80, 0.73, 1.0)
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.65
        _SpecularStrength ("Specular Strength", Range(0.0, 1.0)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "SoftNoodleForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 posWS      : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half _Smoothness;
                half _SpecularStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.posWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);

                // Half-Lambert wrap lighting：消除细密米线背光死黑与远景子像素黑点噪点，同时保留柔和立体层次
                half ndotl = dot(N, L) * 0.5h + 0.5h;
                half wrap = smoothstep(0.05h, 0.95h, ndotl);
                half3 diffuse = lerp(_ShadowTint.rgb, _BaseColor.rgb, wrap);

                // 湿润米线柔和微高光
                half3 H = normalize(L + V);
                half specExp = lerp(8.0h, 64.0h, _Smoothness);
                half spec = pow(saturate(dot(N, H)), specExp) * _SpecularStrength;

                half3 color = diffuse * (0.35h + 0.65h * mainLight.color) + spec * mainLight.color;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}

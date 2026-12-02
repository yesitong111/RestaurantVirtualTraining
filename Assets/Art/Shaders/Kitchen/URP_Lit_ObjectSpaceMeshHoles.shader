Shader "Restaurant/URP Lit ObjectSpace Mesh Holes"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.78, 0.80, 0.82, 1)
        _Metallic("Metallic", Range(0,1)) = 0.85
        _Smoothness("Smoothness", Range(0,1)) = 0.45
        _HoleScale("Hole Scale", Float) = 45
        _HoleRadius("Hole Radius", Range(0.05,0.49)) = 0.32
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="TransparentCutout"
            "Queue"="AlphaTest"
        }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Metallic;
                float _Smoothness;
                float _HoleScale;
                float _HoleRadius;
                float _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(v.normalOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.positionOS = v.positionOS.xyz;
                o.normalWS = nrm.normalWS;
                return o;
            }

            // Cheap 2D hole grid in object space (matches Blender Voronoi-ish perforated look)
            float MeshAlpha(float3 posOS)
            {
                // Project to dominant plane by absolute normal approximation via derivatives alternatives:
                // Use XY / XZ / YZ grids blended by normal.
                float3 n = abs(normalize(cross(ddx(posOS), ddy(posOS))));
                float2 uv =
                    (n.y >= n.x && n.y >= n.z) ? posOS.xz :
                    (n.x >= n.z) ? posOS.yz : posOS.xy;
                float2 cell = frac(uv * _HoleScale) - 0.5;
                float d = length(cell);
                return d > _HoleRadius ? 1.0 : 0.0;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float alpha = MeshAlpha(i.positionOS);
                clip(alpha - _Cutoff);

                float3 n = normalize(i.normalWS);
                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(n, mainLight.direction));
                float3 color = _BaseColor.rgb * (0.25 + 0.75 * ndotl);
                // cheap metal tint
                color = lerp(color, color * 1.05, _Metallic);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

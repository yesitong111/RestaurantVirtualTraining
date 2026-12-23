Shader "Hidden/Training/GuideSilhouette"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off
        Pass
        {
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _RegionCenter, _RegionExtent;
            struct MaskData { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
            MaskData MaskVertex(float3 positionOS : POSITION)
            {
                MaskData o;
                o.world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }
            half4 MaskFragment(MaskData i) : SV_Target
            {
                float3 offset = (i.world - _RegionCenter.xyz) / _RegionExtent.xyz;
                clip(1 - abs(offset.y));
                clip(1 - dot(offset.xz, offset.xz));
                return 1;
            }
            ENDHLSL
        }
        Pass
        {
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Glow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 _Tint;
            half Mask(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).r;
            }
            half4 Glow(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 px = clamp(_ScaledScreenParams.y / 900.0, .8, 1.8) / _ScaledScreenParams.xy;
                half center = Mask(uv);
                half edge = 0, halo = 0;
                const float2 dirs[8] = {float2(1,0),float2(-1,0),float2(0,1),float2(0,-1),
                    float2(.707,.707),float2(-.707,.707),float2(.707,-.707),float2(-.707,-.707)};
                [unroll] for(int n=0;n<8;n++)
                {
                    float2 d = px * dirs[n];
                    edge = max(edge, Mask(uv + d * 2.4));
                    halo += Mask(uv + d * 4.3) + .48 * Mask(uv + d * 7.2);
                }
                half opacity = lerp(saturate(edge + halo * .105), .055, center);
                return half4(_Tint.rgb, opacity * _Tint.a);
            }
            ENDHLSL
        }
    }
}

Shader "Pingge/Workshop"
{
 SubShader
 {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #pragma target 3.5
   float4 _Origin, _Shadow[8], _Footprint[8];
   float _Count;
   float4 _CoatColor;
   struct V {float4 clip:SV_POSITION;float3 normal:TEXCOORD0;float3 local:TEXCOORD1;float4 color:COLOR;float3 pos:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 color:COLOR){
    V o;
    o.clip=TransformObjectToHClip(p);
    o.normal=TransformObjectToWorldNormal(n);
    o.local=p;
    o.pos=TransformObjectToWorld(p)-_Origin.xyz;
    o.color=color;
    if(color.a>.135 && color.a<.145 && _CoatColor.a>0) o.color.rgb=_CoatColor.rgb;
    return o;
   }
   half4 frag(V i):SV_Target{
    float3 n=normalize(i.normal),v=normalize(UNITY_MATRIX_V[2].xyz);
    float3 light=normalize(float3(-.46,.87,-.48));
    float3 r=reflect(-v,n);
    float metal=i.color.a;
    float spec=pow(saturate(dot(r,light)),35);
    float rim=pow(1-saturate(abs(dot(n,v))),3);
    float3 c=i.color.rgb*(.47+.22*n.y+.38*saturate(dot(n,light)));
    if(metal>.98){
     float x=i.local.x*62;
     float y=i.local.z*758+sin(x)*1.7+cos(x*.28)*4;
     c*=.97+.055*sin(y)+.025*cos(y*3.3);
    }else if(metal>.55){
     float reflection=.47+.26*r.y+.25*sin(7*r.x+4*r.y)+.13*sin(14*r.z);
     c=lerp(c,c*(.36+reflection)+.38*pow(saturate(reflection),6),.82);
    }
    float ambient=1;
    for (int j=0; j<(int)_Count; j++){
     float gap=max(0,_Shadow[j].z-i.pos.y);
     float2 offset=(i.pos.xz-_Shadow[j].xy-gap*.14)/(_Footprint[j].zw+gap*.25);
     ambient*=1-.55*saturate(1-gap*2.4)*pow(saturate(1-dot(offset,offset)),1.6);
    }
    // Matte skin in the instructional meshes. Preserve the metal and timber responses.
    bool skin=metal>.11 && metal<.145;
    if(skin)c=i.color.rgb*(.39+.16*n.y+.51*saturate(dot(n,light)));
    return half4((c+spec*(skin ? .033 : .19)+rim*.055)*max(.37,ambient),1);
   }
   ENDHLSL
  }
 }
}

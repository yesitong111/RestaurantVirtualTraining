Shader "Kitchen/Simmer"
{
 Properties {
  _BaseColor("Stock",Color)=(1,.67,.21,.85)
  _Heat("Heat",Range(0,1))=.45
  _Impact("Pour",Range(0,1))=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float _Heat, _Impact;
   CBUFFER_END
   struct V {float4 clipPos:SV_POSITION;float3 world:TEXCOORD0;float3 obj:TEXCOORD1;};
   V vert(float3 pos:POSITION){
    V o;
    o.world=TransformObjectToWorld(pos);
    o.obj=pos;
    o.clipPos=TransformWorldToHClip(o.world);
    return o;
   }
   float2 hash(float2 p){
    float3 a=frac(p.xyx*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.xx+a.yz)*a.zy);
   }
   half4 frag(V i):SV_Target{
    float2 p=i.world.xz;
    float t=_Time.y;
    float gold=smoothstep(.02,.35,_BaseColor.r-_BaseColor.b);
    float h=_Heat*gold;
    float2 q=p*85;
    float2 ripple=sin(q.yx*.83+t*1.4+cos(q*1.5-t))+sin(q*1.74-t*2.1+sin(q.yx*1.17));
    float r=length(i.obj.xz);
    ripple+=_Impact*2.4*sin(80*r-t*23)*i.obj.xz/(.02+r);
    float3 n=normalize(float3(ripple.x*(.035+h*.044),1,ripple.y*(.035+h*.044)));
    float3 view=GetWorldSpaceNormalizeViewDir(i.world);
    float3 ref=reflect(-view,n);
    float fres=pow(1-saturate(dot(view,n)),3);
    float shine=smoothstep(.95,1,cos(13*ref.x+ref.z*4))*smoothstep(.12,.65,ref.y);
    float3 col=_BaseColor.rgb*(.93+.05*ripple.x+.04*ripple.y);
    float2 uv=p*56+.024*ripple+.12*sin(t*.81+q.yx*.2);
    float2 seed=hash(floor(uv));
    float2 d=frac(uv)-.5-(seed-.5)*.51;
    float radius=.038+.19*seed.x*seed.y;
    float bubble=frac(t*(.45+seed.x)+seed.y*31);
    radius*=lerp(1,.45+1.1*bubble,h*step(.67,seed.y));
    float edge=length(d)-radius;
    float aa=clamp(fwidth(edge),.014,.12);
    float film=1-smoothstep(-aa,aa,edge);
    float rim=1-smoothstep(.0,aa+.028,abs(edge));
    col=lerp(col,col*1.22+float3(.13,.046,.003),film*gold);
    col+=gold*rim*(.065+.34*saturate(dot(d,float2(-5,6))));
    col+=float3(.9,.94,1)*(.30*fres+.14*shine+.04*saturate(ripple.y));
    return half4(col,saturate(_BaseColor.a+.12*shine+.15*fres));
   }
   ENDHLSL
  }
 }
}

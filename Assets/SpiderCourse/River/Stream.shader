Shader "Forest/Shallow stream"
{
 Properties { [HideInInspector] _Field("Displacement", 2D)="black" {} }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   ZWrite Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE2D(_Field);
   SAMPLER(sampler_Field);
   float4 _Grid;
   float _Cell, _Current;
   float wave(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Field,sampler_Field,uv,0).r; }
   struct Vary { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 ring:TEXCOORD1; };
   Vary vert(float3 p:POSITION)
   {
    Vary o;
    float3 w=TransformObjectToWorld(p);
    float2 uv=(w.xz-_Grid.xy)*_Grid.zw+.5;
    float2 dx=float2(_Grid.z*_Cell,0), dz=float2(0,_Grid.w*_Cell);
    float h=wave(uv);
    float2 slope=float2(wave(uv-dx)-wave(uv+dx),wave(uv-dz)-wave(uv+dz))/max(.001,2*_Cell);
    float3 ring=float3(slope*1.6,smoothstep(.022,.19,length(slope)+abs(h)*.55));
    w.y+=h;
    o.ring=ring;o.world=w;o.clip=TransformWorldToHClip(w);return o;
   }
   half4 frag(Vary i):SV_Target
   {
    float2 uv=GetNormalizedScreenSpaceUV(i.clip);
    float z=-TransformWorldToView(i.world).z;
    float gap=max(0,LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams)-z);
    float2 q=i.world.xz-float2(_Time.y*_Current,0);
    float2 f=sin(q*float2(3,7)+sin(q.yx*2.7+_Time.y))+.6*cos(q.yx*float2(8,5)+sin(q*4));
    float2 ripple=f*.026+i.ring.xy;
    float3 n=normalize(float3(ripple.x,1,ripple.y));
    float3 v=GetWorldSpaceNormalizeViewDir(i.world);
    float2 lens=uv+mul((float3x3)UNITY_MATRIX_V,n-float3(0,1,0)).xy*.085*saturate(gap);
    if(LinearEyeDepth(SampleSceneDepth(lens),_ZBufferParams)<z)lens=uv;
    float3 col=lerp(float3(.013,.12,.116),SampleSceneColor(lens),exp(-gap*float3(.64,.28,.205)));
    float3 ray=reflect(-v,n);
    float3 sky=lerp(float3(.12,.27,.21),float3(.38,.66,.73),smoothstep(.08,.56,ray.y));
    col=lerp(col,sky,.065+.44*pow(1-saturate(dot(n,v)),3));
    col+=.27*pow(saturate(dot(ray,normalize(float3(-.2,.45,.85)))),210);
    col+=saturate(i.ring.z)*(.42+.15*f.x)+.18*(1-smoothstep(.02,.19,gap))*saturate(.65+f.x*.35);
    return half4(col,1);
   }
   ENDHLSL
  }
 }
}

Shader "Water/Pool"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            struct Input { float3 position:POSITION; float3 normal:NORMAL; };
            struct Output { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            Output vert(Input i)
            {
                Output o;
                o.world=TransformObjectToWorld(i.position);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normal);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float depth=-TransformWorldToView(i.world).z;
                float gap=max(0,LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams)-depth);
                float2 p=i.world.xz;
                float t=_Time.y;
                float2 detail=sin(p*float2(9,11)+t*1.7+sin(p.yx*6-t))+.45*cos(p.yx*18+t*2);
                float3 n=normalize(i.normal+float3(detail.x,0,detail.y)*.009);
                float2 refractUV=uv-((n.xz*float2(1,.65))+.055*v.xz)*min(gap,3)*.042;
                if(LinearEyeDepth(SampleSceneDepth(refractUV),_ZBufferParams)<depth) refractUV=uv;
                float3 floorColor=SampleSceneColor(refractUV);
                float3 transmit=exp(-float3(.98,.31,.21)*gap);
                float2 q=p+float2(.2,.48)*gap+n.xz*2;
                float caustic=sin(q.x*5+t)+sin(q.y*5.8-t*.7)+sin(dot(q,float2(4,-3))+.6*t);
                floorColor*=1+(.33*exp(-abs(caustic)*6))*saturate(gap);
                float3 col=lerp(float3(.009,.24,.31),floorColor,transmit);
                float3 r=reflect(-v,n);
                float3 sky=lerp(float3(.82,.96,1),float3(.11,.4,.69),saturate(r.y));
                float fresnel=.021+.979*pow(1-saturate(dot(n,v)),5);
                col=lerp(col,sky,fresnel);
                col+=float3(1,.94,.8)*pow(saturate(dot(r,normalize(float3(-.35,.68,.63)))),620)*.68;
                col+=.28*(1-smoothstep(.0,.055,gap));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}

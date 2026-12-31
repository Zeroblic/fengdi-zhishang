Shader "Hidden/Fief/KeepProjection" {
    Properties {
        _CourtOrigin ("Keep centre, inverse span", Vector) = (0,0,0,1)
        _CourtSlope ("Horizontal travel per metre", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Blend One One
        BlendOp Max
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _CourtOrigin;
            float4 _CourtSlope;
        CBUFFER_END
        struct Projected {
            float4 pos:SV_POSITION;
            float height:TEXCOORD0;
        };
        Projected Project(float3 vertex, float2 lean) {
            float3 p=TransformObjectToWorld(vertex)-_CourtOrigin.xyz;
            float2 uv=(p.xz+p.y*lean)*(2*_CourtOrigin.w);
            #if UNITY_UV_STARTS_AT_TOP
                uv.y=-uv.y;
            #endif
            Projected o;
            o.pos=float4(uv,.5,1);
            o.height=p.y;
            return o;
        }
        ENDHLSL
        Pass {
            Name "Sun"
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            Projected Vert(float3 pos:POSITION) {return Project(pos,_CourtSlope.xy);}
            float4 Frag(Projected i):SV_Target {return max(0.0,i.height);}
            ENDHLSL
        }
        Pass {
            Name "Footprint"
            ColorMask G
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            Projected Vert(float3 pos:POSITION) {return Project(pos,0);}
            float4 Frag(Projected i):SV_Target {
                return .98-.44*smoothstep(.6,7,i.height);
            }
            ENDHLSL
        }
    }
}

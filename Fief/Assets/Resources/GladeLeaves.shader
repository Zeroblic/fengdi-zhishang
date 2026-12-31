Shader "Fief/GladeLeaves" {
    Properties { _MainTex ("Sprigs", 2D) = "white" {} }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        sampler2D _MainTex;
        struct Input {
            float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 tint:COLOR;
        };
        float3 Position(Input i) {
            float3 p=TransformObjectToWorld(i.p);
            if (i.uv.x>=0) {
                float a=dot(p.xz,float2(.46,.33))-_Time.y*1.84;
                float b=dot(p,float3(1.37,.77,.85))-_Time.y*3.12;
                p+=float3(.058,.021,.028)*i.tint.a*(sin(a)+.41*sin(b));
            }
            return p;
        }
        ENDHLSL
        Pass {
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Output {
                float4 p:SV_POSITION; float3 ws:TEXCOORD0; float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2; float3 tint:COLOR;
            };
            Output Vert(Input i) {
                Output o;
                o.ws=Position(i); o.p=TransformWorldToHClip(o.ws);
                o.uv=i.uv; o.tint=i.tint.rgb; o.normal=TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 Frag(Output i):SV_Target {
                bool bark=i.uv.x<0;
                float4 sprig=tex2D(_MainTex,i.uv);
                float coverage=bark ? 1 : saturate(.5+(sprig.a-.34)/max(.17,fwidth(sprig.a)*.78));
                clip(coverage-.04);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws),true,false);
                float3 n=normalize(i.normal);
                float ndl=dot(n,sun.direction);
                float diffuse=saturate(ndl*.78+.22);
                float3 sky=lerp(float3(.37,.38,.41),float3(.69,.72,.75),n.y*.5+.5);
                float3 light=sky+sun.color*(diffuse*.73)*sun.shadowAttenuation;
                float3 colour=i.tint;
                if(bark) {
                    float2 q=i.ws.xz*float2(33,47)+i.ws.y*.77;
                    q+=sin(q.yx*.46+sin(i.ws.y*3.5))*1.43;
                    float ridges=sin(q.x+sin(q.y))+sin(q.y*1.31+.5*sin(q.x));
                    colour*=.89+.088*ridges;
                } else {
                    // Sun through the crown and a warmer rim on the newest growth.
                    light+=float3(.19,.16,.065)*saturate(-ndl)*sun.shadowAttenuation;
                    colour*=sprig.rgb*1.05;
                }
                float3 lit=colour*light;
                lit=lerp(lit,float3(.40,.44,.52),.07*lerp(.36,1.,smoothstep(85,330,unity_OrthoParams.x))*smoothstep(40,102,length(i.ws.xz)));
                lit=lerp(lit,float3(.60,.685,.737),.16*lerp(.28,1.,smoothstep(85,330,unity_OrthoParams.x))*smoothstep(38,128,i.ws.z));
                return half4(lit,coverage);
            }
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Shadow
            #pragma fragment Coverage
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct ShadowVaryings { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            ShadowVaryings Shadow(Input i) {
                ShadowVaryings o;
                o.p=TransformWorldToHClip(ApplyShadowBias(Position(i),TransformObjectToWorldNormal(i.n),_LightDirection));
                o.uv=i.uv;
                return o;
            }
            half4 Coverage(ShadowVaryings i):SV_Target {
                if(i.uv.x>=0) clip(tex2D(_MainTex,i.uv).a-.39);
                return 0;
            }
            ENDHLSL
        }
    }
}

Shader "Fief/Hearth" {
 SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
    Pass {
        Tags { "LightMode"="UniversalForward" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct In { float3 p:POSITION; float2 uv:TEXCOORD0; };
        struct Out { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
        Out Vert(In i){
            Out o;
            o.p=TransformObjectToHClip(i.p);
            o.uv=i.uv;
            return o;
        }
        half4 Frag(Out i):SV_Target {
            float h=i.uv.y;
            float t=_Time.y;
            float drift=sin(h*9-t*1.43+.52*sin(t*.58))*h*.51;
            float centre=.45*h+2.68*h*h+drift;
            float d=(i.uv.x-centre)/(.126+1.18*h);
            float wisp=sin(17*h-t*2.53+d*.76)*.5+.5;
            float density=exp2(-2.86*d*d)*(.56+.44*wisp);
            density*=smoothstep(0,.07,h)*(1-smoothstep(.1,.98,h));
            return half4(.92,.917,.863,.51*density);
        }
        ENDHLSL
    }
 }
}

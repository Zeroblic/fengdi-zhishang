Shader "Fief/ValleyRelief" {
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   Blend SrcAlpha OneMinusSrcAlpha, One Zero
   ColorMask RGB
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _Land;
   float4 _Window; // top-left and span in map units
   struct Output {
       float4 pos : SV_POSITION;
       float3 map : TEXCOORD0;
       float4 tint : COLOR;
   };
   Output vert(float4 p:POSITION, float4 tint:COLOR, float2 root:TEXCOORD0) {
       Output o;
       float2 ndc=(p.xy-_Window.xy)/_Window.zw*2-1;
       #if !UNITY_UV_STARTS_AT_TOP
         ndc.y=-ndc.y;
       #endif
       o.pos=float4(ndc,0.5,1);
       o.map=p.xyz;
       o.tint=tint;
       // All vertices in a tree sample the same planting point. Keep clearings open.
       if(p.z==2) {
           float3 soil=tex2Dlod(_Land,float4(root.x/1672,1-root.y/941,0,0)).rgb;
           o.tint.a*=step(soil.g,0.32)*step(soil.b+0.035,soil.g)*step(soil.r-0.012,soil.g);
       }
       return o;
   }
   float4 frag(Output i):SV_Target {
       float2 p=i.map.xy;
       float2 uv=float2(p.x/1672,1-p.y/941);
       float3 land=tex2D(_Land,uv).rgb;
       float4 c=i.tint;
       if(i.map.z>2.5) {
           // Short, broken reflections stay fixed to the river as the view moves.
           float2 q=float2(p.x+p.y*.4,p.y+sin(p.x*.5)*.32+sin(p.x*1.3)*.13);
           float waves=sin(q.y*3.9+sin(q.x*.63))*sin(q.y*1.72+q.x*.4);
           float glint=smoothstep(.68,.98,waves);
           c.rgb=lerp(c.rgb,land,.18)+waves*.034+float3(.36,.35,.29)*glint;
       } else if(i.map.z<0.5) {
           // Retain the painted relief, with a small local contrast lift at close zoom.
           float2 d=float2(0.0006,0.00106);
           float3 mean=(tex2D(_Land,uv+d).rgb+tex2D(_Land,uv-d).rgb+
               tex2D(_Land,uv+float2(d.x,-d.y)).rgb+tex2D(_Land,uv+float2(-d.x,d.y)).rgb)*0.25;
           c.rgb=land+(land-mean)*0.48;
       } else if(i.map.z<1.5) {
           c.rgb*=0.71+land.g*0.55;
       }
       float grain=frac(52.982*frac(dot(floor(p*3),float2(.06711056,.00583715))))-.5;
       c.rgb+=grain*.055*saturate(460/_Window.z-0.27);
       return c;
   }
   ENDCG
  }
 }
}

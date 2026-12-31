// Shared coordinate frame for the grade-specific shadow and footprint.
// This map is independent of the orthographic zoom and the valley atlas.
sampler2D _CourtLight;
float4 _CourtLight_TexelSize;

float Blocked(float2 uv, float height) {
    float depth=tex2Dlod(_CourtLight,float4(uv,0,0)).r;
    return step(.001,depth)*smoothstep(height+.003,height+.086,depth);
}

float KeepShadow(float3 rel, float3 n, float3 sun) {
    // Offset towards the lit face before comparing depths. Widen the
    // penumbra on the ground, leave the eaves and arrow slits crisp.
    float bias=saturate(1-dot(n,sun));
    float3 p=rel+n*(.037+.073*bias);
    float2 uv=.5+(p.xz+p.y*_CourtSlope.xy)*_CourtOrigin.w;
    float hard=Blocked(uv,p.y+.032);
    float stepSize=(_CourtMode<1.5?2.65:1.12)*_CourtLight_TexelSize.x;
    float2 a=stepSize*float2(.92,.38), b=float2(-a.y,a.x);
    float depth=p.y+.055;
    float occlusion=hard*2+Blocked(uv+a,depth)+Blocked(uv-a,depth)
        +Blocked(uv+b,depth)+Blocked(uv-b,depth)
        +Blocked(uv+a+b,depth)+Blocked(uv-a-b,depth)
        +Blocked(uv+a-b,depth)+Blocked(uv-a+b,depth);
    return .1*occlusion;
}

float3 WeatherLimestone(float3 c, float3 p, float3 n, float2 uv) {
    // Keep block courses intact. Shift the value of each stone and rely
    // on world-space runoff for colour that continues over UV seams.
    float2 q=float2(p.x+.72*p.z,p.y+.14*p.z);
    float pores=Grain(q*16.4);
    float sockets=Grain(q*6.27+.3*pores);
    float runoff=Grain(q*float2(2.4,.47)+pores*.28);
    float slow=Grain(p.xz*.69+p.y*.19);
    float mottling=.28*pores+.22*sockets+.21*runoff+.29*slow;
    float3 stone=tex2D(_MainTex,uv-float2(.004,.005)).rgb*_Color.rgb;
    float3 other=tex2D(_MainTex,uv+float2(.004,.005)).rgb*_Color.rgb;
    float ridge=clamp(dot(stone-other,float3(.26,.56,.18)),-.16,.16);
    c*=.93+.89*(mottling-.5)+ridge*1.16;
    c*=lerp(float3(.89,.94,.99),float3(1.11,1.025,.93),slow);
    float damp=1-smoothstep(.09,1.10,p.y+(runoff-.5)*.56);
    float moss=smoothstep(.45,.68,.37*slow+.38*sockets+.25*pores)*damp;
    c=lerp(c,c*float3(.78,.84,.80),damp);
    c=lerp(c,float3(.23,.275,.11)*(.58+pores*.86),moss*.66);
    // Water sits on the ledges, not on the upper faces of high merlons.
    float seam=1-smoothstep(.02,.155,abs(p.y-.57));
    c*=1-.15*seam*(1-abs(n.y));
    float opening=(1-smoothstep(1.86,2.88,abs(p.x)))*
        (1-smoothstep(1.06,1.45,abs(p.z+11)))*
        (1-smoothstep(2.74,3.57,p.y));
    return c*(1-.31*opening);
}

void LightCourt(float3 ws,float3 n,float2 uv,float3 sun,inout float3 colour,inout float shadow) {
    float3 rel=ws-_CourtOrigin.xyz;
    if(max(abs(rel.x),abs(rel.z))>26) return;
    float boundary=max(abs(rel.x),abs(rel.z));
    float shade=KeepShadow(rel,n,sun)*(1-smoothstep(23.5,26,boundary));
    // Do not multiply this by the long-range shadow a second time.
    shadow=min(shadow,1-.79*shade);
    colour*=1-shade*float3(.077,.053,.018);
    if(_CourtMode<1.5) {
        float2 u=.5+rel.xz*_CourtOrigin.w;
        // Coarser mips give two radii of soft local occlusion. The wider
        // radius also locates the broken line of earth beneath the wall.
        float near=tex2Dlod(_CourtLight,float4(u,0,3.6)).g;
        float wide=tex2Dlod(_CourtLight,float4(u,0,5.32)).g;
        float farCover=tex2Dlod(_CourtLight,float4(u,0,6.17)).g;
        float track=Grain(rel.xz*1.29)*.47+Grain(rel.xz*4.36)*.33+Grain(rel.xz*12.6)*.20;
        float soil=smoothstep(.13,.37,wide+farCover*.19+(track-.5)*.43);
        float3 earth=tex2D(_Groves,ws.xz*.39).rgb*float3(1.14,1.04,.85);
        colour=lerp(colour,earth,soil*.24*smoothstep(-.35,.47,uv.x));
        float wear=.80+.4*track;
        colour*=1-saturate(.62*near+wear*(.26*wide+.09*farCover))*float3(.47,.43,.36);
    } else {
        if(_CourtMode<2.5)
            colour=WeatherLimestone(colour,rel,n,uv);
        else {
            float foot=1-smoothstep(.04,1.52,rel.y);
            colour*=1-foot*float3(.26,.235,.245);
        }
        // Skylight occlusion on the undersides of roofs, lintels and corbels.
        colour*=1-.17*smoothstep(.05,.84,-n.y);
    }
}

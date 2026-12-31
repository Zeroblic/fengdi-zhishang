// One height projection along the afternoon light, plus overhead coverage.
// Unlike a painted oval this follows the silhouette through a site's upgrades.
sampler2D _ValeLight;
float4 _ValeLight_TexelSize;

float ValeSample(float2 uv,float plane) {
    float depth=tex2Dlod(_ValeLight,float4(uv,0,0)).r;
    return smoothstep(plane+.015,plane+.18,depth);
}

float ValeOcclusion(float3 p,float3 n,float3 sun) {
    float metres=_ValeLight_TexelSize.x/_ValeSlope.z;
    float grazing=1-saturate(dot(n,sun));
    p+=n*metres*(.55+.76*grazing);
    p.y+=_ValeSlope.w;
    float2 uv=.5+(p.xz+p.y*_ValeSlope.xy)*_ValeSlope.z;
    float plane=p.y+metres*.48;
    float2 dx=float2(.72,.37)*_ValeLight_TexelSize.x;
    float2 dz=float2(-dx.y,dx.x);
    float hard=ValeSample(uv,plane);
    return (2*hard+ValeSample(uv+dx,plane)+ValeSample(uv-dx,plane)+
                   ValeSample(uv+dz,plane)+ValeSample(uv-dz,plane))/6;
}

void LightVale(float3 ws,float3 n,float2 uv,float3 sun,inout float3 base,inout float shadow) {
    float2 ground=.5+ws.xz*_ValeSlope.z;
    float shade=ValeOcclusion(ws,n,sun);
    shadow=min(shadow,1-.76*shade);
    base*=1-shade*float3(.075,.052,.017);
    if(_ValeMode<1.5){
        // Two contact radii under foundations. A slight change of earth colour
        // breaks the outline but keeps paving, water and furrows legible.
        float near=tex2Dlod(_ValeLight,float4(ground,0,1.24)).g;
        float wide=tex2Dlod(_ValeLight,float4(ground,0,3.08)).g;
        float ambient=saturate(.61*near+.38*wide);
        float grain=.64*Grain(ws.xz*1.68)+.36*Grain(ws.xz*6.6);
        float soil=smoothstep(.065,.38,wide*(.56+.88*grain));
        float3 earth=tex2D(_Groves,ws.xz*.35).rgb*float3(1.15,1.08,.88);
        base=lerp(base,earth,.27*soil*smoothstep(-.32,.41,uv.x)*(1-.61*saturate(uv.y)));
        base*=1-ambient*float3(.56,.51,.43);
    }else if(_ValeMode<2.5){
        // Tripo pivots are at the foot, including rotated buildings and wings.
        // Retain the mapped doors, fabrics, heraldry and the colours of roofs.
        float height=ws.y-TransformObjectToWorld(float3(0,0,0)).y;
        float2 q=float2(ws.x+.62*ws.z,ws.y+.21*ws.z);
        float speck=Grain(q*9.7);
        float stain=Grain(q*float2(2.63,.78)+.3*speck);
        float course=Grain(ws.xz*.81+ws.y*.22);
        float damp=1-smoothstep(.14,1.46,height+.51*(stain-.5));
        float stone=smoothstep(.08,.30,base.r)*(1-smoothstep(.08,.36,abs(base.g-base.b)));
        float moss=smoothstep(.45,.77,.47*stain+.22*speck+.31*course);
        base*=1+(.15*(speck-.5)+.16*(stain-.5)+.11*(course-.5))*stone;
        base*=1-damp*float3(.27,.215,.22);
        base=lerp(base,float3(.155,.205,.066)*(.55+speck),.48*damp*moss*stone);
        base*=1-.18*smoothstep(.035,.82,-n.y);
    }else if(_ValeMode<3.5){
        base*=1-.15*smoothstep(.08,.86,-n.y);
    }
}

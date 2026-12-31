Shader "Fief/Riverbend3D" {
 Properties {
    _MainTex ("Colour",2D)="white"{}
    _Color ("Tint", Color)=(1,1,1,1)
    _Style ("0 object, 1 soil, 2 river, 3 grass, 4 keep", Float)=0
    _Detail ("Fine study",Float)=0
    _Leaf ("Meadow",2D)="white"{}
    _Path ("Track",2D)="white"{}
    _Court ("Paving",2D)="white"{}
    _Escarpment ("Weathered outcrop",2D)="white"{}
    _Groves ("Humus",2D)="white"{}
    _Shade ("Local contact shade",2D)="black"{}
    _Glade ("Local detail",Float)=0
    _CourtLight ("Local keep relief",2D)="black"{}
    _CourtOrigin ("Origin and map scale",Vector)=(0,0,0,0)
    _CourtSlope ("Light slope",Vector)=(0,0,0,0)
    _CourtMode ("0 valley, 1 soil, 2 limestone, 3 keep",Float)=0
    _ValeLight ("Districts • depth and contact",2D)="black"{}
    _ValeSlope ("Sun, inverse span, base height",Vector)=(0,0,0,0)
    _ValeMode ("1 terrain, 2 model, 3 props, 4 receiver",Float)=0
    _Furrow ("Farm",2D)="white"{}
 }
 SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _Color;
        float _Style;
        float _Detail;
        float _Glade;
        float4 _CourtOrigin;
        float4 _CourtSlope;
        float _CourtMode;
        float4 _ValeSlope;
        float _ValeMode;
    CBUFFER_END
    struct Input {
        float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 aux:TEXCOORD1;
        float4 tint:COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };
    ENDHLSL
    Pass {
        Tags { "LightMode"="UniversalForward" }
        Cull Off
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Vert
        #pragma fragment Frag
        #pragma multi_compile_instancing
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        sampler2D _Shade, _Escarpment, _MainTex, _Leaf, _Path, _Court, _Groves, _Furrow;
        struct Output {
            float4 p:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1;
            float2 uv:TEXCOORD2; float2 aux:TEXCOORD3; float4 tint:COLOR;
        };
        Output Vert(Input i) {
            UNITY_SETUP_INSTANCE_ID(i);
            Output o;
            o.ws=TransformObjectToWorld(i.p);
            if(_Detail>.5 && _Style>2.5){
                float gust=sin(dot(o.ws.xz,float2(.61,.42))-_Time.y*1.74);
                float ripple=sin(dot(o.ws.xz,float2(1.51,.57))-_Time.y*3.21);
                // Field is on a level bench. Keep the base of each stalk pinned.
                float weight=_Detail>6.5 ? .57*i.tint.a : smoothstep(2.9,3.55,o.ws.y);
                o.ws.xz+=float2(.145,.04)*weight*(.45+.66*gust+.21*ripple);
            }
            if(_Detail>1.5 && _Detail<2.5){
                float tip=i.tint.a;
                float ripple=i.p.x*2.58-_Time.y*3.23-i.p.y*.29;
                o.ws.z+=tip*(sin(ripple)*.34+.19*sin(ripple*.47));
                o.ws.y+=tip*(sin(ripple*.67)*.19+.06*cos(ripple*1.41));
            }
            o.p=TransformWorldToHClip(o.ws);
            o.n=TransformObjectToWorldNormal(i.n);
            o.uv=i.uv;
            o.aux=i.aux;
            o.tint=i.tint;
            // Vary whole crowns, rather than painting colour patches across trees.
            if(_Detail>2.5 && _Detail<4.5){
                float3 centre=TransformObjectToWorld(float3(0,0,0));
                float hue=frac(abs(centre.x*.382+centre.z*.757));
                float3 canopy=lerp(float3(.66,.891,.85),float3(1.24,1.15,.835),hue);
                if(_Detail>3.5) canopy=lerp(float3(.65,.80,1.13),float3(1.01,.962,.88),hue);
                else if(hue>.92) canopy=lerp(canopy,float3(1.59,.88,.53),(hue-.92)*12.5);
                o.tint.rgb*=lerp(float3(.58,.60,.62),canopy,smoothstep(.02,.55,i.p.y));
            }
            return o;
        }
        float Hash(float2 p) {
            float3 a=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float Grain(float2 p) {
            float2 a=floor(p),t=frac(p);
            t=t*t*(3-2*t);
            return lerp(lerp(Hash(a),Hash(a+float2(1,0)),t.x),
                lerp(Hash(a+float2(0,1)),Hash(a+1),t.x),t.y);
        }
        #include "KeepLight.hlsl"
        #include "ValeLight.hlsl"
        float3 Soil(Output i) {
            float2 p=i.ws.xz;
            float2 q=float2(p.x*.8+p.y*.6,p.y*.8-p.x*.6);
            float wet=Grain(p*.095);
            float tiny=Grain(p*2.9)-.5;
            float patch=Grain(p*.38)+tiny*.24;
            float3 base=tex2D(_MainTex,p/3.7).rgb*float3(.90,1.07,.92);
            float3 grass=tex2D(_Leaf,q/2.8).rgb*float3(.73,.86,.68);
            float3 c=lerp(base,grass,smoothstep(.17,.93,patch));
            c*=lerp(float3(.65,.84,.79),float3(1.27,1.08,.94),wet);
            c=lerp(c,tex2D(_Groves,q/3.4).rgb*float3(.80,.92,.74),i.tint.r*.84);
            if(_Detail>.5){
                // Cool the lush banks, keep straw on the higher ground.
                float lush=saturate(.55+.51*(Grain(q*.069)-.52)+.21*(patch-.5));
                c*=lerp(float3(1.05,1.052,.962),float3(.84,1.118,1.078),lush);
            }
            float3 cobble=tex2D(_Court,p/3.1).rgb;
            float3 track=tex2D(_Path,q/3.9).rgb*float3(2.3,2.65,2.97);
            float3 earth=lerp(track,cobble,.24+.43*patch);
            float dist=i.uv.x+tiny*.28+(patch-.5)*.46;
            float road=1-smoothstep(-.5,.43,dist);
            float rut=1-smoothstep(.05,.24,abs(dist+.60));
            c=lerp(c,earth*float3(1.13,1.03,.94)*(1-.26*rut),road);
            float yard=saturate(i.uv.y+(tiny+patch-.5)*.35);
            c=lerp(c,lerp(cobble,earth,wet*.64)*1.18,yard);
            if(_Detail>.5){
                float chips=Grain(q*5.7);
                float edge=saturate(yard+road);
                c*=1+edge*(.17*(chips-.5)-.045);
                c=lerp(c,cobble*float3(1.27,1.31,1.29),yard*.39);
            }
            float bank=1-smoothstep(.03,1.95,i.ws.y+tiny*.32);
            c=lerp(c,lerp(cobble,track,.4)*float3(.72,.84,.90),bank);
            float2 furrow=float2(p.x*.970+p.y*.243,p.y*.970-p.x*.243);
            float3 farm=tex2D(_Furrow,furrow/3.8).rgb*float3(1.28,1.13,.93);
            c=lerp(c,farm,1-smoothstep(-.19,.3,i.aux.x+tiny*.30));
            c=lerp(c,earth*.84,i.tint.b*saturate(.71+tiny+.24*patch));
            // World-space projections keep the cliff strata crisp on steep sides.
            if(i.aux.y>.001){
                float3 norm=abs(normalize(i.n));
                float3 a=norm*norm*norm;
                a/=max(.001,a.x+a.y+a.z);
                float3 u=i.ws/15;
                u.y+=.109*u.x+.042*u.z+.019*Grain(q*.25);
                float3 face=a.z*tex2D(_Escarpment,u.xy).rgb
                          +a.x*tex2D(_Escarpment,u.zy).rgb
                          +a.y*tex2D(_Escarpment,u.xz).rgb;
                float mineral=smoothstep(.16,.84,i.aux.y+wet*.18+patch*.24-.18);
                float stripe=Grain(float2(i.ws.x*.082+i.ws.z*.052,i.ws.y*.66+q.x*.17));
                float3 stone=lerp(face*float3(.98,1.16,1.39),cobble*1.09,.13);
                float flakes=Grain(q*2.5+stripe);
                float cleft=smoothstep(.2,.75,wet+.5*flakes-.2);
                stone*=.82+.23*cleft+.13*flakes;
                stone*=.77+.26*stripe+.2*Grain(p*.12);
                float crown=smoothstep(31.,59.,i.ws.y+6*(patch-.5))*smoothstep(.26,.88,norm.y);
                stone=lerp(stone,stone*float3(1.14,1.17,1.23)+.105,crown);
                c=lerp(c,stone,min(1.-road*.89,mineral));
            }
            if(_Glade>.5) {
                float mask=tex2D(_Shade,(.5+p*_ValeSlope.z)).r;
                float leaf=Grain(q*2.71)*.67+Grain(q*6.4)*.33;
                float flecks=smoothstep(.26,.66,leaf);
                c=lerp(c,tex2D(_Groves,q/3.17).rgb*(.91+leaf*.36),smoothstep(.28,.64,mask)*.62);
                c*=1-mask*(.59+.40*flecks);
            }
            return c*i.tint.g*(.82+.26*Grain(q*.052))*(.93+.135*patch);
        }
        float3 Water(Output i,float light) {
            float2 p=i.ws.xz;
            float t=_Time.y;
            float s=Grain(p*.41+float2(0,t*.32));
            float n=Grain(p*float2(1.32,5.6)+float2(t*.16,t*.83)+s);
            float fine=Grain(p*float2(2.74,13.7)+n*.93+float2(t*.4,t*1.6));
            float wave=s*.10+n*.51+fine*.39;
            float sand=smoothstep(0,.76,i.uv.x);
            float3 bed=tex2D(_Path,p/3.4+s*.16).rgb;
            float3 c=lerp(float3(.22,.30,.231)+bed*.27,float3(.129,.232,.268),sand);
            if(_Detail>.5) {
                float deep=smoothstep(.02,.85,i.uv.x+.16*(s-.5)+.08*(n-.5));
                float3 shelf=lerp(float3(.258,.338,.233)+bed*.42,float3(.157,.346,.338),smoothstep(0,.34,i.uv.x));
                c=lerp(shelf,float3(.092,.216,.260),deep);
                float eddy=Grain(p*float2(.12,.23)+n*.24+float2(0,t*.12));
                c+=float3(.052,.084,.092)*(eddy-.35);
            }
            c+=float3(.18,.19,.21)*(wave-.39)+float3(.08,.095,.115)*s;
            float froth=(1-smoothstep(.0,.078,i.uv.x+wave*.15-.035))*smoothstep(.27,.94,s)*wave;
            float glint=smoothstep(.755,.91,wave);
            if(_Detail>.5){
                c+=float3(.018,.057,.05)*Grain(p*float2(.16,.4)+wave*.27);
                c=lerp(c,c*float3(.71,.73,.74),.5*(1-smoothstep(0,.13,i.uv.x)));
                froth*=.62;
                glint*=.70;
            }
            if(_Glade>.5) {
                float reach=(1-smoothstep(20,31,abs(p.y+3)))*(1-smoothstep(14,21,abs(p.x+56)));
                float hull=tex2D(_Shade,(.5+p*_ValeSlope.z)).r;
                float arch=(1-smoothstep(2.54,4.38,abs(p.y+12.58+.24*(wave-.5))))*
                    (1-smoothstep(7,10,abs(p.x+56.75)));
                float broken=Grain(p*float2(2.4,16.8)+float2(.17*t,.8*t)+s);
                float sparks=smoothstep(.693,.93,.44*wave+.56*broken);
                float green=smoothstep(.60,.98,broken)*(1-smoothstep(.02,.33,i.uv.x));
                c+=lerp(.77,1.,reach)*(float3(.34,.39,.38)*sparks+float3(.13,.19,.14)*green);
                c*=1-max(arch*.49,hull*.86);
                glint*=1-arch;
            }
            return c*(.61+.46*light)+(froth*.24+glint*.44)*lerp(.54,1.,light);
        }
        half4 Frag(Output i):SV_Target {
            float4 coord=TransformWorldToShadowCoord(i.ws);
            Light sun=GetMainLight(coord,true,false);
            float shadow=sun.shadowAttenuation;
            #if defined(_MAIN_LIGHT_SHADOWS)
              float2 d=_MainLightShadowmapSize.xy*.63;
              shadow=(shadow*2+SampleMainLightRealtimeShadow(coord+float4(d,0,0),false)+
                SampleMainLightRealtimeShadow(coord-float4(d,0,0),false)+
                SampleMainLightRealtimeShadow(coord+float4(d.x,-d.y,0,0),false)+
                SampleMainLightRealtimeShadow(coord+float4(-d.x,d.y,0,0),false))/6;
            #endif
            if(_Style>1.5 && _Style<2.5) {
                if(_ValeMode>.5)
                    shadow=min(shadow,1-.68*ValeOcclusion(i.ws,float3(0,1,0),sun.direction));
                return half4(Water(i,shadow),1);
            }
            float3 n=normalize(i.n);
            float3 base;
            if (_Style>.5 && _Style<1.5) base=Soil(i);
            else base=tex2D(_MainTex,i.uv).rgb*i.tint.rgb*_Color.rgb;
            if(_Detail>5.5 && _Detail<6.5){
                // The boards run along the long axis, not across the grain.
                base=tex2D(_MainTex,i.uv.yx*float2(.72,.79)+float2(.026,.13)).rgb*i.tint.rgb*_Color.rgb;
            }
            if(_Detail>4.5 && _Detail<6.5){
                float2 warp=float2(i.ws.x+i.ws.z*.68,i.ws.y+i.ws.z*.72);
                float grit=Grain(warp*27.4)*.46+Grain(warp*6.3)*.54;
                base*=.665+.57*grit;
            }
            if(_Detail>7.5) {
                // Rake across the masonry. A broken high-water mark keeps
                // the springers damp without darkening the path on the arch.
                float2 wall=float2(i.ws.x+.38*i.ws.z,i.ws.y+.4*i.ws.z);
                float pits=.42*Grain(wall*19)+.58*Grain(wall*6.7);
                float high=1-smoothstep(.05,1.02,i.ws.y+.81*(pits-.5));
                base*=.78+.44*pits;
                base=lerp(base,base*float3(.58,.76,.68),high);
            }
            if(_Detail>1.5 && _Detail<2.5){
                float weave=Grain(i.ws.xy*27);
                base*=.83+.247*weave;
                n=normalize(float3(.41*sin(i.ws.x*2.78-_Time.y*3.23),.06,-1));
            }
            if(_Style>3.5) {
                // Use the bailey's masonry on the keep; leave dark windows and doors intact.
                float2 coordXZ=i.ws.xz;
                float2 a=float2(dot(coordXZ,float2(.875,.485)),i.ws.y)/3.25;
                float2 b=float2(dot(coordXZ,float2(-.485,.875)),i.ws.y)/3.25;
                float ratio=abs(dot(n.xz,float2(-.485,.875)));
                float3 brick=lerp(tex2D(_Court,b).rgb,tex2D(_Court,a).rgb,smoothstep(.33,.78,ratio));
                base=lerp(base,brick*float3(2.17,2.26,2.49),.81*smoothstep(.14,.43,base.r));
            }
            if(_Detail>2.5 && _Detail<4.5){
                float cluster=Grain(i.ws.xz*.71+i.ws.y*.29);
                base*=.78+.39*cluster+.10*Grain(i.ws.xy*4.75);
            }
            if(_ValeMode>.5) LightVale(i.ws,n,i.uv,sun.direction,base,shadow);
            if(_CourtMode>.5) LightCourt(i.ws,n,i.uv,sun.direction,base,shadow);
            float diffuse=saturate(dot(n,sun.direction)*.84+.16);
            float3 sky=lerp(float3(.378,.354,.315),float3(.64,.68,.74),n.y*.5+.5);
            float3 radiance=sky+sun.color*(diffuse*.72)*shadow;
            float3 lit=base*radiance;
            // Long irregular patches of thin cloud over the fields and woodland.
            lit*=.83+.21*smoothstep(.25,.67,Grain(i.ws.xz*.036+1.93));
            lit=lerp(lit, float3(.4,.44,.52),.07*lerp(.36,1.,smoothstep(85,330,unity_OrthoParams.x))*smoothstep(40,102,length(i.ws.xz)));
            // No screen blur at any zoom. Cool skylight over the back ridge.
            lit=lerp(lit,float3(.60,.685,.737),.16*lerp(.28,1.,smoothstep(85,330,unity_OrthoParams.x))*smoothstep(38,128,i.ws.z));
            return half4(lit,1);
        }
        ENDHLSL
    }
    Pass {
        Name "ShadowCaster"
        Tags {"LightMode"="ShadowCaster"}
        ZWrite On ColorMask 0 Cull Off
        HLSLPROGRAM
        #pragma vertex Shadow
        #pragma fragment Shade
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        float3 _LightDirection;
        float4 Shadow(Input i):SV_POSITION {
            UNITY_SETUP_INSTANCE_ID(i);
            float3 p=TransformObjectToWorld(i.p);
            return TransformWorldToHClip(ApplyShadowBias(p,TransformObjectToWorldNormal(i.n),_LightDirection));
        }
        half4 Shade():SV_Target {return 0;}
        ENDHLSL
    }
 }
}


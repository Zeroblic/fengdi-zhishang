using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Survey of the playable valley, in metres. The isolated art study
        // keeps its original channel, height field, materials and mesh.
        // These are X soundings at 20 m intervals along Z, not screen pixels.
        static readonly float[] RiverLine={
            -25,-73,-88,-87,-90,-115,-123,-104, // -320 .. -180
            -81,-76,-59,-43,-54,-56,-66,-58,
            -54,-49,-59,-57,-60,-42,-26,-38,    //    0 ..  140
            -55,-59,-46,-29,-32,-40,-52,-45,-24
        };
        static readonly float[] BraidedReach={-78,-87,-104,-109,-86,-57,-65}; // -160 .. -40
        static readonly float[] NorthFork={-58,-57,-81,-89,-86,-90,-106,-124,-160,-184,-168,-155,-166,-193,-201};
        static readonly float[] LakeOutlet={
             37,58,84,92,130,171,185,210,217,206,211,202,
             216,232,237,245,237,230,219,222,229,224,218,219,217
        };
        static float Sounding(float[] line,float start,float z)
        {
            float u=Clamp((z-start)*.05f,0,line.Length-1);
            int i=Min((int)u,line.Length-2);
            float t=u-i;
            float a=line[Max(i-1,0)],b=line[i],c=line[i+1],d=line[Min(i+2,line.Length-1)];
            return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
        }

        // The mill, quays and bridge all need the same shoreline as the water.
        // Cache one survey row, never a texture; scattering can sample arbitrary Z.
        struct Channels
        {
            public float mid,span;
            float fork,arm,creek,outlet,join;
            public Channels(float z)
            {
                float far=Ease(61,86,Abs(z));
                mid=Lerp(StudyMiddle(z),Sounding(RiverLine,-320,z),far);
                float north=Ease(105,188,z),south=Ease(-99,-206,z);
                float w=8.1f+south*3.45f-north*4.6f+1.18f*Sin(.117f*z)+.7f*Sin(.25f*z);
                w=Lerp(w,8.5f,1-Ease(1,9,Abs(z-98))); // headrace
                span=Lerp(StudyBreadth(z),w,far);
                fork=Sounding(NorthFork,40,z);
                arm=Sounding(BraidedReach,-160,z);
                creek=Sounding(LakeOutlet,-320,z);
                outlet=3.76f+.66f*Sin(z*.119f)+.32f*Cos(.34f*z);
                join=4.3f+.64f*Sin(z*.16f);
            }
            public float Bank(float x,float z)
            {
                float b=Abs(x-mid)-span;
                if(x<0){
                    // Secondary channels taper into the main current. No dry seam
                    // and no two coplanar surfaces at their confluence.
                    float delta=Abs(x-arm)-join;
                    b=Min(b,Max(delta,Max(z+49,-151-z)));
                    b=Min(b,Max(Abs(x-fork)-join,55-z));
                }
                if(x>0 || z< -240){
                    b=Min(b,Max(Abs(x-creek)-outlet,z-159));
                    if(z>95 && x>98){
                        // Several flooded valleys make up one asymmetric lake.
                        // Chopped bays, a headland and two small rocky islets.
                        float u=x+6.3f*(N(x,z,.053f)-.5f)+2.6f*Sin(z*.2f);
                        float v=z+7.6f*(N(z,x,.045f)-.5f)+2.1f*Sin(x*.14f);
                        float c=(Oval(u,v,212,179,53,34)-1)*39;
                        c=Min(c,(Oval(u,v,170,177,30,19)-1)*24);
                        c=Min(c,(Oval(u,v,189,204,41,18)-1)*26);
                        c=Min(c,(Oval(u,v,230,157,25,16)-1)*21);
                        c=Max(c,(1-Oval(u,v,194,160,7.8f,4.1f))*8);
                        c=Max(c,(1-Oval(u,v,228,190,4.7f,7.4f))*6);
                        c=Max(c,(1-Oval(u,v,161,152,22,17))*19);
                        // The southern promontory supports the lord's entire
                        // curtain wall, including its 13.4 m northern apron.
                        c=Max(c,(1-Oval(x,z,177,126,37,33))*29);
                        b=Min(b,c);
                    }
                }
                return b;
            }
        }
        float hydroZ=float.NaN;
        Channels hydro;
        Channels ChannelsAt(float z)
        {
            if(z!=hydroZ){ hydro=new Channels(z); hydroZ=z; }
            return hydro;
        }

        // A small spline network. Subdivide once, then inspect only the local
        // segments: the same distance controls tracks, grading and tree exclusion.
        sealed class Tracks
        {
            const int Side=40, Reach=20;
            readonly List<Stroke>[] bins=new List<Stroke>[Side*Side];
            static int Bin(float v)=>Clamp(FloorToInt(v/16)+Side/2,0,Side-1);
            readonly struct Stroke
            {
                readonly float x,z,dx,dz,inv,w;
                public Stroke(Vector2 p,Vector2 q,float width){
                    x=p.x;z=p.y;dx=q.x-x;dz=q.y-z;
                    inv=1/Max(.0001f,dx*dx+dz*dz);
                    w=width;
                }
                public float Closer(float a,float b,float best){
                    a-=x;b-=z;
                    float t=Clamp01((a*dx+b*dz)*inv);
                    a-=t*dx;b-=t*dz;
                    float d=a*a+b*b;
                    if(d>=(best+w)*(best+w)) return best;
                    return Min(best,Sqrt(d)-w);
                }
            }
            void Append(Vector2 p,Vector2 q,float width)
            {
                var stroke=new Stroke(p,q,width);
                int lastX=Bin(Max(p.x,q.x)+Reach),lastZ=Bin(Max(p.y,q.y)+Reach);
                for(int j=Bin(Min(p.y,q.y)-Reach);j<=lastZ;j++)
                    for(int i=Bin(Min(p.x,q.x)-Reach);i<=lastX;i++)
                        (bins[j*Side+i]??=new List<Stroke>()).Add(stroke);
            }
            void Road(float w,params Vector2[] points)
            {
                Vector2 p=points[0];
                for(int i=0;i<points.Length-1;i++){
                    Vector2 a=points[Max(0,i-1)],b=points[i],c=points[i+1],d=points[Min(i+2,points.Length-1)];
                    int n=Max(3,CeilToInt((c-b).magnitude/5));
                    for(int j=1;j<=n;j++){
                        float t=(float)j/n;
                        Vector2 q=b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
                        Append(p,q,w);p=q;
                    }
                }
            }
            public float Distance(float x,float z)
            {
                var list=bins[Bin(z)*Side+Bin(x)];
                float d=17;
                if(list!=null) for(int i=0;i<list.Count;i++) d=list[i].Closer(x,z,d);
                return d;
            }
            public Tracks()
            {
                // Bridge approach, western marches and the long climb to the abbey.
                Road(1.54f,new(-68,-12),new(-80,-14),new(-98,-24),new(-117,-28),new(-125,-26),
                    new(-138,-11),new(-164,-13),new(-185,-8),new(-203,-10),new(-228,-2),new(-255,14),new(-287,12));
                Road(1.22f,new(-98,-24),new(-104,2),new(-120,24),new(-125,42),new(-119,63),
                    new(-123,79),new(-132,96),new(-127,108),new(-112,108));
                Road(1.08f,new(-164,-13),new(-157,-32),new(-152,-50),new(-159,-72),
                    new(-149,-103),new(-151,-131),new(-154,-147),new(-146,-158),new(-122,-156));
                Road(.94f,new(-123,79),new(-147,72),new(-165,61),new(-174,44),new(-180,27),new(-182,13));
                Road(.95f,new(-125,42),new(-118,43),new(-114,44));
                Road(.85f,new(-157,-32),new(-161,-39),new(-165,-44));
                // East road turns round the low ridges, west of the lake outflow.
                Road(1.52f,new(39,-8.9f),new(54,-6),new(76,-12),new(100,-3),
                    new(125,-8),new(144,-16),new(169,-22),new(189,-18),new(206,-14));
                Road(1.14f,new(169,-22),new(161,0),new(159,19),new(143,41),new(147,63),
                    new(168,80),new(174,98),new(165,110),new(171,117),new(181,112),new(191,111));
                Road(.86f,new(165,110),new(158,107),new(148,108));
                Road(.99f,new(55,32),new(64,47),new(87,63),new(112,51),new(132,46),new(143,41));
                Road(.86f,new(64,47),new(56,65),new(60,81),new(62,87));
                Road(.84f,new(87,63),new(94,85),new(113,113),new(119,143),new(130,158),new(129,172));
                Road(.95f,new(125,-8),new(108,-33),new(130,-61),new(118,-88),
                    new(126,-110),new(127,-127),new(139,-147),new(158,-155),new(177,-157));
                // Forecourts join the roads without crossing any construction parcel.
                Road(1.2f,new(-127,124),new(-127,117),new(-132,111),new(-127,108));
                Road(1.16f,new(-199,10),new(-198,3),new(-203,-4),new(-203,-10));
                Road(1.21f,new(-181,-147),new(-182,-155),new(-170,-165),new(-154,-164),new(-146,-158));
                Road(1.19f,new(165,-138),new(165,-146),new(162,-152),new(158,-155));
                Road(1.25f,new(190,3),new(188,-5),new(193,-12),new(189,-18));
                Road(1.16f,new(178,128),new(179,122),new(175,118),new(171,117));
                // Open southern pastures: a single twisting trunk with farm spurs.
                Road(1.39f,new(1.4f,-45),new(-4,-59),new(-4,-73),new(7,-90),new(15,-109),
                    new(15,-129),new(8,-151),new(2,-160),new(-9,-166),new(-22,-192),new(-15,-217),new(6,-242),new(20,-267));
                Road(1.01f,new(7,-90),new(32,-96),new(52,-115),new(83,-126),new(109,-121),new(127,-127));
                Road(.78f,new(52,-115),new(58,-113),new(60,-109));
                Road(.79f,new(15,-129),new(44,-143),new(65,-146),new(83,-126));
                Road(.92f,new(14,28),new(27,43),new(25,63),new(9,78),new(-13,84),new(-25,92));
            }
        }
        Tracks lanes;
        float CountryRoad(float x,float z)
        {
            float w=(lanes??=new Tracks()).Distance(x,z);
            if(x> -78 && x<70 && z> -53 && z<52) w=Min(w,VillageRoad(x,z));
            return w;
        }

        static float HighlandTrees(float x,float z)
        {
            float far=Ease(59,103,Max(Abs(x),Abs(z)));
            if(far<=0) return StudyTrees(x,z);
            // A darker, continuous western forest. Elsewhere follow elongated
            // bands of folds and gullies; leave openings in the southern fields.
            float u=x+.36f*z,v=z-.33f*x+9*Sin(x*.079f);
            float forest=.58f*N(u,v,.023f)+.24f*N(u*.69f,v*1.66f,.057f)+.18f*N(x,z,.139f);
            forest+=.107f*Ease(-44,-173,x)+.058f*Ease(18,161,z);
            forest-=.174f*(1-Ease(.32f,1.04f,Oval(x,z,58,-142,156,88)));
            forest=Ease(.322f,.616f,forest);
            return far>=1?forest:Lerp(StudyTrees(x,z),forest,far);
        }

        // A series of oblique, overlapping folds. Warp the axes before adding
        // erosion so a ridge has spurs, lee faces and saddles, not a green dome.
        static float Spine(float u,float v,float cx,float cz,float length,float radius,float tilt)
        {
            float x=u-cx,z=v-cz;
            float along=(x+z*tilt)/length, across=(z-x*tilt)/radius;
            return 1-Ease(.025f,1,along*along+across*across);
        }
        static float MountainBelt(float u,float v)
        {
            float rear=Ease(100,189,v+12*Sin(.044f*u)-7*Sin(.087f*u));
            float edge=Ease(181,259,Abs(u+11*Sin(v*.059f)));
            float m=Max(rear,edge*.81f);
            // A cleft behind the castle, then receding layers to the skyline.
            if(v>20){
                m=Max(m,.94f*Spine(u,v,32,151,145,48,.32f));
                m=Max(m,.73f*Spine(u,v,105,103,92,29,.51f));
                m=Max(m,.49f*Spine(u,v,47,83,89,24,-.37f));
                m=Max(m,.79f*Spine(u,v,-177,66,75,39,-.53f));
                m=Max(m,.73f*Spine(u,v,-138,155,119,36,.29f));
            }
            if(v<85){
                m=Max(m,.51f*Spine(u,v,130,28,88,23,-.49f));
                m=Max(m,.57f*Spine(u,v,-191,-64,87,35,.48f));
                m=Max(m,.41f*Spine(u,v,-120,-61,67,27,-.32f));
                m=Max(m,.64f*Spine(u,v,180,-65,128,42,.43f));
                m=Max(m,.49f*Spine(u,v,85,-66,89,28,.33f));
                m=Max(m,.46f*Spine(u,v,-187,-181,127,44,-.36f));
                m=Max(m,.39f*Spine(u,v,137,-190,129,42,.29f));
                m=Max(m,.38f*Ease(-176,-232,v+16*Sin(u*.079f)));
            }
            // Limit near foreground elevation to avoid screening the bottom
            // parcels. Keep the hills below the lower viewport edge at Z=-320.
            // The foreground ridge must not project over either bandit camp.
            m*=.22f+.78f*Ease(.53f,1,Oval(u,v,145,-58,32,56));
            m*=.33f+.67f*Ease(.48f,1,Oval(u,v,-117,-42,28,42));
            return m*(1-.27f*Ease(-81,-179,v))*(1-.74f*Ease(-246,-289,v));
        }
        static float SettlementDistance(float x,float z)
        {
            float best=30*30;
            void Check(Vector2 p)
            {
                float a=p.x-x,b=p.y-z;
                best=Min(best,a*a+b*b);
            }
            for(int i=10;i<lots.Length;i++) Check(lots[i]);
            for(int i=0;i<towers.Length;i++) Check(towers[i]);
            return Sqrt(best);
        }
        static float Bench(float h,float x,float z,float cx,float cz,float radius,float floor)
        {
            float a=x-cx,b=z-cz,d=a*a+b*b;
            return Lerp(floor,h,Ease(radius*radius,5.76f*radius*radius,d));
        }
        float Highlands(float x,float z,float bank)
        {
            if(bank<=-1.63f) return -.72f;
            float road=(lanes??=new Tracks()).Distance(x,z);
            float through=Ease(.38f,16.7f,road);
            float clearing=Ease(9,30,SettlementDistance(x,z));
            float meadow=N(x,z,.023f);
            float rough=N(x,z,.117f)-.5f;
            float u=x+19*(N(x,z,.016f)-.5f)+6.2f*(N(z,x,.048f)-.5f);
            float v=z+21*(N(z,x,.019f)-.5f)+6.4f*(N(x,z,.061f)-.5f);
            float belt=MountainBelt(u,v);
            float low=7.8f+4.75f*(meadow-.47f)+1.3f*(N(u,v,.067f)-.5f);
            float a=u+.5f*v,b=v-.5f*u;
            // A softer dip slope and a broken scarp share the same crest line.
            float fold=N(a,b*1.62f,.022f)-.465f;
            float spine=1-Clamp01(Abs(fold)*(fold>0?1.89f:3.03f));
            float shard=1-Abs(2*N(a*.76f,b*1.83f,.051f)-1);
            float cut=N(a*.69f,b*1.53f,.131f);
            float ravel=N(x,z,.36f)-.5f;
            float broken=spine*spine*(.34f+.66f*shard);
            float uplift=belt*(5+broken*36+9*shard*shard+cut*5+rough*3+ravel*2.6f);
            float h=low+clearing*((.24f+.76f*through)*uplift+
                (.46f+.54f*through)*(rough*.88f+ravel*.31f+3.2f*shard*meadow));
            h=Lerp(8.3f+2.7f*(meadow-.5f),h,.34f+.66f*clearing);
            if(h>19) h=19+(h-19)*.77f;
            // Soft shelves for the outlying hamlets and roadside landmarks.
            if(z>20){
                h=Bench(h,x,z,-29,98,5.1f,3.35f);
                h=Bench(h,x,z,57,91,6.8f,18.1f);
                h=Bench(h,x,z,-111,49,8.1f,11.4f);
                h=Bench(h,x,z,134,177,6.3f,6.3f);
            }else{
                h=Bench(h,x,z,56,-104,6.1f,10.8f);
                h=Bench(h,x,z,99,8,8.3f,8.1f);
                h=Bench(h,x,z,-170,-41,8.5f,9.3f);
                h=Bench(h,x,z,84,-116,8.2f,7.6f);
            }
            if(bank<26){
                float toe=3.3f+3.3f*meadow;
                float shelf=2.72f+meadow*2.71f+.62f*rough;
                if(z>83 && z<113 && x< -14 && x> -47){
                    float mill=1-Ease(.43f,1,Oval(x,z,-29,98,15,15));
                    shelf=Lerp(shelf,3.35f,mill);
                    toe=Lerp(toe,3.41f,mill);
                }
                h=Lerp(shelf,h,Ease(3.6f,19+6*meadow,bank));
                return Lerp(-.72f,h,Ease(-1.63f,toe,bank));
            }
            return h;
        }

        // The terrain uses a half-metre grid in the village, widening gradually
        // outside it. Global coordinates plus a one-cell halo keep positions
        // and normals bit-identical across tile boundaries at every zoom level.
        static float[] ValeAxis(int count,float edge)
        {
            var table=new float[count+3];
            for(int k=0;k<table.Length;k++){
                int s=k-1-count/2;
                int a=Abs(s);
                float x=a*.5f;
                if(a>144){
                    float t=(a-144f)/(count*.5f-144);
                    x=72+(edge-72)*t*(.79f+.21f*t);
                }
                table[k]=s<0?-x:x;
            }
            return table;
        }
        void ValleyEarth(Material turf)
        {
            Material flow=Mat("Valley water",Type,"stony_dirt_path",2);
            grassland=turf; brook=flow;
            flow.SetTexture("_Path",Tile("grassy_cobblestone"));
            if(detailed){ turf.SetFloat("_Detail",1); flow.SetFloat("_Detail",1); }

            const int cols=8,rows=10,w=96,h=92,stride=w+1,total=stride*(h+1),pitch=w+3;
            var east=ValeAxis(cols*w,280);
            var north=ValeAxis(rows*h,320);
            var terrain=new float[pitch*(h+3)];
            var pos=new Vector3[total];
            var normal=new Vector3[total];
            var roads=new Vector2[total];
            var stoneMap=new Vector2[total];
            var tint=new Color32[total];
            var triangles=Grid(w,h);
            var wetIndices=new int[total];
            var water=new List<Vector3>();
            var depth=new List<Vector2>();
            var faces=new List<int>();
            int Wet(int key)
            {
                if(wetIndices[key]!=0) return wetIndices[key]-1;
                var p=pos[key];
                water.Add(new Vector3(p.x,0,p.z));
                depth.Add(new Vector2(Clamp01(-Shore(p.x,p.z)/5.6f),0));
                wetIndices[key]=water.Count;
                return water.Count-1;
            }

            // Tiles cull separately when examining a field or camp; reuse all
            // staging buffers, upload once and release Unity's CPU mesh copies.
            for(int ty=0;ty<rows;ty++) for(int tx=0;tx<cols;tx++){
                int left=tx*w,bottom=ty*h;
                for(int j=0,k=0;j<h+3;j++) for(int i=0;i<w+3;i++,k++)
                    terrain[k]=Hill(east[left+i],north[bottom+j]);
                for(int j=1,k=0;j<=h+1;j++) for(int i=1;i<=w+1;i++,k++){
                    int a=left+i,b=bottom+j,id=j*pitch+i;
                    float x=east[a],z=north[b],y=terrain[id];
                    float dx=(terrain[id+1]-terrain[id-1])/(east[a+1]-east[a-1]);
                    float dz=(terrain[id+pitch]-terrain[id-pitch])/(north[b+1]-north[b-1]);
                    Vector3 n=new Vector3(-dx,1,-dz).normalized;
                    pos[k]=new Vector3(x,y,z);
                    normal[k]=n;
                    bool home=Abs(x)<60 && Abs(z)<53;
                    float road=CountryRoad(x,z);
                    if(road<4) road=Max(road,-Shore(x,z)+.28f);
                    float slope=1-n.y;
                    float crag=Ease(12.4f,30,y)*.83f+Ease(.09f,.44f,slope)*.69f;
                    crag*=Ease(2.6f,9.8f,y)*Ease(-.8f,2.2f,road);
                    float forest=Trees(x,z);
                    roads[k]=new Vector2(Clamp(road,-4,4),home?Court(x,z):0);
                    stoneMap[k]=new Vector2(home?Clamp(Crop(x,z),-3,3):3,Clamp01(crag));
                    float hollow=terrain[id-1]+terrain[id+1]+terrain[id+pitch]+terrain[id-pitch]-4*y;
                    float occlusion=.145f*Ease(.07f,2.6f,hollow);
                    float wear=0;
                    if(!home){
                        // Ground the masonry in a worn apron of gravel rather
                        // than a flat green square. Exclude foliage beneath it.
                        foreach(var hold in towers){
                            float gapX=Abs(x-hold.x),gapZ=Abs(z-hold.y);
                            if(gapX>17 || gapZ>17) continue;
                            float d=.49f*Max(gapX,gapZ)+.51f*Sqrt(gapX*gapX+gapZ*gapZ);
                            wear=Max(wear,1-Ease(9.5f,14.7f,d+2.1f*(N(x,z,.33f)-.5f)));
                            occlusion+=.45f*(1-Ease(8.1f,11.25f,d));
                        }
                        foreach(var v in vistas){
                            float gapX=x-v.x,gapZ=z-v.z;
                            if(Abs(gapX)>15 || Abs(gapZ)>15) continue;
                            float d=Sqrt(gapX*gapX+gapZ*gapZ)/v.width;
                            wear=Max(wear,.79f*(1-Ease(.41f,.7f,d)));
                            occlusion+=.3f*(1-Ease(.35f,.6f,d));
                        }
                        forest*=1-wear;
                    }
                    tint[k]=home?TurfTint(x,z,forest):(Color32)new Color(forest,1-.28f*forest-occlusion,wear);
                }
                var ground=new Mesh { name=$"Valley {tx}.{ty}",vertices=pos,normals=normal,uv=roads,
                    uv2=stoneMap,colors32=tint,triangles=triangles };
                ground.UploadMeshData(true);
                ShowMesh(ground,turf);

                // A single skin at water level, restricted to the cells cut by
                // the river, its tributaries or the lake. Include every cell with
                // a submerged corner; the terrain itself clips the irregular edge.
                System.Array.Clear(wetIndices,0,total);
                water.Clear();depth.Clear();faces.Clear();
                for(int j=0;j<h;j++) for(int i=0;i<w;i++){
                    int k=j*stride+i;
                    if(pos[k].y>0 && pos[k+1].y>0 && pos[k+stride].y>0 && pos[k+stride+1].y>0) continue;
                    int a=Wet(k),b=Wet(k+stride),c=Wet(k+1),d=Wet(k+stride+1);
                    faces.Add(a);faces.Add(b);faces.Add(c);
                    faces.Add(c);faces.Add(b);faces.Add(d);
                }
                if(faces.Count==0) continue;
                var river=new Mesh { name=$"Rivers and tarn {tx}.{ty}" };
                river.SetVertices(water);
                river.SetUVs(0,depth);
                river.SetTriangles(faces,0);
                river.RecalculateNormals();
                river.UploadMeshData(true);
                ShowMesh(river,flow,false);
            }
        }
    }
}

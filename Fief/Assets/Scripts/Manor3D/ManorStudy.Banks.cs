using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Position and shade are baked once. Only the rushes have wind weights.
        sealed class BankMesh
        {
            readonly List<Vector3> points=new(), normals=new();
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();
            public bool Empty=>points.Count==0;

            public int Add(Vector3 p,Vector3 n,Color c,float wind=0)
            {
                c.a=wind;
                points.Add(p); normals.Add(n); colors.Add(c);
                return points.Count-1;
            }

            public void Tri(int a,int b,int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            public Mesh Bake(string name)
            {
                var mesh=new Mesh { name=name };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                return mesh;
            }
        }

        // ValleyEarth releases the CPU copy of each ground tile. Recreate only
        // the triangles touched by shoreline samples, including across seams.
        // Hill() alone would put some plants above or below the rendered bank:
        // the outer terrain has wider cells than the village's half-metre grid.
        sealed class BankSurvey
        {
            readonly ManorStudy map;
            readonly float[] east=ValeAxis(8*96,280), north=ValeAxis(10*92,320);
            readonly Dictionary<int,float> heights=new();

            public BankSurvey(ManorStudy map) { this.map=map; }

            static int Lower(float[] axis,float value)
            {
                int i=System.Array.BinarySearch(axis,value);
                return i>=0 ? i : (~i)-1;
            }

            float Node(int x,int z)
            {
                int key=z*east.Length+x;
                if(!heights.TryGetValue(key,out float h))
                    heights.Add(key,h=map.Hill(east[x],north[z]));
                return h;
            }

            public float Bed(Vector3 p)
            {
                int i=Lower(east,p.x), j=Lower(north,p.z);
                float u=(p.x-east[i])/(east[i+1]-east[i]);
                float v=(p.z-north[j])/(north[j+1]-north[j]);
                float b=Node(i+1,j), c=Node(i,j+1);
                // Same SW / NE pair of triangles as Grid().
                if(u+v<=1) return Node(i,j)*(1-u-v)+b*u+c*v;
                return Node(i+1,j+1)*(u+v-1)+c*(1-u)+b*(1-v);
            }

            // Cross both axes, not just Middle(z) +/- Breadth(z). This picks
            // up the fork, southern braid, outlet, lake bays and island shores.
            public List<Vector3> Crossings()
            {
                const int step=4, span=264;
                var previous=new float[2*span/step+1];
                var cuts=new List<Vector3>();
                for(int z=-308;z<=252;z+=step)
                {
                    float left=0;
                    for(int x=-span,i=0;x<=span;x+=step,i++)
                    {
                        float d=map.Shore(x,z);
                        if(i>0 && (left<0)!=(d<0))
                            cuts.Add(new Vector3(x-step*d/(d-left),0,z));
                        if(z>-308 && (previous[i]<0)!=(d<0))
                            cuts.Add(new Vector3(x,0,z-step*d/(d-previous[i])));
                        previous[i]=left=d;
                    }
                }
                return cuts;
            }

            public bool Refine(ref Vector3 p,out Vector3 wet,out float grade)
            {
                var dx=Vector3.right*.8f;
                var dz=Vector3.forward*.8f;
                var fall=new Vector3(Bed(p-dx)-Bed(p+dx),0,Bed(p-dz)-Bed(p+dz));
                grade=fall.magnitude/1.6f;
                wet=fall.normalized;
                if(grade<.12f) return false;
                p+=wet*Clamp(Bed(p)/grade,-1.35f,1.35f);
                return Abs(Bed(p))<.19f && Bed(p-wet)>.14f && Bed(p+wet)<-.16f;
            }
        }

        void DressBanks()
        {
            var rand=new System.Random(83017);
            float R(float a,float b)=>a+(float)rand.NextDouble()*(b-a);
            Vector3 Ray(float a)=>new(Cos(a),0,Sin(a));
            var up=Vector3.up;
            var rock=new BankMesh();
            var growth=new BankMesh();

            // Reserve the original shingle and tufts without replaying their RNG.
            // In this reach the western jetty and skiff occupy z=.4..9.1.
            var taken=new HashSet<Vector2Int>();
            bool Inside(Vector3 p,float gap=0)=>
                p.x>=-79-gap && p.x<=-30+gap && p.z>=-31-gap && p.z<=25+gap;
            Vector2Int Cell(Vector3 p)=>new(RoundToInt(p.x*5),RoundToInt(p.z*5));
            bool Space(Vector3 p,float radius,bool reserve)
            {
                var center=Cell(p);
                int k=CeilToInt(radius*5);
                for(int dx=-k;dx<=k;dx++) for(int dz=-k;dz<=k;dz++)
                {
                    if(dx*dx+dz*dz>k*k) continue;
                    var key=center+new Vector2Int(dx,dz);
                    if(reserve) taken.Add(key);
                    else if(taken.Contains(key)) return false;
                }
                return true;
            }
            var gravel=transform.Find("Shingle at the waterline");
            var pebbles=gravel && gravel.TryGetComponent<MeshFilter>(out var filter)
                ? filter.sharedMesh.vertices : System.Array.Empty<Vector3>();
            void Protect(bool home)
            {
                foreach(var p in herbs.v)
                    if(p.y<1.7f && Inside(p)==home) taken.Add(Cell(p));
                foreach(var p in pebbles)
                    if(Inside(p)==home) taken.Add(Cell(p));
                for(int i=0;i<transform.childCount;i++)
                {
                    var child=transform.GetChild(i);
                    var p=child.localPosition;
                    if(Inside(p)==home && (home || p.y<2) && child.name.StartsWith("Tripo Rock"))
                        Space(p,child.localScale.x*.58f,true);
                }
            }
            Protect(true);

            // Front faces measured on L01 at its Village() placement. The west
            // pier is planar; the east pier turns away slightly towards shore.
            // Keep all growth inside the solid cheeks, never across the arch.
            void Watermark(bool west)
            {
                Vector3 Face(float u,float h,float lift)
                {
                    float z=west ? -14.931f-.09715f*u : -15.293f+u*(.1252f+.0258f*u);
                    return new Vector3((west?-63.1f:-50.6f)+u,h,z-lift);
                }
                var n=(Vector3.back+up*.31f).normalized;
                for(int j=0;j<26;j++)
                {
                    float u=R(-.9f,.9f), h=j<14 ? R(.06f,.24f) : R(.26f,.93f);
                    float w=Min(1.06f-Abs(u),R(.12f,.34f))*(j<14?1:.63f);
                    float rise=w*R(.37f,1.24f);
                    var c=Color.Lerp(Dye(0x344129),Dye(0x79833e),R(0,1))*(j<14 ? .77f : .92f);
                    float lift=R(.016f,.044f);
                    int hub=rock.Add(Face(u,h,lift+.034f),n,c);
                    for(int i=0;i<9;i++)
                    {
                        float a=i*2*PI/9;
                        float y=Sin(a)*rise*R(.55f,1.23f);
                        rock.Add(Face(u+Cos(a)*w,h+y,lift),n,c*(y<0 ? .43f : .88f));
                        rock.Tri(hub,hub+1+(i+1)%9,hub+1+i);
                    }
                }
            }
            Watermark(true);
            Watermark(false);

            // Half-buried broken stones, with a dark wet foot and a patchy
            // moss cap on one shoulder. No separate decal or transparent pass.
            void Stone(Vector3 p,float r)
            {
                float h=r*R(.78f,1.06f), turn=R(0,PI*2);
                if(p.y+h<.15f || !Space(p,r,false)) return;
                Space(p,r,true);
                var baseTint=Color.Lerp(Dye(0x52514a),Dye(0x918166),R(.06f,.86f));
                var green=Color.Lerp(Dye(0x43562a),Moss,R(.12f,.94f));
                int top=rock.Add(p+up*h+Ray(turn)*(r*.16f),up,green);
                const int count=10;
                for(int i=0;i<count;i++)
                {
                    float a=i*2*PI/count;
                    var d=Ray(turn+a);
                    var edge=Vector3.Scale(d,new Vector3(.86f,0,.78f))*r*R(.83f,1.12f);
                    float cover=Clamp01(.43f+.48f*Cos(a)+R(-.36f,.36f));
                    var tint=Color.Lerp(baseTint,green,cover);
                    int j=rock.Add(p+edge*R(.56f,.78f)+up*h*R(.76f,.95f),
                        (up*1.7f+d).normalized,tint);
                    rock.Add(p+edge+up*h*R(.34f,.62f),(up*.45f+d).normalized,
                        Color.Lerp(baseTint,tint,cover)*.74f);
                    rock.Add(p+edge*.87f-up*r*.68f,d,baseTint*.24f);
                    int k=top+1+3*((i+1)%count);
                    rock.Tri(top,k,j);
                    for(int l=0;l<2;l++)
                    {
                        rock.Tri(j+l,k+l,j+l+1);
                        rock.Tri(j+l+1,k+l,k+l+1);
                    }
                }
            }
            Stone(At(-63.76f,-16.02f),.85f);
            Stone(At(-50.18f,-16.25f),.92f);

            // Long folded leaves rise out of the water and droop back at the
            // tips. A minority carry a darker, round-ended brown seed spike.
            void Rush(Vector3 p,float height,bool seed)
            {
                var foot=p-up*.09f;
                float angle=R(0,PI*2);
                for(int j=0;j<7;j++)
                {
                    var d=Ray(angle+j*2.4f);
                    var edge=Vector3.Cross(up,d)*R(.036f,.065f);
                    float rise=height*R(.53f,.91f);
                    var bend=foot+up*rise*.69f+d*R(.066f,.18f);
                    var tip=foot+up*rise+d*R(.28f,.58f);
                    var n=(up-d*.43f).normalized;
                    var green=Color.Lerp(Dye(0x50752c),Dye(0xb8ac45),R(.03f,.91f));
                    int k=growth.Add(foot-edge,n,green*.31f);
                    growth.Add(foot+edge,n,green*.41f);
                    growth.Add(bend-edge,n,green*.72f,.24f);
                    growth.Add(bend+edge,n,green*.94f,.24f);
                    growth.Add(tip,n,green*1.13f,.64f);
                    growth.Tri(k,k+2,k+1);
                    growth.Tri(k+1,k+2,k+3);
                    growth.Tri(k+2,k+4,k+3);
                }
                if(!seed) return;
                var axis=up*height+Ray(angle)*R(.08f,.23f);
                var basePoint=foot+axis*.8f;
                int stem=growth.Add(foot-Vector3.right*.019f,up,Moss*.57f);
                growth.Add(foot+Vector3.right*.019f,up,Moss*.57f);
                growth.Add(basePoint-Vector3.right*.016f,up,Moss,.68f);
                growth.Add(basePoint+Vector3.right*.016f,up,Moss,.68f);
                growth.Tri(stem,stem+2,stem+1);
                growth.Tri(stem+1,stem+2,stem+3);
                var brown=Color.Lerp(Dye(0x482f1d),Dye(0x9a5828),R(.1f,.89f));
                int end=growth.Add(foot+axis,up,brown*1.28f,1);
                for(int j=0;j<5;j++)
                {
                    var d=Ray(j*PI*.4f);
                    int k=growth.Add(basePoint+d*.046f,d,brown*.67f,.68f);
                    growth.Add(foot+axis*.974f+d*.053f,d,brown,.96f);
                    int l=end+1+(j+1)%5*2;
                    growth.Tri(k,k+1,l);
                    growth.Tri(k+1,l+1,l);
                    growth.Tri(k+1,end,l+1);
                }
            }

            // A notch breaks each shallow cup. Alternate yellow-green and
            // cooler margins; only the largest rafts get a pale flower.
            void Lily(Vector3 p,float r,bool flower)
            {
                float turn=R(0,PI*2);
                var c=Color.Lerp(Dye(0x38653b),Dye(0x879842),R(.06f,.94f));
                int core=growth.Add(p,up,c*.68f);
                for(int j=0;j<=12;j++)
                {
                    var d=Ray(turn+j*(2*PI-.39f)/12);
                    int k=growth.Add(p+d*r*R(.89f,1)+up*R(.004f,.028f),
                        (up-d*.21f).normalized,c*R(.89f,1.13f));
                    if(j>0) growth.Tri(core,k,k-1);
                }
                if(!flower) return;
                int heart=growth.Add(p,up,Gold);
                for(int j=0;j<7;j++)
                {
                    var d=Ray(turn+j*PI*2/7);
                    var edge=Vector3.Cross(d,up)*.049f;
                    var q=p+d*.077f+up*.088f;
                    int k=growth.Add(q-edge,up,Type*.85f);
                    growth.Add(q+edge,up,Type);
                    growth.Add(p+d*.145f+up*R(.126f,.16f),up,Type);
                    growth.Tri(heart,k,k+1);
                    growth.Tri(k,k+2,k+1);
                }
            }

            // Stagger the pockets on opposite banks. Keep the current open,
            // the landing clear and the foliage well off the travelled road.
            void Pocket(int side,float z,bool raft,bool bloom=false)
            {
                Vector3 Water(float dz,float inset)
                {
                    float v=z+dz;
                    return At(Waterline(v,side)-side*inset,v);
                }
                Stone(Water(.86f,.18f),R(.55f,.82f));
                Stone(Water(-.92f,.09f),R(.31f,.52f));
                int tufts=0;
                for(int i=0;i<22 && tufts<8;i++)
                {
                    var p=Water(R(-1.43f,1.43f),R(.23f,.98f));
                    if(p.y<-.58f || p.y>.04f || !Space(p,.27f,false)) continue;
                    Space(p,.16f,true);
                    Rush(p,R(1.31f,2.06f),tufts++%3==0);
                }
                if(!raft) return;
                int leaves=0;
                for(int i=0;i<24 && leaves<9;i++)
                {
                    float r=R(.135f,.296f);
                    var p=Water(R(-1.5f,1.5f),R(1.36f,2.65f));
                    if(p.y>-.16f || !Space(p,r,false)) continue;
                    Space(p,r,true);
                    p.y=R(.026f,.041f);
                    bool blossom=bloom && r>.205f;
                    Lily(p,r,blossom);
                    if(blossom) bloom=false;
                    leaves++;
                }
            }
            Pocket(-1,-27.3f,false);
            Pocket(-1,-19.45f,true,true);
            Pocket(-1,-4.22f,true);
            Pocket(-1,12.94f,true);
            Pocket(-1,20.7f,false);
            Pocket(1,-24.5f,true);
            Pocket(1,-18.3f,false);
            Pocket(1,-4.2f,false);
            Pocket(1,2.1f,true,true);
            Pocket(1,9.4f,false);
            Pocket(1,16.5f,true);
            Pocket(1,21.1f,false);

            var grit=Mat("Damp limestone and moss",Type);
            grit.SetFloat("_Detail",5);
            var reed=Mat("Marginal plants",Type,null,3);
            reed.SetFloat("_Detail",7);
            RegisterGlade(ShowMesh(rock.Bake("Moss by the stone arch"),grit,false),2f);
            RegisterGlade(ShowMesh(growth.Bake("Reed beds and water lilies"),reed,false),3.5f);

            // Keep the hand-dressed ford intact. Shuffle the other crossings
            // before thinning, so exhausting the budget cannot strip one end
            // of the river. A pocket reaches at most 3.4 m from its anchor.
            Protect(false);
            rand=new System.Random(61391);
            var survey=new BankSurvey(this);
            var cuts=survey.Crossings();
            var anchors=new List<Vector3>();
            var tiles=new Dictionary<Vector2Int,List<(Vector3 root,Vector3 wet,float grade)>>();
            const int budget=320, perTile=32, tileWidth=72;
            bool Clear(Vector3 p,float radius)
            {
                foreach(var other in anchors)
                    if((p-other).sqrMagnitude<radius*radius) return false;
                return true;
            }
            for(int n=cuts.Count;n>0 && anchors.Count<budget;n--)
            {
                int index=rand.Next(n);
                var p=cuts[index];
                cuts[index]=cuts[n-1];
                if(!survey.Refine(ref p,out var wet,out float grade)) continue;
                if(Inside(p,4) || Reserved(p.x,p.z,4) || CountryRoad(p.x,p.z)<4.2f) continue;
                if(!Clear(p,R(7,10.5f))) continue;
                var key=new Vector2Int(FloorToInt(p.x/tileWidth),FloorToInt(p.z/tileWidth));
                if(!tiles.TryGetValue(key,out var tile)) tiles[key]=tile=new();
                if(tile.Count>=perTile) continue;
                tile.Add((p,wet,grade));
                anchors.Add(p);
            }

            void Fringe(Vector3 root,Vector3 wet,float grade)
            {
                var along=Vector3.Cross(up,wet);
                Vector3 Ground(float offset,float inset)
                {
                    var p=root+along*offset+wet*inset;
                    p.y=survey.Bed(p);
                    return p;
                }

                // On scoured, fast-dropping banks: more broken stones, fewer
                // stalks. A flat sheltered shelf can carry a raft further out.
                float steep=Ease(.42f,.97f,grade);
                int stones=steep>.45f ? 3 : 2;
                float end=R(0,1)<.5f ? 1 : -1;
                for(int i=0;i<stones;i++)
                {
                    var p=Ground(end*(R(.56f,1.22f)-i*.77f),R(-.31f,.15f));
                    if(p.y<-.24f || p.y>.47f) continue;
                    float r=(i==0 ? R(.47f,.81f) : R(.19f,.47f))*(1+.23f*steep);
                    Stone(p-up*(r*.11f),r);
                }
                int limit=RoundToInt(R(4.5f,7)-steep*2.4f);
                for(int i=0,tufts=0;i<18 && tufts<limit;i++)
                {
                    var p=Ground(R(-1.55f,1.55f),R(.13f,.98f)/(1+steep));
                    if(p.y<-.57f || p.y>.035f || !Space(p,.26f,false)) continue;
                    Space(p,.16f,true);
                    Rush(p,R(1.3f,2.06f)-steep*.26f,tufts++%3==0);
                }
                if(R(0,1)>.57f*(1-steep) || survey.Bed(root+wet*2.2f)>-.34f) return;
                bool bloom=R(0,1)<.22f;
                for(int i=0,leaves=0;i<16 && leaves<6;i++)
                {
                    float r=R(.135f,.296f);
                    var p=Ground(R(-1.27f,1.27f),R(1.13f,2.58f));
                    if(p.y>-.18f || !Space(p,r,false)) continue;
                    // Do not let a leaf straddle the far lip of a narrow run.
                    if(survey.Bed(p-along*r)>-.04f || survey.Bed(p+along*r)>-.04f ||
                       survey.Bed(p-wet*r)>-.04f || survey.Bed(p+wet*r)>-.04f) continue;
                    Space(p,r,true);
                    p.y=R(.026f,.041f);
                    bool blossom=bloom && r>.205f;
                    Lily(p,r,blossom);
                    if(blossom) bloom=false;
                    leaves++;
                }
            }

            // 32 pockets x at most 489 vertices each, safely below UInt16.
            // Share both materials with the ford. No per-frame scattering,
            // shadow passes or CPU mesh copies; Unity culls each reach.
            void Publish(BankMesh patch,string name,Material material,float threshold)
            {
                if(patch.Empty) return;
                var mesh=patch.Bake(name);
                var bounds=mesh.bounds;
                bounds.Expand(.23f); // wind at the tips
                mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                RegisterGlade(ShowMesh(mesh,material,false),threshold);
            }
            foreach(var pair in tiles)
            {
                var id=pair.Key;
                rand=new System.Random(45271+id.x*251+id.y);
                rock=new BankMesh();
                growth=new BankMesh();
                foreach(var edge in pair.Value) Fringe(edge.root,edge.wet,edge.grade);
                Publish(rock,$"Vale shingle {id.x}:{id.y}",grit,2f);
                Publish(growth,$"Vale rushes {id.x}:{id.y}",reed,3.5f);
            }
        }
    }
}

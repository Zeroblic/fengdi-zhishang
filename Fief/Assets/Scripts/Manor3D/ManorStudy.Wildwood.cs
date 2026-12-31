using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        void Wildwood()
        {
            // The study and its close-up specimen trees retain their original seed.
            if (integrated) new Woodlot(this).Grow();
        }

        // One harvest of static geometry per valley, not a component per tree.
        // The cells index neighbours and bound draw calls, never dictate planting.
        sealed class Woodlot
        {
            readonly ManorStudy map;
            readonly System.Random seed = new(47091);
            float R(float lo=0, float hi=1) => lo+(hi-lo)*(float)seed.NextDouble();
            static Vector3 Ray(float a) => new(Cos(a),0,Sin(a));
            static readonly Vector3 Up = Vector3.up;
            static readonly float Rise = Cos(Pitch*Deg2Rad);
            const int W=72, D=84;
            const float South=-309, North=252, Side=268;
            enum Kind { Specimen, Fir, Beech, Scrub, Scree }
            struct Plant
            {
                public Kind kind;
                public Vector3 root;
                public float radius, height;
                public Color tint;
            }
            readonly List<Plant>[,] cells = new List<Plant>[W,D];
            static int I(float x) => FloorToInt(x/8)+W/2;
            static int J(float z) => FloorToInt(z/8)+D/2;
            void Add(Plant p)
            {
                var cell=cells[I(p.root.x),J(p.root.z)] ??= new List<Plant>(5);
                cell.Add(p);
            }
            bool Crowded(float x, float z, float size)
            {
                int i=I(x),j=J(z);
                for (int u=i-1;u<=i+1;u++) for (int v=j-1;v<=j+1;v++)
                {
                    var local=cells[u,v];
                    if (local==null) continue;
                    foreach (var other in local)
                    {
                        float d=(size+other.radius)*.64f;
                        float dx=x-other.root.x, dz=z-other.root.z;
                        if (dx*dx+dz*dz<d*d) return true;
                    }
                }
                return false;
            }
            // From the south, a crown on a higher bank can obscure the entrance
            // even several metres outside the flat construction pad.
            bool MasksSite(Vector3 p, float r, float h)
            {
                for (int i=0;i<map.pads.Length;i++)
                {
                    var site=map.pads[i];
                    float width=i<lots.Length-7 ? 7 : 11.5f;
                    if (Abs(p.x-site.x)>width+r || p.z>site.z+width) continue;
                    float top=(p.z-site.z+r)*Sine+(p.y+h-site.y)*Rise;
                    if (top>-width*.55f) return true;
                }
                return false;
            }
            bool Excluded(float x,float z,float r)
            {
                // Reserved also covers the landmark footprints (ValeReserved).
                return map.Reserved(x,z,r)
                    || map.Shore(x,z)<r*.49f+.7f || map.Access(x,z)<r*.88f+.32f;
            }
            float Grade(Vector3 p)
            {
                float dx=map.Hill(p.x+1.7f,p.z)-p.y, dz=map.Hill(p.x,p.z+1.7f)-p.y;
                return Sqrt(dx*dx+dz*dz)/1.7f;
            }
            static Color Autumn(float warmth)
            {
                warmth=.9f*warmth-.025f;
                if (warmth<.49f) return Color.Lerp(Dye(0x364920),Dye(0x777c27),Ease(.19f,.49f,warmth));
                if (warmth<.68f) return Color.Lerp(Dye(0x777c27),Dye(0xb88826),Ease(.49f,.68f,warmth));
                return Color.Lerp(Dye(0xb88826),Dye(0x963d18),Ease(.68f,.85f,warmth));
            }
            void Forest()
            {
                // Fade into the actual surviving trees on both sides of the ford.
                // No rectangular exclusion mask around Wilderness().
                foreach (var tree in map.GetComponentsInChildren<MeshRenderer>())
                {
                    if (tree.name is not ("Tripo D02" or "Tripo D06" or "Tripo L03" or "Tripo L04")) continue;
                    var b=tree.bounds;
                    if (Abs(b.center.x)<Side && b.center.z>South && b.center.z<North)
                        Add(new Plant {root=b.center,radius=b.extents.x,kind=Kind.Specimen});
                }
                // A fir has 155 triangles and a broadleaf has 210. Draw from a
                // common pool over the whole map so the last tile is never bare.
                int budget=1520000;
                for (int i=0;i<125000 && budget>=210;i++)
                {
                    float x=R(-Side,Side), z=R(South,North);
                    if (Seat(x,z)<2.3f || Crop(x,z)<7 || Meadow(x,z)<1.31f) continue;
                    float cover=map.Trees(x,z);
                    float close=Ease(1.31f,2.52f,Meadow(x,z));
                    if (R()>(.003f+.97f*cover*cover)*close) continue;
                    float scale=R(.69f,1.24f)*Lerp(.74f,1.06f,cover);
                    if (Crowded(x,z,1.9f*scale)) continue;
                    Vector3 p=map.At(x,z);
                    if (p.y<1.4f || p.y>R(31,42)) continue;
                    float granite=Ease(15,34,p.y);
                    // Neighbouring trees share the same climate but not the same
                    // height, species or moment of turning from green to copper.
                    float cool=N(x+138,z-57,.027f);
                    bool pine=R()<.28f+.59f*Ease(.28f,.73f,cool)+.34f*granite;
                    float r=scale*(pine ? R(1.95f,2.83f) : R(2.61f,3.91f));
                    float h=r*(pine ? R(3.12f,4.53f) : R(1.85f,2.64f));
                    if (Crowded(x,z,r) || Excluded(x,z,r) || MasksSite(p,r,h) ||
                        Grade(p)>R(.47f,1.07f)) continue;
                    float warmth=N(x-34,z+157,.041f)+R(-.116f,.116f)-.07f;
                    Color c=pine ? Color.Lerp(Dye(0x203f37),Dye(0x566328),Ease(.23f,.68f,warmth))
                                 : Autumn(warmth);
                    Add(new Plant {kind=pine?Kind.Fir:Kind.Beech,root=p,radius=r,height=h,tint=c*R(.79f,1.01f)});
                    budget-=pine?155:210;
                }
            }
            void Fringes()
            {
                // Keep the larger openings as meadow. Lower shrubs follow the
                // ragged woodland margins, including the banks below the treeline.
                for (int i=0,n=0;i<25000 && n<3000;i++)
                {
                    float x=R(-Side,Side), z=R(South,North);
                    if (Meadow(x,z)<1.55f || Seat(x,z)<2.8f) continue;
                    float cover=map.Trees(x,z);
                    if (R()>.075f+.73f*(1-Ease(.07f,.51f,Abs(cover-.42f)))) continue;
                    float r=R(.65f,1.82f);
                    if (Crowded(x,z,r*.48f) || Excluded(x,z,r)) continue;
                    var p=map.At(x,z);
                    if (p.y<.35f || p.y>R(26,36) || MasksSite(p,r,r)) continue;
                    var c=Autumn(N(x+28,z-81,.053f)*.76f+R(-.06f,.16f));
                    Add(new Plant {kind=Kind.Scrub,root=p,radius=r,height=r*R(.65f,1.2f),tint=c});
                    n++;
                }
                // Broken ribs of stone with smaller fragments at each foot.
                for (int i=0,n=0;i<8500 && n<2800;i++)
                {
                    float x=R(-Side+8,Side-8), z=R(South+8,North-8);
                    if (Meadow(x,z)<1.95f || N(x,z,.067f)<.41f) continue;
                    var p=map.At(x,z);
                    float ridge=Max(Ease(17,36,p.y),Ease(.32f,.95f,Grade(p)));
                    if (R()>.066f+.56f*ridge) continue;
                    float size=R(.66f,1.8f)*(1+ridge);
                    var axis=Ray(R(-.2f,.84f));
                    var c=Color.Lerp(Dye(0x635c4a),Dye(0x8f8a7b),R(.18f,.62f)+.36f*ridge);
                    for (int j=0;j<5 && n<2800;j++)
                    {
                        float r=j==0 ? size : size*R(.14f,.64f);
                        Vector3 q=p+size*(axis*R(-1.7f,1.7f)+Ray(R(0,6.28f))*.49f);
                        if (Excluded(q.x,q.z,r*1.17f)) continue;
                        q=map.At(q.x,q.z);
                        float h=r*R(.54f,1.35f);
                        if (q.y<.15f || MasksSite(q,r,h)) continue;
                        Add(new Plant {kind=Kind.Scree,root=q,radius=r,height=h,tint=c*R(.83f,1.07f)});
                        n++;
                    }
                }
            }

            // Indexed, shaded lobes. One neutralised humus tile supplies fine
            // leaf and stone grain; the larger variation lives on the vertices.
            readonly List<Vector3> pos=new(), normal=new();
            readonly List<Vector2> uv=new();
            readonly List<Color32> col=new();
            readonly List<int> tri=new();
            int Point(Vector3 p,Vector3 n,Color c)
            {
                int k=pos.Count;
                pos.Add(p); normal.Add(n.normalized); col.Add(c);
                uv.Add(new Vector2(p.x+p.z*.41f,p.y+p.z*.64f)*.131f);
                return k;
            }
            void Face(int i,int j,int k) {tri.Add(i);tri.Add(j);tri.Add(k);}
            void Join(int lower,int upper,int count)
            {
                for (int k=0;k<count;k++)
                {
                    int j=(k+1)%count;
                    Face(lower+k,upper+k,lower+j);
                    Face(lower+j,upper+k,upper+j);
                }
            }
            void Lobe(Vector3 p,float r,float h,Color c,int sides=6,bool slab=false)
            {
                float turn=R(0,6.28f);
                var drift=Ray(turn)*r*.21f;
                int top=Point(p+Up*h+drift,Up,c*1.13f);
                int low=Point(p-Up*h-drift,-Up,c*.39f);
                int first=pos.Count;
                for (int i=0;i<2*sides;i++)
                {
                    bool high=i>=sides;
                    var d=Ray(turn+2*PI*(i+R(-.12f,.12f)+(high?.39f:0))/sides);
                    var n=d+Up*(high?R(.35f,1.15f):R(-.36f,.15f));
                    float y=high?R(.18f,.69f):R(-.64f,-.24f);
                    if (slab) {d.z*=.67f;d.x+=d.z*.47f;}
                    var q=p+d*r*R(.67f,1.14f)+(Up*h+drift)*y;
                    Point(q,n,c*(high?R(.8f,1.14f):R(.44f,.73f)));
                }
                Join(first,first+sides,sides);
                for (int i=0;i<sides;i++)
                {
                    int next=first+(i+1)%sides;
                    Face(first+i,next,low);
                    Face(first+sides+i,top,next+sides);
                }
            }
            int Flush(Material material,int x,int z)
            {
                if (tri.Count==0) return 0;
                var mesh=new Mesh {name=$"Woodland {x}:{z}"};
                if (pos.Count>=65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(pos); mesh.SetNormals(normal); mesh.SetColors(col);
                mesh.SetUVs(0,uv); mesh.SetTriangles(tri,0);
                mesh.UploadMeshData(true);
                map.ShowMesh(mesh,material);
                int count=tri.Count/3;
                pos.Clear(); normal.Clear(); col.Clear(); uv.Clear(); tri.Clear();
                return count;
            }
            public Woodlot(ManorStudy source) {map=source;}
            public void Grow()
            {
                var pine=new GroveBatch(map,"D06",true);
                var oak=new GroveBatch(map,"D02",false);
                map.woods.Add(pine);map.woods.Add(oak);
                Forest();
                Fringes();
                var m=map.Mat("Wildwood • autumn",new Color(2.38f,2.81f,3.72f),"forest_ground_04");
                int trees=0,bushes=0,rocks=0,faces=0,batches=0;
                const int block=9;
                for (int x=0;x<W;x+=block) for (int z=0;z<D;z+=block)
                {
                    for (int i=x;i<Min(W,x+block);i++) for (int j=z;j<Min(D,z+block);j++)
                    {
                        if (cells[i,j]==null) continue;
                        foreach (var p in cells[i,j])
                        {
                            float r=p.radius,h=p.height;
                            switch (p.kind)
                            {
                                case Kind.Fir: case Kind.Beech:
                                    (p.kind==Kind.Fir?pine:oak).Plant(p.root,r,h,R(0,360),p.tint);
                                    trees++;break;
                                case Kind.Scrub:
                                    oak.Plant(p.root,r,h,R(0,360),p.tint,true);
                                    bushes++;break;
                                case Kind.Scree:
                                    Lobe(p.root-Up*h*.18f,r,h*1.18f,p.tint,6,true);
                                    rocks++; break;
                            }
                        }
                    }
                    if (tri.Count>0) {faces+=Flush(m,x,z);batches++;}
                }
                Debug.Log($"Wildwood: trees={trees} shrubs={bushes} rocks={rocks} batches={batches} screeFaces={faces}");
            }
        }
    }
}

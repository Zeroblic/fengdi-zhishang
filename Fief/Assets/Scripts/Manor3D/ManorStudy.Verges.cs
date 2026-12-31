using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Tiny, discontinuous runs of grass along the dry side of a wall or rut.
        // Keep them independent of occupancy, ownership, seasons and save files.
        void DressVerges()
        {
            var seed=new System.Random(15793);
            float R(float min,float max)=>Lerp(min,max,(float)seed.NextDouble());
            var ground=new BankSurvey(this);
            var cells=new Dictionary<Vector2Int,BankMesh>();
            var edges=new List<Rect>();
            var skip=new List<Rect>();
            Rect Box(Vector2 p,float rx,float rz)=>new(p.x-rx,p.y-rz,2*rx,2*rz);

            // Half spans measured after each Tripo turn, including the largest
            // grade. Keep the aide wings, lamp posts and both mill positions clear.
            edges.Add(Box(lots[1],4.91f,5.61f));
            edges.Add(Box(lots[2],6.61f,3.68f));
            edges.Add(Box(lots[3],5.84f,6.37f));
            skip.Add(Box(lots[1]+new Vector2(7.35f,-1.7f),2.4f,2.4f));
            skip.Add(Box(lots[2]+new Vector2(9.2f,-2.75f),2.4f,2.4f));
            skip.Add(Box(lots[3]+new Vector2(8.95f,1.5f),2.4f,2.4f));
            for(int i=5;i<lots.Length;i++)
            {
                // House I-III, tent pair, field, ditch and shed share the lot.
                // The shed can project to the east of the rotated furrows.
                var p=lots[i];
                edges.Add(Rect.MinMaxRect(p.x-6.05f,p.y-5.32f,p.x+6.56f,p.y+5.65f));
            }
            float[] wx={9.2f,10.5f,10.4f,12,10.35f,10.5f};
            float[] wz={10.8f,11.45f,10.04f,10.03f,8.82f,10.86f};
            for(int i=0;i<towers.Length;i++) edges.Add(Box(towers[i],wx[i],wz[i]));
            float[] depth={6.01f,7.86f,10.77f,9.01f,9.37f,7.98f,7.29f,4.5f};
            for(int i=0;i<vistas.Length;i++)
            {
                var v=vistas[i];
                edges.Add(Box(new Vector2(v.x,v.z),v.width*.5f,depth[i]));
            }
            skip.AddRange(edges);
            skip.Add(Box(Plot(16.23f,5.1f),3.3f,3.4f));
            skip.Add(Box(Plot(16.23f,-7.5f),3.3f,3.55f));
            skip.Add(Box(new Vector2(-14.7f,-3.7f),2.6f,2.8f));
            skip.Add(Box(new Vector2(-7.31f,-22.4f),4.55f,3.18f));
            skip.Add(Box(new Vector2(-19,15),5,4));
            skip.Add(Box(new Vector2(-56,-12),16,6));

            // Each rail Board has six quad faces. Its first long edge follows
            // the fence segment, including the gaps for field access.
            var fences=new List<(Vector2 start,Vector2 span,float inverse)>();
            Vector2 XZ(Vector3 p)=>new(p.x,p.z);
            for(int i=0;i+23<rails.v.Count;i+=24)
            {
                var a=XZ(rails.v[i]);
                var span=XZ(rails.v[i+2])-a;
                fences.Add((a,span,1/Max(.0001f,span.sqrMagnitude)));
            }
            var occupied=new HashSet<Vector2Int>();
            bool Free(Vector2 q)
            {
                float x=q.x,z=q.y;
                if(CountryRoad(x,z)<.72f || Shore(x,z)<3.1f || Seat(x,z)<1.29f ||
                   Well(x,z)<.77f || Crop(x,z)<.67f) return false;
                foreach(var b in skip)
                    if(x>b.xMin-.39f && x<b.xMax+.39f && z>b.yMin-.39f && z<b.yMax+.39f)
                        return false;
                foreach(var p in towers)
                    if(Abs(x-p.x)<4.6f && z<p.y && z>p.y-17) return false;
                foreach(var rail in fences)
                {
                    var d=q-rail.start;
                    if(Abs(d.x)>4 || Abs(d.y)>4) continue;
                    float t=Clamp01(Vector2.Dot(d,rail.span)*rail.inverse);
                    if((d-rail.span*t).sqrMagnitude<.36f) return false;
                }
                return true;
            }

            var up=Vector3.up;
            Vector3 Dir(float angle)=>new(Cos(angle),0,Sin(angle));
            const int limit=3900; // no more than 15 triangles per chip or tuft
            int used=0;
            void Sprig(Vector2 q)
            {
                if(used>=limit || !Free(q)) return;
                var p=new Vector3(q.x,0,q.y);
                p.y=ground.Bed(p);
                if(p.y<.75f || Abs(p.y-ground.Bed(p+Vector3.right*.28f))>.17f ||
                   Abs(p.y-ground.Bed(p+Vector3.forward*.28f))>.17f) return;
                if(!occupied.Add(Vector2Int.RoundToInt(q*3.4f))) return;
                used++;
                var key=new Vector2Int(FloorToInt(q.x/60),FloorToInt(q.y/60));
                if(!cells.TryGetValue(key,out var mesh)) cells[key]=mesh=new BankMesh();
                p.y-=.032f;
                float angle=R(0,2*PI), choice=R(0,1);
                var green=Color.Lerp(Dye(0x445626),Dye(0xabb14c),R(.04f,.9f));
                if(choice<.49f)
                {
                    float r=R(.094f,.245f);
                    var c=choice<.30f ? Color.Lerp(Dye(0x625442),Dye(0xb4a084),R(.07f,.8f)) : green;
                    int top=mesh.Add(p+up*(r*.71f),up,c);
                    for(int j=0;j<5;j++)
                    {
                        var d=Dir(angle+j*.4f*PI);
                        var rim=d*r*R(.71f,1.09f);
                        int a=mesh.Add(p+rim+up*(r*R(.19f,.43f)),(d+up).normalized,c*R(.66f,.92f));
                        mesh.Add(p+rim*.91f-up*r*.63f,d,c*.32f);
                        int b=top+1+2*((j+1)%5);
                        mesh.Tri(top,b,a);
                        mesh.Tri(a,b,b+1);
                        mesh.Tri(b+1,a+1,a);
                    }
                    return;
                }
                float h=R(.21f,.47f);
                for(int j=0;j<6;j++)
                {
                    var d=Dir(angle+j*2.4f);
                    var side=Vector3.Cross(up,d)*R(.029f,.054f);
                    var tip=p+up*h*R(.48f,1)+d*R(.08f,.29f);
                    var mid=Vector3.Lerp(p,tip,.47f)+up*h*.13f;
                    int foot=mesh.Add(p,up,green*.31f);
                    mesh.Add(mid-side,up,green*.72f);
                    mesh.Add(tip,up,green*1.22f);
                    mesh.Add(mid+side,up,green*.97f);
                    mesh.Tri(foot,foot+1,foot+2);
                    mesh.Tri(foot,foot+2,foot+3);
                }
                if(choice<.962f) return;
                var bud=p+up*h*.88f;
                int stem=mesh.Add(p,up,green);
                mesh.Add(bud-Vector3.right*.036f,up,green);
                mesh.Add(bud+Vector3.right*.036f,up,green);
                mesh.Tri(stem,stem+1,stem+2);
                int petal=mesh.Add(bud-Vector3.right*.084f,up,Type);
                mesh.Add(bud+Vector3.forward*.076f+up*.068f,up,Gold);
                mesh.Add(bud+Vector3.right*.084f,up,Type);
                mesh.Add(bud-Vector3.forward*.076f+up*.03f,up,Type);
                mesh.Tri(petal,petal+1,petal+2);
                mesh.Tri(petal,petal+2,petal+3);
            }

            void Run(Vector2 q,Vector2 along,int count)
            {
                var across=new Vector2(-along.y,along.x);
                for(int j=0;j<count;j++)
                    Sprig(q+along*R(-1.46f,1.46f)+across*R(-.34f,.34f));
            }
            foreach(var b in edges)
            {
                // Unequal lengths, broken corners and empty thresholds. No
                // continuous skirt that would trace a demolished building.
                int n=b.width>15 ? 13 : 8;
                for(int j=0;j<n;j++)
                {
                    float side=R(0,1)<.5f ? -1 : 1;
                    float offset=R(.57f,1.06f);
                    var q=b.center;
                    if(j%3!=0)
                    {
                        q+=new Vector2(side*(b.width*.5f+offset),b.height*R(-.4f,.37f));
                        Run(q,Vector2.up,11);
                    }
                    else
                    {
                        q+=new Vector2(b.width*R(.29f,.44f)*side,-b.height*.5f-offset);
                        Run(q,Vector2.right,9);
                    }
                }
            }
            for(int i=0;i<18;i++)
            {
                var p=Plot(R(-12.7f,12.7f),i%2==0 ? -12.25f : 12.25f);
                Run(p,new Vector2(.97f,.243f),12);
            }
            // Only sample road shoulders, following the local tangent of
            // the same spline distance field that painted the travel surface.
            for(int i=0;i<17000 && used<limit;i++)
            {
                float x=R(-253,253), z=R(-224,194);
                float gap=CountryRoad(x,z);
                if(gap<.91f || gap>1.54f) continue;
                var d=new Vector2(CountryRoad(x,z+.4f)-CountryRoad(x,z-.4f),
                    CountryRoad(x-.4f,z)-CountryRoad(x+.4f,z));
                if(d.sqrMagnitude>.18f) Run(new Vector2(x,z),d.normalized,7);
            }
            foreach(var pair in cells)
            {
                var mesh=pair.Value.Bake($"Wall and lane verges {pair.Key.x}:{pair.Key.y}");
                mesh.UploadMeshData(true);
                RegisterGlade(ShowMesh(mesh,foliage,false),3.5f);
            }
        }
    }
}

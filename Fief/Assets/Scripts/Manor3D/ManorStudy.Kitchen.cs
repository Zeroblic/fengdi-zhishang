using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // The kitchen patch is decorative, independent of the productive field.
        // No calls to the shared map RNG: adding a leaf cannot move a tree.
        void KitchenGarden()
        {
            var random = new System.Random(2371);
            float Range(float a,float b) => a+(b-a)*(float)random.NextDouble();
            var up=Vector3.up; var east=Vector3.right; var north=Vector3.forward;
            var points=new List<Vector3>();
            var colours=new List<Color32>();
            var index=new List<int>();
            int Add(Vector3 p,Color c)
            {
                points.Add(p); colours.Add(c);
                return points.Count-1;
            }
            void Face(int a,int b,int c)
            {
                index.Add(a);index.Add(b);index.Add(c);
            }
            void Patch(int a,int b,int c,int d)
            {
                Face(a,b,c); Face(a,c,d);
            }
            Vector3 Axis(float angle) => new Vector3(Cos(angle),0,Sin(angle));
            // A broad folded blade: the highlighted central rib runs first
            // outward then back towards the heart for the tightly curled leaves.
            void Leaf(Vector3 p,float angle,float radius,float height,float width,Color tint,bool curl)
            {
                var dir=Axis(angle);
                var edge=Vector3.Cross(dir,up)*width;
                var centre=p+dir*radius*(curl?1f:.57f)+up*height*(curl?.45f:.8f);
                var lip=p+dir*radius*(curl?.46f:1f)+up*height;
                int stem=Add(p,tint*.42f);
                int rib=Add(centre,tint*.95f);
                int tip=Add(lip,tint*1.13f);
                for(int k=-1;k<=1;k+=2)
                {
                    int flank=Add(centre+edge*k-up*height*.115f,tint*.73f);
                    int rim=Add(Vector3.Lerp(centre,lip,.68f)+edge*(k*.76f)+up*height*.04f,tint);
                    if(k<0){Face(stem,rib,flank);Patch(flank,rib,tip,rim);}
                    else {Face(stem,flank,rib);Patch(rib,flank,rim,tip);}
                }
            }
            void Cabbage(Vector3 p,float size,bool violet)
            {
                Color outer=violet ? Dye(0x666472) : Dye(0x658448);
                Color core=violet ? Dye(0x99738c) : Dye(0xb0bd66);
                float a=Range(0,PI*2);
                for(int j=0;j<11;j++)
                {
                    float age=j*.1f;
                    var tint=Color.Lerp(outer,core,age)*Range(.83f,1.12f);
                    Leaf(p,a+j*2.4f,size*Lerp(.353f,.093f,age),size*Lerp(.16f,.435f,age),
                        size*Lerp(.132f,.066f,age),tint,j>=5);
                }
            }
            void Blossom(Vector3 p,float size,Color petals)
            {
                int tip=Add(p+up*size*1.15f,petals*1.15f);
                int foot=Add(p-up*size,petals*.54f);
                int ring=points.Count;
                for(int i=0;i<5;i++) Add(p+Axis(2*PI*i/5)*size,petals);
                for(int i=0;i<5;i++)
                {
                    int a=ring+i,b=ring+(i+1)%5;
                    Face(a,tip,b); Face(b,foot,a);
                }
            }

            // Each patch has a slightly curved spine and rounded, uneven ends.
            // The last ring dips below the sampled terrain instead of forming a
            // straight wooden edge. The paths between beds remain grass.
            for(int bed=0;bed<5;bed++)
            {
                float front=Range(-25.23f,-24.87f);
                float end=Range(-20.57f,-19.97f);
                float width=Range(.66f,.773f);
                Vector3 Position(float u,float t,float h)
                {
                    float x=-10.62f+bed*1.69f+u*width+.17f*(t-.5f)+.09f*Sin(5*t+bed*1.7f);
                    return At(x,Lerp(front,end,t)+(1-2*t)*u*u*.42f,h);
                }
                const int w=9, n=25;
                int first=points.Count;
                for(int j=0;j<=n;j++) for(int i=0;i<=w;i++)
                {
                    float u=i*2f/w-1+Range(-.074f,.074f);
                    float t=j/(float)n+Range(-.01f,.01f);
                    float ridge=(1-u*u)*Min(1,Min(t,1-t)*9);
                    float h= i==0 || i==w || j==0 || j==n ? -.085f : .196f*ridge+Range(-.022f,.038f);
                    Color soil=Color.Lerp(Dye(0x533721),Dye(0x99673e),Range(.08f,.98f));
                    Add(Position(u,t,h),soil*(.76f+.29f*ridge));
                    if(i==0 || j==0) continue;
                    int k=first+j*(w+1)+i;
                    Patch(k-w-2,k-1,k,k-w-1);
                }
                if(bed==0)
                {
                    // Six pairs of slanting hazel rods support climbing beans.
                    Vector3 previous=default;
                    for(int j=0;j<6;j++)
                    {
                        float t=.11f+j*.151f;
                        Vector3 apex=Position(0,t,1.65f);
                        if(j>0) rails.Board(previous,apex,.066f,.067f,Type);
                        previous=apex;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var root=Position(.55f*side,t,.055f);
                            var pole=apex+(apex-root)*Range(.08f,.19f);
                            rails.Board(root,pole,.059f,.059f,Type);
                            for(int k=0;k<14;k++)
                            {
                                float h=Range(.06f,.78f);
                                Vector3 p=Vector3.Lerp(root,pole,h);
                                float angle=Range(0,2*PI);
                                Leaf(p,angle,Range(.137f,.296f),Range(.02f,.172f),.096f,
                                    Color.Lerp(Dye(0x49712b),Dye(0x93ab50),Range(0,1)),false);
                                if(k%6==1) Blossom(p+Axis(angle)*.103f+up*.06f,.058f,Dye(0xc2a0cc));
                            }
                        }
                    }
                }
                else if(bed==3)
                {
                    // Flowering alliums among the lower vegetable heads.
                    for(int i=0;i<28;i++)
                    {
                        var p=Position((i%3-1)*.53f+Range(-.1f,.1f),.1f+.8f*i/28,.075f);
                        for(int k=0;k<7;k++)
                            Leaf(p,k*2.39f,Range(.065f,.25f),Range(.21f,.5f),.033f,
                                Color.Lerp(Dye(0x416634),Dye(0x97ad68),Range(0,1)),false);
                        if(i%3==1)
                        {
                            var tip=p+up*Range(.51f,.78f);
                            herbs.Blade(p,east*.017f,tip,Dye(0x77884a));
                            Blossom(tip,.105f,Dye(0xb092c5));
                        }
                    }
                }
                else
                {
                    for(int j=0;j<7;j++)
                    for(int side=-1;side<=1;side+=2)
                    {
                        float t=.104f+j*.128f+side*.025f+Range(-.014f,.014f);
                        var centre=Position(side*Range(.37f,.48f),t,.094f);
                        Cabbage(centre,Range(.76f,1.064f),bed==2 && j>=3);
                    }
                }
            }

            // A digging fork left in the grass, outside both the beds and path.
            Vector3 foot=At(-2.57f,-23.83f,-.05f);
            Vector3 handle=up+north*.21f-east*.17f, head=foot+handle*.29f;
            var dark=Dye(0x6c6864);
            rails.Board(head,head+handle*1.04f,.064f,.072f,Type);
            rails.Board(head+handle*1.04f-east*.139f,head+handle*1.04f+east*.139f,.069f,.067f,Type);
            rails.Board(head-east*.18f,head+east*.18f,.063f,.079f,dark);
            for(int i=0;i<4;i++)
            {
                var tine=east*((i-1.5f)*.11f);
                rails.Board(foot+tine,head+tine,.034f,.04f,dark);
            }
            var mesh=new Mesh{name="Kitchen beds • beans, cabbages and alliums"};
            mesh.SetVertices(points); mesh.SetColors(colours); mesh.SetTriangles(index,0);
            mesh.RecalculateNormals();
            var garden=Mat("Tended loam",Type);
            garden.SetFloat("_Detail",5);
            ShowMesh(mesh,garden);
        }
    }
}

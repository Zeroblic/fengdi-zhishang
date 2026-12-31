using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Scenery only. Set up before Stitch so all carpentry can share the
        // fence mesh. The rest of the market uses one vertex-coloured mesh.
        void MarketDay()
        {
            var square = new MarketGoods(rails,this);
            square.Booth(3.55f, 1.85f, -13, true);
            square.Booth(10.9f, -10.25f, 22, false);
            square.Handcart(3.28f, -10.61f, -22);
            square.Store(15.46f,2.44f,10);
            square.Store(27.78f,-7.11f,-22);
            square.Store(-28.22f,26.5f,-15);
            square.TrainingYard(24.95f,.43f,13);
            var provisions=Mat("Flax, willow and provisions",Color.white);
            provisions.SetFloat("_Detail",5);
            ShowMesh(square.Bake(),provisions);
        }

        sealed class MarketGoods
        {
            readonly Batch oak;
            readonly List<Vector3> points = new();
            readonly List<Color32> colours = new();
            readonly List<int> triangles = new();
            readonly Color flax = Dye(0xdac8a4), madder = Dye(0x9d4936),
                hoop = Dye(0x554a39), wicker = Dye(0xa87842), stave = Dye(0x925d32);
            readonly Color[] harvest = {Dye(0xa94424), Dye(0xd69942), Dye(0x7b923e), Dye(0x987742)};
            static readonly Vector3 Y = Vector3.up;
            Vector3 basePoint, along, back;
            readonly ManorStudy terrain;
            public MarketGoods(Batch oak,ManorStudy terrain) {this.oak=oak;this.terrain=terrain;}
            void StartAt(float x, float z, float yaw)
            {
                basePoint = terrain.At(x,z);
                var turn = Quaternion.Euler(0,yaw,0);
                along = turn * Vector3.right;
                back = turn * Vector3.forward;
            }
            Vector3 P(float x, float y, float z) => basePoint+x*along+z*back+y*Y;
            Vector3 Ground(Vector3 p) => terrain.At(p.x,p.z,-.035f);

            public Mesh Bake()
            {
                var mesh = new Mesh {name="Well court • market morning"};
                mesh.SetVertices(points);
                mesh.SetColors(colours);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                return mesh;
            }

            void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint, float shade=1)
            {
                int k=points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                colours.Add(tint*shade); colours.Add(tint); colours.Add(tint); colours.Add(tint*shade);
                triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
                triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
            }

            // Turn a short section of a barrel, willow basket, grain sack or
            // piece of produce. Narrow shoulders retain a visible bevel.
            void Turn(Vector3 p, float y, float h, float lo, float hi, Color tint,
                int sides=12, float variation=.08f)
            {
                for(int i=0;i<sides;i++)
                {
                    Vector3 Radius(int k) {
                        float a=k*(2*PI/sides);
                        return Sin(a)*along-Cos(a)*back;
                    }
                    var a=Radius(i); var b=Radius(i+1);
                    Panel(p+a*lo+Y*y,p+a*hi+Y*h,p+b*hi+Y*h,p+b*lo+Y*y,
                        tint*(1-variation*(.5f+.5f*Cos(i*3.4f))),.84f);
                }
            }

            void Cask(Vector3 p, float r)
            {
                Turn(p,0,r*1.37f,r*.83f,r,stave,16,.21f);
                Turn(p,r*1.37f,r*2.7f,r,r*.83f,stave,16,.21f);
                Turn(p,r*2.7f,r*2.7f,r*.83f,.006f,stave*1.16f,16);
                for(int i=0;i<4;i++)
                {
                    float t=i*.76f+.13f, w=r*(1.05f-.12f*Abs(t-1.35f));
                    Turn(p,t*r,(t+.14f)*r,w,w,hoop,16);
                }
            }
            void Sack(Vector3 p, float r)
            {
                Turn(p,0,r*.56f,.78f*r,r,flax*.68f);
                Turn(p,.56f*r,1.73f*r,r,.93f*r,flax*.72f);
                Turn(p,1.73f*r,2.22f*r,.93f*r,.22f*r,flax*.8f);
                Turn(p,2.2f*r,2.58f*r,.21f*r,.37f*r,flax*.77f);
                Turn(p,2.22f*r,2.33f*r,.3f*r,.31f*r,hoop);
            }

            void Bushel(Vector3 p, int fruit, float r)
            {
                Color crop=harvest[fruit];
                Turn(p,0,r*1.16f,r*.68f,r,wicker,12,.13f);
                for(int i=0;i<4;i++)
                {
                    float t=.26f+i*.29f, w=r*(.73f+.26f*t);
                    Turn(p,t*r,(t+.06f)*r,w,w,i==3 ? wicker*1.28f : wicker*.7f);
                }
                Turn(p,1.15f*r,1.48f*r,r,.025f*r,crop*.72f);
                for(int j=0;j<11;j++)
                {
                    float angle=j*2.4f;
                    var fruitBase=p+r*(1.31f-.017f*j)*Y+
                        (along*Cos(angle)+back*Sin(angle))*Sqrt(j)*r*.226f;
                    float size=r*(.23f+.035f*Sin(4*j));
                    var colour=crop*(1+.15f*Cos(3*j));
                    Turn(fruitBase,0,size,size*.6f,size,colour,6);
                    Turn(fruitBase,size,1.74f*size,size,.18f*size,colour*1.06f,6);
                }
            }

            public void Booth(float x, float z, float yaw, bool striped)
            {
                StartAt(x,z,yaw);
                float w=striped ? 2.08f : 1.82f;
                // A ridge, lower front rail and slightly slacker cloth towards
                // the centre. The short fall at the front hides the lashings.
                float Height(float d) => 2.97f-(d<.13f ? (.13f-d)*.57f : (d-.13f)*.78f);
                foreach(float side in new[]{-1,1})
                {
                    float u=(w-.2f)*side;
                    foreach(float d in new[]{-.83f,.96f})
                    {
                        var head=P(u,Height(d)-.18f,d);
                        oak.Board(Ground(head)-Y*.09f,head,.112f,.115f,Type);
                        oak.Board(head-Y*.45f,head-along*(side*.43f),.07f,.08f,Type);
                        oak.Board(head,P(u,2.73f,.13f),.092f,.102f,Type);
                    }
                }
                foreach(float d in new[]{-.83f,.96f,.13f})
                    oak.Board(P(-w-.1f,Height(d)-.235f,d),P(w+.1f,Height(d)-.235f,d),.105f,.113f,Type);

                const int panels=7, folds=4;
                Vector3 Cloth(int i,float d,float hem=0)
                {
                    float u=i/(float)(folds*panels), phi=i*PI*2/folds;
                    float bow=.106f*Sin(PI*u)+.032f*Sin(phi-.38f*d);
                    return P(w*(2*u-1),Height(d)-bow-hem,d);
                }
                for(int i=0;i<panels*folds;i++)
                {
                    int stripe=i/folds;
                    bool red=stripe==0 || stripe==6 || (striped && stripe%2==0);
                    var tone=(red ? madder : flax)*(1+.038f*Sin(i*3));
                    var a=Cloth(i,-1.08f); var b=Cloth(i+1,-1.08f);
                    var c=Cloth(i,.13f); var d=Cloth(i+1,.13f);
                    Panel(a,c,d,b,tone);
                    Panel(c,Cloth(i,1.12f),Cloth(i+1,1.12f),d,tone*.97f);
                    float Drop(int k)=>.165f+.04f*Sin((k%folds)*PI/folds);
                    Panel(Cloth(i,-1.08f,Drop(i)),a,b,Cloth(i+1,-1.08f,Drop(i+1)),
                        red ? madder*.92f : flax*.84f,.78f);
                }

                // Merchant's counter and stock sit slightly forward of the
                // awning to keep the baskets visible from the high camera.
                float edge=w-.46f;
                for(int i=0;i<3;i++)
                {
                    float v=-.93f-i*.29f;
                    oak.Board(P(-edge,.83f,v),P(edge,.83f,v),.278f,.082f,Type);
                    oak.Board(P(-edge,.26f+i*.219f,-1.56f),P(edge,.26f+i*.219f,-1.56f),
                        .065f,.195f,Type*.9f);
                }
                foreach(float side in new[]{-1,1})
                foreach(float d in new[]{-.89f,-1.575f})
                {
                    var end=P(side*(edge-.16f),.84f,d);
                    oak.Board(Ground(end),end,.11f,.12f,Type);
                }
                for(int j=-2;j<=2;j++)
                    Bushel(P(j*edge*.4f,.871f,-1.31f+.056f*Cos(j*3)),(j+(striped?2:4))%4,edge*.177f);
                Cask(Ground(P(-w-.25f,0,-.82f)),.34f);
                Sack(Ground(P(-w-.32f,0,-1.54f)),.277f);
                Sack(Ground(P(w-.32f,0,-1.69f)),.32f);
                Bushel(Ground(P(w+.22f,0,-1.09f)),striped?2:0,.398f);
            }

            public void Store(float x,float z,float yaw)
            {
                StartAt(x,z,yaw);
                Cask(Ground(P(0,0,0)),.45f);
                Cask(Ground(P(.91f,0,.16f)),.405f);
                Sack(Ground(P(.65f,0,-.53f)),.285f);
            }
            // Two woven targets leaned on timber tripods next to the barracks.
            public void TrainingYard(float x,float z,float yaw)
            {
                StartAt(x,z,yaw);
                float[] rings={.72f,.63f,.52f,.42f,.27f,.15f,.001f};
                for(int n=0;n<2;n++){
                    Vector3 p=P(n*1.93f,1.22f,0);
                    foreach(float side in new[]{-1,1})
                        oak.Board(Ground(p+side*.55f*along),p+.44f*Y,.16f,.14f,Type*.87f);
                    oak.Board(Ground(p+.87f*back),p+.4f*Y,.12f,.13f,Type*.73f);
                    p-=.18f*back;
                    Vector3 Rim(int i,float r) => p+r*(along*Cos(i*PI/12)+Y*Sin(i*PI/12));
                    for(int i=0;i<24;i++){
                        var lip=back*.16f;
                        Panel(Rim(i,.72f),Rim(i,.72f)+lip,Rim(i+1,.72f)+lip,Rim(i+1,.72f),wicker);
                        for(int j=0;j<6;j++){
                            float outer=rings[j],inner=rings[j+1];
                            Color c=j==0?wicker:j==1?stave:j==3 || j==5?madder:flax;
                            Panel(Rim(i,inner),Rim(i+1,inner),Rim(i+1,outer),Rim(i,outer),c);
                        }
                    }
                }
            }

            public void Handcart(float x,float z,float yaw)
            {
                StartAt(x,z,yaw);
                var hub=P(-.13f,.57f,0);
                oak.Board(hub-back*1.06f,hub+back*1.06f,.16f,.16f,Type);
                for(int i=0;i<5;i++)
                {
                    float v=(i-2)*.254f;
                    oak.Board(P(-1.12f,.718f,v),P(1.13f,.718f,v),.24f,.102f,Type);
                }
                foreach(float side in new[]{-1,1})
                {
                    var centre=hub+back*.805f*side;
                    Vector3 Rim(int n, float r)=>centre+r*(Cos(n*PI/9)*along+Sin(n*PI/9)*Y);
                    for(int i=0;i<18;i++)
                    {
                        oak.Board(Rim(i,.527f),Rim(i+1,.527f),.096f,.092f,Type);
                        if (i%2==0) oak.Board(centre,Rim(i,.5f),.043f,.04f,Type);
                    }
                    for(int i=0;i<3;i++)
                    {
                        float h=.851f+.164f*i;
                        oak.Board(P(-1.12f,h,.62f*side),P(1.12f,h,.62f*side),.078f,.124f,Type);
                        oak.Board(P(-1.1f*side,h,-.62f),P(-1.1f*side,h,.62f),.074f,.124f,Type);
                    }
                    foreach(float u in new[]{-1,1})
                        oak.Board(P(u,.718f,.64f*side),P(u,1.311f,.64f*side),.06f,.084f,Type);
                    oak.Board(P(.42f,.67f,.43f*side),P(2.75f,.46f,.43f*side),.082f,.087f,Type);
                    var leg=P(.97f,.711f,.42f*side);
                    oak.Board(Ground(leg),leg,.082f,.09f,Type);
                }
                Cask(P(-.63f,.768f,0),.413f);
                Sack(P(.088f,.768f,-.24f),.306f);
                Sack(P(.64f,.768f,.19f),.36f);
                Bushel(P(.016f,.768f,.32f),3,.234f);
            }
        }
    }
}

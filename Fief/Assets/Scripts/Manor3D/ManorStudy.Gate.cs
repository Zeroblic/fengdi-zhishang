using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Dress Bailey.Gate's existing reveals and open doors. Dimensions are
        // local to the arch centre, with the road on the negative Z side.
        void GateDress()
        {
            var centre = new Vector3(SeatX,SeatH,SeatZ-11);
            var x=Vector3.right; var y=Vector3.up; var z=Vector3.forward;
            var iron=Dye(0x403d38); var brass=Dye(0xc4964d);
            var straw=Dye(0xf6ce73); var damask=Dye(0x972f27);
            var vertices=new List<Vector3>();
            var colours=new List<Color32>();
            var indices=new List<int>();
            void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tone)
            {
                int i=vertices.Count;
                vertices.Add(centre+a); vertices.Add(centre+b);
                vertices.Add(centre+c); vertices.Add(centre+d);
                for(int k=0;k<4;k++) colours.Add(tone);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                indices.Add(i);indices.Add(i+2);indices.Add(i+3);
            }
            void Bar(Vector3 a,Vector3 b,float size,Color colour)
            {
                var axis=(b-a).normalized;
                var r=Vector3.Cross(axis,Abs(axis.y)>.93f ? x : y).normalized*(size*.5f);
                var u=Vector3.Cross(axis,r);
                for(int i=0;i<4;i++)
                {
                    Panel(a+r-u,a+r+u,b+r+u,b+r-u,colour);
                    var prev=r; r=u; u=-prev;
                }
                Panel(a-r-u,a-r+u,a+r+u,a+r-u,colour);
                Panel(b-r-u,b+r-u,b+r+u,b-r+u,colour);
            }

            void Hanging(int side)
            {
                // The rod is fixed below the coping on two forged hooks.
                Vector3 rod=new Vector3(side*2.30f,3.96f,-1.58f);
                Bar(rod-x*.525f,rod+x*.525f,.078f,iron);
                foreach(int dir in new[]{-1,1})
                {
                    Vector3 tip=rod+x*(dir*.512f);
                    Bar(tip-y*.067f,tip+y*.067f,.124f,brass);
                    Vector3 hook=rod+x*(dir*.325f);
                    Bar(hook+z*.36f,hook,.064f,iron);
                    Bar(hook+z*.32f-y*.24f,hook,.056f,iron);
                }

                // The gold hems and grain motif follow the same linen folds;
                // they have no billboard, transparency or extra light.
                Vector3 Woven(float u,float down,float trim=0)
                {
                    float f=Sin(u*19+down*.37f*side);
                    return rod+x*(u+side*.017f*down*down)-y*down-
                        z*(.024f+down*.026f+f*(.018f+.009f*down)+trim);
                }
                float Tip(float u) => 2.91f-Abs(u)*.97f;
                for(int i=0;i<16;i++)
                {
                    float u=-.416f+i*.052f, v=u+.052f;
                    for(int j=0;j<7;j++)
                    {
                        float a=j/7f, b=(j+1)/7f;
                        Panel(Woven(u,Tip(u)*b),Woven(u,Tip(u)*a),
                            Woven(v,Tip(v)*a),Woven(v,Tip(v)*b),
                            (i==1||i==14 ? brass : damask)*(1-.07f*Sin(i*1.5f+a)));
                    }
                    Panel(Woven(u,Tip(u)-.099f,.01f),Woven(u,Tip(u)-.17f,.01f),
                        Woven(v,Tip(v)-.17f,.01f),Woven(v,Tip(v)-.099f,.01f),straw);
                    Panel(Woven(u,.23f,.01f),Woven(u,.17f,.01f),
                        Woven(v,.17f,.01f),Woven(v,.23f,.01f),straw);
                }
                Vector3 Gold(float u,float v) => Woven(u,v,.039f);
                Panel(Gold(-.026f,2.12f),Gold(-.026f,.77f),
                    Gold(.026f,.77f),Gold(.026f,2.12f),straw);
                Panel(Gold(-.084f,.78f),Gold(0,.505f),Gold(.084f,.78f),Gold(0,.94f),straw);
                for(int i=0;i<3;i++)
                {
                    float h=1.22f+i*.27f;
                    Panel(Gold(-.04f,h),Gold(-.209f,h-.138f),Gold(-.242f,h-.357f),Gold(-.045f,h-.183f),straw);
                    Panel(Gold(.04f,h),Gold(.045f,h-.183f),Gold(.242f,h-.357f),Gold(.209f,h-.138f),straw);
                }
            }

            void Lantern(int side)
            {
                // A goose-neck bracket anchored into the *side* of each pier
                // keeps the fixtures clear of both the cloth and the gateway.
                var mount = new Vector3(side*2.71f,2.60f,-1.09f);
                var hook = new Vector3(side*3.15f,2.6f,-1.58f);
                Bar(mount,mount-.51f*y,.11f,iron);
                Bar(mount,hook,.067f,iron);
                Bar(mount-y*.39f,Vector3.Lerp(mount,hook,.77f),.059f,iron);
                Bar(hook,hook-.26f*y,.04f,iron);
                var cap=hook-.38f*y;
                var foot=cap-.41f*y;
                Bar(foot,cap,.278f,Dye(0xefbe6a));
                for(int i=0;i<4;i++)
                {
                    var a=Quaternion.Euler(0,90*i,0)*(x-z)*.158f;
                    var b=Quaternion.Euler(0,90*(i+1),0)*(x-z)*.158f;
                    Bar(foot+a,cap+a,.042f,iron);
                    Bar(foot+a,foot+b,.061f,iron);
                    Bar(cap+a,cap+b,.052f,iron);
                    Panel(cap+b*1.24f,cap+.172f*y+b*.17f,cap+.172f*y+a*.17f,cap+a*1.24f,iron);
                }
            }

            foreach(int side in new[]{-1,1})
            {
                Hanging(side);
                Lantern(side);
                // Existing door leaf directions and crossbeam heights in Bailey.Gate.
                var hinge=new Vector3(side*1.58f,0,-.62f);
                var leaf=new Vector3(side<0?.41f:-.22f,0,1).normalized;
                var outward=Vector3.Cross(leaf,y)*side;
                Bar(hinge+y*.22f,hinge+y*1.99f,.149f,iron);
                foreach(float height in new[]{.465f,1.715f})
                {
                    var strap=hinge+outward*.113f+y*height;
                    Bar(strap,strap+leaf*1.46f,.088f,iron);
                    for(int i=0;i<4;i++)
                    {
                        var bolt=strap+leaf*(.13f+i*.399f);
                        Bar(bolt,bolt+outward*.067f,.066f,brass);
                    }
                }
                var ring=hinge+leaf*1.34f+y*1.105f+outward*.16f;
                Bar(ring+y*.122f,ring+y*.122f-outward*.13f,.072f,brass);
                Vector3 Link(int i) => ring+.125f*(leaf*Sin(i*PI/5)+y*Cos(i*PI/5));
                for(int i=0;i<10;i++) Bar(Link(i),Link(i+1),.04f,iron);
            }

            var mesh=new Mesh {name="Harvest standards and gate ironwork"};
            mesh.SetVertices(vertices); mesh.SetColors(colours);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            // Same untextured vertex-colour surface used by field details,
            // but let these solid props cast shadows on the stonework.
            ShowMesh(mesh,foliage);
        }
    }
}

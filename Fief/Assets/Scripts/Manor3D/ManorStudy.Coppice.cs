using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Geometry is generated once in world space and culled per small patch.
        // Y is measured against the previous crown, not the surrounding hill.
        sealed class Coppice
        {
            readonly List<Vector3> points=new(),normals=new();
            readonly List<Vector2> uv=new();
            readonly List<Color32> colours=new();
            readonly List<int> triangles=new();
            static readonly Vector3 up=Vector3.up;
            const float Turn=2.39996323f;
            readonly ManorStudy map;
            internal Coppice(ManorStudy map) { this.map=map; }
            System.Random seed;
            float R(float a=0,float b=1)=>a+(b-a)*(float)seed.NextDouble();
            static Vector3 Dir(float a)=>new(Cos(a),0,Sin(a));
            static Vector3 Side(Vector3 d)=>new(-d.z,0,d.x);
            Color bark,leaf;
            bool fir;

            void Point(Vector3 p,Vector3 normal,Vector2 coords,Color color)
            {
                points.Add(p);
                normals.Add(normal.normalized);
                uv.Add(coords);
                colours.Add(color);
            }
            void Quad(int a,int b,int c,int d)
            {
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(c);triangles.Add(b);triangles.Add(d);
            }

            // Taper a shoot about its own axis. Negative U identifies bark,
            // so the shader never clips it or moves the base in the breeze.
            void Limb(Vector3 a,Vector3 b,float bottom,float top,int sides=5)
            {
                Vector3 along=(b-a).normalized;
                Vector3 v=Vector3.Cross(along,Abs(along.y)>.95f?Vector3.right:up).normalized;
                Vector3 w=Vector3.Cross(along,v);
                int first=points.Count;
                for(int j=0;j<sides;j++)
                {
                    float angle=j*(2*PI/sides);
                    var n=v*Cos(angle)+w*Sin(angle);
                    float radius=R(.92f,1.13f);
                    var tint=bark*R(.83f,1.15f);
                    Point(a+n*(bottom*radius),n,Vector2.left,tint*.84f);
                    Point(b+n*(top*radius),n,Vector2.left,tint);
                    int i=first+2*j,k=first+2*((j+1)%sides);
                    Quad(i,i+1,k,k+1);
                }
            }
            // Each group is a fan in space. Cambered normals give the whole
            // mass a lit side and a cool underside, rather than flat cards.
            void Spray(Vector3 p,Vector3 reach,Vector3 span,Vector3 normal,Color tint)
            {
                int i=points.Count;
                float u=R()<.5f?0:.5f, v=fir?.5f:0;
                var tilt=span.normalized*.38f;
                var tip=normal+reach.normalized*.29f+up*.29f;
                var baseColour=tint*.71f;
                baseColour.a=.06f;
                tint.a=R(.64f,1);
                Point(p-span,normal-tilt,new(u,v),baseColour);
                Point(p+span,normal+tilt,new(u+.5f,v),baseColour);
                Point(p+reach-span,tip-tilt,new(u,v+.5f),tint);
                Point(p+reach+span,tip+tilt,new(u+.5f,v+.5f),tint);
                Quad(i,i+1,i+2,i+3);
            }
            void Fan(Vector3 bud,Vector3 axis,float size,float light)
            {
                float a=R(0,6.28f);
                for(int j=0;j<8;j++)
                {
                    var outward=Dir(a+j*Turn);
                    float slope=j<3?R(-.72f,-.17f):j<6?R(.04f,.53f):R(.85f,1.62f);
                    var d=(outward+axis*.4f+up*slope).normalized;
                    var span=Vector3.Cross(d,up+Side(outward)*R(-.86f,.86f)).normalized;
                    var normal=outward*.64f+up*(.43f+slope*.66f)+axis*.35f;
                    float length=size*R(.82f,1.14f);
                    var colour=leaf*light*R(.88f,1.16f)*(1+slope*.13f);
                    Spray(bud-d*(length*.21f),d*length,span*(length*R(.40f,.61f)),normal,colour);
                }
            }

            void Oak(Vector3 root,float w,float h)
            {
                var lean=Dir(R(0,6.28f));
                var foot=root+lean*(.012f*w)+up*(h*.105f);
                var crotch=foot+lean*(.046f*w)+up*(h*.145f);
                var low=crotch+Side(lean)*(.077f*w)+up*(h*.17f);
                var high=low-lean*(w*.065f)+up*(h*.205f);
                Limb(root-up*(w*.13f),foot,.084f*w,.052f*w,12);
                Limb(foot-up*(w*.023f),crotch,.056f*w,.047f*w,11);
                Limb(crotch-up*(w*.025f),low,.049f*w,.036f*w,10);
                Limb(low-up*(w*.019f),high,.047f*w,.03f*w,8);
                Color dry=bark;
                bark=Color.Lerp(dry,Dye(0x3c3827),.55f);
                for(int i=0;i<8;i++)
                {
                    var dir=Dir(i*Turn);
                    // Sink each root independently into the slope.
                    var knee=root+dir*(w*R(.073f,.103f));
                    knee.y=map.Hill(knee.x,knee.z)+w*.003f;
                    var toe=knee+dir*(w*R(.052f,.10f))+Side(dir)*(w*R(-.039f,.042f));
                    toe.y=map.Hill(toe.x,toe.z)-.016f*w;
                    Limb(foot+up*R(-.04f,.025f)*h,knee,w*.030f,w*.014f,6);
                    Limb(knee,toe,w*.015f,w*.003f);
                }
                bark=dry;
                float start=R(0,2*PI);
                for(int i=0;i<14;i++)
                {
                    float t=i/13f;
                    float angle=start+Turn*i+R(-.24f,.24f);
                    var d=Dir(angle);
                    var side=Side(d);
                    float radius=w*Lerp(.374f,.084f,Pow(t,2.7f))*R(.83f,1.09f);
                    var anchor=i<5?Vector3.Lerp(crotch,low,i*.195f):Vector3.Lerp(low,high,(i-5)*.125f);
                    var bud=root+d*radius+up*(h*(.413f+.419f*t+R(-.042f,.032f)));
                    var elbow=Vector3.Lerp(anchor,bud,.53f)+side*(w*R(-.062f,.062f))-up*(h*.009f);
                    Limb(anchor,elbow,w*R(.019f,.028f),w*.019f,7);
                    Limb(elbow,bud,w*.021f,w*.009f,6);
                    float size=w*R(.164f,.202f);
                    for(int j=-1;j<=1;j++)
                    {
                        var origin=j==0 ? bud : Vector3.Lerp(elbow,bud,R(.39f,.85f));
                        var axis=(d*R(.11f,.58f)+side*(.88f*j)+up*R(.05f,.92f)).normalized;
                        var twig=origin+axis*(size*R(.32f,.79f));
                        Limb(origin,twig,.011f*w,.003f*w);
                        Fan(twig,axis,size*R(.84f,1.08f),Lerp(.70f,1.07f,t)*R(.91f,1.09f));
                    }
                }
            }

            void Fir(Vector3 root,float w,float h)
            {
                var lean=Dir(R(0,6.28f))*(w*.054f);
                var trunk=up*h+lean;
                Limb(root-up*(w*.21f),root+trunk*.37f,w*.068f,w*.041f,9);
                Limb(root+trunk*.36f,root+trunk*.975f,w*.043f,w*.004f,8);
                float start=R(0,2*PI);
                for(int level=0;level<11;level++)
                {
                    float f=level*.1f;
                    int boughs=level>7?5:7;
                    for(int j=0;j<boughs;j++)
                    {
                        var d=Dir(start+Turn*level+2*PI*(j+R(-.19f,.19f))/boughs);
                        var p=root+trunk*(.193f+f*.74f+R(-.021f,.017f));
                        float length=w*R(.33f,.446f)*(1-.82f*Pow(f,1.32f));
                        var slope=Lerp(-.31f,.51f,f)+R(-.19f,.19f);
                        var tip=p+(d+up*slope)*length;
                        var crook=(p+tip)*.5f-up*(length*.19f);
                        Limb(p,crook,.013f*w,.007f*w,4);
                        Limb(crook,tip,.008f*w,.002f*w,4);
                        var colour=leaf*Lerp(.72f,1.24f,f)*R(.86f,1.12f);
                        for(int k=0;k<6;k++)
                        {
                            int side=k%2==0 ? -1 : 1;
                            float t=k*.13f;
                            var branch=Vector3.Lerp(p,tip,t)-up*(length*t*(1-t)*.7f);
                            var axis=d*(1-t*.22f)+Side(d)*(.74f*side)+up*(slope+R(-.6f,.1f));
                            var span=(Side(axis)+up*side*R(-.9f,.54f)).normalized;
                            Spray(branch,axis*(length*R(.33f,.54f)),span*(length*.228f),d+up*.65f,colour*R(.77f,1));
                        }
                        Spray(crook,tip-crook+d*(length*.24f),Side(d)*(length*.29f),d+up,colour*1.15f);
                    }
                }
                for(int j=0;j<6;j++)
                {
                    var dir=Dir(j*Turn);
                    Spray(root+trunk*.91f,trunk*.094f+dir*w*.06f,Side(dir)*(.06f*w),up+dir,leaf*1.28f);
                }
            }

            public void Grow(Sapling tree)
            {
                var p=tree.root;
                seed=new System.Random(RoundToInt(p.x*6891)+RoundToInt(p.z*517));
                fir=tree.fir;
                float hue=Repeat(Abs(p.x*.382f+p.z*.757f),1);
                bark=Color.Lerp(Dye(0x574632),Dye(0x80735d),R(.1f,.82f));
                leaf=fir ? Color.Lerp(Dye(0x395d42),Dye(0x607633),hue) :
                    Color.Lerp(Dye(0x466635),Dye(0x958536),hue);
                if(!fir && hue>.92f) leaf=Color.Lerp(leaf,Dye(0xc96f29),(hue-.92f)*12.5f);
                if(fir) Fir(p,tree.width,tree.height);
                else {
                    // A little headroom between the old oak and the gate arch.
                    bool roadside=Abs(p.x+20.6f)<1 && Abs(p.z-4.9f)<1;
                    Oak(p,tree.width,tree.height*(roadside ? .93f : 1));
                }
            }

            public Mesh Bake(Vector2Int id)
            {
                var mesh=new Mesh{name="Glade • crowns "+id};
                if(points.Count>=65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours);
                mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}

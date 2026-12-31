using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // After Wilderness and Borders: the large individual trees supply the
        // centres of the leaf drifts. No per-plant objects or update callbacks.
        void DressUnderstory() => new Understory(this).Grow();

        sealed class Understory
        {
            readonly ManorStudy map;
            readonly System.Random seed = new(82143);
            readonly List<Vector3> points = new(), normals = new();
            readonly List<Color32> colours = new();
            readonly List<int> faces = new();
            static readonly Vector3 Up = Vector3.up;
            const float Turn = 2.399963f; // successive shoots, not concentric rings
            const int Limit = 80000;

            public Understory(ManorStudy owner) { map=owner; }
            float R(float a=0,float b=1) => a+(b-a)*(float)seed.NextDouble();
            static Vector3 Ray(float angle) => new(Cos(angle),0,Sin(angle));
            static Vector3 Across(Vector3 d) => new(-d.z,0,d.x);

            // r includes the spread of the outer leaves. Reserve both possible
            // building uses of each plot, even if it happens to be vacant.
            bool Clear(Vector3 p,float r)
            {
                float x=p.x,z=p.z;
                if(x< -83+r || x>2-r || z< -30+r || z>65-r) return false;
                if(map.Reserved(x,z,r) || map.Shore(x,z)<4.1f+r ||
                   map.Access(x,z)<.42f+r || Court(x,z)>.06f) return false;
                if(Seat(x,z)<1.19f+r/11 || Abs(x-SeatX)<4+r && z>13-r && z<17) return false;
                if(x> -16-r && z<10.6f+r || x> -17-r && z< -12-r) return false;
                if(x> -69-r && x< -40.8f+r && Abs(z-Ford+.66f)<5.4f+r) return false;
                if(Abs(x+39.6f)<.64f+r && Abs(z-Ford-3.74f)<.5f+r) return false;
                // Split rails along the south verge; the road bends away here.
                if(x> -35.6f-r && x< -16.5f+r &&
                   Abs(z+15.5f-Max(0,-24-x)*.155f-Max(0,x+24)*.1f)<.36f+r) return false;
                return true;
            }
            int Vertex(Vector3 p,Vector3 n,Color c)
            {
                points.Add(p); normals.Add(n.normalized); colours.Add(c);
                return points.Count-1;
            }
            void Face(int a,int b,int c) { faces.Add(a); faces.Add(b); faces.Add(c); }

            // A tapered stem in the fixed camera's image plane. The leaves
            // themselves turn in 3D and vary in angle along the shoot.
            void Stem(Vector3 a,Vector3 b,Color c,float w)
            {
                var side=Vector3.Cross(b-a,new Vector3(0,.73f,-1)).normalized*w;
                int k=Vertex(a-side,Up,c*.52f);
                Vertex(a+side,Up,c*.66f);
                Vertex(b+side*.62f,Up,c);
                Vertex(b-side*.62f,Up,c*.86f);
                Face(k,k+1,k+2); Face(k,k+2,k+3);
            }
            void Leaf(Vector3 p,Vector3 d,Vector3 width,Color c)
            {
                var n=Vector3.Cross(width,d).normalized;
                if(n.y<0) n=-n;
                var mid=p+d*.46f+Up*(width.magnitude*.43f);
                int k=Vertex(p,n+Up,c*.49f);
                Vertex(mid-width,n+Up*.6f,c*.83f);
                Vertex(p+d,n+Up,c*1.21f);
                Vertex(mid+width,n+Up*.24f,c);
                Face(k,k+1,k+2); Face(k,k+2,k+3);
            }

            void Grass(Vector3 p,float h,Color c)
            {

                float start=R(0,6.28f);
                int count=seed.Next(5,10);
                for(int i=0;i<count;i++)
                {
                    var d=Ray(start+Turn*i+R(-.27f,.27f));
                    var foot=p+d*R(.01f,.11f);
                    float rise=h*R(.48f,1.08f);
                    var lean=(d*R(.17f,.61f)+Vector3.right*.14f)*rise;
                    var side=Across(d)*R(.017f,.041f);
                    var elbow=foot+Up*rise*.64f+lean*.26f;
                    var n=d+Up*.79f;
                    Color tint=c*R(.76f,1.13f);
                    int k=Vertex(foot-side,n,tint*.29f);
                    Vertex(foot+side,n,tint*.37f);
                    Vertex(elbow+side*.78f,n,tint);
                    Vertex(elbow-side*.78f,n,tint*.88f);
                    Vertex(foot+Up*rise+lean,n+Up,tint*1.3f);
                    Face(k,k+1,k+2); Face(k,k+2,k+3); Face(k+2,k+3,k+4);
                }
            }
            void Fern(Vector3 p,float scale)
            {

                float start=R(0,6.28f);
                int count=seed.Next(5,8);
                for(int i=0;i<count;i++)
                {
                    var d=Ray(start+i*Turn+R(-.13f,.13f));
                    var side=Across(d);
                    float size=scale*R(.67f,1), lift=R(.33f,.72f);
                    var tint=Color.Lerp(Dye(0x284e25),Dye(0x7f9c35),R(.08f,.86f));
                    var prev=p;
                    for(int j=1;j<=5;j++)
                    {
                        float t=j*.2f;
                        var q=p+(d*(.32f*t+.60f*t*t)+Up*(lift*t+.98f*t*(1-t)))*size;
                        Stem(prev,q,tint,.013f*size);
                        float span=size*(.21f-.10f*t);
                        for(int s=-1;s<=1;s+=2)
                        {
                            var a=Vector3.Lerp(prev,q,s<0?.71f:.88f);
                            var dir=side*(s*span)+d*(.135f*size)+Up*(.14f-.16f*t)*size;
                            Leaf(a,dir,(d-side*s*.53f)*(.25f*span),tint*(.66f+.54f*t));
                        }
                        prev=q;
                    }
                }
            }
            void Shrub(Vector3 p,float size)
            {

                float start=R(0,6.28f);
                var green=Color.Lerp(Dye(0x254728),Dye(0x85812d),R(.1f,.77f));
                int count=seed.Next(9,14);
                for(int i=0;i<count;i++)
                {
                    var d=Ray(start+i*Turn);
                    float span=R(.13f,.67f);
                    var a=p+d*.062f;
                    var b=a+(Up*(1.3f-span)*R(.65f,1)+d*span)*size;
                    Stem(a,b,Dye(0x5f4829),.018f*size);
                    var tip=Color.Lerp(green,Dye(0xb8ad49),R(0,.48f));
                    for(int j=0;j<8;j++)
                    {
                        float t=(j+3)/10f;
                        var side=Ray(start+i*Turn+j*2.76f);
                        float length=R(.18f,.32f)*size;
                        Leaf(Vector3.Lerp(a,b,t),(side+Up*R(.08f,.74f))*length,
                             Across(side)*(.27f*length),Color.Lerp(green*.56f,tip,t*t));
                    }
                }
            }
            void Flower(Vector3 p,Color c)
            {

                float a=R(0,6.28f), r=R(.064f,.109f);
                var centre=p+Up*R(.41f,.79f)+Ray(a)*.11f;
                Stem(p,centre,Dye(0x5b722c),.011f);
                for(int j=0;j<5;j++)
                {
                    var d=Ray(a+j*1.25664f);
                    Leaf(centre,(d+Up*R(.11f,.58f))*r,Across(d)*(.32f*r),c);
                }
                var pollen=Dye(0xdf9822);
                int k=Vertex(centre+Up*.06f,Up,pollen);
                for(int j=0;j<3;j++) Vertex(centre+Ray(j*2.0944f)*.039f,Up,pollen);
                Face(k,k+1,k+2); Face(k,k+2,k+3); Face(k,k+3,k+1);
            }
            void Fallen(Vector3 p)
            {

                var d=Ray(R(0,6.28f))*R(.14f,.27f);
                var q=map.At(p.x+d.x,p.z+d.z,.032f);
                Leaf(p,q-p,Across(d)*R(.22f,.39f),
                     Color.Lerp(Dye(0x633b19),Dye(0xd59839),R())*R(.73f,.97f));
            }
            void Drift(Vector3 centre,float radius,bool shade)
            {
                if(!Clear(centre,.22f)) return;
                var axis=Ray(R(0,6.28f));
                var c=shade ? Color.Lerp(Dye(0x304b22),Dye(0x839435),R()) :
                              Color.Lerp(Dye(0x687827),Dye(0xc4ad4e),R());
                float h=R(.39f,.86f);
                int count=seed.Next(6,13);
                bool flowering=!shade && R()<.21f;
                Color petal=R()<.78f ? Dye(0xffefba) : Dye(0xb8a5d5);
                for(int j=0;j<count && faces.Count<3*(Limit-300);j++)
                {
                    float amount=R(), width=amount*radius;
                    var p=centre+(axis*R(-1,1)+Across(axis)*R(-.62f,.62f))*width;
                    if(j==0 && shade && Clear(p,1.07f))
                    {
                        var root=map.At(p.x,p.z,-.088f);
                        if(R()<.28f) Shrub(root,R(.66f,1));
                        else Fern(root,R(.61f,.98f));
                    }
                    else if(flowering && j<4 && Clear(p,.25f)) Flower(map.At(p.x,p.z,-.05f),petal);
                    else if(shade && R()<.47f && Clear(p,.28f)) Fallen(map.At(p.x,p.z,.028f));
                    else if(Clear(p,.61f)) Grass(map.At(p.x,p.z,-.068f),h*(1-.45f*amount),c);
                }
            }

            public void Grow()
            {
                // Focal groups in the oak shade, at the shoulders of the bridge,
                // and where the woods give way to the rear of the curtain wall.
                foreach(var p in new Vector3[]{
                    new(-22.4f,0,4.9f),new(-20,0,2.8f),new(-19,0,6.4f),new(-22,0,9.8f),
                    new(-38.9f,0,-7.1f),new(-37.2f,0,-5.8f),new(-41,0,-17),new(-71,0,-7),
                    new(-35.8f,0,30),new(-33,0,37),new(-28,0,41),new(-13,0,42),new(-3,0,37)})
                    Drift(p,1.75f,true);
                foreach(var tree in map.GetComponentsInChildren<MeshRenderer>())
                {
                    if(tree.name is not ("Tripo D02" or "Tripo D06" or "Tripo L03" or "Tripo L04")) continue;
                    var p=tree.transform.position;
                    if(p.x< -83 || p.x>2 || p.z< -30 || p.z>65 || tree.bounds.size.y<3) continue;
                    float radius=Clamp(tree.bounds.extents.x*.76f,1.15f,3);
                    float a=R(-2.9f,-.24f);
                    Drift(p+Ray(a)*radius,1.8f,true);
                    if(R()<.46f) Drift(p+Ray(a+Turn)*radius,1.3f,true);
                }
                // Scatter ground cover around the visible flares of older trunks.
                foreach(var t in map.gladeTrees)
                {
                    if(t.width<4 || t.fir) continue;
                    float a=R(-2.86f,-.31f);
                    for(int j=0;j<6 && faces.Count<3*(Limit-300);j++)
                    {
                        var p=t.root+Ray(a+R(-.88f,.88f))*t.width*R(.118f,.206f);
                        if(!Clear(p,.79f)) continue;
                        var root=map.At(p.x,p.z,-.052f);
                        if(j==0) Fern(root,.79f);
                        else Grass(root,R(.31f,.58f),Color.Lerp(Dye(0x435f26),Dye(0x929934),R()));
                    }
                }
                // Track shoulders: sample from the same signed distance as the
                // ground shader, not two parallel strips running through yards.
                for(int i=0;i<1050;i++)
                {
                    float x=R(-46,-12),z=R(-17,14);
                    float road=map.Access(x,z);
                    if(road<1.1f || road>2.65f || N(x+7,z,.27f)<.29f) continue;
                    Drift(new Vector3(x,0,z),R(.84f,1.54f),false);
                }
                for(int i=0;i<385 && faces.Count<3*(Limit-300);i++)
                {
                    float x=R(-83,2),z=R(-30,65);
                    float trees=map.Trees(x,z);
                    if(N(x+69,z-13,.13f)+.18f*trees<.43f) continue;
                    Drift(new Vector3(x,0,z),R(1.23f,3.44f),trees>.13f || R()<.26f);
                }
                if(faces.Count==0) return;
                var mesh=new Mesh { name="Glade • bracken and verge", indexFormat=IndexFormat.UInt32 };
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours);
                mesh.SetTriangles(faces,0);
                mesh.UploadMeshData(true);
                map.RegisterGlade(map.ShowMesh(mesh,map.foliage,false),3.5f);

            }
        }
    }
}

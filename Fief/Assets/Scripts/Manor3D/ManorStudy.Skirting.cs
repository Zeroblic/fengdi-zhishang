using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // One small mesh owned by the cached court, not the glade zoom layers.
        void DressFooting(Transform court,int grade)
        {
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var colours=new List<Color32>();
            var triangles=new List<int>();
            var up=Vector3.up;
            var centre=new Vector3(SeatX,0,SeatZ);
            // Outer edge of the lowest projecting course in Bailey.Curtain.
            float foot=grade==1 ? .61f : grade==2 ? .76f : .91f;
            Vector3 Out(float a) => new(Sin(a),0,-Cos(a));
            var random=new System.Random(4913);
            float Range(float a,float b) => Lerp(a,b,(float)random.NextDouble());
            int Point(Vector3 p,Vector3 normal,Color c)
            {
                vertices.Add(court.InverseTransformPoint(p));
                normals.Add(normal.normalized);
                colours.Add(c);
                return vertices.Count-1;
            }
            void Face(int i,int j,int k)
            {
                triangles.Add(i); triangles.Add(j); triangles.Add(k);
            }
            bool Open(Vector3 q)
            {
                if(q.z<0 && Abs(q.x)<4.6f) return false;
                float r=grade==3 ? 2.65f : 2.54f;
                if((q-Bailey.Rim(grade==3 ? 1.27f : 1.01f)).sqrMagnitude<r*r ||
                   (q-Bailey.Rim(4.57f)).sqrMagnitude<r*r) return false;
                if(grade>1 && (q-Bailey.Rim(Sign(q.x)*2.38f)).sqrMagnitude<2.21f*2.21f) return false;
                if(grade==3 && (q-new Vector3(Sign(q.x)*5.04f,0,-10.52f)).sqrMagnitude<1.88f*1.88f) return false;
                return Access(SeatX+q.x,SeatZ+q.z)>1.2f;
            }

            // Flat limestone chips: small faces of differing slopes and a
            // darker buried rim, rather than a row of round grey boulders.
            void Chip(Vector3 p,float a,float r)
            {
                var d=Out(a);
                var side=Out(a+PI*.5f);
                var tint=Color.Lerp(Dye(0x594833),Dye(0xa79c7a),Range(.18f,.83f));
                int top=Point(p+(up*.59f+d*.27f)*r,up,tint);
                for(int j=0;j<5;j++)
                {
                    float t=j*PI*.4f;
                    var edge=(d*Cos(t)+side*(Sin(t)*.67f))*Range(.78f,1.14f);
                    Point(p+edge*r+up*r*.12f,up+edge,tint*.77f);
                    Point(p+edge*r*.92f-up*r*.48f,edge,tint*.34f);
                }
                for(int j=0;j<5;j++)
                {
                    int b=top+1+j*2,c=top+1+(j+1)%5*2;
                    Face(top,c,b); Face(b,c,c+1); Face(c+1,b+1,b);
                }
            }
            void Tuft(Vector3 p,float angle,float size,Color green)
            {
                for(int i=0;i<7;i++)
                {
                    var d=Out(angle+2.4f*i);
                    var a=p+d*Range(.02f,.109f);
                    var side=Vector3.Cross(d,up)*Range(.029f,.053f);
                    var h=size*Range(.51f,1);
                    var tip=a+(up+d*Range(.32f,.84f))*h;
                    var fold=Vector3.Lerp(a,tip,.45f)+up*h*.24f;
                    var tint=green*Range(.78f,1.17f);
                    var n=up*.75f+d;
                    int k=Point(a-side,n,tint*.26f);
                    Point(a+side,n,tint*.34f);
                    Point(fold+side*.61f,n,tint);
                    Point(fold-side*.61f,n,tint*.84f);
                    Point(tip,n+up,tint*1.22f);
                    Face(k,k+1,k+2); Face(k,k+2,k+3); Face(k+2,k+3,k+4);
                }
            }
            void Fronds(Vector3 p,float a)
            {
                // Three tiny fans lean out from the stone, never into it.
                for(int j=-1;j<=1;j++)
                {
                    var d=Out(a+j*.97f);
                    var side=Vector3.Cross(d,up);
                    var tint=Color.Lerp(Dye(0x335020),Dye(0x879439),Range(.14f,.83f));
                    float scale=Range(.86f,1.36f);
                    var root=p;
                    for(int i=1;i<=4;i++)
                    {
                        float t=i*.25f;
                        var q=p+(d*(.33f*t)+up*(.63f*t-.42f*t*t))*scale;
                        int k=Point(root-side*.012f,up,tint*.56f);
                        Point(root+side*.012f,up,tint*.7f);
                        Point(q+side*.01f,up,tint);
                        Point(q-side*.01f,up,tint);
                        Face(k,k+1,k+2); Face(k,k+2,k+3);
                        for(int s=-1;s<=1;s+=2)
                        {
                            var start=Vector3.Lerp(root,q,.48f);
                            var tip=start+(side*s*(.117f-.053f*t)+d*.061f+up*.022f)*scale;
                            int leaf=Point(start,up,tint*.52f);
                            Point(tip,up+.4f*side*s,tint*1.19f);
                            Point(q,up,tint*.87f);
                            Face(leaf,leaf+1,leaf+2);
                        }
                        root=q;
                    }
                }
            }

            // Signed angles from the south gate. Break up the bare runs of
            // masonry; leave the coloured flower beds on both flanks open.
            float[] patches={-.405f,-.565f,-.755f,-.95f,-1.24f,-1.52f,-1.98f,
                             -2.19f,-2.70f,2.94f,2.08f,1.78f,.81f,.485f,.362f};
            foreach(float angle in patches)
            {
                // Per-clump seeds keep later groups in place when an upgrade
                // replaces one of the earlier planting sites with a turret.
                random=new System.Random(4913+RoundToInt(angle*1000));
                bool foreground=angle<-.32f && angle> -1.53f;
                float arc=Range(.034f,.083f), reach=foreground?Range(.56f,1.27f):Range(.37f,.87f);
                var c=Color.Lerp(Dye(0x4b6428),Dye(0xa79943),Range(.13f,.78f));
                int count=random.Next(7,14);
                for(int j=0;j<count;j++)
                {
                    float a=angle+Range(-arc,arc);
                    float gap=.21f+reach*Pow(Range(0,1),1.19f);
                    var q=Bailey.Rim(a)+Out(a)*(foot+gap);
                    if(!Open(q)) continue;
                    var p=At(centre.x+q.x,centre.z+q.z,-.024f);
                    if(j==0 && foreground) Fronds(p,a);
                    else if(j%3==1) Chip(p+up*.023f,Range(0,PI),Range(.103f,.254f));
                    else Tuft(p,a,Range(.18f,.48f),c);
                }
            }
            if(triangles.Count==0) return;
            var mesh=new Mesh {name="Curtain • grass and stone chips "+grade};
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colours);
            mesh.SetTriangles(triangles,0);
            JobMesh(court,mesh,foliage,false);
        }
    }
}

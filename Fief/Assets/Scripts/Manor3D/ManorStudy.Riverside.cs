using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Water is at y=0. The visible edge is where the sloping terrain meets
        // this plane, not the centre of the sand band returned by Shore().
        float Waterline(float z, int side)
        {
            float mid=Middle(z), low=Breadth(z)-3, high=low+6;
            for(int i=0;i<10;i++){
                float r=(low+high)*.5f;
                if(Hill(mid+side*r,z)>0) high=r; else low=r;
            }
            return mid+side*(low+high)*.5f;
        }

        // Project the existing shore end of the pier with the same survey as the lots.
        Vector3 landing;
        GameObject levee, barricades;

        void SyncRiverWorks(Chapter chapter)
        {
            void Show(GameObject works,bool finished)
            {
                if (!works || works.activeSelf==finished) return;
                works.SetActive(finished);
                lightDirty=true;
            }
            Show(levee,chapter.LeveeRepaired);
            Show(barricades,chapter.FordFortified);
        }

        // Reuse the local masonry and timbers. Leave the pier and boat clear;
        // the embankment stays in place when the shoals are later barricaded.
        void RiverWorks()
        {
            var wall=new Batch();
            var stakes=new Batch();
            var up=Vector3.up;
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 Bank(float d)
                {
                    float z=landing.z+side*d;
                    return new Vector3(Waterline(z,-1),0,z);
                }
                var a=Bank(2);
                var b=Bank(8);
                var joint=(b-a).normalized*.035f;
                for (int i=0;i<5;i++)
                {
                    var start=Vector3.Lerp(a,b,i/5f);
                    var end=Vector3.Lerp(a,b,(i+1)/5f);
                    wall.Board(start+up*.34f,end+up*.34f,1.08f,1.55f,Type*.68f);
                    wall.Board(start+joint+up*1.23f,end-joint+up*1.23f,1.24f,.25f,
                        Type*(i%2==0 ? 1f : .86f));
                }

                var across=Vector3.Cross(up,(b-a).normalized)*side;
                a+=across*1.62f;
                b+=across*1.62f;
                stakes.Board(a+up*.92f,b+up*.92f,.31f,.31f,Type*.72f);
                for (int i=0;i<5;i++)
                {
                    var foot=Vector3.Lerp(a,b,.08f+i*.21f);
                    var arm=across*(i%2==0 ? .91f : -.91f);
                    stakes.Board(foot-arm-up*.24f,foot+arm+up*2.08f,.27f,.27f,Type);
                    stakes.Board(foot+arm+up*2.08f,foot+arm*1.14f+up*2.25f,.14f,.14f,Dye(0xffdc93));
                }
            }
            levee=ShowMesh(wall.Bake("Repaired riverbank"),stone);
            barricades=ShowMesh(stakes.Bake("Ford barricades"),wood);
            levee.SetActive(false);
            barricades.SetActive(false);
        }

        internal Vector2 LandingOffset(Rect area)
        {
            var d=landing-Datum;
            return new Vector2(d.x,-Vector3.Dot(d,lens.transform.up))*(area.width/ValeSpan);
        }

        void Riverside()
        {
            var oak=new Batch();
            var detail=new Batch();
            var up=Vector3.up;
            // The jetty projects diagonally from the wooded bank, upstream of
            // the arch. Use its seaward end as a common datum for the moorings.
            Vector3 along=new Vector3(.72f,0,.70f).normalized;
            Vector3 outwards=Vector3.Cross(up,along);
            const float z0=6.8f;
            Vector3 tip=new Vector3(Waterline(z0,-1),0,z0)+4.15f*outwards;
            Vector3 Dock(float x,float y,float z)=>tip+outwards*x+up*y+along*z;
            Color hemp=Dye(0x987045), tar=Dye(0x443228);
            void Ring(Vector3 center,float radius,float thickness)
            {
                Vector3 point(float t)=>center+radius*new Vector3(Cos(t),0,Sin(t));
                for(int i=0;i<12;i++)
                    detail.Board(point(i*PI/6),point((i+1)*PI/6),thickness,thickness,hemp);
            }

            // Uneven planks sit on two partially submerged runners. Extend the
            // shore end into the bank so the slope swallows the last boards.
            for(int s=-1;s<=1;s+=2)
                oak.Board(Dock(-6,.36f,s*.67f),Dock(.04f,.36f,s*.67f),.24f,.27f,Type*.49f);
            for(int i=0;i<22;i++){
                float d=-.105f-i*.28f, h=Pick(.54f,.574f);
                float edge=i==4 ? .73f : Pick(.99f,1.16f);
                var a=Dock(d,h,-edge);
                var b=Dock(d+Pick(-.033f,.033f),h,Pick(.98f,1.13f));
                oak.Board(a,b,Pick(.234f,.267f),.14f,Type*Pick(.64f,1.22f));
            }
            Vector3 Post(float d,float s,float h)
            {
                var p=Dock(d,0,s);
                oak.Board(p-up*.96f,p+up*h,.28f,.28f,Type*.68f);
                for(int i=0;i<3;i++) Ring(p+up*(h-.33f+.058f*i),.187f,.052f);
                return p+up*(h-.25f);
            }
            var sternTie=Post(-.16f,-1.08f,1.41f);
            var bowTie=Post(-.16f,1.08f,1.53f);
            Post(-3.48f,-1.04f,1.13f);
            for(int i=0;i<4;i++) Ring(Dock(-1.63f,.668f,.34f),.134f+i*.058f,.053f);

            // Six-metre clinker-built skiff, flared at the gunwales. Its keel
            // intersects the river but the floorboards stay above the water.
            Vector3 Boat(float x,float y,float z)=>Dock(1.72f+x,y,z+.23f);
            skiff=Boat(0,0,0);
            landing=Dock(-4.4f,.57f,0);
            if (integrated) RiverWorks();
            float Beam(float t)=>.046f+1.04f*(1-t*t)*(1-.13f*t);
            float Sheer(float t)=>.535f+.34f*t*t+.07f*t;
            Vector3 Rail(float t,float side,float level) =>
                Boat(side*Beam(t)*(.72f+.28f*level),Sheer(t)*level-.20f*(1-level),3.22f*t);
            const int spans=16;
            for(int i=0;i<spans;i++){
                float a=2f*i/spans-1, b=2f*(i+1)/spans-1, c=(a+b)*.5f;
                float w=Beam(c)*.85f;
                oak.Board(Boat(-w,.063f,3.22f*c),Boat(w,.063f,3.22f*c),.414f,.089f,tar);
                for(int side=-1;side<=1;side+=2){
                    for(int j=0;j<4;j++){
                        float l=(j+.5f)*.25f;
                        var tint=j==2 ? Dye(0xa54f31) : Type*(.44f+j*.134f);
                        oak.Board(Rail(a,side,l),Rail(b,side,l),.146f,.212f+.105f*c*c,tint);
                    }
                    oak.Board(Rail(a,side,1),Rail(b,side,1),.18f,.1f,Type);
                    // Pale worn edge on the outside of the top strake.
                    var lip=outwards*(.086f*side)-up*.085f;
                    detail.Board(Rail(a,side,1)+lip,Rail(b,side,1)+lip,.028f,.041f,Dye(0x9a6738));
                }
            }
            for(int side=-1;side<=1;side+=2){
                oak.Board(Boat(0,-.15f,side*3.1f),Rail(side,0,1)+up*.17f,.19f,.16f,Type);
                var post=side>0?bowTie:sternTie;
                var knot=Rail(.62f*side,-1,1);
                Vector3 Rope(float t)=>Vector3.Lerp(post,knot,t)-up*(.79f*t*(1-t));
                for(int i=0;i<7;i++) detail.Board(Rope(i/7f),Rope((i+1)/7f),.049f,.049f,hemp);
            }
            for(int i=-1;i<=1;i++){
                float w=Beam(.52f*i)*.96f;
                oak.Board(Boat(-w,.4f,i*1.675f),Boat(w,.4f,i*1.675f),.345f,.11f,Type);
            }
            oak.Board(Boat(-.46f,.515f,-1.84f),Boat(.24f,.53f,1.12f),.092f,.094f,Type);
            oak.Board(Boat(.23f,.53f,1.08f),Boat(.44f,.535f,1.96f),.234f,.066f,Type);

            // Blank fingerpost on the village side, clear of the travelled ruts.
            var basePoint=At(-39.6f,Ford+3.74f);
            oak.Board(basePoint-up*.22f,basePoint+up*3.06f,.228f,.225f,Type*.75f);
            for(int s=-1;s<=1;s+=2){
                var dir=new Vector3(s,s*.047f,-.105f).normalized;
                var p=basePoint+up*(s>0?2.59f:1.96f)-Vector3.forward*.168f;
                var end=p+dir*1.48f;
                oak.Board(p-dir*.41f,end,.136f,.414f,Type);
                for(int j=0;j<5;j++)
                    oak.Board(end+dir*(j*.062f),end+dir*((j+1)*.062f),.136f,.41f-.078f*j,Type);
                for(int j=-1;j<=1;j+=2){
                    var peg=p+up*(j*.117f);
                    detail.Board(peg,peg-Vector3.forward*.11f,.057f,.057f,Dye(0x261d18));
                }
            }
            GravelAndReeds(detail);
            var larch=Mat("Sun-bleached larch",new Color(1.37f,1.16f,.98f),"medieval_wood");
            larch.SetFloat("_Detail",6);
            ShowMesh(oak.Bake("Ferry steps, clinker skiff and fingerpost"),larch);
            ShowMesh(detail.Bake("Lashings and rush heads"),Mat("Cord and seed",Type));
        }

        void GravelAndReeds(Batch detail)
        {
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var colors=new List<Color32>();
            var triangles=new List<int>();
            var up=Vector3.up;
            // One shared draw for rounded cobbles and their smaller neighbours.
            void Pebble(float x,float z,float r)
            {
                var p=At(x,z,-.032f);
                float h=r*Pick(.43f,.87f);
                if(p.y+h<.02f) return;
                float d=r*Pick(.68f,1.16f);
                float phase=Pick(0,2*PI);
                var tint=Color.Lerp(Dye(0x342f25),Dye(0x96877a),Pick())*
                    Lerp(.5f,1,Ease(.03f,.88f,p.y));
                int top=vertices.Count;
                vertices.Add(p+up*h);
                normals.Add(up);
                colors.Add(tint);
                const int slices=7;
                for(int i=0;i<slices;i++){
                    float a=phase+i*2*PI/slices;
                    var dir=new Vector3(Cos(a),0,Sin(a));
                    Vector3 radius=Vector3.Scale(dir,new Vector3(r,0,d))*Pick(.86f,1.14f);
                    vertices.Add(p+.8f*radius+up*h*.72f);
                    normals.Add((dir+up*1.05f).normalized);
                    colors.Add(tint*.92f);
                    vertices.Add(p+radius-up*r*.52f);
                    normals.Add(dir);
                    colors.Add(tint*.27f);
                    int j=top+1+2*i,k=top+1+2*((i+1)%slices);
                    triangles.Add(top);triangles.Add(k);triangles.Add(j);
                    triangles.Add(j);triangles.Add(k);triangles.Add(j+1);
                    triangles.Add(j+1);triangles.Add(k);triangles.Add(k+1);
                }
            }
            for(int side=-1;side<=1;side+=2) for(int i=0;i<76;i++){
                float z=Pick(-49,48);
                if(Abs(z-Ford)<4.54f || side<0 && Abs(z-6.8f)<2.15f) continue;
                float x=Waterline(z,side)+side*Pick(.02f,1.84f);
                float scale=Pick(.48f,1);
                for(int n=0;n<9;n++)
                    Pebble(x+Pick(-.66f,.66f),z+Pick(-1,1),scale*Pick(.075f,.32f));
                if(i%3!=0) continue;
                // Roots follow the actual slope individually, including in the
                // shallows. Cluster seed heads above fans of uneven green blades.
                for(int n=0;n<16;n++){
                    float rz=z+Pick(-.87f,.87f);
                    float rx=Waterline(rz,side)+side*Pick(-.31f,.44f);
                    var foot=At(rx,rz,-.115f);
                    var stalk=new Vector3(Pick(-.24f,.21f),scale*Pick(1.17f,1.94f),Pick(-.19f,.19f));
                    var color=Color.Lerp(Dye(0x3d5715),Dye(0xb9a239),Pick());
                    for(int j=0;j<6;j++){
                        var leaf=stalk*Pick(.58f,.89f)+new Vector3(Pick(-.47f,.47f),0,Pick(-.37f,.37f));
                        herbs.Blade(foot,Vector3.right*.054f,foot+leaf,color);
                    }
                    if(n%3!=0) continue;
                    detail.Board(foot,foot+stalk,.028f,.028f,Dye(0x594719));
                    detail.Board(foot+.88f*stalk,foot+1.07f*stalk,.072f,.077f,Dye(0x422312));
                }
            }
            var gravel=new Mesh { name="Shingle at the waterline", vertices=vertices.ToArray(),
                normals=normals.ToArray(),colors32=colors.ToArray(),triangles=triangles.ToArray() };
            ShowMesh(gravel,Mat("River pebbles",Type),false);
        }
    }
}

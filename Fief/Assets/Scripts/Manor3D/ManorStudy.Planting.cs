using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Static batches for fence rails, grass tufts, wheat and flowers.
        sealed class Batch
        {
            public readonly List<Vector3> v=new(), normals=new();
            readonly List<Vector2> tex=new();
            readonly List<Color32> c=new();
            readonly List<int> t=new();
            void Add(Vector3 p,Vector3 n,Vector2 uv,Color color)
            {v.Add(p);normals.Add(n);tex.Add(uv);c.Add(color);}
            public void Blade(Vector3 foot,Vector3 edge,Vector3 tip,Color color)
            {
                int i=v.Count;
                var n=Vector3.up;
                Add(foot-edge,n,Vector2.zero,color*.53f);Add(tip,n,Vector2.one,color);
                Add(foot+edge,n,Vector2.zero,color*.6f);
                t.Add(i);t.Add(i+1);t.Add(i+2);
            }
            public void Board(Vector3 a,Vector3 b,float wide,float tall,Color tint)
            {
                Vector3 dir=b-a, u=dir.normalized;
                Vector3 side=Vector3.Cross(u,Abs(u.y)>.96f?Vector3.right:Vector3.up).normalized;
                Vector3 up=Vector3.Cross(side,u);
                var w=side*(.5f*wide);var h=up*(.5f*tall);
                void Face(Vector3 p,Vector3 right,Vector3 top)
                {
                    int i=v.Count;
                    Vector3 n=Vector3.Cross(right,top).normalized;
                    float x=right.magnitude/1.7f,y=top.magnitude/1.7f;
                    Add(p,n,Vector2.zero,tint);Add(p+top,n,new Vector2(0,y),tint);
                    Add(p+right,n,new Vector2(x,0),tint);Add(p+top+right,n,new Vector2(x,y),tint);
                    t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i+2);t.Add(i+1);t.Add(i+3);
                }
                Face(a-w-h,dir,w*2);Face(b-w+h,-dir,w*2);
                Face(b-w-h,-dir,h*2);Face(a+w-h,dir,h*2);
                Face(a-w-h,2*w,2*h);Face(b+w-h,-2*w,2*h);
            }
            public Mesh Bake(string name) => new Mesh {name=name,indexFormat=IndexFormat.UInt32,
                vertices=v.ToArray(),normals=normals.ToArray(),uv=tex.ToArray(),colors32=c.ToArray(),triangles=t.ToArray()};
        }
        readonly Batch rails=new(), herbs=new(), ears=new();
        void Fence(Vector2 a, Vector2 b)
        {
            int n=CeilToInt(Vector2.Distance(a,b)/2.45f);
            Vector3 prev=default;
            var up=Vector3.up;
            for(int i=0;i<=n;i++) {
                var p=Vector2.Lerp(a,b,i/(float)n);
                var f=At(p.x,p.y);
                rails.Board(f-up*.20f,f+up*Pick(1.04f,1.31f),.17f,.165f,Type*Pick(.77f,1.15f));
                if(i>0) {
                    rails.Board(prev+up*.4f,f+up*.4f,.10f,.12f,Type);
                    rails.Board(prev+up*.91f,f+up*.91f,.13f,.15f,Type);
                }
                prev=f;
            }
        }
        static Vector2 Plot(float u,float v)=>new(35+u*.970f-v*.243f,-24+u*.243f+v*.970f);
        void Wheat()
        {
            Fence(Plot(-14,-11.35f),Plot(14,-11.35f));
            if(integrated){
                // Leave separate approaches to the grain store and the mill.
                // Seven posts instead of eleven: preserve the tree placement stream.
                Fence(Plot(14,-4.35f),Plot(14,1.85f));
                Fence(Plot(14,8.55f),Plot(14,11.35f));
                for(int k=0;k<8;k++) Pick();
            }else Fence(Plot(14,-11.35f),Plot(14,11.35f));
            Fence(Plot(14,11.35f),Plot(-14,11.35f));
            Fence(Plot(-14,11.35f),Plot(-14,6.5f));
            Fence(Plot(-14,2.5f),Plot(-14,-11.35f));
            if(integrated){
                // Keep the study's deterministic forest sequence, not its permanent crop.
                for(int i=0;i<50*169*12;i++) Pick();
                return;
            }
            for(int i=0;i<50;i++) for(int j=0;j<169;j++){
                var p=Plot(-13.1f+i*.408f+Pick(-.05f,.05f),-10.25f+j*.122f+Pick(-.06f,.06f));
                float f=N(p.x,p.y,.74f);
                var root=At(p.x,p.y,-.057f);
                Color kernel=Color.Lerp(Dye(0xd39b3b),Dye(0xffdf87),f)*Pick(.77f,1.17f);
                for(int k=0;k<3;k++){
                    var tip=root+new Vector3(Pick(-.16f,.14f),Pick(.6f,.91f)+f*.24f,Pick(-.18f,.18f));
                    if(detailed){
                        // Both sides of the grain head and the stalk share a wind weight.
                        var joint=tip-Vector3.up*.18f;
                        var offset=(tip-root)*.08f;
                        var edge=Vector3.right*.046f;
                        var gold=kernel*1.11f;
                        // Two harvest alleys, with abbreviated stubble at the feet.
                        if((i==18 || i==35) && j%7!=0){
                            ears.Blade(root,Vector3.right*.046f,Vector3.Lerp(root,tip,.25f),kernel*.7f);
                            continue;
                        }
                        ears.Blade(root,Vector3.right*.052f,tip,kernel*.84f);
                        ears.Blade(root,edge,joint+new Vector3(.18f,-.11f,.03f),kernel*.73f);
                        ears.Blade(tip,edge,joint,kernel);
                        ears.Blade(tip,edge,tip+offset*1.8f,gold);
                        continue;
                    }
                    ears.Blade(root,Vector3.right*.085f,tip,kernel);
                    ears.Blade(tip-Vector3.up*.22f,Vector3.right*.045f,tip+new Vector3(.046f,.088f,0),kernel*1.19f);
                }
            }
        }
        GameObject Place(string id,float x,float z,float width,float angle=0,float lift=-.13f) =>
            kit.Place(transform,id,At(x,z,lift),width,angle);
        GameObject Chimney(Transform model,Vector3 local,float scale)
        {
            // Two small translucent wisps, facing our fixed south-facing observer.
            Vector3 p=model.TransformPoint(local);
            var east=Vector3.right*scale;
            var up=Vector3.up*scale*4.87f;
            var mesh=new Mesh{name="Hearth smoke",
                vertices=new[]{p-east,p-east+up,p+east*6,p+east*6+up},
                uv=new[]{new Vector2(-1,0),new Vector2(-1,1),new Vector2(6,0),new Vector2(6,1)},
                triangles=new[]{0,1,2,2,1,3}};
            var wisp=new Material(hearth);
            made.Add(wisp);
            return ShowMesh(mesh,wisp,false);
        }
        void Village()
        {
            if(detailed){
                BuildKeep(1);
                if(!integrated){
                    var home=Place("D04",-4.2f,1.45f,7.4f,102);
                    Chimney(home.transform,new(-.0745f,1.173f,-.485f),.875f);
                    home.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(.93f,.884f,.827f);
                    Place("D04",-4,-15.5f,7.9f,70);
                    Place("D03",20,-9,9.75f,18);
                }
                Place("D02",-20.6f,4.9f,11.65f,90,-.34f);
                Place("D02",29.2f,6.4f,7.45f,70,-.31f);
            }else{
                Bailey.Build(transform,new Vector3(SeatX,SeatH,SeatZ),stone,wood,red);
                var tower=Place("B01",-24.1f,28.9f,10.3f,0,-.25f);
                tower.transform.localScale=Vector3.Scale(tower.transform.localScale,new(1,1.35f,1));
                Bailey.Roof(transform,tower.transform.position,Mat("Slate",Dye(0x878a93),"roof_slates_02"),wood,red);
                var blocks=tower.GetComponent<MeshRenderer>().sharedMaterial;
                blocks.color=new Color(1.30f,1.30f,1.37f);
                blocks.SetFloat("_Style",4);
                blocks.SetTexture("_Court",Tile("stone_brick_wall_001"));
                var hall=Place("B05",-14.6f,28.6f,12.0f,-14);
                hall.transform.localScale=Vector3.Scale(hall.transform.localScale,new(1,1.32f,1));
                Place("B02",-4.2f,1.45f,7.4f);
                Place("B02",-4,-15.5f,7.9f,-11);
                Place("B03",20,-9f,8.9f,8);
                Place("L03",-20.6f,4.9f,11.8f,0,-.52f);
                Place("L03",29.2f,6.4f,7.75f,51,-.31f);
            }
            if(!integrated){
            Place("B04",12,25,6.6f);
            var barracks=Place("B05",19.8f,5,12.3f,7);
            if(detailed) barracks.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(1.29f,1.24f,1.21f);
            Place("B06",28.4f,detailed?-6.8f:-8.5f,3.8f,5);
            }
            Place("L02",6,-5,2.26f,0,-.05f);
            var bridge=kit.Place(transform,"L01",new Vector3(-54.75f,-2.96f,Ford-.66f),26.6f);
            if(detailed) {
                crossing=bridge.GetComponent<MeshRenderer>().sharedMaterial;
                crossing.color=new Color(.84f,.855f,.864f);
            }
            if(!integrated){
            Place("O02",64,50,5.45f,-25,-.6f);
            Place("O01",-86,20,7.8f,23,-.33f);
            Place("O01",-94,15,6.42f,-33,-.4f);
            }
            Fence(new(-15,-15),new(-12,-27));Fence(new(-12,-27),new(-1,-26));
            Fence(new(-1,-26),new(0,-21));Fence(new(-14,-14),new(-10,-13));
            Fence(new(-12,1.8f),new(-9.7f,8));Fence(new(-9.7f,8),new(7.4f,10));
            Fence(new(7,10),new(8,5));
            Fence(new(15,13),new(28,13));Fence(new(28,13),new(30,9));
            Fence(new(-35,-13.8f),new(-24,-15.5f));Fence(new(-24,-15.5f),new(-17,-14.8f));
            Fence(new(38,-6),new(45,-5.1f));Fence(new(45,-5.1f),new(49,-3));
            Wheat();
            CottageGarden();
        }
        void CottageGarden()
        {
            // Separate spinach beds beside a cottage, not a new gameplay plot.
            if(detailed){
                KitchenGarden();
                // Preserve the original deterministic stream for forest and river placement.
                for(int i=0;i<5*9*2*28;i++) Pick();
            }else for(int i=0;i<5;i++){
                Vector3 a=At(-10.6f+i*1.65f,-24.8f),b=At(a.x,-20);
                rails.Board(a,b,1.18f,.14f,Dye(0x957656));
                for(int j=0;j<9;j++)for(int k=0;k<2;k++){
                    var p=Vector3.Lerp(a,b,(j+.5f)/9)+Vector3.right*(k-.5f)*.53f;
                    Color leaf=Color.Lerp(Dye(0x829840),Dye(0x507131),Pick());
                    for(int l=0;l<9;l++)
                        herbs.Blade(p,Vector3.right*.145f,p+new Vector3(Pick(-.26f,.26f),Pick(.21f,.46f),Pick(-.25f,.25f)),leaf);
                }
            }
            for(int i=0;i<3;i++)for(int j=0;j<4-i;j++){
                Vector3 a=At(-8.1f+j*.26f+i*.13f,1.3f,.11f+i*.214f);
                rails.Board(a,a+Vector3.forward*1.48f,.25f,.23f,Dye(0xe0b878));
            }
            void Crate(float x,float z,float width){
                var p=At(x,z,.34f);
                Vector3 edge=Vector3.right*.5f*width;
                rails.Board(p-edge,p+edge,.7f,.68f,Type*.83f);
                foreach(float side in new[]{-1,1}){
                    var mid=p+Vector3.up*(side*.28f);
                    rails.Board(mid-edge,mid+edge,.78f,.1f,Type);
                    var ends=p+edge*side+Vector3.up*.35f;
                    rails.Board(ends-Vector3.forward*.35f,ends+Vector3.forward*.35f,.1f,.1f,Type);
                }
            }
            if(detailed){Crate(14.45f,-9,1.24f);Crate(14.7f,-10,.94f);Crate(25,-8.4f,1);}
            else {Crate(15,-9,1.24f);Crate(15.4f,-10,.94f);Crate(24.5f,-9,1);}
            if(detailed){Crate(-11.8f,24.8f,1);Crate(-10.72f,24.5f,.95f);}
            else{Crate(-16,24,1);Crate(-17.2f,24.3f,.95f);}
        }
        void Boulder(float x,float z,float size,int type=-1)
        {
            if(type<0) type=rng.Next(3);
            float heading=Pick(0,360);
            if(Reserved(x,z,size*.4f)) return;
            if(x>-14 && x<0 && z>-28 && z<-16) return;
            if(Abs(x+71)<9 && Abs(z-Ford)<5) return;
            if(Shore(x,z)<-1.35f) return;
            Place("Rock"+type,x,z,size,heading,-.19f*size);
        }
        void Thicket(float x,float z,float size)
        {
            if(Reserved(x,z,size*.45f)||Shore(x,z)<.75f){Pick();return;}
            var bush=Place("L03",x,z,size,Pick(0,360),-.39f*size);
            bush.transform.localScale=Vector3.Scale(bush.transform.localScale,new(1,.85f,1));
        }
        void Wilderness()
        {
            // Exclude the bridge mouth, field, castle, yards, tracks and clearings.
            var planted=new HashSet<Vector2Int>();
            for(int i=0;i<3100;i++){
                float x=Pick(-123,123),z=Pick(-110,112);
                if(Trees(x,z)<Pick(.04f,.99f) || Shore(x,z)<3 || Access(x,z)<3 ||
                   Crop(x,z)<5 || Seat(x,z)<1.45f || Abs(z-18)<10 && Abs(x+90)<11 ||
                   Abs(z-50)<6 && Abs(x-64)<7) continue;
                if(!planted.Add(new Vector2Int(RoundToInt(x/5),RoundToInt(z/5)))) continue;
                bool fir=Pick()<.39f;
                float w=fir?Pick(3,7.4f):Pick(4.3f,10.7f);
                float heading=Pick(-180,180);
                if(Reserved(x,z,w*.57f)) continue;
                if(Abs(x+71)<12 && Abs(z-Ford+3)<11) continue;
                if(Abs(x+23)<6 && z>41 && z<58) continue;
                // Keep broad valleys inexpensive; model the front rank of the woods.
                bool front=detailed && (Meadow(x,z)<1.34f || (x>-76 && x<-46 && Abs(z+5)<31) ||
                    (x>35 && x<69 && z>-47 && z<-16) || (fir && i%9==1));
                if(front && fir) Place("D06",x,z,w*.86f,heading,-.074f*w);
                else if(front && (w>6 || i%2==1)) Place("D02",x,z,w,heading,-.065f*w);
                else Place(fir?"L04":"L03",x,z,w,heading,-.11f*w);
            }
            for(int j=0;j<92;j++) {
                float x=Pick(-100,100),z=Pick(-85,103);
                if(Meadow(x,z)<1.03f||Access(x,z)<4||Shore(x,z)<5||Seat(x,z)<1.5f||Crop(x,z)<5) continue;
                for(int i=0;i<4;i++) Boulder(x+Pick(-3,3),z+Pick(-2,2),Pick(.96f,5.84f));
            }
            for(int i=0;i<470;i++) {
                float z=Pick(-110,110),side=Pick()<.5f?-1:1;
                float x=Middle(z)+side*(Breadth(z)+Pick(-1.2f,5.5f));
                if(Abs(z-Ford)<4.5f) continue;
                if(i%7==0) Thicket(x,z,Pick(1.8f,4.5f));
                else Boulder(x,z,Pick(.4f,2.7f),0);
            }
            for(int i=0;i<210;i++){
                float z=Pick(-80,90);
                if(Abs(z-Ford)<4.4f) continue;
                float x=Middle(z)+(Pick()<.5f?1:-1)*(Breadth(z)+Pick(-.45f,1.88f));
                if(i%6==0) Boulder(x,z,Pick(.47f,1.58f),0);
                Vector3 tuft=At(x,z,-.22f);
                for(int j=0;j<24;j++){
                    Vector3 foot=tuft+new Vector3(Pick(-.37f,.37f),0,Pick(-.5f,.5f));
                    herbs.Blade(foot,Vector3.right*.066f,foot+new Vector3(Pick(-.52f,.52f),Pick(.64f,1.51f),0),Moss*Pick(.8f,1.5f));
                }
            }
            for(int i=0;i<130;i++){
                float x=Pick(-48,55),z=Pick(-45,44);
                if(Foot(x,z)<1.4f||Access(x,z)<1.6f||Well(x,z)<1.12f||Crop(x,z)<1.45f||Seat(x,z)<1.11f ||
                   Oval(x,z,12,25,7,8)<1 || Oval(x,z,18,1,14,18)<1) continue;
                float a=Pick(.9f,2.85f);
                if(i%4==1) Boulder(x,z,a,0);
                else Thicket(x,z,a);
            }
            for(int i=0;i<42000;i++){
                float x=Pick(-97,95),z=Pick(-80,80);
                if(Foot(x,z)<1.18f||Shore(x,z)<1.3f||Access(x,z)<.2f||Crop(x,z)<.6f||Court(x,z)>.23f||Seat(x,z)<1.06f||
                   N(x,z,.26f)<.28f) continue;
                var p=At(x,z,-.082f);
                Color grass=detailed?Color.Lerp(Dye(0x587033),Dye(0xd1c368),Pick(0,.88f)):Color.Lerp(Moss,Dye(0xe4c977),Pick(0,.75f));
                float h=Pick(.17f,.56f);
                for(int j=0;j<5;j++){
                    var foot=p+new Vector3(Pick(-.18f,.18f),0,Pick(-.16f,.16f));
                    var tip=foot+new Vector3(Pick(-h,h)*.53f,h*Pick(.56f,1),Pick(-h,h)*.53f);
                    if(!Reserved(x,z)) herbs.Blade(foot,Vector3.right*.052f,tip,grass);
                }
                if(i%11==0 && !Reserved(x,z)) herbs.Blade(p+Vector3.up*.27f,Vector3.right*.085f,p+Vector3.up*.42f,Type);
            }
        }
        void Stitch()
        {
            ShowMesh(rails.Bake("Split rail fences"),wood);
            ShowMesh(herbs.Bake("Pasture tufts"),foliage,false);
            if(integrated) return;
            var grain=foliage;
            if(detailed){
                grain=Mat("Golden wheat",Type,null,3);
                grain.SetFloat("_Detail",1);
            }
            ShowMesh(ears.Bake("Wheat heads"),grain,false);
        }
    }
}

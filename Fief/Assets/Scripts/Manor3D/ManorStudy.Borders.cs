using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Detail pass for the close camera only in the second study.
        void Borders()
        {
            var fieldStone=new Batch();
            var blooms=new Batch();
            Vector3 up=Vector3.up;
            // The abandoned eastern perimeter is broken in three places. Set each
            // block on the terrain; the sky can be seen through the lost courses.
            void LowWall(float start,float end,int count,int courses)
            {
                Vector3 Point(float a) => At(7+Cos(a)*19,25+Sin(a)*12.8f);
                for(int j=0;j<courses;j++) for(int i=0;i<count;i++){
                    float u=i+(j%2)*.43f;
                    float gap=Min(u,count-u);
                    if(j>0 && (gap<j*.81f || Pick()<.11f*j)) continue;
                    Vector3 a=Point(Lerp(start,end,u/count)),b=Point(Lerp(start,end,(u+.97f)/count));
                    var h=up*(.02f+j*.29f);
                    fieldStone.Board(a+h,b+h,Pick(.55f,.78f),Pick(.32f,.42f),Type*Pick(.7f,1.25f));
                }
            }
            LowWall(-1.10f,-.24f,19,3);
            LowWall(-.04f,.61f,12,2);
            LowWall(.78f,1.88f,25,4);
            // The observatory threshold is raised above the pasture.
            for(int i=0;i<6;i++){
                Vector3 a=At(10.48f+i*.176f,20.09f+i*.44f,.019f+i*.017f);
                var side=new Vector3(.986f,0,-.296f);
                fieldStone.Board(a-side,a+side,.5f,.19f,Type*(.79f+.05f*(i%3)));
            }
            // Several clusters instead of a uniform flower carpet. All stems,
            // petals and hedge leaves are batched independently of the tree LOD.
            void Flowers(float x,float z,float r,Color shade,int count)
            {
                for(int k=0;k<count;k++){
                    float a=Pick(0,2*PI),radius=r*Sqrt(Pick());
                    Vector3 p=At(x+radius*Cos(a),z+radius*Sin(a),-.045f);
                    if(Reserved(p.x,p.z)||p.y<.22f || Access(p.x,p.z)<-.2f) continue;
                    Vector3 head=p+new Vector3(Pick(-.12f,.12f),Pick(.22f,.58f),Pick(-.13f,.13f));
                    herbs.Blade(p,.038f*Vector3.right,head,Moss*Pick(.62f,1.11f));
                    Color petal=shade*Pick(.82f,1.25f);
                    for(int j=0;j<4;j++) {
                        var side=new Vector3(Cos(j*PI*.5f+a),0,Sin(j*PI*.5f+a));
                        var pet=head+side*.088f;
                        blooms.Blade(pet,.046f*Vector3.Cross(side,up),head+.036f*up,petal);
                    }
                }
            }
            for(int i=0;i<158;i++){
                float x=Pick(-48,55),z=Pick(-48,44);
                if(Well(x,z)<1.32f || Seat(x,z)<1.22f || Foot(x,z)<1.42f || Crop(x,z)<1.5f ||
                   Oval(x,z,-7,-22,8,7)<1 || Shore(x,z)<3 || Access(x,z)<1) continue;
                Flowers(x,z,Pick(.65f,2.3f),i%5==1?Dye(0x9596ea):i%4==2?Dye(0xeac352):Dye(0xfff4c9),rng.Next(8,32));
            }
            for(int i=0;i<29;i++){
                float a=Pick(.31f,5.97f);
                float x=SeatX+15.3f*Sin(a),z=SeatZ-12.15f*Cos(a);
                Thicket(x,z,Pick(.68f,1.93f));
                Flowers(x,z-.54f,1.15f,i%2==0?Dye(0xc4583d):Type,17);
            }
            // A mixed orchard behind the crofts and isolated mature specimens.
            for(int j=0;j<2;j++)for(int i=0;i<3;i++)
                Place("D02",-6.3f+i*4.63f+Pick(-.52f,.52f),11.9f+j*4.42f+Pick(-.3f,.3f),Pick(3.2f,4.3f),Pick(55,112),-.24f);
            Place("D02",integrated?-39:-33,integrated?-5.4f:-4,7.3f,115,-.38f);
            Place("D02",33,22,8.7f,58,-.3f);
            Place("D02",11.55f,-29.7f,6.6f,118,-.36f);
            // Small planted accents along two edges of the field, not over it.
            for(int i=0;i<24;i++){
                Vector2 p=Plot(Pick(-12,12),-11.78f);
                Flowers(p.x,p.y,.67f,i%2==0?Type:Dye(0xc66342),11);
            }
            // A few drifts of colour around the thresholds. Intentionally
            // off-centre, so the approach to each front door stays clear.
            foreach(var p in new Vector2[]{new(-7.3f,-1.55f),new(-6.5f,-18.54f),new(-1.1f,-16.43f),
                    new(-10.6f,4.1f), new(8.5f,22.4f),new(14.5f,22.6f),new(15.2f,14.8f),
                    new(-26.97f,24.7f),new(-26.5f,23.4f),new(-16.15f,26.17f),new(-10.7f,23.7f),
                    new(26,2),new(29.7f,-4.5f),new(35.6f,-5.9f),new(-35.6f,-14.65f)}){
                Thicket(p.x,p.y,Pick(1.1f,1.89f));
                Flowers(p.x-.28f,p.y-.41f,.87f,Pick()>.5f?Dye(0xd34e32):Dye(0xfaf2cf),26);
            }
            ShowMesh(fieldStone.Bake("Old boundaries"),stone);
            ShowMesh(blooms.Bake("Field flowers"),foliage,false);
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Scenic only. No change to the player’s holdings, yields, or site IDs.
        static readonly (int model,float x,float z,float width,float rotation)[] vistas={
            (7,56,-104,15,82),
            (8,-30.65f,98,13.95f,145),
            (9,-111,49,20,-9),
            (10,57,91,16,17),
            (11,99,8,18.3f,-8),
            (11,-170,-41,16,78),
            (11,84,-116,16,-41),
            (0,134,177,9,0)
        };
        readonly Vector3[] floors=new Vector3[vistas.Length];
        void SurveyVistas(){
            for(int i=0;i<vistas.Length;i++){
                var v=vistas[i];
                floors[i]=new Vector3(v.x,Untouched(v.x,v.z),v.z);
            }
        }
        float ValeHeight(float x,float z,float h){
            for(int i=0;i<floors.Length;i++){
                Vector3 p=floors[i];
                float dx=Abs(x-p.x);
                if(dx>18) continue;
                float dz=Abs(z-p.z);
                if(dz>18) continue;
                float flat=vistas[i].width*.56f;
                float d=Max(dx,dz);
                if(i==1){ // Only level the bank at the mill. The wheel projects over water.
                    d=Max(d,flat+(p.x-2.75f-x)*2.7f);
                }
                h=Lerp(p.y,h,Ease(flat,flat+5,d));
            }
            return h;
        }
        bool ValeReserved(float x,float z,float extra=0){
            foreach(var v in vistas){
                float r=v.width*.54f+extra;
                if(Abs(x-v.x)<r && z>v.z-r-(v.model==8 ? 16 : 7) && z<v.z+r) return true;
            }
            return false;
        }
        internal Vector2 LandmarkOffset(int index,Rect area){
            var d=floors[index]+Vector3.up*3.5f-Datum;
            return new Vector2(d.x,-Vector3.Dot(d,lens.transform.up))*(area.width/ValeSpan);
        }

        // A few distinct silhouettes on the high ridges. Embed massive scree
        // well below its base and leave the exposed strata facing the valley.
        void Spur(float x,float z,float width,float yaw,float lift)
        {
            var p=At(x,z);
            if(p.y<13 || Reserved(x,z,width*.51f) || Shore(x,z)<width*.38f) return;
            var spire=kit.Place(transform,"V12",p-Vector3.up*(width*.216f),width,yaw);
            var sc=spire.transform.localScale;
            sc.y*=lift;
            spire.transform.localScale=sc;
            spire.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(.85f,.824f,.738f);
        }

        void PlaceVistas(){
            // A small sentry on the old road, distinct from the lord's citadels.
            Place("O02",134,177,6.1f,11,-.36f);
            for(int i=0;i<vistas.Length-1;i++){
                var v=vistas[i];
                float sink=v.model switch {8=>1.51f,11=>.4f,9=>.61f,_=>.48f};
                var village=Place("V"+v.model.ToString("00"),v.x,v.z,v.width,v.rotation,-sink);
                var r=village.GetComponent<MeshRenderer>();
                r.sharedMaterial.color=v.model==11?new Color(.87f,.87f,.832f):new Color(.948f,.954f,.922f);
                // Short split rails give the detached holdings a common vernacular.
                if(v.model==11){
                    Vector2 corner=new(v.x+v.width*.6f,v.z-v.width*.62f);
                    Fence(corner,corner+Vector2.left*(v.width*.57f));
                    Fence(corner,corner+Vector2.up*(v.width*.39f));
                }
            }
            Spur(-172,159,36,87,1.52f);
            Spur(-202,84,23,73,1.5f);
            Spur(-76,183,32,-97,1.63f);
            Spur(4,139,31,66,1.61f);
            Spur(42,150,41,-85,1.56f);
            Spur(80,174,35,104,1.45f);
            Spur(107,102,31,64,1.6f);
            Spur(239,70,36,-103,1.38f);
            Spur(205,-55,27,88,1.64f);
            Spur(-233,-77,37,94,1.35f);
            Spur(-171,-69,22,-112,1.31f);
            Debug.Log($"[Fief:vale] span={ValeSpan} depth={ValeSpan*821/1600f/Sine:F2} seats={towers.Length}");
        }
    }
}

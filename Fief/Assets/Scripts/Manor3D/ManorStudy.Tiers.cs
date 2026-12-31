using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // All three meshes face the same local axis. Keep the original bearing;
        // their widths are fitted in that frame to preserve the roof heights.
        const float KeepYaw = 70f;
        int keepGrade;
        readonly Transform[] keepCourts = new Transform[Manor.MaxLevel];
        static string KeepArt(int grade) => grade switch { 1 => "D01", 2 => "T01", _ => "T02" };
        static string HomeArt(int grade) => grade switch { 1 => "D04", 2 => "T11", _ => "T12" };
        static string FieldArt(int grade) => grade switch { 1 => "T13", 2 => "T14", _ => "T15" };
        static string WingArt(int grade) => grade switch { 1 => "T16", 2 => "T17", _ => "T18" };

        void BuildKeep(int level)
        {
            if (keepGrade == level) return;
            if (keepGrade > 0) keepCourts[keepGrade-1].gameObject.SetActive(false);
            keepGrade = level;
            var court = keepCourts[level-1];
            if (!court)
            {
                court = keepCourts[level-1] = JobGroup(transform,"Inner court "+level);
                string asset = KeepArt(level);
                // Parent the curtain to this grade too: upgrades, save loads and
                // restarts swap the entire court. GateDress stays on the fixed arch.
                var blocks = level switch
                {
                    1 => stone,
                    2 => Mat("Fieldstone",new Color(1.93f,2.15f,2.62f),"stone_brick_wall_001"),
                    _ => Mat("Dressed stone",new Color(2.28f,2.55f,3.03f),"stone_brick_wall_001")
                };
                var slate = level==3 ? Mat("Watchtower slate",Dye(0x6278b7),"roof_slates_02") : null;
                var brass = level==3 ? Mat("Gilt finials",Dye(0xe8be61)) : null;
                Bailey.Build(court,new Vector3(SeatX,SeatH,SeatZ),blocks,wood,red,level,slate,brass);
                var (pos,width) = level switch
                {
                    1 => (new Vector2(-24.5f,28.9f),9.9f),
                    2 => (new Vector2(-22.8f,28.5f),13.7f),
                    _ => (new Vector2(-20.1f,28.55f),21f)
                };
                var tower = JobModel(court,"Site 0 Keep",asset,pos,width,KeepYaw,level==1 ? -.15f : -.25f);
                var body = tower.transform;
                if (level == 1)
                {
                    tower.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(.94f,.945f,.965f);
                    JobModel(court,"Keep stable","D05",new(-13.8f,28.6f),11.7f,15);
                    Chimney(body,new(.104f,1.196f,.255f),1.13f).transform.SetParent(court,true);
                }
                else if (level == 2)
                    JobModel(court,"Keep stable","D05",new(-11.8f,27.9f),8.1f,15);

                Vector3? finial = level == 1 ? null : body.TransformPoint(kit.Summit(asset));
                Bailey.Roof(court,body.position,null,wood,red,true,finial);
                RememberBody(0,tower,width);
                if(integrated && detailed) DressFooting(court,level);
            }
            villageLots[0] = court;
            court.gameObject.SetActive(true);
            CastCourt(court);
            // Restoring a cached grade also restores its pick area.
            bodies[0]=keepBodies[level-1];
        }

        // Width is measured in the rotated model's frame, not its bounding
        // box. The angle of a doorway is separate from the source GLB's axes.
        static (string model,float width,float turn,float entrance,float front) Hall(int site,int level) =>
            (site,level) switch
            {
                (1,1) => ("T03", 5.65f,106, 16,3.1f),
                (1,2) => ("T04", 8.5f,112,22,4.1f),
                (1,3) => ("T05", 9.8f, 76,-14,5.1f),
                (2,1) => ("T06",11.8f,103,13,3.2f),
                (2,2) => ("T07",12.6f,102,12,3.5f),
                (2,3) => ("T08",13.2f,100,10,3.3f),
                (3,1) => ("D03",9.75f,18,18,2.25f),
                (3,2) => ("T09",11.2f,105,15,3.45f),
                _     => ("T10",11.65f,129,4,5.35f)
            };

        void PlaceWing(Transform group,int site,int level)
        {
            var offset=site switch
            {
                1 => new Vector2(7.35f,-1.7f),
                2 => new Vector2(9.2f,-2.75f),
                _ => new Vector2(8.95f,1.5f)
            };
            float width=level switch { 1=>3.45f, 2=>4.05f, _=>4.65f };
            float angle=level switch { 1=>26, 2=>104, _=>74 };
            var wing=JobModel(group,$"Site {site} Aide",WingArt(level),Parcel(site)+offset,width,angle);
            accessories[site]=Footprint(site,wing,width);
        }

        void FieldHouse(Transform parent,int site,int level)
        {
            bool large=site==4;
            float w=level switch { 1=>3.85f, 2=>5.15f, _=>6.3f };
            if (!large) w*=.65f;
            // Place the mill next to the head of the irrigation channel.
            float u=large ? 16.23f : 4.22f;
            float v=level==3 ? (large ? -7.5f : -1.64f) : (large ? 5.1f : 3.14f);
            float angle=level switch { 1=>62, 2=>43, _=>111 };
            var shed=JobModel(parent,$"Site {site} Shed",FieldArt(level),FieldPoint(Parcel(site),site,u,v),w,angle,-.095f);
            accessories[site]=Footprint(site,shed,w);
        }

        // Cache projected dimensions in metres. Zoom changes the mouse offset,
        // not these silhouettes. Keep the original ground targets too.
        readonly Rect[] bodies=new Rect[lots.Length], accessories=new Rect[lots.Length];
        readonly Rect[] keepBodies=new Rect[Manor.MaxLevel];
        Rect Footprint(int site,GameObject building,float width)
        {
            var bounds=building.GetComponent<MeshRenderer>().bounds;
            var delta=bounds.center-sites[site];
            var centre=new Vector2(delta.x,-Vector3.Dot(delta,lens.transform.up));
            float height=bounds.size.y*lens.transform.up.y+Min(width,bounds.size.z)*Sine*.52f;
            return new Rect(centre.x-width*.5f,centre.y-height*.5f,width,height);
        }

        void RememberBody(int site,GameObject building,float width)
        {
            bodies[site]=Footprint(site,building,width);
            if(site==0) keepBodies[keepGrade-1]=bodies[site];
        }

        internal Rect ModelRect(int site,bool accessory) => accessory ? accessories[site] : bodies[site];
        internal bool ModelHit(int site,Vector2 offset) =>
            bodies[site].Contains(offset) || accessories[site].Contains(offset);
    }
}

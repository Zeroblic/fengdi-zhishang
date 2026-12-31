using UnityEngine;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Outposts survive conquest and are separate from the buildable land.
        // Camps, on the other hand, vacate the actual lot when it is reclaimed.
        readonly Transform[] frontierMarks=new Transform[District.Count+1];
        readonly MeshRenderer[] frontierFlags=new MeshRenderer[District.Count+1];
        readonly Transform[] frontierLots=new Transform[District.LastSite+1];
        readonly (int level,int job,int workers,int capacity,bool winter)[] frontierState=
            new (int,int,int,int,bool)[District.LastSite+1];
        Material campSmoke;

        // Same tinctures as Riverbend.Frontier.cs. Do not recolour the common
        // Tripo material: two neighbouring lords can have different owners.
        static Color Livery(int id, bool held) => Dye(held ? 0x235746 : id switch {
            4=>0x385766, 5=>0x75333b, 6=>0x876421, 7=>0x304b77, 8=>0x3d6968, _=>0x683e6f
        });

        static void Retire(ref Transform group)
        {
            if(!group) return;
            // Destroy is deferred. Stop rendering immediately, even on a load
            // and subsequent rebuild in one frame. TripoKit owns shared meshes.
            group.gameObject.SetActive(false);
            group.SetParent(null,false);
            foreach(var filter in group.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=filter.sharedMesh;
                if(mesh && (mesh.hideFlags & HideFlags.DontSave)==0) Destroy(mesh);
            }
            Destroy(group.gameObject);
            group=null;
        }

        void SyncFrontier(Manor manor)
        {
            for(int id=1;id<=District.Count;id++)
            {
                var region=District.At(id);
                bool held=manor.Owns(id);
                if(region.Lord)
                {
                    if(!frontierMarks[id])
                    {
                        var root=JobGroup(transform,"Watch • "+region.ShortName);
                        frontierFlags[id]=RaiseOutpost(root,id);
                        frontierMarks[id]=root;
                    }
                    frontierFlags[id].sharedMaterial.color=Livery(id,held);
                }
                else if(held)
                {
                    if(frontierMarks[id]) lightDirty=true;
                    Retire(ref frontierMarks[id]);
                }
                else if(!frontierMarks[id])
                {
                    var root=JobGroup(transform,"Encampment • "+region.ShortName);
                    MakeCamp(root,region);
                    lightDirty=true;
                    frontierMarks[id]=root;
                }
            }
            for(int site=Manor.EastBank;site<=District.LastSite;site++)
            {
                if(!manor.OpenLand(site))
                {
                    if(frontierLots[site]) lightDirty=true;
                    Retire(ref frontierLots[site]);
                    continue;
                }
                int level=manor.Level(site);
                bool farm=level>0 && manor.JobOf(site)==0;
                var state=(level,manor.JobOf(site),farm?manor.MainWorkers(site):0,
                    manor.Capacity(site),farm && (manor.Month is 12 or 1 or 2));
                if(frontierLots[site] && state==frontierState[site]) continue;
                Retire(ref frontierLots[site]);
                var root=JobGroup(transform,"Holding • "+site);
                PopulateParcel(root,manor,site);
                frontierState[site]=state;
                frontierLots[site]=root;
                lightDirty=true;
            }
        }

        static string HoldModel(int id) => "V0"+(id-3);
        MeshRenderer RaiseOutpost(Transform root,int id)
        {
            var p=Outpost(id);
            var foot=At(p.x,p.y,-.19f);
            // Six different families. Fasten the colour to the actual high
            // point of this particular keep, not to the middle of its bounds.
            float yaw=id switch {4=>163,5=>165,6=>13,7=>-11,8=>194,_=>164};
            float width=id switch {4=>18.4f,5=>21,6=>20.8f,7=>24,8=>20.7f,_=>21};
            string model=HoldModel(id);
            var body=kit.Place(root,model,foot-Vector3.up*.41f,width,yaw).transform;
            body.GetComponent<MeshRenderer>().sharedMaterial.color=new Color(1.055f,1.046f,1.016f);
            Vector3 peak=body.TransformPoint(kit.Summit(model));
            var pole=new Batch();
            pole.Board(peak-Vector3.up*1.36f,peak+Vector3.up*3.7f,.165f,.165f,Type);
            pole.Board(peak+Vector3.up*3.66f,peak+Vector3.up*3.98f,.29f,.29f,Gold);
            JobMesh(root,pole.Bake("Finial and staff"),wood);

            const int strips=16;
            var points=new Vector3[2*(strips+1)];
            var dye=new Color32[points.Length];
            var faces=new int[6*strips];
            for(int i=0;i<=strips;i++)
            {
                int j=2*i;
                float u=i/(float)strips;
                var lower=peak+new Vector3(4.96f*u,1.02f+.17f*Sin(u*7.7f)-.38f*u,
                    .28f*Sin(8.8f*u));
                points[j]=lower;
                points[j+1]=lower+new Vector3(.12f*u,2.5f-.12f*u,.12f*u);
                // Alpha is the wind weight in Dale, not a transparency value.
                dye[j]=dye[j+1]=new Color(1,1,1,u);
                if(i==strips) break;
                int t=6*i;
                faces[t]=j; faces[t+1]=j+1; faces[t+2]=j+2;
                faces[t+3]=j+2; faces[t+4]=j+1; faces[t+5]=j+3;
            }
            var mesh=new Mesh{name="District colours "+id,vertices=points,colors32=dye,triangles=faces};
            mesh.RecalculateNormals();
            var cloth=Mat("Watch livery "+id,Livery(id,false));
            if(detailed) cloth.SetFloat("_Detail",2);
            return JobMesh(root,mesh,cloth);
        }

        void MakeCamp(Transform root,District district)
        {
            Vector2 p=Parcel(district.Site);
            Vector3 Point(float x,float z,float height=0) => At(p.x+x,p.y+z,height);
            kit.Place(root,"O01",Point(-3.35f,.55f,-.13f),5.13f,-24);
            kit.Place(root,"O01",Point(3.31f,-.48f,-.11f),4.57f,29);
            if(district.Id==2) kit.Place(root,"O01",Point(.42f,3.45f,-.12f),3.98f,7);

            var stakes=new Batch(); var embers=new Batch();
            var up=Vector3.up;
            var hearthPoint=Point(0,-2.37f,.035f);
            Vector3 Radial(float angle)=>new(Cos(angle),0,Sin(angle));
            for(int i=0;i<10;i++)
            {
                var r=Radial(i*.2f*PI);
                var a=hearthPoint+r*.79f;
                var b=hearthPoint+Radial((i+1)*.2f*PI)*.79f;
                embers.Board(a,b,.28f,.23f+.047f*Sin(i),Dye(0x806d55)*(.82f+.18f*Cos(i)));
                var basePoint=hearthPoint+r*.24f;
                var tip=hearthPoint+up*(.78f+.33f*Sin(5*i))+r*.16f;
                embers.Blade(basePoint,Vector3.right*.19f,tip,Dye(0xff8627));
                embers.Blade(basePoint,Vector3.forward*.18f,tip*.72f+basePoint*.28f,Dye(0xffd467));
                if(i%2==0) stakes.Board(hearthPoint+r*.63f,hearthPoint+up*.38f-r*.19f,
                    .135f,.152f,Type*.58f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var centre=Point(side*3.51f,-3.52f,.43f);
                var axis=new Vector3(.91f,0,-side*.24f);
                stakes.Board(centre-axis,centre+axis,.46f,.18f,Type);
                foreach(int end in new[]{-1,1})
                {
                    var f=centre+axis*(end*.72f);
                    stakes.Board(f-up*.55f,f,.22f,.19f,Type*.88f);
                }
            }
            JobMesh(root,stakes.Bake("Camp benches and logs"),wood);
            JobMesh(root,embers.Bake("Hearth stones and embers"),foliage);
            if(!hearth) return;
            if(!campSmoke) {campSmoke=new Material(hearth);made.Add(campSmoke);}
            var east=Vector3.right*.97f;
            var bottom=hearthPoint+up*.49f;
            var smoke=new Mesh {name="Campfire smoke",
                vertices=new[]{bottom-east,bottom-east+up*4.36f,bottom+east*6,bottom+east*6+up*4.36f},
                uv=new[]{new Vector2(-1,0),new Vector2(-1,1),new Vector2(6,0),new Vector2(6,1)},
                triangles=new[]{0,1,2,2,1,3}};
            JobMesh(root,smoke,campSmoke,false);
        }

        // Read the actual renderer instances, not just the input snapshot.
        // Off-screen objects are expected; Renderer.isVisible is not a test of
        // whether a district has the correct assets at its world coordinates.
        internal bool CheckFrontier(Manor manor,out string summary)
        {
            int tents=0, towers=0, green=0, open=0, houses=0, farms=0, workers=0;
            string errors="";
            for(int id=1;id<=District.Count;id++)
            {
                var district=District.At(id);
                bool ours=manor.Owns(id);
                var root=frontierMarks[id];
                var here=district.Lord ? Outpost(id) : Parcel(district.Site);
                int models=0;
                if(root) foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!r.enabled || r.name!=(district.Lord?"Tripo "+HoldModel(id):"Tripo O01")) continue;
                    var c=r.bounds.center;
                    if(Vector2.Distance(new Vector2(c.x,c.z),here)>(district.Lord?2.75f:4.5f)) continue;
                    if(r.GetComponent<MeshFilter>().sharedMesh.vertexCount>0) models++;
                }
                if(!district.Lord)
                {
                    if(models!=(ours?0:id==2?3:2) || (ours && root)) errors+=" camp"+id;
                    tents+=models;
                    continue;
                }
                var flag=frontierFlags[id];
                towers+=models;
                if(models!=1 || !flag || !flag.enabled || !flag.transform.IsChildOf(root)
                    || flag.GetComponent<MeshFilter>().sharedMesh.vertexCount==0
                    || flag.sharedMaterial.color!=Livery(id,ours)) errors+=" tower"+id;
                else if(flag.sharedMaterial.color==Livery(id,true)) green++;
            }
            for(int site=Manor.EastBank;site<=District.LastSite;site++)
            {
                var lot=frontierLots[site];
                if(!manor.OpenLand(site))
                {
                    if(lot) errors+=" hidden"+site;
                    continue;
                }
                if(!lot || !CheckParcel(lot,manor,site)) {errors+=" lot"+site;continue;}
                var p=Parcel(site);
                bool centered=false;
                foreach(var renderer in lot.GetComponentsInChildren<MeshRenderer>())
                {
                    var c=manor.Level(site)>0 && manor.JobOf(site)<0
                        ? kit.WorldCentre(HomeArt(manor.Level(site)),renderer.transform)
                        : renderer.bounds.center;
                    if(renderer.enabled && Vector2.Distance(new Vector2(c.x,c.z),p)<.2f)
                    {
                        centered=true;
                        break;
                    }
                }
                if(!centered) errors+=" offset"+site;
                open++;
                if(manor.Level(site)==0) continue;
                if(manor.JobOf(site)==0) {farms++;workers+=manor.MainWorkers(site);}
                else houses++;
            }
            summary=$"tents={tents} towers={towers} green={green} open={open} houses={houses} farms={farms} workers={workers}"+errors;
            return errors.Length==0;
        }
    }
}

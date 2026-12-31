using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // The keep (0) belongs to the permanent scenery. Never infer occupants
        // from the housing model: the manor pools beds, but assigns jobs by site.
        readonly Transform[] villageLots = new Transform[Manor.EastBank];
        readonly (int level, int use, int workers, int capacity, int wing, bool winter)[] villageState =
            new (int, int, int, int, int, bool)[Manor.EastBank];
        Material barley, lush, straw, soil, richSoil, lantern, channel;
        GameObject familyTent, homeSmoke;
        Vector3 smokeAnchor;

        void JobMaterials()
        {
            if (barley) return;
            Material CropTint(string name, Color tint)
            {
                var material = Mat(name, tint, null, 3);
                material.SetFloat("_Detail", 1);
                return material;
            }
            barley = CropTint("Golden wheat", Type);
            lush = CropTint("Fertile wheat", new Color(.67f,1.04f,.69f));
            straw = CropTint("Winter straw", new Color(.84f,.81f,1.08f));
            soil = Mat("Tilled rows", new Color(1.17f,1.07f,.91f), "farm_furrows");
            richSoil = Mat("Alluvial rows", new Color(.81f,.88f,.68f), "farm_furrows");
            lantern = Mat("Warm lantern glass", new Color(6.4f,2.75f,.52f));
            channel = Mat("Irrigation water", Dye(0x78acaf));
        }

        static Transform JobGroup(Transform parent, string name)
        {
            var group = new GameObject(name) { layer = parent.gameObject.layer };
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        static MeshRenderer JobMesh(Transform parent, Mesh mesh, Material material, bool shadow = true)
        {
            var group = JobGroup(parent, mesh.name);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = group.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!shadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
            mesh.UploadMeshData(true);
            return renderer;
        }

        GameObject JobModel(Transform parent, string name, string asset, Vector2 p, float width,
                            float angle, float lift = -.13f)
        {
            var part = kit.Place(parent, asset, At(p.x,p.y,lift), width, angle);
            part.name = name;
            return part;
        }

        void SyncJobs(Manor manor)
        {
            JobMaterials();
            if (!familyTent)
                familyTent = JobModel(transform, "Settler tent", "O01", new(-14.7f,-3.7f), 4.7f, 18);
            familyTent.SetActive(manor.Tents > 0);
            for (int id = 1; id < Manor.EastBank; id++)
            {
                int level = manor.Level(id), use = level == 0 ? -1 : manor.JobOf(id);
                var state = (level, use, use >= 0 ? manor.MainWorkers(id) : 0, manor.Capacity(id),
                             manor.AideLevel(id), use == 0 && (manor.Month is 12 or 1 or 2));
                if (villageLots[id] && villageState[id] == state) continue;
                if (id == 4)
                {
                    SyncHomeField(manor);
                }
                else
                {
                    // Only discard the changed parcel's generated geometry. The kit
                    // owns all shared Tripo meshes; the study owns shared materials.
                    Retire(ref villageLots[id]);
                    var group = villageLots[id] = JobGroup(transform, $"Village lot {id}");
                    if (Manor.HasAideWing(id)) Facility(group, manor, id);
                    else PopulateParcel(group, manor, id);
                }
                villageState[id] = state;
            }
        }

        void Facility(Transform parent, Manor manor, int id)
        {
            var p = Parcel(id);
            string tag = $"Site {id} ";
            int level = manor.Level(id), wing = manor.AideLevel(id);
            (string asset, float span, float yaw, Vector2 annex, Vector2 helper, float front) = id switch
            {
                1 => ("B04", 6.6f, 0f, new Vector2(-4.3f,2.5f), new Vector2(5.6f,-.6f), 3.8f),
                2 => ("B05",12.3f, 7f, new Vector2(1.6f,4.4f), new Vector2(8.7f,.45f), 3.45f),
                _ => ("D03",9.75f,18f, new Vector2(2.8f,3.7f), new Vector2(8.4f,2.2f), 2.25f)
            };
            float gain = 1 + .064f*(level-1);
            var main = JobModel(parent, tag+"Facility", asset, p, span*gain, yaw);
            if (id == 2) main.GetComponent<MeshRenderer>().sharedMaterial.color = new Color(1.29f,1.24f,1.21f);
            if (level >= 3) JobModel(parent, tag+"Annex", asset, p+annex, span*.61f, yaw);
            if (wing > 0) JobModel(parent, tag+"Aide", "B06", p+helper, 3.18f+wing*.43f, 5);
            // A staffed assistant wing without a main worker never lights a lantern.
            for (int i = 0; i < manor.MainWorkers(id); i++)
            {
                float dx = (i-(manor.Capacity(id)-1)*.5f)*1.06f;
                var q = Quaternion.Euler(0,yaw,0)*new Vector3(dx,0,-front*gain);
                var foot = At(p.x+q.x, p.y+q.z);
                var top = foot + Vector3.up*1.97f;
                var post = new Batch();
                post.Board(foot-Vector3.up*.1f, top, .135f, .135f, Type);
                post.Board(top,top+Vector3.up*.10f,.62f,.62f,Type);
                post.Board(top+Vector3.up*.65f,top+Vector3.up*.78f,.66f,.66f,Type);
                JobMesh(parent, post.Bake("Lantern stand"), wood);
                var flame = new Batch();
                flame.Board(top+Vector3.up*.10f, top+Vector3.up*.65f,.46f,.46f, Type);
                JobMesh(parent, flame.Bake(tag+"Lamp "+(i+1)), lantern, false);
            }
        }

        // Called for both the village and the reclaimed frontier. Always create
        // transient objects under parent so demolition also clears their meshes.
        void PopulateParcel(Transform parent, Manor manor, int id)
        {
            if (!manor.OpenLand(id)) return;
            JobMaterials();
            int level = manor.Level(id);
            var p = Parcel(id);
            string tag = $"Site {id} ";
            if (level == 0)
            {
                var posts = new Batch();
                for (int i = 0; i < 4; i++)
                {
                    int sx = i%2 == 0 ? -1 : 1, sz = i < 2 ? -1 : 1;
                    Vector3 f = At(p.x+sx*4.65f,p.y+sz*3.15f);
                    var rope = f+Vector3.up*.51f;
                    posts.Board(f-Vector3.up*.12f,f+Vector3.up*.87f,.16f,.16f,Type);
                    posts.Board(rope,rope-Vector3.right*sx*1.21f,.09f,.13f,Gold);
                    posts.Board(rope,rope-Vector3.forward*sz*.82f,.09f,.13f,Gold);
                }
                JobMesh(parent, posts.Bake(tag+"Empty"), wood);
            }
            else if (manor.JobOf(id) < 0)
            {
                float yaw = id == 5 ? 102 : id == 6 ? 70 : 70 + (id*13)%41;
                float w = (id == 5 ? 7.4f : id == 6 ? 7.9f : 8.1f) + (level-1)*.56f;
                var cottage = JobModel(parent, tag+"House", "D04", p, w, yaw);
                cottage.GetComponent<MeshRenderer>().sharedMaterial.color = new Color(.93f,.884f,.827f);
                if (level >= 3)
                    JobModel(parent, tag+"Annex", "D04", p+new Vector2(id==6 ? -3.26f : 3.26f,2.96f), w*.57f,yaw-10);
                if (id == 5)
                {
                    // The preview's wisp vertices are in map coordinates. Keep one
                    // wisp for the permanent dwelling and move it on upgrade/load.
                    var exit = new Vector3(-.0745f,1.173f,-.485f);
                    var now = cottage.transform.TransformPoint(exit);
                    if (!homeSmoke) homeSmoke = Chimney(cottage.transform,exit,.875f);
                    else homeSmoke.transform.position += now-smokeAnchor;
                    smokeAnchor = now;
                }
            }
            else
            {
                var field = JobGroup(parent,tag+"Field");
                bool rich = manor.FarmBonus(id) > 0;
                JobMesh(field, Furrows(p,id), rich ? richSoil : soil, false);
                if (level >= 2) JobModel(field,tag+"Shed","B06",FieldPoint(p,id,4.35f,3.05f),2.68f,8);
                if (level >= 3) Ditch(field,p,id);
                int cap = manor.Capacity(id);
                for (int i=0;i<manor.MainWorkers(id);i++)
                    Sow(field,p,id,24*i/cap,24*(i+1)/cap,tag+"Grain "+(i+1),CropMaterial(manor,id));
            }
        }

        Material CropMaterial(Manor manor,int id) => manor.Month is 12 or 1 or 2 ? straw :
            manor.FarmBonus(id)>0 ? lush : barley;

        // Six equal strips exactly partition the permanent field at capacities
        // 1, 2 and 3. Reassigning workers never bakes the large wheat mesh again.
        readonly Transform[] grainBands = new Transform[Manor.MaxLevel];
        readonly MeshRenderer[] wheatStrips = new MeshRenderer[6];
        GameObject homeShed, homeDitch;
        void SyncHomeField(Manor manor)
        {
            const int id = 4;
            var p = Parcel(id);
            if (!villageLots[id])
            {
                var field = villageLots[id] = JobGroup(transform,"Site 4 Field");
                JobMesh(field, Furrows(p,id), soil, false);
                for (int i=0;i<grainBands.Length;i++)
                    grainBands[i]=JobGroup(field,"Site 4 Grain "+(i+1));
                homeShed = JobModel(field,"Site 4 Shed","B06",FieldPoint(p,id,16.15f,4.25f),4.1f,-12);
                homeDitch = Ditch(field,p,id);
                for (int i=0;i<wheatStrips.Length;i++)
                    wheatStrips[i]=Sow(field,p,id,i*10,(i+1)*10,"Wheat rows "+i,barley);
            }
            homeShed.SetActive(manor.Level(id)>=2);
            homeDitch.SetActive(manor.Level(id)>=3);
            int cap=manor.Capacity(id), occupied=manor.MainWorkers(id);
            var grain = CropMaterial(manor,id);
            for (int i=0;i<wheatStrips.Length;i++)
            {
                var strip=wheatStrips[i];
                strip.transform.SetParent(grainBands[i*cap/wheatStrips.Length],false);
                strip.sharedMaterial=grain;
            }
            for (int i=0;i<grainBands.Length;i++) grainBands[i].gameObject.SetActive(i<occupied);
        }

        static Vector2 FieldPoint(Vector2 p,int id,float u,float v)
        {
            if (id==4) return Plot(u,v);
            float s = id%2==0 ? .091f : -.091f;
            return p + new Vector2(.996f*u-s*v,s*u+.996f*v);
        }

        Mesh Furrows(Vector2 p,int id)
        {
            // One ridge per planted row. Sink the lip into the painted terrain
            // so an empty field is still visible when all the workers leave.
            bool main = id==4;
            int nx=main ? 120 : 48, nz=main ? 48 : 20;
            var v=new Vector3[(nx+1)*(nz+1)];
            var uv=new Vector2[v.Length];
            var tint=new Color32[v.Length];
            for (int z=0,k=0;z<=nz;z++) for (int x=0;x<=nx;x++,k++)
            {
                float a=(x/(float)nx-.5f)*(main ? 26.4f : 10.08f);
                float b=(z/(float)nz-.5f)*(main ? 21.4f : 7.92f);
                var q=FieldPoint(p,id,a,b);
                float grit=N(q.x,q.y,1.2f);
                bool edge=x==0 || z==0 || x==nx || z==nz;
                v[k]=At(q.x,q.y,edge ? -.07f : .028f+.036f*grit+(x%2)*.041f);
                uv[k]=new Vector2(a,b)/3.8f;
                tint[k]=Color.white*(.77f+.23f*grit);
            }
            var ground=new Mesh {name="Tilled soil", vertices=v, uv=uv, colors32=tint, triangles=Grid(nx,nz)};
            ground.RecalculateNormals();
            return ground;
        }

        GameObject Ditch(Transform field,Vector2 p,int id)
        {
            float half=id==4 ? 13.25f : 4.98f;
            float front=id==4 ? -10.53f : -3.54f;
            var water=new Batch();
            var walls=new Batch();
            for (int i=0;i<3;i++)
            {
                Vector3 prev=default;
                for (int j=0;j<=24;j++)
                {
                    var q=FieldPoint(p,id,Lerp(-half,half,j/24f),front+(i-1)*.225f);
                    var point=At(q.x,q.y,i==1 ? .13f : .15f);
                    if (j>0)
                    {
                        if (i==1) water.Board(prev,point,.36f,.028f,Color.white);
                        else walls.Board(prev,point,.13f,.16f,Type);
                    }
                    prev=point;
                }
            }
            var ditch=JobGroup(field,$"Site {id} Ditch");
            JobMesh(ditch,water.Bake("Leat"),channel,false);
            JobMesh(ditch,walls.Bake("Leat sides"),stone);
            return ditch.gameObject;
        }

        MeshRenderer Sow(Transform field,Vector2 p,int id,int first,int end,string name,Material grain)
        {
            bool main=id==4;
            int rows=main ? 165 : 53;
            var heads=new Batch();
            for (int i=first;i<end;i++)
            {
                // Stable columns across loading, upgrading and switching staff.
                var random=new System.Random(42013+id*113+i);
                float Jitter(float a,float b) => Lerp(a,b,(float)random.NextDouble());
                for (int j=0;j<rows;j++)
                {
                    float u=(main ? (i-29.5f)*.44f : (i-11.5f)*.42f)+Jitter(-.05f,.05f);
                    float v=(j/(float)(rows-1)-.5f)*(main ? 20.2f : 6.41f)+Jitter(-.06f,.06f);
                    var q=FieldPoint(p,id,u,v);
                    float f=N(q.x,q.y,.74f);
                    var root=At(q.x,q.y,main ? -.057f : .025f);
                    Color kernel=Color.Lerp(Dye(0xd39b3b),Dye(0xffdf87),f)*Jitter(.77f,1.17f);
                    for (int k=0;k<(main?3:2);k++)
                    {
                        var tip=root+new Vector3(Jitter(-.16f,.14f),Jitter(.6f,.91f)+f*.24f,Jitter(-.18f,.18f));
                        var edge=Vector3.right*.046f;
                        if (main && (i==19 || i==39) && j%7!=0)
                        {
                            heads.Blade(root,edge,Vector3.Lerp(root,tip,.25f),kernel*.7f);
                            continue;
                        }
                        var joint=tip-Vector3.up*.18f;
                        heads.Blade(root,Vector3.right*.052f,tip,kernel*.84f);
                        heads.Blade(root,edge,joint+new Vector3(.18f,-.11f,.03f),kernel*.73f);
                        heads.Blade(tip,edge,joint,kernel);
                        heads.Blade(tip,edge,tip+(tip-root)*.144f,kernel*1.11f);
                    }
                }
            }
            return JobMesh(field,heads.Bake(name),grain,false);
        }

        // For the review run: inspect the installed renderers, not just the state cache.
        bool CheckParcel(Transform parent, Manor manor, int id)
        {
            if (!parent) return false;
            var nodes=parent.GetComponentsInChildren<Transform>();
            bool Drawn(string key)
            {
                string name=$"Site {id} {key}";
                foreach (var node in nodes)
                    if (node.name==name)
                        foreach (var r in node.GetComponentsInChildren<MeshRenderer>())
                            if (r.enabled && r.sharedMaterial && r.GetComponent<MeshFilter>().sharedMesh) return true;
                return false;
            }
            int level=manor.Level(id);
            bool farm=level>0 && manor.JobOf(id)==0, hall=Manor.HasAideWing(id);
            if (Drawn("Empty")!=(level==0) || Drawn("Facility")!=hall ||
                Drawn("House")!=(level>0 && !farm && !hall) || Drawn("Field")!=farm ||
                Drawn("Aide")!=(manor.AideLevel(id)>0) || Drawn("Annex")!=(!farm && level>=3) ||
                Drawn("Shed")!=(farm && level>=2) || Drawn("Ditch")!=(farm && level>=3)) return false;
            int workers=manor.MainWorkers(id);
            for (int i=1;i<=Manor.MaxLevel;i++)
                if (Drawn("Grain "+i)!=(farm && i<=workers) || Drawn("Lamp "+i)!=(hall && i<=workers)) return false;
            return true;
        }

        internal bool CheckVillage(Manor manor, out string summary)
        {
            int lamps=0, aides=0, crops=0, fields=0, houses=0;
            bool ok=familyTent && familyTent.activeSelf==(manor.Tents>0);
            for (int id=1;id<Manor.EastBank;id++)
            {
                if (!CheckParcel(villageLots[id],manor,id)) { summary="failed lot "+id; return false; }
                if (Manor.HasAideWing(id)) {lamps+=manor.MainWorkers(id); if (manor.AideLevel(id)>0) aides++;}
                else if (manor.Level(id)>0)
                {
                    if (manor.JobOf(id)==0) { fields++; crops+=manor.MainWorkers(id); }
                    else houses++;
                }
            }
            int shown=0;
            foreach (var strip in wheatStrips)
                if (strip && strip.enabled && strip.gameObject.activeInHierarchy) shown++;
            summary=$"lamps={lamps} wings={aides} houses={houses} fields={fields} planted={crops} strips={shown}/6 tents={manor.Tents}";
            return ok && shown*manor.Capacity(4)==manor.MainWorkers(4)*wheatStrips.Length;
        }
    }
}

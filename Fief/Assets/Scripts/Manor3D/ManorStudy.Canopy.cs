using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // One set of shared meshes for each species. The levels retain the
        // actual UVs of each specimen: no billboard, point sprite or atlas.
        // A serialized material is required to preserve the instanced shader
        // variants in player builds. A runtime enableInstancing flag alone
        // isn't visible to Unity's build-time variant stripper.
        public Material canopyTemplate;
        readonly List<GroveBatch> woods=new();
        sealed class GroveBatch
        {
            readonly ManorStudy map;
            readonly bool conifer;
            readonly Mesh[] levels;
            readonly Material shader;
            readonly List<(Matrix4x4 world,Vector3 centre,float span,bool glade)> trees=new();
            readonly Matrix4x4[][] visible={new Matrix4x4[400],new Matrix4x4[400],new Matrix4x4[400]};
            readonly int[] used=new int[3];
            public GroveBatch(ManorStudy owner,string id,bool pine){
                map=owner; conifer=pine;
                var model=owner.kit.Shared(id);
                levels=new Mesh[3];
                levels[2]=model.mesh;
                shader=new Material(owner.canopyTemplate){mainTexture=model.material.mainTexture,enableInstancing=true};
                owner.made.Add(shader);
                shader.SetFloat("_Detail",pine?4:3);
                for(int k=0;k<2;k++){
                    string key=id+(k==0?"Hill":"Glen");
                    levels[k]=TripoKit.ReadMesh(ManorAssets.Get<TextAsset>(key),key,out _);
                }
            }
            public void Plant(Vector3 root,float radius,float height,float yaw,Color tone,bool scrub=false){
                Vector3 ground=root;
                // The old scrub instances are partly buried broadleaf models.
                // Retain their exact transform at low zoom, but grow the new
                // shoots from the hillside rather than the buried pivot.
                if(scrub){ root-=Vector3.up*height*.26f; height*=1.44f; }
                var scale=new Vector3(2*radius,height/levels[2].bounds.size.y,2*radius);
                bool local=map.detailed && height>radius*1.6f && map.NewTree(root,2*radius,height*.897f,conifer);
                if(map.detailed){
                    float exposed=height*.897f+(root.y-ground.y);
                    map.ValePlant(ground,radius,exposed,conifer);
                    if(!local) map.QueueCanopy(ground,radius,exposed,conifer,scrub,tone);
                }
                root.y-=height*.103f;
                trees.Add((Matrix4x4.TRS(root,Quaternion.Euler(0,yaw,0),scale),root+Vector3.up*(height*.5f),radius*2,local));
            }
            public void Release(){Destroy(levels[0]);Destroy(levels[1]);}
            public void Draw(Camera camera,int[] totals){
                var rp=new RenderParams(shader){
                    camera=camera,layer=0,renderingLayerMask=1,worldBounds=new Bounds(Vector3.zero,new Vector3(580,180,670)),
                    shadowCastingMode=ShadowCastingMode.On,
                    receiveShadows=true,lightProbeUsage=LightProbeUsage.Off
                };
                Vector3 eye=camera.transform.position, up=camera.transform.up;
                float extent=camera.orthographicSize, width=extent*camera.aspect;
                float density=camera.pixelHeight/(2*extent);
                void Flush(int i){
                    if(used[i]==0) return;
                    Graphics.RenderMeshInstanced(rp,levels[i],0,visible[i],used[i]);
                    totals[i]+=used[i]; used[i]=0;
                }
                foreach(var t in trees){
                    if(t.glade && map.closeGlade) continue;
                    Vector3 d=t.centre-eye;
                    if(Abs(d.x)>width+19 || Abs(Vector3.Dot(d,up))>extent+22) continue;
                    float pixels=t.span*density;
                    int k=pixels>=88?2:pixels>=27?1:0;
                    visible[k][used[k]++]=t.world;
                    if(used[k]==visible[k].Length) Flush(k);
                }
                for(int i=0;i<3;i++) Flush(i);
            }
        }
        readonly int[] drawCounts=new int[3];
        internal int CanopyCount(int level)=>drawCounts[level];
        void PaintForest(){
            drawCounts[0]=drawCounts[1]=drawCounts[2]=0;
            // DisplayGlade runs before this method. At 3.5x both the original
            // close-up coppice and the outer batches are active: submit no
            // old instances, not even the low scrub or their shadow casters.
            if(canopyReady && gladeBand>=3) return;
            foreach(var woodlot in woods) woodlot.Draw(lens,drawCounts);
        }

        // These records only live between the existing placement pass and
        // DressGlade creating its single shared sprig atlas and material.
        struct Crown
        {
            public Vector3 root;
            public float radius,height;
            public Color tone;
            public bool fir,scrub;
        }
        bool canopyReady;
        Dictionary<Vector2Int,List<Crown>> canopyTiles;
        void QueueCanopy(Vector3 p,float radius,float height,bool fir,bool scrub,Color tone)
        {
            canopyTiles??=new Dictionary<Vector2Int,List<Crown>>();
            var tile=new Vector2Int(FloorToInt(p.x/36),FloorToInt(p.z/36));
            if(!canopyTiles.TryGetValue(tile,out var plants)) canopyTiles[tile]=plants=new List<Crown>(24);
            plants.Add(new Crown{root=p,radius=radius,height=height,fir=fir,scrub=scrub,tone=tone});
        }
        // Called for hand-placed trees not already covered by the high-detail
        // coppice. The caller hides their source renderers at the same zoom.
        bool ValeSpecimen(Vector3 p,float width,float height,bool fir)
        {
            if(width<1.2f || height<.85f || canopyReady) return false;
            ValePlant(p,width*.5f,height,fir);
            QueueCanopy(p,width*.5f,height,fir,height<width*.77f,default);
            return true;
        }
        void FinishCanopy(Material m)
        {
            if(canopyTiles==null || canopyReady) return;
            var batch=new Stand(this,m);
            foreach(var pair in canopyTiles)
            {
                foreach(var plant in pair.Value) batch.Add(plant,pair.Key);
                batch.Flush(pair.Key);
            }
            canopyTiles=null;
            canopyReady=true;
            Debug.Log($"Vale canopy: trees={batch.trees} shrubs={batch.scrub} ground={batch.ground} batches={batch.batches} faces={batch.faces} vertices={batch.vertices}");
        }

        sealed class Stand
        {
            readonly ManorStudy map;
            readonly Material sprays;
            public int trees,scrub,ground,batches,faces,vertices;
            public Stand(ManorStudy map,Material sprays){ this.map=map;this.sprays=sprays; }

            // A tile is built, uploaded and its scratch arrays reused.
            readonly List<Vector3> points=new(18000), normals=new(18000);
            readonly List<Color32> colours=new(18000);
            readonly List<Vector2> uv=new(18000);
            readonly List<int> indices=new(30000);
            public void Flush(Vector2Int tile)
            {
                if(indices.Count==0) return;
                var mesh=new Mesh{name="Vale • branch fans "+tile};
                mesh.SetVertices(points); mesh.SetNormals(normals);
                mesh.SetColors(colours); mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                var bounds=mesh.bounds;
                bounds.Expand(.25f); // account for the animated spray tips
                mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                map.RegisterGlade(map.ShowMesh(mesh,sprays),3.5f);
                vertices+=points.Count; faces+=indices.Count/3; batches++;
                points.Clear(); normals.Clear(); colours.Clear(); uv.Clear(); indices.Clear();
            }
            static readonly Vector3 Up=Vector3.up;
            static readonly Vector3 Eye=new(0,.73f,-1);
            const float Turn=2.3999632f;
            uint state;
            // A separate short stream per root. Neither tree placement nor
            // the neighbouring tile's flowers depend on the order of baking.
            float R(float lo=0,float hi=1)
            {
                state=unchecked(state*1664525u+1013904223u);
                return lo+(hi-lo)*((state>>8)*(1f/16777216f));
            }
            static Vector3 Ray(float a) => new(Cos(a),0,Sin(a));
            static Vector3 Side(Vector3 d) => new(-d.z,0,d.x);
            void Point(Vector3 p,Vector3 n,Color c,float u=-1,float v=0)
            {
                points.Add(p); normals.Add(n.normalized);
                uv.Add(new Vector2(u,v)); colours.Add(c);
            }
            void Quad(int a,int b,int c,int d)
            {
                indices.Add(a);indices.Add(b);indices.Add(c);
                indices.Add(c);indices.Add(b);indices.Add(d);
            }
            Color bark,leaf;
            void Trunk(Vector3 a,Vector3 b,float bottom,float top,int sides)
            {
                int k=points.Count;
                for(int i=0;i<sides;i++)
                {
                    var n=Ray(i*(2*PI/sides));
                    var c=bark*R(.75f,1.13f);
                    Point(a+n*bottom*R(.86f,1.13f),n,c*.57f);
                    Point(b+n*top,n,c);
                    int first=k+2*i, next=k+2*((i+1)%sides);
                    Quad(first,first+1,next,next+1);
                }
            }
            void Branch(Vector3 a,Vector3 b,float thickness)
            {
                var side=Vector3.Cross(b-a,Eye).normalized*thickness;
                int k=points.Count;
                Point(a-side,Up,bark*.53f); Point(a+side,Up,bark);
                Point(b-side*.31f,Up,bark*.62f); Point(b+side*.31f,Up,bark);
                Quad(k,k+1,k+2,k+3);
            }
            // Sprays are placed along the branches in 3D, never camera-aligned.
            // Alpha is the vertex wind weight; keep both corners of the stalk
            // pinned while the growing end picks up the glade's breeze.
            void Spray(Vector3 p,Vector3 reach,Vector3 span,Vector3 n,Color c,bool needle=false)
            {
                int k=points.Count;
                float u=R()<.5f?0:.5f, v=needle?.5f:0;
                var tilt=span.normalized*.38f;
                var lower=c*.63f;
                lower.a=0; c.a=R(.68f,1);
                Point(p-span,n-tilt,lower,u,v);
                Point(p+span,n+tilt,lower,u+.5f,v);
                Point(p+reach-span,n-tilt+Up*.39f,c,u,v+.5f);
                Point(p+reach+span,n+tilt+Up*.39f,c,u+.5f,v+.5f);
                Quad(k,k+1,k+2,k+3);
            }
            void Fan(Vector3 bud,Vector3 axis,float size,Color tint,int count)
            {
                float start=R(0,2*PI);
                for(int i=0;i<count;i++)
                {
                    var d=Ray(start+Turn*i);
                    float lift=i<2?R(-.57f,-.18f):i<5?R(.04f,.58f):R(.79f,1.63f);
                    var aim=(d+axis*.36f+Up*lift).normalized;
                    var side=Vector3.Cross(aim,Up+Side(d)*R(-.96f,.93f)).normalized;
                    var n=d*.71f+Up*(.42f+.59f*lift)+axis*.36f;
                    float length=size*R(.82f,1.14f);
                    Spray(bud-aim*(.18f*length),aim*length,side*(length*R(.43f,.61f)),
                          n,tint*R(.88f,1.16f)*(1+lift*.11f));
                }
            }
            void Broadleaf(Vector3 p,float r,float h,bool low)
            {
                var lean=Ray(R(0,6.28f))*r*.076f;
                var fork=p+Up*(h*.26f)+lean;
                var high=p+Up*(h*.67f)-lean;
                if(!low)
                {
                    Trunk(p-Up*(r*.22f),fork,r*.158f,r*.09f,6);
                    Trunk(fork-Up*(r*.05f),high,r*.102f,r*.039f,5);
                }
                float start=R(0,6.28f);
                int count=low?4:11;
                for(int i=0;i<count;i++)
                {
                    float f=i/(count-1f);
                    var d=Ray(start+Turn*i+R(-.27f,.27f));
                    var a=low?p-Up*.056f:Vector3.Lerp(fork,high,f);
                    float spread=r*R(.84f,1.06f)*(low?.46f-.26f*f:.64f-.47f*f*f*f);
                    var bud=p+Up*(h*((low?.28f:.42f)+f*.4f+R(-.04f,.04f)))+d*spread;
                    if(low) Branch(a,bud,r*.041f);
                    else{
                        var elbow=Vector3.Lerp(a,bud,.53f)+Side(d)*R(-.14f,.14f)*r;
                        Branch(a,elbow,.055f*r);
                        Branch(elbow,bud,.032f*r);
                    }
                    float span=low?Min(.81f*r,h*.84f):r*R(.56f,.69f);
                    Fan(bud,d,span,leaf*(.73f+f*.42f),low?7:8);
                }
            }
            void Conifer(Vector3 p,float r,float h)
            {
                var trunk=Up*h+Ray(R(0,6.28f))*(.09f*r);
                Trunk(p-Up*(r*.32f),p+trunk*.39f,.137f*r,.069f*r,6);
                Trunk(p+trunk*.38f,p+trunk*.992f,.074f*r,.006f*r,5);
                float start=R(0,6.28f);
                for(int i=0;i<8;i++)
                {
                    float f=i/7f;
                    int boughs=i<5?5:4;
                    for(int j=0;j<boughs;j++)
                    {
                        var d=Ray(start+i*Turn+2*PI*(j+R(-.15f,.15f))/boughs);
                        var stem=p+trunk*(.197f+.706f*f+R(-.018f,.022f));
                        float length=r*(1-.74f*Pow(f,1.36f))*R(.96f,1.24f);
                        float slope=-.23f+.66f*f+R(-.16f,.17f);
                        var reach=(d+Up*slope)*length;
                        var side=Side(d);
                        var tint=leaf*(.71f+.49f*f)*R(.83f,1.1f);
                        Spray(stem,reach,(side+Up*R(-.36f,.36f))*(length*.46f),d+Up*.81f,tint,true);
                        for(int k=-1;k<=1;k+=2)
                        {
                            var axis=reach*.67f+(side*k*.51f+Up*R(-.37f,.08f))*length;
                            var cross=(Side(axis).normalized+Up*R(-.75f,.49f))*(length*.39f);
                            Spray(stem+reach*.18f,axis,cross,d+side*k*.43f+Up*.53f,tint*R(.77f,1.13f),true);
                        }
                    }
                }
                for(int i=0;i<5;i++)
                {
                    var d=Ray(i*Turn);
                    Spray(p+trunk*.9f,trunk*.113f+d*r*.086f,Side(d)*(.14f*r),Up+d,leaf*1.23f,true);
                }
            }
            void Floor(Vector3 p,float r,bool low)
            {
                // Separate small fans and seedling sprays on the visible side
                // of each root. Check their actual position against plot edges,
                // winding roads and every water channel, including tributaries.
                float start=R(-2.96f,-.16f);
                for(int j=0;j<(low?1:3);j++)
                {
                    var d=Ray(start+j*R(.42f,1.17f));
                    var q=p+d*(r*R(.29f,.98f));
                    if(map.Reserved(q.x,q.z,.55f) || map.Shore(q.x,q.z)<1.15f ||
                       map.Access(q.x,q.z)<.85f) continue;
                    var foot=map.At(q.x,q.z,-.055f);
                    if(foot.y<.32f || Abs(foot.y-p.y)>1.28f) continue;
                    float length=R(.37f,.82f);
                    var tint=Color.Lerp(Dye(0x38592b),Dye(0xad9b3b),R(.02f,.78f));
                    for(int k=0;k<5;k++)
                    {
                        var ray=Ray(start+k*Turn);
                        var reach=(ray*R(.35f,.82f)+Up*R(.46f,1.02f))*length;
                        Spray(foot,reach,Side(ray)*(.25f*length),ray+Up,tint*R(.82f,1.13f));
                    }
                    ground++;
                }
            }
            public void Add(Crown t,Vector2Int tile)
            {
                if(points.Count>64000) Flush(tile);
                var p=t.root;
                state=unchecked((uint)(RoundToInt(p.x*6891)+RoundToInt(p.z*517)));
                float hue=Repeat(Abs(p.x*.382f+p.z*.757f),1);
                bark=Color.Lerp(Dye(0x574632),Dye(0x80735d),R(.08f,.81f));
                leaf=t.fir?Color.Lerp(Dye(0x395d42),Dye(0x607633),hue):
                           Color.Lerp(Dye(0x466635),Dye(0x958536),hue);
                if(!t.fir && hue>.92f) leaf=Color.Lerp(leaf,Dye(0xc96f29),(hue-.92f)*12.5f);
                if(t.tone.a>0) leaf=Color.Lerp(leaf,t.tone,.22f);
                if(t.fir) Conifer(p,t.radius,t.height);
                else Broadleaf(p,t.radius,t.height,t.scrub);
                if(t.scrub) scrub++; else trees++;
                Floor(p,t.radius,t.scrub);
            }
        }
    }
}

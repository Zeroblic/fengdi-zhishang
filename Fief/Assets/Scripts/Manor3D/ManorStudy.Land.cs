using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // World X is east, Z is north. The same height field supports every prop,
        // path, cliff and planting. No landscape illustration or camera texture.
        const float Ford=-12, SeatX=-19, SeatZ=27, SeatH=7.2f;
        static float Ease(float from,float to,float v) {
            float f=Clamp01((v-from)/(to-from)); return f*f*(3-2*f);
        }
        static float N(float x,float z,float k) => PerlinNoise(82+x*k,71+z*k);
        static float Oval(float x,float z,float cx,float cz,float a,float b) {
            x=(x-cx)/a;z=(z-cz)/b;return Sqrt(x*x+z*z);
        }
        static float Seat(float x,float z) => Oval(x,z,SeatX,SeatZ,14,11);
        static float Well(float x,float z) => Oval(x,z,6,-5,14,10);
        static float Meadow(float x,float z) => Oval(x,z,6,0,58,43);
        static float StudyMiddle(float z) {
            float v=z-Ford;
            return -57+Ease(0,34,Abs(v))*(9*Sin(.068f*v)+4*Sin(.113f*v)+.065f*v);
        }
        static float StudyBreadth(float z) => 7.75f+Ease(4,25,Abs(z-Ford))*(1.1f*Sin(z*.159f)+1.3f*Cos(z*.06f));
        float Middle(float z) => integrated ? ChannelsAt(z).mid : StudyMiddle(z);
        float Breadth(float z) => integrated ? ChannelsAt(z).span : StudyBreadth(z);
        float Shore(float x,float z) {
            float bank=integrated ? ChannelsAt(z).Bank(x,z) : Abs(x-StudyMiddle(z))-StudyBreadth(z);
            if(integrated && bank>32) return bank;
            return bank+(N(x,z,.22f)-.5f)*1.7f+(N(x,z,.63f)-.5f)*.53f;
        }
        float Untouched(float x,float z) {
            float bank=Shore(x,z);
            if(!integrated) return Heartland(x,z,bank);
            float outer=Ease(68,102,Max(Abs(x),Abs(z)));
            if(outer<=0) return Heartland(x,z,bank);
            float h=Highlands(x,z,bank);
            return outer>=1?h:Lerp(Heartland(x,z,bank),h,outer);
        }
        static float Heartland(float x,float z,float bank)
        {
            float d=Meadow(x,z),high=Ease(.76f,2,d);
            float b=2.7f+.26f*(N(x,z,.066f)-.5f)+.1f*(N(x,z,.29f)-.5f);
            b+=high*(1.6f+12*N(x,z,.026f)+2.8f*N(x,z,.079f)+.66f*N(x,z,.41f));
            b+=Ease(40,113,z)*(4+13*N(x,z,.034f));
            b=Lerp(b,SeatH,1-Ease(1.12f,2.42f,Seat(x,z)));
            float pad=1-Ease(.65f,1.08f,Oval(x,z,12,25,9,10));
            b=Lerp(b,4.65f,pad);
            float ford=1-Ease(2.4f,7,Abs(z-Ford));
            float toe=Lerp(5.3f+N(x,z,.08f)*3,2.52f,ford);
            b=Lerp(b,2.45f,ford*(1-Ease(5,18,bank)));
            b=Lerp(b,2.8f,1-Ease(.05f,.48f,Oval(x,z,20,-9,16,16)));
            b=Lerp(b,3.2f+2*high,(1-ford)*(1-Ease(6,22,bank))); // terraced banks, not a vertical cut
            return Lerp(-.68f,b,Ease(-1.65f,toe,bank));
        }
        Vector3 At(float x,float z,float lift=0)=>new(x,Hill(x,z)+lift,z);
        float Access(float x,float z)
        {
            float road=integrated?CountryRoad(x,z):VillageRoad(x,z);
            return Max(road,-Shore(x,z)+.28f);
        }
        float VillageRoad(float x,float z)
        {
            // Roads end on the banks and lead to the two bridge abutments.
            float w=Abs(z-(Ford+Ease(0,38,x+46)*(6+3.1f*Sin(x*.13f))))-1.87f;
            if(x<-69) w=Abs(z-Ford+Ease(-69,-104,x)*10*Sin(x*.09f))-1.73f;
            if(integrated) w=Max(w,Max(x-44,-x-71));
            if(x>-47 && x<22) {
                if(z>-10 && z<19) w=Min(w,Abs(x+19-6*Sin((z+8)*.126f)) - 1.57f);
                if(z<-6) w=Min(w,Abs(x-3-3.5f*Sin(z*.15f)) - 1.5f);
                if(z>0 && z<24) w=Min(w,Abs(x-11-1.65f*Sin(z*.25f))-1.1f);
                if(z>-5 && z<4) w=Min(w,Abs(x+4-.42f*z)-1.13f);
                if(z<-6 && z>-16) w=Min(w,Abs(x+6+.33f*z)-1.1f);
            }
            if(x>8 && z<-5 && z>-26)
                w=Min(w,Abs(x-16.35f-6*Ease(-14,-25,z))+1.15f*Ease(-22,-26,z)-1.07f);
            if(x>14 && z>-10 && z<6) w=Min(w,Abs(x-20.3f+z*.15f)-1.19f);
            if(x>23 && z>-9 && z<50) {
                float track=33+(z+8)*.53f+Sin(z*.18f)*2;
                if(integrated) track-=7.5f*Ease(16,5,Abs(z-5));
                w=Min(w,Abs(x-track)+Ease(42,50,z)-1.22f);
            }
            return integrated?Max(w,-z-48):w;
        }
        static float Court(float x,float z) => Max(1-Ease(.70f,1.16f,Well(x,z)),1-Ease(.88f,1.09f,Seat(x,z)));
        static float Crop(float x,float z) {
            x-=35;z+=24;
            float a=x*.970f+z*.243f, b=z*.970f-x*.243f;
            return Max(Abs(a)-13.6f,Abs(b)-10.8f);
        }
        float Trees(float x,float z)
        {
            if(!integrated) return StudyTrees(x,z);
            return HighlandTrees(x,z);
        }
        static float StudyTrees(float x,float z)
        {
            float q=Min(Meadow(x,z),Seat(x,z)*.81f);
            float edge=Ease(.83f,1.34f,q);
            return edge*Ease(.22f,.64f,N(x,z,.047f)+.12f*Sin(x*.18f));
        }
        static int[] Grid(int w,int h) {
            var triangles=new int[w*h*6];
            int t=0;
            for(int j=0;j<h;j++)
                for(int i=0;i<w;i++){
                    int k=j*(w+1)+i;
                    triangles[t++]=k; triangles[t++]=k+w+1; triangles[t++]=k+1;
                    triangles[t++]=k+1; triangles[t++]=k+w+1; triangles[t++]=k+w+2;
                }
            return triangles;
        }
        GameObject ShowMesh(Mesh mesh, Material mat, bool shadows=true) {
            var go=new GameObject(mesh.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            if(!shadows) r.shadowCastingMode=ShadowCastingMode.Off;
            return go;
        }
        // Small contact shade plus worn soil at entrances; never stamps on top of roofs.
        static float Foot(float x,float z) {
            float d=Min(Oval(x,z,-24.1f,28.9f,5.45f,5.45f),Oval(x,z,-14.6f,28.6f,7,4));
            d=Min(d,Oval(x,z,12,25,3.6f,3.6f));
            d=Min(d,Oval(x,z,6,-5,1.25f,1.25f));
            d=Min(d,Oval(x,z,-4.2f,1.45f,3.9f,3.4f));
            d=Min(d,Oval(x,z,-4,-15.5f,4.2f,3.3f));
            d=Min(d,Oval(x,z,20,-9,4.8f,4.5f));
            d=Min(d,Oval(x,z,19.8f,5,6.45f,3.95f));
            d=Min(d,Oval(x,z,-20.6f,4.9f,2.7f,2.6f));
            return d;
        }
        void Earth()
        {
            var turf=Mat("Pasture",Type,"grass_ground",1);
            if(integrated) turf.SetTexture("_Escarpment",Tile("Granite"));
            turf.SetTexture("_Leaf",Tile("leafy_grass")); turf.SetTexture("_Path",Tile("stony_dirt_path"));
            turf.SetTexture("_Court",Tile("grassy_cobblestone")); turf.SetTexture("_Groves",Tile("forest_ground_04"));
            turf.SetTexture("_Furrow",Tile("farm_furrows"));
            if(integrated) { ValleyEarth(turf); return; }
            const int n=536;
            var v=new Vector3[(n+1)*(n+1)];
            var paths=new Vector2[v.Length];
            var field=new Vector2[v.Length];
            var m=new Color32[v.Length];
            for(int j=0,k=0;j<=n;j++) for(int i=0;i<=n;i++,k++){
                float x=(i-n/2)*.5f,z=(j-n/2)*.5f;
                v[k]=At(x,z);
                paths[k]=new Vector2(Clamp(Access(x,z),-4,4),Court(x,z));
                field[k]=new Vector2(Clamp(Crop(x,z),-3,3),0);
                m[k]=TurfTint(x,z,Trees(x,z));
            }
            var mesh=new Mesh {name="Ridges and meadow",indexFormat=IndexFormat.UInt32,
                vertices=v,uv=paths,uv2=field,colors32=m,triangles=Grid(n,n)};
            mesh.RecalculateNormals();
            ShowMesh(mesh,turf);
            const int wide=68;
            v=new Vector3[(wide+1)*(n+1)];
            var riverUv=new Vector2[v.Length];
            for(int j=0,k=0;j<=n;j++) for(int i=0;i<=wide;i++,k++){
                float z=(j-n/2)*.5f,x=Middle(z)+(i-wide/2)*.5f;
                v[k]=new Vector3(x,0,z);
                riverUv[k]=new Vector2(Clamp01(-Shore(x,z)/5.6f),0);
            }
            var river=new Mesh { name="River and shallows",vertices=v,uv=riverUv,triangles=Grid(wide,n)};
            river.RecalculateNormals();
            var flow=Mat("River",Type,"stony_dirt_path",2);
            if(detailed) {
                flow.SetTexture("_Path",Tile("grassy_cobblestone"));
                flow.SetFloat("_Detail",1);
                turf.SetFloat("_Detail",1);
            }
            ShowMesh(river,flow,false);
        }
        Color32 TurfTint(float x,float z,float forest)
        {
            float under=Exp(-Pow((Seat(x,z)-1)*10,2));
            float d=Foot(x,z), ao=1-Ease(.65f,1.28f,d);
            float grit=Max(1-Ease(.95f,1.7f,d),.82f*(1-Ease(.1f,2.7f,Abs(Crop(x,z)))));
            if(detailed) {
                float kitchen=1-Ease(.87f,1.19f,Max(Abs(x+7.31f)/4.22f,Abs(z+22.4f)/2.89f)+.19f*(N(x,z,.8f)-.5f));
                grit=Max(grit,.77f*kitchen);
                ao=Max(ao,.62f*kitchen);
                // Tight contact shadows for objects in the well court.
                float props=Min(Oval(x,z,3.39f,.72f,2.45f,1.23f),Oval(x,z,10.5f,-11.14f,2.09f,1.19f));
                props=Min(props,Oval(x,z,3.19f,-10.55f,1.65f,1.14f));
                ao=Max(ao,.69f*(1-Ease(.31f,1.31f,props)));
            }
            return new Color(forest,1-.28f*forest-.30f*under-.42f*ao,grit);
        }
    }
}

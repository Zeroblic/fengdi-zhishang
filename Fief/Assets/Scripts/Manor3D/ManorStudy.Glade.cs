using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // Soft contact at the root, broken shade towards the east. Project
        // onto the actual ground and water instead of placing dark discs
        // above the hills. The border of the full-valley map stays empty.
        Texture2D shadeMap;
        Material grassland, brook, crossing;
        Vector3 skiff;
        List<Sapling> shadePlants=new();
        void ValePlant(Vector3 root,float radius,float height,bool fir) =>
            shadePlants.Add(new Sapling{root=root,width=radius*2,height=height,fir=fir});
        void BakeGladeShade()
        {
            const int px=4, res=(int)ValeLightSpan*px;
            byte[] pixels=new byte[res*res];
            void Patch(Vector3 p,float radius,float value)
            {
                float u=res*.5f+p.x*px, v=res*.5f+p.z*px, r=radius*px;
                int x1=Min(res-2,CeilToInt(u+r)),y1=Min(res-2,CeilToInt(v+r));
                for(int y=Max(1,FloorToInt(v-r));y<=y1;y++)
                for(int x=Max(1,FloorToInt(u-r));x<=x1;x++)
                {
                    float dx=x+.5f-u,dy=y+.5f-v;
                    float weight=Clamp01(1-(dx*dx+dy*dy)/(r*r));
                    int i=y*res+x;
                    pixels[i]=(byte)Max(pixels[i],RoundToInt(value*255*weight*weight));
                }
            }
            foreach(var tree in shadePlants)
            {
                var p=tree.root;
                float w=tree.width;
                Patch(p,w*.36f,.76f);
                var q=p+new Vector3(.29f,0,.19f)*Min(w*1.36f,tree.height);
                Patch(q,w*.79f,tree.fir?.46f:.41f);
                for(int j=0;j<9;j++)
                {
                    float theta=j*2.4f+p.x;
                    Vector3 d=new(Cos(theta),0,Sin(theta));
                    Patch(q+d*w*.29f,w*(.25f+.06f*Cos(j+p.z)),.29f+.09f*Sin(j+p.x));
                }
            }
            foreach(var r in GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.name.StartsWith("Tripo Rock")) continue;
                var p=r.bounds.center;
                if(r.transform.localScale.x<.2f) continue;
                Patch(p,r.transform.localScale.x*.72f,.56f);
            }
            for(int i=-7;i<=7;i++)
                Patch(skiff+new Vector3(.72f,0,.70f)*(.43f*i),1.68f-.077f*Abs(i),.62f);
            shadeMap=new Texture2D(res,res,TextureFormat.R8,true,true) {
                name="Coppice shade",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            shadeMap.SetPixelData(pixels,0);
            shadeMap.Apply(true,true);
            shadePlants=null;
            grassland.SetTexture("_Shade",shadeMap);
            brook.SetTexture("_Shade",shadeMap);
        }

        const float CrownZoom=2.35f;
        readonly List<(Renderer renderer,float threshold,bool near)> gladeLayers=new();
        readonly List<Sapling> gladeTrees=new();
        bool closeGlade;
        int gladeBand=-1;
        Texture2D sprays;

        // The original trees still provide the silhouette in the full valley.
        // Replace them, rather than drawing leaves over an opaque green shell.
        struct Sapling
        {
            public Vector3 root;
            public float width,height;
            public bool fir;
        }
        bool NewTree(Vector3 root,float width,float height,bool fir)
        {
            bool court=Oval(root.x,root.z,-19,29,45,47)<1;
            bool ford=Oval(root.x,root.z,-59,1,35,44)<1;
            if(!(court||ford) || height<2.25f || width<2.4f) return false;
            gladeTrees.Add(new Sapling{root=root,width=width,height=height,fir=fir});
            return true;
        }

        void RegisterGlade(GameObject go,float threshold) =>
            gladeLayers.Add((go.GetComponent<MeshRenderer>(),threshold,true));

        void DisplayGlade(float zoom)
        {
            closeGlade=zoom>=CrownZoom;
            int band=zoom<2 ? 0 : !closeGlade ? 1 : zoom<3.5f ? 2 : 3;
            if(band==gladeBand) return;
            gladeBand=band;
            if(shadeMap)
            {
                grassland.SetFloat("_Glade",closeGlade?1:0);
                brook.SetFloat("_Glade",closeGlade?1:0);
                crossing.SetFloat("_Detail",closeGlade?8:0);
            }
            foreach(var layer in gladeLayers)
                layer.renderer.enabled=(zoom>=layer.threshold)==layer.near;
        }

        // Gather after the old placement pass: no change to its random sequence,
        // spacing, primary sight lines, save ids or game object ownership.
        void DressGlade()
        {
            foreach(var r in GetComponentsInChildren<MeshRenderer>())
            {
                if(r.name is not ("Tripo D02" or "Tripo D06" or "Tripo L03" or "Tripo L04")) continue;
                var p=r.transform.position;
                float ground=Hill(p.x,p.z);
                if(ground-p.y>r.transform.localScale.x*.3f) continue; // low scrub
                float h=r.bounds.max.y-ground;
                p.y=ground;
                float width=r.transform.localScale.x;
                bool fir=r.name is "Tripo D06" or "Tripo L04";
                if(NewTree(p,width,h,fir))
                {
                    ValePlant(p,width*.5f,h,fir);
                    gladeLayers.Add((r,CrownZoom,false));
                }
                else if(ValeSpecimen(p,width,h,fir)) gladeLayers.Add((r,3.5f,false));
            }

            DressBanks();
            DressUnderstory();
            DressVerges();
            sprays=SprayAtlas();
            var m=new Material(Resources.Load<Shader>("GladeLeaves")){name="Glade • coppice",mainTexture=sprays};
            made.Add(m);
            var patches=new Dictionary<Vector2Int,Coppice>();
            foreach(var tree in gladeTrees)
            {
                var pos=tree.root;
                var id=new Vector2Int(FloorToInt(pos.x/21),FloorToInt(pos.z/21));
                if(!patches.TryGetValue(id,out var patch)) patches[id]=patch=new Coppice(this);
                patch.Grow(tree);
            }
            foreach(var pair in patches)
                RegisterGlade(ShowMesh(pair.Value.Bake(pair.Key),m),CrownZoom);
            FinishCanopy(m);
            BakeGladeShade();
            gladeTrees.Clear();
            DisplayGlade(1);
        }

        // Two oak and two fir sprigs in one small coverage atlas. Design in
        // branch-relative coordinates so every spray grows out from its petiole.
        static Texture2D SprayAtlas()
        {
            const int L=256;
            var ink=new Color32[L*L*4];
            for(int k=0;k<ink.Length;k++) ink[k]=new Color32(173,178,168,0);
            var seed=new System.Random(17921);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)seed.NextDouble());
            for(int s=0;s<4;s++)
            {
                bool needle=s>=2;
                int corner=(s%2)*L+(s/2)*2*L*L;
                void Stroke(Vector2 a,Vector2 b,float half,float value,bool stem=false)
                {
                    Vector2 d=b-a;
                    float len=d.magnitude;
                    d/=len;
                    int x0=Max(4,FloorToInt(Min(a.x,b.x)-half)),x1=Min(L-5,CeilToInt(Max(a.x,b.x)+half));
                    int y0=Max(4,FloorToInt(Min(a.y,b.y)-half)),y1=Min(L-5,CeilToInt(Max(a.y,b.y)+half));
                    for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                    {
                        float u=(x-a.x)*d.x+(y-a.y)*d.y;
                        if(u<0 || u>len) continue;
                        float t=u/len;
                        float v=((y-a.y)*d.x-(x-a.x)*d.y)/half;
                        float rim=stem ? 1-.5f*t : needle ? 1-t*t : Sqrt(4*t*(1-t))*(.91f+.09f*Sin(27*t));
                        if(Abs(v)>rim) continue;
                        float l=value*(.78f+.24f*t+(v>0?.05f:0)+(Abs(v)<.09f?.15f:0));
                        ink[corner+x+2*L*y]=new Color(l,stem?l*.78f:l,stem?l*.59f:l*(.79f+.21f*(1-t)),1);
                    }
                }
                Vector2 start=new(128,5), end=new(R(109,147),219);
                Stroke(start,end,needle?3.6f:2.6f,.55f,true);
                int count=needle?20:12;
                for(int i=0;i<count;i++)
                {
                    int sign=(i%2==0 ? 1 : -1);
                    float f=(i+.6f)/count;
                    var a=Vector2.Lerp(start,end,.065f+f*.79f);
                    var d=new Vector2(sign*R(58,92)*(1-.78f*f*f),R(29,67)*(1-.3f*f));
                    var b=a+d;
                    Stroke(a,b,needle?2.8f:1.7f,R(.42f,.71f),true);
                    var along=d.normalized;
                    var across=new Vector2(-along.y,along.x);
                    int leafCount=needle?21:7;
                    for(int j=0;j<=leafCount;j++)
                    {
                        var p=a+d*((j+.15f)/(leafCount+.2f));
                        float side=j==leafCount ? 0 : (j%2==0 ? -1 : 1)*R(.45f,1.3f);
                        var axis=(along+across*side).normalized;
                        float size=needle?R(13,30):R(25,39);
                        Stroke(p,p+axis*size,needle?R(1.5f,3.2f):R(6.5f,11.8f),R(.60f,1.02f),false);
                    }
                }
            }
            var atlas=new Texture2D(2*L,2*L,TextureFormat.RGBA32,true){
                name="Branch coverage",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=2,mipMapBias=-.65f
            };
            atlas.SetPixels32(ink);
            atlas.Apply(true,true);
            return atlas;
        }
    }
}

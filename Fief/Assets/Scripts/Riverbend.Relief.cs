using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        ValleyRelief relief;

        // Project the vector artwork at the current viewport resolution. No atlas
        // at maximum zoom, and no resampling of a previously drawn zoom level.
        sealed class ValleyRelief
        {
            readonly Material ink;
            readonly Mesh mesh;
            RenderTexture view;
            Rect last;
            public bool Ready => view && view.IsCreated();

            public ValleyRelief(Texture2D land)
            {
                var shader=Resources.Load<Shader>("Riverbend/Terrain/Relief");
                if(!shader || !shader.isSupported) return;
                ink=new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
                ink.SetTexture("_Land",land);
                mesh=new TerrainDrawing().Build();
            }

            public void Dispose()
            {
                Destroy(ink);
                Destroy(mesh);
                if(view) { view.Release(); Destroy(view); }
            }

            public bool Draw(Rect area,Rect uv)
            {
                if(!ink) return false;
                int w=Mathf.CeilToInt(area.width*GUI.matrix.m00);
                int h=Mathf.CeilToInt(area.height*GUI.matrix.m11);
                if(!view || view.width!=w || view.height!=h)
                {
                    if(view) { view.Release(); Destroy(view); }
                    view=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32) {
                        name="Riverbend viewport", hideFlags=HideFlags.HideAndDontSave,
                        wrapMode=TextureWrapMode.Clamp
                    };
                    view.antiAliasing=SystemInfo.GetRenderTextureSupportedMSAASampleCount(
                        new RenderTextureDescriptor(w,h,RenderTextureFormat.ARGB32,0) { msaaSamples=4 });
                }
                if(!Ready || uv!=last)
                {
                    if(!Ready && !view.Create()) return false;
                    var old=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=view;
                        GL.Clear(false,true,Color.black);
                        ink.SetVector("_Window",new Vector4(uv.x*1672,(1-uv.yMax)*941,uv.width*1672,uv.height*941));
                        if(!ink.SetPass(0)) return false;
                        Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                        last=uv;
                    }
                    finally { RenderTexture.active=old; }
                }
                GUI.DrawTexture(area,view,ScaleMode.StretchToFill,false);
                return true;
            }
        }

        sealed class TerrainDrawing
        {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> roots=new();
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();
            readonly System.Random rng=new(941);
            float Rand(float max=1) => (float)rng.NextDouble()*max;
            Vector2 root;
            int layer;

            int V(Vector2 p,Color32 color)
            {
                vertices.Add(new Vector3(p.x,p.y,layer));
                roots.Add(root);
                colors.Add(color);
                return vertices.Count-1;
            }
            void Tri(int a,int b,int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }
            void Mark(Vector2 a,Vector2 b,Vector2 c,Color32 tint) => Tri(V(a,tint),V(b,tint),V(c,tint));

            // Catmull-Rom knots are x, y, half-width. Each cross-section is
            // shared by neighbouring spans, including turns and tapered ends.
            void Ribbon(Vector3[] knots,float scale,float offset,Color32 edge,Color32 center)
            {
                int prev=-1;
                for(int i=0;i<knots.Length-1;i++)
                {
                    var a=knots[Mathf.Max(0,i-1)];
                    var b=knots[i];
                    var c=knots[i+1];
                    var d=knots[Mathf.Min(i+2,knots.Length-1)];
                    var u=(c-a)*.5f;
                    var v=a-2.5f*b+2*c-.5f*d;
                    var w=(d-a)*.5f+1.5f*(b-c);
                    int steps=Mathf.Max(6,Mathf.CeilToInt((b-c).magnitude/2));
                    for(int j=i==0 ? 0 : 1;j<=steps;j++)
                    {
                        float t=(float)j/steps;
                        var p=b+t*(u+t*(v+t*w));
                        Vector2 n=horizontal ? Vector2.right : Vector2.Perpendicular((Vector2)(u+t*(2*v+3*t*w))).normalized;
                        float radius=Mathf.Max(0,p.z);
                        Vector2 mid=(Vector2)p+n*(radius*offset);
                        int k=V(mid-n*(radius*scale),edge);
                        V(mid,center);
                        V(mid+n*(radius*scale),edge);
                        if(prev>=0) for(int s=0;s<2;s++)
                        {
                            Tri(prev+s,prev+s+1,k+s);
                            Tri(k+s,prev+s+1,k+s+1);
                        }
                        prev=k;
                    }
                }
            }
            bool horizontal;
            void River(params Vector3[] path)
            {
                Ribbon(path,1.24f,0,C(0x8e8856,0),C(0x392f21));
                Ribbon(path,1.09f,0,C(0xc7b18b,207),C(0x817362));
                layer=3;
                Ribbon(path,1,0,C(0x83a699),C(0x325564));
                Ribbon(path,.76f,0,C(0x406469,0),C(0x274653,158));
                Ribbon(path,.026f,.88f,C(0xb3cfbd,0),C(0xe4efd4,168));
                Ribbon(path,.018f,-.83f,C(0xb3cfbd,0),C(0xe4efd4,142));
                layer=1;
            }
            void Road(params Vector3[] path)
            {
                Ribbon(path,1.64f,0,C(0x594326,0),C(0x4c3521));
                Ribbon(path,1,0,C(0xb58858),C(0xe3c58b));
                foreach(float side in new[]{-.53f,.53f})
                    Ribbon(path,.19f,side,C(0x895635,0),C(0x724423,150));
            }

            void Landscape()
            {
                River(new(208,40,0),new(259,80,5),new(326,129,9),new(245,192,11),
                    new(386,263,12),new(371,293,8),new(492,342,0));
                River(new(592,551,10),new(512,639,8),new(464,685,12),new(492,735,14));
                River(new(428,781,8),new(559,807,9),new(607,854,16),new(549,902,18));
                // Explicit horizontal half-spans avoid folding the inside bank at
                // tight bends. The main channel overpaints the tributary caps.
                horizontal=true;
                River(new(645,199,0),new(678,239,5),new(673,265,4),new(727,297,10),
                    new(673,336,16),new(618,382,16),new(606,399,13),new(635,424,22),
                    new(671,451,16),new(674,471,15),new(651,505,27),new(615,532,32),
                    new(605,546,26),new(624,563,29),new(688,598,29),new(705,628,20),
                    new(697,649,24),new(613,690,43),new(493,734,41),new(430,767,34),
                    new(413,786,26),new(437,811,24),new(487,850,32),new(566,910,52),new(677,981,65));
                horizontal=false;
                River(new(1546,202,0),new(1410,298,3),new(1349,373,4),new(1367,396,3),
                    new(1355,418,3),new(1397,452,3),new(1368,514,0));
                River(new(1554,607,0),new(1400,711,4),new(1410,752,4),new(1300,793,3),
                    new(1223,856,5),new(1156,903,0));
                Road(new(242,435,0),new(280,425,1.3f),new(361,451,1.5f),new(411,496,1.6f),
                    new(511,510,1.8f),new(558,522,2),new(611,503,2),new(660,506,2),
                    new(751,503,2.2f),new(812,488,2),new(834,464,2),new(779,427,1.6f),new(771,418,0));
                Road(new(812,488,2),new(856,494,2),new(924,482,1.9f),new(989,477,1.5f),new(1046,439,0));
                Road(new(834,491,1.7f),new(859,508,2),new(845,548,2),new(869,566,2),
                    new(868,581,2),new(882,609,1.9f),new(858,641,2),new(875,669,1.9f),
                    new(861,702,1.8f),new(836,730,1.6f),new(826,762,1.4f),new(838,781,1),new(819,794,0));
                Road(new(582,376,0),new(595,402,1.1f),new(568,417,1.3f),new(592,430,1.3f),
                    new(565,460,1.5f),new(606,500,1.6f),new(567,531,1.5f),new(575,563,0));
                Road(new(1040,579,0),new(1104,515,1.6f),new(1197,483,1.8f),
                    new(1307,502,1.7f),new(1410,479,1.6f),new(1470,445,0));
                Road(new(352,740,0),new(284,736,1.6f),new(204,789,2),new(227,819,1.7f),new(295,825,0));
            }

            void Woodland()
            {
                layer=2;
                for(int row=0;row<160;row++)
                for(int col=0;col<181;col++)
                {
                    root=new Vector2(col*9.3f+Rand(9),row*6+Rand(5));
                    float h=5+Rand(9);
                    var foot=root+new Vector2(0,h*.35f);
                    var top=foot-Vector2.up*h;
                    var side=Vector2.right*h*.33f;
                    Mark(foot-side,foot+side*2,foot-Vector2.up*h*.23f,C(0x162317,144));
                    for(int j=0;j<5;j++)
                    {
                        var tip=top+Vector2.up*(h*.139f*(4-j));
                        var basePoint=tip+Vector2.up*h*.42f;
                        var r=side*((1-j*.151f)*(.76f+Rand(.42f)));
                        var lit=basePoint-r+Vector2.up*(h*Rand(.075f));
                        Mark(tip,lit,basePoint+r,C(0x192a19,198));
                        Mark(tip,lit,basePoint-r*Rand(.55f),C(j>=3?0x99a74b:0x718038,160));
                    }
                }
            }

            public Mesh Build()
            {
                Color32 white=Color.white;
                V(Vector2.zero,white); V(new(1672,0),white);
                V(new(1672,941),white); V(new(0,941),white);
                Tri(0,1,2); Tri(0,2,3);
                layer=1;
                for(int i=0;i<36000;i++)
                {
                    var p=new Vector2(Rand(1672),Rand(941));
                    float size=.35f+Rand(1.1f);
                    Mark(p,p+new Vector2(size*.6f,-size),p+new Vector2(size,.1f),
                        i%3==0 ? C(0xf4df8b,96) : C(0x363717,89));
                }
                Woodland();
                layer=1;
                Landscape();
                var mesh=new Mesh { name="Valley contours", hideFlags=HideFlags.HideAndDontSave,
                    indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(0,roots);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}

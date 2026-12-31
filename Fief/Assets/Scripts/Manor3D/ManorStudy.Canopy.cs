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
            readonly Mesh[] levels;
            readonly Material shader;
            readonly List<(Matrix4x4 world,Vector3 centre,float span)> trees=new();
            readonly Matrix4x4[][] visible={new Matrix4x4[400],new Matrix4x4[400],new Matrix4x4[400]};
            readonly int[] used=new int[3];
            public GroveBatch(ManorStudy owner,string id,bool pine){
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
            public void Plant(Vector3 root,float radius,float height,float yaw){
                var scale=new Vector3(2*radius,height/levels[2].bounds.size.y,2*radius);
                root.y-=height*.103f;
                trees.Add((Matrix4x4.TRS(root,Quaternion.Euler(0,yaw,0),scale),root+Vector3.up*(height*.5f),radius*2));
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
            foreach(var woodlot in woods) woodlot.Draw(lens,drawCounts);
        }
    }
}

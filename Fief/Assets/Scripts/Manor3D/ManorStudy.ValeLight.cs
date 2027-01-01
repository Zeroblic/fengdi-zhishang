using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // The keep has its own high-frequency map. All remaining districts share
        // one sun projection. The riverbed sits above the empty depth of zero.
        const float ValeLightSpan=672f;
        static readonly int ValeLight=Shader.PropertyToID("_ValeLight");
        static readonly int ValeSlope=Shader.PropertyToID("_ValeSlope");
        static readonly int ValeMode=Shader.PropertyToID("_ValeMode");
        RenderTexture valleyLight;
        Material valleySun;
        bool lightDirty=true;

        // Called once after *both* village and frontier have finished swapping
        // their geometry. Hidden camps and demolished houses never cast a ghost.
        void CastVale()
        {
            if(!integrated || !detailed || !grassland) return;
            if(!lightDirty && valleyLight && valleyLight.IsCreated()) return;
            if(!valleyLight)
            {
                if(!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf)) return;
                int res=SystemInfo.graphicsMemorySize>=4096 ? 3584 : 2048;
                valleyLight=new RenderTexture(res,res,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear){
                    name="Vale • settlement relief",useMipMap=true,autoGenerateMips=false,
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                valleySun=new Material(Resources.Load<Shader>("KeepProjection"));
                made.Add(valleySun);
            }
            if(!valleyLight.IsCreated() && !valleyLight.Create()) return;
            var dir=RenderSettings.sun.transform.forward;
            float y=Max(.1f,-dir.y);
            var lean=new Vector4(dir.x/y,dir.z/y,1f/ValeLightSpan,4f);
            valleySun.SetVector(CourtOrigin,new Vector4(0,-lean.w,0,lean.z));
            valleySun.SetVector(CourtSlope,lean);

            void Receive(Material m,int mode)
            {
                if(!m || m.shader!=surface || m.GetTexture(ValeLight)==valleyLight) return;
                m.SetTexture(ValeLight,valleyLight);
                m.SetVector(ValeSlope,lean);
                m.SetFloat(ValeMode,mode);
            }
            Receive(grassland,1);
            Receive(brook,4);
            Receive(soil,4);
            Receive(richSoil,4);
            Receive(channel,4);
            Receive(barley,4);
            Receive(straw,4);
            Receive(lush,4);
            Receive(foliage,4);

            using var draw=new CommandBuffer{name="Vale • bake occupied sites"};
            draw.SetRenderTarget(valleyLight);
            draw.ClearRenderTarget(false,true,Color.clear);
            var court=keepCourts[keepGrade-1];
            foreach(var mf in GetComponentsInChildren<MeshFilter>())
            {
                var tr=mf.transform;
                if(tr.IsChildOf(court)) continue;
                var mesh=mf.sharedMesh;
                if(!mesh) continue;
                var mr=mf.GetComponent<MeshRenderer>();
                if(!mr || !mr.enabled) continue;
                var mat=mr.sharedMaterial;
                if(!mat || mat.shader!=surface || mat==foliage) continue;
                string id=mesh.name;
                bool model=id.StartsWith("Tripo ");
                if(model)
                {
                    // Hills and changing tree LODs have separate landscape shade.
                    if(id is "Tripo D02" or "Tripo D06" or "Tripo L03" or "Tripo L04" or "Tripo V12" ||
                       id.StartsWith("Tripo Rock")) continue;
                }
                else if(mat!=wood && mf.gameObject!=levee && id is not ("Well court • market morning" or
                    "Old boundaries" or "Ferry steps, clinker skiff and fingerpost" or "Leat sides")) continue;
                Receive(mat,model && mat!=crossing ? 2 : 3);
                var matrix=tr.localToWorldMatrix;
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    draw.DrawMesh(mesh,matrix,valleySun,i,0);
                    if(mat!=crossing) draw.DrawMesh(mesh,matrix,valleySun,i,1);
                }
            }
            draw.GenerateMips(valleyLight);
            Graphics.ExecuteCommandBuffer(draw);
            lightDirty=false;
        }
    }
}

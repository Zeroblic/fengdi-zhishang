using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        // A single reusable texture local to this manor. R: highest caster
        // along the sun ray (metres). G: overhead cover for foundation shade.
        // Make it from the actual rotating/scaled meshes, not the pick rect.
        RenderTexture keepLight;
        Material projector;
        static readonly int CourtLight=Shader.PropertyToID("_CourtLight");
        static readonly int CourtOrigin=Shader.PropertyToID("_CourtOrigin");
        static readonly int CourtSlope=Shader.PropertyToID("_CourtSlope");
        static readonly int CourtMode=Shader.PropertyToID("_CourtMode");

        void CastCourt(Transform court)
        {
            if(!integrated || !detailed || !grassland) return;
            if(!keepLight)
            {
                keepLight=new RenderTexture(1536,1536,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear){
                    name="Bailey • sunlight and contact",useMipMap=true,autoGenerateMips=false,
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                projector=new Material(Resources.Load<Shader>("KeepProjection"));
                made.Add(projector);
            }
            if(!keepLight.IsCreated() && !keepLight.Create()) return;

            var centre=new Vector4(SeatX,SeatH,SeatZ,1f/56f);
            var dir=RenderSettings.sun.transform.forward;
            var lean=new Vector4(dir.x,dir.z,0,0)/Max(.1f,-dir.y);
            projector.SetVector(CourtOrigin,centre);
            projector.SetVector(CourtSlope,lean);

            void Light(Material m,int mode)
            {
                m.SetTexture(CourtLight,keepLight);
                m.SetVector(CourtOrigin,centre);
                m.SetVector(CourtSlope,lean);
                m.SetFloat(CourtMode,mode);
            }
            Light(grassland,1);
            using var commands=new CommandBuffer{name="Bailey • bake active court"};
            commands.SetRenderTarget(keepLight);
            commands.ClearRenderTarget(false,true,Color.clear);
            foreach(var mf in court.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=mf.sharedMesh;
                var renderer=mf.GetComponent<MeshRenderer>();
                if(!renderer || !renderer.enabled || !mesh) continue;
                // Banners and smoke move; do not freeze them into the bake.
                var m=renderer.sharedMaterial;
                if(m==red || m.shader!=surface || m==wood || m==foliage) continue;
                bool wall=mesh.name=="Limestone curtain & gate";
                Light(m,wall?2:3);
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    commands.DrawMesh(mesh,mf.transform.localToWorldMatrix,projector,sub,0);
                    if(wall || mesh.name.StartsWith("Tripo "))
                        commands.DrawMesh(mesh,mf.transform.localToWorldMatrix,projector,sub,1);
                }
            }
            commands.GenerateMips(keepLight);
            Graphics.ExecuteCommandBuffer(commands);
        }
    }
}

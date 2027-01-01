using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Fief
{
    public sealed partial class ManorStudy
    {
        public bool integrated;
        // Stable save IDs. Z points north; the extra plots belong to their
        // districts even when the army and its tents have departed.
        static readonly Vector2[] lots={
            new(-22,28),new(12,25),new(19.8f,5),new(20,-9),new(35,-24),
            new(-4.2f,1.45f),new(-4,-15.5f),new(-25,-24),new(45,5),new(-31,4),
            new(143,-28),new(-117,-15),new(-6,-151),
            new(-113,117),new(-186,3),new(-166,-155),new(178,-147),new(204,-5),new(191,121),
            new(-144,105),new(-115,-147),new(127,-151),new(148,117)
        };
        static readonly Vector2[] towers={
            new(-127,131),new(-200,17),new(-180,-141),new(164,-133),new(190,9),new(177,135)
        };
        // Keep the scale of the original village. The study still uses its own 236 m frame.
        internal const float ValeSpan=520;
        static Vector2 Parcel(int id)=>lots[id];
        static Vector2 Outpost(int area)=>towers[area-4];
        readonly Vector3[] sites=new Vector3[lots.Length];
        readonly Vector3[] pads=new Vector3[lots.Length-7+towers.Length];
        internal Vector3 SiteWorld(int site)=>sites[site];
        internal float MetresPerPoint(Rect area, float zoom)=>ValeSpan/(area.width*zoom);
        internal float GroundDepth(float screenMetres)=>-screenMetres/Sine;
        internal Vector2 Project(int site){
            var v=lens.WorldToViewportPoint(sites[site]);
            return fieldOfView.min+Vector2.Scale(fieldOfView.size,new Vector2(v.x,1-v.y));
        }
        internal Vector2 CitadelOffset(int district,Rect area){
            var p=Outpost(district);
            Vector3 d=At(p.x,p.y,6)-Datum;
            return new Vector2(d.x,-Vector3.Dot(d,lens.transform.up))*(area.width/ValeSpan);
        }
        internal Vector2 SurveyOffset(int site,Rect area){
            var d=sites[site]-Datum;
            return new Vector2(d.x,-Vector3.Dot(d,lens.transform.up))*(area.width/ValeSpan);
        }
        static readonly Vector3 Datum=new Vector3(0,2.7f,0);
        Rect fieldOfView;
        UniversalAdditionalCameraData cameraData;
        bool? shown;

        // Do not let a second camera, the study's 1–9 shortcuts, or a downsampled
        // map texture compete with the game's own HUD, hit testing and scroll.
        internal void Survey(Rect area,float zoom,Vector2 pan){
            fieldOfView=area;
            float scale=Min(Screen.width/1600f,Screen.height/900f);
            if(scale<=0) return;
            var margin=new Vector2((Screen.width-1600*scale)*.5f,(Screen.height-900*scale)*.5f);
            // The viewport is rasterized on whole pixels. Round both edges,
            // not its width, so the engine's own projection matches our HUD.
            lens.pixelRect=Rect.MinMaxRect(Round(margin.x+area.xMin*scale),Round(margin.y+(900-area.yMax)*scale),
                Round(margin.x+area.xMax*scale),Round(margin.y+(900-area.yMin)*scale));
            lens.aspect=area.width/area.height;
            float m=ValeSpan/area.width/zoom;
            lens.orthographicSize=area.height*.5f*m;
            lens.transform.position=Datum+new Vector3(-pan.x,0,pan.y/Sine)*m-lens.transform.forward*325;
        }

        internal void Present(Chapter chapter,bool show,Rect area,float zoom,Vector2 pan){
            if(show!=shown){
                shown=show;
                lens.cullingMask=show ? 1 : 0;
                if(!cameraData) cameraData=lens.GetUniversalAdditionalCameraData();
                cameraData.renderPostProcessing=show;
                lens.backgroundColor=show ? Slate : Dye(0x172121);
            }
            if(!show) return;
            Survey(area,zoom,pan);
            // These methods cache per-parcel state. Covers construction,
            // demolition, reassignment, conquest, a fresh chapter and save loads.
            DisplayGlade(zoom);
            PaintForest();
            SyncJobs(chapter.M);
            SyncRiverWorks(chapter);
            if(keepLight && !keepLight.IsCreated()) CastCourt(keepCourts[keepGrade-1]);
            SyncFrontier(chapter.M);
            CastVale();
        }

        void SurveyLand(){
            SurveyVistas();
            for(int i=0;i<pads.Length;i++){
                var p=i<lots.Length-7 ? lots[i+7] : towers[i-(lots.Length-7)];
                float baseLevel=i<lots.Length-7?Untouched(p.x,p.y):pads[i-(lots.Length-7)+6].y;
                pads[i]=new Vector3(p.x,baseLevel,p.y);
            }
            for(int i=0;i<lots.Length;i++){
                var p=lots[i];
                float height=i switch {0=>5.7f,1=>3.5f,2=>2.2f,3=>2.5f,5 or 6=>2.35f,4=>.55f,_=>.55f};
                sites[i]=At(p.x,p.y,height);
            }
        }
        float Hill(float x,float z){
            float h=Untouched(x,z);
            if(!integrated) return h;
            for(int i=0;i<pads.Length;i++){
                var p=pads[i];
                float dx=Abs(p.x-x),dz=Abs(p.z-z);
                // Limit the foreground slope along the actual camera ray. Keep
                // mountains behind the district, not across the player's gate.
                if(i>=3 && p.z>z && dz<104 && dx<28){
                    float cut=Max(0,h-p.y-Max(0,dz-10)*.51f);
                    h-=cut*(1-Ease(8,27,dx))*(1-Ease(80,104,dz));
                }
                bool hold=i>=lots.Length-7;
                if(dx>=(hold?19:12) || dz>=(hold?19:11)) continue;
                float d=Max(dx,dz*(hold?1:1.16f));
                float half=hold?13.4f:7f;
                h=Lerp(h,p.y,1-Ease(half,half+4.6f,d));
            }
            return ValeHeight(x,z,h);
        }
        bool Reserved(float x,float z,float margin=0){
            if(!integrated) return false;
            // Keep a sight line from the fixed south camera to the field's
            // mill wheel. Front-row trees otherwise obscure it even at 8x.
            if(Abs(x-52.5f)<3.6f+margin && z< -24 && z> -47) return true;
            for(int i=0;i<pads.Length;i++){
                var p=pads[i];
                float w=(i<lots.Length-7?7.3f:13.5f)+margin;
                if(Abs(x-p.x)<w && z>p.z-w*1.16f && z<p.z+w*.86f) return true;
            }
            return ValeReserved(x,z,margin);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Called after a rendered map frame. A valid save or a working GUI is
        // insufficient if the parcel meshes still depict the previous chapter.
        bool CheckGroveVisuals(string phase)
        {
            if (!InGrove || !grove || !grove.detailed || !grove.lens || !grove.lens.orthographic)
            {
                Debug.LogError($"[Fief:grove-state] phase={phase} pass=False missing 3D camera or detailed scene");
                return false;
            }
            bool village=grove.CheckVillage(M,out var inside);
            bool frontier=grove.CheckFrontier(M,out var outside);
            bool ok=village && frontier;
            Debug.Log($"[Fief:grove-state] phase={phase} village={village} {inside} frontier={frontier} {outside} pass={ok}");
            return ok;
        }

        bool CheckGroveAssets()
        {
            var required=new HashSet<string>{
                "Tripo D01","Tripo D02","Tripo D03","Tripo D04","Tripo D05","Tripo D06",
                "Tripo T03","Tripo T06","Tripo T13","Tripo L01","Tripo L02","Tripo O01","Tripo O02"
            };
            for(int i=1;i<=12;i++) required.Add("Tripo V"+i.ToString("00"));
            int count=0, bad=0;
            Debug.Log($"[Fief:lod] overview far={grove.CanopyCount(0)} mid={grove.CanopyCount(1)} near={grove.CanopyCount(2)}");
            if(grove.CanopyCount(0)==0) bad++;
            foreach(var renderer in grove.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled) continue;
                count++;
                var filter=renderer.GetComponent<MeshFilter>();
                var mesh=filter ? filter.sharedMesh : null;
                bool valid=mesh && mesh.vertexCount>0 && renderer.sharedMaterial;
                foreach(var material in renderer.sharedMaterials)
                    valid &= material && material.shader && material.shader.isSupported &&
                        material.shader.name!="Hidden/InternalErrorShader" && material.name!="Default-Material";
                if(!valid) { bad++; continue; }
                if(required.Contains(mesh.name) && renderer.sharedMaterial.mainTexture)
                    required.Remove(mesh.name);
            }
            int ridges=0, tiles=0, fine=0;
            var stamps=new HashSet<string>();
            foreach(var f in grove.GetComponentsInChildren<MeshFilter>()){
                var mesh=f.sharedMesh;
                if(!mesh) continue;
                if(mesh.name.StartsWith("Valley ")) tiles++;
                if(mesh.name=="Tripo V12") ridges++;
                if(!mesh.name.StartsWith("Tripo V") || !stamps.Add(mesh.name)) continue;
                var t=f.GetComponent<MeshRenderer>().sharedMaterial.mainTexture as Texture2D;
                if(t && t.width==4096 && t.height==4096 && t.mipmapCount==13 &&
                   t.format==TextureFormat.BC7 && mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32) fine++;
            }
            Debug.Log($"[Fief:valley-art] terrain={tiles} cliffInstances={ridges} fullResolution={fine}/12");
            bool ok=count>0 && bad==0 && required.Count==0 && fine==12 && tiles==80 && ridges>0;
            Debug.Log($"[Fief:grove-assets] renderers={count} bad={bad} missing=[{string.Join(",",required)}] pass={ok}");
            return ok;
        }

        // Use the actual camera transform, not Project() a second time. Unity
        // viewport Y starts at the bottom; IMGUI's map starts below the header.
        bool CheckProjection(int site,out float error)
        {
            var cam=grove.lens;
            var v=cam.WorldToViewportPoint(grove.SiteWorld(site));
            var expected=mapArea.min+Vector2.Scale(mapArea.size,new Vector2(v.x,1-v.y));
            var pin=Anchor(site);
            error=Mathf.Max(Vector2.Distance(expected,pin),Vector2.Distance(expected,grove.Project(site)));
            bool ok=v.z>=cam.nearClipPlane && v.z<=cam.farClipPlane && mapArea.Contains(pin) && error<.01f;
            if(!ok) Debug.LogError($"[Fief:grove-projection] site={site} zoom={zoom} viewport={v} pin={pin} expected={expected} error={error:F6}");
            return ok;
        }

        bool CheckFullGrove(string phase)
        {
            bool ok=zoom==1 && !NamesVisible && District.LastSite==22;
            float max=0;
            for(int site=0;site<=District.LastSite;site++)
            {
                ok &= CheckProjection(site,out float error);
                max=Mathf.Max(max,error);
                for(int other=0;other<site;other++)
                    ok &= Vector2.Distance(Anchor(site),Anchor(other))>1;
            }
            Debug.Log($"[Fief:grove-full] phase={phase} sites={District.LastSite+1} maxError={max:F6} pass={ok}");
            return ok;
        }

        bool GroveOpened(int site)
        {
            if(!M.OpenLand(site))
                return page==Page.Camp && campId==District.OfSite(site).Id;
            return site switch {
                0 => page==Page.Ledger,
                _ => page==Page.Site && selected==site
            };
        }

        bool grovePassed;
        IEnumerator GroveTargets(float scale,bool unified)
        {
            ResetMap();
            ZoomAt(mapArea.center,scale);
            string phase=unified?"owned":"initial";
            bool manage=scale>=2;
            bool names=manage && scale<4;
            bool shortPlate=scale>=1.5f && scale<4;
            int pins=0,labels=0,badges=0;
            bool visibleAll=true;
            float max=0;
            string before=JsonUtility.ToJson(chapter.Capture());
            if(!unified && (scale==1.5f || scale==2 || scale==4 || scale==8))
            {
                holdPointer=true;
                location=new Vector2(5,85);
                yield return Shot(scale==1.5f ? "Tier15" : "Tier"+(int)scale);
                holdPointer=false;
            }
            for(int id=0;id<=District.LastSite;id++)
            {
                var area=District.OfSite(id);
                // A locked secondary plot has NO clickable marker. Its district
                // is inspected at the primary site until the land is reclaimed.
                if(!unified && area!=null && area.Extra==id)
                {
                    visibleAll &= !M.OpenLand(id);
                    continue;
                }
                // A low-zoom parcel opens at 2x. Restore the requested tier
                // before every probe; FocusSite would skip the 1.5x tier.
                if(!manage)
                {
                    ResetMap();
                    ZoomAt(mapArea.center,scale);
                    MoveMap(-MapOffset(id)*scale);
                }
                else FocusSite(id);
                yield return new WaitForEndOfFrame();
                bool projection=CheckProjection(id,out float error);
                max=Mathf.Max(error,max);
                var pin=Anchor(id);
                bool open=M.OpenLand(id);
                var label=open ? MarkerRect(id,SiteTitle(id)) : BannerRect(area);
                bool hasLabel=!open || scale<4;
                bool badge=!open && !shortPlate;
                bool visible=projection && zoom==scale && ManageZoom==manage && NamesVisible==names &&
                    !OverMapUI(R(pin.x,pin.y,1,1)) && (!hasLabel || VisibleLabel(label));
                if(!open)
                    visible &= label.width>0 && label.height>0 && (badge ?
                        label.width<=40 && label.height<=46 && Vector2.Distance(label.center,pin)<.01f :
                        label.width<=132);
                if(!visible)
                    Debug.LogError($"[Fief:grove-label] phase={phase} site={id} zoom={zoom} pin={pin} rect={label}");
                visibleAll &= visible;
                if(manage && id==(unified?22:4)) yield return Shot($"Focus-{phase}-{scale}");
                if(!unified && scale==1.5f && id==18)
                {
                    visibleAll &= !M.CanAttack(area.Id);
                    yield return Shot("Tier15Keep");
                }
                if(scale>=4 && id==1)
                {
                    // The old name centre can lie inside the observatory at 8x.
                    // Probe its outer part, clear of both the pin and the mesh.
                    var blank=pin+new Vector2(103,-47);
                    var savedMouse=mouse;
                    mouse=blank;
                    bool clear=label.Contains(blank) && GroveBodyAt(false)<0 && WorkAt(false)<0;
                    mouse=savedMouse;
                    yield return Tap(blank.x,blank.y);
                    clear &= page==Page.None && !Holding && zoom==scale;
                    if(!clear) Debug.LogError($"[Fief:grove-hit] phase={phase} zoom={scale} hiddenName={blank} page={page}");
                    visibleAll &= clear;
                    Show(Page.None);
                }
                for(int k=0;k<(hasLabel?2:1);k++)
                {
                    if(k==1 && open && !manage)
                    {
                        // The first inspection focused the building. Test the compact
                        // icon itself at the original scale, not the new nameplate.
                        ResetMap();
                        ZoomAt(mapArea.center,scale);
                        MoveMap(-MapOffset(id)*scale);
                    }
                    var target=k==0 ? pin : label.center;
                    if(k==1 && open && !manage) target.x+=label.width*.3f;
                    // A badge is centred on the pin. Test a second, distinct point.
                    if(k==1 && badge) target.x+=label.width*.25f;
                    yield return Tap(target.x,target.y);
                    bool hit=GroveOpened(id) && (!open || id<3 || ManageZoom);
                    if(hit) { if(k==0) pins++; else if(badge) badges++; else labels++; }
                    else
                    {
                        Debug.LogError($"[Fief:grove-hit] phase={phase} site={id} zoom={scale} probe={k} at={target} page={page} selected={selected} camp={campId}");
                        yield return Shot($"Miss-{phase}-{scale}-{id}-{k}");
                    }
                    Show(Page.None);
                }
            }
            int expected=unified ? 23 : 19;
            int hostile=unified?0:District.Count;
            int expectedLabels=(scale<4 ? expected-hostile : 0)+(shortPlate ? hostile : 0);
            int expectedBadges=shortPlate ? 0 : hostile;
            bool unchanged=before==JsonUtility.ToJson(chapter.Capture());
            bool pass=pins==expected && labels==expectedLabels && badges==expectedBadges && visibleAll && unchanged && max<.01f;
            Debug.Log($"[Fief:grove-targets] phase={phase} zoom={scale} pins={pins}/{expected} labels={labels}/{expectedLabels} badges={badges}/{expectedBadges} visible={visibleAll} maxError={max:F6} unchanged={unchanged} pass={pass}");
            grovePassed &= pass;
            ResetMap();
        }

        IEnumerator Citadels(bool owned,float scale)
        {
            int hits=0;
            for(int i=4;i<=District.Count;i++)
            {
                ResetMap();
                ZoomAt(mapArea.center,scale);
                MoveMap(-grove.CitadelOffset(i,mapArea)*zoom);
                yield return new WaitForEndOfFrame();
                var p=mapArea.center+pan+grove.CitadelOffset(i,mapArea)*zoom;
                if(!owned && scale==3.5f) {
                    yield return Shot("Keep"+i);
                    Debug.Log($"[Fief:lod] at={i} far={grove.CanopyCount(0)} mid={grove.CanopyCount(1)} near={grove.CanopyCount(2)}");
                }
                yield return Tap(p.x,p.y);
                if(page==Page.Camp && campId==i && M.Owns(i)==owned) hits++;
                else Debug.LogError($"[Fief:keep] missed={i} hit={campId} page={page} at={p}");
                Show(Page.None);
            }
            bool ok=hits==6;
            Debug.Log($"[Fief:keeps] owned={owned} hits={hits} pass={ok} zoom={scale}");
            grovePassed &= ok;
            ResetMap();
        }

        IEnumerator GroveSurfaces()
        {
            bool ok=true;
            ZoomAt(mapArea.center,MaxZoom);
            for(int i=0;i<=6;i++){
                FocusSite(i);
                var p=Anchor(i)+new Vector2(i==4 ? -145 : i==3 ? -47 : 42,i==4?23:0);
                yield return Tap(p.x,p.y);
                if(!GroveOpened(i)) {ok=false; Debug.LogError("[Fief:grove-surface] missed="+i);}
                Show(Page.None);
            }
            FocusSite(4);
            var plot=Anchor(4)+new Vector2(-145,23);
            holdPointer=true;
            location=plot;
            yield return Shot("Tier8Hover");
            holdPointer=false;
            yield return DragCard(Card(0).center,plot);
            ok &= M.MainWorkers(4)==1;
            yield return Shot("WorkedField");
            yield return Point(EventType.MouseDown,plot,false,1);
            ok &= M.MainWorkers(4)==0;
            ResetMap();
            Debug.Log("[Fief:grove-surface] pass="+ok);
            grovePassed &= ok;
        }

        IEnumerator GroveConstruction()
        {
            // Spend exactly the opening treasury, using real site-panel buttons.
            // A house must disappear after demolition; a new field must visibly
            // react to adding and removing a farmer, including when read back.
            ZoomAt(mapArea.center,MaxZoom);
            foreach(int site in new[]{19,22})
            {
                FocusSite(site);
                yield return TapPlace(site);
                if(page!=Page.Site || selected!=site || M.Level(site)!=0)
                {
                    Debug.LogError($"[Fief:grove-build] could not open site {site}");
                    grovePassed=false;
                    yield break;
                }
                var r=SiteRect();
                yield return Tap(r.x+(site==19?125:325),r.y+151);
                yield return Tap(r.x+217,r.y+381);
                yield return Shot("Built"+site);
                grovePassed &= page==Page.None && M.Level(site)==1 && M.JobOf(site)==(site==19?-1:0);
                grovePassed &= CheckGroveVisuals("built-"+site);
                if(site==19)
                {
                    yield return TapPlace(site);
                    r=SiteRect();
                    yield return Tap(r.x+348,r.y+373);
                    grovePassed &= choice==2;
                    yield return Tap(r.x+321,r.y+361);
                    yield return Shot("Cleared19");
                    grovePassed &= page==Page.None && M.Level(site)==0;
                    grovePassed &= CheckGroveVisuals("demolished-19");
                }
            }
            yield return DragCard(Card(0).center,DropLabel(22).center);
            yield return Shot("Sown22");
            grovePassed &= M.Gold==0 && M.SiteWorkers(22,0)==1;
            grovePassed &= CheckGroveVisuals("sown-22");
            saves.Write(1,chapter,manorName);
            var saved=JsonUtility.ToJson(chapter.Capture());
            yield return Point(EventType.MouseDown,Anchor(22),false,1);
            yield return Shot("Idle22");
            grovePassed &= M.SiteWorkers(22)==0;
            grovePassed &= CheckGroveVisuals("idle-22");
            chapter=saves.Read(1).Chapter;
            yield return Shot("Restored22");
            grovePassed &= M.SiteWorkers(22,0)==1 && saved==JsonUtility.ToJson(chapter.Capture());
            grovePassed &= CheckGroveVisuals("restored-22");
        }

        // Independent stress fixture: no save access and no funded construction
        // on the chapter restored by GroveConstruction. Expose all 20 workplaces.
        IEnumerator GroveWorkTargets()
        {
            var original=chapter;
            string before=JsonUtility.ToJson(original.Capture());
            var priorZoom=zoom;
            var priorPan=pan;
            var priorMouse=mouse;
            var priorLocation=location;
            bool priorHold=holdPointer;
            bool ok=page==Page.None && !Holding;
            int pins=0,labels=0,visible=0;
            const int expected=20; // three facilities, starting field, 16 free plots
            try
            {
                chapter=new Chapter();
                for(int i=1;i<=District.Count;i++) M.Reclaim(District.At(i));
                int budget=0;
                for(int site=7;site<=District.LastSite;site++) budget+=M.Cost(site);
                M.Reward(0,budget-M.Gold);
                for(int site=7;site<=District.LastSite;site++) ok &= M.Build(site,true);
                ok &= M.Unified && M.Gold==0;
                ResetMap();
                yield return Shot("AllFields-1x");
                ok &= CheckGroveVisuals("all-fields");
                string ready=JsonUtility.ToJson(chapter.Capture());
                holdPointer=true;
                yield return Point(EventType.MouseDown,Card(0).center);
                yield return Point(EventType.MouseDrag,new Vector2(1490,745));
                yield return Shot("AllFields-1x-Drag");
                ok &= Placing && origin==-1 && heldRank==0 && zoom==1 && !NamesVisible;
                for(int site=1;site<=District.LastSite;site++)
                {
                    if(site==5 || site==6) continue; // permanent houses
                    var pin=Anchor(site);
                    var label=DropLabel(site);
                    bool shown=WorkSite(site) && VisibleLabel(label);
                    mouse=pin;
                    int atPin=WorkAt(true);
                    mouse=label.center;
                    int atLabel=WorkAt(true);
                    if(shown) visible++;
                    if(atPin==site) pins++;
                    if(atLabel==site) labels++;
                    if(!shown || atPin!=site || atLabel!=site)
                        Debug.LogError($"[Fief:grove-drop] site={site} visible={shown} pin={pin}->{atPin} label={label.center}->{atLabel}");
                }
                // Cancel the real card instead of assigning a worker or touching a save.
                yield return Point(EventType.MouseDown,location,false,1);
                ok &= !Holding && ready==JsonUtility.ToJson(chapter.Capture());
            }
            finally
            {
                CancelCard();
                chapter=original;
                holdPointer=priorHold;
                location=priorLocation;
                mouse=priorMouse;
                zoom=priorZoom;
                MoveMap(priorPan);
            }
            yield return new WaitForEndOfFrame();
            bool unchanged=before==JsonUtility.ToJson(chapter.Capture());
            ok &= unchanged && CheckGroveVisuals("after-all-fields");
            ok &= pins==expected && labels==expected && visible==expected;
            Debug.Log($"[Fief:grove-drops] zoom=1 pins={pins}/{expected} labels={labels}/{expected} visible={visible}/{expected} unchanged={unchanged} pass={ok}");
            grovePassed &= ok;
        }

        // Standalone scene test. The separate FrontierReview wins all nine
        // battles; this fixture deliberately grants land only, never rewards.
        IEnumerator GroveReview()
        {
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Tap(797,616);
            yield return Shot("Initial");
            if(cover || page!=Page.None || !InGrove || !grove || !grove.lens)
            {
                Debug.LogError("[Fief:grove-review] pass=False missing game map");
                Application.Quit(7);
                yield break;
            }
            grovePassed=CheckGroveAssets() && M.LandCount==0 && M.Idle==4;
            grovePassed &= CheckMapGeometry();
            grovePassed &= CheckGroveVisuals("initial");
            grovePassed &= CheckFullGrove("initial");
            holdPointer=true;
            location=Anchor(Manor.EastBank);
            yield return Shot("EastTip");
            holdPointer=false;
            float[] scales={1,1.5f,2,3.5f,4,8};
            foreach(float scale in scales)
            {
                yield return GroveTargets(scale,false);
                yield return Citadels(false,scale);
            }
            for(int k=0;k<5;k++){
                ResetMap();
                ZoomAt(mapArea.center,6);
                MoveMap(-grove.LandmarkOffset(k,mapArea)*zoom);
                yield return Shot("Landmark"+(k+7));
                Debug.Log($"[Fief:lod] vista={k} far={grove.CanopyCount(0)} mid={grove.CanopyCount(1)} near={grove.CanopyCount(2)}");
            }
            ResetMap();
            yield return GroveSurfaces();
            ZoomAt(mapArea.center,3.5f);
            yield return Shot("Manor35");
            ResetMap();
            for(int i=1;i<=District.Count;i++) M.Reclaim(District.At(i));
            // This fixture claims land directly. Import it like a unified pre-titles save.
            // Build a real v6 fixture: that format has 17 technology flags.
            // Never feed the live v9 array into the old-format validator.
            var legacy=chapter.Capture();
            System.Array.Resize(ref legacy.Manor.Technologies,17);
            chapter=Chapter.Restore(legacy,6);
            grovePassed &= chapter.ClaimReward(1);
            yield return Shot("UnifiedFixture");
            grovePassed &= M.Unified && M.LandCount==9 && M.Gold==12;
            grovePassed &= CheckGroveVisuals("unified-fixture");
            grovePassed &= CheckFullGrove("unified");
            foreach(float scale in scales)
            {
                yield return GroveTargets(scale,true);
                yield return Citadels(true,scale);
            }
            yield return GroveConstruction();
            yield return GroveWorkTargets();
            Debug.Log($"[Fief:grove-review] pass={grovePassed} held={M.LandCount} plot19={M.Level(19)} plot22={M.SiteWorkers(22,0)}");
            Application.Quit(grovePassed?0:7);
        }
    }
}

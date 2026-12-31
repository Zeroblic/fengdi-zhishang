using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Inspection photos: crop a rendered frame around the actual placed model.
        // A tighter lens is used ONLY in this fixture, never for normal controls.
        IEnumerator TierPhoto(int site,bool accessory,string name)
        {
            const int width=620,height=484;
            var bounds=grove.ModelRect(site,accessory);
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            float pixels=Mathf.Min(width/(bounds.width*1.33f),height/(bounds.height*1.27f));
            pixels*=site==0 ? .8f : .91f;
            zoom=pixels*ManorStudy.ValeSpan/mapArea.width;
            MoveMap(-MapOffset(site)*zoom-bounds.center*pixels+new Vector2(0,site==0 ? -15 : -42));
            yield return null;
            yield return new WaitForEndOfFrame();
            int w=Mathf.RoundToInt(width*scale),h=Mathf.RoundToInt(height*scale);
            var photo=new Texture2D(w,h,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h),0,0);
            photo.Apply();
            File.WriteAllBytes(Path.Combine(evidence,name+".png"),photo.EncodeToPNG());
            Destroy(photo);
            ResetMap();
        }

        bool InspectTier(int grade)
        {
            string[] expected=grade switch
            {
                1=>new[]{"D01","D05","T03","T06","D03","D04","T13","T16"},
                2=>new[]{"T01","D05","T04","T07","T09","T11","T14","T17"},
                _=>new[]{"T02","T05","T08","T10","T12","T15","T18"}
            };
            var rendered=new HashSet<string>();
            bool ok=true;
            foreach(var r in grove.GetComponentsInChildren<MeshRenderer>())
            {
                var m=r.GetComponent<MeshFilter>().sharedMesh;
                if(!m || !m.name.StartsWith("Tripo ")) continue;
                string id=m.name.Substring(6);
                if(!id.StartsWith("T") && id!="D01" && id!="D05" && id!="D04" && id!="D03") continue;
                var tex=r.sharedMaterial.mainTexture as Texture2D;
                ok &= r.enabled && r.sharedMaterial.shader.isSupported && tex && tex.name==id+"_Color" &&
                    tex.format==TextureFormat.BC7 && tex.mipmapCount==13 && tex.width==4096 && tex.height==4096 &&
                    m.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32;
                rendered.Add(id);
            }
            ok &= rendered.SetEquals(expected) && CheckGroveVisuals("grade-"+grade);
            Debug.Log($"[Fief:tier-art] grade={grade} active={string.Join(",",rendered)} pass={ok}");
            return ok;
        }

        // Synthetic funding and frontier access isolate the UI and visual transitions.
        // All construction goes through Manor.Build. Neither saves nor rewards from
        // this fixture are accessible in an ordinary campaign.
        IEnumerator TiersReview()
        {
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Tap(797,616);
            if(cover || page!=Page.None || !InGrove) { Application.Quit(8); yield break; }

            bool ok=M.Level(0)==1 && M.Count(2)==1 && !M.CanBuild(0);
            M.Reward(0,520,220);
            M.Reclaim(District.At(District.East));
            ok &= M.Build(10,true) && M.Build(9,true) && M.Move(-1,0,4) && M.Move(-1,1,2) && M.Move(-1,1,3);
            foreach(int tech in new[]{Tech.Fields,Tech.Market,Tech.Camp,Tech.Scouts,Tech.Irrigation,Tech.Supply,Tech.Escort})
                ok &= M.Research(tech);
            holdPointer=true;
            string saved="";
            for(int grade=1;grade<=3;grade++)
            {
                if(grade>1)
                {
                    int goldBefore=M.Gold,price=M.Cost(0),population=M.Population;
                    int tech=M.UpgradeTech(0);
                    ZoomAt(mapArea.center,6);
                    FocusSite(0);
                    yield return null;
                    yield return Tap(Anchor(0).x,Anchor(0).y);
                    ok &= page==Page.Ledger;
                    yield return Shot("LedgerLocked"+grade);
                    yield return Tap(1047,641);
                    ok &= page==Page.Study && studyId==tech;
                    yield return Shot("Research"+grade);
                    yield return Tap(1244,602);
                    ok &= M.Researched(tech) && M.Gold==goldBefore && M.Count(2)==grade-1;
                    yield return Shot("Routes"+grade);
                    if(grade==2) yield return Tap(1244,607);
                    else yield return Tap(1340,730);
                    ok &= page==Page.Ledger;
                    yield return Shot("LedgerReady"+grade);
                    yield return Tap(1047,641);
                    yield return Shot("Promoted"+grade);
                    ok &= page==Page.None && M.Level(0)==grade && M.Gold==goldBefore-price &&
                        M.Population==population+1 && M.Count(2)==grade && M.Waiting(2)==(grade==2 ? 1 : 0);
                    Debug.Log($"[Fief:tier-keep] grade={grade} spent={goldBefore-M.Gold} nobles={M.Count(2)} waiting={M.Waiting(2)} housing={M.HousingUsed}/{M.HousingCap} pass={ok}");
                    if(grade==3)
                    {
                        yield return Tap(Anchor(0).x,Anchor(0).y);
                        yield return Shot("LedgerFull");
                        int unchanged=M.Gold;
                        yield return Tap(1047,641);
                        ok &= page==Page.Ledger && unchanged==M.Gold && M.Count(2)==3;
                        Show(Page.None);
                    }
                    foreach(int site in new[]{1,2,3,4,5,6,9,10}) ok &= M.Build(site);
                    ok &= M.Waiting(2)==0;
                }
                for(int i=1;i<=3;i++) ok &= M.BuildAideWing(i);
                ok &= M.Move(-1,2,1);
                location=new Vector2(8,95);
                noteTime=changedAt=-20;
                ResetMap();
                ZoomAt(mapArea.center,4);
                MoveMap(-MapOffset(1)*zoom+new Vector2(110,-102));
                yield return Shot("Village"+grade);
                ok &= InspectTier(grade) && M.MainWorkers(1)==grade;
                foreach(int site in new[]{0,1,2,3,4,5,9,10})
                {
                    zoom=8; FocusSite(site);
                    if(site==0) MoveMap(pan+new Vector2(-68,64));
                    if(site==4) MoveMap(pan+new Vector2(-94,-5));
                    yield return Shot($"Lot{site}-{grade}");
                    if(site<6) yield return TierPhoto(site,site==4,$"Detail{site}-{grade}");
                }
                yield return TierPhoto(1,true,"Detail6-"+grade);
                saves.Write(grade,chapter,manorName);
                saved=JsonUtility.ToJson(chapter.Capture());
            }
            for(int i=1;i<=3;i++)
            {
                chapter=saves.Read(i).Chapter;
                yield return null;
                yield return new WaitForEndOfFrame();
                ok &= InspectTier(i) && M.Level(0)==i && M.Count(2)==i;
            }
            ok &= saved==JsonUtility.ToJson(chapter.Capture());
            ok &= M.Demolish(9) && M.Demolish(10) && M.Build(9,false) && M.Build(10,false);
            yield return null;
            yield return new WaitForEndOfFrame();
            ok &= CheckGroveVisuals("rebuilt");
            for(int i=2;i<=Manor.MaxLevel;i++)
            {
                ok &= M.Build(9) && M.Build(10);
                yield return null;
                yield return new WaitForEndOfFrame();
                ok &= CheckGroveVisuals("outlying-homes-"+i);
                yield return TierPhoto(10,false,"EastHome"+i);
            }
            chapter=new Chapter();
            yield return null;
            yield return new WaitForEndOfFrame();
            ok &= M.Level(0)==1 && M.Count(2)==1 && CheckGroveVisuals("fresh") && CheckGroveAssets();
            Debug.Log("[Fief:tiers] pass="+ok);
            Application.Quit(ok?0:8);
        }
    }
}

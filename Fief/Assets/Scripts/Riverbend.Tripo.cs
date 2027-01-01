using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Fixed-view renders from the Tripo source models. Only the manor uses the
        // cleared landscape. The title, events and battles keep the original Valley.
        sealed class MapScenery
        {
            static Texture2D Load(string key) => Resources.Load<Texture2D>("Riverbend/"+key);
            public readonly Texture2D Ground=Load("Terrain/ValleyClean");
            public readonly Texture2D Keep=Load("Buildings/B01_Keep");
            public readonly Texture2D House=Load("Buildings/B02_Cottage");
            public readonly Texture2D Market=Load("Buildings/B03_MarketHall");
            public readonly Texture2D Observatory=Load("Buildings/B04_Observatory");
            public readonly Texture2D Barracks=Load("Buildings/B05_Barracks");
            public readonly Texture2D Shed=Load("Buildings/B06_FieldShed");
            public readonly Texture2D Tent=Load("Frontier/O01_RaiderTent");
            public readonly Texture2D Tower=Load("Frontier/O02_Watchtower");
            public readonly Texture2D Bridge=Load("Props/L01_StoneBridge");
            public readonly Texture2D Well=Load("Props/L02_Well");
            public readonly Texture2D Oak=Load("Props/L03_Oak");
            public readonly Texture2D Fir=Load("Props/L04_Fir");
            public Texture2D Soft, Rows;

            // Two small, shared coverage masks. No readback or CPU copy of the art.
            public static Texture2D Mask(int width,int height,System.Func<float,float,Color> sample)
            {
                var pixels=new Color32[width*height];
                for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                    pixels[y*width+x]=sample((x+.5f)/width,(y+.5f)/height);
                var mask=new Texture2D(width,height,TextureFormat.RGBA32,true) {
                    hideFlags=HideFlags.HideAndDontSave, wrapMode=TextureWrapMode.Clamp
                };
                mask.SetPixels32(pixels);
                mask.Apply(true,true);
                return mask;
            }
        }
        MapScenery scenery;
        bool checkedScenery;
        void LoadScenery()
        {
            if(checkedScenery) return;
            checkedScenery=true;
            var art=new MapScenery();
            if(!art.Ground || (!art.Keep && !art.House && !art.Market && !art.Observatory && !art.Barracks)) return;
            art.Soft=MapScenery.Mask(64,64,(u,v)=>{
                float x=2*u-1,y=2*v-1;
                return new Color(1,1,1,Mathf.SmoothStep(0,1,1-x*x-y*y));
            });
            art.Rows=MapScenery.Mask(256,128,(u,v)=>{
                float x=u-.5f,y=v-.5f;
                float a=x-.34f*y,b=y+.45f*x;
                float edge=Mathf.Min(.41f-Mathf.Abs(a),.38f-Mathf.Abs(b));
                float noise=Mathf.PerlinNoise(77*a+40,67*b+40);
                float soil=Mathf.PerlinNoise(10*a+20,9*b+20);
                float ridge=.64f+.10f*Mathf.Sin(a*155+soil)+.26f*noise+.16f*soil;
                return new Color(ridge,ridge,ridge,Mathf.Clamp01(35*edge+noise+soil-.82f));
            });
            scenery=art;
            relief=new ValleyRelief(art.Ground);
        }
        void OnDestroy()
        {
            if(scenery==null) return;
            relief?.Dispose();
            Destroy(scenery.Soft);
            Destroy(scenery.Rows);
        }

        // Keep the secondary plots on dry, reasonably flat pads on the new base.
        // All gameplay targets use MapOffset, including drag, hover and focus.
        Vector2 SitePoint(int site) => scenery==null ? points[site] : site switch
        {
            19 => new Vector2(538,164),
            20 => new Vector2(591,768),
            _ => points[site]
        };

        Vector2 artOrigin, artScale;
        Rect OnGround(float x,float y,float width,float height) =>
            R(artOrigin.x+x*artScale.x,artOrigin.y+y*artScale.y,width*artScale.x,height*artScale.y);
        void OnLandLine(float x,float y,float x2,float y2,Color tint,float width)
        {
            Line(artOrigin.x+x*artScale.x,artOrigin.y+y*artScale.y,
                artOrigin.x+x2*artScale.x,artOrigin.y+y2*artScale.y,tint,width*artScale.x);
        }
        void Soft(float x,float y,float w,float h,Color c) =>
            Pic(OnGround(x-w*.5f,y-h*.5f,w,h),scenery.Soft,c);

        // Place the contact patch, not the bottom of the transparent rectangle.
        // Keep the model aspect stable, even for tall roofs and slender towers.
        Rect Place(Texture2D model,float x,float y,float width,float maxHeight,Color tint)
        {
            if(!model) return default;
            float scale=Mathf.Min(width/model.width,maxHeight/model.height);
            float w=model.width*scale,h=model.height*scale;
            Rect bounds=R(x-.5f*w,y-.84f*h,w,h);
            Soft(x+.14f*w,y-.04f*w,1.48f*w,.43f*w,C(0x18170e,132));
            Soft(x,y,1.06f*w,.23f*w,C(0x14120d,149));
            Pic(OnGround(bounds.x,bounds.y,w,h),model,tint);
            return bounds;
        }

        // Incomplete sets can borrow a landmark from the original painting without
        // taking the rest of the layer, or an interactive site, out of service.
        void Original(float x,float y,float w,float h)
        {
            GUI.DrawTextureWithTexCoords(OnGround(x,y,w,h),valley,
                R(x/1672f,1-(y+h)/941f,w/1672f,h/941f));
        }
        void Pennant(float x,float y,float size,Color cloth)
        {
            OnLandLine(x,y+size,x,y-size*.65f,C(0x332112),1.2f);
            OnLandLine(x+.3f,y,x+.3f,y-size*.65f,C(0xd6ae6c),.5f);
            OnLandLine(x+.5f,y-size*.41f,x+size*.59f,y-size*.49f,cloth,size*.45f);
            OnLandLine(x+size*.51f,y-size*.49f,x+size,y-size*.33f,cloth,size*.35f);
            OnLandLine(x+1,y-size*.61f,x+size*.5f,y-size*.69f,C(0xffde89,175),.65f);
        }

        void PaintScenery()
        {
            // Map-space to local GUI coordinates is the inverse of the background
            // UV crop. Scenery never owns input; markers and cards remain on top.
            artScale=new Vector2(mapArea.width*zoom/1672f,mapArea.height*zoom/941f);
            // Keep the clip's origin at (0,0). IMGUI applies its offset before
            // rotating textured strokes, which would shift poles away from flags.
            artOrigin=mapArea.position+pan+mapArea.size*((1-zoom)*.5f);
            GUI.BeginClip(R(0,0,W,H));
            try
            {
                if(scenery.Bridge) Place(scenery.Bridge,656,518,76,38,Color.white);
                else Original(613,490,85,29);
                if(scenery.Fir)
                {
                    Grove(396,456);
                    Grove(521,469);
                    Grove(517,204);
                    Grove(1386,258);
                }
                for(int i=1;i<=District.Count;i++)
                {
                    District area=chapter.Region(i);
                    if(area.Lord) PaintTower(area);
                    else if(!M.Owns(i)) PaintCamp(area);
                }
                // Short dirt entrances terminate on the road already in the terrain.
                // No construction or traversal permissions are inferred from them.
                PathTo(773,414,777,427);
                PathTo(806,489,812,493);
                PathTo(837,506,856,507);
                PathTo(891,496,883,488);
                PathTo(884,467,887,487);
                if(M.Level(7)>0) PathTo(738,477,745,502);
                if(M.Level(8)>0) PathTo(807,555,849,552);
                if(M.Level(9)>0) PathTo(707,535,722,506);
                PaintKeep();
                if(scenery.Oak) Place(scenery.Oak,800,449,42,41,C(0xf1e8ba));
                else Original(773,418,60,39);
                if(scenery.Well) Place(scenery.Well,858,488,14,13,Color.white);
                else Original(853,478,12,12);
                for(int site=1;site<points.Length;site++)
                {
                    if(!M.OpenLand(site)) continue;
                    var p=SitePoint(site);
                    int level=M.Level(site);
                    if(level==0) continue;
                    if(Manor.HasAideWing(site)) PaintFacility(site,p,level);
                    else if(M.JobOf(site)==0) PaintField(site,p,level);
                    else PaintHouse(site,p,level);
                }
                if(M.Tents>0) Place(scenery.Tent,765,563,22,16,C(0xfff8d2));
            }
            finally
            {
                GUI.color=Color.white;
                GUI.EndClip();
            }
            Fill(R(0,0,W,mapArea.y),C(0x0b1d1c));
        }

        void PathTo(float x,float y,float endX,float endY)
        {
            OnLandLine(x,y,endX,endY,C(0x795431,100),5);
            OnLandLine(x,y,endX,endY,C(0xd4b68a,162),3.5f);
        }

        void PaintKeep()
        {
            if(!scenery.Keep) { Original(731,346,109,78); return; }
            // B01 is a single square donjon; reuse the longhouse behind it. The
            // decorative curtain wall has an entrance aligned with the village road.
            void Wall(float x,float y,float x2,float y2)
            {
                OnLandLine(x+1,y+1,x2+1,y2+1,C(0x291e0f,150),4);
                OnLandLine(x,y-1,x2,y2-1,C(0x655a45),4.5f);
                OnLandLine(x,y-3,x2,y2-3,C(0xb9a27a),2);
                OnLandLine(x,y-4,x2,y2-4,C(0xe0cc9f),.85f);
            }
            Soft(779,399,124,54,C(0xa88f68,220));
            Wall(734,403,742,381);
            Wall(823,410,816,388);
            Place(scenery.Barracks,794,396,62,39,C(0xf1e9d8));
            Rect tower=Place(scenery.Keep,761,398,54,48,Color.white);
            Pennant(tower.x+tower.width*.625f,tower.y+tower.height*.30f-15,15,C(0x942e24));
            Wall(734,403,767,416);
            Wall(781,417,823,410);
            Place(scenery.Keep,767,416,12,11,Color.white);
            Place(scenery.Keep,782,417,12,11,Color.white);
        }

        void Grove(float x,float y)
        {
            Place(scenery.Fir,x+7,y-2,10,22,C(0xd3d7ad));
            Place(scenery.Fir,x-5,y,13,25,C(0xe8e4ba));
            Place(scenery.Fir,x+2,y+5,11,19,C(0xdfdfc5));
        }
        void PaintHouse(int site,Vector2 p,int level)
        {
            if(!scenery.House)
            {
                if(site==5) Original(792,469,32,26);
                else if(site==6) Original(821,487,34,26);
                return;
            }
            float x=p.x+(site==5?-4:site==6?2:0),y=p.y+6;
            bool compact=site==5 || site==6;
            float span=(compact?27:33)+(level-1)*3;
            if(level==3)
                Place(scenery.House,x+span*.27f,y-3,span*.68f,25,C(0xcebfac));
            Place(scenery.House,x,y,span,span*.92f,site==6?C(0xe4d4c2):Color.white);
        }
        void PaintField(int site,Vector2 p,int level)
        {
            float w=site==4?96:site<10?58:75,h=w*.54f;
            float x=p.x+(site==4?10:0),y=p.y;
            Rect plot=OnGround(x-w*.5f,y-h*.5f,w,h);
            bool rich=M.FarmBonus(site)>0;
            Soft(x,y+1,w*1.17f,h*1.22f,C(0x4a4023,158));
            Pic(plot,scenery.Rows,rich?C(0x755336):C(0x96724a));
            float coverage=M.MainWorkers(site)/(float)M.Capacity(site);
            if(coverage>0)
            {
                plot.width*=coverage;
                GUI.color=Season=="冬"?C(0xcaa766):rich?C(0xaac455):C(0xd3b654);
                GUI.DrawTextureWithTexCoords(plot,scenery.Rows,R(0,0,coverage,1));
                GUI.color=Color.white;
            }
            if(level>=2) Place(scenery.Shed,x+w*.38f,y-.02f*h,19,15,Color.white);
            if(level>=3) OnLandLine(x-.25f*w,y+.13f*h,x+.42f*w,y+.44f*h,C(0x70888a),1.4f);
        }
        void PaintFacility(int site,Vector2 p,int level)
        {
            var model=site==1?scenery.Observatory:site==2?scenery.Barracks:scenery.Market;
            if(!model)
            {
                if(site==1) Original(840,371,38,33);
                else if(site==2) Original(856,449,65,31);
                else Original(868,480,39,28);
                return;
            }
            float width=(site==1?29:site==2?51:40)+(level-1)*4;
            float x=p.x+(site==3?4:0),y=p.y+(site==1?7:6);
            if(level>=3) Place(model,x+.34f*width,y-5,width*.57f,22,C(0xd8cbb6));
            Place(model,x,y,width,(site==1?32:28)+(level-1)*3,Color.white);
            if(M.AideLevel(site)>0)
                Place(scenery.Shed,x+width*.45f,y+2,12+M.AideLevel(site)*2,13,C(0xe8d1a8));
            // An assistant without a main worker does not put the building to work.
            int working=M.MainWorkers(site);
            for(int i=0;i<working;i++)
            {
                float lamp=x+(i-(level-1)*.5f)*6,yard=y-1.5f;
                Soft(lamp,yard,11,9,C(0xffac39,170));
                Soft(lamp,yard,4,3,C(0xffec9a));
            }
        }

        void PaintCamp(District area)
        {
            Vector2 p=SitePoint(area.Site);
            if(!scenery.Tent)
            {
                Original(p.x-33,p.y-47,66,61);
                return;
            }
            float x=p.x,y=p.y;
            Place(scenery.Tent,x-13,y-3,23,19,C(0xf2d7b2));
            if(area.Id==2) Place(scenery.Tent,x+12,y-12,19,14,C(0xe7c594));
            Place(scenery.Tent,x+12,y+4,19,16,C(0xd3bb9e));
            Soft(x,y-5,11,8,C(0xf28632,194));
            Soft(x,y-6,3,5,C(0xffd181));
        }
        // The tower does not sit on either construction pad. It remains after
        // conquest, with the local heraldry replaced by the manor's green flag.
        static readonly Vector2[] towerFeet={
            default, default, default, default,
            new(433,178),new(208,412),new(320,811),new(1406,781),new(1485,427),new(1425,190)
        };
        void PaintTower(District area)
        {
            Vector2 foot=towerFeet[area.Id];
            var tower=scenery.Tower ?? scenery.Keep;
            if(!tower) return;
            var body=Place(tower,foot.x,foot.y,38,40,Color.white);
            Pennant(body.center.x,body.y,11,M.Owns(area.Id)?C(0x235746):C(heraldry[area.Id]));
        }
    }
}

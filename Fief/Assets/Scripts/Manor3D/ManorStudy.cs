using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Fief
{
    // Shared by the independent studies and the main Riverbend scene.
    public sealed partial class ManorStudy : MonoBehaviour
    {
        public Object[] art;
        public Shader surface, hearth;
        public bool detailed;
        public Camera lens;
        TripoKit kit;
        Material wood, stone, red, foliage;
        RenderPipelineAsset oldPipeline;
        UniversalRenderPipelineAsset pipeline;
        readonly List<Material> made = new();
        readonly System.Random rng = new(417);
        float Pick(float a=0, float b=1) => a+(float)rng.NextDouble()*(b-a);
        static Color Dye(int rgb,int alpha=255) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)alpha);
        static readonly Color Ink=Dye(0x10211e,226), Type=Dye(0xfff3d6), Gold=Dye(0xe4bc74), Wine=Dye(0xb03326);
        static readonly Color Sun=Dye(0xffecd1), Slate=Dye(0x8497af), Moss=Dye(0x858d41);
        static Texture2D Tile(string id) => ManorAssets.Get<Texture2D>(id);
        Material Mat(string name, Color tint, string tile=null, int style=0)
        {
            var m=new Material(surface){name=name, color=tint};
            if(tile!=null) m.mainTexture=Tile(tile);
            m.SetFloat("_Style",style);
            made.Add(m);
            return m;
        }

        void Awake()
        {
            ManorAssets.Bind(art);
            foreach(Object item in art)
                if(item is Texture2D tex){tex.anisoLevel=4;tex.filterMode=FilterMode.Trilinear;}
            kit=new TripoKit(surface);
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            oldPipeline=QualitySettings.renderPipeline;
            pipeline=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            pipeline.shadowDistance=integrated?630:370;
            pipeline.mainLightShadowmapResolution=4096;
            pipeline.shadowNormalBias=.34f;
            pipeline.shadowDepthBias=.48f;
            pipeline.msaaSampleCount=4;
            QualitySettings.renderPipeline=pipeline;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Slate;
            lens.transform.rotation=Quaternion.Euler(Pitch,0,0);
            lens.orthographic=true;
            lens.nearClipPlane=1;
            lens.farClipPlane=integrated?720:420;
            var key=new GameObject("West • afternoon").AddComponent<Light>();
            key.transform.SetParent(transform);
            key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(43,56,0);
            key.color=Sun;
            key.intensity=1.13f;
            key.shadows=LightShadows.Hard;
            key.shadowStrength=.94f;
            RenderSettings.sun=key;
            RenderSettings.skybox=null;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Slate;
            RenderSettings.ambientEquatorColor=Dye(0x837a62);
            RenderSettings.ambientGroundColor=Dye(0x493926);
            lens.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=4;
            var profile=volume.profile;
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>();
            bloom.intensity.Override(.14f);bloom.threshold.Override(1.17f);
            profile.Add<Vignette>().intensity.Override(.19f);
            var grade=profile.Add<ColorAdjustments>();
            grade.saturation.Override(detailed ? -1 : -6);
            grade.contrast.Override(4);
            wood=Mat("Weathered oak",Dye(0xfad59f),"medieval_wood");
            if(detailed) wood.SetFloat("_Detail",6);
            stone=Mat("Limestone",new Color(2.19f,2.26f,2.48f),"stone_brick_wall_001");
            red=Mat("Madder",Wine);
            if(detailed) red.SetFloat("_Detail",2);
            foliage=Mat("Moor grass",Type,null,3);
            if(integrated) SurveyLand();
            Earth();
            Village();
            Wilderness();
            if(detailed){
                Riverside();
                MarketDay();
                Borders();
                GateDress();
            }
            if(detailed){
                foreach(var r in GetComponentsInChildren<MeshRenderer>()){
                    if(r.name=="Tripo D02" || r.name=="Tripo L03") r.sharedMaterial.SetFloat("_Detail",3);
                    if(r.name=="Tripo D06" || r.name=="Tripo L04") r.sharedMaterial.SetFloat("_Detail",4);
                }
            }
            if(integrated){
                PlaceVistas();
                Wildwood();
                if(detailed) DressGlade();
            }
            Stitch();
            if(!integrated) Focus(2);
        }
        void OnDestroy()
        {
            if (pipeline && QualitySettings.renderPipeline==pipeline) QualitySettings.renderPipeline=oldPipeline;
            if(keepLight) {keepLight.Release(); Destroy(keepLight);}
            if(valleyLight) {valleyLight.Release(); Destroy(valleyLight);}
            if(shadeMap) Destroy(shadeMap);
            if(sprays) Destroy(sprays);
            if(pipeline) Destroy(pipeline);
            if(body) Destroy(body);
            if(title) Destroy(title);
            foreach(var m in made) Destroy(m);
            foreach(var mesh in GetComponentsInChildren<MeshFilter>(true))
                if(mesh.sharedMesh && !mesh.sharedMesh.hideFlags.HasFlag(HideFlags.DontSave))
                    Destroy(mesh.sharedMesh);
            foreach(var pine in woods) pine.Release();
            kit?.Dispose();
            ManorAssets.Clear();
        }

        const float Pitch=36, Span=236;
        static readonly float Sine=Sin(Pitch*Deg2Rad);
        Vector2 centre;
        public float Zoom { get;private set; }
        public bool Hud {get;set;}=true;
        bool panning;
        Vector2 pointer;
        float Width => Min(Span,Span*lens.aspect*.5625f)/Zoom;
        public void Focus(int spot)
        {
            // Inspection presets are for this art study alone, not the strategy camera.
            Zoom=spot==1 ? 1f : spot==2 ? 1.73f : detailed && spot>=7 ? (spot==7 ? 5.55f : 7f) : 3.5f;
            centre=spot switch {
                1=>Vector2.zero, 3=>new(-15,36), 4=>new(8,-1),
                5=>new(-57,-9), 6=>new(35,-20),
                7 when detailed=>new(-19.75f,39.5f), 8 when detailed=>new(10.7f,-4.32f),
                9 when detailed=>new(-3,-14.2f), _=>new(-8,8)
            };
            Frame();
        }
        void Frame()
        {
            float w=Width,h=w/lens.aspect;
            lens.orthographicSize=h*.5f;
            float x=Max(0,120-w*.5f), z=Max(0,116-h*.5f/Sine);
            centre.x=Clamp(centre.x,-x,x);
            centre.y=Clamp(centre.y,-z,z);
            lens.transform.position=new Vector3(centre.x,2.7f,centre.y)-lens.transform.forward*186;
        }
        public void PanBy(Vector2 deltaPixels)
        {
            Vector2 delta=deltaPixels*(Width/Screen.width);
            centre+=new Vector2(delta.x,delta.y/Sine);
            Frame();
        }
        public void ScaleAt(Vector2 pixel,float next)
        {
            float old=Width;
            Zoom=Clamp(next,1,detailed?7:3.5f);
            float step=(old-Width)/Screen.width;
            centre+=new Vector2(pixel.x-Screen.width*.5f,(pixel.y-Screen.height*.5f)/Sine)*step;
            Frame();
        }
        void Update()
        {
            if(integrated) return;
            if(Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if(Input.GetKeyDown(KeyCode.H)) Hud=!Hud;
            if(Input.GetKeyDown(KeyCode.Home)) Focus(2);
            for(int i=1;i<=(detailed?9:6);i++) if(Input.GetKeyDown(KeyCode.Alpha0+i)) Focus(i);
            Vector2 p=Input.mousePosition;
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0) ScaleAt(p,Zoom*Pow(1.115f,wheel));
            if(Input.GetMouseButtonDown(0)) panning=!Hud || !Strip.Contains(new Vector2(p.x,Screen.height-p.y));
            if(!Input.GetMouseButton(0)) panning=false;
            if(panning && !Input.GetMouseButtonDown(0))
            {
                PanBy(pointer-p);
            }
            pointer=p;
            Frame();
        }
        Font body,title;
        readonly string[] stops={"全景","河湾","主堡","井院","石桥","农田"};
        Rect Strip=>new Rect(Screen.width*.5f-Min(336,Screen.width*.49f),Screen.height-65,Min(672,Screen.width*.98f),47);
        void OnGUI()
        {
            if(integrated || !Hud) return;
            if(!body) {
                body=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},16);
                title=Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","SimSun","Microsoft YaHei"},25);
            }
            void Panel(Rect r, Color c) {
                GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            var text=new GUIStyle{alignment=TextAnchor.MiddleCenter,font=body,fontSize=15};
            text.normal.textColor=Type;
            var name=new GUIStyle(text){font=title,fontSize=25};
            Panel(new Rect(22,21,224,50),Ink);
            Panel(new Rect(22,21,3,50),Gold);
            GUI.Label(new Rect(30,20,118,50),"河湾庄园",name);
            text.normal.textColor=Gold;
            GUI.Label(new Rect(146,21,95,50),detailed ? "3D  精制" : "3D  样区",text);
            var strip=Strip;Panel(strip,Ink);
            float w=strip.width/7.5f;
            for(int i=0;i<6;i++){
                Rect r=new Rect(strip.x+4+w*i,strip.y+4,w-2,strip.height-8);
                bool hot=r.Contains(Event.current.mousePosition);
                if(hot) Panel(r,Gold);
                text.normal.textColor=hot?Ink:Type;
                if(GUI.Button(r,(i+1)+"  "+stops[i],text)) Focus(i+1);
            }
            text.normal.textColor=Gold;
            GUI.Label(new Rect(strip.x+6*w,strip.y,strip.width-6*w,strip.height),Zoom.ToString("0.00")+" ×",text);
            if(Screen.width>820) {
                float hintWidth=detailed?514:382;
                var hint=new Rect(Screen.width-hintWidth-23,22,hintWidth,38);
                Panel(hint,Ink);text.normal.textColor=Type;text.fontSize=14;
                GUI.Label(hint,detailed?"滚轮 1–7 倍    拖动平移    7–9 细看    H 隐藏界面    Esc 退出":"滚轮缩放    拖动平移    H 隐藏界面    Esc 退出",text);
            }
        }
    }
}

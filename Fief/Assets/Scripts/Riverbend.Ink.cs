using System;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        Font display, body;
        GUIStyle text;
        Texture2D fade, shade;
        static Color C(int hex, int alpha=255) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)alpha);
        static readonly Color ink=C(0x132422), deep=C(0x0d1a1a), gold=C(0xe5bf78), brass=C(0xa98953),
            ivory=C(0xfff4da), muted=C(0xb9c5b9), mint=C(0x9fdbb3), coral=C(0xffab87), rule=C(0xa78654,135);
        const TextAnchor Left=TextAnchor.MiddleLeft, Center=TextAnchor.MiddleCenter, Right=TextAnchor.MiddleRight;
        static Rect R(float x,float y,float w,float h) => new Rect(x,y,w,h);
        static Rect In(Rect r,float edge) => R(r.x+edge,r.y+edge,r.width-2*edge,r.height-2*edge);
        void InitInk()
        {
            body = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Noto Sans CJK SC","Arial"},24);
            display = Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","SimSun","Microsoft YaHei","Noto Serif CJK SC"},54);
            fade = new Texture2D(256,1,TextureFormat.RGBA32,false);
            shade = new Texture2D(1,256,TextureFormat.RGBA32,false);
            for (int i=0;i<256;i++)
            {
                float a=1-Mathf.SmoothStep(0,1,i/255f);
                fade.SetPixel(i,0,new Color(1,1,1,a));
                shade.SetPixel(0,i,new Color(1,1,1,a));
            }
            fade.wrapMode = shade.wrapMode = TextureWrapMode.Clamp;
            fade.Apply(); shade.Apply();
        }
        void Pic(Rect r, Texture t, Color tint)
        {
            if (Event.current.type!=EventType.Repaint || t==null) return;
            GUI.color=tint; GUI.DrawTexture(r,t); GUI.color=Color.white;
        }
        void Fill(Rect r, Color color) => Pic(r, Texture2D.whiteTexture, color);
        void Stroke(Rect r, Color col, float w=1.3f)
        {
            Fill(R(r.x,r.y,r.width,w),col); Fill(R(r.x,r.yMax-w,r.width,w),col);
            Fill(R(r.x,r.y,w,r.height),col); Fill(R(r.xMax-w,r.y,w,r.height),col);
        }
        void Line(float x,float y,float x2,float y2,Color c,float width=2)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var old=GUI.matrix;
            // Rotate in design coordinates first. RotateAroundPivot uses screen coordinates
            // and otherwise scatters the marks when the player is not exactly 1600x900.
            GUI.matrix=old * Matrix4x4.TRS(new Vector3(x,y),Quaternion.Euler(0,0,Mathf.Atan2(y2-y,x2-x)*Mathf.Rad2Deg),Vector3.one);
            Fill(R(0,-width/2,Vector2.Distance(new Vector2(x,y),new Vector2(x2,y2)),width),c);
            GUI.matrix=old;
        }
        void Jewel(float x,float y,float size,Color col,bool hollow=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var old=GUI.matrix;
            GUI.matrix=old * Matrix4x4.TRS(new Vector3(x,y),Quaternion.Euler(0,0,45),Vector3.one);
            Rect r=R(-size/2,-size/2,size,size);
            if (hollow) Stroke(r,col,1.6f); else Fill(r,col);
            GUI.matrix=old;
        }
        void Label(Rect r,string s,int size,Color c,TextAnchor align=Left,bool title=false,bool shadow=false)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(s))return;
            text ??= new GUIStyle { wordWrap=true, clipping=TextClipping.Clip, richText=false };
            text.font=title ? display : body;
            text.fontSize=size; text.alignment=align;
            if(shadow)
            {
                text.normal.textColor=C(0x050e0d,200);
                GUI.Label(R(r.x+1.5f,r.y+2,r.width,r.height),s,text);
            }
            text.normal.textColor=c;
            GUI.Label(r,s,text);
        }
        void Bar(float x,float y,float w,float progress, Color col)
        {
            Fill(R(x,y,w,5),C(0x051210)); Fill(R(x,y,w*Mathf.Clamp01(progress),5),col);
        }
        void Divide(float x,float y,float w)
        {
            Fill(R(x,y,w,1.4f),rule);
            Jewel(x+w/2,y,8,ink); Jewel(x+w/2,y,4,gold);
        }
        void Panel(Rect r)
        {
            Fill(R(r.x+3,r.y+8,r.width,r.height),C(0x000000,70));
            Fill(r,C(0x101e1d,251));
            Pic(R(r.x,r.y+r.height*.45f,r.width,r.height*.55f),shade,C(0x253f36,118));
            Stroke(r,brass,2); Stroke(In(r,6),rule,1);
            for (int i=0;i<4;i++)
            {
                int dx=i%2==0 ? 1:-1,dy=i<2 ? 1:-1;
                float x=dx==1?r.x:r.xMax,y=dy==1?r.y:r.yMax;
                Line(x+dx*2,y+dy*20,x+dx*20,y+dy*2,gold,1.6f);
                Jewel(x+dx*7,y+dy*7,5,gold);
            }
        }
        bool Over(Rect r) => !block && r.Contains(mouse);
        bool Hit(Rect r,string tip="",bool enabled=true)
        {
            if (!Over(r)) return false;
            if (tip.Length>0) tooltip=tip;
            if (!enabled) return false;
            if (pointerUsed) return false;
            var e=Event.current;
            if((e.type==EventType.MouseDown && e.button==0) || reviewClick)
            {
                pointerUsed=true;
                if(!reviewClick)e.Use();
                return true;
            }
            return false;
        }
        bool Button(Rect r,string s,bool hot=false,bool enabled=true,string tip="",int size=20,float textOffsetX=0)
        {
            bool over=enabled && Over(r);
            Color rim=enabled ? (hot || over ? C(0xf1d598) : brass) : C(0x48554d);
            Fill(r,!enabled?C(0x22302c): hot ? (over ? C(0xf4d89a):C(0xdcb776)) :
                (over?C(0x385348):C(0x1e3531)));
            Stroke(r,rim,1.4f);
            if(hot && enabled)
            {
                Stroke(In(r,4),C(0x73512e,130),1.2f);
                if(r.width>=190) { Jewel(r.x+16,r.center.y,6,ink); Jewel(r.xMax-16,r.center.y,6,ink); }
            }
            Rect textRect=In(r,1); textRect.x+=textOffsetX; Label(textRect,s,size,!enabled?C(0x92a296):hot?deep:over?gold:ivory,Center);
            return Hit(r,tip,enabled);
        }
        bool X(float x,float y)
        {
            Rect box=R(x,y,42,42);
            Color c=Over(box)?ivory:gold;
            Line(x+13,y+13,x+29,y+29,c,2);Line(x+13,y+29,x+29,y+13,c,2);
            return Hit(box,"关闭   Esc");
        }
        void Head(Rect r,string title,string tag)
        {
            Panel(r);
            Label(R(r.x+34,r.y+20,r.width-100,23),tag,16,gold);
            Label(R(r.x+33,r.y+43,r.width-95,49),title,36,ivory,Left,true);
            Divide(r.x+32,r.y+103,r.width-64);
            if (!(page==Page.Battle && chapter.DefenseFight && drillStep<0) && X(r.xMax-61,r.y+22)) Close();
        }
        void Tip()
        {
            text.font=body;
            text.fontSize=17;
            var content=new GUIContent(tooltip);
            float width=Mathf.Clamp(text.CalcSize(content).x+32,125,505);
            float height=Mathf.Max(48,text.CalcHeight(content,width-16)+24);
            Rect r=R(Mathf.Clamp(mouse.x+16,10,W-width-8),mouse.y+height+32>H ? mouse.y-height-14 : mouse.y+24,width,height);
            Fill(r,C(0x071512,248)); Stroke(r,brass);
            Label(In(r,8),tooltip,17,ivory,Center);
        }
        // Hand-set interface marks, drawn at the same scale as the labels.
        void Icon(int i,float x,float y,float k,Color c)
        {
            if(Event.current.type!=EventType.Repaint)return;
            void L(float a,float b,float u,float v,float w=2) => Line(x+a*k,y+b*k,x+u*k,y+v*k,c,w*k);
            switch(i)
            {
                case 0: // wheat
                    L(-9,13,8,-9); L(7,-8,12,-15,3);
                    for(int n=0;n<3;n++) { L(4-n*4,-5+n*5,4-n*4,-12+n*5,3); L(6-n*4,-3+n*5,13-n*4,-5+n*5,3); }
                    break;
                case 1:
                    for(int j=0;j<16;j++){ float a=j*Mathf.PI/8,b=(j+1)*Mathf.PI/8; L(12*Mathf.Cos(a),12*Mathf.Sin(a),12*Mathf.Cos(b),12*Mathf.Sin(b),2.8f); }
                    Jewel(x,y,9*k,c,true);break;
                case 2:
                    L(0,-16,0,16);L(-14,0,14,0);Jewel(x,y,13*k,c,true);Jewel(x,y,6*k,c);break;
                case 3:
                    L(-11,-11,0,-14); L(0,-14,11,-11);L(-11,-11,-9,5);L(11,-11,9,5);L(-9,5,0,14);L(9,5,0,14);
                    L(0,-8,0,7);L(-6,-3,6,-3);break;
                case 4:
                    Jewel(x,y-7*k,9*k,c);L(-8,10,-6,3,3);L(-6,3,0,0,3);L(0,0,6,3,3);L(6,3,8,10,3);
                    L(-14,8,-13,1);L(-13,1,-9,-1);L(14,8,13,1);L(13,1,9,-1);
                    Jewel(x-11*k,y-6*k,5*k,c); Jewel(x+11*k,y-6*k,5*k,c);break;
                case 5:
                    L(-14,0,0,-12); L(0,-12,14,0);L(-10,-2,-10,11);L(-10,11,10,11);L(10,11,10,-2);L(0,10,0,2,5);break;
                case 6:
                    L(-12,8,12,8);L(-9,7,-11,-7,4);L(9,7,11,-7,4);L(-9,0,9,0,4);L(0,0,0,-12,6);
                    L(-14,-9,-8,-9,3);L(8,-9,14,-9,3);L(-5,-12,5,-12,3);L(-6,4,6,4,3);break;
                case 8: // 木锤：长柄、横头和锤面
                    L(-11,12,5,-5,5); L(-2,-12,12,2,8);
                    L(7,2,13,-4,3); L(-7,-8,0,-15,3);break;
                default:
                    L(0,-13,0,14,3);L(-10,-8,7,-8,3);L(-10,1,7,1,3);
                    L(-10,-8,-10,1);L(7,-8,12,-4);L(12,-4,7,1);break;
            }
        }
        void Crest(float x,float y,float k)
        {
            for (int i=0;i<2;i++)
            {
                float h=(i==0?26:23)*k;
                Color col=i==0?gold:C(0x813e32);
                Fill(R(x-h,y-h,2*h,1.8f*h),col);
                for(int j=0;j<12;j++)
                {
                    float b=h*(1-j/12f);
                    Fill(R(x-b,y+h*(.78f+j*.055f),2*b,.06f*h+1),col);
                }
            }
            Icon(6,x,y-1*k,1.42f*k,ivory);
            Jewel(x,y+21*k,4*k,gold);
        }
    }
}

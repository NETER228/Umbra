using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Umbra
{
    internal static class Theme
    {
        public const int Bg=0x101115,Card=0x1b1c22,Soft=0x22242c,Stroke=0x32343b;
        public const int Text=0xf5f5f7,Sub=0xaaadb7,Dim=0x858995,Accent=0xff925c,Dark=0x281309;
        public static Color ColorOf(int n,int a=255)=>Color.FromArgb(a,(n>>16)&255,(n>>8)&255,n&255);
        public static GraphicsPath Round(RectangleF r,float k){
            var p=new GraphicsPath();
            k=Math.Min(Math.Min(r.Height,r.Width)*.5f,k);
            if(k<.1f){p.AddRectangle(r);return p;}
            float d=2*k;
            p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure();return p;
        }
    }
    internal sealed class TypeBook : IDisposable
    {
        readonly Dictionary<int,Font> faces=new Dictionary<int,Font>();
        public Font Get(float size,int weight=0) {
            int k=(int)(size*10)*10+weight;
            if(!faces.TryGetValue(k,out var f)){
                f=new Font(weight==1?"Segoe UI Semibold":"Segoe UI",size,weight>=2?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                faces.Add(k,f);
            }
            return f;
        }
        public void Dispose(){foreach(var f in faces.Values)f.Dispose();faces.Clear();}
    }
    internal sealed class Canvas
    {
        public readonly Graphics G;
        readonly TypeBook fonts;
        public Canvas(Graphics g,TypeBook faces,float zoom) {
            fonts=faces;G=g;
            g.PageUnit=GraphicsUnit.Pixel;
            g.ScaleTransform(zoom,zoom);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
        }
        public void Box(RectangleF r,int c,float radius=0,int alpha=255){
            using(var b=new SolidBrush(Theme.ColorOf(c,alpha))) {
                if(radius<=0)G.FillRectangle(b,r);else using(var p=Theme.Round(r,radius))G.FillPath(b,p);
            }
        }
        public void Stroke(RectangleF r,int c,float radius=0,float width=1,int alpha=255){
            using(var p=Theme.Round(r,radius))using(var pen=new Pen(Theme.ColorOf(c,alpha),width))G.DrawPath(pen,p);
        }
        public void Grad(RectangleF r,int a,int b,float radius=0,int fromAlpha=255,int toAlpha=255,bool vertical=true){
            using(var path=Theme.Round(r,radius))
            using(var brush=new LinearGradientBrush(r,Theme.ColorOf(a,fromAlpha),Theme.ColorOf(b,toAlpha),vertical?90:0))G.FillPath(brush,path);
        }
        public void Dot(float x,float y,float radius,int color,int alpha=255) {
            using(var b=new SolidBrush(Theme.ColorOf(color,alpha)))G.FillEllipse(b,x-radius,y-radius,radius*2,radius*2);
        }
        public void Edge(float x1,float y1,float x2,float y2,int color,float thick=1,int alpha=255){
            using(var pen=new Pen(Theme.ColorOf(color,alpha),thick)){
                pen.StartCap=pen.EndCap=LineCap.Round;G.DrawLine(pen,x1,y1,x2,y2);
            }
        }
        public void Label(string text,RectangleF r,float px,int color=Theme.Text,int weight=0,int align=0,bool wrap=false) {
            using(var b=new SolidBrush(Theme.ColorOf(color)))
            using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()){
                fmt.Alignment=align==1?StringAlignment.Center:(align==2?StringAlignment.Far:StringAlignment.Near);
                fmt.LineAlignment=wrap?StringAlignment.Near:StringAlignment.Center;
                fmt.Trimming=StringTrimming.EllipsisCharacter;
                fmt.FormatFlags=wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap;
                G.DrawString(text,fonts.Get(px,weight),b,r,fmt);
            }
        }
        // The small D3D surface already matches the physical preview size.
        // Blit it one-to-one, keeping high-quality resampling for thumbnails.
        public void NativeFrame(Bitmap bmp,Rectangle bounds,float radius) {
            var state=G.Save();
            G.ResetTransform();
            using(var path=Theme.Round(bounds,radius))G.SetClip(path,CombineMode.Intersect);
            G.InterpolationMode=InterpolationMode.NearestNeighbor;
            G.CompositingMode=CompositingMode.SourceCopy;
            G.PixelOffsetMode=PixelOffsetMode.Half;
            G.DrawImageUnscaled(bmp,bounds.Location);
            G.Restore(state);
        }
        public void Picture(Image img,RectangleF r,float radius) {
            var state=G.Save();
            using(var p=Theme.Round(r,radius)){
                G.SetClip(p,CombineMode.Intersect);
                float factor=Math.Max(r.Width/img.Width,r.Height/img.Height);
                G.DrawImage(img,r.X+(r.Width-img.Width*factor)/2,r.Y+(r.Height-img.Height*factor)/2,img.Width*factor,img.Height*factor);
            }
            G.Restore(state);
        }
        public void Symbol(string id,float x,float y,float size,int color,bool filled=false,float width=1.75f) {
            var s=G.Save();
            G.TranslateTransform(x-size*.5f,y-size*.5f);G.ScaleTransform(size/24f,size/24f);
            using(var pen=new Pen(Theme.ColorOf(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
            using(var brush=new SolidBrush(Theme.ColorOf(color))){
                void L(float a,float b,float c,float d)=>G.DrawLine(pen,a,b,c,d);
                void RoundBox(float a,float b,float w,float h,float rad){
                    using(var p=Theme.Round(new RectangleF(a,b,w,h),rad)){if(filled)G.FillPath(brush,p);else G.DrawPath(pen,p);}
                }
                switch(id){
                    case "logo":
                        G.TranslateTransform(12,12);G.RotateTransform(-21);pen.Width=1.95f;
                        G.DrawEllipse(pen,-8.25f,-8.25f,16.5f,16.5f);
                        using(var path=new GraphicsPath()){
                            path.AddBezier(-13,-1, -6,3,7,3,13,-1);
                            path.AddBezier(13,-1,10,6,-9,7,-13,-1);
                            G.FillPath(brush,path);
                        }
                        G.FillEllipse(brush,5,-9.6f,3.3f,3.3f);
                        break;
                    case "people":
                        G.DrawEllipse(pen,4,3.8f,7.5f,7.5f);G.DrawArc(pen,1,14,13.7f,12,180,180);
                        G.DrawArc(pen,12,4.1f,7.2f,7.2f,-90,182);G.DrawArc(pen,10,14,12,12,-88,88);break;
                    case "left":L(15,5,8,12);L(8,12,15,19);break;
                    case "right":L(9,5,16,12);L(16,12,9,19);break;
                    case "plus":L(4,12,20,12);L(12,4,12,20);break;
                    case "trash":L(3,6,21,6);L(8,3,16,3);L(6,7,7,21);L(7,21,17,21);L(17,21,18,7);L(10,10,10,17);L(14,10,14,17);break;
                    case "mouse":RoundBox(5,2,14,20,7);L(12,6,12,10);break;
                    case "tiles":for(int i=0;i<4;i++)RoundBox(3+i%2*10,3+i/2*10,7.3f,7.3f,1.55f);break;
                    case "tune":
                        L(3,6,7,6);L(12,6,21,6);L(3,12,13,12);L(18,12,21,12);L(3,18,5,18);L(10,18,21,18);
                        G.DrawEllipse(pen,7,4,4,4);G.DrawEllipse(pen,13,10,4,4);G.DrawEllipse(pen,5,16,4,4);break;
                    case "screen":RoundBox(2,3,20,14,2);L(12,17,12,21);L(7.5f,21,16.5f,21);break;
                    case "heart":
                        using(var p=new GraphicsPath()){
                            p.AddBezier(12,6,7,-1,0,5,2.7f,11.3f);
                            p.AddBezier(2.7f,11.3f,4.2f,15.2f,8.5f,18.3f,12,21);
                            p.AddBezier(12,21,15.5f,18.3f,19.8f,15.2f,21.3f,11.3f);
                            p.AddBezier(21.3f,11.3f,24,5,17,-1,12,6);
                            p.CloseFigure();if(filled)G.FillPath(brush,p);else G.DrawPath(pen,p);
                        }break;
                    case "expand":
                        L(4,4,10,4);L(4,4,4,10);L(20,4,14,4);L(20,4,20,10);
                        L(4,20,10,20);L(4,20,4,14);L(20,20,14,20);L(20,20,20,14);break;
                    case "pause":G.FillRectangle(brush,5,4,4.8f,16);G.FillRectangle(brush,14,4,4.8f,16);break;
                    case "play":G.FillPolygon(brush,new[]{new PointF(6,3),new PointF(21,12),new PointF(6,21)});break;
                    case "stop":RoundBox(5,5,14,14,2);break;
                    case "check":pen.Width=2.45f;L(4.5f,12.5f,10,18);L(10,18,20,6);break;
                    case "cross":L(5,5,19,19);L(19,5,5,19);break;
                    case "dash":L(4,12,20,12);break;
                    case "spark":G.FillPolygon(brush,new[]{new PointF(9,3),new PointF(11,10),new PointF(18,12),new PointF(11,14),new PointF(9,21),new PointF(7,14),new PointF(0,12),new PointF(7,10)});L(18,3,18,8);L(15.5f,5.5f,20.5f,5.5f);break;
                    case "sun":G.DrawEllipse(pen,7,7,10,10);for(int i=0;i<8;i++){double a=i*Math.PI/4;float dx=(float)Math.Sin(a),dy=(float)Math.Cos(a);L(12+dx*8,12+dy*8,12+dx*10,12+dy*10);}break;
                    case "arrow":L(4,12,20,12);L(13,5,20,12);L(13,19,20,12);break;
                    case "clock":G.DrawEllipse(pen,2,2,20,20);L(12,6,12,12);L(12,12,16,14);break;
                    case "reset":G.DrawArc(pen,4,4,16,16,-111,285);L(4,8,4,3);L(4,8,9,8);break;
                    case "dots":for(int i=0;i<3;i++)G.FillEllipse(brush,4+i*7,10,3,3);break;
                }
            }
            G.Restore(s);
        }
        public void Toggle(float x,float y,bool on,bool enabled=true,bool hot=false) {
            int c=on?(hot?0xffac79:Theme.Accent):(hot?0x5c5e68:0x41434d);
            Box(new RectangleF(x,y,40,22),enabled?c:0x282932,11);
            Dot(x+(on?29:11),y+11,8,!enabled?0x53545c:(on?Theme.Dark:0xe9e9ee));
        }
    }
}

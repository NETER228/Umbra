using System;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Texture=Umbra.GraphicsDevice.Texture;

namespace Umbra
{
    // A small 2-channel mask generated only when a person arrives.
    internal static class Lettering
    {
        public static Texture Create(GraphicsDevice gpu,Cue cue,bool mono){
            const int w=896,h=224;
            var bytes=new byte[w*h*4];
            using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(bmp))
                using(var sub=new Font(mono?"Consolas":"Segoe UI Semibold",59,GraphicsUnit.Pixel))
                using(var layout=(StringFormat)StringFormat.GenericTypographic.Clone()){
                    g.Clear(Color.Black);g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                    layout.Alignment=StringAlignment.Center;layout.LineAlignment=StringAlignment.Center;
                    layout.FormatFlags=StringFormatFlags.NoWrap;
                    layout.Trimming=StringTrimming.EllipsisCharacter;
                    string face=mono?"Consolas":"Segoe UI";
                    float size;
                    using(var baseFont=new Font(face,117,FontStyle.Bold,GraphicsUnit.Pixel))
                        size=117*Math.Min(1,856/Math.Max(1,g.MeasureString(cue.Name,baseFont,2048,layout).Width));
                    using(var title=new Font(face,Math.Max(80,size),FontStyle.Bold,GraphicsUnit.Pixel))
                        g.DrawString(cue.Name,title,Brushes.Red,new RectangleF(8,0,w-16,140),layout);
                    g.DrawString(cue.Subtext,sub,Brushes.Lime,new RectangleF(6,140,w-12,76),layout);
                }
                var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);}finally{bmp.UnlockBits(bits);}
            }
            return gpu.Data(w,h,bytes,false,true,true);
        }
    }
}

using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using Texture=Umbra.GraphicsDevice.Texture;

namespace Umbra
{
    internal sealed class Painter : IDisposable
    {
        public readonly GraphicsDevice Gpu;
        readonly Texture random,empty;
        Texture rays,labelA,labelB,weather;
        Cue cueA,cueB;
        bool monoA,monoB;
        Texture Letters(Cue cue,bool mono){
            if(cue==null)return null;
            if(cueA==cue&&monoA==mono)return labelA;
            if(cueB==cue&&monoB==mono)return labelB;
            var tex=Lettering.Create(Gpu,cue,mono);
            labelB?.Dispose();labelB=labelA;cueB=cueA;monoB=monoA;
            labelA=tex;cueA=cue;monoA=mono;
            return tex;
        }
        readonly List<KeyValuePair<string,Texture>> layers=new List<KeyValuePair<string,Texture>>();
        readonly List<Texture> buffers=new List<Texture>();
        readonly HashSet<string> resources;
        public Painter(bool warp=false) {
            Gpu=new GraphicsDevice(warp);
            resources=new HashSet<string>(typeof(Painter).Assembly.GetManifestResourceNames());
            byte[] data=new byte[256*256*4];
            var rng=new Random(710070);
            rng.NextBytes(data);
            random=Gpu.Data(256,256,data);
            empty=Gpu.Data(1,1,new byte[]{128,128,0,0});
        }
        public string[] Names=> resources.Where(s=>!s.Contains(".") && s!="vs" && s!="AppIcon" && s!="Halation" && s!="Composite" && s!="Video").OrderBy(s=>s).ToArray();
        Texture Buffer(int w,int h,Texture exclude=null) {
            var b=buffers.Find(s=>s!=exclude&&s.W==w && s.H==h);
            if(b!=null)buffers.Remove(b);
            else {
                if(buffers.Count>=4) { int i=buffers.FindIndex(t=>t!=exclude);buffers[i].Dispose();buffers.RemoveAt(i); }
                b=Gpu.Target(w,h,IntPtr.Zero,true);
            }
            buffers.Add(b);
            return b;
        }
        public void Trim(string keep=null) {
            foreach(var pair in layers.ToArray())if(pair.Key!=keep&&!(keep=="Loft"&&pair.Key=="Loft.P")){pair.Value.Dispose();layers.Remove(pair);}
            foreach(var buffer in buffers)buffer.Dispose();
            buffers.Clear();if(keep!="Bloom")Gpu.TrimMesh();
        }
        Texture Background(string name,float[] data) {
            if(name=="Nimbus"||name=="Storm"||name=="Beacons"){
                // Adjacent noise slices are packed into RG, so sampling the
                // volume needs one filtered texture lookup per octave.
                if(weather==null){
                    var volume=new byte[256*256*4];
                    new Random(4217).NextBytes(volume);
                    for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                        volume[4*(x+y*256)+1]=volume[4*(((x+37)&255)+((y+17)&255)*256)];
                    weather=Gpu.Data(256,256,volume);
                }
                return weather;
            }
            if(name=="Bloom")return Gpu.Fabric((int)(data[0]*1.18),(int)(data[1]*1.18),data,9);
            if(name=="Horizon" && rays==null)rays=Gpu.Data(Optics.Width,Optics.Height,Optics.Table(),true);
            if(!resources.Contains(name+".bake") && name!="Ink"&&name!="Vesper"&&name!="Loft")return null;
            int baseWidth=name=="Ink"?2112:name=="Horizon"?2560:(name=="Vesper"||name=="Loft")?2304:1920;
            if(name=="Loft"&&data[3]<1.24f)name="Loft.P";
            float expand=name=="Horizon"?1:Math.Max(1f,(float)Math.Ceiling(data[3]*8f)/16f);
            int w=(int)(baseWidth*expand),h=baseWidth*9/16;
            data[192]=expand;
            int idx=layers.FindIndex(l=>l.Key==name&&l.Value.W==w);
            if(idx>=0){
                var layer=layers[idx]; layers.RemoveAt(idx);layers.Add(layer);return layer.Value;
            }
            if(layers.Count>=2){layers[0].Value.Dispose();layers.RemoveAt(0);}
            Texture background;
            if(name=="Ink")background=InkWash.Create(Gpu,w);
            else if(name=="Vesper"||name=="Loft"||name=="Loft.P")background=PanelArt.Create(Gpu,w,name);
            else {
                background=Gpu.Target(w,h,IntPtr.Zero,true);
                var p=Simple(w,h);p[192]=expand;
                Gpu.Draw(background,name+".bake",p,random,empty,null,rays);
                Gpu.Mips(background);
            }
            layers.Add(new KeyValuePair<string,Texture>(name,background));
            return background;
        }
        public static float[] Simple(int w,int h,float time=0,int palette=0) {
            var data=new Motion((float)w/h,time).Values;
            data[0]=w;data[1]=h;data[2]=time;data[3]=(float)w/h;
            data[8]=palette;data[9]=1;return data;
        }
        // Heights and motion envelopes follow the named events in Art/Signal.hlsli.
        // Compare the entire path, so the name never dodges back
        // and forth as it moves. Keep signs tied to fixed scenery inside that scenery.
        static readonly float[] LabelY={.232f,.26f,.152f,.158f,.237f,.259f,.155f,.125f,.177f,.201f,
            .297f,.225f,.225f,-.264f,.219f,.082f,.107f,.17f,.117f,-.016f};
        internal static float CueX(int id,float aspect,PointF[] icons,float radius) {
            float margin=id==6?.282f:id==11||id==12?.269f:.217f;
            float x=Math.Min(.32f*aspect,Math.Max(0,aspect*.5f-margin));
            if(id==5)x=-x;
            if(id==13)x*=.41f;
            if(id==18)x=Math.Min(.222f,x);
            if(id>=LabelY.Length||id==14||id==16||id==19||icons==null||icons.Length==0)return x;
            float pad=Math.Min(.08f,radius*.48f);
            float dx=(id==6?.265f:id==0?.194f:.159f)+pad;
            float dy=(id==8?.15f:id==11||id==12||id==17?.126f:id==6?.087f:.059f)+pad;
            float offset=id==11||id==12?-.055f:0;
            float best=x,score=float.MaxValue;
            for(int i=0;i<6;i++){
                float anchor=x*(i<3?1:-1)*(1-.24f*(i%3));
                float overlap=0;
                foreach(var point in icons){
                    float ax=Math.Abs(point.X-(anchor+offset)),ay=Math.Abs(point.Y-LabelY[id]);
                    if(ax<dx&&ay<dy)overlap+=1+(1-ax/dx)*(1-ay/dy);
                }
                if(overlap==0)return anchor;
                if(overlap<score){score=overlap;best=anchor;}
            }
            return best;
        }
        static readonly int[] Order={1,5,7,8,3,2,6,9,10,4};
        public void Draw(Texture dest,string name,float[] data,IconField field=null,Cue cue=null,float age=0) {
            var output=dest;
            var bright=data[9];
            int stack=(int)data[209];
            float single=data[196];
            bool post=single>0||stack!=0||cue!=null;
            if(post){
                data[9]=1;
                dest=Buffer(dest.W,dest.H);
            }
            data[0]=dest.W;data[1]=dest.H;data[3]=(float)dest.W/dest.H;
            data[10]=field!=null&&field.Count>0?1:0;data[11]=field?.Radius??.11f;
            if(name=="Horizon" && dest.H>=130) {
                var buffer=Buffer(dest.W,dest.H,dest);
                data[9]=1;
                Gpu.Draw(buffer,name,data,random,field?.Map??empty,Background(name,data),rays);
                data[9]=post?1:bright;
                Gpu.Mips(buffer);
                Gpu.Draw(dest,"Halation",data,random,empty,buffer,null);
            } else Gpu.Draw(dest,name,data,random,field?.Map??empty,Background(name,data),rays);
            if(post){
                if(stack!=0){
                    foreach(int k in Order){
                        int flag=1<<(k-1);
                        if((stack&flag)==0)continue;
                        data[196]=k;stack&=~flag;
                        if(stack==0)break;
                        var next=Buffer(dest.W,dest.H,dest);
                        data[199]=0;
                        Gpu.Draw(next,"Composite",data,random,field?.Map??empty,dest,null);
                        dest=next;
                    }
                }
                data[9]=bright;
                data[198]=Scene.Index(name);
                data[199]=cue==null?0:1;
                data[200]=age;
                data[201]=(float)Cue.Duration;
                data[202]=cue?.Kind==Service.Discord?1:0;
                data[203]=cue==null?0:CueX((int)data[198],data[3],field?.Centres,data[11]);
                Gpu.Draw(output,"Composite",data,random,field?.Map??empty,dest,null,Letters(cue,name=="Glyph"||name=="Radar"));
                data[196]=single;
            }
        }
        public Bitmap Image(string name,int w,int h,float time=4.5f,int palette=0,IconField field=null,Options cfg=null,Cue cue=null,float age=0,int effect=0,int stack=0) {
            using(var target=Gpu.Target(w,h,IntPtr.Zero)) {
                var p=Simple(w,h,time,palette);
                if(name=="Horizon")cfg?.ApplyHorizon(p);
                p[196]=effect;p[197]=1;p[209]=stack;
                Draw(target,name,p,field,cue,age);
                return Gpu.Snapshot(target);
            }
        }
        public void Dispose(){
            Trim();weather?.Dispose();labelA?.Dispose();labelB?.Dispose();rays?.Dispose();empty?.Dispose();random?.Dispose();Gpu.Dispose();
        }
    }
}

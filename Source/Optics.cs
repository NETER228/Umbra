using System;
using System.Threading.Tasks;
namespace Umbra
{
    internal static class Optics
    {
        public const int Width=1536, Height=320;
        // Solve for inverse radius u in units of GM/c^2 along Schwarzschild null
        // geodesics: u'' = 3u^2 - u. Initial direction lives at large radius.
        // Texel RGB = successive intersections at phi, phi+pi, phi+2pi.
        // A = exit angle. The sample density peaks at the critical impact.
        public static float[] Table() {
            var lut=new float[Width*Height*4];
            Parallel.For(0,Width,new ParallelOptions {MaxDegreeOfParallelism=3}, x=>{
                double t=(x/(Width-1.0)-.30)/.255;
                double b=3*Math.Sqrt(3)*Math.Max(.0005,1+t*Math.Abs(t));
                double u=0,v=1/b;
                const int N=(Height-1)*2;
                double h=Math.PI/N, end=0;
                for(int n=0;n<6*N;n++) {
                    if((n&1)==0 && n<=3*N) {
                        int k=n/N, y=(n%N)/2;
                        if(k<3)lut[(y*Width+x)*4+k]=(float)u;
                        if(y==0&&k>0)lut[((Height-1)*Width+x)*4+k-1]=(float)u;
                    }
                    if(u>=.5){if(n>=3*N)break;u=.5;continue;}
                    double a=u*(3*u-1);
                    double u1=u+h*v*.5,v1=v+h*a*.5,b1=u1*(3*u1-1);
                    double u2=u+h*v1*.5,v2=v+h*b1*.5,b2=u2*(3*u2-1);
                    double u3=u+h*v2,v3=v+h*b2,b3=u3*(3*u3-1);
                    double du=h*(v+2*v1+2*v2+v3)/6;
                    v+=h*(a+2*b1+2*b2+b3)/6;u+=du;
                    if(u<=0){end=h*(n+1-u/du);break;}
                    if(u>=.5)u=.5;
                }
                for(int y=0;y<Height;y++)lut[(y*Width+x)*4+3]=(float)end;
            });
            return lut;
        }
    }
}

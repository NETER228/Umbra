// Screen units are fractions of the viewport height. Y points upwards.
cbuffer Params : register(b0) {
    float4 frame;  // render size, seconds, aspect
    float4 hand;   // XY position, presence, pointer speed
    float4 tune;   // palette, brightness, icons active, active icon radius
    float4 phase;  // input direction XY, scene seed, time delta
    float4 wakes[8];  // XY, age, strength
    float4 bodies[16];
    float4 motions[16];
    float4 extras[20];
};
Texture2D<float4> randomTex : register(t0);
Texture2D<float4> desktopTex : register(t1);
Texture2D<float4> backgroundTex : register(t2);
Texture2D<float4> lensTex : register(t3);
Texture2D<float4> detailsTex : register(t4);
SamplerState repeatSamp : register(s0);
SamplerState borderSamp : register(s1);
#define T frame.z
#define A frame.w
#define PX (1.0/frame.y)
#define PI 3.14159265359
#define TWO_PI 6.28318530718
#define PALETTE tune.x
float sq(float a){return a*a;}
float dot2(float2 a){return dot(a,a);}
float2 rot(float2 p, float a) {float s,c;sincos(a,s,c);return float2(p.x*c-p.y*s,p.x*s+p.y*c);}
float2 unitv(float a){float s,c;sincos(a,s,c);return float2(c,s);}
float2 pos(float2 uv){return (uv-.5)*float2(A,-1);}
float2 uvFor(float2 p){return p*float2(1/A,-1)+.5;}
float bell(float x){return exp2(-x*x);}
float cut(float x,float edge) {return 1-smoothstep(-edge,edge,x);}
float boxDist(float2 p,float2 b){float2 q=abs(p)-b;return length(max(q,0))+min(0,max(q.x,q.y));}
float segDist(float2 p,float2 a,float2 b){float2 e=b-a,v=p-a;return length(v-e*saturate(dot(v,e)/max(1e-8,dot(e,e))));}
float hash(float n){n=frac(n*.1031); n*=n+33.33;return frac(n*(n+n));}
float hash2(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float2 hash22(float2 p) {
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);return frac((q.xx+q.yz)*q.zy);
}
float4 rnd4(float2 p){return randomTex.SampleLevel(repeatSamp,(p+.5)/256,0);}
float noise(float2 p) {
    float2 i=floor(p),f=frac(p); return rnd4(i+f*f*(3-2*f)).x;
}
float2 noise2(float2 p) {
    float2 i=floor(p),f=frac(p); return rnd4(i+f*f*(3-2*f)).yz;
}
float2 octave(float2 p){return float2(.8*p.x+.6*p.y,-.6*p.x+.8*p.y)*2.045+17.71;}
float fbm(float2 p){
    float s=.53*noise(p);p=octave(p);s+=.265*noise(p);p=octave(p);
    s+=.13*noise(p);p=octave(p);s+=.075*noise(p);return s;
}
float fine(float2 p) {
    float s=0,w=.492;
    [unroll]for(int i=0;i<8;i++){s+=w*noise(p);p=octave(p);w*=.512;}
    return s;
}
float4 field(float2 uv){
    float4 v=desktopTex.SampleLevel(borderSamp,uv,0);
    return float4((v.rg-128./255.)*2,v.ba)*tune.z;
}
float3 choose(float3 a,float3 b,float3 c){return PALETTE<.5?a:(PALETTE<1.5?b:c);}
float3 gradient3(float x,float3 a,float3 b,float3 c){return lerp(lerp(a,b,saturate(2*x)),c,saturate(2*x-1));}
float aa(float d){return 1-smoothstep(-PX,PX,d);}
float starGrid(float2 p,float density,float chance,float radius,float seed){
    float2 id=floor(p*density+seed), local=frac(p*density+seed)-.5;
    float4 r=rnd4(id);
    float2 v=local-(r.xy-.5)*.81;
    float f=length(v)/(max(.006,radius*(.4+r.w)));
    return step(1-chance,r.z)*(bell(f)+.091*bell(f*.28))*(.36+.64*r.w);
}
float2 ripples(float2 p,float speed,float freq){
    float2 q=0;
    [unroll] for(int k=0;k<8;k++){
        float4 w=wakes[k];float2 d=p-w.xy;float r=length(d)+.0001;
        float delta=r-w.z*speed;
        q+=d/r*(sin(delta*freq)*bell(delta*25)*w.w/(1+w.z*3.1));
    }
    return q;
}

// Light refracted through two crossing wave trains. Use surface coordinates so
// the moving highlights remain attached to the submerged geometry.
float poolLight(float2 p,float t){
    float2 q=p;
    q+=.29*sin(float2(2.4,2.7)*q.yx+t*float2(.37,-.43));
    q+=.17*cos(3.6*q.yx+float2(-.65,.21)*t);
    q+=.093*sin(6.6*q.yx+.67*t);
    float2 cell=abs(sin(q+float2(.32,-.17)*t));
    float path=min(cell.x,cell.y);
    return .57*bell(path*11)+.24*bell(path*4)+.47*bell(length(cell)*6);
}
// A broad key, thin strip lights and a warm bounce below the horizon.
float3 studioReflection(float3 ray,float roughness){
    float3 key=normalize(float3(-.5,.75,.41));
    float3 fill=normalize(float3(.82,.15,.41));
    float soft=1/(.045+roughness*.22);
    float panel=bell((1.-dot(key,ray))*soft);
    float strip=bell((dot(ray,float3(.51,.81,-.31))-.4)*soft*2.7)*saturate(ray.x+.31);
    float bounce=bell((ray.y+.48)*6.)*saturate(.58-.49*ray.x);
    return float3(.78,.89,1.)*(panel+strip*.77)+float3(1.,.79,.61)*bounce*.33+
        float3(.37,.63,.94)*.37*bell((1.-dot(fill,ray))*soft*.72);
}

// Twisted, corrugated shells. U walks around the rim, V runs down each fold.
// Computed in world units, then projected after the two camera rotations.
struct Fold {
    float4 clip:SV_Position;
    float3 n:TEXCOORD0;
    float4 data:TEXCOORD1;
    float3 world:TEXCOORD2;
};
// Non-uniform scroll crossing an S-shaped saddle. Each control pair gives
// the outer edge and the inner edge. Both sets are animated in 3D below.
static const float4 ridge[]={
    float4(-.18,-.89,-.22,-.85),float4(-.32,-.61,-.23,-.52),
    float4(-.414,-.335,-.35,-.502),float4(-.473,-.130,-.62,-.331),
    float4(-.45,.035,-.492,-.183),float4(-.298,.228,-.255,-.071),
    float4(-.146,.212,-.154,-.148),float4(-.015,.332,-.156,-.279),
    float4(.161,.417,-.090,-.51),float4(.312,.347,-.033,-.68),
    float4(.386,.185,.022,-.79),float4(.333,.018,.063,-.79),
    float4(.235,-.130,.069,-.68),float4(.075,-.224,-.055,-.59),
    float4(-.010,-.306,-.071,-.42),float4(.069,-.296,-.059,-.445),
    float4(.262,-.082,.182,-.516),float4(.444,-.002,.274,-.434),
    float4(.566,-.094,.376,-.366),float4(.585,-.252,.314,-.415),
    float4(.408,-.412,.178,-.479),float4(.32,-.69,.184,-.66),
    float4(.26,-.97,.25,-.88)
};
float4 segment(float u){
    float z=saturate(u)*19.995;
    int i=(int)z;float t=frac(z),s=1.-t;
    float4 a=ridge[i],b=ridge[i+1],c=ridge[i+2],d=ridge[i+3];
    return (a*s*s*s+b*(4.-6.*t*t+3.*t*t*t)+c*(4.-6.*s*s+3.*s*s*s)+d*t*t*t)/6.;
}
float3 pleat(float u,float v,float l){
    float layer=l/8.;
    float t=T*.21;
    float4 edges=segment(u);
    float h=layer*layer*(1.12-.12*layer);
    float s=h+.254*v;
    float2 xy=lerp(edges.xy,edges.zw,s);
    float apex=bell((u-.48)*8.);
    float back=smoothstep(.57,.74,u);
    xy+=float2(-.234,.116)*apex*sin(h*PI);
    xy.x-=.076*sin(s*PI)*smoothstep(.31,.43,u)*(1.-back);
    float bend=bell((u-.24)*14.);
    xy+=float2(-.116,.056)*bend*sin(h*PI);
    xy+=float2(.053,.073)*bell((u-.365)*9.)*sin(h*PI);
    xy.y+=.038*bell((u-.68)*13.)*sin(h*PI);
    xy.x+=.109*bell((u-.313)*16.)*sin(h*PI);
    xy.y-=.066*bell((u-.512)*13.)*smoothstep(.37,.69,h);
    xy.x+=.056*bell((u-.539)*21.)*smoothstep(.37,.69,h);
    float3 rim=float3(xy,.256-.55*layer+.036*cos(14*u+layer*.66)+back*.149-.31*(1.-smoothstep(.34,.716,u))*layer);
    rim.x+=.029*sin(22*u+4.4*s+t)*(.39+.61*s);
    rim.y+=.018*sin(27*u+s*2.-t*.71);
    float3 p=rim;
    p.xy+=sin(v*PI)*float2(.055*sin(28*u+3*s+t*.14),.033*sin(u*24.3+s*.8));
    p.xy=lerp(p.xy,float2(.14*cos(16*u),-.78),v*v);
    p.z+=.222*v;
    float mid=bell(p.x*3.94);
    p.x-=.113*mid*bell((p.y+.185)*6.8);
    p.x+=.057*mid*bell((p.y-.068)*7.);
    p.y+=.061*bell((p.x-.051)*5.)*bell((p.y+.347)*7.);
    p.xz=rot(p.xz,-.055*sin(.143*T)-hand.x*hand.z*.19);
    p.yz=rot(p.yz,.031*cos(.18*T)+hand.y*hand.z*.14);
    return p;
}
Fold weave(uint id:SV_VertexID,uint layer:SV_InstanceID){
    Fold o;
    uint row=(uint)extras[7].x+1;
    float u=float(id%row)/extras[7].x;
    float v=float(id/row)/extras[7].y;
    float3 p=pleat(u,v,layer);
    float3 tangent=pleat(u+.00031,v,layer)-p;
    float3 down=pleat(u,v+.0007,layer)-p;
    float3 n=normalize(cross(tangent,down));
    float size=min(1.,A/1.26);
    float perspective=1.+p.z*.078;
    float2 projected=p.xy*size+float2(0,-.006);
    o.clip=float4(projected*float2(2./A,2.),(.52+.44*p.z)*perspective,perspective);
    o.n=n;
    o.data=float4(u,v,float(layer),0);
    o.world=p;
    return o;
}
float4 shade(Fold o):SV_Target {
    float3 n=normalize(o.n);
    float3 pos=o.world;
    float3 view=normalize(float3(-pos.xy*.078,-1));
    float side=dot(n,view);
    n*=sign(side);
    float3 key=normalize(float3(-.72,.87,-.24));
    float3 fill=normalize(float3(.64,.36,-.18));
    float v=o.data.y,l=o.data.z;
    float rim=1-saturate(abs(side));
    float diffuse=saturate(dot(n,key)*.77+.39);
    float spec=pow(saturate(dot(n,normalize(view+key))),12.);
    float scatter=saturate(dot(n,fill)*.52+.46);
    float fold=exp2(-v*5.);
    float amount=.04+.48*diffuse+.15*scatter+.21*fold+.093*rim;
    amount+=.24*spec+.067*sin(1.38+pos.y*6.-l*.57);
    amount*=.71+.29*fold;
    amount+=.116-.546*pos.x+.22*pos.y+.14*fold;
    amount+=.26*bell((o.data.x-.206)*16.)*fold+.041*cos(32.*o.data.x+T*.11);
    float3 deep=choose(float3(.002,.011,.251),float3(.004,.012,.12),float3(.15,.024,.37));
    float3 body=choose(float3(.01,.271,.895),float3(.038,.19,.88),float3(.52,.21,.9));
    float3 bright=choose(float3(.33,.75,1.),float3(.104,.52,1.),float3(.93,.59,1.));
    float3 pale=choose(float3(.95,.95,1.),float3(.48,.84,1.),float3(1.,.92,1.));
    float3 color=gradient3(saturate(amount*1.23-.12),deep,body,bright);
    color=lerp(color,pale,saturate((amount-.75)*2.51));
    color=lerp(color,pale,.28*rim*rim+.25*pow(rim,8.));
    color+=.11*bright*bell((v-.018)*31);
    color*=1.-.23*saturate(v*3);
    color+=bright*.29*exp2(-v*5.)*bell((o.data.x-.39)*17.);
    color+=.31*float3(.88,.93,1.)*bell((o.data.x-.753)*27.)*bell((v-.09)*13.);
    color+=.27*float3(.78,.87,1.)*pow(saturate(1.-abs(n.y-.15)),11.)*fold;
    color+=float3(.073,.021,.063)*rim*rim;
    float edge=1-smoothstep(.001,.002+max(.001,fwidth(v)),v);
    float3 env=studioReflection(reflect(-view,n),.66);
    float sheen=pow(saturate(dot(n,normalize(view+fill))),39);
    float core=saturate(v*2.5);
    color*=.93-.16*core+.095*diffuse;
    color+=env*bright*(.21+.21*rim)+sheen*pale*.22;
    color+=pale*fold*.073*bell((abs(side)-.35)*9);
    // A broad highlight runs along the fold, like grazing light on satin.
    float3 thread=normalize(cross(n,float3(.071,.973,.219))+.00001);
    float3 halfLight=normalize(view+key);
    float satin=bell(dot(thread,halfLight)*6.7)*saturate(dot(n,halfLight));
    float nap=noise(float2(o.data.x*136.,v*529.));
    color*=.81+.17*diffuse+.083*nap;
    color+=pale*satin*(.18+.31*rim)*(.71+.49*nap);
    color+=body*(.17+.13*fold)*bell((n.y+.24)*4.);
    color=lerp(color,pale,edge*.58);
    return float4(color,o.clip.z);
}

float3 surface(float2 p){return backgroundTex.SampleLevel(borderSamp,uvFor(p),0).rgb;}
float shine(float2 p,float r){
    p/=r;
    float2 d=abs(p);
    return bell(length(p)*1.6)+.55*bell(min(d.x,d.y)*4.)*bell(max(d.x,d.y)*.45)+.11*bell(length(p)*.31);
}
float3 flakes(float2 p,float cells,float seed,float k,int style){
    float2 wind=float2(.032*sin(T*.24+seed),-.036*k);
    float2 q=(p-T*float2(.011,wind.y)-float2(wind.x,0))*cells+seed;
    if(style==5)q=(p+float2(.017*cos(T*.54+seed+p.y*7.),.023*sin(T*.67+seed+p.x*4.)))*cells+seed;
    float2 cell=floor(q);float4 n=rnd4(cell);
    float pulse=.5+.5*sin(n.x*63+T*(1.5+n.w));
    float2 d=frac(q)-.5-(n.yz-.5)*(style==5?.34:.53);
    float r=length(d);float sz=(.013+.019*n.x)*k;
    if(style==5){
        float light=(bell(r/(sz*.87))*1.5+.39*bell(r/(sz*2.83))+.08*bell(r/(sz*5.2)))*(1.-smoothstep(.19,.317,r));
        return light*pulse*float3(.88,1,.25+n.z*.38)*step(.68,n.w);
    }
    if(style==7)return (.41+.55*n.z)*(.8*cut(r-sz,.011+k*.01)+.33*bell(r/(sz*2.3)))*(1.-smoothstep(.16,.23,r))*float3(.95,.97,1);
    return shine(rot(d,T*.7+n.x*40),sz*1.38)*(1.-smoothstep(.173,.231,r))*pulse*lerp(float3(.45,.97,1),float3(1,.72,.92),n.x)*step(.58,n.w);
}
float3 paneDrop(float2 p,float k,float seed){
    float2 cell=p*float2(23,9)*k+seed;
    cell.y+=rnd4(float2(floor(cell.x),seed)).w*9.+T*.29;
    float4 h=rnd4(floor(cell));
    float t=T*(.56+.25*h.w)+h.z*50.;
    float2 q=frac(cell)-.5;
    q.x+=.22*(h.y-.5)+.07*sin(8*q.y+h.x*55.);
    q.y+=.21*sin(t+.72*sin(t));
    float tail=q.y;
    q.y*=2.38;
    float r=(.064+.13*h.x)*(.75+.25*cos(t));
    float lens=1.-smoothstep(.85,1.,length(q)/r);
    float2 tiny=float2(q.x,frac(tail*14)-.5);
    float bead=bell(length(tiny*float2(1,6))/.039)*smoothstep(.0,.08,tail)*(1.-smoothstep(.09,.24,tail));
    return float3(q*lens+tiny*bead,lens*.18+bell((length(q-float2(.024,-.025))-r*.76)/.023)*lens*.86+bead*.39)*step(.17,h.w);
}
float3 effect(float3 col,float2 p,float2 uv){
    int fx=(int)extras[5].x;
    float power=extras[5].y;
    float4 desk=field(uv);
    float2 local=p-hand.xy;
    float m=hand.z;
    float3 result=col;
    [branch]if(fx==1||fx==5||fx==7){
        float2 s=p-.043*desk.xy-.043*local*m*bell(length(local)*6)*8;
        float3 mist=flakes(s,13,16.,.84,fx)+flakes(s,8,7.3,1.3,fx)+flakes(s,4.7,92.4,1.9,fx);
        result=col+mist*(1-.79*desk.w);
    }else if(fx==2){
        float3 r=paneDrop(p,1,7)+.62*paneDrop(p,2.4,32.4);
        r*=1.-saturate(desk.w+.92*m*bell(length(local)*8.));
        result=surface(p-r.xy*.21)+r.z*float3(.45,.51,.57)-length(r.xy)*.54;
    }else if(fx==3){
        float2 prev=hand.xy;
        float3 light=0;
        [unroll]for(int k=0;k<8;k++){
            float4 w=wakes[k];float2 d=p-w.xy;
            float age=w.z;
            float2 v=unitv(12*k+3*age);
            d+=age*v*.053;
            float3 color=.6+.4*cos(float3(0,4,2)+T*.8+age*4.);
            float a=w.w*bell(age*1.79);
            light+=color*a*(shine(rot(d,age*3.),.006)+.24*bell(length(d)*43.));
            light+=color*.74*a*shine(d+.022*age*v.yx,.0034);
        }
        result+=light*(1-.8*desk.w)+m*float3(.7,.93,1.)*shine(local,.006);
    }else if(fx==4){
        float scanRow=floor(uv.y*93.);
        float tape=bell((frac(uv.y-T*.117)-.5)*39);
        float twitch=hash2(float2(scanRow,floor(T*18)))-.5;
        float2 x=p+float2((.0009+tape*.044)*twitch,0);
        float shift=.0021+.0041*hand.z*bell(length(local)*7)+tape*.0038;
        result=float3(surface(x+float2(shift,0)).r,surface(x).g,surface(x-float2(shift,0)).b);
        float bars=cos(uv.y*frame.y*PI);
        result=result*(.94+.079*bars-.46*dot2(uv-.5))+.04+.08*tape+.065*(hash2(floor(uv*frame.xy)+floor(T*18))-.5);
    }else if(fx==6){
        float2 c=p-hand.xy*m*.35;
        float angle=atan2(c.y,c.x);
        float2 d=(c*.19+.007*unitv(T))*length(c)*.081;
        result=float3(surface(p-1.6*d).r,col.g,surface(p+1.6*d).b);
        float a=angle*3.+T*.83+length(c)*8;
        result+=(.5+.5*cos(a+float3(2.,4.,0.)))*.13*smoothstep(.19,.93,length(c));
    }else if(fx==8){
        float2 s=rot(p,-.47);
        [unroll]for(int i=0;i<4;i++){
            float t=T*.29+i*.25,epoch=floor(t),z=frac(t);
            float2 h=float2((1.-2.*z)*.74*A,.61*(hash(44*epoch+7*i+34.)-.5));
            float2 d=s-h;
            float tail=bell(d.y/(.00134+PX*.67))*step(0,d.x)*exp2(-17*d.x);
            result+=(shine(d,.0038)+tail*.92+bell(d.y*146)*bell((d.x-.035)*17)*.13)*float3(.64,.77,1.);
        }
    }else if(fx==9){
        float2 d=p-lerp(float2(.38*cos(T*.39),.225*sin(T*.58)),hand.xy,m);
        float r=length(d);
        result=lerp(col,surface(p-d*.4),cut(r-.132,PX));
        result+=.83*bell((r-.132)*494)+.16*bell((r-.127)*110);
        result*=.78+.22*cut(r-.143,.042);
    }else{
        float count=max(48,170-power*76);
        float2 cell=floor(p*count);
        float3 tex=surface((cell+.5)/count);
        float dither=.25*(2*fmod(abs(cell.x+cell.y),2)+fmod(abs(cell.x),2));
        result=floor(tex*8.+dither)/8.;
        result*=.94+.06*smoothstep(.0,.18,frac(p.y*count));
    }
    return lerp(col,result,min(1.38,power));
}

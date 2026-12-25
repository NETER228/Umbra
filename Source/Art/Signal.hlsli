// Each scene gives the arrival its own position, motion, typography and shape.
// Mask red = name, green = service and status. Everything else is analytic.
float3 typeAt(float3 bg,float2 q,float width,float3 name,float3 sub){
    float2 uv=q/float2(width,-width*.25)+.5;
    float2 ink=detailsTex.SampleLevel(borderSamp,uv,clamp(log2(896.*PX/width),0.,4.)).rg;
    ink*=step(max(abs(uv.x-.5),abs(uv.y-.5)),.5);
    return lerp(lerp(bg,name,ink.r),sub,ink.g);
}
float3 luminous(float3 bg,float2 q,float3 tone){
    float shade=bell(length(q*float2(6.7,17.5)));
    float2 uv=q/float2(.297,-.07425)+.5;
    float2 shadow=detailsTex.SampleLevel(borderSamp,uv,5.24).rg;
    shadow*=step(max(abs(uv.x-.5),abs(uv.y-.5)),.5);
    bg*=1.-saturate(.64*shade+1.12*(shadow.r+shadow.g))*.89;
    bg+=.047*shade*tone;
    return typeAt(bg,q,.297,lerp(tone,1,.75),lerp(tone,1,.31));
}
float3 lamp(float3 c,float d,float3 tint){
    return c+(cut(d-.0011,PX)*.86+.33*bell(d/.004)+.15*bell(d/.013))*tint;
}
float triSide(float2 a,float2 b,float2 p){
    return dot(float2(a.y-b.y,b.x-a.x),p-a);
}
float tri(float2 a,float2 b,float2 c,float2 p){
    float ab=triSide(a,b,p),bc=triSide(b,c,p),ca=triSide(c,a,p);
    return step(0,ab*bc)*step(0,ab*ca);
}
float3 arrival(float3 col,float2 p,float2 uv){
    int id=(int)extras[5].z;
    float age=extras[6].x,life=extras[6].y;
    float fade=smoothstep(.04,.67,age)*(1.-smoothstep(life-1.6,life,age));
    float show=smoothstep(.5,1.36,age);
    float3 c=col;
    float3 ice=float3(.39,.8,1.);
    float3 gold=float3(1.,.61,.23);
    float3 tint=choose(gold,ice,float3(.91,.42,1));
    float3 pale=float3(1,.95,.8);
    float x=extras[6].w;
    float2 q=p-float2(x,.266);
    float pulse=.5+.5*cos(age*3.86);
    [branch]if(id==0){
        // Skim the accretion disk and leave a brief luminous trail.
        float t=1.-smoothstep(.0,1.72,age);
        float2 h=float2(x-.134,.273)+float2(.52,.38)*t+float2(.042,.018)*float2(sin(age*.51),cos(age*.51));
        float2 v=rot(p-h,-.53);v.y-=.22*v.x*v.x;
        float len=.08+.21*t+.017*sin(age*1.56);
        float width=.001+.025*max(0.,v.x);
        float streak=(bell(v.y/width)*.74+bell(v.y/(5*width))*.21)*step(0,v.x)*exp2(-v.x*3./len);
        float nova=shine(v,.008+.005*pulse)+.29*bell(length(v)*21);
        float ring=abs(length(v)-frac(age*.46)*.095);
        c+=tint*(streak+nova*1.8+bell(ring*640)*.31*(1.-frac(age*.46)));
        float edge=max(0.,A*.5-.16);
        float2 tag=float2(clamp(h.x+.142,-edge,edge),h.y-.041);
        c=lerp(c,luminous(c,p-tag,tint),show);
    }else if(id==1){
        // Seven linked points emerge above the mountain ridge.
        q=p-float2(x,.323);
        float2 nodes[7]={float2(-.21,-.019),float2(-.145,.052),float2(-.053,.034),float2(.011,.078),float2(.09,.005),float2(.153,.036),float2(.208,-.008)};
        [unroll]for(int i=0;i<7;i++){
            float s=saturate(age*4.-i*.63);
            if(i>0)c+=ice*.64*cut(segDist(q,nodes[i-1],lerp(nodes[i-1],nodes[i],s))-.00073,PX);
            c+=lerp(ice,1,.4)*shine(q-nodes[i],.005+.002*sin(T*2.+i))*s*1.6;
        }
        c=lerp(c,luminous(c,q+float2(0,.063),ice),show);
    }else if(id==2){
        float3 neon=choose(float3(1,.17,.57),float3(.08,.99,.97),gold);
        q=p-float2(x,.152+(1.-show)*.21);
        q=rot(q,.04*sin(age*3.)*exp2(-age*.56));
        float wires=abs(abs(q.x)-.111);
        c*=1.-cut(wires-.002,PX)*step(.063,q.y)*.91;
        float rect=boxDist(q,float2(.155,.052))-.011;
        c=lerp(c,float3(.049,.024,.094),aa(rect));
        c=lamp(c,abs(rect+.008),neon);
        c=lamp(c,abs(rect+.014),ice*.48);
        c+=neon*cut(abs(q.y)-.055,PX)*bell(q.y*13)*bell(q.x*6)*.18;
        c=typeAt(c,q,.29,lerp(neon,1,.78),lerp(neon,1,.38));
    }else if(id==3){
        q=p-float2(x,.186+.012*sin(age));
        float2 pond=q-float2(0,.087);
        float r=length(pond),ang=atan2(pond.y,pond.x);
        float ring=frac(3.*r-age*.32);
        c+=ice*bell((ring-.45)*45)*bell(r*4.)*.52;
        [unroll]for(int i=0;i<2;i++){
            float a=ang+.19*age+.36*i;
            a=(frac(a*1.27+.5)-.5)*.7854;
            float2 d=r*unitv(a)/(.25+.75*show);
            float petal=length((d-float2(.037-i*.013,0))/float2(.037-i*.011,.015));
            c=lerp(c,lerp(float3(1,.41,.58),pale,saturate(.91-petal*.5+.32*i)),cut(petal-1,.073));
        }
        c=lerp(c,gold,aa(r-.013));
        c=lerp(c,luminous(c,q+float2(0,.028),float3(1,.65,.76)),show);
    }else if(id==4){
        q=p-float2(x,.237);
        float y=.081+.038*sin(12*q.x+age*1.65);
        float3 color=choose(float3(.64,.48,1),float3(.68,1,.37),float3(1,.36,.25));
        [unroll]for(int i=0;i<2;i++){
            float u=q.y+(i==0?1:-1)*y;
            float d=abs(u+.017*cos(9.*q.x+age+i));
            c+=color*bell(q.x*4.3)*(.27*bell(d*43.)+.8*bell(d*706.));
            c+=.39*ice*bell((u-.008)*560)*bell(q.x*5.);
        }
        c=lerp(c,luminous(c,q,color),show);
    }else if(id==5){
        q=p-float2(x,.259+.014*sin(age*.72));
        float2 bird=(q-float2(.005,.096))*(1.+.21*(1.-show));
        float h=.071+.024*sin(age*1.84);
        float3 red=float3(.75,.145,.16),dark=float3(.34,.051,.035);
        c=lerp(c,red,tri(float2(-.104,h*.63),float2(.012,-.015),float2(-.015,.009),bird));
        c=lerp(c,dark,tri(float2(.107,h),float2(.017,-.021),float2(-.016,.005),bird));
        c=lerp(c,red,tri(float2(.107,h),float2(.02,-.029),float2(.046,.025),bird));
        c=lerp(c,dark,tri(float2(-.018,.011),float2(.022,-.026),float2(-.064,.057),bird));
        c=lerp(c,red,tri(float2(-.064,.057),float2(-.067,.037),float2(-.031,.03),bird));
        c=lerp(c,float3(.99,.942,.83),.89*bell(length(q*float2(5.8,14.))));
        c=lerp(c,typeAt(c,q,.30,float3(.11,.095,.082),dark),show);
    }else if(id==6){
        float2 h=float2(x-.01+.109*sin(age*.48),.227+.045*cos(age*.62));
        float2 d=rot(p-h,.38+age*.092);
        float2 z=float2(abs(d.x)-.047,d.y);
        c=lerp(c,float3(.63,.71,.83),aa(boxDist(d,float2(.038,.002))));
        c=lerp(c,ice*.31,aa(boxDist(z,float2(.024,.012))));
        c+=.34*aa(boxDist(z,float2(.024,.012)))*cut(abs(frac(z.x*131)-.5)-.072,.083)*ice;
        c=lerp(c,lerp(ice*.42,1.,smoothstep(-.012,.013,d.y)),aa(boxDist(d,float2(.014,.019))));
        c+=shine(d-float2(.012,.019),.005)*gold*(.18+pulse);
        c=lerp(c,luminous(c,p-h+float2(0,.072),ice),show);
    }else if(id==7){
        float3 mint=choose(float3(.47,1,.85),gold,float3(.81,.47,1));
        q=p-float2(x,.125);
        float2 d=q+float2(.115,.099);
        float r=length(d);
        c=lamp(c,abs(r-.014),mint);
        c+=mint*(bell((r-frac(age*.38)*.15)*691.)*(1.-frac(age*.38))+.75*cut(r-.005,PX));
        c=lamp(c,segDist(d,float2(0,.014),float2(.034,.056)),mint);
        c=lamp(c,segDist(q,float2(-.082,-.043),float2(.125,-.043)),mint);
        c=lerp(c,luminous(c,q,mint),show);
    }else if(id==8){
        q=p-float2(x,.109+.017*age);
        float2 d=q-float2(0,.099);
        float r=.062*saturate(1.+d.y*9.);
        float hull=length(float2(d.x/max(.024,r),d.y/.070));
        float3 shade=lerp(float3(.75,.133,.05),pale,smoothstep(.29,.31,frac(3.1*asin(clamp(d.x/max(.019,r),-.99,.99)))));
        c=lerp(c,shade*(1.-.41*hull+.28*d.x/.064),cut(hull-1,.025));
        c=lerp(c,float3(.29,.135,.108),aa(boxDist(d+float2(0,.081),float2(.011,.009))));
        float2 bq=q+float2(0,.042);
        float paper=boxDist(bq,float2(.125,.032))-.01;
        c=lerp(c,float3(1.,.945,.799),aa(paper)*.91);
        c=lerp(c,typeAt(c,bq,.252,float3(.21,.105,.07),float3(.44,.181,.113)),show);
    }else if(id==9){
        q=p-float2(x,.201);
        const float2 pitch=float2(1.,1.73205081);
        float2 lattice=p/.044;
        float2 hexA=lattice-pitch*floor(lattice/pitch+.5);
        float2 hexB=lattice-pitch*(floor(lattice/pitch)+.5);
        float2 local=dot2(hexA)<dot2(hexB)?hexA:hexB;
        float2 cellPos=q-.044*local;
        float2 edge=abs(local);
        float d=max(edge.x,dot(edge,float2(.5,.8660254)))-.456;
        float r=length(cellPos);
        float band=bell((r-frac(age*.423)*.34)*29.)*bell(r*2.7);
        c=lamp(c,abs(d)*.044,tint*band);
        c+=tint*.38*band*aa(d*.044);
        c=lerp(c,luminous(c,q,tint),show);
    }
    else if(id==10){
        q=p-float2(x,.297+.017*sin(age*.92));
        float2 n=rot(q,.11+.073*sin(age*.79));
        float3 accent=choose(float3(.14,.46,1),float3(.43,.71,1),float3(.64,.39,1));
        [unroll]for(int i=0;i<3;i++){
            n=rot(n,.069);
            float2 d=n/float2(.21-i*.008,.081-i*.005);
            float len=length(d);
            float3 glass=lerp(accent,.96,saturate(.31+.51*d.y+.1*d.x));
            c=lerp(c,glass,.6*cut(len-1,.018));
            c+=lerp(accent,1,.75)*bell((len-.983)*56)*.49;
        }
        c=lerp(c,typeAt(c,q,.295,float3(.029,.069,.203),float3(.049,.128,.39)),show);
    }else if(id==11||id==12){
        float2 h=float2(x-.055+.035*sin(age*.58),.14+age*.013);
        q=p-h;
        float r=length(q);
        float radius=.162+.006*sin(age);
        float3 glow=id==11?choose(float3(.59,.43,1),float3(1,.17,.4),float3(.19,1,.68)):ice;
        float3 soap=.57+.43*cos(float3(0,2,4)+q.x*22+q.y*26+age);
        float3 rim=id==12?soap:glow;
        float3 glass=surface(h+q*(1.44-r*4.3));
        if(id==11)glass=glass*.21+glow*.23*saturate(-q.y/.17+.38);
        else glass=lerp(glass,.98,.46);
        c=lerp(c,glass,aa(r-radius));
        c=lamp(c,abs(r-radius),rim*(id==12?.31:1.));
        c+=rim*bell((r-radius)*42.)*(id==12?.142:.52);
        c+=.83*bell(length(rot(q,.39)-float2(-.024,.14))*float(76));
        c+=.38*bell(length((rot(q,.39)-float2(-.015,.14))*float2(17,227)));
        if(id==12)c=lerp(c,typeAt(c,q,.286,float3(.018,.155,.33),float3(.018,.23,.49)),show);
        else c=lerp(c,luminous(c,q,rim),show);
    }else if(id==13){
        q=p-float2(x,-.264);
        float2 d=q*float2(1,2.26);
        float r=length(d);
        float surf=frac(r*4.-age*.62);
        float inPool=backgroundTex.SampleLevel(borderSamp,uv,0).a*(1.-smoothstep(-.153,-.016,p.y));
        c=surface(p+.034*d*sin(42*r-age*5.2)*bell(r*2.7));
        c+=float3(.67,1.,1.)*bell((surf-.48)*19)*bell(r*2.62)*.69;
        c=lerp(col,c,inPool);
        q.y+=.0016*sin(45*p.x+T*3.);
        c=lerp(c,luminous(c,q,ice),show);
    }else if(id==14){
        q=p+float2(.009*sin(T*.087),.005*cos(T*.114))+.019*hand.xy*hand.z-float2(0,.2194);
        float2 n=q*float2(1,1.06);
        float a=atan2(n.y,n.x),r=length(n);
        float d=r-.145-.015*cos(16.*a+.24*age);
        c+=gold*.25*bell((r-.19)*44.)*(.46+.47*cos(16.*a+age*.84));
        c=lerp(c,float3(.114,.017,.041),cut(d,.005)*.92);
        c=lamp(c,abs(d),gold);
        c=lamp(c,abs(d+.013),pale*.5);
        c+=gold*bell((r-.16)*21.)*.19;
        c=lerp(c,typeAt(c,q,.275,pale,gold),show);
    }else if(id==15){
        q=p-float2(x,.082+(1.-show)*.25);
        float strut=abs(abs(q.x)-.123);
        c=lerp(c,float3(.112,.034,.195),cut(strut-.009,PX)*step(-.232,q.y)*step(q.y,-.04));
        c+=.9*float3(.96,.095,.73)*bell((strut-.008)*770)*step(-.232,q.y)*step(q.y,-.04);
        float rect=boxDist(q,float2(.176,.059))-.008;
        c=lerp(c,float3(.019,.151,.22),aa(rect));
        c=lamp(c,abs(rect+.006),ice);
        c=typeAt(c,q+float2(.019,0),.262,1.,ice);
        float2 a=q-float2(.143,0);
        a.y=abs(a.y);
        c+=ice*cut(segDist(a,float2(.011,0),float2(-.012,.021))-.002,PX);
    }else if(id==16){
        float3 code=choose(float3(.23,1,.52),gold,ice);
        q=p-float2(.023,.107);
        float rect=boxDist(q,float2(.242,.073));
        c=lerp(c,code*.037,aa(rect));
        c=lamp(c,abs(rect),code*.51);
        float scan=.156*saturate(age*.47)*2-.156;
        float2 arrow=q+float2(.192,0);
        arrow.y=abs(arrow.y);
        c+=code*cut(segDist(arrow,float2(.013,0),float2(-.01,.021))-.003,PX);
        if(q.x<scan)c=typeAt(c,q,.312,lerp(code,1,.33),code);
        c+=code*aa(boxDist(q-float2(scan,.009),float2(.006,.021)))*step(.3,frac(age*1.41));
    }else if(id==17){
        q=p-float2(x,.07+.016*age+.016*cos(age*1.23));
        float2 d=q-float2(0,.096);
        float3 plankton=choose(float3(.26,1.,.92),float3(1,.42,.94),float3(1,.46,.31));
        float r=length(d);
        float a=atan2(d.y,d.x);
        c+=plankton*(1.17*shine(d,.014)+.5*bell(r*17)+.29*bell((r-.042-.01*sin(6*a+age))*418));
        c+=.7*ice*starGrid(q-float2(.01,age*.015),54.,.88,.113,12)*bell(r*6.);
        c=lerp(c,luminous(c,q,plankton),show);
    }else if(id==18){
        q=p-float2(min(.222,x),.117);
        float2 d=q+float2(.096,.144);
        float3 target=choose(float3(.25,1,.76),gold,ice);
        float r=length(d);
        c+=target*bell(r*111.);
        c=lamp(c,abs(r-.019),target);
        c+=target*bell((r-frac(age*.57)*.17)*440)*(1.-frac(age*.57));
        c=lamp(c,segDist(d,float2(0,.019),float2(.051,.093)),target);
        float rect=boxDist(q,float2(.154,.05));
        c=lerp(c,target*.045,aa(rect));
        c=lamp(c,abs(rect),target*.66);
        c=lerp(c,typeAt(c,q,.291,lerp(target,1,.46),target),show);
    }else{
        float scale=A<1.24?min(1.,A/.55):1.;
        q=p/scale;
        if(A<1.24)q=(q-float2(.0716,-.07185))/.72;
        else q-=float2(.297,-.016);
        float rect=boxDist(q,float2(.147,.063))-.007;
        c=lerp(c,float3(.156,.121,.281),aa(rect));
        c+=float3(.64,.51,1)*bell(rect*34)*.23;
        c=lerp(c,float3(.57,.48,.89),aa(boxDist(q-float2(0,.051),float2(.147,.012))));
        [unroll]for(int i=0;i<3;i++)c+=aa(length(q-float2(-.129+.013*i,.051))-.0038)*pale;
        c=lerp(c,typeAt(c,q+float2(0,.013),.28,pale,ice),show);
    }
    return lerp(col,c,fade);
}

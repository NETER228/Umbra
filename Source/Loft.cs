using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Umbra
{
    internal sealed partial class PanelArt
    {
        const int Ink=0x100e23,Plum=0x302444,Apricot=0xff995d;
        void Room(bool portrait){
            float width=1920+2*outside;
            g.Clear(C(Ink));
            Fade(0x17153a,0x645399,-outside,-1,width,311);
            Fade(0x645399,0xdb7c9f,-outside,309,width,261);
            Fade(0xdb7c9f,0x3d2c61,-outside,568,width,252);
            Glow(0xff9a89,162,1004,498,1186,352);
            // Crescent, stars, violet clouds in layers.
            for(int j=0;j<525;j++){
                float x=R(-outside,width-outside),y=R(0,480),r=R(.28f,1.97f);
                Oval(0xffeddb,x,y,r,r,(int)R(57,212));
                if(j%17==0)Glow(0xffcccb,116,x,y,10,10);
            }
            var moon=g.Save();
            if(portrait)g.TranslateTransform(389,-16);
            Glow(0x9ca5fc,131,635,196,186,186);
            Glow(0xfeefdf,72,635,196,114,114);
            using(var disc=new GraphicsPath()){
                disc.AddEllipse(568,129,134,134);
                var state=g.Save();
                using(var dark=new GraphicsPath()){
                    dark.AddEllipse(594,101,132,132);
                    g.SetClip(dark,CombineMode.Exclude);g.FillPath(Brushes.PapayaWhip,disc);
                }
                g.Restore(state);
            }
            g.Restore(moon);
            for(int j=0;j<16;j++){
                float x=R(-outside,1920+outside),y=R(187,509);
                for(int k=0;k<12;k++)
                    Oval(j%2==0?0xff96c2:0x8570b8,x+R(-166,170),y+R(-14,12),R(36,163),R(1,11),19);
            }
            // Terraces of distant towers and rooftop equipment.
            for(int tier=0;tier<4;tier++){
                int[] shade={0x8c6390,0x543d74,0x37295a,0x201c39};
                for(float x=-outside-40;x<1920+outside;){
                    float w=R(22,61)+tier*14;
                    float top=R(302+78*tier,555+58*tier)+56*(float)Math.Sin(x*.009-.35);
                    if(tier==1&&x>677&&x<770)top-=114;
                    int tint=shade[tier];
                    float depth=w*R(.12f,.29f);
                    Box(tint,x,top,w,850-top);
                    Box(Ink,x+w-depth,top,depth,850-top,64);
                    Line(0xf09bb2,1.7f,x,top,x+w,top,152);
                    for(int i=0;i<3;i++){
                        float roof=R(4,27);Box(tint,x+R(0,w*.61f),top-roof,w*.3f,roof);
                    }
                    if(rng.Next(3)==0){
                        float h=R(19,80);
                        Line(tint,2,x+w*.4f,top,x+w*.4f,top-h);
                        Oval(0xff594c,x+w*.4f,top-h,2,2);
                        Glow(0xff372a,148,x+w*.4f,top-h,9,9);
                    }
                    int[] lights={0xfed2a4,0xb082e7,0xfca2bf,0x8fbafa,0xf09f83};
                    float space=9+2.6f*tier;
                    for(float row=top+9;row<793;row+=space)
                    for(float col=x+4;col<x+w-depth-5;col+=space*.78f){
                        bool on=rng.Next(5)<2;
                        Box(on?lights[rng.Next(5)]:0x141428,col,row,space*.43f,space*.53f,on?(int)R(52,227):39);
                    }
                    if(tier>1&&rng.Next(3)==0){
                        Fade(0xff83c7,0x7647c9,x+w*.68f,top+12,6,79);
                        Glow(0xff6ba5,97,x+w*.68f,top+46,27,73);
                    }
                    x+=w+R(-13,10);
                }
            }
            Glow(0xfc7eba,65,901,568,887,229);
            for(int k=0;k<3;k++){
                float y=211+k*41;
                Curve(0x1e1836,k==0?4:2,P(-112,y+70),P(650,y+160),P(1350,y+317),P(2033,y-127));
            }
            // Heavy window frame, reflections and a chain of incandescent bulbs.
            foreach(int x in new[]{210,871,1509}){
                Box(Ink,x,0,33,804);Box(0x634667,x+29,0,4,798);Box(0x5f4c72,x-1,0,4,790);
                Box(0x24203b,x+4,0,8,796);
            }
            Box(Ink,-outside,0,width,27);Box(0x514365,-outside,26,width,6);
            Box(0x161127,-outside,727,width,67);
            Box(0xe4a1b5,-outside,725,width,4);
            Fade(0x553854,0x1c1732,-outside,748,width,65);
            for(int i=0;i<20;i++){
                float x=i*102-40;
                float Y(float a)=>50+68*(float)Math.Sin(Math.PI*.5*(a/409))*(float)Math.Sin(Math.PI*.5*(a/409));
                Line(Ink,3,x,Y(x),x+102,Y(x+102));
                Line(Ink,6,x,Y(x),x+1,Y(x)+12);
                float y=Y(x)+18;
                Glow(0xff9c5c,153,x,y,67,67);
                Glow(0xff9949,194,x,y,23,27);
                Oval(0xffe297,x,y,6,8);Oval(0xfff0ce,x,y,3,6);
            }
            // Desk and ambient pools of warm light.
            Fade(0x744052,0x1f182f,-outside,814,width,269);
            for(int i=0;i<211;i++){
                float x=R(-outside,1920+outside),y=R(820,1080);
                Line(i%3==0?0xffb98e:0x100f27,1,x,y,x+R(28,281),y,(int)R(16,54));
            }
            foreach(int y in new[]{853,924,1032}){
                Box(0x150e22,-outside,y,width,4,158);
                Box(0xd07862,-outside,y+4,width,1,111);
            }
            Glow(0xff8352,163,1652,817,603,290);
            // Shelf and leaning book spines on the dark side of the window.
            Box(Ink,-outside,0,outside+155,1080);
            for(int j=0;j<3;j++){
                float end=234+211*j;
                for(int i=-(int)Math.Ceiling(outside/18);i<8;i++){
                    int[] colors={0x84424b,0x473759,0x536275,0x2d3e53,0x6a5560};
                    float h=R(130,192),x=i*18;
                    Box(colors[rng.Next(5)],x,end-h,16,h);
                    for(int line=0;line<4;line++)Box(0xf7a378,x+3,end-h+11+line*5,10,2,146);
                    Box(0x171020,x,end-24,16,19,161);
                }
                Box(0x160f25,-outside,end,outside+182,34);Box(0x84535e,-outside,end,outside+182,4);
            }
            Box(Ink,157,0,26,817);
            Branch(portrait?698:208,0,174,10,true);Branch(portrait?1247:1514,-12,231,15,true);
            Branch(1865,-19,254,15,true);
            if(portrait){
                // Local coordinates for animated features match Art/Loft.scene.
                void Place(float size,float x,float y,Action paint){
                    var state=g.Save();
                    g.TranslateTransform(x,y);g.ScaleTransform(size,size);
                    paint();g.Restore(state);
                }
                Place(.73f,-19,42,Lamp);
                Place(.72f,115,218,Computer);
                Place(.68f,416,376,Cat);
                Place(.69f,514,372,BooksAndCoffee);
                FlowerPot(1248,980,.64f);
                FlowerPot(632,886,.73f);
            }else{
                Computer();
                Lamp();
                BooksAndCoffee();
                Cat();
                FlowerPot(245,825,1.04f);
                FlowerPot(1858,899,1.21f);
            }
            Glow(0xfc8047,75,1707,694,461,431);
            Fade(0x160f26,0x160f26,-outside,0,width,148,false,96,0);
            Fade(0x160f26,0x160f26,-outside,1024,width,58,false,0,83);
        }
        void Branch(float x,float y,float len,int n,bool down){
            float dx=R(-76,63),dy=down?len:-len;
            var a=P(x,y);
            for(int i=1;i<=n;i++){
                float f=(float)i/n;
                var b=P(x+dx*f+17*(float)Math.Sin(7*f),y+dy*f);
                Line(0x151828,3,a.X,a.Y,b.X,b.Y);a=b;
                float side=i%2==0?-1:1;
                float endX=a.X+R(29,63)*side,endY=a.Y+R(-49,-14)*(down?-1:1);
                using(var leaf=new GraphicsPath()){
                    leaf.AddBezier(a,P(a.X+side*22,a.Y-28),P(endX-side*19,endY-4),P(endX,endY));
                    leaf.AddBezier(P(endX,endY),P(endX-side*12,endY+23),P(a.X+side*12,a.Y+18),a);
                    using(var brush=new SolidBrush(C(i%2==0?0x173039:0x193e42)))g.FillPath(brush,leaf);
                }
                Line(0x48918b,1.3f,a.X,a.Y,endX,endY,135);
            }
        }
        void FlowerPot(float x,float y,float scale){
            var s=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            Oval(Ink,4,0,124,23,196);Oval(0x361929,0,-103,68,17);
            for(int j=0;j<6;j++)Branch(R(-41,40),-101,R(84,242),7,false);
            Poly(0x904047,P(-69,-103),P(69,-103),P(48,0),P(-48,0));
            Poly(0xb76252,P(16,-101),P(68,-101),P(47,0),P(4,0));
            Round(0xda7362,-75,-105,150,22,6);Box(0x52273b,-63,-83,126,8,165);
            g.Restore(s);
        }
        void Computer(){
            Oval(Ink,1314,860,421,55,170);
            Glow(0xf485c8,179,1280,779,444,215);
            Round(0x301f38,1072,749,448,118,28);
            Round(0x7f526c,1080,791,421,46,16);
            Round(0xcd8790,1095,791,421,8,7);
            Round(Ink,1034,367,539,426,59);
            Round(0x694157,1045,363,526,414,58);
            Round(0xedaaa0,1017,354,529,419,51);
            Round(0xb28191,1012,361,524,403,51);
            Round(0x845d7a,1022,376,507,347,55);
            Round(0x392946,1037,389,487,329,46);
            Round(Ink,1053,399,460,312,35);
            Round(0x4e386a,1066,410,431,289,26);
            Box(0x503754,1095,733,99,16);
            for(int i=0;i<11;i++)Box(0x20182d,1098+9*i,733,4,16);
            Round(0x623e54,1412,730,57,20,7);Round(0xf5b99b,1413,732,50,12,5);
            Oval(0x79ffd3,1386,739,6,6);Glow(0x55ffb9,154,1386,739,24,24);
            Round(0x2a1930,1576,573,141,277,19);
            Round(0x542a37,1581,574,121,265,14);
            foreach(int y in new[]{650,772}){
                Oval(0xae5e49,1641,y,49,49);Oval(0x24162b,1641,y,44,44);
                Rim(0x53334a,4,1641,y,37);Rim(0x3c2b43,6,1641,y,29);
                Oval(0x120d21,1641,y,21,21);Oval(0xfd9869,1647,y-14,6,3,118);
            }
            // Keyboard rows in perspective.
            Poly(Ink,P(1095,890),P(1493,890),P(1561,1006),P(1061,1006));
            Poly(0x9a6575,P(1092,883),P(1491,883),P(1559,988),P(1059,988));
            for(int j=0;j<4;j++){
                float dx=24+j*1.6f;
                for(int i=0;i<16;i++){
                    int count=(j==3&&i==4)?7:1;
                    float x=1102-j*6+i*dx,y=892+j*22;
                    Round(0x50344c,x,y,dx*count-3,19,3);
                    Round(j==0&&i==0?0xff7466:i%6==0?0xe6a28d:0xc795a6,x,y,dx*count-3,14,3);
                    if(count==1)Box(0x65415d,x+5,y+4,6,3);
                    i+=count-1;
                }
            }
            Curve(Ink,4,P(1618,949),P(1589,840),P(1450,912),P(1415,837));
            Oval(Ink,1631,970,55,42);
            Oval(0xad7280,1625,957,43,38);
            Line(0x643a4b,3,1614,922,1624,953);
        }
        void Lamp(){
            Oval(Ink,1787,855,129,33);Oval(0xcf6342,1787,843,120,23);
            Oval(0xf4965c,1805,837,88,10);
            Line(Ink,31,1797,819,1873,423);Line(0xc86743,17,1797,819,1873,423);
            Line(Ink,31,1874,423,1644,288);Line(0xe57946,18,1873,423,1645,288);
            Oval(Ink,1873,421,33,33);Oval(0xff954f,1873,421,22,22);Oval(0x482039,1873,421,11,11);
            Glow(0xff983b,178,1619,518,306,395);
            var s=g.Save();
            g.TranslateTransform(1624,320);g.RotateTransform(20);
            Round(0xb54b38,-33,-65,66,79,10);
            Oval(0xff8246,0,45,91,77);
            Poly(0xd94f32,P(-82,13),P(83,13),P(123,108),P(-123,108));
            Poly(0xff8a42,P(17,9),P(70,9),P(118,101),P(38,101));
            Oval(0xffb354,0,106,124,30);Oval(0xffed9b,0,106,111,24);
            Glow(0xffce62,189,0,117,166,108);
            Oval(0xfff8bd,0,116,39,23);
            g.Restore(s);
        }
        void BooksAndCoffee(){
            for(int j=0;j<4;j++){
                float x=R(115,185),y=991-j*36;
                Round(j%2==0?0x92404f:0x26374d,x,y,356,38,7);
                Round(j%2==0?0xba8178:0xa27d7d,x+18,y+4,332,27,9);
                for(int k=0;k<4;k++)Line(0x835568,1,x+31,y+10+k*4,x+339,y+10+k*4);
            }
            // Notebook spread, sketches and pencil.
            var s=g.Save();g.TranslateTransform(746,954);g.RotateTransform(-8);
            Round(0x191227,-237,-92,463,188,11);
            Round(0xb08082,-230,-90,447,167,10);
            Round(0xd79983,-221,-96,221,159,9);Round(0xeeae87,-1,-96,217,159,9);
            for(int i=0;i<10;i++){
                Line(0x795567,3,-189,-72+i*12,R(-131,-24),-72+i*12);
                Line(0x9e6871,1,16,-72+i*12,194,-72+i*12);
                Line(0x684153,4,-9,-81+i*14,10,-81+i*14);
            }
            Curve(0x563548,3,P(25,6),P(84,-42),P(152,101),P(177,-61));
            Line(0x382036,13,57,-56,166,33);Line(Apricot,7,54,-58,164,29);
            Poly(0x472338,P(51,-61),P(56,-53),P(40,-69));
            g.Restore(s);
            Oval(Ink,925,835,106,24,204);
            Oval(0xba635c,928,829,87,20);
            Rim(0xf18770,14,979,765,34);
            Round(0xd47774,876,717,102,109,24);
            Round(0xffad81,941,727,31,88,12);
            Oval(0xffc096,927,720,51,13);Oval(0x421f2d,927,718,43,9);
            Oval(0x833547,913,770,21,21);Oval(0xe99a7c,919,766,18,17);
        }
        void Cat(){
            // The eye apertures, irises, blink timing and tail are rendered at frame time.
            Oval(0x130c20,587,803,236,36,204);
            Oval(0xe68489,613,690,159,114);Oval(0x1b152a,613,695,160,114);
            Oval(0x251931,534,744,112,71);Oval(0x19142a,504,706,105,98);
            Poly(0xef9293,P(395,628),P(401,508),P(487,567));
            Poly(0x181329,P(397,629),P(403,517),P(488,567));
            Poly(0x9e5266,P(416,592),P(419,545),P(461,584));
            Poly(0xffab77,P(514,572),P(624,510),P(624,631));
            Poly(0x181329,P(516,571),P(620,520),P(622,630));
            Poly(0xb45861,P(555,581),P(604,548),P(604,604));
            Oval(0x19142a,509,635,123,95);
            Oval(0x22182f,508,654,117,75);
            Oval(0x422435,446,664,23,10);Oval(0x422435,573,664,23,10);
            Poly(0xd48177,P(498,656),P(520,656),P(509,664));
            Curve(0xb8686f,2,P(508,664),P(507,673),P(500,676),P(493,670));
            Curve(0xb8686f,2,P(509,664),P(509,673),P(518,676),P(525,670));
            for(int j=0;j<3;j++){
                Line(0xcd889a,1.3f,436,663+j*7,357,650+j*20,196);
                Line(0xcd889a,1.3f,578,662+j*7,659,652+j*20,196);
            }
            foreach(int x in new[]{451,545}){
                Oval(0x110e21,x,795,39,22);Oval(Plum,x,789,36,21);
                for(int j=-1;j<2;j++)Line(0x120e20,2,x+j*13,799,x+j*13+2,805);
            }
            Curve(0x734354,3,P(594,581),P(635,622),P(644,673),P(591,704));
            Curve(0x36233d,15,P(689,605),P(689,617),P(680,631),P(675,636));
            Curve(0x36233d,12,P(721,624),P(719,635),P(706,656),P(702,658));
        }
    }
}

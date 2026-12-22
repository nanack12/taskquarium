using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Taskquarium {
    internal sealed class AquariumArt : IDisposable {
        public const int W=256,H=160;
        private readonly Bitmap background=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        private readonly Bitmap frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        private readonly Dictionary<int,SolidBrush> brushes=new Dictionary<int,SolidBrush>(); private readonly Dictionary<string,SolidBrush> namedBrushes=new Dictionary<string,SolidBrush>();
        private readonly Random rand=new Random(722);
        private static readonly string[] Fish={"..............o...", "...s...s....oo....", "...sbbbbbbbbo.....", ".sbbwwaaaaaaoo....", "sbbwKwwwwwaao.....", ".sbbbbbbbaaaao....", "...saaaass...oo...", "......s..........."};
        private static readonly string[] Crab={"oo.............oo", "oyo...w...w...oyo", ".oys..K...K..syo.", "..ss..ooooo..ss..", "...soooooooos....", "..sooyooooyoos...", ".s.ooooooooo.s...", "s..s.........s..s", "..s...........s.."};
        private static readonly string[] Jelly={".......sbbbs.......", ".....sbbbbbbbs.....", "....sbbwwbbbbbs....", "...sbbwwbbbbbbbs...", "..sbbbbbbbbbbbbbbs..", "..sbbwbwwbwwbbbbbs..", "..aaaaaaaaaaaaaaaa..", "...s.s..s..s..s....", "....s.s..s..s.s....", "...s...s..s..s.....", "....s.s....s..s....", ".....s.s..s.........", "......s.....s......."};
        public RectangleF JellyHit, CrabHit;
        public List<RectangleF> FishHits=new List<RectangleF>();
        private readonly Dictionary<char,string>[] appPalettes;
        private readonly Dictionary<char,string> schoolPalette;
        private readonly AppMemory[] appFish=new AppMemory[ProcessFish.Capacity];
        private readonly RectangleF[] appBounds=new RectangleF[ProcessFish.Capacity];
        public AquariumArt(){
            using(var g=Graphics.FromImage(background))DrawBackground(g);
            appPalettes=new[]{
                AppPalette("#77B9C8","#C9EDF0"),AppPalette("#D79C80","#FFE2C6"),
                AppPalette("#A997BF","#E7DCF2"),AppPalette("#92B188","#D3E9BD"),AppPalette("#C9B87D","#F5EAC2")
            };
            schoolPalette=Pal("s#244B66","b#77AAB5","w#D9D8C8","K#152F40","a#D49C8D","o#E58477");
        }
        private Dictionary<char,string> AppPalette(string body,string highlight){
            return Pal("s#254653","b"+body,"w"+highlight,"K#152F40","a"+body,"o#DF967E");
        }
        public AppMemory AppAt(PointF point){
            for(int i=appFish.Length-1;i>=0;i--){
                if(appFish[i]==null)continue;
                var hit=appBounds[i];
                hit.Inflate(2,3);
                if(hit.Contains(point))return appFish[i];
            }
            return null;
        }
        public RectangleF AppBounds(string path){
            for(int i=0;i<appFish.Length;i++){
                if(appFish[i]!=null&&StringComparer.OrdinalIgnoreCase.Equals(appFish[i].Path,path))return appBounds[i];
            }
            return RectangleF.Empty;
        }
        public Bitmap CaptureFish(string path,int schoolIndex,double time,out bool headRight){
            headRight=false;
            int slot=path==null?-1:Array.FindIndex(appFish,app=>app!=null&&StringComparer.OrdinalIgnoreCase.Equals(app.Path,path));
            int index=slot<0?schoolIndex:slot;
            if(index<0)return null;
            double phase=slot<0?time*(.55+index*.015)+index*.33:time*(.42+index*.03)+index*1.2;
            headRight=Math.Cos(phase)>0;
            var bitmap=new Bitmap(Fish[0].Length,Fish.Length,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bitmap))
                Sprite(g,Fish,slot<0?schoolPalette:appPalettes[slot],0,0,1,headRight);
            return bitmap;
        }
        private Color C(string hex){ return ColorTranslator.FromHtml(hex); }
        private SolidBrush B(Color c){ int key=c.ToArgb(); SolidBrush b; if(!brushes.TryGetValue(key,out b)){b=new SolidBrush(c); brushes[key]=b;} return b; }
        private SolidBrush B(string s){ SolidBrush b; if(!namedBrushes.TryGetValue(s,out b)){b=B(C(s));namedBrushes[s]=b;}return b; }
        private void R(Graphics g,string col,int x,int y,int w,int h){ if(w>0&&h>0) g.FillRectangle(B(col),x,y,w,h); }
        private void P(Graphics g,string col,params int[] xy){ Point[] points=new Point[xy.Length/2]; for(int i=0;i<points.Length;i++) points[i]=new Point(xy[i*2],xy[i*2+1]); g.FillPolygon(B(col),points); }
        private void L(Graphics g,string col,int x1,int y1,int x2,int y2){ using(var p=new Pen(C(col)))g.DrawLine(p,x1,y1,x2,y2); }
        private void DrawBackground(Graphics g){
            g.Clear(C("#0B1926")); g.SmoothingMode=SmoothingMode.None;
            // Water and translucent glass.
            for(int y=15;y<155;y++){double t=(y-15)/140.0; Color c=Color.FromArgb((int)(13+6*t),(int)(72-40*t),(int)(91-45*t));g.FillRectangle(B(c),2,y,252,1);}
            P(g,"#16576B",4,29,15,18,242,18,251,29); R(g,"#1C7788",12,22,233,3); R(g,"#286C80",6,29,245,1);
            // Soft pixelated light rays.
            g.FillPolygon(B(Color.FromArgb(14,111,221,222)),new[]{new Point(30,27),new Point(54,27),new Point(29,113),new Point(9,109)});
            g.FillPolygon(B(Color.FromArgb(11,111,221,222)),new[]{new Point(97,28),new Point(111,28),new Point(88,104),new Point(68,117)});
            g.FillPolygon(B(Color.FromArgb(10,111,221,222)),new[]{new Point(161,27),new Point(183,27),new Point(148,115),new Point(132,109)});
            g.FillPolygon(B(Color.FromArgb(12,111,221,222)),new[]{new Point(217,28),new Point(229,28),new Point(206,113),new Point(186,123)});
            for(int i=0;i<100;i++){int x=rand.Next(7,249),y=rand.Next(32,135);R(g,i%5==0?"#266075":"#17485C",x,y,1,1);}
            // Distant reef silhouettes.
            P(g,"#123747",4,133,4,117,17,107,26,116,38,109,45,117,58,119,67,132,83,133,95,123,109,124,115,134,130,132,141,119,156,124,168,119,180,131,202,126,213,108,225,113,238,106,252,115,252,145,4,145);
            // Sand floor and small pebbles.
            P(g,"#BFA582",2,139,14,138,31,140,42,137,66,139,85,136,105,140,128,137,149,139,169,137,185,140,204,137,227,139,254,136,254,155,2,155);
            R(g,"#DFC6A0",2,143,252,4); R(g,"#B49A7D",2,148,252,6);
            for(int i=0;i<155;i++){int x=rand.Next(4,252),y=rand.Next(141,153);R(g,new[]{"#8A7970","#F3D6A3","#CCAB87","#A98A77"}[i%4],x,y,rand.Next(1,4),1);}
            StoneArch(g,13,140); Rock(g,27,140,29,18); Rock(g,215,139,32,30); Rock(g,200,140,18,12); Rock(g,112,145,9,5); Rock(g,67,145,8,4);
            // Coral branches and plants, roots hidden by foreground sand.
            Coral(g,57,142); Plant(g,21,141,53,4,0); Plant(g,12,142,33,3,1); Plant(g,238,140,64,4,0); Plant(g,226,143,37,3,1); Plant(g,83,142,29,3,0); Plant(g,191,141,31,3,1); Plant(g,144,142,15,3,0);
            P(g,"#8077A4",38,143,41,128,47,132,50,143); P(g,"#B2A7C7",36,143,41,125,44,129,43,142); P(g,"#615D86",44,143,51,133,55,136,56,143);
            // Reflections and edge of aquarium.
            R(g,"#2C7486",2,17,1,137); R(g,"#78CAD0",3,19,1,132); R(g,"#194F63",5,31,1,121); R(g,"#74C0C8",252,19,1,133); R(g,"#2F7286",250,31,1,121);
            L(g,"#86C9CF",3,30,15,19); L(g,"#86C9CF",241,19,252,30); R(g,"#80C6CD",3,154,250,1); R(g,"#265E74",2,156,252,2); R(g,"#111F30",0,158,256,2);
        }
        private void StoneArch(Graphics g,int x,int y){
            // A weathered miniature stone ruin with a visible swim-through opening.
            R(g,"#273F55",x,y-32,36,32); R(g,"#415D70",x+1,y-34,33,5);
            R(g,"#5B7582",x+3,y-36,28,4); R(g,"#78948F",x+6,y-37,22,2);
            R(g,"#142E40",x+12,y-24,13,24); R(g,"#142E40",x+14,y-27,9,5);
            for(int j=0;j<4;j++) { int cy=y-7-j*7;R(g,"#5B7080",x+2,cy,8,5);R(g,"#4B6377",x+26,cy,8,5);R(g,"#354D62",x+1,cy+5,10,1);R(g,"#354D62",x+25,cy+5,10,1); }
            for(int i=0;i<5;i++){R(g,"#608F77",x+3+i*6,y-34+(i%2),5,2);R(g,"#46745F",x+3+i*6,y-32+(i%3),3,3);}
        }
        private void Rock(Graphics g,int x,int y,int w,int h){
            P(g,"#30475D",x,y,x+2,y-h/2,x+w/3,y-h,x+w-5,y-h+3,x+w,y-3,x+w,y);
            P(g,"#536A7D",x+2,y-h/2,x+w/3,y-h,x+w-5,y-h+3,x+w-8,y-h/2,x+w/3,y-h/2+3);
            P(g,"#253B50",x+w/3,y-h/2+3,x+w-8,y-h/2,x+w,y-3,x+w,y,x+w/3,y);
            R(g,"#6C8589",x+w/3,y-h+1,Math.Max(3,w/3),2);R(g,"#3C5967",x+3,y-3,w/3,2); R(g,"#54776F",x+w/3-1,y-h+4,w/3,2);
        }
        private void Plant(Graphics g,int x,int y,int h,int stems,int variant){
            string a=variant==0?"#438E78":"#3A837F",b=variant==0?"#83B487":"#65A89C",c=variant==0?"#255F60":"#235C67";
            for(int j=0;j<stems;j++){
                int bend=(j-stems/2)*5; int ht=h-(j%3)*7; int prev=x+j*2;
                for(int k=0;k<ht;k++){int nx=x+j*2+(int)(bend*(k/(double)ht));R(g,c,nx,y-k,2,1);if(k%2==0)R(g,a,nx+1,y-k,1,1);prev=nx;
                    if(k>5&&k%9==0){int side=((k/9+j)%2==0)?1:-1;int dy=y-k; P(g,a,nx,dy,nx+side*7,dy-6,nx+side*11,dy-7,nx+side*7,dy-2,nx,dy+1);L(g,b,nx,dy,nx+side*8,dy-5);}}
                R(g,b,prev,y-ht,1,4);
            }
        }
        private void Coral(Graphics g,int x,int y){
            string dark="#B66D70",light="#E5A099",mid="#CD8380";
            P(g,dark,x-3,y,x-3,y-17,x-9,y-26,x-6,y-28,x,y-20,x+1,y-35,x+5,y-35,x+5,y-22,x+12,y-30,x+15,y-27,x+9,y-18,x+18,y-17,x+18,y-13,x+7,y-12,x+6,y);
            P(g,mid,x-11,y-14,x-19,y-21,x-18,y-24,x-9,y-18,x-2,y-13,x+3,y-8,x+1,y,x-3,y-4); L(g,light,x+2,y-1,x+3,y-32); L(g,light,x+4,y-20,x+13,y-28); L(g,light,x-2,y-12,x-15,y-21);R(g,"#F6B5AC",x+1,y-35,4,2);
        }
        private Dictionary<char,string> Pal(params string[] entries){var d=new Dictionary<char,string>();foreach(string entry in entries)d[entry[0]]=entry.Substring(1);return d;}
        private void Sprite(Graphics g,string[] rows,Dictionary<char,string> palette,float x,float y,float size,bool flip){
            int sw=rows[0].Length;
            for(int j=0;j<rows.Length;j++) for(int i=0;i<rows[j].Length;i++){
                string col;if(!palette.TryGetValue(rows[j][i],out col))continue;int a=flip?sw-1-i:i;
                int x1=(int)Math.Round(x+a*size),x2=(int)Math.Round(x+(a+1)*size),y1=(int)Math.Round(y+j*size),y2=(int)Math.Round(y+(j+1)*size); R(g,col,x1,y1,Math.Max(1,x2-x1),Math.Max(1,y2-y1));
            }
        }
        public Bitmap Render(TankStats stats,double time,AppMemory[] apps=null,string heldApp=null,int heldSchool=-1){
            using(var g=Graphics.FromImage(frame)){
                g.SmoothingMode=SmoothingMode.None; g.DrawImageUnscaled(background,0,0);
                // Animated surface shimmer, kept below title bar.
                for(int i=0;i<16;i++){int x=6+i*15;int y=27+(int)(Math.Sin(time*1.2+i*0.8)*2);R(g,i%4==0?"#9DD7D5":"#327E8B",x,y,7+i%5,1);if(i%3==0)R(g,"#74B7C0",x+3,y+2,5,1);}
                // Network activity controls bubble density and rate.
                int bubbles=8+(int)Math.Min(25,Math.Log10(1+(stats.NetDown+stats.NetUp)/1400)*8);
                for(int i=0;i<bubbles;i++){
                    float t=(float)((time*(9+i%3*2)+i*14.1)%105);int x=8+(i*37)%239+(int)(Math.Sin(time+i)*1.5),y=137-(int)t;
                    int size=i%5==0?4:2; R(g,"#4D91A1",x,y,size,1);R(g,"#4D91A1",x-1,y+1,1,size);R(g,"#75BDC5",x+size,y+1,1,size);R(g,"#75BDC5",x,y+size+1,size,1);if(size>2)R(g,"#C2E4E2",x,y+1,1,1);
                }
                FishHits.Clear();
                if(apps==null)Array.Clear(appFish,0,appFish.Length);
                else Array.Copy(apps,appFish,appFish.Length);
                if(apps!=null){
                    for(int i=0;i<apps.Length;i++){
                        if(apps[i]==null)continue;
                        double phase=time*(.42+i*.03)+i*1.2;
                        float x=(float)(127+Math.Sin(phase)*22+(i%2)*27),y=(float)(65+i*12+Math.Sin(time+i)*3);
                        float size=(float)(.85+Math.Min(.4,Math.Log10(1+apps[i].Bytes/104857600.0)*.26));
                        if(!StringComparer.OrdinalIgnoreCase.Equals(heldApp,apps[i].Path))Sprite(g,Fish,appPalettes[i],x,y,size,Math.Cos(phase)>0);
                        appBounds[i]=new RectangleF(x,y,Fish[0].Length*size,Fish.Length*size);
                    }
                }else{
                    int count=stats.RamReady?Math.Max(1,Math.Min(10,(int)Math.Ceiling(stats.Ram/10))):4;
                    for(int i=0;i<count;i++){
                        double phase=time*(0.55+i*0.015)+i*.33;float x=(float)(130+Math.Sin(phase)*48+(i%3)*13),y=(float)(66+(i%4)*10+Math.Sin(time*1.8+i)*3);
                        bool flip=Math.Cos(phase)>0;float size=0.82f+(i%2)*.15f;
                        if(i!=heldSchool)Sprite(g,Fish,schoolPalette,x,y,size,flip);
                        FishHits.Add(new RectangleF(x,y,19*size,9*size));
                    }
                }
                float jx=(float)(203+Math.Sin(time*.55)*7),jy=(float)(46+Math.Sin(time*1.2)*6);float js=(float)(1.35+Math.Sin(time*3)*.08);Sprite(g,Jelly,Pal("s#8F82AE","b#B7A5D0","a#D1B4D7","w#E7C9E2"),jx,jy,js,false);JellyHit=new RectangleF(jx,jy,21*js,14*js);
                float cx=(float)(157+Math.Sin(time*.4)*17),cy=129;Sprite(g,Crab,Pal("o#E19A83","y#F7BA95","s#AA6C65","w#FCE2CB","K#2B3340"),cx,cy,1.25f,Math.Cos(time*.4)<0);CrabHit=new RectangleF(cx,cy,23,12);
            }
            return frame;
        }
        public void Dispose(){ background.Dispose();frame.Dispose();foreach(var b in brushes.Values)b.Dispose(); }
    }
}



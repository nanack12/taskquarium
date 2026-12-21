using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

namespace Taskquarium {
    // CPU load affects the velocity and size, never the absolute position or phase.
    internal sealed class PufferMotion {
        public double Phase {get;private set;}
        public double Age {get;private set;}
        public double SmoothedCpu {get;private set;}
        public void Advance(double dt, double targetCpu) {
            dt=Math.Max(0,Math.Min(.15,dt));
            targetCpu=Math.Max(0,Math.Min(100,targetCpu));
            SmoothedCpu+=(targetCpu-SmoothedCpu)*(1-Math.Exp(-dt/1.25));
            Phase+=(.50+SmoothedCpu*.0045)*dt;
            Age+=dt;
        }
        public RectangleF Bounds {
            get {
                float h=(float)(30+SmoothedCpu*.20), w=h*32/28;
                double turn=Math.Min(1,Math.Abs(Math.Cos(Phase))*5.5);
                w*=(float)(.76+.24*turn);
                float x=(float)(78+Math.Sin(Phase)*29),y=(float)(76+Math.Sin(Age*1.25)*9);
                return new RectangleF(x-w/2,y-h/2,w,h);
            }
        }
        public bool FacingLeft {get { return Math.Cos(Phase)<0; }}
        public int TailPose {get { return Math.Sin(Age*7)>.35?1:Math.Sin(Age*7)<-.35?-1:0; }}
    }

    internal sealed class PufferSprite : IDisposable {
        private readonly Bitmap[] frames=new Bitmap[6];
        private static Color C(string hex){return ColorTranslator.FromHtml(hex);}
        private static void Dot(Bitmap b,int x,int y,string col){if(x>=0&&y>=0&&x<b.Width&&y<b.Height)b.SetPixel(x,y,C(col));}
        private static void Box(Bitmap b,int x,int y,int w,int h,string col){for(int j=0;j<h;j++)for(int i=0;i<w;i++)Dot(b,x+i,y+j,col);}
        private static void Poly(Bitmap b,string col,params int[] xy){using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.None;using(var brush=new SolidBrush(C(col))){var pts=new Point[xy.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new Point(xy[i*2],xy[i*2+1]);g.FillPolygon(brush,pts);}}}
        private static Bitmap Create(int wag) {
            var b=new Bitmap(32,28,PixelFormat.Format32bppPArgb);
            // Tail, with a small flutter separate from the body.
            Poly(b,"#AD7962",2,8+wag,8,11,11,14,7,17,2,20+wag,0,17+wag,0,10+wag);
            Poly(b,"#EFA877",2,9+wag,6,11,9,14,6,17,2,19+wag,1,16+wag,1,11+wag);
            Box(b,2,11+wag,3,1,"#FFD09D");Box(b,2,15+wag,4,1,"#CB8B66");
            // Rounded body with a creamy belly, shaded edge and dotted back.
            for(int y=1;y<27;y++)for(int x=4;x<32;x++){
                double dx=(x-17.0)/11.8,dy=(y-13.5)/10.8;double dist=dx*dx+dy*dy;
                if(dist>1)continue;
                bool edge=dist>.83; string color;
                if(y>=15)color=edge?"#C59872":y>=21?"#E7BA8D":"#F9D9AA";
                else color=edge?"#C5755D":y<7?"#FFD09C":y<11?"#F3A975":"#EFA17C";
                if(x<10&&y<16&&!edge)color="#E18D6A";
                Dot(b,x,y,color);
            }
            // Short little spines, not a jagged silhouette.
            foreach(var p in new[]{new Point(9,6),new Point(13,3),new Point(18,2),new Point(23,4),new Point(27,7),new Point(29,12),new Point(28,19),new Point(24,24),new Point(17,25),new Point(11,23),new Point(7,20),new Point(6,10)}){
                Dot(b,p.X,p.Y,"#E7AC87");
            }
            foreach(var p in new[]{new Point(11,8),new Point(15,6),new Point(20,6),new Point(23,8),new Point(8,12),new Point(14,10),new Point(18,9),new Point(11,13)})Dot(b,p.X,p.Y,"#C97D60");
            Box(b,13,5,3,1,"#FFE0AB");Box(b,11,6,2,1,"#FFE0AB");
            // Bright little forefin.
            Poly(b,"#D78B66",12,15,16,13,19,16,15,19,12,18);
            Poly(b,"#F7AE83",13,15,16,14,18,16,15,18);
            Dot(b,14,15,"#FFCB99");
            // One expressive eye, pink cheek and tiny beak-like mouth.
            Box(b,23,9,3,6,"#FFF2D3");Box(b,22,10,5,4,"#FFF2D3");
            Box(b,24,10,3,4,"#28313B");Dot(b,24,10,"#FFF9E6");Dot(b,26,13,"#53646B");
            Box(b,23,15,3,2,"#EE9F92");Dot(b,22,16,"#F6B5A1");
            Box(b,28,14,2,1,"#925D55");Dot(b,29,15,"#FFD3AA");Dot(b,27,15,"#A66B60");
            return b;
        }
        public PufferSprite(){for(int i=0;i<3;i++){frames[i]=Create(i-1);frames[3+i]=(Bitmap)frames[i].Clone();frames[3+i].RotateFlip(RotateFlipType.RotateNoneFlipX);}}
        public Bitmap GetFrame(int pose, bool facingLeft){return frames[(facingLeft?3:0)+pose+1];}
        public void Draw(Graphics g,PufferMotion motion, int width,int tankHeight){
            RectangleF b=motion.Bounds; double sx=width/(double)AquariumArt.W,sy=tankHeight/(double)AquariumArt.H;
            var dest=new Rectangle((int)Math.Round(b.X*sx),(int)Math.Round(b.Y*sy),Math.Max(1,(int)Math.Round(b.Width*sx)),Math.Max(1,(int)Math.Round(b.Height*sy)));
            Bitmap sprite=GetFrame(motion.TailPose,motion.FacingLeft);
            g.DrawImage(sprite,dest,0,0,sprite.Width,sprite.Height,GraphicsUnit.Pixel);
        }
        public void Dispose(){foreach(var f in frames)f.Dispose();}
    }
}

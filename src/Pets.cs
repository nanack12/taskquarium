using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Taskquarium {
    internal enum PetKind { Puffer, Clownfish, Axolotl, Octopus, Jellyfish, Shrimp, OceanSunfish }
    internal static class PetSettings {
        public static readonly PetKind[] Choices=(PetKind[])Enum.GetValues(typeof(PetKind));
        public static string Name(PetKind kind){return kind==PetKind.OceanSunfish?"Ocean Sunfish":kind.ToString();}
        private static string PathName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Taskquarium","pet.txt");}}
        public static PetKind Load(){try {PetKind kind;if(File.Exists(PathName)&&Enum.TryParse(File.ReadAllText(PathName).Trim(),true,out kind)&&Enum.IsDefined(typeof(PetKind),kind))return kind;}catch{}return PetKind.Puffer;}
        public static void Save(PetKind kind){try{Directory.CreateDirectory(Path.GetDirectoryName(PathName));File.WriteAllText(PathName,kind.ToString());}catch{}}
    }
    // Each species has its own original 40 x 32 pixel sprite and three moving poses.
    internal sealed class PetArt : IDisposable {
        private readonly PufferSprite puffer=new PufferSprite();
        private readonly Dictionary<PetKind,Bitmap[]> frames=new Dictionary<PetKind,Bitmap[]>();
        private static Color C(string s){return ColorTranslator.FromHtml(s);}
        private static void Rect(Graphics g,string c,int x,int y,int w,int h){using(var b=new SolidBrush(C(c)))g.FillRectangle(b,x,y,w,h);}
        private static void Poly(Graphics g,string c,params int[] xy){Point[] p=new Point[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Point(xy[i*2],xy[i*2+1]);using(var b=new SolidBrush(C(c)))g.FillPolygon(b,p);}
        private static void Oval(Graphics g,string c,int x,int y,int w,int h){using(var b=new SolidBrush(C(c)))g.FillEllipse(b,x,y,w,h);}
        private static void Line(Graphics g,string c,int x,int y,int ex,int ey,int w=1){using(var pen=new Pen(C(c),w))g.DrawLine(pen,x,y,ex,ey);}
        private static void Eye(Graphics g,int x,int y){Rect(g,"#FDF4DC",x-1,y-1,5,6);Rect(g,"#1E3039",x,y,3,4);Rect(g,"#FFFFFF",x,y,1,1);}
        private static Bitmap DrawSprite(PetKind kind,int pose){
            var bmp=new Bitmap(40,32,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bmp)){
                g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.None;
                if(kind==PetKind.Clownfish){
                    Poly(g,"#633A38",1,7+pose,13,14,1,25+pose,4,16);Poly(g,"#DF7952",2,9+pose,11,15,3,23+pose,4,16);Rect(g,"#FFB46A",3,13+pose,4,2);
                    Oval(g,"#5A3F3A",9,3,30,26);Oval(g,"#EA9255",10,4,28,24);Oval(g,"#FFB66A",12,5,23,8);
                    Poly(g,"#70505A",13,6,17,5,16,12,17,21,20,26,15,26,13,19);Poly(g,"#FFF2D6",14,6,16,6,15,13,16,20,19,25,16,25,14,19);
                    Poly(g,"#70505A",25,4,29,6,27,12,28,21,30,25,25,27,23,21,24,12);Poly(g,"#FFF2D6",26,5,28,6,26,12,27,22,29,25,26,26,24,21,25,12);
                    Poly(g,"#C66B4E",19,15,24,14,24,20,20,23,18,19);Line(g,"#FFC383",19,16,23,16);Eye(g,31,11);Rect(g,"#9D5446",36,17,2,1);
                }else if(kind==PetKind.Axolotl){
                    Poly(g,"#B66B8C",1,11+pose,7,6+pose,13,12,19,15,18,23,8,23,3,19+pose);Poly(g,"#E999B3",2,12+pose,7,8+pose,12,13,19,16,17,22,8,22,4,19+pose);
                    Oval(g,"#A66585",11,11,22,15);Oval(g,"#E5A0B8",12,12,22,13);Oval(g,"#F9C1CB",19,9,19,18);
                    Poly(g,"#C46D90",23,13,16,3,17,1,24,8,26,13);Poly(g,"#D57F9E",23,14,12,9,11,6,19,8,25,12);Poly(g,"#C46D90",22,17,12,16,10,13,20,13,24,15);Line(g,"#FFA9BC",18,5,23,10);Line(g,"#FFA9BC",15,9,22,12);Line(g,"#FFA9BC",14,14,21,15);
                    Poly(g,"#B96F94",17,21,20,21,19,28,15,28,15,26,17,25);Poly(g,"#D28DA8",29,23,31,23,32,29,28,29,28,27);Rect(g,"#FCD0D8",30,11,5,2);Eye(g,32,14);Rect(g,"#E596A7",31,20,3,1);Rect(g,"#955F78",36,20,2,1);
                }else if(kind==PetKind.Octopus){
                    for(int i=0;i<7;i++){int x=8+i*4,dx=(i-3)*2;int wave=((i%2==0)?pose:-pose);Poly(g,"#81598F",x,16,x+3,17,x+dx+3,25+wave,x+dx+6,27+wave,x+dx+5,30+wave,x+dx+1,29+wave,x+dx-1,25+wave);Line(g,"#CA93C8",x+1,21,x+dx+2,26+wave);Rect(g,"#F3BCD0",x+dx+2,27+wave,1,1);}
                    Oval(g,"#835A96",6,0,27,24);Oval(g,"#B88BC0",7,1,25,21);Oval(g,"#D6B1D8",10,3,15,8);Rect(g,"#EBCBE4",13,4,5,1);Eye(g,14,12);Eye(g,25,12);Rect(g,"#9E638F",20,17,2,2);Rect(g,"#F7C3CD",11,18,4,1);Rect(g,"#F7C3CD",26,18,4,1);
                }else if(kind==PetKind.Jellyfish){
                    for(int i=0;i<6;i++){int x=10+i*4;int wave=(i%2==0?pose:-pose);Line(g,"#A991C9",x,13,x+wave,20,2);Line(g,"#B9A0D6",x+wave,20,x-wave,25,2);Line(g,"#8F73BC",x-wave,25,x+wave,31,1);}
                    Oval(g,"#84689F",4,1,32,23);Oval(g,"#B4A2DA",5,2,30,21);Oval(g,"#D4C2EC",9,3,22,12);Rect(g,"#F5D9ED",14,5,7,2);Rect(g,"#C8A9DD",5,14,30,4);Rect(g,"#E5C4E4",7,15,26,2);Rect(g,"#A783C0",9,18,22,2);Eye(g,13,11);Eye(g,25,11);Rect(g,"#AA73A0",19,15,2,1);
                }else if(kind==PetKind.Shrimp){
                    Poly(g,"#B86A64",1,15+pose,9,11,11,17,7,22+pose,0,24+pose,4,19+pose);Poly(g,"#F3A18D",2,16+pose,9,13,9,18,4,23+pose,5,19+pose);
                    for(int i=0;i<5;i++){int x=7+i*4,y=18-(int)(Math.Sin(i*.44)*7);Oval(g,"#B76761",x,y,10,12);Oval(g,"#EF9C87",x+1,y+1,8,10);Rect(g,"#FFD3AE",x+2,y+3,2,6);Line(g,"#A95D61",x+3,y+9,x+2+pose,y+15);}
                    Oval(g,"#C4766F",24,7,15,17);Oval(g,"#F6B19B",25,8,13,15);Rect(g,"#FEE0BC",28,9,6,2);Eye(g,32,11);Line(g,"#E9A79A",35,8,39,2+pose);Line(g,"#E9A79A",34,8,38,0);Line(g,"#D78A7E",31,21,36,27+pose);Line(g,"#D78A7E",28,22,32,29+pose);
                }else if(kind==PetKind.OceanSunfish){
                    // Tall paired fins and a blunt rear edge give the mola its silhouette.
                    Poly(g,"#466275",13,10,15+pose,0,19+pose,2,23,10);
                    Poly(g,"#87ADBF",15,10,16+pose,2,18+pose,3,21,10);
                    Poly(g,"#466275",12,21,16+pose,31,20+pose,29,23,21);
                    Poly(g,"#729EAF",14,21,17+pose,29,19+pose,28,21,21);
                    Poly(g,"#466275",7,9,10,10,10,23,6,24,3,21,4,19,2,17,4,14,3,12);
                    Poly(g,"#7096A7",6,11,9,12,9,22,6,22,5,19,4,17,6,14,5,13);
                    Oval(g,"#466275",7,6,29,22);
                    Oval(g,"#8BAEBE",8,7,27,20);
                    Oval(g,"#B4CFD7",10,8,22,15);
                    Oval(g,"#D8E6E2",16,16,17,10);
                    Poly(g,"#638799",18,16,23,16,20,20,15,21,16,18);
                    Line(g,"#A1C1CA",17,18,21,17);
                    Rect(g,"#DDEBE7",13,10,5,1);
                    Eye(g,28,12);
                    Rect(g,"#466275",33,18,2,2);
                    Rect(g,"#E5EAE2",34,17,2,1);
                }
            }return bmp;
        }
        public PetArt(){foreach(PetKind kind in PetSettings.Choices){if(kind==PetKind.Puffer)continue;var sprites=new Bitmap[6];for(int i=0;i<3;i++){sprites[i]=DrawSprite(kind,i-1);sprites[i+3]=(Bitmap)sprites[i].Clone();sprites[i+3].RotateFlip(RotateFlipType.RotateNoneFlipX);}frames[kind]=sprites;}}
        public void DrawPortrait(Graphics graphics, PetKind kind, Rectangle area, int pose) {
            Bitmap frame = kind == PetKind.Puffer ? puffer.GetFrame(pose, false) : frames[kind][pose + 1];
            float scale = Math.Min(area.Width / (float)frame.Width, area.Height / (float)frame.Height);
            int width = (int)Math.Round(frame.Width * scale), height = (int)Math.Round(frame.Height * scale);
            var destination = new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
            graphics.DrawImage(frame, destination, 0, 0, frame.Width, frame.Height, GraphicsUnit.Pixel);
        }
        public RectangleF Bounds(PufferMotion motion,PetKind kind){var b=motion.Bounds;if(kind==PetKind.Puffer)return b;float w=b.Width,h=b.Height;if(kind==PetKind.Axolotl||kind==PetKind.Shrimp){w*=1.1f;h*=.8f;}else if(kind==PetKind.Octopus||kind==PetKind.Jellyfish){w=h*.9f;}else if(kind==PetKind.OceanSunfish){w=h*1.25f;}return new RectangleF(b.X+(b.Width-w)/2,b.Y+(b.Height-h)/2,w,h);}
        public void Draw(Graphics g,PufferMotion motion,PetKind kind,int width,int height){if(kind==PetKind.Puffer){puffer.Draw(g,motion,width,height);return;}var b=Bounds(motion,kind);double x=width/(double)AquariumArt.W,y=height/(double)AquariumArt.H;var dest=new Rectangle((int)Math.Round(b.X*x),(int)Math.Round(b.Y*y),Math.Max(1,(int)Math.Round(b.Width*x)),Math.Max(1,(int)Math.Round(b.Height*y)));bool flip=motion.FacingLeft&&kind!=PetKind.Octopus&&kind!=PetKind.Jellyfish;var frame=frames[kind][(flip?3:0)+motion.TailPose+1];g.DrawImage(frame,dest,0,0,frame.Width,frame.Height,GraphicsUnit.Pixel);}
        public void Dispose(){puffer.Dispose();foreach(var set in frames.Values)foreach(var frame in set)frame.Dispose();}
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Taskquarium {
    internal enum PetKind { Puffer, Clownfish, Axolotl, Octopus, Jellyfish, Shrimp, OceanSunfish, Stegosaurus, Brachiosaurus, Allosaurus, Pachycephalosaurus }
    internal static class PetSettings {
        public static readonly PetKind[] Choices=(PetKind[])Enum.GetValues(typeof(PetKind));
        public static bool IsDinosaur(PetKind kind){return kind==PetKind.Stegosaurus||kind==PetKind.Brachiosaurus||kind==PetKind.Allosaurus||kind==PetKind.Pachycephalosaurus;}
        public static bool EatsLeaves(PetKind kind){return kind==PetKind.Stegosaurus||kind==PetKind.Brachiosaurus;}
        public static string Name(PetKind kind){return kind==PetKind.OceanSunfish?"Ocean Sunfish":kind.ToString();}
        private static string DirectoryPath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Taskquarium");}}
        private static string Read(string file){try{return File.ReadAllText(Path.Combine(DirectoryPath,file)).Trim();}catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}}
        private static void Write(string file,string value){try{Directory.CreateDirectory(DirectoryPath);File.WriteAllText(Path.Combine(DirectoryPath,file),value);}catch(IOException){}catch(UnauthorizedAccessException){}}
        public static bool LoadJurassic(){return Read("habitat.txt")=="Jurassic";}
        public static void SaveJurassic(bool jurassic){Write("habitat.txt",jurassic?"Jurassic":"Aquarium");}
        public static PetKind Load(bool jurassic){
            PetKind kind;
            if(Enum.TryParse(Read(jurassic?"dinosaur.txt":"pet.txt"),true,out kind)&&Enum.IsDefined(typeof(PetKind),kind)&&IsDinosaur(kind)==jurassic)return kind;
            return jurassic?PetKind.Stegosaurus:PetKind.Puffer;
        }
        public static void Save(PetKind kind){Write(IsDinosaur(kind)?"dinosaur.txt":"pet.txt",kind.ToString());}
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
                }else if(PetSettings.IsDinosaur(kind)){
                    DrawDinosaur(g,kind,pose);
                }
            }return bmp;
        }
        public PetArt(){foreach(PetKind kind in PetSettings.Choices){if(kind==PetKind.Puffer)continue;var sprites=new Bitmap[6];for(int i=0;i<3;i++){sprites[i]=DrawSprite(kind,i-1);sprites[i+3]=(Bitmap)sprites[i].Clone();sprites[i+3].RotateFlip(RotateFlipType.RotateNoneFlipX);}frames[kind]=sprites;}}
        private static void DrawDinosaur(Graphics g, PetKind kind, int pose) {
            if(kind==PetKind.Stegosaurus){
                Poly(g,"#583E32",16-pose,23,21-pose,24,20-pose,29,22-pose,30,16-pose,31);
                Poly(g,"#583E32",28+pose,23,32+pose,24,32+pose,28,34+pose,29,28+pose,30);
                Poly(g,"#523940",3,13+pose,4,8+pose,7,14+pose,7,8+pose,10,15+pose,11,10,14,8,17,13,17,7,20,3,23,5,24,13,26,6,29,7,31,16,34,13,36,19,31,23,12,22);
                Poly(g,"#A55749",12,15,12,11,14,9,17,15,18,8,20,4,22,6,23,15,27,7,29,9,30,17,34,14,35,19,29,21);
                Poly(g,"#F6BE75",13,12,14,10,16,13,15,14,13,14);
                Poly(g,"#EFAB69",18,11,20,5,22,7,22,11,20,10);
                Poly(g,"#EEA26C",26,13,27,8,29,10,29,14,27,12);
                Poly(g,"#59452E",1,13+pose,8,18+pose,13,17,17,14,26,14,31,17,34,20,38,20,40,23,39,26,34,27,29,25,23,27,13,26,8,23,3,20);
                Poly(g,"#879051",2,15+pose,9,20+pose,14,18,18,15,25,15,30,18,33,21,38,21,39,23,38,25,34,26,28,23,24,26,14,25,9,22);
                Poly(g,"#BEA56C",13,22,17,19,25,19,29,22,25,25,17,24);
                Line(g,"#D3B883",17,16,25,16);
                Poly(g,"#596441",13,23,19,23,18+pose,27,20+pose,30,19+pose,31,13+pose,31,13+pose,28);
                Poly(g,"#9C9B5D",13,24,17,24,16+pose,28,18+pose,30,14+pose,30);
                Poly(g,"#576043",25,23,29,23,28-pose,28,30-pose,31,25-pose,31);
                Rect(g,"#F6DCA0",36,22,2,2);Rect(g,"#2D3029",37,22,1,2);
            }else if(kind==PetKind.Brachiosaurus){
                Poly(g,"#395254",14-pose,22,18-pose,22,19-pose,28,21-pose,29,16-pose,30);
                Poly(g,"#395254",25+pose,20,29+pose,22,30+pose,29,32+pose,29,32+pose,31,26+pose,30);
                Poly(g,"#32484C",0,23+pose,7,22+pose,13,16,20,13,25,13,27,8,29,3,34,1,38,2,40,5,39,8,34,10,32,18,29,24,24,27,15,26,8,25,1,25);
                Poly(g,"#558E85",1,24+pose,8,23+pose,14,17,20,14,26,14,29,8,30,4,34,2,37,3,39,5,38,7,33,9,31,17,28,23,23,25,15,25,8,24);
                Poly(g,"#9ABD9E",12,22,18,19,23,19,27,16,30,8,33,7,32,13,30,20,27,24,23,26,16,25);
                Line(g,"#A2C2A6",16,17,23,15);Line(g,"#7FAF9B",28,11,31,4);
                Poly(g,"#426C66",10,22,16,22,16+pose,28,19+pose,30,18+pose,31,12+pose,31,12+pose,28);
                Poly(g,"#74A58E",11,23,14,23,15+pose,28,17+pose,30,13+pose,30);
                Poly(g,"#416D67",23,21,28,20,27-pose,28,30-pose,31,24-pose,31,23-pose,28);
                Line(g,"#81AC92",24,23,25-pose,28);
                Rect(g,"#E6D6A3",34,4,2,2);Rect(g,"#203537",35,4,1,2);
                Rect(g,"#B2CFAB",37,6,2,1);Rect(g,"#3D706A",19,17,2,1);Rect(g,"#3D706A",22,16,2,1);
            }else if(kind==PetKind.Pachycephalosaurus){
                int head=pose==1?6:0, stride=pose==-1?-2:1;
                Poly(g,"#44374A",0,17,9,20,14,16,20,12,26,12,29,8+head,33,5+head,38,6+head,40,10+head,39,15+head,32,18+head,27,22,22,24,14,24,7,23);
                Poly(g,"#886580",2,18,10,21,15,17,20,13,26,13,30,9+head,35,8+head,38,10+head,38,14+head,31,16+head,26,21,21,23,14,23,8,22);
                Poly(g,"#D19178",27,11+head,28,7+head,31,4+head,36,4+head,39,7+head,39,10+head,34,9+head,30,12+head);
                Poly(g,"#F6C998",29,7+head,32,4+head,35,4+head,37,6+head,32,6+head,30,9+head);
                Poly(g,"#BC8B88",12,20,17,16,24,15,28,13+head,30,16+head,25,20,21,23,15,23);
                Poly(g,"#48384A",16,21,23,20,24,25,22+stride,27,22+stride,29,26+stride,29,26+stride,31,19+stride,31,18+stride,27,20,25);
                Poly(g,"#A37B91",17,21,22,21,22,25,20+stride,27,21+stride,30,23+stride,30,20+stride,30,19+stride,28,20,25);
                Line(g,"#65455A",25,19,28,21);Line(g,"#65455A",28,21,30,20);
                Rect(g,"#FFE9C6",35,11+head,3,2);Rect(g,"#332933",37,11+head,1,2);
                Rect(g,"#65455A",36,15+head,3,1);Rect(g,"#DFAC92",17,17,2,1);
                Line(g,"#E8AB94",30,7+head,36,5+head);
                Poly(g,"#694B66",9,21,14,18,16,20,13,22);
                Rect(g,"#62475D",26,13+head,1,2);Rect(g,"#F7D7A3",32,5+head,2,1);
                Rect(g,"#EAC4AC",21+stride,30,1,1);
            }else{
                int head=pose<0?4:pose>0?2:0;
                int jaw=pose>0?3:0, stride=pose*3;
                Poly(g,"#493437",17,19,22,19,23-stride,24,20-stride,27,23-stride,29,16-stride,30,16-stride,26);
                Poly(g,"#433137",0,11+head,8,14+head,14,13,19,11,24,13,27,7+head,30,5+head,32,2+head,34,5+head,39,5+head,40,9+head,38,11+head,38,13+head+jaw,32,15+head+jaw,29,13+head,26,21,21,24,15,23,8,20,2,16+head);
                Poly(g,"#A75344",1,12+head,9,16+head,15,14,20,12,24,14,28,8+head,31,6+head,32,4+head,34,6+head,38,6+head,39,9+head,36,11+head,37,13+head+jaw,32,14+head+jaw,28,12+head,25,21,20,23,14,22,8,19);
                Poly(g,"#DB986B",11,19,17,16,23,16,27,13+head,30,13+head,27,17+head,25,21,20,23,14,21);
                Line(g,"#DA8960",10,16+head,18,13);Line(g,"#E19A6B",28,8+head,32,6+head);
                Poly(g,"#75414A",15,14,17,13,18,18,17,20,16,17);
                Poly(g,"#75414A",20,13,22,13,22,17,21,20,20,16);
                Poly(g,"#653C40",18,18,23,18,25+stride,23,23+stride,27,26+stride,29,25+stride,31,18+stride,31,18+stride,27,20+stride,24);
                Poly(g,"#BA6954",19,18,22,19,23+stride,23,21+stride,27,24+stride,30,20+stride,30,19+stride,27,21+stride,24);
                Line(g,"#693F41",26,17,29,19);Line(g,"#EFAC82",29,19,31,18);
                Rect(g,"#F3CE79",33,7+head,3,2);Rect(g,"#301F29",35,7+head,1,2);
                if(jaw>0){
                    PolygonMouth(g,head);
                }else Line(g,"#493039",32,11+head,38,10+head);
            }
        }
        private static void PolygonMouth(Graphics g,int head){
            Poly(g,"#493039",31,11+head,38,10+head,37,13+head,33,14+head);
            Rect(g,"#F9E1B4",34,11+head,1,2);
            Rect(g,"#F9E1B4",36,11+head,1,1);
        }
        public void DrawPortrait(Graphics graphics, PetKind kind, Rectangle area, int pose) {
            Bitmap frame = kind == PetKind.Puffer ? puffer.GetFrame(pose, false) : frames[kind][pose + 1];
            float scale = Math.Min(area.Width / (float)frame.Width, area.Height / (float)frame.Height);
            int width = (int)Math.Round(frame.Width * scale), height = (int)Math.Round(frame.Height * scale);
            var destination = new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
            graphics.DrawImage(frame, destination, 0, 0, frame.Width, frame.Height, GraphicsUnit.Pixel);
        }
        public RectangleF Bounds(PufferMotion motion,PetKind kind){
            var b=motion.Bounds;
            if(PetSettings.IsDinosaur(kind)){
                float height=b.Height*1.26f,width=height*1.25f;
                if(kind==PetKind.Allosaurus){
                    double shifted=motion.Phase+Math.PI/2;
                    double progress=PredatorProgress(motion);
                    double leg=Math.Floor(shifted/Math.PI);
                    // The stride gathers speed late in each pass and eases to a stop before turning.
                    double angle=(leg+progress*progress)*Math.PI;
                    float center=78-(float)Math.Cos(angle)*35;
                    float bounce=progress>.65?(float)(Math.Abs(Math.Sin(motion.Age*15))*Math.Sin((progress-.65)/.35*Math.PI)*2):0;
                    return new RectangleF(center-width/2,JurassicArt.Ground-height-bounce,width,height);
                }
                if(kind==PetKind.Pachycephalosaurus){
                    float contact=JurassicArt.StumpX-1-width*.45f;
                    float center=Math.Min(b.X+b.Width/2,contact-6);
                    double phase=motion.Phase%(Math.PI*2);
                    double charge=Math.Max(0,Math.Min(1,Math.Min((phase-.74)/.44,(1.53-phase)/.29)));
                    return new RectangleF(center+(contact-center)*(float)charge-width/2,JurassicArt.Ground-height,width,height);
                }
                return new RectangleF(b.X+(b.Width-width)/2,JurassicArt.Ground-height,width,height);
            }
            if(kind==PetKind.Puffer)return b;
            float w=b.Width,h=b.Height;
            if(kind==PetKind.Axolotl||kind==PetKind.Shrimp){w*=1.1f;h*=.8f;}else if(kind==PetKind.Octopus||kind==PetKind.Jellyfish){w=h*.9f;}else if(kind==PetKind.OceanSunfish){w=h*1.25f;}
            return new RectangleF(b.X+(b.Width-w)/2,b.Y+(b.Height-h)/2,w,h);
        }
        private static double PredatorProgress(PufferMotion motion){
            return ((motion.Phase+Math.PI/2)%Math.PI)/Math.PI;
        }
        public void Draw(Graphics g,PufferMotion motion,PetKind kind,int width,int height){
            if(kind==PetKind.Puffer){puffer.Draw(g,motion,width,height);return;}
            var b=Bounds(motion,kind);double x=width/(double)AquariumArt.W,y=height/(double)AquariumArt.H;
            var dest=new Rectangle((int)Math.Round(b.X*x),(int)Math.Round(b.Y*y),Math.Max(1,(int)Math.Round(b.Width*x)),Math.Max(1,(int)Math.Round(b.Height*y)));
            bool flip=motion.FacingLeft&&kind!=PetKind.Octopus&&kind!=PetKind.Jellyfish;
            int pose=motion.TailPose;
            if(kind==PetKind.Pachycephalosaurus){
                double phase=motion.Phase%(Math.PI*2);
                pose=phase>=.95&&phase<=1.33?1:Math.Min(0,pose);
            }else if(kind==PetKind.Allosaurus){
                double progress=PredatorProgress(motion);
                pose=progress<.57?-1:((int)(motion.Age*13)%2);
            }
            var frame=frames[kind][(flip?3:0)+pose+1];
            g.DrawImage(frame,dest,0,0,frame.Width,frame.Height,GraphicsUnit.Pixel);
        }
        public void Dispose(){puffer.Dispose();foreach(var set in frames.Values)foreach(var frame in set)frame.Dispose();}
    }
}

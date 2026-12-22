using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Taskquarium {
    internal sealed class JurassicArt : IDisposable {
        public const int Ground = 127;
        public const int StumpX = 139;
        public const string HudBackground = "#302720";
        public const string HudCpu = "#F0AC77";
        public const string HudRam = "#BCCC8D";
        public const string HudText = "#F5E8CA";
        public const string HudDivider = "#76573F";
        public static readonly Rectangle VolcanoHit = new Rectangle(141, 37, 63, 67);
        private const int BrowsePlantX = 126;
        private readonly Bitmap background = new Bitmap(AquariumArt.W, AquariumArt.H, PixelFormat.Format32bppPArgb);
        private readonly Bitmap[] raptors = new Bitmap[6];
        private readonly Rectangle[] raptorHits = new Rectangle[6];
        private readonly AppMemory[] raptorApps = new AppMemory[6];
        private int raptorCount;

        public JurassicArt() {
            using (Graphics g = Graphics.FromImage(background)) {
                g.SmoothingMode = SmoothingMode.None;
                for (int y = 0; y < AquariumArt.H; y += 3) {
                    double blend = Math.Min(y / 112.0, 1);
                    using (var band = new SolidBrush(Color.FromArgb((int)(58 + 168 * blend), (int)(50 + 101 * blend), (int)(72 + 38 * blend)))) {
                        g.FillRectangle(band, 0, y, AquariumArt.W, 3);
                    }
                }

                Oval(g, "#B77769", 99, 16, 64, 61);
                Oval(g, "#D79570", 103, 20, 56, 52);
                Oval(g, "#F9CC83", 108, 24, 46, 46);
                Cloud(g, 23, 42, 38);
                Cloud(g, 81, 49, 56);
                Cloud(g, 195, 40, 39);
                Box(g, "#E7A074", 119, 57, 42, 2);
                Polygon(g, "#8E6062", 0,102, 0,77, 24,62, 44,75, 68,57, 100,83, 121,75, 150,92, 177,83, 205,54, 231,71, 256,63, 256,120, 0,120);
                Polygon(g, "#A6756E", 42,76, 68,57, 99,82, 74,73, 65,64, 57,74);
                Polygon(g, "#AC7770", 177,83, 205,54, 231,71, 214,67, 204,62, 198,74);
                Polygon(g, "#624C52", 108,108, 139,82, 157,60, 161,58, 176,59, 186,73, 206,96, 227,110);
                Polygon(g, "#87645D", 109,108, 139,82, 160,59, 166,63, 152,85, 150,100, 161,109);
                Polygon(g, "#E78D62", 161,59, 175,59, 180,64, 172,63, 168,70, 164,66, 158,70);
                Polygon(g, "#A36E60", 161,64, 165,69, 161,77, 160,86, 154,98, 156,84, 156,75);
                Polygon(g, "#77585B", 180,72, 187,79, 189,87, 202,99, 189,94, 181,84);
                Polygon(g, "#635C50", 0,110, 28,98, 50,108, 74,103, 97,110, 124,105, 155,111, 179,99, 197,105, 218,95, 256,105, 256,128, 0,128);
                Rock(g, 19, 111, 34, 23);
                Rock(g, 244, 114, 34, 23);
                Polygon(g, "#6D7554", 0,112, 43,109, 70,114, 120,113, 160,117, 207,111, 256,115, 256,136, 0,136);
                DrawCreek(g);
                Polygon(g, "#A18859", 0,128, 24,123, 56,126, 83,123, 130,127, 170,125, 202,122, 256,126, 256,160, 0,160);
                Polygon(g, "#746048", 0,146, 35,143, 68,149, 105,144, 147,151, 180,146, 224,142, 256,148, 256,160, 0,160);

                var random = new Random(32);
                string[] soil = { "#AD9566", "#C1A472", "#8B7554", "#74694D" };
                for (int i = 0; i < 100; i++) Box(g, soil[i % soil.Length], random.Next(0, 256), random.Next(129, 158), random.Next(1, 5), 1);
                Rock(g, 71, 153, 26, 12);
                Rock(g, 231, 155, 16, 8);
                DrawFossil(g, 187, 151);
                DrawCycad(g, 27, 127, 21);
                DrawCycad(g, 220, 124, 18);
                Fern(g, 17, 141, 25);
                Fern(g, 235, 140, 32);
                Fern(g, 249, 148, 19);
                Fern(g, 98, 156, 10);
                Fern(g, 197, 156, 11);
                GroundCover(g, 5, 151);
                GroundCover(g, 64, 156);
                GroundCover(g, 210, 157);
                DrawDecorativeNest(g);
            }
            for (int pose = 0; pose < 3; pose++) {
                var sprite = new Bitmap(22, 14, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(sprite)) {
                    int step = pose - 1;
                    Polygon(g,"#30392F",0,3,5,6,9,5,12,5,14,2,19,1,22,3,21,6,17,7,15,10,9,10,5,8);
                    Polygon(g,"#70845C",1,4,6,7,10,6,13,6,15,3,19,2,21,3,20,5,16,6,14,9,9,9,6,8);
                    Polygon(g,"#ACB47D",8,7,13,7,17,4,19,4,16,7,13,9,10,9);
                    Polygon(g,"#465742",9,8,13,8,14+step,11,12+step,13,9+step,13,11+step,11);
                    Polygon(g,"#30392F",11,8,15,8,15-step,11,17-step,12,17-step,13,14-step,13,12-step,11);
                    Box(g,"#F1D687",18,3,1,1);
                }
                raptors[pose] = sprite;
                raptors[pose+3] = (Bitmap)sprite.Clone();
                raptors[pose+3].RotateFlip(RotateFlipType.RotateNoneFlipX);
            }
        }

        private static void DrawDecorativeNest(Graphics g) {
            Oval(g,"#675543",33,137,29,11);
            Oval(g,"#997D53",33,135,28,10);
            Oval(g,"#695543",36,136,22,6);
            DrawDecorativeEgg(g,40,137,-25,"#D9BF8F");
            DrawDecorativeEgg(g,47,135,12,"#E9D8AD");
            DrawDecorativeEgg(g,54,138,32,"#DBC39A");
            Polygon(g,"#816448",33,140,41,143,52,143,61,139,58,144,50,147,40,146,35,144);
            Box(g,"#B19765",38,143,6,1);
            Box(g,"#B19765",50,144,5,1);
        }

        private static void DrawDecorativeEgg(Graphics g,int x,int y,int angle,string shell) {
            GraphicsState state=g.Save();
            try {
                g.TranslateTransform(x,y);
                g.RotateTransform(angle);
                Oval(g,"#76624A",-3,-5,7,10);
                Oval(g,shell,-3,-5,6,9);
                Box(g,"#FFF0CD",-2,-3,1,2);
                Box(g,"#AC8A60",0,0,1,1);
            } finally {
                g.Restore(state);
            }
        }

        internal static int PackSize(TankStats stats) {
            return stats.RamReady ? Math.Max(0,Math.Min(6,(int)Math.Ceiling(stats.Ram*.06))) : 3;
        }

        public bool RaptorAt(PointF point) {
            return RaptorIndex(point)>=0;
        }
        public int RaptorIndex(PointF point) {
            for(int i=raptorCount-1;i>=0;i--)if(raptorHits[i].Contains(Point.Round(point)))return i;
            return -1;
        }
        public RectangleF RaptorBounds(int index) {
            return index>=0&&index<raptorCount?raptorHits[index]:RectangleF.Empty;
        }
        public AppMemory RaptorApp(int index) {
            return index>=0&&index<raptorCount?raptorApps[index]:null;
        }
        public RectangleF AppBounds(string path) {
            for(int i=0;i<raptorCount;i++) {
                if(raptorApps[i]!=null&&StringComparer.OrdinalIgnoreCase.Equals(path,raptorApps[i].Path))return raptorHits[i];
            }
            return RectangleF.Empty;
        }
        public Bitmap CaptureRaptor(int index,double time,out bool headRight) {
            headRight=Math.Cos(RaptorPhase(index,time))>=0;
            return index>=0&&index<raptorCount?(Bitmap)RaptorFrame(index,time).Clone():null;
        }
        private static double RaptorPhase(int index,double time) {
            return time*(1.42+index*.045)+index*1.1;
        }
        private Bitmap RaptorFrame(int index,double time) {
            double phase=RaptorPhase(index,time);
            int pose=(int)(time*10+index)%3;
            return raptors[(Math.Cos(phase)<0?3:0)+pose];
        }

        public void Draw(Graphics graphics, Rectangle destination, TankStats stats, double time, PetKind kind, PufferMotion motion, int heldRaptor=-1, AppMemory[] apps=null) {
            graphics.DrawImage(background, destination, 0, 0, AquariumArt.W, AquariumArt.H, GraphicsUnit.Pixel);
            GraphicsState saved = graphics.Save();
            try {
                graphics.TranslateTransform(destination.X, destination.Y);
                graphics.ScaleTransform(destination.Width / (float)AquariumArt.W, destination.Height / (float)AquariumArt.H);
                DrawCreekLight(graphics,time);
                DrawFlyers(graphics,time);
                if (kind == PetKind.Pachycephalosaurus) DrawStump(graphics, motion);
                else DrawBrowsePlant(graphics);
                int smoke = 3 + (int)Math.Min(10, Math.Log10(1 + (stats.NetDown + stats.NetUp) / 1400) * 3);
                for (int i = 0; i < smoke; i++) {
                    double age = (time * .55 + i / (double)smoke) % 1;
                    int x = 166 + (int)(age * 31) + (int)(Math.Sin(i * 3) * age * 5);
                    int y = 56 - (int)(age * 35), size = 3 + (int)(age * 5);
                    Oval(graphics, i % 2 == 0 ? "#B28375" : "#D19E84", x, y, size + 2, size);
                }

                raptorCount = PackSize(stats);
                Array.Clear(raptorApps,0,raptorApps.Length);
                if(apps!=null)Array.Copy(apps,raptorApps,Math.Min(apps.Length,raptorCount));
                for (int i = 0; i < raptorCount; i++) {
                    double phase=RaptorPhase(i,time);
                    int x=143+i*12+(int)Math.Round(Math.Sin(phase)*13);
                    int ground=129+i*4;
                    int width=17+i%3, height=11+i%3;
                    int lift=(int)Math.Round(Math.Abs(Math.Sin(time*8+i*2))*2);
                    int top=ground-height-lift;
                    var bounds=new Rectangle(x,top,width,height);
                    if(i!=heldRaptor){
                        Oval(graphics,"#84704F",x+4,ground-1,width-5,3);
                        Bitmap frame=RaptorFrame(i,time);
                        graphics.DrawImage(frame,bounds,0,0,frame.Width,frame.Height,GraphicsUnit.Pixel);
                    }
                    raptorHits[i]=bounds;
                }
            } finally {
                graphics.Restore(saved);
            }
        }

        private static void Cloud(Graphics g,int x,int y,int width) {
            Polygon(g,"#B87E76",x,y,x+7,y-2,x+width/2,y-2,x+width/2+8,y,x+width,y+1,x+width-6,y+3,x+9,y+3);
            Box(g,"#D1927E",x+8,y-1,width/2,1);
        }

        private static void DrawCreek(Graphics g) {
            Polygon(g,"#807857",0,117,30,115,58,118,82,115,104,117,132,118,151,121,177,118,206,113,235,116,256,114,256,122,216,123,184,126,151,125,116,123,86,122,52,123,23,120,0,121);
            Polygon(g,"#708C80",0,118,29,116,58,119,84,116,103,118,131,119,152,122,177,119,207,114,234,117,256,115,256,119,231,121,210,120,178,124,153,125,117,122,83,121,58,122,27,119,0,120);
            Box(g,"#A4AE87",40,119,13,1);
            Box(g,"#9BB299",86,118,19,1);
            Box(g,"#B5BD95",150,122,10,1);
            Box(g,"#A1B09A",210,116,16,1);
        }

        private static void DrawCreekLight(Graphics g,double time) {
            Box(g,"#C0C5A0",84+(int)(Math.Sin(time*.85)*4),119,7,1);
            Box(g,"#B6C4A6",195+(int)(Math.Sin(time*.77+1)*4),119,6,1);
            Box(g,"#9BA98B",21+(int)(Math.Sin(time*.8+2)*3),118,6,1);
        }

        private static void DrawFlyers(Graphics g,double time) {
            int x=46+(int)(Math.Sin(time*.21)*20);
            int y=37+(int)(Math.Sin(time*.67)*3);
            int wing=(int)(Math.Sin(time*2.6)*2);
            Polygon(g,"#805D63",x-9,y+wing,x-4,y-3,x,y-1,x+4,y-3,x+9,y+wing,x+4,y-1,x,y+1,x-4,y-1);
            Polygon(g,"#A36F6D",x-17,y+6,x-13,y+3+wing,x-9,y+5,x-6,y+3+wing,x-3,y+5,x-9,y+7);
        }

        private static void Rock(Graphics g,int x,int floor,int width,int height) {
            int left=x-width/2, top=floor-height;
            Polygon(g,"#62564D",left,floor,left+2,top+height/3,left+width/3,top,left+width-7,top+2,left+width,top+height/2,left+width,floor);
            Polygon(g,"#8F7660",left+2,top+height/3,left+width/3,top,left+width-7,top+2,left+width-5,top+height/2,left+width/3,top+height/2);
            Polygon(g,"#A68A6D",left+4,top+height/3,left+width/3,top+1,left+width-8,top+3,left+width-10,top+4,left+width/3,top+3);
            Box(g,"#AA896C",left+4,floor-4,width/3,1);
            Box(g,"#7A6B55",left+width/2,floor-3,width/3,1);
        }

        private static void DrawCycad(Graphics g,int x,int y,int height) {
            int crown=y-height+4;
            Polygon(g,"#554E3C",x-3,y,x-1,crown,x+3,crown,x+4,y);
            for (int i=3;i<height-3;i+=4) Box(g,"#8D7452",x-1,y-i,4,1);
            for (int side=-1;side<=1;side+=2) {
                Polygon(g,"#495D43",x,crown,x+side*7,crown-8,x+side*14,crown-7,x+side*17,crown-3,x+side*10,crown-5,x+side*5,crown-2);
                Polygon(g,"#687B50",x,crown+1,x+side*8,crown-4,x+side*16,crown-2,x+side*20,crown+3,x+side*12,crown+1,x+side*5,crown+3);
                Polygon(g,"#809058",x,crown,x+side*7,crown-4,x+side*14,crown-3,x+side*10,crown-1,x+side*5,crown+1);
                Polygon(g,"#566B43",x,crown+2,x+side*10,crown+1,x+side*14,crown+6,x+side*6,crown+4);
            }
            Polygon(g,"#94A064",x-2,crown,x-5,crown-9,x-2,crown-11,x+2,crown-4,x+4,crown);
        }

        private static void GroundCover(Graphics g,int x,int ground) {
            Polygon(g,"#655D40",x,ground,x+3,ground-6,x+6,ground-2,x+9,ground-8,x+11,ground-3,x+14,ground-5,x+17,ground+1);
            Box(g,"#B39B62",x+2,ground-5,2,1);
            Box(g,"#C6AB6C",x+8,ground-7,2,1);
            Box(g,"#B7955E",x+13,ground-3,2,1);
        }

        private static void DrawFossil(Graphics g,int x,int y) {
            Oval(g,"#7C6A52",x-9,y-6,20,12);
            Oval(g,"#C19E71",x-7,y-6,15,10);
            Oval(g,"#E2C295",x-5,y-5,10,7);
            Polygon(g,"#9A7959",x-4,y,x-4,y-2,x-2,y-4,x+3,y-4,x+5,y-2,x+4,y+1,x+1,y+2,x-1,y+1,x-1,y-1,x+2,y-2,x+3,y-1,x+1,y,x+2,y+1,x+4,y,x+4,y-2,x+2,y-3,x-2,y-3);
        }

        private static void DrawStump(Graphics g, PufferMotion motion) {
            double progress = (motion.Phase % (Math.PI * 2) - 1.18) / .35;
            bool impact = progress >= 0 && progress < 1;
            int shake = impact ? (int)Math.Round(Math.Sin(progress * 15) * 3 * (1 - progress)) : 0;
            int x = StumpX + shake;
            Polygon(g,"#4B3D35",x,88,x+5,83,x+15,84,x+19,89,x+16,120,x+21,127,x+12,125,x+8,128,x+1,126,x-3,127,x+1,120);
            Polygon(g,"#896445",x+2,88,x+7,85,x+16,87,x+17,90,x+14,121,x+17,125,x+10,123,x+3,125,x+3,118);
            Oval(g,"#C09565",x+2,84,15,7);
            Oval(g,"#9F754E",x+6,85,8,3);
            Box(g,"#6E503C",x+7,93,2,21);
            Box(g,"#AC8053",x+11,92,2,27);
            if(impact){
                int y=Ground-(int)(motion.Bounds.Height*1.26*.69);
                Box(g,"#F8D88D",x-4-(int)(progress*9),y-4-(int)(progress*6),2,2);
                Box(g,"#D7AB75",x+3+(int)(progress*8),y+2+(int)(progress*5),3,2);
                Box(g,"#F8D88D",x+1+(int)(progress*4),y-9-(int)(progress*4),2,1);
            }
        }

        private static void DrawBrowsePlant(Graphics g) {
            Polygon(g, "#58523D", 122,128, 125,104, 128,86, 130,68, 133,68, 131,94, 129,114, 128,127);
            for (int i = 0; i < 6; i++) {
                int y = 73 + i * 8;
                int stem = 131 - i;
                Polygon(g, "#556B47", stem,y+6, BrowsePlantX-6,y, BrowsePlantX-8,y-4, stem-3,y-1, stem+1,y+3);
                Polygon(g, "#8E9C62", stem,y+3, BrowsePlantX-7,y-4, BrowsePlantX-2,y-4, stem-2,y-1);
                Polygon(g, "#637A4D", stem,y+8, stem+8,y+1, stem+14,y-1, stem+12,y+5, stem+2,y+10);
                Polygon(g, "#9CA76D", stem+4,y+6, stem+8,y+1, stem+13,y-1, stem+10,y+3);
            }
        }

        public void DrawFeeding(Graphics graphics, Rectangle destination, PetKind kind, PufferMotion motion, RectangleF dinosaur) {
            if (!PetSettings.EatsLeaves(kind) || motion.FacingLeft) return;
            float mouthX = dinosaur.Left + dinosaur.Width * (kind == PetKind.Brachiosaurus ? .92f : .94f);
            float mouthY = dinosaur.Top + dinosaur.Height * (kind == PetKind.Brachiosaurus ? .20f : .70f);
            if (Math.Abs(mouthX - BrowsePlantX) > 7 || mouthY < 66 || mouthY > 122) return;

            double phase = (motion.Age * 2.4) % 1;
            int x = (int)Math.Round(mouthX), y = (int)Math.Round(mouthY);
            GraphicsState saved = graphics.Save();
            try {
                graphics.TranslateTransform(destination.X, destination.Y);
                graphics.ScaleTransform(destination.Width / (float)AquariumArt.W, destination.Height / (float)AquariumArt.H);
                int tip = x + (int)Math.Round(4 * (1 - phase));
                if (phase < .72) {
                    Polygon(graphics, "#5F7842", x-2,y+1, tip+4,y-5, tip+4,y-1, x+1,y+3);
                    Polygon(graphics, "#B4C47B", x-1,y, tip+3,y-5, tip+3,y-2, x+1,y+1);
                }
                Box(graphics, "#C1C980", x+3-(int)(phase*5), y+2+(int)(phase*5), 2, 1);
            } finally {
                graphics.Restore(saved);
            }
        }

        private static void Fern(Graphics g, int x, int y, int height) {
            Box(g, "#425A40", x - 1, y - height, 3, height);
            for (int direction = -1; direction <= 1; direction += 2) {
                for (int i = 0; i < 3; i++) {
                    int tip = x + direction * (height / 2 + i * 3), top = y - height - 1 + i * 6;
                    Polygon(g, "#425A40", x, top + 6, tip, top, tip + direction * 2, top + 4, x, top + 10);
                    Polygon(g, "#889661", x, top + 6, tip, top, tip + direction, top + 2, x, top + 8);
                }
            }
        }

        private static void Box(Graphics g, string color, int x, int y, int width, int height) {
            using (var brush = new SolidBrush(ColorTranslator.FromHtml(color))) g.FillRectangle(brush, x, y, width, height);
        }

        private static void Oval(Graphics g, string color, int x, int y, int width, int height) {
            using (var brush = new SolidBrush(ColorTranslator.FromHtml(color))) g.FillEllipse(brush, x, y, width, height);
        }

        private static void Polygon(Graphics g, string color, params int[] coordinates) {
            var points = new Point[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Point(coordinates[i * 2], coordinates[i * 2 + 1]);
            using (var brush = new SolidBrush(ColorTranslator.FromHtml(color))) g.FillPolygon(brush, points);
        }

        public void Dispose() { background.Dispose(); foreach(Bitmap sprite in raptors)sprite.Dispose(); }
    }
}

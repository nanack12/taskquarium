using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Taskquarium {
    internal sealed partial class TankForm {
        private enum CreatureKind { Pet, AppFish, SchoolFish, Raptor }
        private sealed class Grip {
            public CreatureKind Kind;
            public int Index;
            public string AppPath;
            public string AppName;
            public AppMemory App;
            public Point Press;
            public PointF Pointer, Release;
            public RectangleF LastBounds;
            public double PressedAt, ReleasedAt;
            public bool Falling,HeadRight;
            public Bitmap Portrait;
        }

        private readonly Timer gripTimer=new Timer { Interval=16 };
        private Grip grip;
        // A short click remains an inspection gesture.
        private const double HoldDelay=.32, FallDuration=.36, LandingDuration=.24;
        private const float HeldZoom=1.35f;

        private void BeginPointer(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            ResetGrip();
            if(CreatureAt(e.Location,out grip)){
                grip.Press=e.Location;
                grip.Pointer=CreaturePoint(e.Location);
                grip.PressedAt=clock.Elapsed.TotalSeconds;
                Capture=true;
                gripTimer.Start();
            }else Down(sender,e);
            Invalidate();
        }

        private PointF CreaturePoint(Point point){
            return new PointF(point.X*AquariumArt.W/(float)Math.Max(1,Width),point.Y*AquariumArt.H/(float)TankHeight);
        }

        private bool CreatureAt(Point screenPoint,out Grip target){
            target=null;
            if(screenPoint.Y<TankHeight*14/AquariumArt.H||screenPoint.Y>=TankHeight||popup.Contains(screenPoint))return false;
            PointF point=CreaturePoint(screenPoint);
            if(petArt.Bounds(pufferMotion,petKind).Contains(point)){
                if(!jurassic)target=new Grip{Kind=CreatureKind.Pet};
                return target!=null;
            }
            if(jurassic) {
                int raptor=jurassicArt.RaptorIndex(point);
                if(raptor>=0){
                    AppMemory app=jurassicArt.RaptorApp(raptor);
                    target=new Grip{Kind=CreatureKind.Raptor,Index=raptor,AppPath=app==null?null:app.Path,AppName=app==null?"System RAM":app.Name,App=app};
                }
            }else if(!art.CrabHit.Contains(point)&&!art.JellyHit.Contains(point)){
                AppMemory app=art.AppAt(point);
                if(app!=null)target=new Grip{Kind=CreatureKind.AppFish,AppPath=app.Path,AppName=app.Name,App=app};
                else{
                    int school=art.FishHits.FindLastIndex(bounds=>bounds.Contains(point));
                    if(school>=0)target=new Grip{Kind=CreatureKind.SchoolFish,Index=school};
                }
            }
            return target!=null;
        }

        private RectangleF GripBounds(Grip target){
            switch(target.Kind){
                case CreatureKind.Pet: return petArt.Bounds(pufferMotion,petKind);
                case CreatureKind.AppFish: return art.AppBounds(target.AppPath);
                case CreatureKind.Raptor: return jurassicArt.RaptorBounds(target.Index);
                default: return target.Index<art.FishHits.Count?art.FishHits[target.Index]:RectangleF.Empty;
            }
        }

        private void TickGrip(){
            if(grip==null)return;
            double now=clock.Elapsed.TotalSeconds;
            if(grip.Falling&&now-grip.ReleasedAt>=FallDuration+LandingDuration){
                ResetGrip();
            }else if(grip.Portrait==null&&now-grip.PressedAt>=HoldDelay){
                grip.LastBounds=GripBounds(grip);
                if(grip.LastBounds.IsEmpty){ResetGrip();Capture=false;return;}
                if(grip.Kind==CreatureKind.Pet){
                    grip.Portrait=new Bitmap(40,32,PixelFormat.Format32bppPArgb);
                    using(var g=Graphics.FromImage(grip.Portrait)){
                        g.InterpolationMode=InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        petArt.DrawPortrait(g,petKind,new Rectangle(0,0,40,32),pufferMotion.TailPose);
                    }
                    grip.HeadRight=!pufferMotion.FacingLeft;
                    if(!grip.HeadRight)grip.Portrait.RotateFlip(RotateFlipType.RotateNoneFlipX);
                }else if(grip.Kind==CreatureKind.Raptor)grip.Portrait=jurassicArt.CaptureRaptor(grip.Index,animationTime,out grip.HeadRight);
                else grip.Portrait=art.CaptureFish(grip.AppPath,grip.Index,animationTime,out grip.HeadRight);
                if(grip.Portrait==null){ResetGrip();Capture=false;return;}
                ClearDetails();
            }
            if(grip==null||grip.Portrait!=null)Invalidate();
        }

        private bool MoveGrip(Point point){
            if(grip==null||grip.Falling)return false;
            grip.Pointer=CreaturePoint(point);
            Cursor=Cursors.Hand;
            if(grip.Portrait!=null)Invalidate();
            return true;
        }

        private void EndPointer(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(grip!=null&&!grip.Falling){
                Point press=grip.Press;
                if(grip.Portrait!=null){
                    grip.Pointer=CreaturePoint(e.Location);
                    DropCreature();
                }else{
                    Grip tapped=grip;
                    ResetGrip();
                    if(Math.Abs(press.X-e.X)<=8&&Math.Abs(press.Y-e.Y)<=8){
                        if(tapped.AppPath!=null){
                            var app=Array.Find(processFish.Slots,value=>value!=null&&StringComparer.OrdinalIgnoreCase.Equals(value.Path,tapped.AppPath));
                            if(app!=null)InspectApp(app);
                        }else if(tapped.Kind==CreatureKind.Raptor){
                            selected=selected=="Raptor pack / Memory"?"":"Raptor pack / Memory";
                            Invalidate();
                        }else Down(sender,new MouseEventArgs(e.Button,e.Clicks,press.X,press.Y,e.Delta));
                    }
                }
            }
            dragging=false;
            Capture=false;
        }

        private void DropCreature(){
            if(grip==null||grip.Falling)return;
            if(grip.Portrait==null){ResetGrip();return;}
            grip.Release=grip.Pointer;
            grip.Falling=true;
            grip.ReleasedAt=clock.Elapsed.TotalSeconds;
            Invalidate();
        }

        private void ResetGrip(){
            gripTimer.Stop();
            if(grip!=null&&grip.Portrait!=null)grip.Portrait.Dispose();
            grip=null;
        }

        private bool IsHeld(CreatureKind kind){
            return grip!=null&&grip.Kind==kind&&grip.Portrait!=null;
        }

        private void DrawGrip(Graphics g,Rectangle scene){
            if(grip==null||grip.Portrait==null)return;
            double now=clock.Elapsed.TotalSeconds;
            RectangleF live=GripBounds(grip);
            if(!live.IsEmpty)grip.LastBounds=live;
            RectangleF home=grip.LastBounds;
            PointF held=grip.Falling?grip.Release:grip.Pointer;
            double elapsed=now-grip.ReleasedAt;
            float t=grip.Falling?(float)Math.Min(1,elapsed/FallDuration):0;
            float width=home.Width*HeldZoom,height=home.Height*HeldZoom;
            float angle=(grip.HeadRight?1:-1)*(grip.Kind==CreatureKind.Raptor?27:57)+(float)Math.Sin(now*8)*6;
            double radians=angle*Math.PI/180;
            float tail=(grip.HeadRight?-.38f:.38f)*width;
            float halfWidth=(float)(Math.Abs(Math.Cos(radians))*width+Math.Abs(Math.Sin(radians))*height)/2;
            float halfHeight=(float)(Math.Abs(Math.Sin(radians))*width+Math.Abs(Math.Cos(radians))*height)/2;
            float x=Math.Max(halfWidth,Math.Min(AquariumArt.W-halfWidth,held.X-(float)Math.Cos(radians)*tail));
            float y=Math.Max(15+halfHeight,Math.Min(AquariumArt.H-halfHeight,held.Y-(float)Math.Sin(radians)*tail));
            if(grip.Falling){
                x+=(home.Left+home.Width/2-x)*t;
                y+=(home.Top+home.Height/2-y)*t*t;
                angle*=1-t;
                width+=(home.Width-width)*t;
                height+=(home.Height-height)*t;
            }
            int header=TankHeight*14/AquariumArt.H;
            var water=new Rectangle(0,header,scene.Width,TankHeight-header);
            GraphicsState state=g.Save();
            try {
                g.SetClip(water,CombineMode.Intersect);
                g.ScaleTransform(scene.Width/(float)AquariumArt.W,scene.Height/(float)AquariumArt.H);
                GraphicsState sprite=g.Save();
                g.TranslateTransform(x,y);
                g.RotateTransform(angle);
                g.DrawImage(grip.Portrait,new RectangleF(-width/2,-height/2,width,height),
                    new RectangleF(0,0,grip.Portrait.Width,grip.Portrait.Height),GraphicsUnit.Pixel);
                g.Restore(sprite);
                if(grip.Falling&&elapsed>=FallDuration)DrawLanding(g,x,home.Bottom,(float)((elapsed-FallDuration)/LandingDuration));
            } finally { g.Restore(state); }
            if(grip.Falling)return;
            float sx=scene.Width/(float)AquariumArt.W,sy=scene.Height/(float)AquariumArt.H;
            var marker=Rectangle.FromLTRB((int)((x-halfWidth)*sx)-2,(int)((y-halfHeight)*sy)-2,
                (int)Math.Ceiling((x+halfWidth)*sx)+2,(int)Math.Ceiling((y+halfHeight)*sy)+2);
            marker.Intersect(water);
            string accent=grip.Kind==CreatureKind.Raptor?"#E5BD85":"#8BE6C2";
            using(var pen=new Pen(C(accent)))DrawCorners(g,pen,marker,5);
            if(grip.AppName!=null)DrawGripLabel(g,water,marker,accent);
        }

        private void DrawGripLabel(Graphics g,Rectangle water,Rectangle marker,string accent){
            const int gap=8,height=47;
            int width=Math.Min(169,water.Width-gap*2);
            if(width<105||water.Height<height+gap)return;
            int x=marker.Right+gap,y=marker.Top;
            if(x+width+gap>water.Right)x=marker.Left-width-gap;
            if(x<water.Left+gap){
                x=marker.Left+(marker.Width-width)/2;
                y=marker.Top-height-gap;
                if(y<water.Top+3)y=marker.Bottom+gap;
            }
            x=Math.Max(water.Left+gap,Math.Min(water.Right-width-gap,x));
            y=Math.Max(water.Top+3,Math.Min(water.Bottom-height-3,y));
            var card=new Rectangle(x,y,width,height);
            Fill(g,jurassic?JurassicArt.HudBackground:"#0D2635",card);
            Stroke(g,accent,card);
            TextRenderer.DrawText(g,grip.AppName,labelFont,new Rectangle(x+8,y+6,width-16,21),C("#E4F2ED"),
                TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
            TextAt(g,"Memory",smallFont,"#A6CBD0",x+8,y+26);
            string value=grip.AppPath==null?Percent(stats.Ram,stats.RamReady):grip.App==null?"--":grip.App.Value;
            RightText(g,value,labelFont,jurassic?JurassicArt.HudText:"#E5F2EF",card.Right-8,y+24);
        }

        private void DrawLanding(Graphics g,float x,float y,float progress){
            bool land=grip.Kind==CreatureKind.Raptor;
            using(var pen=new Pen(Color.FromArgb((int)(200*(1-Math.Min(1,progress))),land?Color.BurlyWood:Color.PaleTurquoise))){
                for(int i=0;i<4;i++){
                    float dx=(i-1.5f)*(3+progress*8),dy=(2+i%2)*progress*4;
                    if(land)g.DrawLine(pen,x+dx,y-dy,x+dx+2,y-dy-1);
                    else g.DrawEllipse(pen,x+dx,y-dy-3,2+i%2,2+i%2);
                }
            }
        }
    }
}

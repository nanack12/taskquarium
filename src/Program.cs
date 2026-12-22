using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;
using System.Security.Principal;

namespace Taskquarium {
    internal sealed partial class TankForm : Form {
        private readonly AquariumArt art=new AquariumArt();
        private readonly JurassicArt jurassicArt=new JurassicArt();
        private readonly PufferMotion pufferMotion=new PufferMotion();
        private readonly PetArt petArt=new PetArt();
        private PetKind petKind=PetKind.Puffer;
        private const int FooterHeight=36;
        private int TankHeight {get{return Math.Max(1,ClientSize.Height-FooterHeight);}}
        private readonly SystemSampler sampler=new SystemSampler();
        private readonly ProcessFish processFish=new ProcessFish();
        private bool samplingApps,appsReady;
        private double lastAppSample=double.NegativeInfinity;
        private AppMemory selectedApp,hoveredApp;
        private readonly Timer animation=new Timer(), sampling=new Timer(), updateTimer=new Timer();
        private readonly TrayMetrics trayMetrics;
        private ToolStripMenuItem updateItem; private ReadyUpdate readyUpdate; private bool checkingUpdate;
        private readonly ContextMenuStrip menu=new ContextMenuStrip();
        private readonly ToolStripMenuItem petMenu=new ToolStripMenuItem("Choose pet");
        private readonly ToolStripMenuItem aquariumTheme=new ToolStripMenuItem("Aquarium");
        private readonly ToolStripMenuItem jurassicTheme=new ToolStripMenuItem("Jurassic");
        private readonly Font titleFont=new Font("Consolas",10,FontStyle.Bold), closeGlyphFont=new Font("Consolas",13,FontStyle.Bold), smallFont=new Font("Segoe UI",9), labelFont=new Font("Segoe UI",10,FontStyle.Bold), detailFont=new Font("Segoe UI",10);
        private TankStats stats;
        private double animationTime=0;
        private bool paused,compact,dragging,jurassic;
        private Point dragStart,windowStart;
        private string selected="";
        private Rectangle closeButton,minButton,menuButton,popup,popupClose;
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private double lastFrame;
        public TankForm(bool testing){
            compact=!testing;
            Text="Taskquarium"; FormBorderStyle=FormBorderStyle.None; ClientSize=compact?new Size(384,276):new Size(512,356); StartPosition=FormStartPosition.Manual; DoubleBuffered=true; TopMost=true; BackColor=Color.FromArgb(11,25,38); AutoScaleMode=AutoScaleMode.None; ShowInTaskbar=true;
            var area=Screen.PrimaryScreen.WorkingArea; Location=new Point(area.Right-Width-22,area.Bottom-Height-22);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint,true);
            stats=sampler.Read();jurassic=!testing&&PetSettings.LoadJurassic();
            petKind=testing?PetKind.Puffer:PetSettings.Load(jurassic);
            animation.Interval=16; animation.Tick+=(s,e)=> { double now=clock.Elapsed.TotalSeconds; double dt=Math.Max(0,Math.Min(.15,now-lastFrame)); lastFrame=now;if(!paused&&WindowState!=FormWindowState.Minimized){animationTime+=dt;pufferMotion.Advance(dt,stats.CpuReady?stats.Cpu:pufferMotion.SmoothedCpu);Invalidate();} };
            sampling.Interval=1000; sampling.Tick+=(s,e)=>RefreshStats();
            var topItem=new ToolStripMenuItem("Always on top");topItem.Checked=true;topItem.Click+=(s,e)=>{TopMost=!TopMost;topItem.Checked=TopMost;};menu.Items.Add(topItem);
            var miniItem=new ToolStripMenuItem("Mini mode"){Checked=compact};miniItem.Click+=(s,e)=>{ToggleCompact();};menu.Items.Add(miniItem);
            Resize+=(s,e)=>miniItem.Checked=compact;
            var pauseItem=new ToolStripMenuItem("Pause animation");pauseItem.Click+=(s,e)=>{paused=!paused;pauseItem.Checked=paused;if(trayMetrics!=null)trayMetrics.SetPaused(paused);Invalidate();};menu.Items.Add(pauseItem);
            menu.Items.Add("Show system stats",null,(s,e)=>{ClearDetails();selected="System overview";Invalidate();});
            var themeMenu=new ToolStripMenuItem("Habitat");
            aquariumTheme.Checked=!jurassic;
            jurassicTheme.Checked=jurassic;
            aquariumTheme.Click+=(s,e)=>SetHabitat(false);
            jurassicTheme.Click+=(s,e)=>SetHabitat(true);
            themeMenu.DropDownItems.AddRange(new[]{aquariumTheme,jurassicTheme});
            menu.Items.Add(themeMenu);
            PopulatePetMenu();
            menu.Items.Add(petMenu);
            var cleanupItem=new ToolStripMenuItem("Clean aquarium...",null,(s,e)=>OpenCleanup());
            menu.Opening+=(s,e)=>cleanupItem.Text=jurassic?"Clean memory...":"Clean aquarium...";
            menu.Items.Add(cleanupItem);
            menu.Items.Add(new ToolStripSeparator());
            updateItem=new ToolStripMenuItem("Check for updates");updateItem.Click+=(s,e)=>UpdateClicked();menu.Items.Add(updateItem);
            menu.Items.Add(new ToolStripMenuItem("Version "+AutoUpdate.CurrentVersion){Enabled=false});
            menu.Items.Add("Exit Taskquarium",null,(s,e)=>Close());
            ContextMenuStrip=menu;
            if(!testing){
                trayMetrics=new TrayMetrics(RestoreFromTray,Close,stats,petArt,petKind);
                VisibleChanged+=(s,e)=>{
                    lastFrame=clock.Elapsed.TotalSeconds;
                    if(!Disposing&&!IsDisposed)animation.Enabled=Visible;
                    if(!Visible)ResetGrip();
                };
                sampling.Start();Shown+=(s,e)=>{trayMetrics.RefreshPlacement();CheckUpdates(false);RefreshProcessFish();};updateTimer.Interval=21600000;updateTimer.Tick+=(s,e)=>CheckUpdates(false);updateTimer.Start();
            }
            gripTimer.Tick+=(s,e)=>TickGrip();
            MouseDown+=BeginPointer;MouseMove+=HandleMove;MouseUp+=EndPointer;
            MouseCaptureChanged+=(s,e)=>{if(!Capture)DropCreature();};
            MouseLeave+=(s,e)=>SetHoveredApp(null);
            MouseDoubleClick+=(s,e)=>{if(e.Y<TankHeight*14/AquariumArt.H&&e.X<Width-110)ToggleCompact();};
            KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){ClearDetails();Invalidate();}};
            FormClosed+=(s,e)=>{animation.Stop();sampling.Stop();updateTimer.Stop();};
        }
        private void SetHabitat(bool useJurassic){
            if(jurassic==useJurassic)return;
            jurassic=useJurassic;
            PetSettings.SaveJurassic(jurassic);
            aquariumTheme.Checked=!jurassic;
            jurassicTheme.Checked=jurassic;
            petKind=PetSettings.Load(jurassic);
            PopulatePetMenu();
            ApplyPet();
            if(trayMetrics!=null)RefreshProcessFish();
        }
        private void PopulatePetMenu(){
            while(petMenu.DropDownItems.Count>0){
                ToolStripItem old=petMenu.DropDownItems[0];
                petMenu.DropDownItems.RemoveAt(0);
                old.Dispose();
            }
            petMenu.Text=jurassic?"Choose dinosaur":"Choose pet";
            foreach(PetKind kind in PetSettings.Choices){
                if(PetSettings.IsDinosaur(kind)!=jurassic)continue;
                var item=new ToolStripMenuItem(PetSettings.Name(kind)){Checked=kind==petKind};
                item.Click+=(s,e)=>{
                    petKind=kind;
                    PetSettings.Save(kind);
                    foreach(ToolStripMenuItem option in petMenu.DropDownItems)option.Checked=option==item;
                    ApplyPet();
                };
                petMenu.DropDownItems.Add(item);
            }
        }
        private void ApplyPet(){
            ResetGrip();
            ClearDetails();
            if(trayMetrics!=null)trayMetrics.SetPet(petKind);
            Invalidate();
        }
        private void UpdateClicked(){
            if(readyUpdate!=null){
                if(MessageBox.Show(this,"Install v"+readyUpdate.Manifest.version+" and restart Taskquarium?","Taskquarium update",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){try{AutoUpdate.StartApply(readyUpdate);Close();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Taskquarium update",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
            }else CheckUpdates(true);
        }
        private async void CheckUpdates(bool manual){
            if(checkingUpdate||readyUpdate!=null)return;checkingUpdate=true;updateItem.Enabled=false;updateItem.Text="Checking for updates...";
            try{readyUpdate=await System.Threading.Tasks.Task.Run(()=>AutoUpdate.CheckAndDownload());if(IsDisposed)return;updateItem.Text=readyUpdate==null?"Check for updates":"Install v"+readyUpdate.Manifest.version+" and restart";if(manual&&readyUpdate==null)MessageBox.Show(this,"You are using the latest version.","Taskquarium");}
            catch(Exception ex){if(!IsDisposed){updateItem.Text="Check failed - retry";if(manual)MessageBox.Show(this,"Could not check for updates.\r\n"+ex.Message,"Taskquarium",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
            finally{checkingUpdate=false;if(!IsDisposed){updateItem.Enabled=true;Invalidate();}}
        }
        private void RefreshStats(){
            stats=sampler.Read();
            if(trayMetrics!=null){trayMetrics.Update(stats);trayMetrics.RefreshPlacement();}
            if(Visible){RefreshProcessFish();Invalidate();}
        }
        private async void RefreshProcessFish(){
            if(samplingApps||clock.Elapsed.TotalSeconds-lastAppSample<4)return;
            samplingApps=true;
            lastAppSample=clock.Elapsed.TotalSeconds;
            try {
                var apps=await System.Threading.Tasks.Task.Run(()=>AppMemorySampler.Sample());
                if(IsDisposed||Disposing)return;
                processFish.Refresh(apps);
                appsReady=true;
                selectedApp=FindCurrentApp(selectedApp);
                hoveredApp=FindCurrentApp(hoveredApp);
                if(grip!=null&&grip.AppPath!=null&&!grip.Falling)
                    grip.App=Array.Find(apps,app=>StringComparer.OrdinalIgnoreCase.Equals(app.Path,grip.AppPath));
                if(Visible)Invalidate();
            } catch(Exception ex) { Debug.WriteLine(ex); }
            finally { samplingApps=false; }
        }
        private AppMemory FindCurrentApp(AppMemory previous){
            return previous==null?null:Array.Find(processFish.Slots,app=>app!=null&&StringComparer.OrdinalIgnoreCase.Equals(app.Path,previous.Path));
        }
        protected override void OnResize(EventArgs e){
            base.OnResize(e);
            if(trayMetrics!=null&&Visible&&WindowState==FormWindowState.Minimized){
                BeginInvoke((MethodInvoker)(()=>{
                    if(!IsDisposed&&Visible&&WindowState==FormWindowState.Minimized)Hide();
                }));
            }
        }
        private void RestoreFromTray(){
            Show();
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            Activate();
            RefreshProcessFish();
        }
        private void ClearDetails(){selected="";selectedApp=null;hoveredApp=null;}
        private void OpenCleanup(){ClearDetails();Invalidate();using(var dialog=new CleanupDialog())dialog.ShowDialog(this);RefreshStats();}
        private void ToggleCompact(){
            compact=!compact; var area=Screen.FromControl(this).WorkingArea; Point old=Location; Size prev=Size; ClientSize=compact?new Size(384,276):new Size(512,356);
            Location=new Point(Math.Max(area.Left,Math.Min(old.X+prev.Width-Width,area.Right-Width)),Math.Max(area.Top,Math.Min(old.Y+prev.Height-Height,area.Bottom-Height)));Invalidate();
        }
        private void Down(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(closeButton.Contains(e.Location)){Close();return;}
            if(minButton.Contains(e.Location)){Hide();return;}
            if(menuButton.Contains(e.Location)){menu.Show(this,new Point(menuButton.X,menuButton.Bottom));return;}
            if(e.Y<TankHeight*14/AquariumArt.H){SetHoveredApp(null);dragging=true;dragStart=Cursor.Position;windowStart=Location;Capture=true;return;}
            if((selected!=""||selectedApp!=null||hoveredApp!=null)&&popup.Contains(e.Location)){if(popupClose.Contains(e.Location)){ClearDetails();Invalidate();}return;}
            if(e.Y>=TankHeight){selectedApp=null;hoveredApp=null;selected=selected=="System overview"?"":"System overview";Invalidate();return;}
            var point=new PointF(e.X*AquariumArt.W/(float)Width,e.Y*AquariumArt.H/(float)TankHeight);
            string target="";
            if(petArt.Bounds(pufferMotion,petKind).Contains(point))target=PetSettings.Name(petKind)+" / CPU";
            else if(jurassic){
                int raptor=jurassicArt.RaptorIndex(point);
                var app=jurassicArt.RaptorApp(raptor);
                if(app!=null){InspectApp(app);return;}
                if(raptor>=0)target="Raptor pack / Memory";
                else if(JurassicArt.VolcanoHit.Contains(Point.Round(point)))target="Volcano / Network";
            }
            else if(art.JellyHit.Contains(point))target="Jellyfish / Network";
            else if(art.CrabHit.Contains(point)){OpenCleanup();return;}
            else {
                var app=art.AppAt(point);
                if(app!=null){
                    InspectApp(app);
                    return;
                }
                foreach(var r in art.FishHits)if(r.Contains(point)){target="School / Memory";break;}
            }
            selectedApp=null;
            hoveredApp=null;
            selected=(selected==target)?"":target;Invalidate();
        }
        private void InspectApp(AppMemory app){
            selected="";
            selectedApp=selectedApp!=null&&StringComparer.OrdinalIgnoreCase.Equals(selectedApp.Path,app.Path)?null:app;
            hoveredApp=null;
            Invalidate();
        }
        private void HandleMove(object sender,MouseEventArgs e){
            if(dragging){Point p=Cursor.Position;Location=new Point(windowStart.X+p.X-dragStart.X,windowStart.Y+p.Y-dragStart.Y);return;}
            if(MoveGrip(e.Location))return;
            var q=new PointF(e.X*AquariumArt.W/(float)Width,e.Y*AquariumArt.H/(float)TankHeight);
            bool interactive=petArt.Bounds(pufferMotion,petKind).Contains(q);
            if(jurassic){
                int raptor=jurassicArt.RaptorIndex(q);
                if(selectedApp==null&&!popup.Contains(e.Location))SetHoveredApp(interactive?null:jurassicArt.RaptorApp(raptor));
                interactive|=JurassicArt.VolcanoHit.Contains(Point.Round(q))||raptor>=0;
            }
            else{
                var app=!interactive&&e.Y<TankHeight?art.AppAt(q):null;
                if(selectedApp==null&&!popup.Contains(e.Location))SetHoveredApp(app);
                interactive|=art.JellyHit.Contains(q)||art.CrabHit.Contains(q)||app!=null;
                foreach(var r in art.FishHits)interactive|=r.Contains(q);
            }
            Cursor=(e.Y>=TankHeight||interactive||closeButton.Contains(e.Location)||menuButton.Contains(e.Location)||minButton.Contains(e.Location)||popupClose.Contains(e.Location))?Cursors.Hand:Cursors.Default;
        }
        private void SetHoveredApp(AppMemory app){
            if(ReferenceEquals(hoveredApp,app))return;
            hoveredApp=app;
            Invalidate();
        }
        private Color C(string h){return ColorTranslator.FromHtml(h);}
        private void Fill(Graphics g,string col,Rectangle r){using(var b=new SolidBrush(C(col)))g.FillRectangle(b,r);}
        private void Stroke(Graphics g,string col,Rectangle r){using(var p=new Pen(C(col)))g.DrawRectangle(p,r);}
        private void TextAt(Graphics g,string text,Font font,string col,int x,int y){TextRenderer.DrawText(g,text,font,new Point(x,y),C(col),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);}
        private void DrawBar(Graphics g,int x,int y,int width,double percent,bool ready,string normalColor="#7FC9C1"){
            Fill(g,jurassic?"#524237":"#22495B",new Rectangle(x,y,width,5));
            if(ready)Fill(g,percent>85?"#E4A18A":normalColor,new Rectangle(x,y,(int)Math.Round(width*Math.Max(0,Math.Min(100,percent))/100),5));
        }
        private string Rate(double value){return value>=1048576 ? (value/1048576).ToString("0.0")+" MB/s" : (value/1024).ToString("0.0")+" KB/s";}
        private string ShortRate(double value){return value>=1048576?(value/1048576).ToString("0.0")+"M/s":(value/1024).ToString("0")+"K/s";}
        private string Percent(double v,bool ready){return ready?v.ToString("0")+"%":"--";}
                private void RightText(Graphics g,string value,Font font,string color,int right,int y){
            var size=TextRenderer.MeasureText(g,value,font,new Size(999,99),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
            TextAt(g,value,font,color,right-size.Width,y);
        }
        private void DrawMetricsFooter(Graphics g){
            int y=TankHeight, w=ClientSize.Width, a=(int)(w*.285),b=(int)(w*.57);
            string cpuLabel=jurassic?JurassicArt.HudCpu:"#A8CDD0";
            string memoryLabel=jurassic?JurassicArt.HudRam:"#A8CDD0";
            string networkLabel=jurassic?"#DFC19B":"#A8CDD0";
            string reading=jurassic?JurassicArt.HudText:"#E4F2ED";
            string rule=jurassic?"#5E493B":"#2A5262";
            Fill(g,jurassic?JurassicArt.HudBackground:"#102C3B",new Rectangle(0,y,w,FooterHeight));
            Fill(g,jurassic?"#A87852":"#467E8A",new Rectangle(0,y,w,1));
            Fill(g,rule,new Rectangle(a,y+6,1,FooterHeight-12));Fill(g,rule,new Rectangle(b,y+6,1,FooterHeight-12));
            TextAt(g,"CPU",smallFont,cpuLabel,10,y+5);RightText(g,Percent(stats.Cpu,stats.CpuReady),labelFont,reading,a-10,y+4);DrawBar(g,10,y+24,a-20,stats.Cpu,stats.CpuReady,jurassic?"#D89B68":"#7FC9C1");
            TextAt(g,"RAM",smallFont,memoryLabel,a+10,y+5);RightText(g,Percent(stats.Ram,stats.RamReady),labelFont,reading,b-10,y+4);DrawBar(g,a+10,y+24,b-a-20,stats.Ram,stats.RamReady,jurassic?"#A6B779":"#7FC9C1");
            TextAt(g,"NET",smallFont,networkLabel,b+10,y+4);RightText(g,stats.NetReady?Rate(stats.NetDown+stats.NetUp):"--",labelFont,reading,w-10,y+3);
            string directions=stats.NetReady?"\u2193 "+Rate(stats.NetDown)+"  \u2191 "+Rate(stats.NetUp):"Sampling...";
            if(compact && stats.NetReady)directions="\u2193 "+ShortRate(stats.NetDown)+"  \u2191 "+ShortRate(stats.NetUp);
            TextAt(g,directions,smallFont,jurassic?"#C9AF90":"#82B1BA",b+10,y+20);
        }
        private void DrawScene(Graphics g){
            g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
            var scene=new Rectangle(0,0,Width,TankHeight);
            if(jurassic)jurassicArt.Draw(g,scene,stats,animationTime,petKind,pufferMotion,IsHeld(CreatureKind.Raptor)?grip.Index:-1,appsReady?processFish.Slots:null);
            else g.DrawImage(art.Render(stats,animationTime,appsReady?processFish.Slots:null,
                IsHeld(CreatureKind.AppFish)?grip.AppPath:null,IsHeld(CreatureKind.SchoolFish)?grip.Index:-1),scene,0,0,AquariumArt.W,AquariumArt.H,GraphicsUnit.Pixel);
            if(!IsHeld(CreatureKind.Pet))petArt.Draw(g,pufferMotion,petKind,Width,TankHeight);
            if(jurassic)jurassicArt.DrawFeeding(g,scene,petKind,pufferMotion,petArt.Bounds(pufferMotion,petKind));
            DrawGrip(g,scene);
            g.PixelOffsetMode=PixelOffsetMode.Default;
            int barHeight=TankHeight*14/AquariumArt.H;
            Fill(g,jurassic?"#382F32":"#112A3A",new Rectangle(2,2,Width-4,barHeight-1));
            Fill(g,jurassic?"#C39370":"#77BABF",new Rectangle(1,1,Width-2,1));Fill(g,jurassic?"#896353":"#386F7C",new Rectangle(1,barHeight,Width-2,1));
            Fill(g,"#D99271",new Rectangle(13,barHeight/2-3,10,6));Fill(g,"#D99271",new Rectangle(9,barHeight/2-5,4,10));Fill(g,"#F7D9AC",new Rectangle(16,barHeight/2-3,3,3));Fill(g,"#1D3442",new Rectangle(19,barHeight/2-2,2,2));
            TextAt(g,jurassic?"Taskquarium Jurassic":"Taskquarium",titleFont,"#D9ECE9",29,Math.Max(1,(barHeight-16)/2));
            closeButton=new Rectangle(Width-30,2,28,barHeight-2);minButton=new Rectangle(Width-58,2,28,barHeight-2);menuButton=new Rectangle(Width-86,2,28,barHeight-2);
            using(var p=new Pen(C("#B6D1D3"),1.4f)){
                int cy=barHeight/2,cx=closeButton.X+14;g.DrawLine(p,cx-4,cy-4,cx+4,cy+4);g.DrawLine(p,cx+4,cy-4,cx-4,cy+4);g.DrawLine(p,minButton.X+9,cy+3,minButton.X+19,cy+3);
            }
            for(int i=0;i<3;i++)Fill(g,"#B6D1D3",new Rectangle(menuButton.X+8+i*5,barHeight/2-1,2,2)); if(readyUpdate!=null)Fill(g,"#F0BE77",new Rectangle(menuButton.X+23,4,5,5));
            var app=selectedApp??hoveredApp;
            if(app!=null)DrawAppDetails(g,barHeight,app);
            else if(selected.Length>0){
                int pw=compact?215:235,ph=145; int px=Width-pw-14,py=barHeight+10;popup=new Rectangle(px,py,pw,ph);popupClose=new Rectangle(px+pw-25,py+4,21,22);
                Fill(g,"#0D2635",popup);Stroke(g,"#70B6BE",popup);TextAt(g,selected,labelFont,"#D4EFEA",px+10,py+6);TextAt(g,"×",closeGlyphFont,"#C7DDDF",px+pw-20,py+5);
                TextAt(g,"CPU",detailFont,"#A6CBD0",px+10,py+31);TextAt(g,Percent(stats.Cpu,stats.CpuReady),labelFont,"#E5F2EF",px+pw-58,py+30);DrawBar(g,px+10,py+52,pw-20,stats.Cpu,stats.CpuReady);
                TextAt(g,"RAM",detailFont,"#A6CBD0",px+10,py+63);TextAt(g,Percent(stats.Ram,stats.RamReady),labelFont,"#E5F2EF",px+pw-58,py+62);DrawBar(g,px+10,py+84,pw-20,stats.Ram,stats.RamReady);
                TextAt(g,stats.NetReady?"↓ "+Rate(stats.NetDown)+"  ↑ "+Rate(stats.NetUp):"Network: sampling...",smallFont,"#C4D9DD",px+10,py+97);
                string foot=stats.ProcessCount+" processes"; if(stats.RamReady)foot+="  ·  "+stats.UsedGB.ToString("0.0")+"/"+stats.TotalGB.ToString("0.0")+" GB";TextAt(g,foot,smallFont,"#93B6C0",px+10,py+120);
            }else{popup=Rectangle.Empty;popupClose=Rectangle.Empty;}
            DrawMetricsFooter(g);
        }
        private void DrawAppDetails(Graphics g,int barHeight,AppMemory app){
            string accent=jurassic?"#E5BD85":"#8BE6C2";
            int width=compact?184:207;
            popup=new Rectangle(Width-width-14,barHeight+9,width,55);
            popupClose=new Rectangle(popup.Right-24,popup.Top+3,21,22);
            var bounds=jurassic?jurassicArt.AppBounds(app.Path):art.AppBounds(app.Path);
            if(bounds.IsEmpty){ClearDetails();popup=Rectangle.Empty;popupClose=Rectangle.Empty;return;}
            if(!bounds.IsEmpty){
                float scaleX=Width/(float)AquariumArt.W,scaleY=TankHeight/(float)AquariumArt.H;
                var marker=Rectangle.FromLTRB((int)(bounds.Left*scaleX)-3,(int)(bounds.Top*scaleY)-3,(int)(bounds.Right*scaleX)+3,(int)(bounds.Bottom*scaleY)+3);
                using(var pen=new Pen(C(accent))){
                    Point anchor=new Point(Math.Max(popup.Left+6,Math.Min(marker.Left+marker.Width/2,popup.Right-6)),popup.Bottom);
                    if(!popup.IntersectsWith(marker))g.DrawLine(pen,anchor,new Point(marker.Left+marker.Width/2,marker.Top));
                    DrawCorners(g,pen,marker,5);
                }
            }
            Fill(g,jurassic?JurassicArt.HudBackground:"#0D2635",popup);Stroke(g,accent,popup);
            TextRenderer.DrawText(g,app.Name,labelFont,new Rectangle(popup.Left+10,popup.Top+7,popup.Width-37,22),C("#E4F2ED"),
                TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
            TextAt(g,"×",closeGlyphFont,"#C7DDDF",popup.Right-21,popup.Top+4);
            TextAt(g,"Memory",smallFont,"#A6CBD0",popup.Left+10,popup.Top+32);
            RightText(g,app.Value,labelFont,"#E5F2EF",popup.Right-11,popup.Top+30);
        }
        private static void DrawCorners(Graphics g,Pen pen,Rectangle bounds,int size){
            for(int i=0;i<4;i++){
                int x=i%2==0?bounds.Left:bounds.Right,y=i<2?bounds.Top:bounds.Bottom;
                g.DrawLine(pen,x,y,x+(i%2==0?size:-size),y);
                g.DrawLine(pen,x,y,x,y+(i<2?size:-size));
            }
        }
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);DrawScene(e.Graphics);}
        protected override void Dispose(bool disposing){if(disposing){if(trayMetrics!=null)trayMetrics.Dispose();ResetGrip();gripTimer.Dispose();animation.Dispose();sampling.Dispose();updateTimer.Dispose();art.Dispose();jurassicArt.Dispose();petArt.Dispose();menu.Dispose();titleFont.Dispose();closeGlyphFont.Dispose();smallFont.Dispose();labelFont.Dispose();detailFont.Dispose();}base.Dispose(disposing);}
        public void Test(string directory){
            // Motion continuity regression: sample jumps must not jump the puffer's center or size.
            var motion=new PufferMotion();
            for(int i=0;i<600;i++){
                RectangleF before=motion.Bounds; double phase=motion.Phase;motion.Advance(1.0/60,i<120||i>420?1:100);RectangleF after=motion.Bounds;
                double dx=(after.X+after.Width/2)-(before.X+before.Width/2),dy=(after.Y+after.Height/2)-(before.Y+before.Height/2);
                if(Math.Sqrt(dx*dx+dy*dy)>1.1||Math.Abs(after.Height-before.Height)>.5||motion.Phase<=phase)throw new InvalidOperationException("Puffer motion discontinuity.");
            }
            // Capture both normal and clicked detail states using actual Windows data.
            System.Threading.Thread.Sleep(1100);stats=sampler.Read();animationTime=4.1; for(int i=0;i<246;i++)pufferMotion.Advance(1.0/60,stats.Cpu);
            if(!stats.CpuReady||!stats.RamReady||!stats.NetReady)throw new InvalidOperationException("Could not validate all system metrics.");
            if(stats.Cpu<0||stats.Cpu>100||stats.Ram<0||stats.Ram>100||stats.NetDown<0||stats.NetUp<0||stats.TotalGB<=0)throw new InvalidOperationException("Invalid metrics.");
            using(var b=new Bitmap(Width,Height)){using(var g=Graphics.FromImage(b))DrawScene(g);b.Save(Path.Combine(directory,"aquarium.png"),ImageFormat.Png);}
                        Point click=new Point((int)((pufferMotion.Bounds.X+pufferMotion.Bounds.Width/2)*Width/AquariumArt.W),(int)((pufferMotion.Bounds.Y+pufferMotion.Bounds.Height/2)*TankHeight/AquariumArt.H));
            Down(this,new MouseEventArgs(MouseButtons.Left,1,click.X,click.Y,0)); if(selected!="Puffer / CPU")throw new InvalidOperationException("Puffer click mapping failed.");
            using(var b=new Bitmap(Width,Height)){using(var g=Graphics.FromImage(b))DrawScene(g);b.Save(Path.Combine(directory,"detail.png"),ImageFormat.Png);}
            ToggleCompact();using(var b=new Bitmap(Width,Height)){using(var g=Graphics.FromImage(b))DrawScene(g);b.Save(Path.Combine(directory,"mini.png"),ImageFormat.Png);}
            Down(this,new MouseEventArgs(MouseButtons.Left,1,popupClose.X+3,popupClose.Y+3,0));if(selected!="")throw new InvalidOperationException("Popup dismissal failed.");
            ToggleCompact();foreach(PetKind kind in PetSettings.Choices){jurassic=PetSettings.IsDinosaur(kind);petKind=kind;selected="";using(var b=new Bitmap(Width,Height)){using(var g=Graphics.FromImage(b))DrawScene(g);b.Save(Path.Combine(directory,kind.ToString()+".png"),ImageFormat.Png);}var bounds=petArt.Bounds(pufferMotion,kind);var at=new Point((int)((bounds.X+bounds.Width/2)*Width/AquariumArt.W),(int)((bounds.Y+bounds.Height/2)*TankHeight/AquariumArt.H));Down(this,new MouseEventArgs(MouseButtons.Left,1,at.X,at.Y,0));if(selected!=PetSettings.Name(kind)+" / CPU")throw new InvalidOperationException("Pet click mapping failed: "+kind);}
            File.WriteAllText(Path.Combine(directory,"test-result.txt"),"PASS: CPU, RAM, network, continuous motion, metrics footer, "+PetSettings.Choices.Length+" pet designs, pet click mapping and mini rendering\r\nCPU "+stats.Cpu.ToString("0.0")+"%; RAM "+stats.Ram.ToString("0.0")+"%; NET "+stats.NetDown.ToString("0")+" down / "+stats.NetUp.ToString("0")+" up bytes/s; Processes "+stats.ProcessCount);
        }
    }
    static class Program {
        [STAThread] static void Main(string[] args){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length>0&&args[0]=="--apply-update"){AutoUpdate.Apply(args);return;}
            if(args.Length==2&&args[0]=="--update-test"){try{AutoUpdate.SelfTest(args[1]);}catch(Exception ex){File.WriteAllText(args[1],"FAIL: "+ex);Environment.ExitCode=1;}return;}
            if(args.Length==2&&args[0]=="--memory-test"){try{MemoryCleaner.SelfTest(args[1]);}catch(Exception ex){File.WriteAllText(args[1],"FAIL: "+ex);Environment.ExitCode=1;}return;}
            if(args.Length==2&&args[0]=="--self-test"){Directory.CreateDirectory(args[1]);try{using(var f=new TankForm(true))f.Test(args[1]);}catch(Exception ex){File.WriteAllText(Path.Combine(args[1],"test-result.txt"),"FAIL: "+ex);Environment.ExitCode=1;}return;}
            // Use the same lock across copies of the executable in this user's Windows session.
            string mutexName;
            using(var identity=WindowsIdentity.GetCurrent())mutexName=@"Local\Taskquarium."+identity.User.Value;
            using(var instance=new System.Threading.Mutex(false,mutexName)){
                try{if(!instance.WaitOne(0))return;}
                catch(System.Threading.AbandonedMutexException){
                    // The preceding process exited without releasing the lock.
                }
                try{Application.Run(new TankForm(false));}
                finally{instance.ReleaseMutex();}
            }
        }
    }
}





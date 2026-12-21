using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using AutomationRect = System.Windows.Rect;

namespace Taskquarium {
    internal sealed class TaskbarPanel : Form {
        private const int PanelWidth = 192;
        private const int PanelHeight = 32;
        private const int Gap = 6;
        private const int NoActivate = 0x08000000;
        private const int ToolWindow = 0x00000080;
        private static readonly Color CpuColor = Color.FromArgb(145, 228, 205);
        private static readonly Color MemoryColor = Color.FromArgb(177, 208, 255);
        private static readonly Color AquariumBackground = Color.FromArgb(16, 36, 46);
        private static readonly Color AquariumText = Color.FromArgb(240, 247, 246);
        private static readonly Color JurassicBackground = ColorTranslator.FromHtml(JurassicArt.HudBackground);
        private static readonly Color JurassicText = ColorTranslator.FromHtml(JurassicArt.HudText);
        private static readonly Color JurassicCpu = ColorTranslator.FromHtml(JurassicArt.HudCpu);
        private static readonly Color JurassicRam = ColorTranslator.FromHtml(JurassicArt.HudRam);
        private static readonly Color JurassicDivider = ColorTranslator.FromHtml(JurassicArt.HudDivider);
        private readonly Font labelFont = new Font("Segoe UI", 8, FontStyle.Bold);
        private readonly Font valueFont = new Font("Segoe UI", 10, FontStyle.Bold);
        private readonly PetArt art;
        private string cpu = "--", memory = "--";
        private PetKind pet;
        private int pose, bob;

        public TaskbarPanel(PetArt art, Action restore, ContextMenuStrip menu) {
            this.art = art;
            Text = "Taskquarium taskbar";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = true;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            BackColor = AquariumBackground;
            ForeColor = AquariumText;
            using (GraphicsPath outline = CreateOutline()) Region = new Region(outline);
            ContextMenuStrip = menu;
            MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) restore(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= NoActivate | ToolWindow;
                return parameters;
            }
        }

        public void Place(Rectangle bounds) {
            if (Bounds != bounds) Bounds = bounds;
            if (Visible) return;
            IntPtr previous = GetForegroundWindow();
            Show();
            if (previous != IntPtr.Zero && GetForegroundWindow() == Handle) SetForegroundWindow(previous);
        }

        private static GraphicsPath CreateOutline() {
            var path = new GraphicsPath();
            const int diameter = 12;
            path.AddArc(0, 0, diameter, diameter, 180, 90);
            path.AddArc(PanelWidth - diameter, 0, diameter, diameter, 270, 90);
            path.AddArc(PanelWidth - diameter, PanelHeight - diameter, diameter, diameter, 0, 90);
            path.AddArc(0, PanelHeight - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void UpdateReadings(string cpu, string memory) {
            this.cpu = cpu;
            this.memory = memory;
            AccessibleName = "Taskquarium, CPU " + cpu + ", memory " + memory;
            Invalidate();
        }

        public void UpdatePet(PetKind pet, int pose, int bob) {
            bool themeChanged = PetSettings.IsDinosaur(this.pet) != PetSettings.IsDinosaur(pet);
            this.pet = pet;
            this.pose = pose;
            this.bob = bob;
            if (themeChanged) {
                bool jurassic = PetSettings.IsDinosaur(pet);
                BackColor = jurassic ? JurassicBackground : AquariumBackground;
                ForeColor = jurassic ? JurassicText : AquariumText;
                Invalidate();
                return;
            }
            Invalidate(new Rectangle(0, 0, 38, PanelHeight));
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            art.DrawPortrait(e.Graphics, pet, new Rectangle(6, 3 + bob, 28, 24), pose);
            bool jurassic = PetSettings.IsDinosaur(pet);
            using (var divider = new Pen(jurassic ? JurassicDivider : Color.FromArgb(61, 96, 107))) {
                e.Graphics.DrawLine(divider, 38, 7, 38, 24);
                e.Graphics.DrawLine(divider, 113, 7, 113, 24);
            }
            DrawReading(e.Graphics, "CPU", cpu, 45, jurassic ? JurassicCpu : CpuColor);
            DrawReading(e.Graphics, "RAM", memory, 120, jurassic ? JurassicRam : MemoryColor);
        }

        private void DrawReading(Graphics graphics, string label, string value, int left, Color color) {
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(graphics, label, labelFont, new Rectangle(left, 0, 26, PanelHeight), color, flags);
            TextRenderer.DrawText(graphics, value, valueFont, new Rectangle(left + 27, 0, 39, PanelHeight), ForeColor, flags | TextFormatFlags.Right);
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                labelFont.Dispose();
                valueFont.Dispose();
            }
            base.Dispose(disposing);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect {
            public int Left, Top, Right, Bottom;
            public Rectangle Bounds { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, System.Text.StringBuilder className, int capacity);

        internal static Rectangle FindPlacement() {
            IntPtr shell = FindWindow("Shell_TrayWnd", null);
            NativeRect native;
            if (shell == IntPtr.Zero || !IsWindowVisible(shell) || !GetWindowRect(shell, out native)) return Rectangle.Empty;
            Rectangle bar = native.Bounds;
            Rectangle screen = Screen.FromRectangle(bar).Bounds;
            if (bar.Height < PanelHeight || bar.Width < PanelWidth || !screen.Contains(bar) ||
                bar.Bottom != screen.Bottom || CoversTaskbar(screen, bar)) return Rectangle.Empty;

            var root = AutomationElement.FromHandle(shell);
            AutomationRect shellBounds = root.Current.BoundingRectangle;
            if (shellBounds.IsEmpty || shellBounds.Width <= 0) return Rectangle.Empty;

            // UI Automation reports physical screen pixels. Convert horizontal positions
            // using the shell window's matching bounds in this process's DPI coordinates.
            double scale = bar.Width / shellBounds.Width;
            double trayLeft = double.PositiveInfinity, buttonsRight = bar.Left;
            bool foundTaskbarFrame = false, foundStart = false;
            var cache = new CacheRequest();
            cache.Add(AutomationElement.ClassNameProperty);
            cache.Add(AutomationElement.AutomationIdProperty);
            cache.Add(AutomationElement.BoundingRectangleProperty);
            cache.Add(AutomationElement.IsOffscreenProperty);
            cache.Add(AutomationElement.ControlTypeProperty);
            cache.AutomationElementMode = AutomationElementMode.None;
            using (cache.Activate()) {
                foreach (AutomationElement item in root.FindAll(TreeScope.Descendants, Condition.TrueCondition)) {
                    var properties = item.Cached;
                    AutomationRect bounds = properties.BoundingRectangle;
                    if (properties.IsOffscreen || bounds.IsEmpty || !shellBounds.IntersectsWith(bounds)) continue;
                    string name = properties.ClassName;
                    double left = bar.Left + (bounds.Left - shellBounds.Left) * scale;
                    double right = bar.Left + (bounds.Right - shellBounds.Left) * scale;
                    if (properties.AutomationId == "TaskbarFrame") foundTaskbarFrame = true;
                    if (properties.AutomationId == "StartButton") foundStart = true;
                    if (name.StartsWith("SystemTray.", StringComparison.Ordinal) || name == "TrayNotifyWnd") {
                        trayLeft = Math.Min(trayLeft, left);
                    } else if (properties.ControlType == ControlType.Button || properties.ControlType == ControlType.ListItem ||
                               properties.ControlType == ControlType.MenuItem || name == "ToggleButton" ||
                               name == "Taskbar.TaskListButtonAutomationPeer") {
                        buttonsRight = Math.Max(buttonsRight, right);
                    }
                }
            }
            if (!foundTaskbarFrame || !foundStart || double.IsInfinity(trayLeft)) return Rectangle.Empty;
            int x = (int)Math.Floor(trayLeft) - PanelWidth - Gap;
            if (x < buttonsRight + Gap) return Rectangle.Empty;
            return new Rectangle(x, bar.Top + (bar.Height - PanelHeight) / 2, PanelWidth, PanelHeight);
        }

        private static bool CoversTaskbar(Rectangle screen, Rectangle bar) {
            IntPtr foreground = GetForegroundWindow();
            NativeRect native;
            if (foreground == IntPtr.Zero || !GetWindowRect(foreground, out native) ||
                !native.Bounds.Contains(bar) || !native.Bounds.Contains(screen)) return false;
            var className = new System.Text.StringBuilder(128);
            GetClassName(foreground, className, className.Capacity);
            return className.ToString() != "Progman" && className.ToString() != "WorkerW";
        }
    }
}

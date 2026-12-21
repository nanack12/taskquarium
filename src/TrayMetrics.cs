using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Taskquarium {
    internal sealed class TrayMetrics : IDisposable {
        private static readonly Color CpuColor = Color.FromArgb(137, 229, 205);
        private static readonly Color MemoryColor = Color.FromArgb(163, 202, 255);
        private static readonly Color Background = Color.FromArgb(15, 35, 47);
        private static readonly Color JurassicBackground = ColorTranslator.FromHtml(JurassicArt.HudBackground);
        private static readonly Color JurassicDivider = ColorTranslator.FromHtml(JurassicArt.HudDivider);
        private static readonly Color JurassicCpu = ColorTranslator.FromHtml(JurassicArt.HudCpu);
        private static readonly Color JurassicRam = ColorTranslator.FromHtml(JurassicArt.HudRam);
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string> {
            { '0', "111101101101111" }, { '1', "11111" }, { '2', "111001111100111" },
            { '3', "111001111001111" }, { '4', "101101111001001" }, { '5', "111100111001111" },
            { '6', "111100111101111" }, { '7', "111001010010010" }, { '8', "111101111101111" },
            { '9', "111101111001111" }, { '-', "000000111000000" }
        };
        private static readonly int[] PetHeights = { 5, 3, 5, 7 };
        private static readonly int[] PetPoses = { -1, 0, 1, 0 };

        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem readings = new ToolStripMenuItem { Enabled = false };
        private readonly NotifyIcon icon;
        private readonly TaskbarPanel panel;
        private readonly PetArt art;
        private readonly Timer petAnimation = new Timer { Interval = 400 };
        private PetKind pet;
        private int petFrame;
        private string cpu, memory;
        private readonly Stopwatch placementAge = Stopwatch.StartNew();
        private bool checkingPlacement, disposed;

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        public TrayMetrics(Action restore, Action exit, TankStats stats, PetArt art, PetKind selectedPet) {
            this.art = art;
            pet = selectedPet;
            menu.Items.Add(readings);
            menu.Items.Add("Open Taskquarium", null, (s, e) => restore());
            menu.Items.Add("Exit Taskquarium", null, (s, e) => exit());
            icon = new NotifyIcon { ContextMenuStrip = menu };
            icon.MouseClick += (s, e) => {
                if (e.Button == MouseButtons.Left) restore();
            };
            panel = new TaskbarPanel(art, restore, menu);
            Update(stats);
            icon.Visible = true;
            petAnimation.Tick += (s, e) => {
                petFrame = (petFrame + 1) % PetHeights.Length;
                UpdateImage();
            };
            petAnimation.Start();
        }

        public void SetPet(PetKind kind) {
            pet = kind;
            petFrame = 0;
            UpdateTooltip();
            UpdateImage();
        }

        public void SetPaused(bool paused) {
            petAnimation.Enabled = !paused;
        }

        public void Update(TankStats stats) {
            string nextCpu = Reading(stats.Cpu, stats.CpuReady);
            string nextMemory = Reading(stats.Ram, stats.RamReady);
            if (cpu == nextCpu && memory == nextMemory) return;
            cpu = nextCpu;
            memory = nextMemory;
            UpdateTooltip();
            UpdateImage();
        }

        private static string Reading(double value, bool ready) {
            return ready ? value.ToString("0", CultureInfo.InvariantCulture) : "--";
        }

        private void UpdateTooltip() {
            string cpuValue = cpu == "--" ? cpu : cpu + "%";
            string memoryValue = memory == "--" ? memory : memory + "%";
            readings.Text = "CPU " + cpuValue + "  |  RAM " + memoryValue;
            icon.Text = PetSettings.Name(pet) + "  |  " + readings.Text;
            panel.UpdateReadings(cpuValue, memoryValue);
        }

        public async void RefreshPlacement() {
            if (disposed) return;
            if (checkingPlacement) {
                if (placementAge.ElapsedMilliseconds > 2500) ShowFallback();
                return;
            }
            checkingPlacement = true;
            placementAge.Restart();
            try {
                Rectangle bounds;
                try {
                    bounds = await Task.Run(() => TaskbarPanel.FindPlacement());
                } catch (Exception ex) {
                    Debug.WriteLine(ex);
                    bounds = Rectangle.Empty;
                }
                if (disposed) return;
                if (bounds.IsEmpty) ShowFallback();
                else {
                    panel.Place(bounds);
                    icon.Visible = false;
                }
            } finally {
                checkingPlacement = false;
            }
        }

        private void ShowFallback() {
            if (panel.Visible) panel.Hide();
            if (icon.Visible) return;
            icon.Visible = true;
            UpdateImage();
        }

        private void UpdateImage() {
            panel.UpdatePet(pet, PetPoses[petFrame], PetHeights[petFrame] - 5);
            if (panel.Visible) return;
            Icon previous = icon.Icon;
            icon.Icon = DrawIcon();
            if (previous != null) previous.Dispose();
        }

        private Icon DrawIcon() {
            Size size = SystemInformation.SmallIconSize;
            bool jurassic = PetSettings.IsDinosaur(pet);
            using (var bitmap = new Bitmap(size.Width, size.Height)) {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                using (var background = new SolidBrush(jurassic ? JurassicBackground : Background))
                using (var separator = new SolidBrush(jurassic ? JurassicDivider : Color.FromArgb(54, 85, 98)))
                using (var cpuBrush = new SolidBrush(jurassic ? JurassicCpu : CpuColor))
                using (var memoryBrush = new SolidBrush(jurassic ? JurassicRam : MemoryColor)) {
                    graphics.ScaleTransform(size.Width / 16f, size.Height / 16f);
                    graphics.FillRectangle(background, 1, 0, 14, 16);
                    graphics.FillRectangle(background, 0, 1, 16, 14);
                    graphics.FillRectangle(separator, 7, 7, 8, 1);
                    graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    art.DrawPortrait(graphics, pet, new Rectangle(0, PetHeights[petFrame], 6, 7), PetPoses[petFrame]);
                    DrawReading(graphics, cpu, 1, cpuBrush);
                    DrawReading(graphics, memory, 9, memoryBrush);
                }
                IntPtr handle = bitmap.GetHicon();
                try {
                    using (Icon borrowed = Icon.FromHandle(handle)) return (Icon)borrowed.Clone();
                } finally {
                    DestroyIcon(handle);
                }
            }
        }

        private static void DrawReading(Graphics graphics, string text, int top, Brush brush) {
            int right = 15;
            for (int i = text.Length - 1; i >= 0; i--) {
                string glyph = Glyphs[text[i]];
                int width = glyph.Length / 5;
                right -= width;
                for (int row = 0; row < 5; row++) {
                    for (int column = 0; column < width; column++) {
                        if (glyph[row * width + column] == '1') graphics.FillRectangle(brush, right + column, top + row, 1, 1);
                    }
                }
                right--;
            }
        }

        public void Dispose() {
            disposed = true;
            petAnimation.Dispose();
            panel.Dispose();
            Icon image = icon.Icon;
            icon.Dispose();
            if (image != null) image.Dispose();
            menu.Dispose();
        }
    }
}

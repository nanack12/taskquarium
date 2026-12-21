using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Taskquarium {
    internal sealed class TrayMetrics : IDisposable {
        private static readonly Color CpuColor = Color.FromArgb(137, 229, 205);
        private static readonly Color MemoryColor = Color.FromArgb(163, 202, 255);
        private static readonly Color Background = Color.FromArgb(15, 35, 47);
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string> {
            { 'C', "111100100100111" }, { 'P', "111101111100100" }, { 'U', "101101101101111" },
            { 'M', "1000111011101011000110001" }, { 'E', "111100110100111" },
            { '0', "111101101101111" }, { '1', "010110010010111" }, { '2', "111001111100111" },
            { '3', "111001111001111" }, { '4', "101101111001001" }, { '5', "111100111001111" },
            { '6', "111100111101111" }, { '7', "111001010010010" }, { '8', "111101111101111" },
            { '9', "111101111001111" }, { '-', "000000111000000" }
        };

        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem readings = new ToolStripMenuItem { Enabled = false };
        private readonly NotifyIcon cpuIcon;
        private readonly NotifyIcon memoryIcon;
        private string lastCpu, lastMemory;

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        public TrayMetrics(Action restore, Action exit, TankStats stats) {
            menu.Items.Add(readings);
            menu.Items.Add("Open Taskquarium", null, (s, e) => restore());
            menu.Items.Add("Exit Taskquarium", null, (s, e) => exit());
            cpuIcon = CreateIcon(restore);
            memoryIcon = CreateIcon(restore);
            Update(stats);
            cpuIcon.Visible = true;
            memoryIcon.Visible = true;
        }

        private NotifyIcon CreateIcon(Action restore) {
            var icon = new NotifyIcon { ContextMenuStrip = menu };
            icon.MouseClick += (s, e) => {
                if (e.Button == MouseButtons.Left) restore();
            };
            return icon;
        }

        public void Update(TankStats stats) {
            string cpu = Reading(stats.Cpu, stats.CpuReady);
            string memory = Reading(stats.Ram, stats.RamReady);
            if (cpu == lastCpu && memory == lastMemory) return;

            if (cpu != lastCpu) {
                SetIcon(cpuIcon, "CPU", cpu, CpuColor);
                lastCpu = cpu;
            }
            if (memory != lastMemory) {
                SetIcon(memoryIcon, "MEM", memory, MemoryColor);
                lastMemory = memory;
            }
            readings.Text = cpuIcon.Text + "  |  " + memoryIcon.Text;
        }

        private static string Reading(double value, bool ready) {
            return ready ? value.ToString("0", CultureInfo.InvariantCulture) : "--";
        }

        private static void SetIcon(NotifyIcon target, string label, string value, Color color) {
            Icon previous = target.Icon;
            target.Icon = DrawIcon(label, value, color);
            target.Text = label + " " + (value == "--" ? value : value + "%");
            if (previous != null) previous.Dispose();
        }

        private static Icon DrawIcon(string label, string value, Color color) {
            Size size = SystemInformation.SmallIconSize;
            using (var bitmap = new Bitmap(size.Width, size.Height)) {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                using (var brush = new SolidBrush(color)) {
                    graphics.ScaleTransform(size.Width / 16f, size.Height / 16f);
                    graphics.Clear(Background);
                    DrawText(graphics, label, 1, false, brush);
                    DrawText(graphics, value, 8, true, Brushes.White);
                }
                IntPtr handle = bitmap.GetHicon();
                try {
                    using (Icon borrowed = Icon.FromHandle(handle)) return (Icon)borrowed.Clone();
                } finally {
                    DestroyIcon(handle);
                }
            }
        }

        private static void DrawText(Graphics graphics, string text, int top, bool tall, Brush brush) {
            int width = -1;
            foreach (char character in text) width += Glyphs[character].Length / 5 + 1;
            int left = (16 - width) / 2;
            foreach (char character in text) {
                string glyph = Glyphs[character];
                int glyphWidth = glyph.Length / 5;
                int y = top;
                for (int row = 0; row < 5; row++) {
                    int height = tall && row % 2 == 1 ? 2 : 1;
                    for (int column = 0; column < glyphWidth; column++) {
                        if (glyph[row * glyphWidth + column] == '1') graphics.FillRectangle(brush, left + column, y, 1, height);
                    }
                    y += height;
                }
                left += glyphWidth + 1;
            }
        }

        public void Dispose() {
            DisposeIcon(cpuIcon);
            DisposeIcon(memoryIcon);
            menu.Dispose();
        }

        private static void DisposeIcon(NotifyIcon icon) {
            Icon image = icon.Icon;
            icon.Dispose();
            if (image != null) image.Dispose();
        }
    }
}

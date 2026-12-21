using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using Taskquarium;

internal static class ExportArt {
    private static void Main(string[] args) {
        string destination = args[0];
        Directory.CreateDirectory(destination);
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        using (var aquarium = new AquariumArt())
        using (var jurassic = new JurassicArt())
        using (var pets = new PetArt()) {
            ((Bitmap)typeof(AquariumArt).GetField("background", fields).GetValue(aquarium))
                .Save(Path.Combine(destination, "aquarium.png"), ImageFormat.Png);
            ((Bitmap)typeof(JurassicArt).GetField("background", fields).GetValue(jurassic))
                .Save(Path.Combine(destination, "jurassic.png"), ImageFormat.Png);
            var raptors = (Bitmap[])typeof(JurassicArt).GetField("raptors", fields).GetValue(jurassic);
            for (int frame = 0; frame < 3; frame++) {
                raptors[frame].Save(Path.Combine(destination, "raptor-" + frame + ".png"), ImageFormat.Png);
                foreach (PetKind kind in PetSettings.Choices) {
                    using (var bitmap = new Bitmap(40, 32, PixelFormat.Format32bppPArgb))
                    using (Graphics graphics = Graphics.FromImage(bitmap)) {
                        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                        graphics.PixelOffsetMode = PixelOffsetMode.Half;
                        pets.DrawPortrait(graphics, kind, new Rectangle(0, 0, 40, 32), frame - 1);
                        bitmap.Save(Path.Combine(destination, kind + "-" + frame + ".png"), ImageFormat.Png);
                    }
                }
            }
        }
    }
}

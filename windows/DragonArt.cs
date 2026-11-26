using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace TypingDragon
{
    internal static class DragonArt
    {
        internal const int Width = 320;
        internal const int Height = 240;

        private static readonly Color Outline = Color.FromArgb(20, 22, 31);
        private static readonly Color Ink = Color.FromArgb(69, 66, 70);
        private static readonly Color Amber = Color.FromArgb(255, 215, 104);
        private static readonly Color Cream = Color.FromArgb(249, 241, 219);
        private static readonly Color Mint = Color.FromArgb(156, 213, 192);
        private static readonly Color Coral = Color.FromArgb(250, 123, 111);
        private static readonly Color KeyShade = Color.FromArgb(158, 151, 148);
        private static readonly Color KeyTop = Color.FromArgb(255, 250, 237);

        private static readonly Bitmap Idle = LoadIdle();
        private static readonly TypingGif Laugh = new TypingGif();
        private static readonly Bitmap FastFace = LoadFastFace();

        private static readonly GraphicsPath Keyboard = Shape(
            108, 173,
            110, 171, 112, 170, 115, 170,
            155, 171, 225, 171, 260, 170,
            264, 170, 267, 172, 269, 176,
            273, 184, 279, 196, 284, 208,
            287, 215, 282, 220, 275, 220,
            220, 221, 146, 222, 96, 220,
            88, 220, 86, 214, 89, 208,
            94, 198, 101, 184, 108, 173);

        internal static void Draw(Graphics g, Pose pose)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Ellipse(g, Color.FromArgb(40, Outline), 31, 211, 258, 15);
            if (pose.Expression == PetExpression.Idle)
            {
                g.DrawImage(Idle, 80, 11, 192, 181);
            }
            else if (pose.Expression == PetExpression.FastLaugh)
            {
                DrawFastLaugh(g, pose.TypingSeconds);
            }
            else
            {
                g.DrawImage(Laugh.FrameAt(pose.TypingSeconds), 76, 7, 190, 190);
            }

            DrawMouse(g, pose.MousePress);
            DrawKeyboard(g, pose.LastKey);

            foreach (Particle particle in pose.Particles)
                DrawParticle(g, particle);
        }

        private static Bitmap LoadSprite(string name)
        {
            using (var stream = typeof(DragonArt).Assembly.GetManifestResourceStream(name))
            using (var source = new Bitmap(stream))
                return new Bitmap(source);
        }

        private static Bitmap LoadIdle()
        {
            using (var mask = Shape(86, 1017,
                45, 960, 56, 914, 75, 861,
                105, 788, 144, 726, 193, 675,
                225, 647, 250, 608, 263, 581,
                274, 555, 258, 524, 268, 483,
                269, 462, 247, 448, 261, 437,
                265, 432, 269, 431, 276, 434,
                258, 407, 251, 390, 245, 365,
                228, 344, 224, 313, 231, 285,
                235, 270, 243, 255, 253, 250,
                277, 181, 320, 150, 387, 133,
                429, 121, 466, 113, 503, 123,
                564, 138, 613, 167, 650, 225,
                713, 315, 767, 383, 825, 452,
                903, 542, 970, 632, 998, 720,
                1019, 786, 1026, 860, 1047, 930,
                1054, 962, 1062, 989, 1068, 1017))
            using (var scale = new Matrix(216f / 1080, 0, 0, 203f / 1017, 0, 0))
            {
                mask.Transform(scale);
                return LoadMaskedSprite("DragonBody.png", mask);
            }
        }

        private static Bitmap LoadFastFace()
        {
            using (var mask = Shape(0, 111,
                0, 51, 20, 15, 66, 7,
                107, 0, 139, 12, 153, 42,
                165, 66, 169, 107, 171, 140,
                172, 167, 159, 178, 142, 178,
                114, 178, 56, 178, 23, 178,
                4, 178, 0, 148, 0, 111))
                return LoadMaskedSprite("DragonFast.png", mask);
        }

        private static Bitmap LoadMaskedSprite(string name, GraphicsPath mask)
        {
            using (var source = LoadSprite(name))
            {
                var sprite = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(sprite))
                using (var color = new TextureBrush(source, WrapMode.Clamp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillPath(color, mask);
                }
                return sprite;
            }
        }

        private static void DrawFastLaugh(Graphics g, double elapsed)
        {
            GraphicsState state = g.Save();
            float shake = (float)Math.Sin(elapsed * 39);
            float bounce = (float)Math.Cos(elapsed * 31);
            g.TranslateTransform(171 + 2.5f * shake, 109 + 1.8f * bounce);
            g.RotateTransform(1.9f * shake);
            g.DrawImage(FastFace, -86, -89, FastFace.Width, FastFace.Height);
            g.Restore(state);
        }

        private static void DrawMouse(Graphics g, float press)
        {
            Ellipse(g, Outline, 35, 178, 41, 43);
            Ellipse(g, KeyShade, 37, 179, 37, 40);
            Ellipse(g, Cream, 37, 178, 37, 36);
            if (press > 0.03f)
                Ellipse(g, Color.FromArgb((int)(press * 175), Mint), 39, 181, 17, 16);
            using (var split = Stroke(KeyShade, 1.3f))
            {
                g.DrawArc(split, 37, 188, 37, 14, 11, 155);
                g.DrawLine(split, 56, 182, 56, 202);
            }
            Ellipse(g, Ink, 53, 186, 6, 9);
        }

        private static void DrawKeyboard(Graphics g, int litKey)
        {
            Fill(g, Keyboard, Cream, 3);
            using (var bevel = Stroke(KeyShade, 1.5f))
                g.DrawBezier(bevel, 90, 213, 140, 217, 239, 218, 284, 212);

            for (int row = 0; row < 3; row++)
            {
                float x = 112 - row * 4;
                float width = 12 + row * 0.8f;
                for (int column = 0; column < 10; column++)
                {
                    Color surface = row * 10 + column == litKey ? Amber : KeyTop;
                    if (surface == KeyTop && (column == 0 || column == 9))
                        surface = row == 0 && column == 0 ? Coral : Mint;
                    DrawKey(g, x + column * (width + 3.5f), 175 + row * 10, width, surface);
                }
            }
            DrawKey(g, 102, 205, 24, Mint);
            DrawKey(g, 130, 205, 26, KeyTop);
            DrawKey(g, 160, 205, 57, Cream);
            DrawKey(g, 221, 205, 21, KeyTop);
            DrawKey(g, 246, 205, 18, Mint);
        }

        private static void DrawKey(Graphics g, float x, float y, float width, Color surface)
        {
            using (GraphicsPath baseKey = RoundedRect(x, y + 1, width, 7.5f, 2))
            using (GraphicsPath keycap = RoundedRect(x + 0.5f, y, width - 1, 6.5f, 1.8f))
            {
                Fill(g, baseKey, KeyShade);
                Fill(g, keycap, surface);
            }
            using (var label = Stroke(Color.FromArgb(78, Ink), 0.8f))
                g.DrawLine(label, x + width / 2 - 1, y + 2.5f, x + width / 2 + 1, y + 2.5f);
        }

        private static void DrawParticle(Graphics g, Particle particle)
        {
            int alpha = (int)(255 * Math.Max(0, Math.Min(1, particle.Alpha)));
            GraphicsState state = g.Save();
            g.TranslateTransform(particle.X, particle.Y);
            g.RotateTransform(particle.Angle);
            using (GraphicsPath frame = RoundedRect(-7, -6, 14, 13, 3))
            {
                Color surface = particle.Style % 2 == 0 ? Cream : Mint;
                Fill(g, frame, Color.FromArgb(alpha, surface));
                using (var rim = Stroke(Color.FromArgb(alpha, KeyShade), 1.2f))
                    g.DrawPath(rim, frame);
            }
            using (var glyph = Stroke(Color.FromArgb(alpha, Ink), 1.3f))
            {
                g.DrawLine(glyph, -2.6f, 0, 2.6f, 0);
                if (particle.Style < 2)
                    g.DrawLine(glyph, 0, -2.6f, 0, 2.6f);
            }
            g.Restore(state);
        }

        private static GraphicsPath Shape(params float[] points)
        {
            var path = new GraphicsPath();
            for (int i = 2; i < points.Length; i += 6)
                path.AddBezier(points[i - 2], points[i - 1], points[i], points[i + 1],
                    points[i + 2], points[i + 3], points[i + 4], points[i + 5]);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath RoundedRect(float x, float y, float width, float height, float radius)
        {
            var path = new GraphicsPath();
            float diameter = radius * 2;
            path.AddArc(x, y, diameter, diameter, 180, 90);
            path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
            path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
            path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Pen Stroke(Color color, float width)
        {
            return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        private static void Fill(Graphics g, GraphicsPath path, Color color, float outlineWidth = 0)
        {
            using (var brush = new SolidBrush(color))
                g.FillPath(brush, path);
            if (outlineWidth > 0)
            {
                using (var outline = Stroke(Outline, outlineWidth))
                    g.DrawPath(outline, path);
            }
        }

        private static void Ellipse(Graphics g, Color color, float x, float y, float width, float height)
        {
            using (var brush = new SolidBrush(color))
                g.FillEllipse(brush, x, y, width, height);
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TypingDragon
{
    internal sealed class TypingGif
    {
        private readonly Bitmap[] frames;
        private readonly int[] frameEnds;

        internal TypingGif()
        {
            using (var stream = typeof(TypingGif).Assembly.GetManifestResourceStream("DragonTyping.gif"))
            using (var image = new Bitmap(stream))
            {
                int count = image.GetFrameCount(FrameDimension.Time);
                byte[] delays = image.GetPropertyItem(0x5100).Value;
                frames = new Bitmap[count];
                frameEnds = new int[count];
                int total = 0;
                for (int i = 0; i < count; i++)
                {
                    image.SelectActiveFrame(FrameDimension.Time, i);
                    frames[i] = DrawFrame(image);
                    total += Math.Max(1, BitConverter.ToInt32(delays, i * 4));
                    frameEnds[i] = total;
                }
            }
        }

        internal Bitmap FrameAt(double seconds)
        {
            int position = (int)(seconds * 100 % frameEnds[frameEnds.Length - 1]);
            int index = Array.BinarySearch(frameEnds, position);
            return frames[index < 0 ? ~index : index + 1];
        }

        private static Bitmap DrawFrame(Bitmap source)
        {
            int width = source.Width, height = source.Height;
            var frame = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(frame))
                graphics.DrawImageUnscaled(source, 0, 0);

            var pixels = new int[width * height];
            var bits = frame.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite,
                PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < height; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), pixels, y * width, width);

                // Clip the pale backdrop from the outside so white teeth keep their original pixels.
                for (int y = 0; y < height; y++)
                {
                    ClearBorder(pixels, y * width, 1, width);
                    ClearBorder(pixels, (y + 1) * width - 1, -1, width);
                }
                for (int x = 0; x < width; x++)
                {
                    ClearBorder(pixels, x, width, height);
                    ClearBorder(pixels, (height - 1) * width + x, -width, height);
                }

                for (int y = 0; y < height; y++)
                    Marshal.Copy(pixels, y * width, IntPtr.Add(bits.Scan0, y * bits.Stride), width);
            }
            finally
            {
                frame.UnlockBits(bits);
            }
            return frame;
        }

        private static void ClearBorder(int[] pixels, int index, int step, int length)
        {
            for (int i = 0; i < length; i++, index += step)
            {
                int pixel = pixels[index];
                if (pixel == 0)
                    continue;
                int red = (pixel >> 16) & 255;
                int green = (pixel >> 8) & 255;
                int blue = pixel & 255;
                int dark = Math.Min(red, Math.Min(green, blue));
                int light = Math.Max(red, Math.Max(green, blue));
                if (dark < 154 || light - dark > 25)
                    break;
                pixels[index] = 0;
            }
        }
    }
}

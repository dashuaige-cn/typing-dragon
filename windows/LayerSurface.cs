using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TypingDragon
{
    internal sealed class LayerSurface : IDisposable
    {
        private readonly Size size;
        private IntPtr dc, dib, previous;
        private Bitmap bitmap;
        public Graphics Graphics { get; private set; }

        public LayerSurface(int width, int height)
        {
            size = new Size(width, height);
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    throw new Win32Exception();

                var info = new BitmapInfo
                {
                    HeaderSize = (uint)Marshal.SizeOf(typeof(BitmapInfo)),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitsPerPixel = 32
                };
                IntPtr pixels;
                dib = CreateDIBSection(dc, ref info, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero)
                    throw new Win32Exception();

                previous = SelectObject(dc, dib);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1))
                    throw new Win32Exception();

                bitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, pixels);
                Graphics = Graphics.FromImage(bitmap);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Present(IntPtr window)
        {
            Graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            Point source = Point.Empty;
            Size dimensions = size;
            var blend = new BlendFunction { Opacity = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref dimensions,
                dc, ref source, 0, ref blend, 2))
                throw new Win32Exception();
        }

        public void Dispose()
        {
            if (Graphics != null)
            {
                Graphics.Dispose();
                Graphics = null;
            }
            if (bitmap != null)
            {
                bitmap.Dispose();
                bitmap = null;
            }
            if (dc != IntPtr.Zero)
            {
                if (previous != IntPtr.Zero && previous != new IntPtr(-1))
                    SelectObject(dc, previous);
                if (dib != IntPtr.Zero)
                    DeleteObject(dib);
                DeleteDC(dc);
                dc = IntPtr.Zero;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public uint HeaderSize;
            public int Width, Height;
            public ushort Planes, BitsPerPixel;
            public uint Compression, ImageSize;
            public int XPixelsPerMeter, YPixelsPerMeter;
            public uint ColorsUsed, ColorsImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BlendFunction
        {
            public byte Operation, Flags, Opacity, AlphaFormat;
        }

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage,
            out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDC,
            IntPtr destination, ref Size size, IntPtr sourceDC, ref Point source, uint colorKey,
            ref BlendFunction blend, uint flags);
    }
}

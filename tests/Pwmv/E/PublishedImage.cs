using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.E;

// Independently decode the CLI's actual 128 x 128 PNG with Windows GDI+.
internal static class PublishedImage
{
    internal static Pixels Read(string path)
    {
        using (var stream = File.OpenRead(path))
        {
            Span<byte> signature = stackalloc byte[8];
            stream.ReadExactly(signature);
            Assert.True(signature.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        }
        var input = new StartupInput { Version = 1 };
        Assert.Equal(0, GdiplusStartup(out var token, ref input, 0));
        try
        {
            Assert.Equal(0, GdipCreateBitmapFromFile(path, out var bitmap));
            try
            {
                Assert.Equal(0, GdipGetImageWidth(bitmap, out int width));
                Assert.Equal(0, GdipGetImageHeight(bitmap, out int height));
                Assert.Equal((128, 128), (width, height));
                var rgba = new byte[width * height * 4];
                int p = 0;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Assert.Equal(0, GdipBitmapGetPixel(bitmap, x, y, out uint argb));
                    rgba[p++] = (byte)(argb >> 16);
                    rgba[p++] = (byte)(argb >> 8);
                    rgba[p++] = (byte)argb;
                    rgba[p++] = (byte)(argb >> 24);
                }
                return new(new(width, height), rgba);
            }
            finally { GdipDisposeImage(bitmap); }
        }
        finally { GdiplusShutdown(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInput
    {
        public uint Version;
        public nint Callback;
        public int SuppressThread;
        public int SuppressCodecs;
    }

    [DllImport("gdiplus.dll")] private static extern int GdiplusStartup(out nint token, ref StartupInput input, nint output);
    [DllImport("gdiplus.dll")] private static extern void GdiplusShutdown(nint token);
    [DllImport("gdiplus.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GdipCreateBitmapFromFile(string path, out nint bitmap);
    [DllImport("gdiplus.dll")] private static extern int GdipGetImageWidth(nint bitmap, out int width);
    [DllImport("gdiplus.dll")] private static extern int GdipGetImageHeight(nint bitmap, out int height);
    [DllImport("gdiplus.dll")] private static extern int GdipBitmapGetPixel(nint bitmap, int x, int y, out uint color);
    [DllImport("gdiplus.dll")] private static extern int GdipDisposeImage(nint bitmap);
}

using System.Numerics;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class PngTests
{
    [Fact]
    public void WarpMatchesTheHandDrawnColorChartBeforeAndAfterPngEncoding()
    {
        using var renderer = Warp();
        var material = Surface(Vector4.One) with { Textures = [Quadrants()] };
        var pixels = renderer.Draw(Shot(Quad(material)));
        CheckChart(pixels);
        var decoded = EncodeAndRead(renderer, pixels);
        CheckChart(decoded);
        Assert.Equal(pixels.Rgba.ToArray(), decoded.Rgba.ToArray());
    }

    private static Texture Quadrants()
    {
        // Large solid regions leave room for bilinear filtering at the borders.
        var data = new byte[32 * 32 * 4];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            int offset = (y * 32 + x) * 4;
            if (x < 16 && y < 16) data[offset] = 255;
            else if (y < 16) data[offset + 1] = 255;
            else if (x < 16) data[offset + 2] = 255;
            else Array.Fill(data, (byte)255, offset, 3);
            data[offset + 3] = 255;
        }
        return new(32, 32, data, true);
    }

    private static void CheckChart(Pixels image)
    {
        // One sample per 8x8 block. Horizontal FOV 90°, distance 4, width 128
        // put the 4-unit square at [32,96) x [16,80).
        string[] chart =
        [
            "................",
            "................",
            "....RRRRGGGG....",
            "....RRRRGGGG....",
            "....RRRRGGGG....",
            "....RRRRGGGG....",
            "....BBBBWWWW....",
            "....BBBBWWWW....",
            "....BBBBWWWW....",
            "....BBBBWWWW....",
            "................",
            "................"
        ];
        for (int y = 0; y < chart.Length; y++)
        for (int x = 0; x < chart[y].Length; x++)
        {
            int offset = ((8 * y + 4) * image.Size.Width + 8 * x + 4) * 4;
            Assert.Equal(255, image.Rgba.Span[offset + 3]);
            image.Expect(8 * x + 4, 8 * y + 4, chart[y][x] switch
            {
                'R' => 0xff0000, 'G' => 0x00ff00, 'B' => 0x0000ff, 'W' => 0xffffff,
                _ => Background
            });
        }
    }

    [Fact]
    public void ComposeCopiesEveryRowInInputOrderAndFillsTheLastSlot()
    {
        using var renderer = Warp();
        Pixels a = new(new(1, 2), new byte[] { 10, 20, 30, 255, 40, 50, 60, 128 });
        Pixels b = new(a.Size, new byte[] { 70, 80, 90, 255, 100, 110, 120, 255 });
        Pixels c = new(a.Size, new byte[] { 130, 140, 150, 255, 160, 170, 180, 255 });
        var sheet = renderer.Compose([a, b, c], 2, 0x123456, default);
        Assert.Equal(new ImageSize(2, 4), sheet.Size);
        byte[] expected =
        [
            10, 20, 30, 255, 70, 80, 90, 255,
            40, 50, 60, 128, 100, 110, 120, 255,
            130, 140, 150, 255, 18, 52, 86, 255,
            160, 170, 180, 255, 18, 52, 86, 255
        ];
        Assert.Equal(expected, sheet.Rgba.ToArray());
        Assert.Equal(expected, EncodeAndRead(renderer, sheet).Rgba.ToArray());
    }

    private static Pixels EncodeAndRead(IRenderer renderer, Pixels image)
    {
        using var destination = new MemoryStream();
        renderer.EncodePng(image, destination, default);
        Assert.True(destination.CanWrite);
        var bytes = destination.ToArray();
        Assert.True(bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        return Decode(bytes, image.Size);
    }

    // Use the Windows decoder independently of the renderer. No window, disk
    // file or dependency on a particular PNG filter / compression strategy.
    private static Pixels Decode(byte[] png, ImageSize size)
    {
        var input = new StartupInput { Version = 1 };
        Assert.Equal(0, GdiplusStartup(out var token, ref input, 0));
        try
        {
            nint stream = SHCreateMemStream(png, (uint)png.Length);
            Assert.NotEqual(0, stream);
            try
            {
                Assert.Equal(0, GdipCreateBitmapFromStream(stream, out var bitmap));
                try
                {
                    Assert.Equal(0, GdipGetImageWidth(bitmap, out int width));
                    Assert.Equal(0, GdipGetImageHeight(bitmap, out int height));
                    Assert.Equal(size, new ImageSize(width, height));
                    var rgba = new byte[width * height * 4];
                    int offset = 0;
                    for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        Assert.Equal(0, GdipBitmapGetPixel(bitmap, x, y, out uint argb));
                        rgba[offset++] = (byte)(argb >> 16);
                        rgba[offset++] = (byte)(argb >> 8);
                        rgba[offset++] = (byte)argb;
                        rgba[offset++] = (byte)(argb >> 24);
                    }
                    return new(size, rgba);
                }
                finally { GdipDisposeImage(bitmap); }
            }
            finally { Marshal.Release(stream); }
        }
        finally { GdiplusShutdown(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInput
    {
        internal uint Version;
        internal nint DebugCallback;
        internal int SuppressBackgroundThread;
        internal int SuppressExternalCodecs;
    }

    [DllImport("shlwapi.dll")]
    private static extern nint SHCreateMemStream(byte[] data, uint length);
    [DllImport("gdiplus.dll")]
    private static extern int GdiplusStartup(out nuint token, ref StartupInput input, nint output);
    [DllImport("gdiplus.dll")]
    private static extern void GdiplusShutdown(nuint token);
    [DllImport("gdiplus.dll")]
    private static extern int GdipCreateBitmapFromStream(nint stream, out nint bitmap);
    [DllImport("gdiplus.dll")]
    private static extern int GdipGetImageWidth(nint bitmap, out int width);
    [DllImport("gdiplus.dll")]
    private static extern int GdipGetImageHeight(nint bitmap, out int height);
    [DllImport("gdiplus.dll")]
    private static extern int GdipBitmapGetPixel(nint bitmap, int x, int y, out uint argb);
    [DllImport("gdiplus.dll")]
    private static extern int GdipDisposeImage(nint bitmap);
}

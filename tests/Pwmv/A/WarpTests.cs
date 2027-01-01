using System.Runtime.InteropServices;

namespace Pipewrench.Tests.Pwmv.A;

public sealed class WarpTests
{
    [Fact, Trait("Category", "PwmvWarp")]
    public async Task PublishedPngUsesTheRealWarpMeshAndSheetDoesNotChangeTheNextShot()
    {
        using var box = new Sandbox { UseWarp = true };
        var opened = await box.Open();
        string initial = opened.Image();
        var front = await box.Ok("set", "--view", "front", "--background", "#14283C");
        string frontPath = front.Image();
        var sheet = await box.Ok("sheet", "--skins", "1,0", "--columns", "2", "--size", "96x96");
        string sheetPath = sheet.Image(192, 96);
        var shot = await box.Ok("shot", "--size", "96x96", "-o", @"实际输出\三角形.png");
        Assert.Equal(2, shot.Revision());
        string shotPath = shot.Image(96, 96);
        await box.Ok("close");

        // Decode the final files independently with Windows GDI+. The triangle covers
        // the centre from +X. Its unlit vertex colour changes from red to green on skin 1.
        AssertColor(initial, 0, 0, 0x30343B);
        AssertColor(frontPath, 512, 512, 0xFF0000);
        AssertColor(sheetPath, 48, 48, 0x00FF00);
        AssertColor(sheetPath, 144, 48, 0xFF0000);
        AssertColor(shotPath, 48, 48, 0xFF0000);
        AssertColor(shotPath, 0, 0, 0x14283C);
    }

    internal static void AssertColor(string path, int x, int y, int rgb)
    {
        using (var stream = File.OpenRead(path))
        {
            Span<byte> signature = stackalloc byte[8];
            stream.ReadExactly(signature);
            Assert.True(signature.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        }
        var input = new StartupInput { Version = 1 };
        Assert.Equal(0, GdiplusStartup(out var token, ref input, 0));
        nint bitmap = 0;
        try
        {
            Assert.Equal(0, GdipCreateBitmapFromFile(path, out bitmap));
            Assert.Equal(0, GdipBitmapGetPixel(bitmap, x, y, out int actual));
            foreach (int shift in new[] { 0, 8, 16 })
                Assert.InRange(Math.Abs(((actual >> shift) & 255) - ((rgb >> shift) & 255)), 0, 2);
        }
        finally
        {
            if (bitmap != 0) GdipDisposeImage(bitmap);
            GdiplusShutdown(token);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInput
    {
        public uint Version;
        public nint DebugCallback;
        public int SuppressThread;
        public int SuppressCodecs;
    }

    [DllImport("gdiplus.dll")] private static extern int GdiplusStartup(out nint token, ref StartupInput input, nint output);
    [DllImport("gdiplus.dll")] private static extern void GdiplusShutdown(nint token);
    [DllImport("gdiplus.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GdipCreateBitmapFromFile(string path, out nint bitmap);
    [DllImport("gdiplus.dll")] private static extern int GdipBitmapGetPixel(nint bitmap, int x, int y, out int color);
    [DllImport("gdiplus.dll")] private static extern int GdipDisposeImage(nint image);
}

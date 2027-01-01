using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.C;
using Pwmv.Cli;
using Pwmv.Core;
using Pwmv.Core.Commands;
using Pwmv.Core.Models;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.F;

[Trait("Category", "PwmvWarp")]
public sealed class SourceRenderTests
{
    private static readonly Camera Camera = new(Vector3.Zero, 6, 0, 0, 0, 90);
    private static readonly ImageSize Size = new(240, 120);

    // Exercise the real CLI parser, viewer, mounts, model reader and PNG
    // publisher in-process so the test can force WARP even on a GPU host.
    [Fact]
    public void SplitVpkReachesWarpThroughTheRegisteredAdapterAndCliCommands()
    {
        using var content = new ResourceFixture();
        var vtx = StudioFile.Vtx();
        foreach (int group in new[] { 101, 195 }) Panels.Shorts(vtx, group + 52, 0, 2, 1);
        content.MakeSplitModel(StudioFile.Source("cup", version: 48), StudioFile.Vvd(), vtx);
        content.GameInfo("game+mod |all_source_engine_paths|hl2/pak01.vpk");
        var adapters = new List<IModelAdapter>();
        typeof(ViewerComposition).GetMethod("RegisterSource", BindingFlags.NonPublic | BindingFlags.Static)
            ?.Invoke(null, [adapters]);
        var services = new ViewerServices(new SceneLoader(content.Resolver(), adapters), () => new SceneRenderer(true));
        using var viewer = new Viewer("panels");
        string path = content.At("output.png");
        void Publish(params string[] args)
        {
            var command = Arguments.Parse([.. args, "--json", "-o", path], default);
            var result = viewer.Execute(command, () => services, default);
            Assert.True(result.ExitCode == 0, result.Data.ToString());
            Assert.True(File.Exists(path));
        }
        Publish("open", "-i", "game:models/cup.mdl", "-p", "demo");
        Publish("set", "-s", "panels", "--view", "top", "--target", "0.25,0.25,0", "--distance", "4", "--fov", "90");
        Publish("shot", "-s", "panels", "--size", "128x96");
        var shot = PreviewPng.Read(path, 128, 96);
        shot.Expect(64, 48, 0x00b4ff);
        shot.Expect(0, 0, 0x30343b);
    }

    [Theory]
    [InlineData(44, "sdk2013sp")]
    [InlineData(48, "sdk2013mp")]
    [InlineData(49, "sdk2013mp")]
    public void WarpRendersStandardCustomAndBrokenMaterialsInOnePass(int version, string template)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        using var scene = SourceEntry.Load(Panels.Create(version, template));
        var frame = scene.Evaluate(scene.Initial, default);
        var image = renderer.Draw(new(frame, Camera, Background, Size));
        CheckPanels(image);

        var custom = frame.Meshes.First(m => m.Material.Index == 1).Material;
        Assert.Equal("PanelShader", custom.Shader, ignoreCase: true);
        Assert.Equal(BlendMode.Opaque, custom.Blend);
        Assert.Contains(custom.Warnings, w => w.Code == "material_fallback");
        var missing = frame.Meshes.First(m => m.Material.Index == 2).Material;
        Assert.Equal(BlendMode.Opaque, missing.Blend);
        Assert.Contains(missing.Missing, path => path.Replace('\\', '/').EndsWith("lab/absent.vtf"));
        Assert.Contains(missing.Warnings, w => w.Code == "material_fallback");

        // Advancing one unit towards the camera changes the scale from 20
        // to 24 pixels/unit. The left edge moves from x = 25 to x = 6.
        var moved = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        var closer = renderer.Draw(new(moved, Camera, Background, Size));
        closer.Expect(4, 45, Background);
        closer.Expect(14, 45, 0xdc1824);

        var swap = scene.Evaluate(scene.Initial with { Skin = 1 }, default);
        renderer.Draw(new(swap, Camera, Background, Size)).Expect(40, 60, Lit(0x24a848, 1.30));
        var low = scene.Evaluate(scene.Initial with { Lod = 1 }, default);
        var reduced = renderer.Draw(new(low, Camera, Background, Size));
        reduced.Expect(32, 45, 0x2448b4);
        reduced.Expect(47, 74, Background);
        var single = scene.Evaluate(scene.Initial with
        {
            Lod = 1, Skin = 1, Bodygroups = new Dictionary<int, int> { [0] = 1 }
        }, default);
        var alternate = renderer.Draw(new(single, Camera, Background, Size));
        alternate.Expect(112, 45, 0xc8bc28);
        alternate.Expect(127, 74, Background);
        alternate.Expect(32, 45, Background);
        CheckPanels(renderer.Draw(new(frame, Camera, Background, Size)));
    }

    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData("sdk2013mp")]
    public void Version75TextureAloneTriggersGrayFallback(string template)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        foreach (int minor in new[] { 4, 5 })
        {
            var files = Panels.Create(template: template);
            files.Add("materials/lab/chart.vtf", Panels.Texture(0x30b060, minor: minor));
            using var scene = SourceEntry.Load(files);
            var frame = scene.Evaluate(scene.Initial, default);
            var panel = frame.Meshes.First(m => m.Material.Index == 0).Material;
            var image = renderer.Draw(new(frame, Camera, Background, Size));
            if (minor == 4)
            {
                Assert.Empty(panel.Warnings);
                image.Expect(40, 60, 0x30b060);
            }
            else
            {
                Assert.Contains(panel.Warnings, w => w.Code == "material_fallback");
                Gray(image.Rgb(40, 60));
                image.Expect(40, 60, image.Rgb(120, 60));
            }
            image.Expect(80, 60, Lit(0xa06030, 1.30));
        }
    }

    // 240-wide image at distance 6, 90-degree horizontal FOV. One model
    // unit spans 20 pixels. The foreground is five 30x60 rectangles.
    internal static void CheckPanels(Pixels image)
    {
        image.Expect(32, 45, 0xdc1824);
        image.Expect(47, 45, 0x28c83c);
        image.Expect(32, 74, 0x2454e0);
        image.Expect(47, 74, 0xeec64a);
        image.Expect(80, 60, Lit(0xa06030, 1.30));
        image.Expect(160, 60, Lit(0xa06030, .30));
        Assert.True(Gray(image.Rgb(120, 60)) > Gray(image.Rgb(200, 60)));
        for (int y = 0; y < 120; y++)
        for (int x = 0; x < 240; x++)
        {
            bool covered = y >= 30 && y < 90 && x >= 25 && x < 215 && (x - 25) % 40 < 30;
            if (covered != (image.Rgb(x, y) != Background))
                Assert.Fail($"Unexpected foreground mask at ({x}, {y}).");
        }
    }

    private static int Gray(uint rgb)
    {
        int r = (int)(rgb >> 16);
        Assert.InRange(r, 1, 254);
        Assert.InRange((int)(rgb >> 8 & 255), r - 1, r + 1);
        Assert.InRange((int)(rgb & 255), r - 1, r + 1);
        return r;
    }

    // Independent sRGB transfer around the measured HLMV linear light factors.
    internal static uint Lit(uint color, double factor)
    {
        uint Channel(int shift)
        {
            double c = (color >> shift & 255) / 255d;
            double linear = factor * (c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4));
            double encoded = linear <= .0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1 / 2.4) - .055;
            return (uint)Math.Round(Math.Min(1, encoded) * 255) << shift;
        }
        return Channel(16) | Channel(8) | Channel(0);
    }
}

// Decode real CLI files independently of the D3D renderer, without a window.
internal static class PreviewPng
{
    internal static Pixels Read(string path, int width, int height)
    {
        var input = new StartupInput { Version = 1 };
        Assert.Equal(0, GdiplusStartup(out var token, ref input, 0));
        try
        {
            Assert.Equal(0, GdipCreateBitmapFromFile(path, out var bitmap));
            try
            {
                var data = new byte[width * height * 4];
                int offset = 0;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Assert.Equal(0, GdipBitmapGetPixel(bitmap, x, y, out uint argb));
                    data[offset++] = (byte)(argb >> 16);
                    data[offset++] = (byte)(argb >> 8);
                    data[offset++] = (byte)argb;
                    data[offset++] = (byte)(argb >> 24);
                }
                return new(new(width, height), data);
            }
            finally { GdipDisposeImage(bitmap); }
        }
        finally { GdiplusShutdown(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInput
    {
        internal uint Version;
        internal nint DebugCallback;
        internal int SuppressThread;
        internal int SuppressCodecs;
    }

    [DllImport("gdiplus.dll")] private static extern int GdiplusStartup(out nint token, ref StartupInput input, nint output);
    [DllImport("gdiplus.dll")] private static extern void GdiplusShutdown(nint token);
    [DllImport("gdiplus.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GdipCreateBitmapFromFile(string path, out nint bitmap);
    [DllImport("gdiplus.dll")] private static extern int GdipBitmapGetPixel(nint bitmap, int x, int y, out uint color);
    [DllImport("gdiplus.dll")] private static extern int GdipDisposeImage(nint image);
}

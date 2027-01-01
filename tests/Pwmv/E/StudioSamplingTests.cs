using System.Buffers.Binary;
using System.Numerics;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using Xunit.Abstractions;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class StudioSamplingTests(ITestOutputHelper output)
{
    private static readonly Lighting White = new(Enumerable.Repeat(Vector3.One, 6).ToArray(), Vector3.UnitZ, Vector3.Zero);

    [Fact]
    public void PaletteMaterialsRequestGeneratedMipsAndThe16xSampler()
    {
        Panel[] panels = [new(), new(Flags: 3), new(Flags: 0x40), new(Flags: 0x60)];
        using var files = new ModelFiles(new GoldFile(panels).Bytes());
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        Assert.Equal(panels.Length, frame.Meshes.Count);
        Assert.All(frame.Meshes, mesh =>
        {
            var texture = Assert.Single(mesh.Material.Textures);
            Assert.True(texture.GenerateMips);
            Assert.Empty(texture.Mips);
            Assert.Equal(TextureFilter.Anisotropic, texture.Filter);
        });
    }

    [Fact]
    public void WarpPreservesNarrowAxisStripesAtAnObliqueAngle()
    {
        var bytes = new GoldFile([new(0x00ff00, RepeatU: 4)]).Bytes();
        int pixels = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(188));
        for (int row = 0; row < 8; row += 2) bytes.AsSpan(pixels + row * 16, 16).Clear();
        using var files = new ModelFiles(bytes);
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        var mesh = Assert.Single(frame.Meshes);
        var texture = Assert.Single(mesh.Material.Textures);
        // At the center, focal length 128 and distance 64 project the four-unit
        // panel to 8 px vertically, 4 px horizontally at yaw 60. Four U repeats
        // give a 64/4 by 8/8 = 16:1 texel footprint. Rows 3 and 4 are green and black.
        using var renderer = new SceneRenderer(useWarp: true);
        var camera = new Camera(Vector3.Zero, 64, 60, 0, 0, 90);
        int[] Sample(SceneFrame input)
        {
            var image = renderer.Render(new(input, camera, 0, new(256, 256), White), default);
            return Enumerable.Range(126, 4).Select(y => (int)(image.Rgb(128, y) >> 8 & 255)).ToArray();
        }
        int[] Reference(TextureFilter filter)
        {
            var material = mesh.Material with { Textures = [texture with { Filter = filter }] };
            return Sample(frame with { Meshes = [mesh with { Material = material }] });
        }

        var actual = Sample(frame);
        var trilinear = Reference(TextureFilter.Trilinear);
        var anisotropic = Reference(TextureFilter.Anisotropic);
        output.WriteLine($"G rows 2..5: scene [{string.Join(',', actual)}], trilinear [{string.Join(',', trilinear)}], " +
            $"anisotropic [{string.Join(',', anisotropic)}]");
        // Every lower mip has equal parts green and black, encoded by the studio shader as 255 * .5^.8.
        Assert.All(trilinear, value => Assert.InRange(value, 144, 150));
        for (int i = 0; i < anisotropic.Length; i++)
            Assert.InRange(anisotropic[i], i % 2 == 0 ? 0 : 220, i % 2 == 0 ? 40 : 255);
        Assert.Equal(anisotropic, actual);
    }

    [Theory]
    [InlineData(1, 0xcb5400)]
    [InlineData(-1, 0x54cb00)]
    public void ChromeKeepsSignedSubtexelCoordinates(int sign, int expected)
    {
        // At yaw zero the eye is on the normal bone's +X axis. A normal with
        // Y=Z=1/128 moves U right and V up by 1/4 texel from the central seam.
        float offset = sign / 128f;
        var normal = new Vector3(MathF.Sqrt(1 - 2 * offset * offset), offset, offset);
        var bytes = new GoldFile([new(Flags: 2, Normal: normal)]).Bytes();
        int pixels = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(188));
        int palette = pixels + 64 * 64;
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
            bytes[pixels + y * 64 + x] = (byte)(x / 32 + 2 * (y / 32));
        // Red steps at U=32, green at V=32. The two bilinear weights are .75
        // and .25, giving 203 and 84 after the studio color exponent of .8.
        bytes[palette + 3] = bytes[palette + 9] = 255;
        bytes[palette + 7] = bytes[palette + 10] = 255;
        using var files = new ModelFiles(bytes);
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        using var renderer = new SceneRenderer(useWarp: true);
        var image = renderer.Render(new(frame, Front, 0, new(128, 128), White), default);
        image.Expect(64, 64, (uint)expected);
        image.Expect(48, 80, (uint)expected);
    }
}

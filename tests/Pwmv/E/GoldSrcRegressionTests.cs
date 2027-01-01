using System.Buffers.Binary;
using System.Numerics;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pwmv.Core.Contracts;
using Pwmv.Core.GoldSrc;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class GoldSrcRegressionTests
{
    [Theory]
    [InlineData(0, 0x8020, 0, 0)]
    [InlineData(0, 0x8020, 128, 180)]
    [InlineData(0, 0x8020, 255, 358.59375)]
    [InlineData(4, 0x20, 32, 22.5)]
    [InlineData(4, 0x20, 64, 45)]
    [InlineData(4, 0x20, 210, 45)]
    public void RotationLoopAndMouthHaveDifferentByteScales(int channel, int type, byte value, float degrees)
    {
        var fixture = new GoldFile();
        fixture.RotaryController();
        var bytes = fixture.Bytes();
        int controller = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(152));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(controller + 4), type);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(controller + 8), 0);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(controller + 12), channel == 4 ? 45 : 360);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(controller + 20), channel);
        using var files = new ModelFiles(bytes);
        using var scene = Assert.IsType<GoldScene>(files.Load());
        var controls = new byte[5];
        controls[channel] = value;
        var pose = scene.Evaluate(scene.Initial, 0, 0, controls, default).Pose;
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        Assert.True(Vector3.Distance(new(2 * cos, 2 * sin, 0), pose.Bones[1].ToModel.Translation) < 1e-5f);
    }

    [Fact]
    public void BlendedParentRotationTransformsTheChildAfterMixing()
    {
        var fixture = new GoldFile(blends: 4);
        fixture.Channel(1, 0, 5, 0x0201, 90);
        fixture.Channel(2, 0, 5, 0x0201, 30);
        fixture.Channel(3, 0, 5, 0x0201, 150);
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = Assert.IsType<GoldScene>(files.Load());
        var frame = scene.Evaluate(scene.Initial, 85, 153, default);
        // 1/3 of the way along each row gives 30 and 70 degrees. Then mix at 0.6.
        var (sin, cos) = MathF.SinCos(54 * MathF.PI / 180);
        Assert.True(Vector3.Distance(new(2 * cos, 2 * sin, 0), frame.Pose.Bones[1].ToModel.Translation) < 1e-5f);
        var blends = Assert.Single(scene.Inspect("sequences", frame, default).Rows).Fields.GetProperty("blends");
        Assert.Equal(2, blends.GetArrayLength());
        Assert.True(blends[1].GetProperty("active").GetBoolean());
    }

    [Fact]
    public void PackedBodyAndSkinSelectTheActualUvDivisors()
    {
        using var files = new ModelFiles(new GoldFile([new(), new(), new(), new(Flags: 3)], bodyChoices: true).Bytes());
        using var scene = Assert.IsType<GoldScene>(files.Load());
        var frame = scene.Evaluate(scene.Initial with { Skin = 1, Bodygroups = scene.Bodygroups(2) }, default);
        Assert.Equal(new[] { 3, 0 }, frame.Meshes.Select(m => m.Material.Index));
        Assert.Equal(new(.25f, .125f), frame.Meshes[0].Vertices.Span[3].Uv);
        Assert.Equal(new(4, 8), frame.Meshes[1].Vertices.Span[3].Uv);
        Assert.Equal(MeshOrder.Submission, frame.Order);
        Assert.Equal("invalid_argument", Assert.Throws<ViewerException>(() =>
            scene.Evaluate(scene.Initial with { Skin = 2 }, default)).Error.Code);
        Assert.Equal("invalid_argument", Assert.Throws<ViewerException>(() =>
            scene.Evaluate(scene.Initial with { Sequence = -1 }, default)).Error.Code);
    }

    [Fact]
    public void AbsentSequenceTableKeepsTheReferencePose()
    {
        var bytes = new GoldFile().Bytes();
        bytes.AsSpan(164, 16).Clear();
        using var files = new ModelFiles(bytes);
        using var scene = files.Load();
        Assert.Null(scene.Initial.Sequence);
        Assert.Null(scene.Initial.Frame);
        Assert.Empty(scene.Describe(scene.Initial).Sequences);
        var frame = scene.Evaluate(scene.Initial, default);
        Assert.Equal(new(2, 0, 0), frame.Pose.Bones[1].ToModel.Translation);
        Assert.Empty(scene.Info.Warnings);
    }

    [Fact]
    public void DamagedOptionalTextureLeavesTheExternalSequenceUsable()
    {
        using var files = new ModelFiles(StudioFile.Gold("guard", null, separateSequence: true),
            [0, 1, 2], StudioFile.SequenceGroup("guard"));
        using var scene = files.Load();
        Assert.Equal("invalid_dependency", Assert.Single(scene.Info.Warnings).Code);
        var frame = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        Assert.Equal(3.25f, frame.Pose.Bones[0].ToModel.Translation.X);
        var material = Assert.Single(scene.Inspect("materials", frame, default).Rows);
        Assert.Equal("guardT.mdl", material.Status.Path);
        Assert.Equal("untextured", material.Fields.GetProperty("program").GetString());
        Assert.Equal("untextured", frame.State.Mode);
    }

    [Fact]
    public void NonFiniteControllerIsRejectedAtLoad()
    {
        var fixture = new GoldFile();
        fixture.MotionAndController(float.NaN, 1);
        using var files = new ModelFiles(fixture.Bytes());
        Assert.Equal("invalid_model", Assert.Throws<ViewerException>(() => files.Load()).Error.Code);
    }

    [Fact]
    public void WarpMatchesHl25SixAxisLightProbeWithNoOverride()
    {
        Vector3[] normals = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
        int[] ordinary = [106, 106, 106, 106, 150, 16];
        using var renderer = new SceneRenderer(useWarp: true);
        foreach (int flags in new[] { 0, 1, 4 })
        {
            var panels = normals.Select((n, i) => new Panel(Flags: flags, Normal: n, Y: 4 * i - 10)).ToArray();
            using var files = new ModelFiles(new GoldFile(panels).Bytes());
            using var scene = files.Load();
            var frame = scene.Evaluate(scene.Initial, default);
            var image = renderer.Render(new(frame, new(Vector3.Zero, 16, 0, 0, 0, 90), 0, new(128, 128)), default);
            for (int i = 0; i < 6; i++)
            {
                int expected = flags == 1 ? 123 : ordinary[i];
                var pixel = image.Rgb(24 + i * 16, 64);
                for (int shift = 0; shift < 24; shift += 8)
                    Assert.InRange((int)(pixel >> shift & 255), expected - 2, expected + 2);
            }
        }
    }

    [Fact]
    public void WarpMinifiesStudioPaletteColorsUsingGeneratedMips()
    {
        var bytes = new GoldFile([new(0x00ff00)]).Bytes();
        int pixels = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(188));
        // Green, black, black, black. At four texels per screen pixel the
        // centers see black without mips, but the filtered green level is 1/4.
        for (int i = 0; i < 16 * 8; i++) bytes[pixels + i] = (byte)(i % 4 == 0 ? 37 : 0);
        using var files = new ModelFiles(bytes);
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        using var renderer = new SceneRenderer(useWarp: true);
        var image = renderer.Render(new(frame, new(Vector3.Zero, 64, 0, 0, 0, 90), 0, new(128, 128)), default);
        for (int x = 62; x < 66; x++)
            Assert.InRange((int)(image.Rgb(x, 64) >> 8 & 255), 57, 62);
        var texture = Assert.Single(Assert.Single(frame.Meshes).Material.Textures);
        Assert.False(texture.Srgb);
        Assert.True(texture.GenerateMips);
        Assert.Empty(texture.Mips);
    }

    [Fact]
    public void WarpAddsEncodedStudioColorToTheExistingBackgroundAfterMasking()
    {
        using var files = new ModelFiles(new GoldFile([new(0x008c00, 0x60, Split: true)]).Bytes());
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        using var renderer = new SceneRenderer(useWarp: true);
        var image = renderer.Render(new(frame, new(Vector3.Zero, 8, 0, 0, 0, 90), 0x236141, new(128, 128)), default);
        image.Expect(54, 64, 0x236141);
        // The HL25 green probe contributes 111. Add it directly to background green 97.
        Assert.InRange((int)(image.Rgb(74, 64) >> 8 & 255), 206, 210);
        Assert.Equal(0x230041u, image.Rgb(74, 64) & 0xff00ff);
        Assert.True(frame.EncodedOutput);
    }

    [Fact]
    public async Task BodyAndSkinChangeThePublishedPngAndInspectionTogether()
    {
        Panel[] choices = [new(0xc00000, Y: -2), new(0x00c000, Y: -2),
            new(0x0000c0, Y: 2), new(0xc0c000, Y: 2)];
        using var files = new ModelFiles(new GoldFile(choices, bodyChoices: true).Bytes());
        await files.Open();
        try
        {
            await files.Ok("set", "--view", "front", "--fov", "90", "--target", "0,0,0", "--distance", "8",
                "--bodygroup", "1=1", "--skin", "1");
            var meshes = (await files.Ok("inspect", "materials")).GetProperty("items");
            Assert.Equal(new[] { 0, 3 }, meshes.EnumerateArray().Where(m => m.GetProperty("active").GetBoolean())
                .Select(m => m.GetProperty("index").GetInt32()));
            var shot = await files.Ok("shot", "--size", "128x128", "-o", "skin.png");
            var image = PublishedImage.Read(shot.Image(128, 128));
            MaterialTests.Channels(image, 48, "RG");
            MaterialTests.Channels(image, 80, "R");
        }
        finally { await files.Close(); }
    }
}

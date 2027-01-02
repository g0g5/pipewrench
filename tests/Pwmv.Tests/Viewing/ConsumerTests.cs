using Pwmv.Tests.Cli;
using Pwmv.Tests.Compatibility;
using Pwmv.Tests.Models;
using Pwmv.Tests.Source;
using static Pwmv.Tests.Rendering.RenderFixture;

namespace Pwmv.Tests.Viewing;

public sealed class ConsumerTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(46)]
    [InlineData(47)]
    [InlineData(48)]
    [InlineData(49)]
    public async Task CoreOnlyConsumerRendersAnAuthoredSquareWithoutWorkerDispatch(int version)
    {
        using var box = new Sandbox();
        string output = box.InRoot("preview.png");
        bool gold = version == 10;
        string model = gold ? box.Model : "game:" + ModelSet.Mug;
        string game = "";
        if (gold)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(model)!);
            File.WriteAllBytes(model, MovingSquare.Gold());
        }
        else
        {
            game = MovingSquare.Install(box, version <= 47 ? "sdk2013sp" : "sdk2013mp", "source");
            MovingSquare.Pack(game, MovingSquare.SourceFiles(version, extended: version == 49));
        }

        var state = (await box.Consumer(model, output, gold ? "" : "test", game)).Json();
        Assert.Equal(version, state.GetProperty("Version").GetInt32());
        Assert.Equal(gold ? "goldsrc" : "source", state.GetProperty("Engine").GetString());
        Assert.Equal(2, state.GetProperty("Revision").GetInt32());
        Assert.Equal(1, state.GetProperty("Pose").GetProperty("Frame").GetDouble());
        Assert.Equal(90, state.GetProperty("Camera").GetProperty("Fov").GetDouble());
        var warnings = state.GetProperty("Warnings").EnumerateArray();
        Assert.Equal(version == 49 ? 1 : 0, warnings.Count(w => w.GetProperty("Code").GetString() == "unverified_format"));

        // The middle frame puts the green square at Z=0, right at the image center.
        var pixels = PreviewPng.Read(output, 128, 128);
        // GoldSrc lights the texture, while the Source material is unlit.
        uint center = pixels.Rgb(64, 64);
        Assert.Equal(0u, center & 0xff00ff);
        Assert.True((center & 0xff00) > 0x1400);
        pixels.Expect(64, 48, 0x30343b);
        Assert.Single(Directory.GetFiles(box.Root, "*.png", SearchOption.AllDirectories));
    }
}

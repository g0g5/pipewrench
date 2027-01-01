using System.Text.Json;
using Pipewrench.Tests.Pwmv.A;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class GibBodyTests
{
    [Fact]
    public void AllBlankDefaultsSelectOnlyTheFirstSubmodelWithGeometryInFileOrder()
    {
        var fixture = new GoldFile([new(0x00c000), new(0xc00000)], parts:
        [
            ("unused", [[]]),
            ("pieces", [[], [], [0], [1]]),
            ("optional", [[], [1]])
        ]);
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        var initial = scene.Initial;
        Assert.Equal(0, initial.Bodygroups[0]);
        Assert.Equal(2, initial.Bodygroups[1]);
        Assert.Equal(0, initial.Bodygroups[2]);
        var mesh = Assert.Single(scene.Evaluate(initial, default).Meshes);
        Assert.Equal(0, mesh.Material.Index);
        Assert.Equal(6, mesh.Indices.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CliReportsTheVisibleInitialChoiceAllowsBlankAndResets(bool laterGroupVisible)
    {
        // Like HL25 concrete_gibs, mechgibs and metalgibs, 'parts' starts with a
        // named zero-mesh model. The control already has geometry in a later group.
        var fixture = new GoldFile([new(0x00c000), new(0xc00000)], parts: laterGroupVisible
            ? [("parts", [[], [1]]), ("base", [[0], []])]
            : [("parts", [[], [0], [1]])]);
        using var files = new ModelFiles(fixture.Bytes());
        var opened = await files.Open();
        try
        {
            var initial = opened.GetProperty("settings");
            var groups = initial.GetProperty("bodygroups");
            Assert.Equal(laterGroupVisible ? 0 : 1, groups.GetProperty("0").GetInt32());
            if (laterGroupVisible) Assert.Equal(0, groups.GetProperty("1").GetInt32());
            Assert.True(JsonElement.DeepEquals(initial, (await files.Ok("state")).GetProperty("settings")));
            MaterialTests.Channels(await Shot(), 64, "G");

            var blank = await files.Ok("set", "--bodygroup", laterGroupVisible ? "1=1" : "0=0");
            var selected = blank.GetProperty("settings").GetProperty("bodygroups");
            Assert.Equal(0, selected.GetProperty("0").GetInt32());
            if (laterGroupVisible) Assert.Equal(1, selected.GetProperty("1").GetInt32());
            (await Shot()).Expect(64, 64, 0x30343b);

            var reset = await files.Ok("reset");
            Assert.True(JsonElement.DeepEquals(initial, reset.GetProperty("settings")));
            MaterialTests.Channels(await Shot(), 64, "G");
        }
        finally { await files.Close(); }

        async Task<Pixels> Shot() =>
            PublishedImage.Read((await files.Ok("shot", "--size", "128x128")).Image(128, 128));
    }
}

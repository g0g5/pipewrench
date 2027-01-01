using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class RenderContractTests
{
    [Fact]
    public void LimitsIncludeDefaultSizesAndCommonDisplayOptions()
    {
        using var renderer = Warp();
        var limits = renderer.Limits;
        Assert.True(limits.Image.Width >= 1024 && limits.Image.Height >= 1024);
        Assert.True(limits.Sheet.Width >= 512 && limits.Sheet.Height >= 512);
        Assert.True(limits.MaxCells > 0);
        foreach (var mode in new[] { "textured", "untextured", "wireframe" })
            Assert.Contains(mode, limits.Modes);
        foreach (var overlay in new[] { "wireframe", "bones", "attachments", "hitboxes" })
            Assert.Contains(overlay, limits.Overlays);
    }

    [Fact]
    public void InvalidSizesAndIndicesFailWithoutPoisoningNextDraw()
    {
        using var renderer = Warp();
        var quad = Quad(Surface(Red));
        var shot = Shot(quad);
        int over = checked(renderer.Limits.Image.Width + 1);
        Assert.Throws<ViewerException>(() => renderer.Render(shot with { Size = new(0, 3) }, default));
        Assert.Throws<ViewerException>(() => renderer.Render(shot with { Size = new(over, 1) }, default));
        var invalid = Shot(quad with { Indices = new[] { 0, 1, quad.Vertices.Length } });
        var error = Assert.Throws<ViewerException>(() => renderer.Render(invalid, default));
        Assert.Equal("render_failed", error.Error.Code);
        renderer.Draw(shot).Expect(64, 48, 0xff0000);
    }

    [Fact]
    public void BadSheetShapesAndTruncatedPixelsAreRejected()
    {
        using var renderer = Warp();
        Pixels one = new(new(1, 1), new byte[4]);
        Pixels two = new(new(2, 1), new byte[8]);
        Pixels shortRow = new(new(2, 1), new byte[7]);
        Assert.Throws<ViewerException>(() => renderer.Compose([one], 0, 0, default));
        Assert.Throws<ViewerException>(() => renderer.Compose([one, two], 2, 0, default));
        Assert.Throws<ViewerException>(() => renderer.Compose([shortRow], 1, 0, default));
        using var destination = new MemoryStream();
        Assert.Throws<ViewerException>(() => renderer.EncodePng(shortRow, destination, default));
        Assert.True(destination.CanWrite);
    }

    [Fact]
    public void PreCancelledWorkDoesNotCloseTheStreamOrDisableTheRenderer()
    {
        using var renderer = Warp();
        var shot = Shot(Quad(Surface(Red)));
        Pixels image = new(new(1, 1), new byte[4]);
        using var destination = new MemoryStream();
        var token = new CancellationToken(canceled: true);
        Assert.ThrowsAny<OperationCanceledException>(() => renderer.Render(shot, token));
        Assert.ThrowsAny<OperationCanceledException>(() => renderer.Compose([image], 1, Background, token));
        Assert.ThrowsAny<OperationCanceledException>(() => renderer.EncodePng(image, destination, token));
        Assert.True(destination.CanWrite);
        Assert.Equal(0, destination.Length);
        renderer.Draw(shot).Expect(64, 48, 0xff0000);
    }
}

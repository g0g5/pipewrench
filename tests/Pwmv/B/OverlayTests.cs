using System.Numerics;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class OverlayTests
{
    [Fact]
    public void WireframeModeRemovesFillWhileWireframeOverlayKeepsIt()
    {
        using var renderer = Warp();
        var shot = Shot(Quad(Surface(Red)));
        var solid = renderer.Draw(shot);
        var lines = renderer.Draw(WithMode(shot, "wireframe"));
        var over = renderer.Draw(WithMode(shot, "textured", "wireframe"));
        solid.Expect(48, 48, 0xff0000);
        lines.Expect(48, 48, Background);
        over.Expect(48, 48, 0xff0000);
        // The shared diagonal must be visible in both wireframe paths.
        Assert.True(ChangesNear(solid, over, 64, 48) > 5);
        Assert.Contains(Enumerable.Range(42, 13), y =>
            Enumerable.Range(58, 13).Any(x => lines.Rgb(x, y) != lines.Rgb(48, 48)));
    }

    [Fact]
    public void OverlaysFollowModelSpaceBonesAttachmentsAndBoneLocalBoxes()
    {
        using var renderer = Warp();
        // 20 px per unit. The four overlays occupy separate quadrants.
        Bone root = new(0, "root", null, Matrix4x4.CreateTranslation(0, -2, 1.5f));
        Bone child = new(1, "tip", 0, Matrix4x4.CreateRotationX(MathF.PI / 2) *
            Matrix4x4.CreateTranslation(0, 0, 1.5f));
        Attachment socket = new(0, "socket", 0, Matrix4x4.CreateTranslation(0, -2, -1.5f));
        Hitbox box = new(0, 0, "box", 1, new(-.2f, -.4f, -2.4f), new(.2f, .4f, -1.6f));
        Pose pose = new([root, child], [socket], [box], []);
        var shot = Shot(Quad(Surface(Red), new(0, 2, -1.5f), 1));
        shot = shot with { Size = new(160, 128), Frame = shot.Frame with { Pose = pose } };
        var baseline = renderer.Draw(shot);
        (string Name, int X, int Y)[] probes =
        [
            ("bones", 60, 34), ("attachments", 40, 94),
            ("hitboxes", 120, 34), ("wireframe", 120, 94)
        ];
        var all = renderer.Draw(WithMode(shot, "textured", probes.Select(p => p.Name).ToArray()));
        foreach (var (name, x, y) in probes)
        {
            var single = renderer.Draw(WithMode(shot, "textured", name));
            Assert.True(ChangesNear(baseline, single, x, y) >= 3, $"Missing {name} near ({x},{y})");
            Assert.True(ChangesNear(baseline, all, x, y) >= 3, $"Missing {name} in combination");
            foreach (var other in probes.Where(p => p.Name != name))
                Assert.Equal(0, ChangesNear(baseline, single, other.X, other.Y));
        }
        Assert.Equal(baseline.Rgba.ToArray(), renderer.Draw(shot).Rgba.ToArray());
        Assert.Equal(root, pose.Bones[0]);
        Assert.Equal(child, pose.Bones[1]);
        Assert.Equal(socket, pose.Attachments[0]);
        Assert.Equal(box, pose.Hitboxes[0]);
    }

    private static RenderRequest WithMode(RenderRequest shot, string mode, params string[] overlays) =>
        shot with { Frame = shot.Frame with { State = shot.Frame.State with { Mode = mode, Overlay = overlays } } };

    private static int ChangesNear(Pixels a, Pixels b, int x, int y)
    {
        int changes = 0;
        for (int j = y - 11; j <= y + 11; j++)
        for (int i = x - 11; i <= x + 11; i++)
            if (a.Rgb(i, j) != b.Rgb(i, j)) changes++;
        return changes;
    }
}

using System.Numerics;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class CameraTests
{
    [Theory]
    [InlineData(200, 100)]
    [InlineData(100, 200)]
    public void FitFramesTheTranslatedSphereWithMarginOnTheNarrowAxis(int width, int height)
    {
        using var renderer = Warp();
        Vector3 center = new(101, -32, 54);
        var shot = Shot(Quad(Surface(Red), center));
        var camera = renderer.Fit(shot.Frame, new(width, height));
        Assert.Equal(center, camera.Target);
        Assert.Equal(-45, camera.Yaw, 3);
        Assert.Equal(35.264, camera.Pitch, 3);
        Assert.Equal(0, camera.Roll);
        Assert.Equal(60, camera.Fov);
        Assert.Equal("perspective", camera.Projection);
        double tangent = Math.Tan(Math.PI / 6) * Math.Min(1, (double)height / width);
        double radius = Math.Sqrt(8);
        double distance = radius / Math.Sin(Math.Atan(tangent));
        Assert.True(double.IsFinite(camera.Distance) && camera.Distance > distance,
            $"Expected a margin beyond distance {distance}, got {camera.Distance}");
    }

    [Theory]
    [InlineData(0, 0, 0, 'Y', 'Z')]
    [InlineData(90, 0, 0, 'x', 'Z')]
    [InlineData(180, 0, 0, 'y', 'Z')]
    [InlineData(-90, 0, 0, 'X', 'Z')]
    [InlineData(0, 90, 0, 'Y', 'x')]
    [InlineData(0, -90, 0, 'Y', 'X')]
    [InlineData(90, 90, 0, 'x', 'y')]
    [InlineData(0, 0, 90, 'z', 'Y')]
    public void ProjectedMarkerUsesCameraAxesAtPolesAndAfterRoll(
        int yaw, int pitch, int roll, char rightAxis, char upAxis)
    {
        using var renderer = Warp();
        // Uppercase is positive, lowercase negative. Place the marker one unit
        // right and half a unit up, halfway from the target to the camera.
        Vector3 right = Axis(rightAxis);
        Vector3 up = Axis(upAxis);
        Vector3 target = new(-5, 6, 9);
        Vector3 center = target + right + .5f * up + 2 * Vector3.Cross(right, up);
        Vertex[] vertices =
        [
            Point(center - .2f * (right + up), 0, 1),
            Point(center + .2f * (right - up), 1, 1),
            Point(center + .2f * up, .5f, 0)
        ];
        DrawMesh marker = new(vertices, new[] { 0, 1, 2 }, Surface(Green));
        var image = renderer.Draw(Shot(marker) with { Camera = new(target, 4, yaw, pitch, roll, 90) });
        // At depth 2 with horizontal FOV 90°, scale is 32 pixels per unit.
        image.Expect(96, 32, 0x00ff00);
        image.Expect(80, 40, Background);
        image.Expect(64, 48, Background);
    }

    private static Vector3 Axis(char axis) => axis switch
    {
        'X' => Vector3.UnitX, 'x' => -Vector3.UnitX,
        'Y' => Vector3.UnitY, 'y' => -Vector3.UnitY,
        'Z' => Vector3.UnitZ, 'z' => -Vector3.UnitZ,
        _ => throw new ArgumentOutOfRangeException(nameof(axis))
    };
}

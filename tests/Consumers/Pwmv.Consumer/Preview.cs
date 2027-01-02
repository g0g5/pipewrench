using System.Numerics;
using Pwmv.Core;

namespace Pwmv.Consumer;

// This assembly is a normal library consumer, with no test framework or access to internals.
public static class Preview
{
    public static ViewerState Render(string model, string output, string? profile, string? gameDir)
    {
        using var viewer = Require(ModelViewer.Open(model, profile, gameDir));
        var camera = new ViewerCamera(Vector3.Zero, Distance: 8, Yaw: 0, Pitch: 0, Fov: 90);
        Require(viewer.Set(new ViewerPose(Sequence: 0, Frame: 1), camera));
        Require(viewer.RenderPng(output, 128, 128));
        return viewer.State;
    }

    private static T Require<T>(ViewerResult<T> result) where T : class =>
        result.Succeeded ? result.Value : throw new InvalidOperationException(
            $"{result.Error.Stage} [{result.Error.Code}] {result.Error.Message}");
}

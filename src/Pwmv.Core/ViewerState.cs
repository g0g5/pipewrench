using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Pwmv.Core.Contracts;

namespace Pwmv.Core;

/// <summary>Zero-based model indices and a possibly fractional frame. Omitted values remain unchanged.
/// Selecting a different sequence resets its frame to zero unless a frame is supplied.</summary>
public sealed record ViewerPose(int? Sequence = null, double? Frame = null, int? Skin = null,
    int? Lod = null, IReadOnlyDictionary<int, int>? Bodygroups = null);

/// <summary>Perspective camera in model units and degrees. Use State.Camera with { ... } to change one field.</summary>
public sealed record ViewerCamera(Vector3 Target, double Distance, double Yaw, double Pitch,
    double Roll = 0, double Fov = 60);

public sealed record ViewerWarning(string Code, string Message, int? Count, string? Path);

/// <summary>Immutable snapshot of the last successful open or update, independent of the viewer lifetime.</summary>
public sealed record ViewerState(long Revision, string Model, int Version, string Engine, string Backend,
    string Baseline, ViewerPose Pose, ViewerCamera Camera, IReadOnlyList<ViewerWarning> Warnings);

public sealed record ViewerError(string Code, string Message, string? Stage, string? Field, string? Reason,
    string? Path, double? Min, double? Max);

/// <summary>A successful value or a diagnostic, including for cancellation.</summary>
public sealed class ViewerResult<T> where T : class
{
    public T? Value { get; }
    public ViewerError? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Succeeded => Value != null;

    internal ViewerResult(T value) => Value = value;
    internal ViewerResult(Failure failure) => Error = new(failure.Code, failure.Message, failure.Stage,
        failure.Field, failure.Reason, failure.Path, failure.Min, failure.Max);
}

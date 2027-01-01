using System.Globalization;
using Pipewrench.Tests.Pwmv.A;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class EvaluateValidationTests
{
    // Same inputs for the command layer and IScene. A known option absent from
    // this model has a different failure from a typo or an unimplemented overlay.
    private static readonly (string Key, string Value, int Exit, string Code, string Field, string? Reason)[] Invalid =
    [
        ("lod", "57", 1, "unsupported_feature", "lod", "model_missing"),
        ("lod", "0", 1, "unsupported_feature", "lod", "model_missing"),
        ("mode", "nonexistent", 2, "invalid_argument", "mode", null),
        ("overlay", "unavailable", 2, "invalid_argument", "overlay", null),
        ("overlay", "attachments", 1, "unsupported_feature", "overlay attachments", "model_missing"),
        ("overlay", "bones,hitboxes", 1, "unsupported_feature", "overlay hitboxes", "model_missing"),
        ("overlay", "bounds", 1, "unsupported_feature", "overlay bounds", "backend_unsupported")
    ];

    private static ModelFiles WithoutAttachmentsOrHitboxes()
    {
        var bytes = new GoldFile().Bytes();
        bytes.AsSpan(156, 8).Clear(); // hitbox count and offset
        bytes.AsSpan(212, 8).Clear(); // attachment count and offset
        return new ModelFiles(bytes);
    }

    public static IEnumerable<object?[]> Rejections() => Invalid.Select(c =>
        new object?[] { c.Key, c.Value, c.Exit, c.Code, c.Field, c.Reason });

    [Theory]
    [MemberData(nameof(Rejections))]
    public void EvaluateRejectsInvalidCandidate(string key, string value, int exit, string code, string field, string? reason)
    {
        using var files = WithoutAttachmentsOrHitboxes();
        using var scene = files.Load();
        var candidate = key switch
        {
            "lod" => scene.Initial with { Lod = int.Parse(value, CultureInfo.InvariantCulture) },
            "mode" => scene.Initial with { Mode = value },
            "overlay" => scene.Initial with { Overlay = value.Split(',') },
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        };
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(candidate, default)).Error;
        Assert.Equal(exit, error.ExitCode);
        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Field);
        Assert.Equal(reason, error.Reason);
    }

    [Fact]
    public async Task CliRejectsTheSameSettingsWithoutCommitting()
    {
        using var files = WithoutAttachmentsOrHitboxes();
        var opened = await files.Open();
        try
        {
            foreach (var (key, value, exit, code, field, reason) in Invalid)
            {
                var error = (await files.Request("set", "--" + key, value)).Error(exit, code);
                Assert.Equal(field, error.GetProperty("field").GetString());
                Assert.Equal(reason, error.TryGetProperty("reason", out var actual) ? actual.GetString() : null);
                Assert.Equal(opened.Revision(), error.Revision());
            }
        }
        finally { await files.Close(); }
    }

    [Theory]
    [InlineData("textured")]
    [InlineData("wireframe")]
    [InlineData("untextured")]
    public void EvaluateKeepsSupportedModesAndPresentOverlays(string mode)
    {
        using var files = new ModelFiles(new GoldFile().Bytes());
        using var scene = files.Load();
        var candidate = scene.Initial with { Mode = mode, Overlay = ["bones", "attachments", "hitboxes"] };
        var frame = scene.Evaluate(candidate, default);
        Assert.Equal(mode, frame.State.Mode);
        Assert.Equal(candidate.Overlay, frame.State.Overlay);
        Assert.Single(frame.Pose.Attachments);
        Assert.Single(frame.Pose.Hitboxes);
    }
}

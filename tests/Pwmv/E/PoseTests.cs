using System.Numerics;
using System.Reflection;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class PoseTests
{
    [Fact]
    public void AdapterAcceptsOnlyVersionTen()
    {
        var type = typeof(IModelAdapter).Assembly.GetType("Pwmv.Core.GoldSrc.GoldSrcAdapter");
        Assert.NotNull(type);
        var adapter = Assert.IsAssignableFrom<IModelAdapter>(Activator.CreateInstance(type, nonPublic: true));
        Assert.Equal(new[] { 10 }, Enumerable.Range(0, 61).Where(adapter.Supports));
    }

    [Fact]
    public void GroupOneUsesTheSeparateAnimationAndSeparateSkin()
    {
        using var files = ModelFiles.Guard();
        using var scene = files.Load();
        var first = scene.Evaluate(scene.Initial, default);
        var last = At(scene, 1);
        var middle = At(scene, .5);
        Assert.Equal(1.25f, first.Pose.Bones[0].ToModel.M41);
        Assert.Equal(2.25f, middle.Pose.Bones[0].ToModel.M41);
        Assert.Equal(3.25f, last.Pose.Bones[0].ToModel.M41);
        var mesh = Assert.Single(first.Meshes);
        Assert.Equal(1.25f, mesh.Vertices.ToArray().Min(v => v.Position.X), 5);
        var texture = Assert.Single(mesh.Material.Textures);
        Assert.Equal(new byte[] { 150, 100, 25, 255 }, texture.Rgba.Span[..4].ToArray());
        Assert.Equal(1.25, Assert.Single(scene.Inspect("bones", first, default).Rows).Fields
            .GetProperty("toModel")[12].GetDouble());
    }

    [Fact]
    public void GroupZeroIgnoresTheNonzeroBaseEvenWhenBothAddressesDecode()
    {
        var fixture = new GoldFile();
        fixture.CompetingOffset();
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        Assert.Equal(-20, At(scene, .5).Pose.Bones[0].ToModel.M42);
    }

    [Fact]
    public void InspectListsOriginalEntriesAndPreservesEventOptions()
    {
        using var files = new ModelFiles(new GoldFile().Bytes());
        using var scene = files.Load();
        var frame = At(scene, 1);
        var sections = scene.Describe(frame.State).Sections;
        var expected = new Dictionary<string, int>
        {
            ["model"] = 1, ["bones"] = 2, ["attachments"] = 1, ["hitboxes"] = 1, ["events"] = 1,
            ["bodygroups"] = 1, ["skins"] = 2, ["sequences"] = 1, ["materials"] = 1, ["textures"] = 1
        };
        foreach (var (section, count) in expected)
        {
            Assert.Contains(section, sections);
            var inspection = scene.Inspect(section, frame, default);
            Assert.Equal(section != "model", inspection.IsList);
            Assert.Equal(count, inspection.Rows.Count);
            Assert.All(inspection.Rows, row => Assert.True(row.Status.Available, section));
            if (section == "events")
                Assert.Contains("click.wav", inspection.Rows[0].Fields.GetRawText());
        }
    }

    [Fact]
    public void RepeatsValidTailAndInterpolatesAcrossRunsIncludingSignedValues()
    {
        var fixture = new GoldFile();
        fixture.Frames(6);
        fixture.Channel(0, 0, 1, 0x0402, -8, 4, 0x0202, 10, -2);
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        (double Frame, float Value)[] samples = [(0, -8), (.5, -2), (1.5, 4), (3, 4), (3.5, 7), (4, 10), (5, -2)];
        foreach (var (frame, expected) in samples)
            Assert.Equal(expected, At(scene, frame).Pose.Bones[0].ToModel.M42, 5);
        Assert.ThrowsAny<OperationCanceledException>(() => scene.Evaluate(scene.Initial, new(true)));
    }

    [Theory]
    [InlineData(0x0001)] // zero total
    [InlineData(0x0200)] // no samples
    [InlineData(0x0102)] // valid exceeds total
    [InlineData(0x0202)] // missing second sample
    [InlineData(0x0101)] // ends after frame zero
    public void MalformedPrimaryRunsNeverReachRendering(int header)
    {
        var fixture = new GoldFile();
        fixture.Channel(0, 0, 0, header, 12);
        using var files = new ModelFiles(fixture.Bytes());
        var failure = Assert.Throws<ViewerException>(() => files.Load());
        Assert.Equal("invalid_model", failure.Error.Code);
    }

    [Fact]
    public void QuarterTurnSampleHasConstantAngularVelocityAndControllerUsesDegrees()
    {
        var fixture = new GoldFile();
        fixture.Channel(0, 0, 5, 0x0202, 0, 120);
        fixture.RotaryController();
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        // 30 degrees from the sample and 30 from the controller rotate the two-unit child offset.
        Near(new(1, MathF.Sqrt(3), 0), At(scene, .25).Pose.Bones[1].ToModel.Translation);
    }

    [Fact]
    public void ShortRotationArcPropagatesToChildNormalsSocketAndLocalHitbox()
    {
        var fixture = new GoldFile();
        fixture.Channel(0, 0, 5, 0x0202, 170, -170);
        fixture.Channel(0, 1, 5, 0x0201, 90);
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        var frame = At(scene, .5);
        var joint = frame.Pose.Bones[1];
        Assert.Equal(0, joint.Parent);
        Near(new(-2, 0, 0), joint.ToModel.Translation);
        var tip = Assert.Single(frame.Pose.Attachments);
        Assert.Equal(1, tip.Bone);
        Near(new(-2, -1, 0), tip.ToModel.Translation);
        var box = Assert.Single(frame.Pose.Hitboxes);
        Assert.Equal(1, box.Bone);
        Assert.Equal(new(-1, -2, -3), box.Min);
        Assert.Equal(new(4, 5, 6), box.Max);
        var vertices = Assert.Single(frame.Meshes).Vertices.ToArray();
        Assert.All(vertices, vertex => Near(-Vector3.UnitY, vertex.Normal));
        Assert.Contains(vertices, v => Vector3.Distance(v.Position, new(0, 2, 2)) < .0001f && v.Uv == Vector2.Zero);
    }

    [Theory]
    [InlineData(-25, -15, -15)]
    [InlineData(15, 25, 15)]
    [InlineData(-16, 16, 0)]
    public void ControllerAddsToScaledMotionAndOnlyMarkedRootAxesAreZeroed(int from, int to, int offset)
    {
        var fixture = new GoldFile();
        fixture.MotionAndController(from, to);
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        var frame = At(scene, .5);
        var root = frame.Pose.Bones[0].ToModel.Translation;
        Assert.Equal(0, root.X);
        Assert.Equal(0, root.Z);
        // 7 + (-6 + 2) / 2 * .5. The byte nearest zero for [-16,16] differs by 16/255.
        Assert.InRange(Math.Abs(root.Y - (6 + offset)), 0, .063f);
        Near(root + new Vector3(2, 0, 0), frame.Pose.Bones[1].ToModel.Translation);
        Assert.Single(scene.Inspect("controllers", frame, default).Rows);
    }

    [Theory]
    [InlineData(2, 0, 0, -20, -20)]
    [InlineData(2, 255, 0, 20, -20)]
    [InlineData(2, 51, 0, -12, -20)]
    [InlineData(4, 0, 255, -20, 20)]
    [InlineData(4, 255, 255, 40, 60)]
    [InlineData(4, 51, 153, -9.6, 8.8)] // weights .32, .08, .48, .12
    [InlineData(9, 0, 255, -20, -20)]
    [InlineData(9, 255, 0, 0, -20)]
    [InlineData(9, 255, 255, 0, -20)]
    [InlineData(9, 128, 128, -9.9607843, -20)]
    public void CyclerUsesTwoLanesExceptForBilinearFour(int count, byte x, byte y, double expectedY, double expectedZ)
    {
        var fixture = new GoldFile(blends: count);
        // Asymmetric fourth corner distinguishes bilinear interpolation from independent additive offsets.
        (int Y, int Z)[] corners = [(-20, -20), (20, -20), (-20, 20), (40, 60)];
        for (int lane = 0; lane < count; lane++)
        {
            var (dy, dz) = count == 9 ? ((lane % 3 - 1) * 20, (lane / 3 - 1) * 20) : corners[lane];
            fixture.Channel(lane, 0, 1, 0x0201, dy);
            fixture.Channel(lane, 0, 2, 0x0201, dz);
        }
        using var files = new ModelFiles(fixture.Bytes());
        using var scene = files.Load();
        // ModelState has no raw blend bytes. Replay the same scene with the cycler's two channels.
        var evaluate = scene.GetType().GetMethod("Evaluate", BindingFlags.Instance | BindingFlags.NonPublic |
            BindingFlags.Public, null, [typeof(ModelState), typeof(byte), typeof(byte), typeof(CancellationToken)], null);
        Assert.NotNull(evaluate);
        var frame = Assert.IsType<SceneFrame>(evaluate.Invoke(scene, [scene.Initial, x, y, CancellationToken.None]));
        Near(new(0, (float)expectedY, (float)expectedZ), frame.Pose.Bones[0].ToModel.Translation);
        var vertices = Assert.Single(frame.Meshes).Vertices.ToArray();
        Assert.Equal(expectedY + 2, vertices.Max(v => v.Position.Y), 4);
        Assert.Equal(expectedZ - 2, vertices.Min(v => v.Position.Z), 4);
    }

    private static SceneFrame At(IScene scene, double frame) => scene.Evaluate(scene.Initial with { Frame = frame }, default);
    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < .0001f, $"Expected {expected}, got {actual}");
}

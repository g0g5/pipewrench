using System.Numerics;
using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;

namespace Pipewrench.Tests.Pwmv.G;

public sealed class AdvancedPoseTests
{
    private const int Bones = 1800, Chain = 2500, Data = 2640;

    // Two 3-4-5 segments. The hip moves along X, with a knee initially
    // displaced three units toward +X. The root has no preferred bend.
    private static byte[] Leg(bool include)
    {
        var file = Source(include: include);
        Array.Resize(ref file, 2880);
        Ints(file, 76, file.Length);
        Ints(file, 156, 3, Bones);
        for (int i = 0; i < 3; i++)
        {
            int b = Bones + i * 216, name = 2448 + i * 8;
            file.AsSpan(408, 216).CopyTo(file.AsSpan(b));
            Text(file, name, new[] { "hip", "knee", "foot" }[i]);
            Ints(file, b, name - b, i - 1);
            Float(file, b + 32, i switch { 0 => 1.5f, 1 => 3, _ => -3 }, 0, i == 0 ? 8 : -4);
        }
        Ints(file, 752 + 156, 2472 - 752);
        Float(file, 2472, 1, 1, 1);
        Ints(file, 1552 + 8, 2);
        Ints(file, 284, 1, Chain);
        Ints(file, Chain, 100, 0, 3, 16);
        Text(file, Chain + 100, "leg");
        for (int i = 0; i < 3; i++) Ints(file, Chain + 16 + 28 * i, i);
        return file;
    }

    [Fact]
    public void CoincidentTriggersKeepTheScaleOfTheMeanQuaternion()
    {
        var file = Leg(false);
        int foot = Bones + 2 * 216;
        Ints(file, foot + 160, 0x104, SourceMdlBone.STUDIO_PROC_QUATINTERP, Data - foot);
        Ints(file, Data, 1, 2, 12);
        // Both triggers match the knee's identity rotation. Targets have
        // equal weight, one neutral and one rotated 90 degrees about X.
        float s = MathF.Sqrt(.5f);
        Float(file, Data + 12, 1, 0, 0, 0, 1, 1, 2, 3, 0, 0, 0, 1);
        Float(file, Data + 60, 1, 0, 0, 0, 1, 3, 2, 1, s, 0, 0, s);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var pose = scene.Evaluate(scene.Initial with { Frame = .5 }, default).Pose;
        var matrix = pose.Bones[2].ToModel;
        Assert.Equal(new Vector3(7, 2, 6), matrix.Translation);
        Assert.Equal(.75f, matrix.M22, 5);
        Assert.Equal((s + .5f) / 2, matrix.M23, 5);
        Assert.Equal(matrix.M23, pose.Attachments[0].ToModel.M23);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IncludedBendIsUsedOnlyForAnUnspecifiedRootDirection(bool rootBend)
    {
        var file = Leg(true);
        if (rootBend) Float(file, Chain + 20, 1, 0, 0);
        Ints(file, 640 + 60, 1, Data - 640);
        Ints(file, 752 + 144, 1);
        Ints(file, Data, 0, SourceMdlIkRule.IK_GROUND, 0, -1, 0);
        Ints(file, Data + 72, 152);
        Float(file, Data + 76, 0, .25f, .75f, 1);
        Float(file, Data + 176, 1);
        Float(file, Data + 204, 1);

        using var files = ModelSet.Source(file);
        var include = Leg(false);
        Ints(include, 232, 0, 0);
        Float(include, Chain + 20, 0, 1, 0);
        files.Add("models/demo/actions.mdl", include);
        var sampler = Sampler.Create(files).WithInputs(new Dictionary<string, float>(), 4);
        var pose = sampler.Sample(Sampler.State, default);
        var hip = pose.Bones[0].ToModel.Translation;
        var knee = pose.Bones[1].ToModel.Translation;
        var foot = pose.Bones[2].ToModel.Translation;
        Assert.Equal(4, foot.Z, 4);
        Assert.Equal(6, knee.Z, 4);
        Assert.Equal(5, Vector3.Distance(hip, knee), 4);
        Assert.Equal(5, Vector3.Distance(foot, knee), 4);
        if (rootBend) Assert.True(knee.X > hip.X + 4.5f && Math.Abs(knee.Y) < .001f);
        else Assert.True(knee.Y > 4.5f && Math.Abs(knee.X - hip.X) < .02f);
    }
}

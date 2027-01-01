using System.Numerics;
using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;

namespace Pipewrench.Tests.Pwmv.G;

public sealed class ConstraintTests
{
    private const int Bones = 1800, Hip = Bones + 216, Knee = Hip + 216;
    private const int Chain = 2720, Rule = 2840, Procedure = 3072;

    // Root moves 1..3 on X, hip is 8 units above foot, knee bends toward
    // +X. The two 3-4-5 segments permit a closed-form independent IK oracle.
    private static byte[] Leg()
    {
        var file = Source();
        Array.Resize(ref file, 3200);
        Ints(file, 76, file.Length);
        Ints(file, 156, 4, Bones);
        string[] names = ["base", "hip", "knee", "foot"];
        for (int i = 0; i < 4; i++)
        {
            int b = Bones + 216 * i, name = 2664 + i * 8;
            file.AsSpan(408, 216).CopyTo(file.AsSpan(b));
            Text(file, name, names[i]);
            Ints(file, b, name - b, i - 1);
            Float(file, b + 32, i switch { 0 => 1.5f, 1 => 0, 2 => 3, _ => -3 },
                0, i == 0 ? 0 : i == 1 ? 8 : -4);
            Float(file, b + 108, i == 2 ? -4.5f : -1.5f);
            Float(file, b + 140, i == 1 ? -8 : i == 2 ? -4 : 0);
        }
        Ints(file, 752 + 156, 2696 - 752);
        Float(file, 2696, 1, 1, 1, 1);
        Ints(file, 1552 + 8, 3); // attachment and hitbox on foot
        Ints(file, 1472 + 12, 3);
        Ints(file, 284, 1, Chain);
        Ints(file, Chain, 100, 0, 3, 16);
        Text(file, Chain + 100, "leg");
        for (int i = 0; i < 3; i++) Ints(file, Chain + 16 + 28 * i, i + 1);
        Float(file, Chain + 20, 1, 0, 0);
        return file;
    }

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < .0002f, $"Expected {expected}, got {actual}");

    [Theory]
    [InlineData(0, 3)]
    [InlineData(.5, 2.25)]
    [InlineData(1, 1.5)]
    public void SequenceLockHoldsThePreAnimationFootByWeight(float weight, float footX)
    {
        var file = Leg();
        Ints(file, 752 + 164, 1, Rule - 752);
        Float(file, Rule + 4, weight, 0);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var sample = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        Near(new(3, 0, 8), sample.Pose.Bones[1].ToModel.Translation);
        Near(new(footX, 0, 0), sample.Pose.Bones[3].ToModel.Translation);
        Near(new(footX + 6.5f, 0, 0), Assert.Single(sample.Pose.Attachments).ToModel.Translation);
    }

    private static byte[] Ground()
    {
        var file = Leg();
        Ints(file, 640 + 60, 1, Rule - 640);
        Ints(file, 752 + 144, 1);
        Ints(file, Rule, 0, SourceMdlIkRule.IK_GROUND, 0, -1, 0);
        Float(file, Rule + 20, 8, 1, 0);
        Float(file, Rule + 56, 1); // unit offset quaternion
        Ints(file, Rule + 72, 152); // two uncompressed IK errors, no translation
        Float(file, Rule + 76, 0, .25f, .75f, 1);
        Float(file, Rule + 152 + 24, 1);
        Float(file, Rule + 152 + 28 + 24, 1);
        return file;
    }

    [Fact]
    public void GroundRuleAndErrorsSurviveTheModelReader()
    {
        using var files = ModelSet.Source(Ground());
        var document = Entry.Reader().Read(files.Root, files, default);
        var mdl = Assert.IsType<SourceMdlFileData49>(document.Mdl);
        Assert.Equal(new[] { 1, 2, 3 }, Assert.Single(mdl.theIkChains).theLinks.Select(link => link.boneIndex));
        var rule = Assert.Single(Assert.Single(mdl.theAnimationDescs).theIkRules);
        Assert.Equal(SourceMdlIkRule.IK_GROUND, rule.type);
        Assert.Equal(2, rule.theIkErrors.Count);
        Assert.All(rule.theIkErrors, error => Assert.Equal(1, error.q.w));
    }

    [Fact]
    public void GroundOffsetSolvesBothSegmentsAndLeavesOtherSamplesAlone()
    {
        using var files = ModelSet.Source(Ground());
        var original = Sampler.Create(files);
        var pose = original.Sample(Sampler.State, default);
        Near(new(2, 0, 0), pose.Bones[3].ToModel.Translation);
        var lift = Sampler.WithInputs(original, new Dictionary<string, float>(), 4);
        var raised = lift.Sample(Sampler.State, default);
        Near(new(2, 0, 8), raised.Bones[1].ToModel.Translation);
        Near(new(2 + MathF.Sqrt(21), 0, 6), raised.Bones[2].ToModel.Translation);
        Near(new(2, 0, 4), raised.Bones[3].ToModel.Translation);
        Near(new(8.5f, 0, 4), Assert.Single(raised.Attachments).ToModel.Translation);
        Assert.True(lift.Features["ik"].Status.Available);
        Assert.DoesNotContain(raised.Warnings, w => w.Code == "pose_incomplete");
        Near(new(2, 0, 0), original.Sample(Sampler.State, default).Bones[3].ToModel.Translation);
    }

    [Fact]
    public void QuaternionTriggerRebuildsChildAndItsAttachment()
    {
        var file = Leg();
        Ints(file, Knee + 160, 0x104, 2, Procedure - Knee);
        Ints(file, Procedure, 1, 2, 12); // hip drives the knee
        // First trigger is a half-turn, second is identity. The hip has no
        // local rotation, so only the second target contributes.
        Float(file, Procedure + 12, 1, 0, 0, 1, 0, 3, 0, -4, 0, 0, 0, 1);
        Float(file, Procedure + 60, 1, 0, 0, 0, 1, 2, 1, -3, 0, 0, 0, 1);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var pose = scene.Evaluate(scene.Initial with { Frame = .5 }, default).Pose;
        Near(new(4, 1, 5), pose.Bones[2].ToModel.Translation);
        Near(new(1, 1, 1), pose.Bones[3].ToModel.Translation);
        Near(new(7.5f, 1, 1), Assert.Single(pose.Attachments).ToModel.Translation);
        Assert.True(scene.Describe(scene.Initial).Features["proceduralBones"].Status.Available);
        Assert.DoesNotContain(pose.Warnings, w => w.Code == "pose_incomplete");
    }

    [Fact]
    public void AimAtAttachmentRotatesDescendantAboutTheHip()
    {
        var file = Leg();
        Ints(file, 1552 + 8, 0);
        Float(file, 1552 + 24, 0);
        Float(file, 1552 + 40, 6);
        Float(file, 1552 + 56, 8);
        Ints(file, Hip + 160, 0x104, 4, Procedure - Hip);
        Ints(file, Procedure, 0, 0);
        Float(file, Procedure + 8, 1, 0, 0, 0, 0, 1, 0, 0, 8); // aim +X, up +Z
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var pose = scene.Evaluate(scene.Initial with { Frame = 1 }, default).Pose;
        Near(new(3, 6, 8), pose.Attachments[0].ToModel.Translation);
        Near(Vector3.UnitY, Vector3.TransformNormal(Vector3.UnitX, pose.Bones[1].ToModel));
        Near(new(3, 3, 4), pose.Bones[2].ToModel.Translation);
    }
}

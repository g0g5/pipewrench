using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class AnimationTableTests
{
    private const int Animation = 640, Sequence = 752;

    private static void Reject(ModelSet set)
    {
        var failure = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default)).Error;
        Assert.Equal("invalid_model", failure.Code);
        Assert.Equal(set.Root.VirtualPath, failure.Path);
        set.AssertClosed();
    }

    private static byte[] WithSections(int offset, int frameCount)
    {
        var mdl = ModelFixtures.Source();
        ModelFixtures.Ints(mdl, Animation + 80, offset, frameCount);
        return mdl;
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1100, 0)]
    [InlineData(100 - Animation, 1)]
    [InlineData(1752 - Animation, 1)] // Four entries required, only three fit.
    public void RleSectionTableAndFrameCountMustAgree(int offset, int frameCount)
    {
        using var set = ModelSet.Source(WithSections(offset, frameCount));
        Reject(set);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DecompileRejectsMissingSectionTableBeforePlanningOrWritingSmd(bool dryRun)
    {
        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), WithSections(0, 1));
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), ModelFixtures.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx90.vtx"), ModelFixtures.Vtx());
        string[] args = ["decompile", "-i", "mug.mdl", "-o", "out", "--json"];
        var run = cli.Run(dryRun ? [.. args, "--dry-run"] : args);
        var item = Assert.Single(run.Json.GetProperty("items").EnumerateArray());
        Assert.True(item.GetProperty("status").GetString() == "failed", run.Stdout);
        Assert.Equal(1, run.ExitCode);
        Assert.Equal(0, item.GetProperty("filesWritten").GetInt32());
        var diagnostics = item.GetProperty("diagnostics").EnumerateArray().ToArray();
        Assert.Contains(diagnostics, d => d.GetProperty("path").GetString() == "mug.mdl");
        Assert.DoesNotContain(diagnostics, d => d.GetProperty("code").GetString() == "output_error");
        if (dryRun) Assert.Empty(item.GetProperty("plannedOutputs").EnumerateArray());
    }

    [Theory]
    [InlineData("weight-before-sequence")]
    [InlineData("nan-weight")]
    [InlineData("movement-in-header")]
    [InlineData("negative-movement-count")]
    [InlineData("missing-ik-lock-table")]
    [InlineData("nan-bind-position")]
    public void SourceRejectsDamagedPoseData(string fault)
    {
        var mdl = ModelFixtures.Source();
        switch (fault)
        {
            case "weight-before-sequence": ModelFixtures.Ints(mdl, Sequence + 156, -8); break;
            case "nan-weight": ModelFixtures.Ints(mdl, Sequence + 216, 0x7fc00000); break;
            case "movement-in-header": ModelFixtures.Ints(mdl, Animation + 20, 1, 100 - Animation); break;
            case "negative-movement-count": ModelFixtures.Ints(mdl, Animation + 20, -1, 0); break;
            case "missing-ik-lock-table": ModelFixtures.Ints(mdl, Sequence + 164, 1, 0); break;
            case "nan-bind-position": ModelFixtures.Ints(mdl, 408 + 32, 0x7fc00000); break;
            default: throw new ArgumentOutOfRangeException(nameof(fault));
        }
        using var set = ModelSet.Source(mdl);
        Reject(set);
    }

    [Theory]
    [InlineData(77, 88)]
    [InlineData(77, -1)]
    [InlineData(0, 88)]
    public void LocalHierarchyValidatesBothBoneReferences(int bone, int parent)
    {
        var mdl = ModelFixtures.Source();
        ModelFixtures.Ints(mdl, Animation + 72, 1, 1720 - Animation);
        ModelFixtures.Ints(mdl, 1720, bone, parent);
        using var set = ModelSet.Source(mdl);
        Reject(set);
    }

    [Fact]
    public void ValidMovementAndZeroSequenceWeightSurviveReading()
    {
        var mdl = ModelFixtures.Source();
        ModelFixtures.Ints(mdl, Sequence + 216, 0);
        ModelFixtures.Ints(mdl, Animation + 20, 1, 1720 - Animation);
        ModelFixtures.Ints(mdl, 1720, 1); // final frame
        ModelFixtures.Ints(mdl, 1720 + 32, BitConverter.SingleToInt32Bits(3));
        using var set = ModelSet.Source(mdl);
        var doc = new ModelReader().Read(set.Root, set, default);
        var model = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        Assert.Equal(0, Assert.Single(Assert.Single(model.theSequenceDescs).theBoneWeights));
        var move = Assert.Single(Assert.Single(model.theAnimationDescs).theMovements);
        Assert.Equal(1, move.endframeIndex);
        Assert.Equal(3, move.position.x);
    }

    [Theory]
    [InlineData(40)] // Inside the IDSQ name, where zero bytes can masquerade as default axes.
    [InlineData(76)] // First valid byte after the external group header.
    public void GoldExternalAnimationUsesSequenceGroupHeaderSize(int offset)
    {
        var mdl = StudioFile.Gold("guard", "coat.bmp", separateSequence: true);
        ModelFixtures.Ints(mdl, 356 + 124, offset);
        using var set = new ModelSet(Guard, mdl, GoldContext);
        set.Add(Group, StudioFile.SequenceGroup("guard"));
        var doc = new ModelReader().Read(set.Root, set, default);
        if (offset == 76)
        {
            var group = Assert.IsType<SourceMdlFileData10>(doc.SequenceGroups![1]);
            var axis = Assert.Single(group.theSequences[0].theAnimations).theAnimationValues[0];
            Assert.Equal(4, axis[2].value);
        }
        else
        {
            Assert.Empty(doc.SequenceGroups!);
            Assert.Contains(doc.Info.Dependencies, d => d.Path == Group && d.Problem != null);
            Assert.NotEmpty(Assert.IsType<SourceMdlFileData10>(doc.Mdl).theBodyParts);
        }
        set.AssertClosed();
    }

    [Theory]
    [InlineData(356 + 124, 100)] // group zero animation table inside the MDL header
    [InlineData(244 + 64, 0x7fc00000)] // NaN bone bind position
    public void GoldRejectsDamagedPoseData(int offset, int value)
    {
        var mdl = StudioFile.Gold("guard", "coat.bmp");
        ModelFixtures.Ints(mdl, offset, value);
        using var set = new ModelSet(Guard, mdl, GoldContext);
        Reject(set);
    }
}

using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class ModelBoundaryTests
{
    [Theory]
    [InlineData("cycle-pose")]
    [InlineData("layer-pose")]
    [InlineData("negative-controller")]
    [InlineData("rle-inside-pointer")]
    [InlineData("rotation-rle")]
    public void RejectsInvalidSourcePoseReferences(string fault)
    {
        var mdl = ModelFixtures.Source();
        const int sequence = 752, samples = 1696;
        switch (fault)
        {
            case "cycle-pose":
                ModelFixtures.Ints(mdl, sequence + 12, 0x80);
                ModelFixtures.Ints(mdl, sequence + 180, 1);
                break;
            case "layer-pose":
                ModelFixtures.Ints(mdl, sequence + 148, 1, 1720 - sequence);
                ModelFixtures.Ints(mdl, 1720, 1 << 16, SourceMdlAutoLayer.STUDIO_AL_POSE);
                break;
            case "negative-controller": ModelFixtures.Ints(mdl, 408 + 8, -2); break;
            case "rle-inside-pointer": ModelFixtures.Ints(mdl, samples + 4, 2); break;
            case "rotation-rle":
                mdl[samples + 1] = SourceMdlAnimation.STUDIO_ANIM_ANIMROT;
                ModelFixtures.Ints(mdl, samples + 4, -1);
                break;
        }
        using var set = ModelSet.Source(mdl);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default));
        Assert.Equal("invalid_model", error.Error.Code);
        set.AssertClosed();
    }

    [Fact]
    public void InactiveLayerPoseAndDefaultAxesDoNotRequirePoseParametersOrSamples()
    {
        var mdl = ModelFixtures.Source();
        ModelFixtures.Ints(mdl, 300, 0, 0);
        ModelFixtures.Ints(mdl, 752 + 148, 1, 1720 - 752);
        ModelFixtures.Ints(mdl, 1720, 0, 0);
        ModelFixtures.Ints(mdl, 1696 + 4, 0);
        using var set = ModelSet.Source(mdl);
        var doc = new ModelReader().Read(set.Root, set, default);
        var source = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        var sequence = Assert.Single(source.theSequenceDescs);
        Assert.Equal(new[] { -1, -1 }, sequence.paramIndex);
        Assert.Equal(0, Assert.Single(sequence.theAutoLayers).poseIndex);
        var animation = Assert.Single(source.theAnimationDescs);
        var channel = Assert.Single(Assert.Single(animation.theSectionsOfAnimations));
        Assert.Empty(channel.thePosV.theAnimXValues);
        set.AssertClosed();
    }

    [Theory]
    [InlineData(60)] // compressed IK error
    [InlineData(72)] // uncompressed IK error
    [InlineData(120)] // attachment name
    public void NegativeIkOffsetsCannotReadEarlierFileData(int field)
    {
        var mdl = ModelFixtures.Source(external: true);
        ModelFixtures.Ints(mdl, 640 + 60, 1, 0, 20);
        ModelFixtures.Ints(mdl, 1448, 408, 580);
        var ani = ModelFixtures.Ani();
        Array.Resize(ref ani, 580);
        ModelFixtures.Ints(ani, 76, ani.Length);
        ModelFixtures.Ints(ani, 428 + field, -100);
        using var set = ModelSet.Source(mdl);
        var entry = set.Add(Ani, ani);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Null(doc.Ani);
        Assert.NotNull(doc.Vvd);
        Assert.Contains(doc.Info.Dependencies, d => d.Origin == entry.Origin && d.Problem != null);
        var anim = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        Assert.Empty(Assert.Single(anim.theSectionsOfAnimations));
        set.AssertClosed();
    }

    [Fact]
    public void GoldNormalMustBeFinite()
    {
        var mdl = StudioFile.Gold("guard", "coat.bmp");
        ModelFixtures.Ints(mdl, 1004 + 8, BitConverter.SingleToInt32Bits(float.PositiveInfinity));
        using var set = new ModelSet(Guard, mdl, GoldContext);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default));
        Assert.Equal("invalid_model", error.Error.Code);
        set.AssertClosed();
    }
}

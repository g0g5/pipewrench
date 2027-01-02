using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class CompanionTests
{
    [Theory]
    [InlineData(44, ".dx11.vtx")]
    [InlineData(45, ".vtx")]
    [InlineData(46, ".sw.vtx")]
    [InlineData(47, ".dx80.vtx")]
    [InlineData(48, ".dx11.vtx")]
    [InlineData(48, ".dx80.vtx")]
    [InlineData(48, ".sw.vtx")]
    [InlineData(48, ".vtx")]
    public void SdkViewerRequiresDx90WhileDecompileAcceptsOtherVariants(int version, string extension)
    {
        var mdl = StudioFile.Source("mug", version: version);
        foreach (var template in new[] { "sdk2013sp", "sdk2013mp" })
        {
            using var set = ModelSet.Source(mdl);
            set.Context = SourceContext with { Template = template };
            set.Files.Remove(Vtx);
            set.Add(Path.ChangeExtension(Mug, extension), StudioFile.Vtx());
            var failure = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default)).Error;
            Assert.Equal("missing_dependency", failure.Code);
            Assert.Equal(Vtx, failure.Path);
            set.AssertClosed();
        }

        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), mdl);
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), StudioFile.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug" + extension), StudioFile.Vtx());
        var result = cli.Run("decompile", "-i", "mug.mdl", "-o", "out", "--json");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("triangles", File.ReadAllText(Path.Combine(cli.Root, "out", "cup.smd")));
    }

    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData("sdk2013mp")]
    public void BothVariantsPreserveDifferentViewerAndDecompilePriorities(string template)
    {
        using var set = ModelSet.Source();
        set.Context = SourceContext with { Template = template };
        set.Add(Path.ChangeExtension(Mug, ".dx11.vtx"), StudioFile.Vtx(lods: 1));
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Equal(2, Assert.IsType<SourceVtxFileData07>(doc.Vtx).lodCount);
        Assert.Contains(doc.Info.Dependencies, d => d.Path == Vtx);
        Assert.DoesNotContain(doc.Info.Dependencies, d => d.Path.EndsWith(".dx11.vtx"));

        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), StudioFile.Source("mug", version: 48));
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), StudioFile.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx11.vtx"), StudioFile.Vtx(lods: 1));
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx90.vtx"), StudioFile.Vtx());
        var result = cli.Run("decompile", "-i", "mug.mdl", "-o", "out", "--json");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("mug.dx11.vtx", result.Stdout);
        Assert.DoesNotContain("cup_lod1.smd", result.Stdout);
    }

    private static (byte[] Mdl, byte[] Ani) SectionedAni(int blockEnd, int length)
    {
        // Channel data is in block 1. The IK rule starts at byte 0 of block 2.
        var mdl = ModelFixtures.SectionedSource();
        ModelFixtures.Ints(mdl, 348, 1400, 3, 1440);
        "models/demo/mug.ani\0"u8.CopyTo(mdl.AsSpan(1400));
        ModelFixtures.Ints(mdl, 1448, 408, 428, 428, blockEnd);
        ModelFixtures.Ints(mdl, 640 + 52, 2, -20, 1, 0, 0);
        ModelFixtures.Ints(mdl, 1776, 1, 0, 1, 0, 1, 0);
        var ani = ModelFixtures.Ani();
        Array.Resize(ref ani, length);
        "IDAG"u8.CopyTo(ani);
        ModelFixtures.Ints(ani, 8, 0);
        ModelFixtures.Ints(ani, 76, ani.Length);
        ModelFixtures.Ints(ani, 428, 0, 3, 0, 0, 17);
        return (mdl, ani);
    }

    [Fact]
    public void SectionedAniUsesDescriptorBlockForIkEvenAtOffsetZero()
    {
        var (mdl, ani) = SectionedAni(580, 580);
        using var set = ModelSet.Source(mdl);
        set.Add(Ani, ani);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.NotNull(doc.Ani);
        var anim = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        Assert.Equal(17, Assert.Single(anim.theIkRules).slot);
        Assert.All(anim.theSectionsOfAnimations, section => Assert.Equal(0, Assert.Single(section).boneIndex));
    }

    [Theory]
    [InlineData(620)] // Correction exactly fits.
    [InlineData(580)] // Rule fits, but its correction starts outside the block.
    [InlineData(618)] // Correction header fits, but the X sample is outside the block.
    public void AniIkCorrectionCannotReadBeyondDescriptorBlock(int blockEnd)
    {
        var (mdl, ani) = SectionedAni(blockEnd, 620);
        ModelFixtures.Ints(ani, 428 + 60, 152); // rule-relative correction at 580
        ModelFixtures.Ints(ani, 580 + 24, 36);  // correction-relative X run at 616
        ModelFixtures.Ints(ani, 616, 0x00070101);
        var anim = ReadSectionedAni(mdl, ani, blockEnd == ani.Length);
        if (blockEnd == ani.Length)
            Assert.Equal(7, Assert.Single(anim.theIkRules).theCompressedIkError.theAnimValues[0][1].value);
    }

    [Theory]
    [InlineData(608)] // One uncompressed 28-byte error at 580.
    [InlineData(580)]
    public void AniUncompressedIkErrorMustFitDescriptorBlock(int blockEnd)
    {
        var (mdl, ani) = SectionedAni(blockEnd, 608);
        ModelFixtures.Ints(ani, 428 + 72, 152);
        ModelFixtures.Ints(ani, 580, BitConverter.SingleToInt32Bits(7));
        ModelFixtures.Ints(ani, 604, BitConverter.SingleToInt32Bits(1));
        var anim = ReadSectionedAni(mdl, ani, blockEnd == ani.Length);
        if (blockEnd == ani.Length)
            Assert.Equal(7, Assert.Single(Assert.Single(anim.theIkRules).theIkErrors).pos.x);
    }

    [Theory]
    [InlineData(668)]
    [InlineData(580)] // Local hierarchy record outside the block.
    [InlineData(628)] // Record inside, nested correction outside.
    public void AniHierarchyAndItsCorrectionMustFitWhileLocalChannelsSurvive(int blockEnd)
    {
        var (mdl, ani) = SectionedAni(blockEnd, 668);
        // Keep section zero in the MDL. Only sections 1 and 2 depend on the ANI.
        ModelFixtures.Ints(mdl, 640 + 56, 1696 - 640);
        ModelFixtures.Ints(mdl, 1776, 0, 1696 - 640);
        ModelFixtures.Ints(mdl, 640 + 72, 1, 580 - 428);
        ModelFixtures.Ints(ani, 580, 0, -1);
        ModelFixtures.Ints(ani, 580 + 28, 48);
        ModelFixtures.Ints(ani, 628 + 24, 36);
        ModelFixtures.Ints(ani, 664, 0x00070101);
        var anim = ReadSectionedAni(mdl, ani, blockEnd == ani.Length);
        Assert.Equal(6, Assert.Single(anim.theSectionsOfAnimations[0]).thePosV.theAnimXValues[2].value);
        if (blockEnd == ani.Length)
            Assert.Equal(7, Assert.Single(Assert.Single(anim.theLocalHierarchies).theLocalAnims).theAnimValues[0][1].value);
    }

    private static SourceMdlAnimationDesc49 ReadSectionedAni(byte[] mdl, byte[] ani, bool valid)
    {
        using var set = ModelSet.Source(mdl);
        var resource = set.Add(Ani, ani);
        var doc = new ModelReader().Read(set.Root, set, default);
        set.AssertClosed();
        var anim = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        var dep = Assert.Single(doc.Info.Dependencies, d => d.Path == Ani);
        Assert.Equal(resource.Origin, dep.Origin);
        if (valid)
        {
            Assert.Null(dep.Problem);
            Assert.NotNull(doc.Ani);
            return anim;
        }

        Assert.False(string.IsNullOrWhiteSpace(dep.Problem), "Out-of-block ANI data was accepted.");
        Assert.Contains(doc.Info.Warnings, w => w.Code == "invalid_dependency" && w.Path == Ani);
        Assert.Null(doc.Ani);
        Assert.Empty(anim.theIkRules ?? []);
        Assert.Empty(anim.theLocalHierarchies ?? []);
        for (int i = 0; i < anim.theSections.Count; i++)
            if (anim.theSections[i].animBlock > 0) Assert.Empty(anim.theSectionsOfAnimations[i]);
        Assert.NotNull(doc.Vtx);
        Assert.NotNull(doc.Vvd);
        return anim;
    }

    [Theory]
    [InlineData("signature")]
    [InlineData("version")]
    [InlineData("checksum")]
    [InlineData("block")]
    [InlineData("channel")]
    public void BrokenAniLeavesGeometryAndReportsItsOrigin(string fault)
    {
        var mdl = ModelFixtures.Source(external: true);
        var ani = ModelFixtures.Ani();
        switch (fault)
        {
            case "signature": ani[0] = 0; break;
            case "version": ani[4]++; break;
            case "checksum": ani[8]++; break;
            case "block": ModelFixtures.Ints(mdl, 1452, ani.Length + 1); break;
            case "channel": ModelFixtures.Ints(mdl, 640 + 56, 20); break;
        }
        using var set = ModelSet.Source(mdl);
        var resource = set.Add(Ani, ani);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Null(doc.Ani);
        Assert.NotNull(doc.Vtx);
        Assert.NotNull(doc.Vvd);
        var problem = Assert.Single(doc.Info.Dependencies, d => d.Problem != null);
        Assert.Equal(resource.Origin, problem.Origin);
        Assert.Equal(Ani, problem.Path);
        set.AssertClosed();
    }

    [Fact]
    public void UnreadableAnimationPackageEntryPreservesOtherData()
    {
        using var set = ModelSet.Source(ModelFixtures.Source(external: true));
        var resource = set.Add(Ani, ModelFixtures.Ani());
        set.Files[Ani] = resource with { Open = _ => throw new ViewerException(new("invalid_model", "Corrupt entry.")) };
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Null(doc.Ani);
        Assert.NotNull(doc.Vtx);
        Assert.Contains(doc.Info.Dependencies, d => d.Origin == resource.Origin && d.Problem == "Corrupt entry.");
        set.AssertClosed();
    }

    [Fact]
    public void TruncatedAnimationBlockDoesNotPublishPartialChannels()
    {
        var mdl = ModelFixtures.Source(external: true);
        ModelFixtures.Ints(mdl, 1452, 422); // X samples cross the block boundary but are present in the file
        using var set = ModelSet.Source(mdl);
        set.Add(Ani, ModelFixtures.Ani());
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Null(doc.Ani);
        var anim = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        Assert.Empty(Assert.Single(anim.theSectionsOfAnimations));
        Assert.Contains(doc.Info.Dependencies, d => d.Path == Ani && d.Problem != null);
    }

    [Fact]
    public void CompressedIkErrorsStopAtEndOfInfluence()
    {
        var mdl = ModelFixtures.Source();
        Array.Resize(ref mdl, 1968);
        ModelFixtures.Ints(mdl, 76, mdl.Length);
        ModelFixtures.Ints(mdl, 640 + 60, 1, 1776 - 640);
        ModelFixtures.Ints(mdl, 1776 + 60, 152); // compressed error follows the single IK rule
        // Zero start/end influence means only frame zero, even in a two-frame sequence.
        ModelFixtures.Ints(mdl, 1928 + 24, 36);
        ModelFixtures.Ints(mdl, 1964, 0x00070101);
        using var set = ModelSet.Source(mdl);
        var doc = new ModelReader().Read(set.Root, set, default);
        var anim = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        var rule = Assert.Single(anim.theIkRules);
        Assert.Equal(new short[] { 0x0101, 7 }, rule.theCompressedIkError.theAnimValues[0].Select(v => v.value));
    }

    [Fact]
    public void ProceduralAxisAndQuaternionKeepTheirOwnComponents()
    {
        var mdl = ModelFixtures.Source();
        Array.Resize(ref mdl, 1952);
        ModelFixtures.Ints(mdl, 76, mdl.Length);
        ModelFixtures.Ints(mdl, 408 + 164, 1, 1776 - 408);
        ModelFixtures.Ints(mdl, 1776, 0, 2, BitConverter.SingleToInt32Bits(3));
        ModelFixtures.Ints(mdl, 1776 + 80 + 8, BitConverter.SingleToInt32Bits(.6f), BitConverter.SingleToInt32Bits(.8f));
        using var set = ModelSet.Source(mdl);
        var doc = new ModelReader().Read(set.Root, set, default);
        var axis = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theBones).theAxisInterpBone;
        Assert.Equal(2, axis.axis);
        Assert.Equal(3, axis.pos[0].x);
        Assert.Equal(.6, axis.quat[0].z, 5);
        Assert.Equal(.8, axis.quat[0].w, 5);
    }

    [Theory]
    [InlineData("lod")]
    [InlineData("overlap")]
    [InlineData("tangents")]
    [InlineData("strip-vertices")]
    [InlineData("run")]
    [InlineData("auto-layer-sequence")]
    [InlineData("bone-controller")]
    [InlineData("pose-parameter")]
    [InlineData("negative-rle-offset")]
    [InlineData("channel-in-header")]
    [InlineData("blend-count")]
    [InlineData("zero-active-weight")]
    [InlineData("nan-tangent")]
    public void InvalidLodOrChannelDataCannotReachAnAdapter(string fault)
    {
        var mdl = ModelFixtures.Source();
        var vvd = ModelFixtures.Vvd();
        var vtx = ModelFixtures.Vtx();
        switch (fault)
        {
            case "lod": ModelFixtures.Ints(mdl, 1140 + 56, 2); break;
            case "overlap": ModelFixtures.Ints(vvd, 68, 0); break;
            case "tangents": ModelFixtures.Ints(vvd, 60, 88); break;
            case "strip-vertices": ModelFixtures.Ints(vtx, 101 + 58 + 12, 1); break;
            case "run": mdl[1696 + 11] = 0; break;
            case "auto-layer-sequence":
                ModelFixtures.Ints(mdl, 752 + 148, 1, 1720 - 752);
                ModelFixtures.Ints(mdl, 1720, 77); // Only sequence 0 exists.
                break;
            case "bone-controller": ModelFixtures.Ints(mdl, 408 + 8, 99); break;
            case "pose-parameter": ModelFixtures.Ints(mdl, 752 + 76, 99); break;
            case "negative-rle-offset": ModelFixtures.Ints(mdl, 1696 + 4, 0xffff); break; // signed X = -1
            case "channel-in-header": ModelFixtures.Ints(mdl, 640 + 56, 100 - 640); break;
            case "blend-count": ModelFixtures.Ints(mdl, 752 + 56, 2); break; // 1 × 1 blend grid
            case "zero-active-weight": ModelFixtures.Ints(vvd, 88, 0); break;
            case "nan-tangent": ModelFixtures.Ints(vvd, 232, 0x7fc00000); break;
            default: throw new ArgumentOutOfRangeException(nameof(fault));
        }
        using var set = ModelSet.Source(mdl);
        set.Add(Vtx, vtx);
        set.Add(Vvd, vvd);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default));
        Assert.Equal("invalid_model", error.Error.Code);
        set.AssertClosed();
    }

    [Fact]
    public void CorruptExternalSequenceRunIsNotExposedThroughMainTable()
    {
        using var set = new ModelSet(Guard, ModelFixtures.Gold(), GoldContext);
        var group = StudioFile.SequenceGroup("guard");
        group[89] = 0;
        set.Add(Group, group);
        var doc = new ModelReader().Read(set.Root, set, default);
        var sequence = Assert.Single(Assert.IsType<SourceMdlFileData10>(doc.Mdl).theSequences);
        Assert.Equal(1, sequence.groupIndex);
        Assert.Null(sequence.theAnimations);
        Assert.Empty(doc.SequenceGroups!);
        Assert.Contains(doc.Info.Dependencies, d => d.Path == Group && d.Problem != null);
    }
}

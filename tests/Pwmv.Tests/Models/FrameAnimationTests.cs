using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class FrameAnimationTests
{
    private const byte FullPosition = 0x10, ConstantPosition = 0x20, RawRotation = 0x02, AnimatedRotation = 0x08;

    // ModelFixtures.Source has one bone, two frames and an 80-byte tail available at 1696.
    // Keep all physical bytes present even when the declared MDL/ANI block ends sooner.
    private static byte[] Section(byte flags, int constantsOffset, int frameOffset, int stride)
    {
        var bytes = new byte[80];
        ModelFixtures.Ints(bytes, 0, constantsOffset, frameOffset, stride);
        bytes[24] = flags;
        return bytes;
    }

    private static ModelSet Fixture(int version, byte[] section, bool external, int size)
    {
        var mdl = ModelFixtures.Source(version, external);
        ModelFixtures.Ints(mdl, 640 + 12, 0x40); // STUDIO_FRAMEANIM
        if (!external)
        {
            section.CopyTo(mdl, 1696);
            ModelFixtures.Ints(mdl, 76, 1696 + size);
            return ModelSet.Source(mdl);
        }

        var ani = ModelFixtures.Ani();
        Array.Resize(ref ani, 408 + section.Length);
        ModelFixtures.Ints(ani, 4, version);
        ModelFixtures.Ints(ani, 76, ani.Length);
        section.CopyTo(ani, 408);
        ModelFixtures.Ints(mdl, 1448, 408, 408 + size);
        var set = ModelSet.Source(mdl);
        set.Add(Ani, ani);
        return set;
    }

    private static SourceAniFrameAnim49 Frames(ModelDocument doc)
    {
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        var desc = Assert.Single(mdl.theAnimationDescs);
        Assert.Equal(2, desc.frameCount);
        return Assert.Single(desc.theSectionsOfFrameAnim);
    }

    [Theory]
    [InlineData(48, 12, 2, false)]
    [InlineData(49, 12, 2, false)]
    [InlineData(48, 16, 3, false)]
    [InlineData(49, 16, 3, false)]
    [InlineData(48, 12, 2, true)]
    [InlineData(49, 12, 2, true)]
    [InlineData(48, 16, 3, true)]
    [InlineData(49, 16, 3, true)]
    public void FullPositionUsesDeclaredFrameStride(int version, int stride, int secondX, bool external)
    {
        var bytes = Section(FullPosition, 0, 28, stride);
        // At stride 12, X1 is at 40. At stride 16, 40 is padding and X1 is at 44.
        ModelFixtures.Ints(bytes, 28, BitConverter.SingleToInt32Bits(1), 0, 0,
            BitConverter.SingleToInt32Bits(2), BitConverter.SingleToInt32Bits(3));
        using var set = Fixture(version, bytes, external, 28 + 2 * stride);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Equal(external, doc.Ani != null);
        var section = Frames(doc);
        Assert.Equal(FullPosition, Assert.Single(section.theBoneFlags));
        Assert.Collection(section.theBoneFrameDataInfos,
            first => Assert.Equal(1, Assert.Single(first).theFullAnimPosition.x),
            second => Assert.Equal(secondX, Assert.Single(second).theFullAnimPosition.x));
        set.AssertClosed();
    }

    [Theory]
    [InlineData(48, false)]
    [InlineData(49, false)]
    [InlineData(48, true)]
    [InlineData(49, true)]
    public void ConstantPositionAloneNeedsNoFrameOffsetOrStride(int version, bool external)
    {
        var bytes = Section(ConstantPosition, 28, 0, 0);
        ModelFixtures.Ints(bytes, 28, BitConverter.SingleToInt32Bits(5), 0, BitConverter.SingleToInt32Bits(-7));
        using var set = Fixture(version, bytes, external, 40);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Equal(external, doc.Ani != null);
        var section = Frames(doc);
        var position = Assert.Single(section.theBoneConstantInfos).theConstantPosition2;
        Assert.Equal((5d, 0d, -7d), (position.x, position.y, position.z));
        Assert.Empty(section.theBoneFrameDataInfos ?? []);
        set.AssertClosed();
    }

    [Theory]
    [InlineData(48)]
    [InlineData(49)]
    public void HalfPrecisionPositionFitsSixByteStride(int version)
    {
        var bytes = Section(0x04, 0, 28, 6);
        ModelFixtures.Ints(bytes, 28, 0x3c00); // X = 1
        ModelFixtures.Ints(bytes, 34, 0x4000); // X = 2
        using var set = Fixture(version, bytes, true, 40);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.NotNull(doc.Ani);
        Assert.Collection(Frames(doc).theBoneFrameDataInfos,
            first => Assert.Equal(1, Assert.Single(first).theAnimPosition.x),
            second => Assert.Equal(2, Assert.Single(second).theAnimPosition.x));
    }

    [Theory]
    [InlineData(48, false)]
    [InlineData(49, false)]
    [InlineData(48, true)]
    [InlineData(49, true)]
    public void ConstantRotationAndAnimatedPositionUseSeparatePayloads(int version, bool external)
    {
        var bytes = Section(RawRotation | FullPosition, 28, 36, 12);
        ModelFixtures.Ints(bytes, 28, 0x40004000, 0x2000);
        ModelFixtures.Ints(bytes, 36, BitConverter.SingleToInt32Bits(1));
        ModelFixtures.Ints(bytes, 48, BitConverter.SingleToInt32Bits(2));
        using var set = Fixture(version, bytes, external, 60);
        var section = Frames(new ModelReader().Read(set.Root, set, default));
        Assert.Equal(0x2000, Assert.Single(section.theBoneConstantInfos).theConstantRawRot.theZWInput);
        Assert.Equal(2, Assert.Single(section.theBoneFrameDataInfos[1]).theFullAnimPosition.x);
    }

    private static byte[] SectionedModel()
    {
        var mdl = ModelFixtures.SectionedSource();
        Array.Resize(ref mdl, 1940);
        ModelFixtures.Ints(mdl, 76, mdl.Length);
        ModelFixtures.Ints(mdl, 640 + 12, 0x40);
        ModelFixtures.Ints(mdl, 640 + 56, 1800 - 640);
        ModelFixtures.Ints(mdl, 1776, 0, 1800 - 640, 0, 1860 - 640, 0, 1900 - 640);
        foreach (var start in new[] { 1800, 1860, 1900 })
        {
            ModelFixtures.Ints(mdl, start, 0, 28, 12);
            mdl[start + 24] = FullPosition;
            ModelFixtures.Ints(mdl, start + 28, BitConverter.SingleToInt32Bits(start));
        }
        return mdl;
    }

    [Theory]
    [InlineData("local")]
    [InlineData("valid")]
    [InlineData("invalid")]
    [InlineData("missing")]
    public void ExternalMiddleSectionDoesNotDisplaceLocalFramesOrTerminalSample(string middle)
    {
        var mdl = SectionedModel();
        if (middle != "local")
        {
            ModelFixtures.Ints(mdl, 348, 1400, 2, 1440);
            "models/demo/mug.ani\0"u8.CopyTo(mdl.AsSpan(1400));
            ModelFixtures.Ints(mdl, 1448, 408, 448);
            ModelFixtures.Ints(mdl, 1776 + 8, 1, 0);
        }
        using var set = ModelSet.Source(mdl);
        if (middle is "valid" or "invalid")
        {
            var ani = ModelFixtures.Ani();
            Array.Resize(ref ani, 448);
            ModelFixtures.Ints(ani, 76, ani.Length);
            Section(FullPosition, 0, middle == "valid" ? 28 : 0, 12).AsSpan(0, 40).CopyTo(ani.AsSpan(408));
            ModelFixtures.Ints(ani, 436, BitConverter.SingleToInt32Bits(7));
            set.Add(Ani, ani);
        }

        var doc = new ModelReader().Read(set.Root, set, default);
        var desc = Assert.Single(Assert.IsType<SourceMdlFileData49>(doc.Mdl).theAnimationDescs);
        var sections = desc.theSectionsOfFrameAnim;
        Assert.Equal(3, sections.Count);
        Assert.Equal(2, sections[0].theBoneFrameDataInfos.Count);
        Assert.Equal(1800, Assert.Single(sections[0].theBoneFrameDataInfos[0]).theFullAnimPosition.x);
        Assert.Equal(1900, Assert.Single(Assert.Single(sections[2].theBoneFrameDataInfos)).theFullAnimPosition.x);
        Assert.Equal(middle == "valid", doc.Ani != null);
        if (middle is "local" or "valid")
        {
            Assert.Equal(middle == "local" ? 1860 : 7,
                Assert.Single(Assert.Single(sections[1].theBoneFrameDataInfos)).theFullAnimPosition.x);
            Assert.DoesNotContain(doc.Info.Dependencies, d => d.Problem != null);
        }
        else
        {
            Assert.Empty(sections[1].theBoneFrameDataInfos ?? []);
            var code = middle == "invalid" ? "invalid_dependency" : "missing_dependency";
            Assert.Contains(doc.Info.Warnings, w => w.Code == code && w.Path == Ani);
            Assert.Contains(doc.Info.Dependencies, d => d.Path == Ani && d.Problem != null);
        }
        set.AssertClosed();
    }

    [Fact]
    public void SectionedFrameAnimationRequiresSectionTable()
    {
        var mdl = SectionedModel();
        ModelFixtures.Ints(mdl, 640 + 80, 0, 2);
        using var set = ModelSet.Source(mdl);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default)).Error;
        Assert.Equal("invalid_model", error.Code);
    }

    public static IEnumerable<object[]> BadLayouts()
    {
        foreach (int version in new[] { 48, 49 })
        foreach (string fault in new[]
        {
            "short-header", "missing-flag", "frame-in-header", "frame-in-flags", "missing-frame-offset",
            "zero-stride", "one-byte-stride", "short-combined-stride", "short-last-frame",
            "missing-constant-offset", "constant-in-header", "constant-in-flags", "short-constant",
            "same-offset", "overlapping-payloads", "nan-position", "nan-constant"
        })
            yield return [version, fault];
    }

    private static (byte[] Bytes, int Size) InvalidSection(string fault) => fault switch
    {
        "short-header" => (Section(FullPosition, 0, 28, 12), 23),
        "missing-flag" => (Section(FullPosition, 0, 28, 12), 24),
        "frame-in-header" => (Section(FullPosition, 0, 4, 12), 80),
        "frame-in-flags" => (Section(FullPosition, 0, 24, 12), 80),
        "missing-frame-offset" => (Section(FullPosition, 0, 0, 12), 80),
        "zero-stride" => (Section(FullPosition, 0, 28, 0), 80),
        "one-byte-stride" => (Section(FullPosition, 0, 28, 1), 80),
        // A 6-byte rotation followed by a 12-byte position cannot fit in 16 bytes.
        "short-combined-stride" => (Section(AnimatedRotation | FullPosition, 0, 28, 16), 80),
        "short-last-frame" => (Section(FullPosition, 0, 28, 12), 51),
        "missing-constant-offset" => (Section(ConstantPosition, 0, 0, 0), 80),
        "constant-in-header" => (Section(ConstantPosition, 4, 0, 0), 80),
        "constant-in-flags" => (Section(ConstantPosition, 24, 0, 0), 80),
        "short-constant" => (Section(ConstantPosition, 28, 0, 0), 39),
        "same-offset" => (Section(RawRotation | FullPosition, 28, 28, 12), 52),
        "nan-position" => (NonFinitePosition(false), 52),
        "nan-constant" => (NonFinitePosition(true), 40),
        // The six-byte raw rotation occupies [28, 34), overlapping the first position.
        "overlapping-payloads" => (Section(RawRotation | FullPosition, 28, 32, 12), 80),
        _ => throw new ArgumentOutOfRangeException(nameof(fault))
    };

    private static byte[] NonFinitePosition(bool constant)
    {
        var bytes = constant ? Section(ConstantPosition, 28, 0, 0) : Section(FullPosition, 0, 28, 12);
        ModelFixtures.Ints(bytes, 28, 0x7fc00000);
        return bytes;
    }

    [Theory]
    [MemberData(nameof(BadLayouts))]
    public void InvalidLocalFrameLayoutRejectsRoot(int version, string fault)
    {
        var (bytes, size) = InvalidSection(fault);
        using var set = Fixture(version, bytes, false, size);
        var failure = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default)).Error;
        Assert.Equal("invalid_model", failure.Code);
        Assert.Equal(Mug, failure.Path);
        set.AssertClosed();
    }

    [Theory]
    [MemberData(nameof(BadLayouts))]
    public void InvalidExternalFrameLayoutDiscardsAniAndPreservesGeometry(int version, string fault)
    {
        var (bytes, size) = InvalidSection(fault);
        using var set = Fixture(version, bytes, true, size);
        var doc = new ModelReader().Read(set.Root, set, default);
        Assert.Null(doc.Ani);
        var dep = Assert.Single(doc.Info.Dependencies, d => d.Path == Ani);
        Assert.Equal(set.Files[Ani].Origin, dep.Origin);
        Assert.False(string.IsNullOrWhiteSpace(dep.Problem));
        Assert.Contains(doc.Info.Warnings, w => w.Code == "invalid_dependency" && w.Path == Ani);
        var section = Frames(doc);
        Assert.Empty(section.theBoneConstantInfos ?? []);
        Assert.Empty(section.theBoneFrameDataInfos ?? []);
        Assert.NotEmpty(Assert.IsType<SourceVvdFileData04>(doc.Vvd).theVertexes);
        Assert.NotEmpty(Assert.IsType<SourceVtxFileData07>(doc.Vtx).theVtxBodyParts);
        set.AssertClosed();
    }
}

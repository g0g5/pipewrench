using Pwmv.Core.Contracts;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class ModelValidationTests
{
    private static Failure Reject(ModelSet set, string code = "invalid_model")
    {
        var reader = Entry.Reader();
        var failure = Assert.Throws<ViewerException>(() => reader.Read(set.Root, set, default)).Error;
        Assert.Equal(code, failure.Code);
        Assert.Equal(1, failure.ExitCode);
        set.AssertClosed();
        Assert.Equal(0, set.Disposals);
        return failure;
    }

    public static IEnumerable<object[]> Versions()
    {
        // A complete IDST/version pair determines support before the body is parsed.
        foreach (var version in new[] { 10, 44, 45, 46, 47, 48, 49 }) yield return [version, "invalid_model"];
        foreach (var version in new[] { -1, 6, 7, 9, 11, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38,
                     43, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 2530, 2531, 2532 })
            yield return [version, "unsupported_mdl_version"];
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void DispatchDistinguishesTruncatedSupportedVersionsFromUnsupportedOnes(int version, string code)
    {
        using var set = new ModelSet(Mug, StudioFile.Header(version), version is 6 or 10 ? GoldContext : SourceContext);
        Reject(set, code);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(54)]
    [InlineData(55)]
    [InlineData(56)]
    [InlineData(58)]
    [InlineData(59)]
    public void CompleteDecompilableModelsAreStillUnsupportedInViewer(int version)
    {
        using var set = version == 6
            ? new ModelSet("models/early.mdl", ModelFixtures.Gold6(), GoldContext)
            : new ModelSet(Mug, ModelFixtures.Source(version), SourceContext);
        if (version != 6)
        {
            set.Add(Vtx, ModelFixtures.Vtx());
            set.Add(Vvd, ModelFixtures.Vvd(version));
        }
        Reject(set, "unsupported_mdl_version");
    }

    [Theory]
    [InlineData("NOPE", 54, 8)]
    [InlineData("IDSQ", 6, 8)]
    [InlineData("IDST", 54, 7)]
    public void InvalidSignatureOrIncompleteVersionPrecedesUnsupportedVersion(string signature, int version, int size)
    {
        using var set = new ModelSet(Mug, StudioFile.Header(version, signature)[..size], SourceContext);
        Reject(set);
    }

    [Theory]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(46)]
    [InlineData(47)]
    [InlineData(48)]
    [InlineData(49)]
    public void EverySupportedSourceVersionRequiresMatchingGeometry(int version)
    {
        using var set = ModelSet.Source(StudioFile.Source("mug", version: version));
        set.Add(Vvd, StudioFile.Vvd(matching: false));
        Reject(set);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("bad-magic")]
    [InlineData("sequence-only")]
    [InlineData("texture-only")]
    [InlineData("declared-size")]
    [InlineData("negative-count")]
    [InlineData("bone-parent")]
    [InlineData("vertex-bone")]
    [InlineData("face-vertex")]
    [InlineData("face-normal")]
    [InlineData("vertex-table")]
    [InlineData("texture-in-header")]
    [InlineData("nan-position")]
    [InlineData("missing-skin-family")]
    public void RejectsInvalidGoldMainFiles(string kind)
    {
        var mdl = StudioFile.Gold("guard", "coat.bmp");
        switch (kind)
        {
            case "short": mdl = "IDST"u8.ToArray(); break;
            case "bad-magic": mdl[0] = 0; break;
            case "sequence-only": mdl = StudioFile.SequenceGroup("guard"); break;
            case "texture-only": mdl = StudioFile.Gold("guardT", "coat.bmp", textureOnly: true); break;
            case "declared-size": ModelFixtures.Ints(mdl, 72, mdl.Length + 1); break;
            case "negative-count": ModelFixtures.Ints(mdl, 140, -1); break;
            case "bone-parent": ModelFixtures.Ints(mdl, 244 + 32, 0); break;
            case "vertex-bone": mdl[960] = 1; break;
            case "face-vertex": mdl[1018] = 3; break;
            case "face-normal": mdl[1020] = 1; break;
            case "vertex-table": ModelFixtures.Ints(mdl, 828 + 88, mdl.Length - 1); break;
            case "texture-in-header": ModelFixtures.Ints(mdl, 1044 + 76, 0); break;
            case "nan-position": ModelFixtures.Ints(mdl, 968, 0x7fc00000); break;
            case "missing-skin-family": ModelFixtures.Ints(mdl, 196, 0); break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
        using var set = new ModelSet(Guard, mdl, GoldContext);
        Reject(set);
    }

    [Theory]
    [InlineData(1128)] // Ends immediately before the pixels.
    [InlineData(1128 + 16 + 768 - 1)] // Only the last palette byte is outside.
    public void GoldEmbeddedPixelsAndPaletteMustFitDeclaredSize(int declaredSize)
    {
        var mdl = StudioFile.Gold("guard", "coat.bmp");
        ModelFixtures.Ints(mdl, 156, 0, 0); // Remove the trailing hitbox reference to isolate the texture.
        ModelFixtures.Ints(mdl, 72, declaredSize);
        using var set = new ModelSet(Guard, mdl, GoldContext);
        Reject(set);
    }

    [Theory]
    [InlineData("texture-in-header")]
    [InlineData("short-palette")]
    [InlineData("missing-skin-family")]
    public void BadGoldTextureCompanionLeavesGeometryAndReportsDependency(string fault)
    {
        var texture = StudioFile.Gold("guardT", "coat.bmp", textureOnly: true);
        switch (fault)
        {
            case "texture-in-header": ModelFixtures.Ints(texture, 1044 + 76, 0); break;
            case "short-palette": ModelFixtures.Ints(texture, 72, texture.Length - 1); break;
            case "missing-skin-family": ModelFixtures.Ints(texture, 196, 0); break;
            default: throw new ArgumentOutOfRangeException(nameof(fault));
        }
        using var set = new ModelSet(Guard, StudioFile.Gold("guard", null), GoldContext);
        var resource = set.Add(ModelSet.Texture, texture);
        var doc = Entry.Reader().Read(set.Root, set, default);
        Assert.Null(doc.TextureMdl);
        Assert.NotEmpty(Assert.IsType<Pipewrench.Assets.Studio.SourceMdlFileData10>(doc.Mdl)
            .theBodyParts[0].theModels[0].theMeshes);
        Assert.Contains(doc.Info.Dependencies, d => d.Path == ModelSet.Texture &&
            d.Origin == resource.Origin && !string.IsNullOrWhiteSpace(d.Problem));
        Assert.Contains(doc.Info.Warnings, w => w.Code == "invalid_dependency" && w.Path == ModelSet.Texture);
        set.AssertClosed();
    }

    [Theory]
    [InlineData("mdl-magic")]
    [InlineData("mdl-length")]
    [InlineData("mdl-body-offset")]
    [InlineData("mdl-mesh-range")]
    [InlineData("mdl-bone-parent")]
    [InlineData("vvd-magic")]
    [InlineData("vvd-version")]
    [InlineData("vvd-checksum")]
    [InlineData("vvd-lod-count")]
    [InlineData("vvd-bone")]
    [InlineData("vvd-fixup")]
    [InlineData("vtx-version")]
    [InlineData("vtx-checksum")]
    [InlineData("vtx-model-count")]
    [InlineData("vtx-vertex")]
    [InlineData("vtx-strip")]
    [InlineData("vtx-truncated")]
    public void RejectsDamagedOrIncompatibleGeometry(string kind)
    {
        var mdl = StudioFile.Source("mug", version: 48);
        var vtx = StudioFile.Vtx();
        var vvd = StudioFile.Vvd();
        switch (kind)
        {
            case "mdl-magic": mdl[3] = 0; break;
            case "mdl-length": ModelFixtures.Ints(mdl, 76, mdl.Length + 1); break;
            case "mdl-body-offset": ModelFixtures.Ints(mdl, 236, mdl.Length); break;
            case "mdl-mesh-range": ModelFixtures.Ints(mdl, 1140 + 12, 1); break;
            case "mdl-bone-parent": ModelFixtures.Ints(mdl, 408 + 4, 1); break;
            case "vvd-magic": vvd[0] = 0; break;
            case "vvd-version": vvd[4] = 5; break;
            case "vvd-checksum": vvd = StudioFile.Vvd(matching: false); break;
            case "vvd-lod-count": vvd[12] = 9; break;
            case "vvd-bone": vvd[64 + 12] = 1; break;
            case "vvd-fixup": vvd = ModelFixtures.Vvd(); vvd[68] = 3; break;
            case "vtx-version": vtx[0] = 8; break;
            case "vtx-checksum": vtx = StudioFile.Vtx(matching: false); break;
            case "vtx-model-count": vtx = StudioFile.BrokenVtx(false); break;
            case "vtx-vertex": vtx = StudioFile.BrokenVtx(true); break;
            case "vtx-strip": vtx = DecompileReaderTests.OverrunningStrip(); break;
            case "vtx-truncated": vtx = vtx[..^1]; break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
        using var set = new ModelSet(Mug, mdl, SourceContext);
        set.Add(Vtx, vtx);
        set.Add(Vvd, vvd);
        Reject(set);
    }

    [Theory]
    [InlineData(Vtx, ".vtx")]
    [InlineData(Vvd, ".vvd")]
    public void RequiredGeometryMissingNamesTheDependency(string path, string extension)
    {
        using var set = ModelSet.Source();
        set.Files.Remove(path);
        var error = Reject(set, "missing_dependency");
        Assert.EndsWith(extension, error.Path, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mug", error.Path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CancellationWhileOpeningCompanionIsNotWrappedAsMissingOrInvalid()
    {
        using var set = ModelSet.Source();
        using var source = new CancellationTokenSource();
        set.Files[Vvd] = set.Files[Vvd] with { Open = token =>
        {
            Assert.Equal(source.Token, token);
            source.Cancel();
            throw new OperationCanceledException(token);
        } };
        var reader = Entry.Reader();
        Assert.ThrowsAny<OperationCanceledException>(() => reader.Read(set.Root, set, source.Token));
        Assert.True(source.IsCancellationRequested);
        set.AssertClosed();
    }
}

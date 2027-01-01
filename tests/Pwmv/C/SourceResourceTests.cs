using Pipewrench.Tests.Models;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Upack.Packages;
using static Pipewrench.Tests.Pwmv.C.ResourceFixture;

namespace Pipewrench.Tests.Pwmv.C;

public sealed class SourceResourceTests : IDisposable
{
    private readonly ResourceFixture f = new();
    public void Dispose() => f.Dispose();
    private const string Input = "game:models/cup.mdl";

    [Fact]
    public void RepeatedKeysRetainOrderAndGameIdIsAMemberNotAPrefix()
    {
        f.GameInfo("""
            GameBin  hl2/bin
            GAME+MOD "|gameinfo_path|first pack"
            Game     middle // also contains the model
            Game     |all_source_engine_paths|last
            Game     |gameinfo_path|.
            """);
        f.Text("install/hl2/bin/models/cup.mdl", "not content");
        var first = f.Text("install/hl2/first pack/models/cup.mdl", "first");
        f.Text("install/middle/models/cup.mdl", "middle");
        f.Text("install/middle/models/cup.vvd", "middle");
        f.Text("install/last/models/cup.vvd", "last");
        f.Text("install/last/materials/glaze.vmt", "glaze");
        f.Text("install/hl2/models/cup.mdl", "implicit root would be wrong");
        f.Text("install/hl2/models/cup.ani", "animation");

        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Assert.Equal("models/cup.mdl", set.Root.VirtualPath.Replace('\\', '/'));
        Verify(set.Root, first, "first"u8.ToArray());
        f.Expect(set, @"MODELS\CUP.VVD", "install/middle/models/cup.vvd", "middle");
        f.Expect(set, "materials/glaze.vmt", "install/last/materials/glaze.vmt", "glaze");
        f.Expect(set, "models/cup.ani", "install/hl2/models/cup.ani", "animation");
    }

    [Fact]
    public void WildcardMountsSubfoldersAndVpkInAlphabeticalOrderAtItsDeclaredPosition()
    {
        f.GameInfo("""
            game+mod hl2/custom/*
            game     |gameinfo_path|.
            """);
        f.Text("install/hl2/custom/z/models/cup.mdl", "z");
        f.Text("install/hl2/custom/z/models/cup.vvd", "z");
        var first = f.Text("install/hl2/custom/a/models/cup.mdl", "a");
        Vpk(f.At("install/hl2/custom/m.vpk"), 1, "b",
            new Entry("models/cup.mdl", 1), new Entry("models/cup.vvd", 1));
        f.Text("install/hl2/models/cup.vvd", "base");

        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, first, "a"u8.ToArray());
        f.Expect(set, "models/cup.vvd", "install/hl2/custom/m.vpk", "b", "models/cup.vvd");
    }

    [Fact]
    public void AppIdOutsideTemplatesWorksAndUnresolvedMountsAreDiagnosedWithoutLosingLaterHits()
    {
        f.GameInfo("""
            Game "|appid_999001|missing"
            Game "|unknown_mount|other"
            Game hl2/absent.vpk
            Game "|appid_999002|content"
            Game |gameinfo_path|.
            """);
        f.Apps[999002] = f.At("other game");
        var other = f.Text("other game/content/models/cup.mdl", "other");
        f.Text("install/hl2/models/cup.vvd", "local");

        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, other, "other"u8.ToArray());
        f.Expect(set, "models/cup.vvd", "install/hl2/models/cup.vvd", "local");
        foreach (var fragment in new[] { "999001", "unknown_mount", "absent" })
            Assert.Contains(set.Warnings, w => w.Code == "missing_mount" &&
                (w.Path + " " + w.Message).Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SplitModelIsReadableThroughTheSameVirtualPathsUsedByTheViewer()
    {
        var mdl = StudioFile.Source("cup");
        var vvd = StudioFile.Vvd();
        var vtx = StudioFile.Vtx();
        var dir = f.MakeSplitModel(mdl, vvd, vtx);
        f.GameInfo("""
            game+mod |all_source_engine_paths|hl2/pak01.vpk
            game     |gameinfo_path|.
            """);
        f.Text("install/hl2/models/cup.mdl", "shadow");
        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, dir, mdl, "models/cup.mdl");
        Verify(set.Find("models/cup.vvd", default), dir, vvd, "models/cup.vvd");
        Verify(set.Find("models/CUP.dx90.vtx", default), dir, vtx, "models/cup.dx90.vtx");
        f.Expect(set, "materials/props/ceramic.vmt", dir, MaterialText, "materials/props/ceramic.vmt");
        Verify(set.Find("materials/props/glaze.vtf", default), dir, Glaze(), "materials/props/glaze.vtf");
        Assert.Null(set.Find("materials/props/absent.vtf", default));
        Assert.False(File.Exists(f.At("install/hl2/models/cup.vvd")));
        Assert.Equal("shadow", File.ReadAllText(f.At("install/hl2/models/cup.mdl")));
    }

    [Fact]
    public void ExistingUpackExtractsTheSameSplitFixtureByteForByte()
    {
        var mdl = StudioFile.Source("cup");
        var vvd = StudioFile.Vvd();
        var vtx = StudioFile.Vtx();
        var dir = f.MakeSplitModel(mdl, vvd, vtx);
        var result = f.Files.Run("upack", "-i", dir, "-o", "out", "--json");
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(5, result.Json.GetProperty("summary").GetProperty("filesWritten").GetInt32());
        Assert.Equal(mdl, File.ReadAllBytes(f.At("out/models/cup.mdl")));
        Assert.Equal(vvd, File.ReadAllBytes(f.At("out/models/cup.vvd")));
        Assert.Equal(vtx, File.ReadAllBytes(f.At("out/models/cup.dx90.vtx")));
        Assert.Equal(MaterialText, File.ReadAllText(f.At("out/materials/props/ceramic.vmt")));
        Assert.Equal(Glaze(), File.ReadAllBytes(f.At("out/materials/props/glaze.vtf")));
    }

    [Theory]
    [InlineData("patch.gma")]
    [InlineData("fairy.apk")]
    [InlineData("base_fdr.fpx")]
    public void ExplicitPackageMountsReportBothArchiveAndEntry(string package)
    {
        const string model = "models/cup.mdl";
        f.GameInfo("Game hl2/" + package);
        string file = f.At("install/hl2/" + package);
        switch (Path.GetExtension(package))
        {
            case ".gma": Gma(file, "stored", model); break;
            case ".apk": Apk(file, ("unused", "skip"), (model, "stored")); break;
            case ".fpx": Vpk(file, 1, "ored", new Entry(model, 4, Preload: "st")); break;
        }
        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, file, "stored"u8.ToArray(), model);
    }

    [Fact]
    public void MissingVolumeDoesNotHideEmbeddedDataOrTurnAReadFailureIntoAMiss()
    {
        f.GameInfo("Game hl2/split.vpk");
        Vpk(f.At("install/hl2/split_dir.vpk"), 2, "root",
            new Entry("models/cup.mdl", 4), new Entry("models/cup.vvd", 4, Volume: 7));
        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, f.At("install/hl2/split_dir.vpk"), "root"u8.ToArray(), "models/cup.mdl");
        Assert.Throws<ViewerException>(() =>
        {
            var hit = Assert.IsType<Resource>(set.Find("models/cup.vvd", default));
            using var stream = hit.Open(default);
            stream.CopyTo(Stream.Null);
        });
    }

    [Fact]
    public void MountedEntryCannotBypassTheReadLimitOrBecomeAMiss()
    {
        f.GameInfo("""
            Game hl2
            Game hl2/extra.vpk
            """);
        f.Text("install/hl2/models/cup.mdl", "root");
        Vpk(f.At("install/hl2/extra.vpk"), 1, "body", new Entry("models/cup.vvd", 4, Preload: "x"));
        using var set = f.Resolver(limit: 4).Open(new(Input, "demo"), default);
        Assert.Throws<ViewerException>(() =>
        {
            var hit = Assert.IsType<Resource>(set.Find("models/cup.vvd", default));
            using var stream = hit.Open(default);
            stream.CopyTo(Stream.Null);
        });
    }

    [Fact]
    public void CancellationIsCheckedAtOpenFindAndStreamCreation()
    {
        f.GameInfo("Game hl2/pack.vpk");
        Vpk(f.At("install/hl2/pack.vpk"), 1, "data", new Entry("models/cup.mdl", 4));
        var resolver = f.Resolver();
        var request = new OpenRequest(Input, "demo");
        var cancelled = new CancellationToken(true);
        Assert.ThrowsAny<OperationCanceledException>(() => resolver.Open(request, cancelled));
        using var set = resolver.Open(request, default);
        Assert.ThrowsAny<OperationCanceledException>(() => set.Find("models/cup.mdl", cancelled));
        Assert.ThrowsAny<OperationCanceledException>(() => set.Root.Open(cancelled));
        Verify(set.Root, f.At("install/hl2/pack.vpk"), "data"u8.ToArray(), "models/cup.mdl");
    }
}

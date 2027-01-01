using Pipewrench.Assets;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Upack.Packages;

namespace Pipewrench.Tests.Pwmv.C;

public sealed class MountEdgeTests : IDisposable
{
    private readonly ResourceFixture f = new();
    public void Dispose() => f.Dispose();
    private const string Name = "models/item.mdl";
    private static readonly OpenRequest Request = new("game:" + Name, "demo");

    [Fact]
    public void GamePathRequiresProfileAndSourceRequiresGameInfo()
    {
        var resolver = f.Resolver();
        var noProfile = Assert.Throws<ViewerException>(() => resolver.Open(new("game:" + Name), default));
        Assert.Equal("profile_required", noProfile.Error.Code);
        f.Text("install/hl2/" + Name, "loose");
        var noInfo = Assert.Throws<ViewerException>(() => resolver.Open(Request, default));
        Assert.Equal("game_dir_required", noInfo.Error.Code);
        Assert.Equal(2, noInfo.Error.ExitCode);
    }

    [Fact]
    public void SourceRespectsWindowsConditionsAndKeepsLaterMountsAfterACorruptIndex()
    {
        f.Text("install/hl2/gameinfo.txt", """
            "GameInfo" { filesystem { SEARCHPATHS {
                Game no [!$WIN32]
                Game hl2/broken.vpk
                "mod+GAME+addon" "|GAMEINFO_PATH|../good" [$WIN32]
                Game hl2
            } } }
            """);
        f.Text("install/no/" + Name, "other platform");
        f.Text("install/hl2/broken.vpk", "bad");
        f.Text("install/good/" + Name, "windows");
        f.Text("install/hl2/" + Name, "shadow");
        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/good/" + Name, "windows");
        var warning = Assert.Single(set.Warnings);
        Assert.Equal("missing_mount", warning.Code);
        Assert.Equal(f.At("install/hl2/broken.vpk"), warning.Path);
    }

    [Fact]
    public void WildcardWarnsOnlyForTheOrphanedVolumeAndKeepsLaterMounts()
    {
        f.GameInfo("Game hl2/custom/*\nGame hl2");
        f.Text("install/hl2/custom/broken_000.vpk", "orphan");
        f.Text("install/hl2/custom/valid_000.vpk", "vertices");
        const string archive = "install/hl2/custom/valid_dir.vpk";
        Vpk(f.At(archive), 2, "", new Entry("models/item.vvd", 8, Volume: 0));
        f.Text("install/hl2/" + Name, "loose");

        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/hl2/" + Name, "loose");
        f.Expect(set, "models/item.vvd", archive, "vertices", "models/item.vvd");
        var warning = Assert.Single(set.Warnings);
        Assert.Equal("missing_mount", warning.Code);
        Assert.Equal(f.At("install/hl2/custom/broken_dir.vpk"), warning.Path);
    }

    [Theory]
    [InlineData("vpk", "broken_dir.vpk")]
    [InlineData("fpx", "broken_fdr.fpx")]
    public void WildcardReportsOneMissingIndexAcrossVolumesAndRepeatedSearchPaths(string extension, string index)
    {
        f.GameInfo($"Game hl2/custom/*.{extension}\nGame hl2/custom/*\nGame hl2");
        f.Text($"install/hl2/custom/broken_000.{extension}", "first");
        f.Text($"install/hl2/custom/broken_001.{extension}", "second");
        f.Text("install/hl2/" + Name, "loose");

        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/hl2/" + Name, "loose");
        var warning = Assert.Single(set.Warnings);
        Assert.Equal("missing_mount", warning.Code);
        Assert.Equal(f.At("install/hl2/custom/" + index), warning.Path);
    }

    [Fact]
    public void WildcardOrdersTheIndexWithFoldersAndIgnoresVolumeSortPosition()
    {
        f.GameInfo("Game hl2/custom/*");
        f.Text("install/hl2/custom/pak_000.vpk", "package");
        f.Text("install/hl2/custom/pak_abc/" + Name, "folder");
        const string archive = "install/hl2/custom/pak_dir.vpk";
        Vpk(f.At(archive), 2, "", new Entry(Name, 7, Volume: 0), new Entry("models/item.vvd", 7, Volume: 0));
        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/hl2/custom/pak_abc/" + Name, "folder");
        f.Expect(set, "models/item.vvd", archive, "package", "models/item.vvd");
        Assert.Empty(set.Warnings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GoldSrcChineseWithoutHdUsesDownloadsOnlyForTheActiveMod(bool addons)
    {
        f.Demo.Snapshot.Engine = "goldsrc";
        f.Demo.Template = "cs";
        f.Text("install/cstrike/liblist.gam", "fallback_dir base");
        string[] order = addons
            ? ["cstrike_addon", "cstrike_schinese", "cstrike", "cstrike_downloads", "base_addon", "base_schinese", "base"]
            : ["cstrike_schinese", "cstrike", "cstrike_downloads", "base_schinese", "base"];
        for (int i = 0; i < order.Length; i++)
        {
            foreach (var folder in order.Skip(i))
                f.Text($"install/{folder}/models/{i}.mdl", folder);
        }
        f.Text("install/base_downloads/models/extra.mdl", "unused");
        using var set = f.Resolver(addons: addons, downloads: true, language: "schinese")
            .Open(new("game:models/0.mdl", "demo"), default);
        for (int i = 0; i < order.Length; i++)
            f.Expect(set, $"models/{i}.mdl", $"install/{order[i]}/models/{i}.mdl", order[i]);
        Assert.Null(set.Find("models/extra.mdl", default));
    }

    [Fact]
    public void GoldSrcFollowsMultipleFallbacksStopsAtCyclesAndRetainsValve()
    {
        f.Demo.Snapshot.Engine = "goldsrc";
        f.Demo.Template = "cs";
        f.Text("install/cstrike/liblist.gam", "fallback_dir base // inherited");
        f.Text("install/base/liblist.gam", "\"FALLBACK_DIR\" \"next\"");
        f.Text("install/next/liblist.gam", "fallback_dir base");
        f.Text("install/next/" + Name, "inherited");
        f.Text("install/valve/" + Name, "shadow");
        f.Text("install/valve/models/itemT.mdl", "texture");
        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/next/" + Name, "inherited");
        f.Expect(set, "models/itemT.mdl", "install/valve/models/itemT.mdl", "texture");
        Assert.Contains(set.Warnings, warning => warning.Code == "missing_mount" && warning.Path == f.At("install/base"));
    }

    [Fact]
    public void FailedLooseReadDoesNotFallThroughToALowerPriorityPackage()
    {
        f.GameInfo("Game hl2/base.fpx");
        Vpk(f.At("install/hl2/base_fdr.fpx"), 1, "ok", new Entry(Name, 2));
        var path = f.Text("local/" + Name, "oversize");
        using var set = f.Resolver(limit: 2).Open(new(path, "demo"), default);
        Assert.Equal(path, set.Root.Origin.Path);
        Assert.Throws<ViewerException>(() => set.Root.Open(default));
        File.Delete(path); // The rejected stream must have been closed.
        using var game = f.Resolver(limit: 2).Open(Request, default);
        f.Expect(game, Name, "install/hl2/base_fdr.fpx", "ok", Name);
    }

    [Fact]
    public void WildcardFindsGmaWithRequiredContentAndCannotEscapeViaVirtualName()
    {
        f.GameInfo("Game hl2/addons/*");
        string path = f.Text("install/hl2/addons/user.gma", "");
        Gma(path, "body", Name);
        var bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, [.. bytes[..21], .. "one\0two\0"u8, .. bytes[21..]]);
        using var set = f.Resolver().Open(Request, default);
        f.Expect(set, Name, "install/hl2/addons/user.gma", "body", Name);
        Assert.Null(set.Find(@"..\models\item.mdl", default));
        Assert.Null(set.Find("models/item.mdl:stream", default));
    }

    [Fact]
    public void InvalidLaterBlockIsRejectedBeforePreloadOrEarlierDataIsWritten()
    {
        using var data = new MemoryStream("12345"u8.ToArray());
        var archive = new PackageArchive(5, 1);
        var entry = new PackageEntry(Name, [new(1, 2), new(4, 2)], PreloadSize: 1);
        using var output = new MemoryStream();
        Assert.Throws<InvalidDataException>(() => archive.CopyEntry(entry, data, data, output, 99, default));
        Assert.Equal(0, output.Length);
    }
}

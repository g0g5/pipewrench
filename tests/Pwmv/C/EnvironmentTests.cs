using Pipewrench.Tests.Models;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.C.ResourceFixture;

namespace Pipewrench.Tests.Pwmv.C;

public sealed class EnvironmentTests : IDisposable
{
    private readonly ResourceFixture f = new();
    public void Dispose() => f.Dispose();
    private const string Input = "game:models/guard.mdl";

    [Fact]
    public void EffectiveSettingsSupplyTemplateModAndOpenSetKeepsItsEnvironment()
    {
        f.Demo.Snapshot.Engine = "goldsrc";
        f.Demo.Snapshot.InstallDir = f.At("old");
        f.Demo.Overrides.Engine = "source";
        f.Demo.Overrides.InstallDir = f.At("install");
        f.GameInfo("Game hl2");
        var path = f.Text("install/hl2/models/guard.mdl", "first");
        f.Text("install/hl2/models/guard.vvd", "vertices");
        f.Text("other/hl2/models/guard.vvd", "other");
        f.GameInfo("Game hl2", "other/hl2");

        using var set = f.Resolver().Open(new(Input, "demo"), default);
        f.Demo.Overrides.InstallDir = f.At("other");
        f.Demo.Overrides.Engine = "goldsrc";
        f.Demo.Template = "hl";
        f.GameInfo("Game removed");
        Assert.Equal("demo", set.Context.Profile);
        Assert.Equal("sdk2013sp", set.Context.Template);
        Assert.Equal("source", set.Context.Engine);
        Assert.Equal(f.At("install"), set.Context.InstallDir);
        Assert.Equal(f.At("install/hl2"), set.Context.GameDir);
        Assert.Null(set.Context.LocalRoot);
        Verify(set.Root, path, "first"u8.ToArray());
        f.Expect(set, "models/guard.vvd", "install/hl2/models/guard.vvd", "vertices");
    }

    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData(null)]
    public void ExplicitContentDirectoryTakesPrecedenceAndKeepsEngineRootDistinct(string? template)
    {
        f.Demo.Template = template;
        f.GameInfo("Game hl2");
        f.Text("install/hl2/models/guard.mdl", "template");
        f.GameInfo("""
            Game |gameinfo_path|.
            Game |all_source_engine_paths|shared
            """, "external");
        var external = f.Text("external/models/guard.mdl", "mod");
        f.Text("install/shared/models/guard.vvd", "shared");
        using var set = f.Resolver().Open(new(Input, "demo", f.At("external")), default);
        Assert.Equal(f.At("external"), set.Context.GameDir);
        Assert.Equal(f.At("install"), set.Context.InstallDir);
        Assert.Equal(template, set.Context.Template);
        Verify(set.Root, external, "mod"u8.ToArray());
        f.Expect(set, "models/guard.vvd", "install/shared/models/guard.vvd", "shared");
    }

    [Fact]
    public void ManualProfileCannotInferContentFromAnArbitrarySibling()
    {
        f.Demo.Template = null;
        f.GameInfo("Game hl2");
        f.Text("install/hl2/models/guard.mdl", "wrong");
        var resolver = f.Resolver();
        var error = Assert.Throws<ViewerException>(() => resolver.Open(new(Input, "demo"), default));
        Assert.Equal("game_dir_required", error.Error.Code);
        Assert.Equal(2, error.Error.ExitCode);
    }

    private void Gold()
    {
        f.Demo.Template = "cs";
        f.Demo.Snapshot.Engine = "goldsrc";
        f.Text("install/cstrike/liblist.gam", "game \"Mod\"\n// fallback_dir \"wrong\"\nfallback_dir \"base\"\n");
    }

    [Fact]
    public void GoldSrcUsesModThenFallbackThenValveForModelAndExternalFiles()
    {
        Gold();
        var mdl = StudioFile.Gold("guard", null, separateSequence: true);
        var texture = StudioFile.Gold("guard", "skin.bmp", textureOnly: true);
        var group = StudioFile.SequenceGroup("guard");
        var main = f.Put("install/cstrike/models/guard.mdl", mdl);
        var skin = f.Put("install/base/models/guardT.mdl", texture);
        var seq = f.Put("install/valve/models/guard01.mdl", group);
        f.Text("install/wrong/models/guardT.mdl", "comment");
        f.Text("install/base/models/guard.mdl", "shadow");
        f.Text("install/valve/models/guardT.mdl", "shadow");

        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Assert.Equal(f.At("install/cstrike"), set.Context.GameDir);
        Assert.Equal("goldsrc", set.Context.Engine);
        Verify(set.Root, main, mdl);
        Verify(set.Find("models/guardT.mdl", default), skin, texture);
        Verify(set.Find("models/guard01.mdl", default), seq, group);
        Assert.Null(set.Find("models/guard02.mdl", default));
    }

    [Theory]
    [InlineData("base")]
    [InlineData("valve")]
    public void GoldSrcMainModelCanComeFromInheritedContent(string location)
    {
        Gold();
        f.Text("install/base/liblist.gam", "game \"Base\"");
        var file = f.Text("install/" + location + "/models/guard.mdl", "inherited");
        using var set = f.Resolver().Open(new(Input, "demo"), default);
        Verify(set.Root, file, "inherited"u8.ToArray());
        Assert.Equal(f.At("install/cstrike"), set.Context.GameDir);
    }

    // HL25 VFileSystem009.GetLocalPath, schinese, -addons and hdmodels=1.
    // Keep every candidate on disk when disabling a setting so disabled mounts can still be detected.
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void GoldSrcMountPriorityMatchesHl25ForEverySingleDirectoryAndPair(bool addons, bool hd)
    {
        f.Demo.Snapshot.Engine = "goldsrc";
        f.Demo.Template = "hl";
        f.Text("install/pwmount/liblist.gam", "fallback_dir \"pwfall\"");
        string[] observedOrder =
        [
            "pwmount_addon", "pwmount_schinese", "pwmount_hd", "pwmount", "pwmount_downloads",
            "pwfall_addon", "pwfall_schinese", "pwfall_hd", "pwfall",
            "valve_addon", "valve_schinese", "valve_hd", "valve"
        ];
        var enabled = observedOrder.Where(dir => addons || !dir.EndsWith("_addon", StringComparison.Ordinal))
            .Where(dir => hd || !dir.EndsWith("_hd", StringComparison.Ordinal)).ToArray();

        // The probe numbers 000..014 are single directories, 015..119 are all unordered pairs.
        string[] roots = ["pwmount", "pwfall", "valve"];
        string[] suffixes = ["", "_addon", "_schinese", "_hd", "_downloads"];
        var directories = roots.SelectMany(root => suffixes.Select(suffix => root + suffix)).ToArray();
        var cases = directories.Select(dir => new[] { dir }).ToList();
        for (int i = 0; i < directories.Length; i++)
            for (int j = i + 1; j < directories.Length; j++)
                cases.Add([directories[i], directories[j]]);

        static string Model(int i) => $"models/pms{i:000}.mdl";
        for (int i = 0; i < cases.Count; i++)
            foreach (var dir in cases[i])
                f.Text($"install/{dir}/{Model(i)}", dir);

        using var set = f.Resolver(addons: addons, hd: hd, downloads: true, language: "schinese")
            .Open(new("game:" + Model(0), "demo", f.At("install/pwmount")), default);
        for (int i = 0; i < cases.Count; i++)
        {
            var winner = enabled.FirstOrDefault(cases[i].Contains);
            if (winner == null)
                Assert.Null(set.Find(Model(i), default));
            else
                f.Expect(set, Model(i), $"install/{winner}/{Model(i)}", winner);
        }
    }

    // Exercise one resolved environment condition at a time, independently of HL25 defaults and tie order.
    [Theory]
    [InlineData("addon")]
    [InlineData("hd")]
    [InlineData("downloads")]
    [InlineData("schinese")]
    public void GoldSrcOnlySearchesEnabledDirectories(string suffix)
    {
        Gold();
        f.Text("install/cstrike/models/guard.mdl", "model");
        var name = "models/guard01.mdl";
        var location = "install/cstrike_" + suffix + "/" + name;
        f.Text(location, "conditional");
        using var off = f.Resolver(language: "french").Open(new(Input, "demo"), default);
        Assert.Null(off.Find(name, default));
        var on = f.Resolver(addons: suffix == "addon", hd: suffix == "hd", downloads: suffix == "downloads",
            language: suffix == "schinese" ? suffix : null);
        using var set = on.Open(new(Input, "demo"), default);
        f.Expect(set, name, location, "conditional");
        Assert.Null(off.Find(name, default));
    }
}

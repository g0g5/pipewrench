using Pipewrench.Consumer;
using Pipewrench.Tools;
using static Pipewrench.Testing.Packages;

namespace Pipewrench.Tests;

public sealed class ConsumerTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("pipewrench-consumer-");
    private string At(string name) => Path.Combine(root.FullName, name);
    public void Dispose() => root.Delete(recursive: true);

    [Fact]
    public void DecompilesWithCompanionsAndTheSameNamesAsPreview()
    {
        File.WriteAllBytes(At("mug.mdl"), StudioFile.Source("mug"));
        File.WriteAllBytes(At("mug.vvd"), StudioFile.Vvd());
        File.WriteAllBytes(At("mug.dx90.vtx"), StudioFile.Vtx());
        var preview = Operations.Decompile(At("mug.mdl"), At("out"), preview: true);
        var item = Assert.Single(preview.Items);
        Assert.Equal("planned", item.Status);
        Assert.Contains("mug.vvd", item.Dependencies);
        Assert.Contains("mug.dx90.vtx", item.Dependencies);
        Assert.False(Directory.Exists(At("out")));

        var result = Operations.Decompile(At("mug.mdl"), At("out"));
        Assert.False(result.HasErrors);
        Assert.Equal(49, Assert.Single(result.Items).Version);
        Assert.Equal(item.PlannedOutputs!.Order(), Directory.GetFiles(At("out"), "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(At("out"), path)).Order());
        Assert.Contains("ceramic", File.ReadAllText(At("out/cup.smd")));
    }

    [Fact]
    public void ListsFiltersAndReportsPartialExtractionWithoutConsoleOutput()
    {
        var path = At("demo_dir.vpk");
        Vpk(path, 1, "abc", new Entry("one.txt", 3), new Entry("two.txt", 5, Volume: 1));
        var cancelled = Operations.List(path, new CancellationToken(canceled: true));
        Assert.True(cancelled.Cancelled);
        Assert.Equal("cancelled", Assert.Single(cancelled.Diagnostics).Code);
        var listing = Operations.List(path);
        Assert.False(listing.HasErrors);
        Assert.Null(listing.Output);
        Assert.Equal(["one.txt", "two.txt"], Assert.Single(listing.Items).Entries.Select(entry => entry.Path));

        var selected = Operations.Extract(path, At("out"), "one.txt", "absent.txt");
        Assert.False(selected.HasErrors);
        Assert.Equal("unmatched_include", Assert.Single(selected.Diagnostics).Code);
        Assert.Equal("abc", File.ReadAllText(At("out/one.txt")));
        var partial = Operations.Extract(path, At("out"), "one.txt", "two.txt");
        Assert.True(partial.HasErrors);
        var item = Assert.Single(partial.Items);
        Assert.Equal("partial", item.Status);
        Assert.Equal(1, item.Overwritten);
        Assert.Equal("missing_volume", Assert.Single(item.Diagnostics).Code);
    }

    [Fact]
    public void PersistsPlansAndRefreshesAnIsolatedProfile()
    {
        string file = At("profiles.toml");
        var stale = ProfileStore.Load(file);
        var launch = Operations.Configure(file, root.FullName);
        Assert.Equal(At(@"bin\build.exe"), launch.Path);
        Assert.Equal(At("bin"), launch.WorkingDir);
        Assert.Equal(At("bin"), launch.Env["BIN"]);
        Assert.Equal(["demo", "extra"], launch.Args);
        Assert.Throws<IOException>(() => stale.Save());
        Assert.Throws<OperationCanceledException>(() => launch.Start(new CancellationToken(canceled: true)));

        Directory.CreateDirectory(At("bin"));
        File.WriteAllBytes(At("bin/hammer.exe"), []);
        var (plan, result) = Operations.Refresh(file);
        Assert.Equal("CHANGED", plan.Status);
        Assert.Equal("builtins.hammer", Assert.Single(plan.Changes).Field);
        Assert.Equal("refreshed", result);
        Assert.Equal("EXISTING", ProfileStore.Load(file).PlanRefresh("demo").Status);
    }
}

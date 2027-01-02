using Pipewrench.Assets;
using Pipewrench.Tools;

namespace Pipewrench.Consumer;

// Compiled without the CLI, test infrastructure or friend assembly access.
public static class Operations
{
    public static AssetResult Decompile(string input, string output, bool preview = false) =>
        AssetOperations.Decompile(new(input, output, preview));

    public static AssetResult List(string input, CancellationToken token = default) =>
        AssetOperations.List(new(input), token);

    public static AssetResult Extract(string input, string output, params string[] paths) =>
        AssetOperations.Extract(new(input, output, Includes: paths));

    public static Launch Configure(string file, string installDir)
    {
        var store = ProfileStore.Load(file);
        var profile = Profile.Create("demo", new Settings
        {
            Name = "Demo", Engine = "source", InstallDir = installDir
        });
        profile.AddTool("build", new Tool
        {
            Path = "${installDir}/bin/build.exe", Args = ["${profileId}"],
            Env = new() { ["BIN"] = "${toolDir}" }
        });
        store.Set(profile);
        store.Save();

        var saved = ProfileStore.Load(file).Profiles["demo"];
        return Launch.Resolve(saved, saved.Effective("build"), ["extra"]);
    }

    public static (ScanPlan Plan, string Result) Refresh(string file)
    {
        var store = ProfileStore.Load(file);
        var plan = store.PlanRefresh("demo");
        string result = store.Apply(plan);
        store.Save();
        return (plan, result);
    }
}

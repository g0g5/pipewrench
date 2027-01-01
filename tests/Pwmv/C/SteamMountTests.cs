using Pipewrench.Tools;
using Pwmv.Core.Resources;

namespace Pipewrench.Tests.Pwmv.C;

// SteamPath is process-wide. Keep this synthetic library separate from concurrent fixtures.
[CollectionDefinition(nameof(SteamMountTests), DisableParallelization = true)]
public sealed class SteamMountCollection;

[Collection(nameof(SteamMountTests))]
public sealed class SteamMountTests
{
    [Theory]
    [InlineData("Counter-Strike: Global Offensive", false, true)]
    [InlineData("Counter-Strike 2", true, true)]
    [InlineData("Counter-Strike 2", false, false)]
    public void TemplateAliasDoesNotChangeTheManifestIdForSearchPaths(string title, bool exe, bool legacy)
    {
        using var f = new ResourceFixture();
        string? previous = Environment.GetEnvironmentVariable("SteamPath");
        try
        {
            Environment.SetEnvironmentVariable("SteamPath", f.Files.Root);
            f.Text("steamapps/appmanifest_730.acf", $$"""
                "AppState" { "appid" "730" "name" "{{title}}" "installdir" "cs" "StateFlags" "4" }
                """);
            if (exe) f.Text("steamapps/common/cs/csgo.exe", "");
            f.Text("steamapps/common/cs/csgo/models/demo.mdl", "730");
            f.GameInfo("Game |appid_730|csgo");

            var apps = Discovery.SteamApps();
            Assert.Equal(f.At("steamapps/common/cs"), Assert.Single(apps).Value);
            Assert.True(apps.ContainsKey(730));
            var templates = Discovery.Steam();
            Assert.Equal(legacy, templates.ContainsKey("csgo"));
            if (legacy) Assert.Equal(apps[730], templates["csgo"].InstallDir);
            var resolver = new ResourceResolver(f.Store, apps, false, false, false, null, 1024);
            using var set = resolver.Open(new("game:models/demo.mdl", "demo"), default);
            f.Expect(set, "models/demo.mdl", "steamapps/common/cs/csgo/models/demo.mdl", "730");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SteamPath", previous);
        }
    }
}

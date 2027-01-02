using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pipewrench.Tests.Tools;

public sealed class SteamTests : ToolScenario
{
    private string Library => Path.Combine(Cli.Root, "Second Library");

    public SteamTests()
    {
        Directory.CreateDirectory(Path.Combine(Library, "steamapps"));
        File.WriteAllText(Path.Combine(Steam, "steamapps", "libraryfolders.vdf"), $$"""
            "libraryfolders"
            {
                "0" { "path" "{{Steam.Replace(@"\", @"\\")}}" "apps" { "440" "1" } }
                "1" { "path" "{{Library.Replace(@"\", @"\\")}}" "apps" { "220" "1" "9999999" "1" } }
            }
            """);
    }

    private static string Install(string root, int appId, string name)
    {
        var apps = Path.Combine(root, "steamapps");
        var game = Path.Combine(apps, "common", name);
        Directory.CreateDirectory(Path.Combine(game, "bin"));
        File.WriteAllText(Path.Combine(game, "bin", "hammer.exe"), "");
        File.WriteAllText(Path.Combine(apps, $"appmanifest_{appId}.acf"), $$"""
            "AppState"
            {
                "appid" "{{appId}}"
                "name" "{{name}}"
                "StateFlags" "4"
                "installdir" "{{name}}"
            }
            """);
        return game;
    }

    private JsonElement Plan() => Json("profile", "scan", "--dry-run");

    private static void Status(JsonElement plan, string id, string status)
    {
        var item = Assert.Single(plan.EnumerateArray(), row => row.GetProperty("id").GetString() == id);
        Assert.Equal(status, item.GetProperty("status").GetString(), ignoreCase: true);
    }

    [Fact]
    public void ScanRecognizesTemplatesAcrossLibrariesAndAppliesOnlyNonConflictingEntries()
    {
        var tf2 = Install(Steam, 440, "Team Fortress 2");
        Install(Library, 220, "Half-Life 2");
        Install(Library, 9999999, "Not a supported game");
        Create("hl2");
        var manual = Show("hl2");
        var plan = Plan();
        Assert.Equal(2, plan.GetArrayLength());
        Status(plan, "tf2", "NEW");
        Status(plan, "hl2", "CONFLICT");
        Assert.Single(Json("profile").EnumerateArray());

        var result = Cli.Run("profile", "scan", "--all");
        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("hl2", result.Stderr + result.Stdout);
        Assert.True(JsonElement.DeepEquals(manual, Show("hl2")));
        Assert.Equal(tf2, Show("tf2").GetProperty("snapshot").GetProperty("installDir").GetString());
        Status(Plan(), "tf2", "EXISTING");
        Success(Cli.Run("profile", "scan", "tf2"));
        Assert.Equal(2, Json("profile").GetArrayLength());
    }

    [Fact]
    public void ScanValidatesSelectionAndRetainsSuccessfulItemsOnPartialFailure()
    {
        Install(Steam, 440, "Team Fortress 2");
        Install(Library, 220, "Half-Life 2");
        Failure(Cli.Run("profile", "scan", "--json"), "--dry-run");
        Failure(Cli.Run("profile", "scan", "--all", "tf2"), "--all");
        Status(Json("profile", "scan", "tf2", "--dry-run"), "tf2", "NEW");
        Assert.Empty(Json("profile").EnumerateArray());
        var result = Cli.Run("profile", "scan", "tf2", "l4d2");
        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("l4d2", result.Stdout + result.Stderr);
        Assert.Equal("tf2", Assert.Single(Json("profile").EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public void SteamRefreshRelocatesGameButNeverErasesOfflineProfiles()
    {
        Install(Steam, 440, "Team Fortress 2");
        Success(Cli.Run("profile", "scan", "--all"));
        Write(new { name = "Development" }, "profile", "edit", "tf2");
        var before = Show("tf2");
        File.Delete(Path.Combine(Steam, "steamapps", "appmanifest_440.acf"));
        Success(Cli.Run("profile", "scan", "--all"));
        var offline = Cli.Run("profile", "refresh", "tf2");
        Assert.Contains("tf2", offline.Stdout + offline.Stderr);
        Assert.True(JsonElement.DeepEquals(before, Show("tf2")));

        var moved = Install(Steam, 440, "Moved TF2");
        Status(Plan(), "tf2", "CHANGED");
        Success(Cli.Run("profile", "refresh", "tf2"));
        Assert.Equal(moved, Show("tf2").GetProperty("snapshot").GetProperty("installDir").GetString());
        Assert.Equal("Development", Show("tf2").GetProperty("overrides").GetProperty("name").GetString());
        Assert.Equal(Path.Combine(moved, "bin", "hammer.exe"), Preview("hammer", "tf2").GetProperty("path").GetString());
        Status(Plan(), "tf2", "EXISTING");
    }

    [Fact]
    public void SnapshotUpgradeUsesOnlyOverriddenFieldsAndExportRestoresOldDefaults()
    {
        var game = Install(Steam, 440, "Team Fortress 2");
        Success(Cli.Run("profile", "scan", "--all"));
        var defaults = Preview("hammer", "tf2");
        var old = JsonNode.Parse(Show("tf2").GetRawText())!;
        var hammer = old["snapshot"]!["builtins"]!["hammer"]!;
        hammer["args"] = new JsonArray("legacy");
        hammer["workingDir"] = game;
        Write(old, "profile", "create", "--replace");
        Assert.Equal("legacy", Preview("hammer", "tf2").GetProperty("args")[0].GetString());
        Write(new { args = new[] { "personal" } }, "tool", "edit", "hammer", "-p", "tf2");
        Success(Cli.Run("tool", "add", "extra", "-p", "tf2", "--path", @"bin\hammer.exe"));
        var export = Show("tf2");
        var original = Preview("hammer", "tf2");
        Assert.Equal("tf2", export.GetProperty("template").GetString());
        Assert.Equal(game, original.GetProperty("workingDir").GetString());
        Assert.Equal("personal", original.GetProperty("args")[0].GetString());
        Assert.Equal("legacy", export.GetProperty("snapshot").GetProperty("builtins")
            .GetProperty("hammer").GetProperty("args")[0].GetString());
        Status(Plan(), "tf2", "CHANGED");
        Assert.True(JsonElement.DeepEquals(export, Show("tf2")));

        Success(Cli.Run("profile", "scan", "--all"));
        var updated = Preview("hammer", "tf2");
        Assert.Equal("personal", updated.GetProperty("args")[0].GetString());
        Assert.Equal(defaults.GetProperty("workingDir").GetString(), updated.GetProperty("workingDir").GetString());
        Assert.True(JsonElement.DeepEquals(export.GetProperty("customTools"), Show("tf2").GetProperty("customTools")));
        Status(Plan(), "tf2", "EXISTING");
        Success(Cli.Run("tool", "reset", "hammer", "-p", "tf2"));
        Assert.True(JsonElement.DeepEquals(defaults, Preview("hammer", "tf2")));

        Success(Cli.Run("tool", "add", "later", "-p", "tf2", "--path", @"bin\hammer.exe"));
        Write(export, "profile", "create", "--replace");
        Assert.True(JsonElement.DeepEquals(export, Show("tf2")));
        Assert.True(JsonElement.DeepEquals(original, Preview("hammer", "tf2")));
    }

    [Fact]
    public void NewlyIntroducedBuiltinCannotOverwriteAnExistingCustomTool()
    {
        Install(Steam, 440, "Team Fortress 2");
        Success(Cli.Run("profile", "scan", "--all"));
        var old = JsonNode.Parse(Show("tf2").GetRawText())!;
        old["snapshot"]!["builtins"]!.AsObject().Remove("hammer");
        Write(old, "profile", "create", "--replace");
        Success(Cli.Run("tool", "add", "hammer", "-p", "tf2", "--path", "custom.exe"));
        var stored = Show("tf2");
        Status(Plan(), "tf2", "CONFLICT");
        Assert.NotEqual(0, Cli.Run("profile", "scan", "--all").ExitCode);
        Assert.True(JsonElement.DeepEquals(stored, Show("tf2")));
    }
}

using Pipewrench.Tools;

namespace Pipewrench.Tests.Tools;

public sealed class ScanPlanTests : ToolScenario
{
    private Profile Manual(string id) =>
        Profile.Create(id, new Settings { Name = id, Engine = "source", InstallDir = Game });

    [Fact]
    public void RefreshRejectsAnotherStoreAndReplacementWithTheSameId()
    {
        var store = ProfileStore.Load(Config);
        var other = ProfileStore.Load(Config);
        var original = Manual("mod");
        var replacement = Manual("mod");
        store.Set(original);
        other.Set(original);
        Detectable("hammer");
        var plan = store.PlanRefresh("mod");
        Assert.True(plan.Applicable);
        Assert.Throws<InvalidDataException>(() => other.Apply(plan));
        store.Set(replacement);
        Assert.Throws<InvalidDataException>(() => store.Apply(plan));
        Assert.Empty(original.Snapshot.Builtins);
        Assert.Empty(replacement.Snapshot.Builtins);
    }

    [Fact]
    public void RefreshRejectsEditsToTheOriginalSnapshotOrOverrides()
    {
        Detectable("hammer");
        var store = ProfileStore.Load(Config);
        var profile = Manual("mod");
        store.Set(profile);
        Detectable("vpk");
        var plan = store.PlanRefresh("mod");
        profile.Snapshot.Builtins["hammer"].Path = "changed.exe";
        Assert.Throws<InvalidDataException>(() => store.Apply(plan));
        Assert.Equal("changed.exe", profile.Snapshot.Builtins["hammer"].Path);

        var newer = store.PlanRefresh("mod");
        profile.Edit(new Settings { Name = "edited" });
        Assert.Throws<InvalidDataException>(() => store.Apply(newer));
        Assert.DoesNotContain("vpk", profile.Snapshot.Builtins.Keys);
    }

    [Fact]
    public void ApplyingOnePlanOnlyInvalidatesPlansForThatProfile()
    {
        var store = ProfileStore.Load(Config);
        store.Set(Manual("first"));
        store.Set(Manual("second"));
        Detectable("hammer");
        var first = store.PlanRefresh("first");
        var second = store.PlanRefresh("second");
        var stale = store.PlanRefresh("first");
        Assert.Equal("refreshed", store.Apply(first));
        Assert.Equal("refreshed", store.Apply(second));
        Assert.Throws<InvalidDataException>(() => store.Apply(stale));
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Pipewrench.Tools;

internal sealed record Change(string Field, JsonNode? Before, JsonNode? After, bool Overridden)
{
    public override string ToString() =>
        $"{Field}: {Before?.ToJsonString() ?? "(new)"} → {After?.ToJsonString() ?? "(removed)"}" +
        (Overridden ? " · user override retained" : "");
}

internal sealed class Plan(string id, Settings? snapshot)
{
    public string Id => id;
    [JsonIgnore] public Settings? Next => snapshot;
    public string? Name => snapshot?.Name;
    public string? Engine => snapshot?.Engine;
    public string? InstallDir => snapshot?.InstallDir;
    public int ToolCount => snapshot?.Builtins.Count ?? 0;
    public IEnumerable<string>? Tools => snapshot?.Builtins.Keys;
    public Dictionary<string, Tool>? Defaults => Status == "NEW" ? snapshot?.Builtins : null;
    public List<Change> Changes { get; } = [];
    public string Status { get; private set; } = "NEW";
    public string? Reason { get; private set; }
    public string? Result { get; set; }
    [JsonIgnore] public bool Applicable => Status is "NEW" or "CHANGED";

    public static Plan Compare(string id, Profile? current, Settings? next, bool scan = false)
    {
        var plan = new Plan(id, next);
        if (next == null)
        {
            plan.Status = "NOT_FOUND";
            plan.Reason = $"Steam installation not found: {current?.Template ?? id}";
        }
        else if (current != null)
        {
            if (scan && current.Template != id)
            {
                plan.Status = "CONFLICT";
                plan.Reason = "Profile ID already in use.";
            }
            else
            {
                var collisions = next.Builtins.Keys.Intersect(current.CustomTools.Keys).ToArray();
                plan.Diff("", JsonSerializer.SerializeToNode(current.Snapshot, ToolJson.Cli.Settings),
                    JsonSerializer.SerializeToNode(next, ToolJson.Cli.Settings),
                    JsonSerializer.SerializeToNode(current.Overrides, ToolJson.Cli.Settings));
                if (collisions.Length != 0)
                {
                    plan.Status = "CONFLICT";
                    plan.Reason = $"Custom tool ID conflict: {string.Join(", ", collisions)}";
                }
                else plan.Status = plan.Changes.Count == 0 ? "EXISTING" : "CHANGED";
            }
        }
        return plan;
    }

    private void Diff(string field, JsonNode? before, JsonNode? after, JsonNode? edits)
    {
        if (JsonNode.DeepEquals(before, after)) return;
        if (before is JsonObject old && after is JsonObject next)
        {
            foreach (var key in old.Select(p => p.Key).Union(next.Select(p => p.Key)))
                Diff(field == "" ? key : $"{field}.{key}", old[key], next[key], edits?[key]);
        }
        else Changes.Add(new(field, before, after, edits != null));
    }
}

internal sealed partial class ToolCommand
{
    private int Scan()
    {
        bool all = options.Contains("--all");
        if (all && ids.Count > 0) throw new InvalidDataException("Choose --all or a list of IDs.");
        bool select = !all && ids.Count == 0 && !Preview;
        if (select && !Interactive) throw new InvalidDataException("Specify --dry-run, --all or a list of IDs.");
        var games = Discovery.Steam(Console.Error.WriteLine);
        var plans = (ids.Count == 0 ? games.Keys.AsEnumerable() : ids.Distinct())
            .Select(id => Plan.Compare(id, store.Profiles.GetValueOrDefault(id), games.GetValueOrDefault(id), scan: true))
            .ToArray();
        if (select && plans.Length > 0) plans = Terminal.Select(plans);
        return Apply(plans, scan: true);
    }

    private int Refresh(Profile profile)
    {
        Settings? next = profile.Template == null
            ? Discovery.Probe(profile.Snapshot.Name!, profile.Engine(), profile.Directory())
            : Discovery.Steam(Console.Error.WriteLine).GetValueOrDefault(profile.Template);
        return Apply([Plan.Compare(profile.Id, profile, next)], scan: false);
    }

    private int Apply(Plan[] plans, bool scan)
    {
        bool failed = false, changed = false;
        foreach (var plan in plans)
        {
            if (plan.Reason != null && (!Preview || plan.Status == "NOT_FOUND"))
            {
                failed = true;
                Console.Error.WriteLine($"{plan.Id}: {plan.Reason}");
            }
            if (Preview) continue;
            if (!plan.Applicable)
            {
                plan.Result = "skipped";
                continue;
            }
            if (store.Profiles.TryGetValue(plan.Id, out var current))
            {
                current.Snapshot = plan.Next!;
                plan.Result = "refreshed";
            }
            else
            {
                store.Profiles.Add(plan.Id, new Profile { Id = plan.Id, Template = plan.Id, Snapshot = plan.Next! });
                plan.Result = "created";
            }
            changed = true;
        }
        if (changed) store.Save();
        if (Json && scan) Write(plans, ToolJson.Cli.PlanArray);
        else if (Json) Write(plans[0], ToolJson.Cli.Plan);
        else if (plans.Length == 0) Console.WriteLine("No matching Steam games selected.");
        else foreach (var plan in plans)
        {
            Console.WriteLine($"{plan.Id,-14} {plan.Status,-10} {plan.Name}  {plan.Engine}  {plan.ToolCount} tools  {plan.InstallDir}  {plan.Result ?? plan.Reason}");
            if (Preview)
            {
                if (plan.Tools != null) Console.WriteLine($"  {string.Join(", ", plan.Tools)}");
                foreach (var change in plan.Changes) Console.WriteLine($"  {change}");
            }
        }
        return failed ? 1 : 0;
    }
}

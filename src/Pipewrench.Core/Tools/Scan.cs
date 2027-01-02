using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Pipewrench.Tools;

// Field paths in a scan refer to camel-case profile settings. Diff only the
// settings snapshot. Also capture the profile at planning time to detect later edits.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Profile))]
internal partial class SnapshotJson : JsonSerializerContext;

public sealed record ProfileChange(string Field, JsonNode? Before, JsonNode? After, bool Overridden);

public sealed class ScanPlan
{
    private readonly ProfileStore owner;
    private readonly Profile? original;
    private readonly string? expected;

    private ScanPlan(ProfileStore owner, string id, Profile? current, Settings? snapshot)
    {
        this.owner = owner;
        original = current;
        expected = current == null ? null : JsonSerializer.Serialize(current, SnapshotJson.Default.Profile);
        Id = id;
        Next = snapshot;
    }

    internal bool Matches(ProfileStore store, Profile? current) =>
        ReferenceEquals(owner, store) && ReferenceEquals(original, current) &&
        (current == null || expected == JsonSerializer.Serialize(current, SnapshotJson.Default.Profile));

    public string Id { get; }
    public Settings? Next { get; }
    private readonly List<ProfileChange> changes = [];
    public IReadOnlyList<ProfileChange> Changes => changes;
    public string Status { get; private set; } = "NEW";
    public string? Reason { get; private set; }
    public bool Applicable => Status is "NEW" or "CHANGED";

    internal static ScanPlan Compare(ProfileStore store, string id, Profile? current, Settings? next, bool scan = false)
    {
        var plan = new ScanPlan(store, id, current, next);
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
                plan.Diff("", JsonSerializer.SerializeToNode(current.Snapshot, SnapshotJson.Default.Settings),
                    JsonSerializer.SerializeToNode(next, SnapshotJson.Default.Settings),
                    JsonSerializer.SerializeToNode(current.Overrides, SnapshotJson.Default.Settings));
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
        else changes.Add(new(field, before, after, edits != null));
    }
}

public sealed partial class ProfileStore
{
    public ScanPlan[] Scan(IEnumerable<string>? ids = null, Action<string>? diagnostic = null,
        CancellationToken token = default)
    {
        var games = Discovery.Steam(diagnostic, token);
        return (ids?.Distinct() ?? games.Keys).Select(id =>
        {
            token.ThrowIfCancellationRequested();
            return ScanPlan.Compare(this, id, Profiles.GetValueOrDefault(id), games.GetValueOrDefault(id), scan: true);
        }).ToArray();
    }

    public ScanPlan PlanRefresh(string id, Action<string>? diagnostic = null, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var profile = Profiles[id];
        Settings? next = profile.Template == null
            ? Discovery.Probe(profile.Snapshot.Name!, profile.Engine(), profile.Directory())
            : Discovery.Steam(diagnostic, token).GetValueOrDefault(profile.Template);
        return ScanPlan.Compare(this, id, profile, next);
    }

    /// <summary>Apply a selected change in memory. Call Save once after applying the selection.</summary>
    public string Apply(ScanPlan plan)
    {
        if (!plan.Applicable) return "skipped";
        var current = Profiles.GetValueOrDefault(plan.Id);
        if (!plan.Matches(this, current)) throw new InvalidDataException($"Profile conflict: {plan.Id}");
        if (current != null)
        {
            if (plan.Next!.Builtins.Keys.Intersect(current.CustomTools.Keys).Any())
                throw new InvalidDataException($"Profile conflict: {plan.Id}");
            current.Snapshot = plan.Next;
            return "refreshed";
        }
        Set(new Profile { Id = plan.Id, Template = plan.Id, Snapshot = plan.Next! });
        return "created";
    }
}

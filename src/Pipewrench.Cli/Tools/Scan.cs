namespace Pipewrench.Tools;

internal sealed class Plan(ScanPlan scan)
{
    internal ScanPlan Scan => scan;
    internal bool Applicable => scan.Applicable;
    public string Id => scan.Id;
    public string? Name => scan.Next?.Name;
    public string? Engine => scan.Next?.Engine;
    public string? InstallDir => scan.Next?.InstallDir;
    public int ToolCount => scan.Next?.Builtins.Count ?? 0;
    public IEnumerable<string>? Tools => scan.Next?.Builtins.Keys;
    public Dictionary<string, Tool>? Defaults => Status == "NEW" ? scan.Next?.Builtins : null;
    public IReadOnlyList<ProfileChange> Changes => scan.Changes;
    public string Status => scan.Status;
    public string? Reason => scan.Reason;
    public string? Result { get; set; }

    internal static string Describe(ProfileChange change) =>
        $"{change.Field}: {change.Before?.ToJsonString() ?? "(new)"} → {change.After?.ToJsonString() ?? "(removed)"}" +
        (change.Overridden ? " · user override retained" : "");
}

internal sealed partial class ToolCommand
{
    private int Scan()
    {
        bool all = options.Contains("--all");
        if (all && ids.Count > 0) throw new InvalidDataException("Choose --all or a list of IDs.");
        bool select = !all && ids.Count == 0 && !Preview;
        if (select && !Interactive) throw new InvalidDataException("Specify --dry-run, --all or a list of IDs.");
        var plans = store.Scan(ids.Count == 0 ? null : ids, Console.Error.WriteLine)
            .Select(scan => new Plan(scan)).ToArray();
        if (select && plans.Length > 0) plans = Terminal.Select(plans);
        return Apply(plans, scan: true);
    }

    private int Refresh(Profile profile) =>
        Apply([new Plan(store.PlanRefresh(profile.Id, Console.Error.WriteLine))], scan: false);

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
            plan.Result = store.Apply(plan.Scan);
            changed |= plan.Applicable;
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
                foreach (var change in plan.Changes) Console.WriteLine($"  {Plan.Describe(change)}");
            }
        }
        return failed ? 1 : 0;
    }
}
